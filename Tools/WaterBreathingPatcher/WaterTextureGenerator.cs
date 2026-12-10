using System;
using System.IO;
using GDeflateNet;
using Hexa.NET.DirectXTex;
using ReeLib;
using SixLabors.ImageSharp;
using SixLabors.ImageSharp.PixelFormats;

namespace WaterBreathingPatcher;

/// <summary>
/// Synthesizes a single 512x1024, 100% vertically seamless (V = 0..1) macro-strand water ribbon texture
/// directly from the 4 column-0 cells (0, 16, 32, 48) of Capcom's 11_loopwater_000_alba.tex.
/// - Crops only the empty Alpha=0 top/bottom cell margins and bridges the 4 active liquid cores with a
///   periodic C1 raised-cosine crossfade.
/// - Uses ring-free Mitchell-Netravali bicubic sampling + anisotropic longitudinal (Y-flow) deblocking
///   so 64x128 BC-block artifacts become silky, elongated water strands & droplets.
/// - Sculpts Alpha topography from the volumetric B-channel water lobes so EFX AlphaCorrection (Flags=3)
///   erodes progressively from full wave -> elongated water threads -> coherent liquid droplets.
/// </summary>
internal static class WaterTextureGenerator
{
    public const int StripCount = 1;
    public const int StripWidth = 512;
    public const int Width = StripCount * StripWidth; // 512
    public const int Height = 1024;

    private const string LoopWaterStreamingTex =
        @"E:\Modding\WaterBreathingLS\Original_Extracts\natives\stm\streaming\art\vfx\texture\common\sequence\11_loopwater_000_alba.tex.241106027";

    // 4 dense, continuous column plumes from 11_loopwater_000_alba (replaces hole-ridden Cell 0 with Cell 11)
    private static readonly int[] MacroCells = { 11, 24, 33, 48 };
    private static readonly float[] CellCentroidsX = { 29.2f, 28.2f, 30.2f, 34.5f };

    // Active vertical liquid window inside each 64x128 cell (removes the dead Alpha=0 gaps between rows)
    private const float CoreVMin = 0.185f;
    private const float CoreVMax = 0.825f;

    private readonly struct RgbaImage
    {
        public readonly int W;
        public readonly int H;
        public readonly byte[] Pixels;

        public RgbaImage(int w, int h, byte[] pixels)
        {
            W = w;
            H = h;
            Pixels = pixels;
        }
    }

    public static byte[] GenerateAndExportPreviews(string wipDir)
    {
        Directory.CreateDirectory(wipDir);
        byte[] rgba = GenerateRgba();

        ExportRgbaPng(rgba, Path.Combine(wipDir, "11_wb_water_000_alba_rgba.png"));
        ExportChannelsPng(rgba, Path.Combine(wipDir, "11_wb_water_000_alba_channels.png"));
        ExportSeamCheck3xPng(rgba, Path.Combine(wipDir, "11_wb_water_000_alba_seamcheck_3x.png"));
        ExportFadePreviewPng(rgba, Path.Combine(wipDir, "11_wb_water_000_alba_fade_preview.png"));

        return rgba;
    }

    public static byte[] GenerateRgba()
    {
        var loopImg = DecodeStreamingTexToRgba(LoopWaterStreamingTex); // 1024x512, 16x4 grid (64 cells of 64x128)
        int cellW = loopImg.W / 16; // 64
        int cellH = loopImg.H / 4;  // 128

        int n = Width * Height;
        float[] rawR = new float[n];
        float[] rawG = new float[n];
        float[] rawB = new float[n];
        float[] rawA = new float[n];

        int segCount = MacroCells.Length;            // 4 macro-plumes per V=0..1 arc (matches main 1:1)
        float segSpacing = Height / (float)segCount; // 256 px center-to-center
        float halfBlend = 48f;                       // 96 px smooth raised-cosine seam; 160 px pure single-layer
        float halfSpan = segSpacing * 0.5f + halfBlend;
        float fullSpan = halfSpan * 2f;

        // Map 64px cell width across 420px centered in 512px (leaves 46px clean margin on each side)
        const float dstPlumeWidth = 420f;
        float dstCenterX = Width * 0.5f;

        for (int y = 0; y < Height; y++)
        {
            for (int x = 0; x < Width; x++)
            {
                float borderFade = SmoothStep(0f, 10f, x) * SmoothStep(Width - 1f, Width - 11f, x);
                if (borderFade <= 1e-4f)
                    continue;

                float sumWA2 = 0f;
                float sumWAR = 0f;
                float sumWAG = 0f;
                float sumWAB = 0f;
                float sumWA  = 0f;

                for (int s = 0; s < segCount; s++)
                {
                    float centerY = (s + 0.5f) * segSpacing;
                    float dy = SignedPeriodicDelta(y, centerY, Height);
                    float ady = MathF.Abs(dy);
                    if (ady >= halfSpan)
                        continue;

                    float w;
                    float innerFlat = segSpacing * 0.5f - halfBlend;
                    if (ady <= innerFlat)
                    {
                        w = 1f;
                    }
                    else
                    {
                        float t = (ady - innerFlat) / (2f * halfBlend);
                        w = 0.5f * (1f + MathF.Cos(MathF.PI * t));
                    }

                    if (w <= 1e-5f)
                        continue;

                    float segV = (dy + halfSpan) / fullSpan;
                    float cellV = Lerp(CoreVMin, CoreVMax, segV);

                    float normU = (x - dstCenterX) / dstPlumeWidth;
                    float localX = CellCentroidsX[s] + normU * (cellW - 1);
                    if (localX < 0f || localX > cellW - 1f)
                        continue;

                    float localY = cellV * (cellH - 1);

                    int cellIdx = MacroCells[s];
                    int cellOriginX = (cellIdx % 16) * cellW;
                    int cellOriginY = (cellIdx / 16) * cellH;

                    SampleMitchellInCell(
                        loopImg, cellOriginX, cellOriginY, cellW, cellH,
                        localX, localY,
                        out float sr, out float sg, out float sb, out float sa);

                    if (sa <= 1e-4f)
                        continue;

                    // Suppress BC-compression false red/magenta artifacts in dark water regions:
                    // true foam glints in 11_loopwater always ride on high G/B ridges.
                    float cleanR = sr * SmoothStep(0.18f, 0.55f, MathF.Max(sg, sb * 0.75f));

                    float wa = w * sa;
                    sumWA  += wa;
                    sumWAR += wa * cleanR;
                    sumWAG += wa * sg;
                    sumWAB += wa * sb;
                    sumWA2 += w * sa * sa;
                }

                if (sumWA2 <= 1e-6f || sumWA <= 1e-6f)
                    continue;

                int idx = y * Width + x;
                float invWA = 1f / sumWA;
                rawR[idx] = Clamp01(sumWAR * invWA);
                rawG[idx] = Clamp01(sumWAG * invWA);
                rawB[idx] = Clamp01(sumWAB * invWA);
                rawA[idx] = Clamp01(MathF.Sqrt(sumWA2) * borderFade);
            }
        }

        // Anisotropic longitudinal (Y-flow) deblocking removes 4x4 BC squares and stretches water lobes
        // into sleek, continuous longitudinal currents along the slash direction V.
        float[] smoothR = AnisotropicBlurPeriodicY(rawR, radiusX: 2, radiusY: 8);
        float[] smoothG = AnisotropicBlurPeriodicY(rawG, radiusX: 2, radiusY: 10);
        float[] smoothB = AnisotropicBlurPeriodicY(rawB, radiusX: 4, radiusY: 16);
        float[] smoothA = AnisotropicBlurPeriodicY(rawA, radiusX: 3, radiusY: 8);

        // Long 8:1 directional flow-strand field along Y (V) drives AlphaCorrection (Flags=3) erosion:
        // instead of breaking into round chaotic crumbs, the ribbon splits into 2-4 sleek parallel
        // water threads ("Wasserfäden") and elongated teardrops curving along the slash!
        float[] strandB = AnisotropicBlurPeriodicY(rawB, radiusX: 3, radiusY: 26);
        float[] strandG = AnisotropicBlurPeriodicY(rawG, radiusX: 2, radiusY: 24);

        byte[] rgba = new byte[n * 4];
        for (int y = 0; y < Height; y++)
        {
            for (int x = 0; x < Width; x++)
            {
                int idx = y * Width + x;
                float borderFade = SmoothStep(0f, 10f, x) * SmoothStep(Width - 1f, Width - 11f, x);
                float aMask = Clamp01(smoothA[idx] * borderFade);
                if (aMask <= 0.004f)
                    continue;

                float rFinal = Clamp01(Lerp(smoothR[idx], rawR[idx], 0.25f));
                float gFinal = Clamp01(Lerp(smoothG[idx], rawG[idx], 0.25f));
                float bFinal = Clamp01(smoothB[idx]);

                // Longitudinal strand elevation:
                // - Active swing (LowPass=1.15): interior stays 0.72..1.00 -> solid, smooth HDR white-cyan core
                //   with zero sand bleed-through and zero matte sponge-holes!
                // - Mid-fade (Flags=3): 0.72..0.82 valleys between long strands erode open -> parallel water threads!
                // - Late fade: 0.88..1.00 strand crests pinch off into sleek elongated liquid droplets.
                float strandField = Clamp01(SmoothStep(0.28f, 0.88f, strandB[idx]) * 0.65f
                                          + SmoothStep(0.06f, 0.42f, strandG[idx]) * 0.35f);
                float aSculpted = aMask * Lerp(0.68f, 1.00f, strandField);
                aSculpted *= SmoothStep(0.02f, 0.12f, aMask);

                int p = idx * 4;
                rgba[p + 0] = ToByte(rFinal);
                rgba[p + 1] = ToByte(gFinal);
                rgba[p + 2] = ToByte(bFinal);
                rgba[p + 3] = ToByte(Clamp01(aSculpted));
            }
        }

        return rgba;
    }

    private static float[] AnisotropicBlurPeriodicY(float[] src, int radiusX, int radiusY)
    {
        float[] tmp = new float[Width * Height];
        float[] dst = new float[Width * Height];

        float sigmaX = MathF.Max(0.8f, radiusX * 0.52f);
        float[] kx = BuildGaussianKernel(radiusX, sigmaX);

        for (int y = 0; y < Height; y++)
        {
            int row = y * Width;
            for (int x = 0; x < Width; x++)
            {
                float acc = 0f;
                for (int d = -radiusX; d <= radiusX; d++)
                {
                    int sx = Math.Clamp(x + d, 0, Width - 1);
                    acc += src[row + sx] * kx[d + radiusX];
                }
                tmp[row + x] = acc;
            }
        }

        float sigmaY = MathF.Max(1.0f, radiusY * 0.52f);
        float[] ky = BuildGaussianKernel(radiusY, sigmaY);

        for (int y = 0; y < Height; y++)
        {
            for (int x = 0; x < Width; x++)
            {
                float acc = 0f;
                for (int d = -radiusY; d <= radiusY; d++)
                {
                    int sy = Mod(y + d, Height);
                    acc += tmp[sy * Width + x] * ky[d + radiusY];
                }
                dst[y * Width + x] = acc;
            }
        }

        return dst;
    }

    private static float[] BuildGaussianKernel(int radius, float sigma)
    {
        int len = radius * 2 + 1;
        float[] k = new float[len];
        float sum = 0f;
        float inv2s2 = 1f / (2f * sigma * sigma);
        for (int i = -radius; i <= radius; i++)
        {
            float w = MathF.Exp(-(i * i) * inv2s2);
            k[i + radius] = w;
            sum += w;
        }
        for (int i = 0; i < len; i++)
            k[i] /= sum;
        return k;
    }

    private static float SignedPeriodicDelta(float y, float center, float period)
    {
        float d = y - center;
        float half = period * 0.5f;
        while (d > half) d -= period;
        while (d < -half) d += period;
        return d;
    }

    /// <summary>
    /// Mitchell-Netravali (B=1/3, C=1/3) bicubic sampling clamped to cell bounds: sharp but zero cubic ringing.
    /// </summary>
    private static void SampleMitchellInCell(
        RgbaImage img, int ox, int oy, int cw, int ch,
        float lx, float ly,
        out float r, out float g, out float b, out float a)
    {
        int x1 = (int)MathF.Floor(lx);
        int y1 = (int)MathF.Floor(ly);
        float tx = lx - x1;
        float ty = ly - y1;

        Span<int> xs = stackalloc int[4]
        {
            ox + Math.Clamp(x1 - 1, 0, cw - 1),
            ox + Math.Clamp(x1 + 0, 0, cw - 1),
            ox + Math.Clamp(x1 + 1, 0, cw - 1),
            ox + Math.Clamp(x1 + 2, 0, cw - 1),
        };
        Span<int> ys = stackalloc int[4]
        {
            oy + Math.Clamp(y1 - 1, 0, ch - 1),
            oy + Math.Clamp(y1 + 0, 0, ch - 1),
            oy + Math.Clamp(y1 + 1, 0, ch - 1),
            oy + Math.Clamp(y1 + 2, 0, ch - 1),
        };

        Span<float> wx = stackalloc float[4];
        Span<float> wy = stackalloc float[4];
        MitchellWeights(tx, wx);
        MitchellWeights(ty, wy);

        float sr = 0f, sg = 0f, sb = 0f, sa = 0f;
        for (int j = 0; j < 4; j++)
        {
            int rowOffset = ys[j] * img.W;
            float wj = wy[j];
            for (int i = 0; i < 4; i++)
            {
                float w = wj * wx[i];
                int idx = (rowOffset + xs[i]) * 4;
                sr += w * img.Pixels[idx + 0];
                sg += w * img.Pixels[idx + 1];
                sb += w * img.Pixels[idx + 2];
                sa += w * img.Pixels[idx + 3];
            }
        }

        r = Clamp01(sr / 255f);
        g = Clamp01(sg / 255f);
        b = Clamp01(sb / 255f);
        a = Clamp01(sa / 255f);
    }

    private static void MitchellWeights(float t, Span<float> w)
    {
        w[0] = Mitchell1D(1f + t);
        w[1] = Mitchell1D(t);
        w[2] = Mitchell1D(1f - t);
        w[3] = Mitchell1D(2f - t);
        float sum = w[0] + w[1] + w[2] + w[3];
        if (MathF.Abs(sum - 1f) > 1e-5f)
        {
            float inv = 1f / sum;
            w[0] *= inv; w[1] *= inv; w[2] *= inv; w[3] *= inv;
        }
    }

    private static float Mitchell1D(float x)
    {
        x = MathF.Abs(x);
        float x2 = x * x;
        float x3 = x2 * x;
        if (x < 1f)
            return (7f * x3 - 12f * x2 + 16f / 3f) / 6f;
        if (x < 2f)
            return (-7f / 3f * x3 + 12f * x2 - 20f * x + 32f / 3f) / 6f;
        return 0f;
    }

    private static unsafe RgbaImage DecodeStreamingTexToRgba(string texPath)
    {
        if (!File.Exists(texPath))
            throw new FileNotFoundException($"Streaming reference texture not found: {texPath}");

        using var fh = new FileHandler(texPath);
        var tex = new TexFile(fh);
        if (!tex.Read())
            throw new InvalidOperationException($"Failed to read TEX: {texPath}");

        tex.DecompressGDeflate((int level, Memory<byte> compressedBytes, Memory<byte> uncompressedBytes) =>
        {
            return GDeflate.Decompress(compressedBytes, uncompressedBytes);
        });

        using var ddsMem = new MemoryStream();
        using var ddsFh = new FileHandler(ddsMem);
        var dds = tex.ConvertToDDS(ddsFh, 0, 0, 1);
        dds.WriteTo(ddsFh, false);
        byte[] ddsBytes = ddsMem.ToArray();

        ScratchImage compressed = DirectXTex.CreateScratchImage();
        TexMetadata meta = default;
        fixed (byte* ptr = ddsBytes)
        {
            var hr = DirectXTex.LoadFromDDSMemory(ptr, (nuint)ddsBytes.Length, DDSFlags.None, ref meta, ref compressed);
            if (hr.IsFailure)
                throw new InvalidOperationException($"LoadFromDDSMemory failed for {texPath}: {hr}");
        }

        ScratchImage decompressed = DirectXTex.CreateScratchImage();
        // DXGI_FORMAT_R8G8B8A8_UNORM = 28
        var hr2 = DirectXTex.Decompress(compressed.GetImage(0, 0, 0), 28, ref decompressed);
        compressed.Release();
        if (hr2.IsFailure)
            throw new InvalidOperationException($"DirectXTex.Decompress failed for {texPath}: {hr2}");

        var img = decompressed.GetImage(0, 0, 0);
        int w = (int)img->Width;
        int h = (int)img->Height;
        int rowPitch = (int)img->RowPitch;
        byte* src = img->Pixels;

        byte[] pixels = new byte[w * h * 4];
        for (int y = 0; y < h; y++)
        {
            fixed (byte* dst = &pixels[y * w * 4])
            {
                Buffer.MemoryCopy(src + y * rowPitch, dst, w * 4, w * 4);
            }
        }
        decompressed.Release();

        Console.WriteLine($"  Decoded reference TEX: {Path.GetFileName(texPath)} ({w}x{h})");
        return new RgbaImage(w, h, pixels);
    }

    private static void ExportRgbaPng(byte[] rgba, string path)
    {
        using var img = new Image<Rgba32>(Width, Height);
        for (int y = 0; y < Height; y++)
        {
            for (int x = 0; x < Width; x++)
            {
                int i = (y * Width + x) * 4;
                img[x, y] = new Rgba32(rgba[i], rgba[i + 1], rgba[i + 2], rgba[i + 3]);
            }
        }
        img.SaveAsPng(path);
        Console.WriteLine($"  Exported PNG: {path}");
    }

    private static void ExportChannelsPng(byte[] rgba, string path)
    {
        int hw = Width / 2;
        int hh = Height / 2;
        using var img = new Image<Rgba32>(hw * 5, hh);
        for (int y = 0; y < hh; y++)
        {
            int sy = y * 2;
            for (int x = 0; x < hw; x++)
            {
                int sx = x * 2;
                int i = (sy * Width + sx) * 4;
                byte r = rgba[i + 0];
                byte g = rgba[i + 1];
                byte b = rgba[i + 2];
                byte a = rgba[i + 3];
                float af = a / 255f;
                img[x + hw * 0, y] = new Rgba32((byte)(r * af), (byte)(g * af), (byte)(b * af), 255);
                img[x + hw * 1, y] = new Rgba32(r, r, r, 255);
                img[x + hw * 2, y] = new Rgba32(g, g, g, 255);
                img[x + hw * 3, y] = new Rgba32(b, b, b, 255);
                img[x + hw * 4, y] = new Rgba32(a, a, a, 255);
            }
            if (y % 2 == 0)
            {
                for (int c = 1; c <= 4; c++)
                    img[hw * c - 1, y] = new Rgba32(0, 200, 255, 255);
            }
        }
        img.SaveAsPng(path);
        Console.WriteLine($"  Exported Channels PNG (RGB|R|G|B|A): {path}");
    }

    private static void ExportSeamCheck3xPng(byte[] rgba, string path)
    {
        int hw = Width / 2;
        int hh = Height / 2;
        using var img = new Image<Rgba32>(hw * 2, hh * 3);

        for (int tile = 0; tile < 3; tile++)
        {
            for (int y = 0; y < hh; y++)
            {
                int sy = y * 2;
                int dy = tile * hh + y;
                for (int x = 0; x < hw; x++)
                {
                    int sx = x * 2;
                    int i = (sy * Width + sx) * 4;
                    float r = rgba[i + 0] / 255f;
                    float g = rgba[i + 1] / 255f;
                    float b = rgba[i + 2] / 255f;
                    float a = rgba[i + 3] / 255f;

                    float bgR = 10f / 255f, bgG = 16f / 255f, bgB = 26f / 255f;
                    img[x, dy] = new Rgba32(
                        ToByte(bgR * (1f - a) + r * a),
                        ToByte(bgG * (1f - a) + g * a),
                        ToByte(bgB * (1f - a) + b * a),
                        255);

                    SimulateMainShader(r, g, b, a, 0f, bgR, bgG, bgB, out byte sr, out byte sg, out byte sb);
                    img[hw + x, dy] = new Rgba32(sr, sg, sb, 255);
                }
            }
        }

        for (int marker = 0; marker < 6; marker++)
        {
            img[marker, hh] = new Rgba32(255, 220, 0, 255);
            img[marker, hh * 2] = new Rgba32(255, 220, 0, 255);
            img[hw * 2 - 1 - marker, hh] = new Rgba32(255, 220, 0, 255);
            img[hw * 2 - 1 - marker, hh * 2] = new Rgba32(255, 220, 0, 255);
        }

        img.SaveAsPng(path);
        Console.WriteLine($"  Exported 3x Seam-Check PNG: {path}");
    }

    private static void ExportFadePreviewPng(byte[] rgba, string path)
    {
        int hw = Width / 2;
        int hh = Height / 2;
        float[] cutoffs = { 0.00f, 0.72f, 0.88f, 0.99f }; // 0%, ~50%, ~70%, ~86% lifetime Flags=3 (LowPass=1.15) erosion
        using var img = new Image<Rgba32>(hw * cutoffs.Length, hh);

        float bgR = 14f / 255f, bgG = 14f / 255f, bgB = 18f / 255f;
        for (int c = 0; c < cutoffs.Length; c++)
        {
            float cutoff = cutoffs[c];
            for (int y = 0; y < hh; y++)
            {
                int sy = y * 2;
                for (int x = 0; x < hw; x++)
                {
                    int sx = x * 2;
                    int i = (sy * Width + sx) * 4;
                    float r = rgba[i + 0] / 255f;
                    float g = rgba[i + 1] / 255f;
                    float b = rgba[i + 2] / 255f;
                    float a = rgba[i + 3] / 255f;

                    SimulateMainShader(r, g, b, a, cutoff, bgR, bgG, bgB, out byte sr, out byte sg, out byte sb);
                    img[c * hw + x, y] = new Rgba32(sr, sg, sb, 255);
                }
                if (c > 0 && y % 2 == 0)
                    img[c * hw, y] = new Rgba32(60, 80, 110, 255);
            }
        }

        img.SaveAsPng(path);
        Console.WriteLine($"  Exported 4-Stage Fade/Erosion Preview PNG: {path}");
    }

    private static void SimulateMainShader(
        float r, float g, float b, float a, float erosionCutoff,
        float bgR, float bgG, float bgB,
        out byte outR, out byte outG, out byte outB)
    {
        // AlphaCorrection Flags=3 LowPass=1.15 soft threshold erosion
        float effA = Clamp01((a * 1.15f - erosionCutoff) / MathF.Max(0.14f, 1.15f - erosionCutoff));
        effA = effA * effA * (3f - 2f * effA);

        float foamDrive = Clamp01(r * 1.4f + b * b * 0.75f);
        float cobaltDrive = Clamp01(b * 0.58f + g * 1.15f);

        float colR = cobaltDrive * 0.02f + foamDrive * 0.90f;
        float colG = cobaltDrive * 0.34f + foamDrive * 0.98f;
        float colB = cobaltDrive * 1.00f + foamDrive * 1.00f;

        float hdrR = 1f - MathF.Exp(-colR * 1.35f);
        float hdrG = 1f - MathF.Exp(-colG * 1.35f);
        float hdrB = 1f - MathF.Exp(-colB * 1.55f);

        outR = ToByte(Clamp01(bgR * (1f - effA) + hdrR * effA));
        outG = ToByte(Clamp01(bgG * (1f - effA) + hdrG * effA));
        outB = ToByte(Clamp01(bgB * (1f - effA) + hdrB * effA));
    }

    private static int Mod(int a, int m)
    {
        int r = a % m;
        return r < 0 ? r + m : r;
    }

    private static float Lerp(float a, float b, float t) => a + (b - a) * t;
    private static float Clamp01(float v) => v < 0f ? 0f : (v > 1f ? 1f : v);
    private static float SmoothStep(float e0, float e1, float x)
    {
        float t = Clamp01((x - e0) / (e1 - e0));
        return t * t * (3f - 2f * t);
    }
    private static byte ToByte(float v) => (byte)Math.Clamp((int)MathF.Round(v * 255f), 0, 255);
}
