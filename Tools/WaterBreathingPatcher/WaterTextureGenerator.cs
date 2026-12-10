using System;
using System.IO;
using GDeflateNet;
using Hexa.NET.DirectXTex;
using ReeLib;
using SixLabors.ImageSharp;
using SixLabors.ImageSharp.PixelFormats;

namespace WaterBreathingPatcher;

/// <summary>
/// Synthesizes 8 animated, 100% vertically seamless 256x1024 water-wave ribbon strips
/// packed side-by-side into a 2048x1024 atlas (RGBA8) directly from Capcom's high-res
/// fluid-simulation cells (11_loopwater_000_alba + 11_water_000_alba) with deep-blue
/// G-channel boost and 4px inter-strip alpha-0 borders.
/// </summary>
internal static class WaterTextureGenerator
{
    public const int StripCount = 8;
    public const int StripWidth = 256;
    public const int Width = StripCount * StripWidth; // 2048
    public const int Height = 1024;

    private const string LoopWaterStreamingTex =
        @"E:\Modding\WaterBreathingLS\Original_Extracts\natives\stm\streaming\art\vfx\texture\common\sequence\11_loopwater_000_alba.tex.241106027";
    private const string WaterStreamingTex =
        @"E:\Modding\WaterBreathingLS\Original_Extracts\natives\stm\streaming\art\vfx\texture\common\sequence\11_water_000_alba.tex.241106027";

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

        return rgba;
    }

    public static byte[] GenerateRgba()
    {
        var loopImg  = DecodeStreamingTexToRgba(LoopWaterStreamingTex);  // 1024x512, 16x4 grid (64 cells of 64x128)
        var waterImg = DecodeStreamingTexToRgba(WaterStreamingTex);      // 2048x2048, 8x8 grid (64 cells of 256x256)

        byte[] rgba = new byte[Width * Height * 4];

        // 1. Primary core stream: 12 overlapping 11_loopwater cells (16 cols x 4 rows)
        int[] loopFrames = { 2, 19, 37, 52, 9, 27, 43, 58, 14, 31, 47, 61 };
        float[] loopXOffsets = { -9f, 11f, -13f, 8f, -6f, 14f, -11f, 7f, -12f, 10f, -8f, 12f };
        float[] loopScalesW  = { 150f, 165f, 145f, 170f, 155f, 160f, 148f, 168f, 152f, 162f, 145f, 165f };
        float[] loopScalesH  = { 350f, 380f, 340f, 390f, 360f, 370f, 345f, 385f, 355f, 375f, 340f, 380f };

        // 2. Ultra-sharp splash & droplet accent layer: 8 cells from 11_water_000 (8 cols x 8 rows, 256x256 each)
        int[] waterFrames = { 11, 18, 25, 32, 14, 21, 28, 35 };
        float[] waterXOffsets = { -34f, 33f, -29f, 36f, -32f, 31f, -35f, 29f };

        for (int k = 0; k < StripCount; k++)
        {
            float[] accR = new float[StripWidth * Height];
            float[] accG = new float[StripWidth * Height];
            float[] accB = new float[StripWidth * Height];
            float[] accA = new float[StripWidth * Height];

            for (int i = 0; i < loopFrames.Length; i++)
            {
                int frame = (loopFrames[i] + k * 2) % 64;
                int col = frame % 16;
                int row = frame / 16;
                int cellW = loopImg.W / 16; // 64
                int cellH = loopImg.H / 4;  // 128

                float cy = (i + 0.5f) * (Height / (float)loopFrames.Length);
                float cx = StripWidth * 0.5f + loopXOffsets[i];
                bool flipX = (i % 2) == 1;

                StampCellPeriodic(
                    loopImg, col * cellW, row * cellH, cellW, cellH,
                    cx, cy, loopScalesW[i], loopScalesH[i], flipX,
                    weight: 1.0f, featherTopBottom: 0.14f,
                    accR, accG, accB, accA);
            }

            for (int i = 0; i < waterFrames.Length; i++)
            {
                int frame = 8 + Mod((waterFrames[i] - 8) + k, 37);
                int col = frame % 8;
                int row = frame / 8;
                int cellW = waterImg.W / 8; // 256
                int cellH = waterImg.H / 8; // 256

                float cy = (i + 0.25f) * (Height / (float)waterFrames.Length);
                float cx = StripWidth * 0.5f + waterXOffsets[i];
                bool flipX = (i % 2) == 0;

                StampCellPeriodic(
                    waterImg, col * cellW, row * cellH, cellW, cellH,
                    cx, cy, 120f, 260f, flipX,
                    weight: 0.92f, featherTopBottom: 0.12f,
                    accR, accG, accB, accA);
            }

            // 3. Finalize strip k into RGBA8 with crisp liquid silhouette, 4px inter-strip border fade & deep-blue G boost
            for (int y = 0; y < Height; y++)
            {
                for (int lx = 0; lx < StripWidth; lx++)
                {
                    int idx = y * StripWidth + lx;
                    float borderFade = SmoothStep(0f, 4f, lx) * SmoothStep(StripWidth - 1f, StripWidth - 5f, lx);

                    float a = Clamp01(accA[idx]) * borderFade;
                    a = Clamp01(a * SmoothStep(0.03f, 0.14f, a));

                    float rFinal = Clamp01(accR[idx]);
                    float bFinal = Clamp01(accB[idx]);
                    float gFinal = Clamp01(MathF.Max(Clamp01(accG[idx]), bFinal * 0.72f));

                    int dstX = k * StripWidth + lx;
                    int p = (y * Width + dstX) * 4;
                    rgba[p + 0] = ToByte(rFinal);
                    rgba[p + 1] = ToByte(gFinal);
                    rgba[p + 2] = ToByte(bFinal);
                    rgba[p + 3] = ToByte(a);
                }
            }
        }

        return rgba;
    }

    private static void StampCellPeriodic(
        RgbaImage src, int srcX, int srcY, int cellW, int cellH,
        float dstCx, float dstCy, float dstW, float dstH, bool flipX,
        float weight, float featherTopBottom,
        float[] accR, float[] accG, float[] accB, float[] accA)
    {
        int xStart = Math.Max(0, (int)MathF.Floor(dstCx - dstW * 0.5f));
        int xEnd   = Math.Min(StripWidth - 1, (int)MathF.Ceiling(dstCx + dstW * 0.5f));
        int yStart = (int)MathF.Floor(dstCy - dstH * 0.5f);
        int yEnd   = (int)MathF.Ceiling(dstCy + dstH * 0.5f);

        for (int dy = yStart; dy <= yEnd; dy++)
        {
            float v = (dy - (dstCy - dstH * 0.5f)) / dstH;
            if (v < 0f || v > 1f) continue;

            float vFeather = SmoothStep(0f, featherTopBottom, v) * SmoothStep(1f, 1f - featherTopBottom, v);
            int wrappedY = Mod(dy, Height);

            for (int dx = xStart; dx <= xEnd; dx++)
            {
                float u = (dx - (dstCx - dstW * 0.5f)) / dstW;
                if (u < 0f || u > 1f) continue;

                float uFeather = SmoothStep(0f, 0.06f, u) * SmoothStep(1f, 0.94f, u);
                float sampleU = flipX ? (1f - u) : u;

                float sx = srcX + sampleU * (cellW - 1);
                float sy = srcY + v * (cellH - 1);

                SampleBilinear(src, sx, sy, out float sr, out float sg, out float sb, out float sa);

                float effA = sa * vFeather * uFeather * weight;
                if (effA <= 0.002f) continue;

                int idx = wrappedY * StripWidth + dx;
                float prevA = accA[idx];
                if (effA > prevA)
                {
                    float blend = effA / (effA + prevA * 0.55f + 1e-5f);
                    accR[idx] = MathF.Max(accR[idx], sr) * 0.5f + Lerp(accR[idx], sr, blend) * 0.5f;
                    accG[idx] = Lerp(accG[idx], sg, blend);
                    accB[idx] = Lerp(accB[idx], sb, blend);
                    accA[idx] = MathF.Max(prevA, effA);
                }
                else
                {
                    float blend = effA / (prevA + effA + 1e-5f) * 0.45f;
                    accR[idx] = MathF.Max(accR[idx], sr * effA);
                    accG[idx] = Lerp(accG[idx], sg, blend);
                    accB[idx] = Lerp(accB[idx], sb, blend);
                }
            }
        }
    }

    private static void SampleBilinear(RgbaImage img, float fx, float fy, out float r, out float g, out float b, out float a)
    {
        int x0 = Math.Clamp((int)MathF.Floor(fx), 0, img.W - 1);
        int y0 = Math.Clamp((int)MathF.Floor(fy), 0, img.H - 1);
        int x1 = Math.Min(x0 + 1, img.W - 1);
        int y1 = Math.Min(y0 + 1, img.H - 1);
        float tx = fx - x0;
        float ty = fy - y0;

        int i00 = (y0 * img.W + x0) * 4;
        int i10 = (y0 * img.W + x1) * 4;
        int i01 = (y1 * img.W + x0) * 4;
        int i11 = (y1 * img.W + x1) * 4;

        r = Bilerp(img.Pixels[i00 + 0], img.Pixels[i10 + 0], img.Pixels[i01 + 0], img.Pixels[i11 + 0], tx, ty) / 255f;
        g = Bilerp(img.Pixels[i00 + 1], img.Pixels[i10 + 1], img.Pixels[i01 + 1], img.Pixels[i11 + 1], tx, ty) / 255f;
        b = Bilerp(img.Pixels[i00 + 2], img.Pixels[i10 + 2], img.Pixels[i01 + 2], img.Pixels[i11 + 2], tx, ty) / 255f;
        a = Bilerp(img.Pixels[i00 + 3], img.Pixels[i10 + 3], img.Pixels[i01 + 3], img.Pixels[i11 + 3], tx, ty) / 255f;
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
        using var img = new Image<Rgba32>(StripWidth * 4, Height);
        for (int y = 0; y < Height; y++)
        {
            for (int x = 0; x < StripWidth; x++)
            {
                int i = (y * Width + x) * 4;
                byte r = rgba[i + 0];
                byte g = rgba[i + 1];
                byte b = rgba[i + 2];
                byte a = rgba[i + 3];
                img[x + StripWidth * 0, y] = new Rgba32(r, r, r, 255);
                img[x + StripWidth * 1, y] = new Rgba32(g, g, g, 255);
                img[x + StripWidth * 2, y] = new Rgba32(b, b, b, 255);
                img[x + StripWidth * 3, y] = new Rgba32(a, a, a, 255);
            }
            if (y % 2 == 0)
            {
                img[StripWidth * 1 - 1, y] = new Rgba32(0, 200, 255, 255);
                img[StripWidth * 2 - 1, y] = new Rgba32(0, 200, 255, 255);
                img[StripWidth * 3 - 1, y] = new Rgba32(0, 200, 255, 255);
            }
        }
        img.SaveAsPng(path);
        Console.WriteLine($"  Exported Channels PNG: {path}");
    }

    private static void ExportSeamCheck3xPng(byte[] rgba, string path)
    {
        int hw = StripWidth;
        int hh = Height / 2;
        int[] strips = { 0, 4 };
        using var img = new Image<Rgba32>(hw * 4, hh * 3);

        for (int sIdx = 0; sIdx < strips.Length; sIdx++)
        {
            int stripX0 = strips[sIdx] * StripWidth;
            int colX0 = sIdx * hw * 2;
            for (int tile = 0; tile < 3; tile++)
            {
                for (int y = 0; y < hh; y++)
                {
                    int sy = y * 2;
                    int dy = tile * hh + y;
                    for (int x = 0; x < hw; x++)
                    {
                        int i = (sy * Width + (stripX0 + x)) * 4;
                        float r = rgba[i + 0] / 255f;
                        float g = rgba[i + 1] / 255f;
                        float b = rgba[i + 2] / 255f;
                        float a = rgba[i + 3] / 255f;

                        float bgR = 10f / 255f, bgG = 16f / 255f, bgB = 26f / 255f;
                        img[colX0 + x, dy] = new Rgba32(
                            ToByte(bgR * (1f - a) + r * a),
                            ToByte(bgG * (1f - a) + g * a),
                            ToByte(bgB * (1f - a) + b * a),
                            255);

                        // Simulated MHWilds shader: OceanDeepBlue (#0048E8) * G + OceanFoamWhite (#E0F8FF) * R
                        float simR = Clamp01(bgR + a * (0.00f * g + 0.88f * r * 1.15f));
                        float simG = Clamp01(bgG + a * (0.28f * g * 1.25f + 0.97f * r * 1.15f));
                        float simB = Clamp01(bgB + a * (0.91f * g * 1.25f + 1.00f * r * 1.15f));
                        img[colX0 + hw + x, dy] = new Rgba32(ToByte(simR), ToByte(simG), ToByte(simB), 255);
                    }
                }
            }
        }

        for (int marker = 0; marker < 6; marker++)
        {
            img[marker, hh] = new Rgba32(255, 220, 0, 255);
            img[marker, hh * 2] = new Rgba32(255, 220, 0, 255);
            img[hw * 4 - 1 - marker, hh] = new Rgba32(255, 220, 0, 255);
            img[hw * 4 - 1 - marker, hh * 2] = new Rgba32(255, 220, 0, 255);
        }

        img.SaveAsPng(path);
        Console.WriteLine($"  Exported 3x Seam-Check PNG (Strips 0 & 4): {path}");
    }

    private static float Bilerp(byte c00, byte c10, byte c01, byte c11, float tx, float ty)
    {
        float top = c00 + (c10 - c00) * tx;
        float bot = c01 + (c11 - c01) * tx;
        return top + (bot - top) * ty;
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
