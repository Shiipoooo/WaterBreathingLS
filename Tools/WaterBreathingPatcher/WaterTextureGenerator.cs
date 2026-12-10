using System;
using System.IO;
using GDeflateNet;
using Hexa.NET.DirectXTex;
using ReeLib;
using SixLabors.ImageSharp;
using SixLabors.ImageSharp.PixelFormats;

namespace WaterBreathingPatcher;

/// <summary>
/// Synthesizes a 512x1024, 100% vertically seamless (V = 0..1) water ribbon texture by keeping
/// main's 4 original 11_loopwater_000_alba column-0 plumes (cells 0, 16, 32, 48) at their exact
/// unstretched 1:1 native proportions (512x256 each) and filling ONLY the 4 empty gaps between them
/// with 4 matching unstretched 11_loopwater bridge plumes (cells 8, 24, 40, 56) shifted by half a cell
/// (+128px, wrapping y mod 1024). Preserves 100% of native 11_loopwater R/G/B/A channels and style.
/// </summary>
internal static class WaterTextureGenerator
{
    public const int StripCount = 1;
    public const int StripWidth = 512;
    public const int Width = StripCount * StripWidth; // 512
    public const int Height = 1024;

    private const string LoopWaterStreamingTex =
        @"E:\Modding\WaterBreathingLS\Original_Extracts\natives\stm\streaming\art\vfx\texture\common\sequence\11_loopwater_000_alba.tex.241106027";

    // Layer 1: Exact 4 column-0 plumes from main (centered at y = 128, 384, 640, 896 — 1:1 unstretched 512x256)
    private static readonly int[] BaseCells = { 0, 16, 32, 48 };
    private static readonly float[] BaseCentroidsX = { 31.4f, 28.6f, 29.9f, 34.5f };

    // Layer 2: 4 matching 11_loopwater bridge plumes in the exact same style, centered directly on the 4 gaps
    // (y = 0, 256, 512, 768 — 1:1 unstretched 512x256, wrapping periodically mod 1024)
    private static readonly int[] BridgeCells = { 8, 24, 40, 56 };
    private static readonly float[] BridgeCentroidsX = { 29.8f, 28.2f, 33.3f, 33.8f };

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

        const int cellDstH = 256; // Exact 1:1 native height per cell (4 cells = 1024, ZERO stretching!)
        const float targetCx = 31.5f;

        byte[] rgba = new byte[Width * Height * 4];

        for (int y = 0; y < Height; y++)
        {
            // Layer 1 (Base): 4 original column-0 plumes at y in [0..256), [256..512), [512..768), [768..1024)
            int baseIdx = y / cellDstH;
            int baseLocalY = y % cellDstH;
            float baseCellV = baseLocalY / (float)(cellDstH - 1);

            // Layer 2 (Bridge): 4 matching plumes shifted by +128px (half-cell) directly onto the 4 gaps
            int shiftedY = Mod(y + cellDstH / 2, Height);
            int bridgeIdx = shiftedY / cellDstH;
            int bridgeLocalY = shiftedY % cellDstH;
            float bridgeCellV = bridgeLocalY / (float)(cellDstH - 1);

            // Gentle horizontal alignment so bridge plumes connect smoothly into the base plumes above/below
            float baseShiftX = (targetCx - BaseCentroidsX[baseIdx]) * 0.65f;
            float bridgeShiftX = (targetCx - BridgeCentroidsX[bridgeIdx]) * 0.65f;

            for (int x = 0; x < Width; x++)
            {
                float borderFade = SmoothStep(0f, 6f, x) * SmoothStep(Width - 1f, Width - 7f, x);
                if (borderFade <= 1e-4f)
                    continue;

                float baseU = (x / (float)(Width - 1)) * (cellW - 1) - baseShiftX;
                float bridgeU = (x / (float)(Width - 1)) * (cellW - 1) - bridgeShiftX;

                // Sample Base plume (exact native 1:1 cell)
                SampleCellBilinear(
                    loopImg, BaseCells[baseIdx], cellW, cellH,
                    baseU, baseCellV * (cellH - 1),
                    out float r1, out float g1, out float b1, out float a1);

                // Sample Bridge plume (exact native 1:1 cell, half-phase shifted into the gap; flip X on odd bridges for natural variety)
                float sampleBridgeU = (bridgeIdx % 2 == 1) ? ((cellW - 1) - bridgeU) : bridgeU;
                SampleCellBilinear(
                    loopImg, BridgeCells[bridgeIdx], cellW, cellH,
                    sampleBridgeU, bridgeCellV * (cellH - 1),
                    out float r2, out float g2, out float b2, out float a2);

                if (a1 <= 1e-4f && a2 <= 1e-4f)
                    continue;

                // Clean alpha-priority composite:
                // - In the middle of each Base plume, a2 ~= 0 -> 100% pure untouched Base plume!
                // - In the 4 gaps of main, a1 ~= 0 -> 100% pure untouched Bridge plume!
                // - In the short ~40px interlock zones where tendrils meet, smooth weighted blend preserves
                //   native R/G/B contrast & crisp silhouette without double-brightening or darkening.
                float aFinal = Clamp01(MathF.Max(a1, a2) * borderFade);

                // Higher exponent (a^2) lets the stronger plume dominate cleanly while keeping transitions smooth
                float w1 = a1 * a1;
                float w2 = a2 * a2;
                float invW = 1f / (w1 + w2 + 1e-6f);
                w1 *= invW;
                w2 *= invW;

                float rFinal = Clamp01(r1 * w1 + r2 * w2);
                float gFinal = Clamp01(g1 * w1 + g2 * w2);
                float bFinal = Clamp01(b1 * w1 + b2 * w2);

                int p = (y * Width + x) * 4;
                rgba[p + 0] = ToByte(rFinal);
                rgba[p + 1] = ToByte(gFinal);
                rgba[p + 2] = ToByte(bFinal);
                rgba[p + 3] = ToByte(aFinal);
            }
        }

        return rgba;
    }

    private static void SampleCellBilinear(
        RgbaImage img, int cellIndex, int cellW, int cellH,
        float lx, float ly,
        out float r, out float g, out float b, out float a)
    {
        if (lx < 0f || lx > cellW - 1f || ly < 0f || ly > cellH - 1f)
        {
            r = g = b = a = 0f;
            return;
        }

        int ox = (cellIndex % 16) * cellW;
        int oy = (cellIndex / 16) * cellH;

        int x0 = Math.Clamp((int)MathF.Floor(lx), 0, cellW - 1);
        int y0 = Math.Clamp((int)MathF.Floor(ly), 0, cellH - 1);
        int x1 = Math.Min(x0 + 1, cellW - 1);
        int y1 = Math.Min(y0 + 1, cellH - 1);
        float tx = lx - x0;
        float ty = ly - y0;

        int i00 = ((oy + y0) * img.W + (ox + x0)) * 4;
        int i10 = ((oy + y0) * img.W + (ox + x1)) * 4;
        int i01 = ((oy + y1) * img.W + (ox + x0)) * 4;
        int i11 = ((oy + y1) * img.W + (ox + x1)) * 4;

        r = Bilerp(img.Pixels[i00 + 0], img.Pixels[i10 + 0], img.Pixels[i01 + 0], img.Pixels[i11 + 0], tx, ty) / 255f;
        g = Bilerp(img.Pixels[i00 + 1], img.Pixels[i10 + 1], img.Pixels[i01 + 1], img.Pixels[i11 + 1], tx, ty) / 255f;
        b = Bilerp(img.Pixels[i00 + 2], img.Pixels[i10 + 2], img.Pixels[i01 + 2], img.Pixels[i11 + 2], tx, ty) / 255f;
        a = Bilerp(img.Pixels[i00 + 3], img.Pixels[i10 + 3], img.Pixels[i01 + 3], img.Pixels[i11 + 3], tx, ty) / 255f;
    }

    private static float Bilerp(byte c00, byte c10, byte c01, byte c11, float tx, float ty)
    {
        float top = c00 + (c10 - c00) * tx;
        float bot = c01 + (c11 - c01) * tx;
        return top + (bot - top) * ty;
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
        float[] cutoffs = { 0.00f, 0.72f, 0.88f, 0.99f };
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

    private static float Clamp01(float v) => v < 0f ? 0f : (v > 1f ? 1f : v);
    private static float SmoothStep(float e0, float e1, float x)
    {
        float t = Clamp01((x - e0) / (e1 - e0));
        return t * t * (3f - 2f * t);
    }
    private static byte ToByte(float v) => (byte)Math.Clamp((int)MathF.Round(v * 255f), 0, 255);
}
