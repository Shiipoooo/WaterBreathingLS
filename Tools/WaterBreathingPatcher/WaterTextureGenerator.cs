using System;
using System.IO;
using SixLabors.ImageSharp;
using SixLabors.ImageSharp.PixelFormats;

namespace WaterBreathingPatcher;

/// <summary>
/// Deterministically generates a 100% vertically seamless 512x1024 water-wave ribbon texture
/// (RGBA8) tailored for MHWilds TypeRibbonParticle + RgbCommon, and exports PNG previews.
/// </summary>
internal static class WaterTextureGenerator
{
    public const int Width = 512;
    public const int Height = 1024;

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
        byte[] rgba = new byte[Width * Height * 4];

        for (int y = 0; y < Height; y++)
        {
            float v = y / (float)Height; // [0, 1) strictly periodic in y

            // Organic meandering centerline and breathing ribbon width (strictly periodic in v)
            float centerU = 0.50f
                + 0.032f * MathF.Sin(2f * MathF.PI * 1f * v + 0.4f)
                + 0.018f * MathF.Sin(2f * MathF.PI * 2f * v - 1.1f)
                + 0.010f * MathF.Cos(2f * MathF.PI * 3f * v + 0.7f);

            float halfWidth = 0.39f
                + 0.042f * MathF.Sin(2f * MathF.PI * 2f * v + 0.9f)
                + 0.024f * MathF.Cos(2f * MathF.PI * 3f * v - 0.5f)
                + 0.014f * MathF.Sin(2f * MathF.PI * 5f * v + 2.1f);

            for (int x = 0; x < Width; x++)
            {
                float u = x / (float)(Width - 1); // [0, 1] across ribbon width

                // 2-stage periodic domain warp (stretched vertically for flowing current)
                float warp1U = PeriodicFbm(u, v, 4, 2, 4, seed: 101) * 0.14f;
                float warp1V = PeriodicFbm(u + 0.37f, v, 4, 2, 4, seed: 202) * 0.10f;

                float wu = u + warp1U;
                float wv = Wrap01(v + warp1V);

                float warp2U = PeriodicFbm(wu, wv, 7, 4, 4, seed: 303) * 0.08f;
                float warp2V = PeriodicFbm(wu + 0.19f, wv, 7, 4, 4, seed: 404) * 0.06f;

                float fu = wu + warp2U;
                float fv = Wrap01(wv + warp2V);

                // --- Alpha (A): Unbroken vertical stream with organic wavy/splashing outer edges ---
                float distFromCenter = MathF.Abs(u - centerU);
                // Periodic edge perturbation so left/right edges ripple organically
                float edgeWave = PeriodicFbm(u * 1.4f + warp1U * 0.6f, v, 6, 6, 4, seed: 505) * 0.11f;
                float edgeWisps = PeriodicRidged(u * 1.8f + warp1U, v, 8, 8, 3, seed: 606);
                float effectiveDist = distFromCenter - edgeWave - edgeWisps * 0.045f;

                // Soft feathered outer edge, solid unbroken core
                float coreAlpha = 1f - SmoothStep(halfWidth * 0.55f, halfWidth + 0.07f, effectiveDist);
                // Keep central spine guaranteed unbroken (never drops below 0.86 near center)
                float spineBoost = 1f - SmoothStep(0.04f, 0.18f, distFromCenter);
                float alpha = MathF.Max(coreAlpha, spineBoost * 0.90f);

                // Strictly zero at horizontal UV borders (u=0, u=1) to prevent clamp streaking
                float borderFade = SmoothStep(0.0f, 0.045f, u) * SmoothStep(1.0f, 0.955f, u);
                alpha = Clamp01(alpha * borderFade);

                // --- Green (G): Deep-Blue / Ocean Wave Body ---
                float swell = PeriodicFbm(fu, fv, 5, 3, 5, seed: 707);
                float currentBands = 0.5f + 0.5f * MathF.Sin((fu * 14f + swell * 4.5f) * MathF.PI);
                float bodyNoise = 0.55f * (0.5f + 0.5f * swell) + 0.45f * currentBands;
                // Modulate slightly by core mask so outer wisps fade naturally
                float gVal = Clamp01((0.28f + 0.68f * bodyNoise) * (0.35f + 0.65f * alpha));

                // --- Red (R): Crisp Whitewater Foam Crests & Spray Filaments (not flat white!) ---
                float ridgeMain = PeriodicRidged(fu, fv, 7, 5, 4, seed: 808);
                float ridgeFine = PeriodicRidged(fu + 0.13f, fv, 14, 9, 3, seed: 909);
                float foamRaw = 0.62f * MathF.Pow(ridgeMain, 4.2f) + 0.38f * MathF.Pow(ridgeFine, 4.8f);

                // Subtle breaking foam filaments near outer wave shoulders (keep crisp & filamentous, not blotchy)
                float shoulder = SmoothStep(halfWidth * 0.45f, halfWidth * 0.88f, distFromCenter)
                               * (1f - SmoothStep(halfWidth * 0.88f, halfWidth + 0.06f, distFromCenter));
                float foam = Clamp01((foamRaw * 1.15f + shoulder * MathF.Pow(ridgeFine, 3.6f) * 0.36f) - 0.14f);
                foam = MathF.Pow(foam, 1.25f) * SmoothStep(0.06f, 0.38f, alpha);

                // --- Blue (B): Soft Density / Depth Modulation ---
                float depthNoise = 0.5f + 0.5f * PeriodicFbm(wu, wv, 3, 2, 3, seed: 1010);
                float bVal = Clamp01((0.22f + 0.68f * depthNoise) * (0.4f + 0.6f * spineBoost + 0.3f * alpha));

                int idx = (y * Width + x) * 4;
                rgba[idx + 0] = ToByte(foam);
                rgba[idx + 1] = ToByte(gVal);
                rgba[idx + 2] = ToByte(bVal);
                rgba[idx + 3] = ToByte(alpha);
            }
        }

        return rgba;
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
        // 4 panels side-by-side: R (Foam) | G (Wave Body) | B (Depth) | A (Alpha)
        using var img = new Image<Rgba32>(Width * 4, Height);
        for (int y = 0; y < Height; y++)
        {
            for (int x = 0; x < Width; x++)
            {
                int i = (y * Width + x) * 4;
                byte r = rgba[i + 0];
                byte g = rgba[i + 1];
                byte b = rgba[i + 2];
                byte a = rgba[i + 3];
                img[x + Width * 0, y] = new Rgba32(r, r, r, 255);
                img[x + Width * 1, y] = new Rgba32(g, g, g, 255);
                img[x + Width * 2, y] = new Rgba32(b, b, b, 255);
                img[x + Width * 3, y] = new Rgba32(a, a, a, 255);
            }
            // 1px cyan divider lines between panels
            if (y % 2 == 0)
            {
                img[Width * 1 - 1, y] = new Rgba32(0, 200, 255, 255);
                img[Width * 2 - 1, y] = new Rgba32(0, 200, 255, 255);
                img[Width * 3 - 1, y] = new Rgba32(0, 200, 255, 255);
            }
        }
        img.SaveAsPng(path);
        Console.WriteLine($"  Exported Channels PNG: {path}");
    }

    private static void ExportSeamCheck3xPng(byte[] rgba, string path)
    {
        // Half-scale (256x512) tiled 3x vertically -> 512x1536
        // Left (256x1536): Raw RGBA over dark background
        // Right (256x1536): Simulated Demon-Slayer Water-Breathing shader (Cobalt #0044FF * G + Foam #E6FAFF * R)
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

                    // Left: Raw RGBA composited on dark #0A101A
                    float bgR = 10f / 255f, bgG = 16f / 255f, bgB = 26f / 255f;
                    img[x, dy] = new Rgba32(
                        ToByte(bgR * (1f - a) + r * a),
                        ToByte(bgG * (1f - a) + g * a),
                        ToByte(bgB * (1f - a) + b * a),
                        255);

                    // Right: Simulated MHWilds shader: Cobalt (#0044FF) * G * 1.15 + Foam (#E6FAFF) * R * 1.25
                    float simR = Clamp01(bgR + a * (0.00f * g + 0.90f * r * 1.25f));
                    float simG = Clamp01(bgG + a * (0.27f * g * 1.25f + 0.98f * r * 1.25f));
                    float simB = Clamp01(bgB + a * (1.00f * g * 1.25f + 1.00f * r * 1.25f));
                    img[hw + x, dy] = new Rgba32(ToByte(simR), ToByte(simG), ToByte(simB), 255);
                }
            }
        }

        // Tiny 6px seam markers ONLY at the very outer 6 pixels on the left/right edges at y=hh and y=2*hh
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

    // --- Periodic 2D Gradient Noise (exact mathematical wrap in Y over periodY) ---
    private static float PeriodicFbm(float u, float v, int baseFreqU, int baseFreqV, int octaves, int seed)
    {
        float sum = 0f;
        float amp = 0.5f;
        float norm = 0f;
        int fu = baseFreqU;
        int fv = baseFreqV;
        for (int o = 0; o < octaves; o++)
        {
            sum += amp * PeriodicGradientNoise(u * fu, v * fv, fu * 4, fv, seed + o * 37);
            norm += amp;
            amp *= 0.5f;
            fu *= 2;
            fv *= 2;
        }
        return sum / norm;
    }

    private static float PeriodicRidged(float u, float v, int baseFreqU, int baseFreqV, int octaves, int seed)
    {
        float sum = 0f;
        float amp = 0.5f;
        float norm = 0f;
        int fu = baseFreqU;
        int fv = baseFreqV;
        for (int o = 0; o < octaves; o++)
        {
            float n = PeriodicGradientNoise(u * fu, v * fv, fu * 4, fv, seed + o * 53);
            float ridge = 1f - MathF.Abs(n);
            sum += amp * ridge * ridge;
            norm += amp;
            amp *= 0.5f;
            fu *= 2;
            fv *= 2;
        }
        return sum / norm;
    }

    private static float PeriodicGradientNoise(float x, float y, int periodX, int periodY, int seed)
    {
        int x0 = (int)MathF.Floor(x);
        int y0 = (int)MathF.Floor(y);
        float fx = x - x0;
        float fy = y - y0;

        int ix0 = Mod(x0, periodX);
        int ix1 = Mod(x0 + 1, periodX);
        int iy0 = Mod(y0, periodY);
        int iy1 = Mod(y0 + 1, periodY);

        float u = Fade(fx);
        float v = Fade(fy);

        float n00 = GradDot(ix0, iy0, fx, fy, seed);
        float n10 = GradDot(ix1, iy0, fx - 1f, fy, seed);
        float n01 = GradDot(ix0, iy1, fx, fy - 1f, seed);
        float n11 = GradDot(ix1, iy1, fx - 1f, fy - 1f, seed);

        float nx0 = Lerp(n00, n10, u);
        float nx1 = Lerp(n01, n11, u);
        return Lerp(nx0, nx1, v) * 1.41421356f;
    }

    private static float GradDot(int ix, int iy, float dx, float dy, int seed)
    {
        uint h = (uint)(ix * 374761393 + iy * 668265263 + seed * 1442695041);
        h = (h ^ (h >> 13)) * 1274126177u;
        h ^= h >> 16;
        float angle = (h & 0xFFFF) * (2f * MathF.PI / 65536f);
        return MathF.Cos(angle) * dx + MathF.Sin(angle) * dy;
    }

    private static int Mod(int a, int m)
    {
        int r = a % m;
        return r < 0 ? r + m : r;
    }

    private static float Wrap01(float v) => v - MathF.Floor(v);
    private static float Fade(float t) => t * t * t * (t * (t * 6f - 15f) + 10f);
    private static float Lerp(float a, float b, float t) => a + (b - a) * t;
    private static float Clamp01(float v) => v < 0f ? 0f : (v > 1f ? 1f : v);
    private static float SmoothStep(float e0, float e1, float x)
    {
        float t = Clamp01((x - e0) / (e1 - e0));
        return t * t * (3f - 2f * t);
    }
    private static byte ToByte(float v) => (byte)Math.Clamp((int)MathF.Round(v * 255f), 0, 255);
}
