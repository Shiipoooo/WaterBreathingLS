using System;
using System.Collections.Generic;
using System.IO;
using System.Numerics;
using GDeflateNet;
using Hexa.NET.DirectXTex;
using ReeLib;
using ReeLib.DDS;
using ReeLib.Tex;
using ReeLib.Uvs;

namespace WaterBreathingPatcher;

internal static class TexUvsBuilder
{
    public const string CustomTextureRelPath = "Art/VFX/Texture/Common/Sequence/11_wb_water_000_alba.tex";
    public const string CustomUvsRelPath     = "Art/VFX/UVS/Common/11_wb_water_000.uvs";

    public static unsafe void BuildAndVerifyTex(byte[] rgba, int width, int height, string outTexPath, List<string> failures)
    {
        Directory.CreateDirectory(Path.GetDirectoryName(outTexPath)!);

        // 1. Create RGBA8_UNORM_SRGB (DXGI_FORMAT_R8G8B8A8_UNORM_SRGB = 29) ScratchImage
        ScratchImage srcImg = DirectXTex.CreateScratchImage();
        var hr = srcImg.Initialize2D(29, (nuint)width, (nuint)height, 1, 1, CPFlags.None);
        if (hr.IsFailure)
            throw new InvalidOperationException($"ScratchImage.Initialize2D failed: {hr}");

        var baseImg = srcImg.GetImage(0, 0, 0);
        int rowPitch = (int)baseImg->RowPitch;
        byte* dstPtr = baseImg->Pixels;
        for (int y = 0; y < height; y++)
        {
            fixed (byte* srcPtr = &rgba[y * width * 4])
            {
                Buffer.MemoryCopy(srcPtr, dstPtr + y * rowPitch, rowPitch, width * 4);
            }
        }

        // 2. Generate mipmaps (all levels down to 1x1; DirectXTex levels=0 means full chain)
        ScratchImage mipChain = DirectXTex.CreateScratchImage();
        var srcMeta = srcImg.GetMetadata();
        hr = DirectXTex.GenerateMipMaps2(srcImg.GetImages(), srcImg.GetImageCount(), ref srcMeta, TexFilterFlags.Default, 0, ref mipChain);
        srcImg.Release();
        if (hr.IsFailure)
            throw new InvalidOperationException($"GenerateMipMaps2 failed: {hr}");

        // 3. Compress to BC7_UNORM_SRGB (99)
        ScratchImage compressed = DirectXTex.CreateScratchImage();
        var mipMeta = mipChain.GetMetadata();
        hr = DirectXTex.Compress2(mipChain.GetImages(), mipChain.GetImageCount(), ref mipMeta, 99, TexCompressFlags.Parallel, 0.5f, ref compressed);
        mipChain.Release();
        if (hr.IsFailure)
            throw new InvalidOperationException($"Compress2(BC7_UNORM_SRGB) failed: {hr}");

        // 4. Save to DDS memory buffer
        Blob ddsBlob = DirectXTex.CreateBlob();
        var compMeta = compressed.GetMetadata();
        hr = DirectXTex.SaveToDDSMemory2(compressed.GetImages(), compressed.GetImageCount(), ref compMeta, DDSFlags.None, ref ddsBlob);
        compressed.Release();
        if (hr.IsFailure)
            throw new InvalidOperationException($"SaveToDDSMemory failed: {hr}");

        byte[] ddsBytes = new byte[(int)ddsBlob.GetBufferSize()];
        fixed (byte* dst = ddsBytes)
        {
            Buffer.MemoryCopy(ddsBlob.GetBufferPointer(), dst, ddsBytes.Length, ddsBytes.Length);
        }
        ddsBlob.Release();

        // 5. Load DDS into REE-Lib TexFile, set MHWilds unstreamed flags (TexType2), and GDeflate-compress
        using var ddsMem = new MemoryStream(ddsBytes, writable: false);
        using var ddsFh = new FileHandler(ddsMem);
        var dds = new DDSFile(ddsFh);
        if (!dds.Read())
            throw new InvalidOperationException("Failed to read generated DDS buffer into REE-Lib DDSFile.");

        using var emptyMem = new MemoryStream();
        using var texFh = new FileHandler(emptyMem);
        var tex = new TexFile(texFh);
        tex.ChangeVersion("MHWILDS");
        tex.LoadDataFromDDS(dds);
        tex.Header.flags = TexFlags.TexType2; // Unstreamed! Matches 11_whitewater_000_alba.tex.241106027
        tex.Header.swizzleControl = -1;

        using (var outStream = File.Create(outTexPath))
        {
            tex.CompressGDeflate((Memory<byte> uncompressed, int level, FileHandler outputHandler) =>
            {
                using var owner = GDeflate.Compress(uncompressed, level, out int compSize);
                outputHandler.Stream.Write(owner.Memory.Span[..compSize]);
                return compSize;
            }, outStream);
        }

        long texSize = new FileInfo(outTexPath).Length;
        Console.WriteLine($"  Written TEX: {outTexPath} ({texSize} B)");

        // 6. Round-trip verify via REE-Lib TexFile + GDeflate decompression
        using var verifyFh = new FileHandler(outTexPath);
        var rt = new TexFile(verifyFh);
        if (!rt.Read())
        {
            failures.Add($"11_wb_water_000_alba.tex: Round-trip TexFile.Read() failed!");
            return;
        }
        if (rt.Header.version != 241106027)
            failures.Add($"11_wb_water_000_alba.tex: Version mismatch ({rt.Header.version} vs 241106027).");
        if (rt.Header.width != width || rt.Header.height != height)
            failures.Add($"11_wb_water_000_alba.tex: Dimensions mismatch ({rt.Header.width}x{rt.Header.height}).");
        if (rt.Header.format != DxgiFormat.BC7_UNORM_SRGB)
            failures.Add($"11_wb_water_000_alba.tex: Format mismatch ({rt.Header.format}).");
        if (rt.Header.flags != TexFlags.TexType2 || rt.Header.HasStreamingTexture)
            failures.Add($"11_wb_water_000_alba.tex: Flags mismatch ({rt.Header.flags}, HasStreaming={rt.Header.HasStreamingTexture}).");

        rt.DecompressGDeflate((int level, Memory<byte> compressedBytes, Memory<byte> uncompressedBytes) =>
        {
            return GDeflate.Decompress(compressedBytes, uncompressedBytes);
        });
        var mip0 = rt.GetMipMapData(0, 0);
        if (mip0.data.IsEmpty)
            failures.Add($"11_wb_water_000_alba.tex: Decompressed mip0 data is empty.");

        Console.WriteLine($"  TEX Round-trip OK: {rt.Header.width}x{rt.Header.height}, Format={rt.Header.format}, Flags={rt.Header.flags}, Mips={rt.Mips.Count}, Mip0={mip0.data.Length} B");
    }

    public static void BuildAndVerifyUvs(string outUvsPath, List<string> failures)
    {
        Directory.CreateDirectory(Path.GetDirectoryName(outUvsPath)!);

        using var mem = new MemoryStream();
        using var fh = new FileHandler(mem) { FileVersion = 8 };
        var uvs = new UvsFile(fh);
        uvs.Header.attributes = 1;
        uvs.Textures.Add(new TextureBlock
        {
            stateHolder = 0,
            texHandle1 = -1,
            texHandle2 = -1,
            texHandle3 = -1,
            path = CustomTextureRelPath,
        });
        var seq = new SequenceBlock();
        int patternCount = WaterTextureGenerator.StripCount; // 1 (full V=0..1 seamless macro-strand strip)
        if (patternCount != 1)
            failures.Add($"11_wb_water_000.uvs.8: Expected single seamless pattern (StripCount==1), got {patternCount}.");
        for (int k = 0; k < patternCount; k++)
        {
            float left = k / (float)patternCount;
            float right = (k + 1) / (float)patternCount;
            var pat = new UvsPattern
            {
                flags = 0,
                left = left,
                top = 0f,
                right = right,
                bottom = 1f,
                textureIndex = 0,
                cutoutUVCount = 4,
            };
            pat.cutoutUVs.Add(new Vector2(left, 0f));
            pat.cutoutUVs.Add(new Vector2(left, 1f));
            pat.cutoutUVs.Add(new Vector2(right, 1f));
            pat.cutoutUVs.Add(new Vector2(right, 0f));
            seq.patterns.Add(pat);
        }
        uvs.Sequences.Add(seq);

        using (var outStream = File.Create(outUvsPath))
        using (var writeFh = new FileHandler(outStream, outUvsPath) { FileVersion = 8 })
        {
            uvs.WriteTo(writeFh, false);
        }

        long uvsSize = new FileInfo(outUvsPath).Length;
        Console.WriteLine($"  Written UVS: {outUvsPath} ({uvsSize} B)");

        // Round-trip verify via REE-Lib UvsFile
        using var verifyFh = new FileHandler(outUvsPath);
        var rt = new UvsFile(verifyFh);
        if (!rt.Read())
        {
            failures.Add("11_wb_water_000.uvs.8: Round-trip UvsFile.Read() failed!");
            return;
        }
        if (rt.Textures.Count != 1 || rt.Textures[0].path != CustomTextureRelPath)
            failures.Add($"11_wb_water_000.uvs.8: Texture entry mismatch (Count={rt.Textures.Count}, Path='{rt.Textures.FirstOrDefault()?.path}').");
        if (rt.Sequences.Count != 1 || rt.Sequences[0].patterns.Count != patternCount)
        {
            failures.Add($"11_wb_water_000.uvs.8: Sequence/Pattern count mismatch (Seq={rt.Sequences.Count}, Pat={rt.Sequences.FirstOrDefault()?.patterns.Count}).");
            return;
        }

        byte[] rawUvs = File.ReadAllBytes(outUvsPath);
        for (int k = 0; k < patternCount; k++)
        {
            var p = rt.Sequences[0].patterns[k];
            float expLeft = k / (float)patternCount;
            float expRight = (k + 1) / (float)patternCount;
            if (Math.Abs(p.left - expLeft) > 1e-6f || p.top != 0f || Math.Abs(p.right - expRight) > 1e-6f || p.bottom != 1f || p.textureIndex != 0)
                failures.Add($"11_wb_water_000.uvs.8: Pattern[{k}] UV mismatch ({p.left},{p.top}..{p.right},{p.bottom}, tex={p.textureIndex}).");
            if (p.cutoutUVCount != 4 || p.cutoutUVs.Count != 4)
                failures.Add($"11_wb_water_000.uvs.8: Pattern[{k}] cutoutUVs mismatch (count={p.cutoutUVCount}, list={p.cutoutUVs.Count}).");

            int rawCutoutCount = BitConverter.ToInt32(rawUvs, (int)p.Start + 28);
            if (rawCutoutCount != 4)
                failures.Add($"11_wb_water_000.uvs.8: Pattern[{k}] raw cutoutUVCount={rawCutoutCount} (0x{rawCutoutCount:X8}) != 4 at offset 0x{p.Start + 28:X}!");
        }

        Console.WriteLine($"  UVS Round-trip OK: Textures={rt.Textures.Count} ('{rt.Textures[0].path}'), Sequences={rt.Sequences.Count}, Patterns={rt.Sequences[0].patterns.Count} (all cutoutUVCount==4), UV=0..1");
    }
}
