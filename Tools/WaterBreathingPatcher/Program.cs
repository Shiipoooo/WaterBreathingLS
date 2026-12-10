using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using ReeLib;
using ReeLib.Efx;
using ReeLib.Efx.Structs.Basic;
using ReeLib.Efx.Structs.Common;
using ReeLib.Efx.Structs.Field;
using ReeLib.Efx.Structs.Fluid;
using ReeLib.Efx.Structs.Main;
using ReeLib.Efx.Structs.Misc;
using ReeLib.Efx.Structs.Pt;
using ReeLib.Efx.Structs.Transforms;
using ReeLib.via;

namespace WaterBreathingPatcher;

internal static class Program
{
    private const string OriginalsDir =
        @"E:\Modding\WaterBreathingLS\Original_Extracts\natives\stm\art\vfx\effecteditor\weapon\it03";
    private const string ModBuildDir =
        @"E:\Modding\WaterBreathingLS\Mod_Build\natives\stm\art\vfx\effecteditor\weapon\it03";
    private const string PlEtcOrigDir =
        @"E:\Modding\WaterBreathingLS\Original_Extracts\natives\stm\art\vfx\effecteditor\player\pl_cm\pl_etc";
    private const string PlEtcBuildDir =
        @"E:\Modding\WaterBreathingLS\Mod_Build\natives\stm\art\vfx\effecteditor\player\pl_cm\pl_etc";

    private const string WaterUvsPath       = "Art/VFX/UVS/Common/11_cm_water_000.uvs";
    private const string WaterGpuUvsPath    = "Art/VFX/UVS/Common/11_cm_water_900.uvs";
    private const string CustomWaterUvsPath = TexUvsBuilder.CustomUvsRelPath;
    private const string TexturesWipDir     = @"E:\Modding\WaterBreathingLS\Textures_WIP";
    private const string CustomTexBuildPath =
        @"E:\Modding\WaterBreathingLS\Mod_Build\natives\stm\art\vfx\texture\common\sequence\11_wb_water_000_alba.tex.241106027";
    private const string CustomUvsBuildPath =
        @"E:\Modding\WaterBreathingLS\Mod_Build\natives\stm\art\vfx\uvs\common\11_wb_water_000.uvs.8";

    // Tier 1: Basic triangle/circle sleek blue water veil (11_pl_swordtrail_000 Group_4 = Longsword only)
    private static readonly Color BasicTrailColor    = Hex("#0088FFFF");
    private static readonly Color BasicTrailHead     = Hex("#80F4FFFF");
    private static readonly Color BasicTrailPlace1   = Hex("#0055FF88");
    private static readonly Color BasicTrailSpecular = Hex("#99F2FFFF");
    private static readonly Color BasicTrailSheet    = Hex("#0077FFFF");

    // Water-Breathing Palette (True Aquatic Ocean-Blue + Crisp Whitewater Foam, No Violet)
    private static readonly Color OceanDeepBlue    = Hex("#0048E8FF");
    private static readonly Color OceanMidBlue     = Hex("#0066FFFF");
    private static readonly Color OceanFoamCyan    = Hex("#80EEFFFF");
    private static readonly Color OceanFoamWhite   = Hex("#E0F8FFFF");
    private static readonly Color CobaltWaveBlue   = Hex("#0044FFFF");
    private static readonly Color DeepOceanBlue    = Hex("#0066FFFF");
    private static readonly Color BrightOcean      = Hex("#0088FFFF");
    private static readonly Color IceCyan          = Hex("#66ECFFFF");
    private static readonly Color FoamCyan         = Hex("#80F4FFFF");
    private static readonly Color FoamWhite        = Hex("#E6FAFFFF");
    private static readonly Color FilterIceTint    = Hex("#BFE8FFFF");

    // Polygon trail / distortion subtle water tints
    private static readonly Color TrailSpecular = Hex("#99EEFFFF");
    private static readonly Color TrailSheet    = Hex("#B8F0FFFF");

    // Spirit Gauge Blade & Body Aura (11_it03_000, 11_it03_003, 11_it03_004)
    private static readonly Color AuraWhiteStage  = Hex("#CCF4FFFF");
    private static readonly Color AuraYellowStage = Hex("#1AA3FFFF");
    private static readonly Color AuraRedStage    = Hex("#0055FFFF");
    private static readonly Color AuraRedImpact   = Hex("#00CCFFFF");

    private static int Main(string[] args)
    {
        if (args.Length > 0 && args[0] == "--tex-preview")
        {
            WaterTextureGenerator.GenerateAndExportPreviews(TexturesWipDir);
            return 0;
        }

        Directory.CreateDirectory(ModBuildDir);
        Directory.CreateDirectory(PlEtcBuildDir);

        Console.WriteLine("==========================================================================");
        Console.WriteLine("  MHWilds - Water-Breathing LS VFX Patcher (Seamless Custom Water v0.3)");
        Console.WriteLine("==========================================================================");

        var failures = new List<string>();

        Console.WriteLine("\n--- Building Custom Seamless Water Texture & UVS ---");
        byte[] rgba = WaterTextureGenerator.GenerateAndExportPreviews(TexturesWipDir);
        TexUvsBuilder.BuildAndVerifyTex(rgba, WaterTextureGenerator.Width, WaterTextureGenerator.Height, CustomTexBuildPath, failures);
        TexUvsBuilder.BuildAndVerifyUvs(CustomUvsBuildPath, failures);

        PatchAndVerify("11_it03_000.efx.5571972", Patch000, Verify000, failures);
        PatchAndVerify("11_it03_001.efx.5571972", Patch001, Verify001, failures);
        PatchAndVerify("11_it03_002.efx.5571972", Patch002, Verify002, failures);
        PatchAndVerify("11_it03_003.efx.5571972", Patch003, Verify003, failures);
        PatchAndVerify("11_it03_004.efx.5571972", Patch004, Verify004, failures);
        PatchAndVerify("11_it03_005.efx.5571972", Patch005, Verify005, failures);
        PatchAndVerify("11_it03_007.efx.5571972", Patch007, Verify007, failures);
        PatchAndVerify("11_it03_008.efx.5571972", Patch008, Verify008, failures);
        PatchAndVerify("11_it03_900.efx.5571972", Patch900, Verify900, failures);
        PatchAndVerifyInDir(PlEtcOrigDir, PlEtcBuildDir, "11_pl_swordtrail_000.efx.5571972", PatchSwordTrail, VerifySwordTrail, failures);

        Console.WriteLine("==========================================================================");
        if (failures.Count == 0)
        {
            Console.WriteLine("ALL 10 EFX + CUSTOM TEX/UVS BUILT, ROUND-TRIP VERIFIED & COLOR-AUDITED SUCCESSFULLY!");
            return 0;
        }

        Console.Error.WriteLine($"VERIFICATION FAILED ({failures.Count} error(s)):");
        foreach (var f in failures)
            Console.Error.WriteLine($"  - {f}");
        return 1;
    }

    private static void PatchAndVerify(
        string fileName,
        Action<EfxFile> patchAction,
        Action<EfxFile, List<string>> verifyAction,
        List<string> failures) =>
        PatchAndVerifyInDir(OriginalsDir, ModBuildDir, fileName, patchAction, verifyAction, failures);

    private static void PatchAndVerifyInDir(
        string srcDir,
        string dstDir,
        string fileName,
        Action<EfxFile> patchAction,
        Action<EfxFile, List<string>> verifyAction,
        List<string> failures)
    {
        string srcPath = Path.Combine(srcDir, fileName);
        string dstPath = Path.Combine(dstDir, fileName);

        Console.WriteLine($"\n--- Processing {fileName} ---");
        if (!File.Exists(srcPath))
        {
            failures.Add($"{fileName}: Source original not found at {srcPath}");
            return;
        }

        long origSize = new FileInfo(srcPath).Length;

        // 1. Read clean original
        using var readHandler = new FileHandler(srcPath);
        var efx = new EfxFile(readHandler);
        if (!efx.Read())
        {
            failures.Add($"{fileName}: Failed to read original EFX.");
            return;
        }

        int origEntries = efx.Entries.Count;
        int origActions = efx.Actions.Count;
        var origAttrCounts = efx.Entries.ToDictionary(e => e.name ?? "", e => e.Attributes.Count);

        // 2. Apply patches
        patchAction(efx);

        // 3. Write patched file to a fresh FileHandler/Stream (avoids trailing bytes when strings shrink)
        using (var outStream = File.Create(dstPath))
        using (var writeHandler = new FileHandler(outStream, dstPath))
        {
            efx.WriteTo(writeHandler, false);
        }
        long patchedSize = new FileInfo(dstPath).Length;
        Console.WriteLine($"  Written: {dstPath} ({origSize} B -> {patchedSize} B)");

        // 4. Round-trip verification via fresh EfxFile.Read()
        using var verifyHandler = new FileHandler(dstPath);
        var roundTrip = new EfxFile(verifyHandler);
        if (!roundTrip.Read())
        {
            failures.Add($"{fileName}: Round-trip EfxFile.Read() returned false!");
            return;
        }

        if (roundTrip.Header?.Version != EfxVersion.MHWilds)
            failures.Add($"{fileName}: Header version mismatch ({roundTrip.Header?.Version}).");
        if (roundTrip.Entries.Count != origEntries)
            failures.Add($"{fileName}: Entry count mismatch ({roundTrip.Entries.Count} vs {origEntries}).");
        if (roundTrip.Actions.Count != origActions)
            failures.Add($"{fileName}: Action count mismatch ({roundTrip.Actions.Count} vs {origActions}).");

        foreach (var entry in roundTrip.Entries)
        {
            if (fileName == "11_pl_swordtrail_000.efx.5571972" && entry.name == "4_PLG_trail")
                continue; // 4_PLG_trail intentionally swapped from Distortion-only PLG trail to TypeRibbonParticle
            if (origAttrCounts.TryGetValue(entry.name ?? "", out int expectedCount) && entry.Attributes.Count != expectedCount)
                failures.Add($"{fileName}: Entry '{entry.name}' attribute count mismatch ({entry.Attributes.Count} vs {expectedCount}).");
        }

        verifyAction(roundTrip, failures);
        AuditNoWarmRemnants(roundTrip, fileName, "", failures);
        Console.WriteLine($"  Round-trip OK: Version={roundTrip.Header?.Version}, Entries={roundTrip.Entries.Count}, Actions={roundTrip.Actions.Count}, Size={patchedSize} B");
    }

    // =========================================================================
    // 11_it03_000.efx.5571972 : Global Spirit-Gauge Blade Aura (White/Yellow/Red)
    // =========================================================================
    private static void Patch000(EfxFile efx)
    {
        var colorMap = new Dictionary<string, Color>
        {
            ["0_PLE_wep"]      = AuraWhiteStage,
            ["1_PLE_wep_IMP0"] = AuraWhiteStage,
            ["1_PLE_wep"]      = AuraYellowStage,
            ["1_PLE_wep_IMP"]  = AuraYellowStage,
            ["2_PLE_wep"]      = AuraRedStage,
            ["2_PLE_wep_IMP"]  = AuraRedImpact,
        };

        foreach (var (entryName, targetColor) in colorMap)
        {
            var entry = RequireEntry(efx, entryName);
            var noDraw = RequireAttr<EFXAttributeTypeNoDraw>(entry);
            var old = noDraw.Color;
            noDraw.Color = targetColor;
            Console.WriteLine($"  [{entryName}] TypeNoDraw.Color: {Fmt(old)} -> {Fmt(targetColor)}");
        }
    }

    private static void Verify000(EfxFile efx, List<string> failures)
    {
        AssertColor("0_PLE_wep",      RequireAttr<EFXAttributeTypeNoDraw>(RequireEntry(efx, "0_PLE_wep")).Color,      AuraWhiteStage,  "11_it03_000", failures);
        AssertColor("1_PLE_wep_IMP0", RequireAttr<EFXAttributeTypeNoDraw>(RequireEntry(efx, "1_PLE_wep_IMP0")).Color, AuraWhiteStage,  "11_it03_000", failures);
        AssertColor("1_PLE_wep",      RequireAttr<EFXAttributeTypeNoDraw>(RequireEntry(efx, "1_PLE_wep")).Color,      AuraYellowStage, "11_it03_000", failures);
        AssertColor("1_PLE_wep_IMP",  RequireAttr<EFXAttributeTypeNoDraw>(RequireEntry(efx, "1_PLE_wep_IMP")).Color,  AuraYellowStage, "11_it03_000", failures);
        AssertColor("2_PLE_wep",      RequireAttr<EFXAttributeTypeNoDraw>(RequireEntry(efx, "2_PLE_wep")).Color,      AuraRedStage,    "11_it03_000", failures);
        AssertColor("2_PLE_wep_IMP",  RequireAttr<EFXAttributeTypeNoDraw>(RequireEntry(efx, "2_PLE_wep_IMP")).Color,  AuraRedImpact,   "11_it03_000", failures);
    }

    // =========================================================================
    // 11_it03_001.efx.5571972 : Spirit Slash Sword Trails (Seamless Custom Water)
    // =========================================================================
    private static void Patch001(EfxFile efx)
    {
        // 0_ribbon (Group_0: Crimson Slash I-III / Spirit Blade I on Red Gauge — thick aquatic ocean stream)
        {
            var e = RequireEntry(efx, "0_ribbon");
            PatchUvSeq(e, CustomWaterUvsPath, seqMin: 0, seqMax: 1, patMin: 0, patMax: 8, playSpeed: 0.85f);
            PatchUvScroll(e, vScrollAdd: -0.036f, vScrollAddCoef: 0.965f, resetOffset: true);
            SetRibbonNodeBudget(e, 32);
            SetWaterDissolveFade(e, 1.20f);

            var t3d = RequireAttr<EFXAttributeTransform3D>(e);
            t3d.LocalPosition = new System.Numerics.Vector3(0f, 0f, -0.58f);

            var rp = RequireAttr<EFXAttributeTypeRibbonParticle>(e);
            rp.color1 = OceanMidBlue;
            rp.ukn22  = WithAlpha(OceanFoamCyan, 0x00); // Clean soft leading edge fade-in
            rp.ukn23  = OceanDeepBlue;
            rp.ukn24  = WithAlpha(OceanDeepBlue, 0x00); // Clean soft tail fade-out
            rp.ukn5   = 26f;
            rp.ukn12  = 1.22f;
            rp.ukn27  = 0.32f; // HeadScale
            rp.ukn29  = 0.32f; // ScalePlace2
            // Never touch rp.color4 (bitflag 5)

            var life = RequireAttr<EFXAttributeLife>(e);
            life.AppearFrame = new RangeI { r = 2, s = 2 };
            life.KeepFrame   = new RangeI { r = 4, s = 4 };
            life.VanishFrame = new RangeI { r = 48, s = 48 };

            var rgb = RequireAttr<EFXAttributeRgbCommon>(e);
            rgb.GreenChColor       = OceanDeepBlue;
            rgb.GreenChIntensity   = 4.8f;
            rgb.GreenChVanishFrame = new RangeI { r = 30, s = 0 };
            rgb.RedChColor         = OceanFoamWhite;
            rgb.RedChIntensity     = 5.2f;
            rgb.RedChAlphaToB      = 0.12f;
            rgb.RedChVanishFrame   = new RangeI { r = 48, s = 0 };

            Console.WriteLine($"  [0_ribbon] CustomWB 8-Pat UVS, Nodes=32, Width={rp.ukn12:F2}, Head={rp.ukn27:F2}, Tail={rp.ukn29:F2}, ukn5={rp.ukn5}, G@{rgb.GreenChIntensity}, R@{rgb.RedChIntensity}");
        }

        // Group_1/2 & Group_3: primary ocean-blue body (*_R) + crisp whitewater foam crest accent (*_G)
        PatchRibbonR(efx, "1_ribbon_R", nodes: 28, ukn5: 30f, width: 1.15f, posZ: 0f,     vanishFrame: 48, greenVanish: 32, gInt: 4.4f, rInt: 2.4f);
        PatchRibbonR(efx, "3_ribbon_R", nodes: 24, ukn5: 26f, width: 0.96f, posZ: -0.35f, vanishFrame: 38, greenVanish: 24, gInt: 4.0f, rInt: 2.0f);

        PatchRibbonG(efx, "1_ribbon_G", nodes: 28, ukn5: 18f, width: 0.95f, posZ: 0f,     vanishFrame: 40, rInt: 2.4f);
        PatchRibbonG(efx, "3_ribbon_G", nodes: 24, ukn5: 16f, width: 0.78f, posZ: -0.35f, vanishFrame: 34, rInt: 2.0f);

        // Group_4 (Spinning Crimson Slash / 80f Spirit Trail — thick ocean-blue single layer)
        {
            var e = RequireEntry(efx, "4_ribbon");
            PatchUvSeq(e, CustomWaterUvsPath, seqMin: 0, seqMax: 1, patMin: 0, patMax: 8, playSpeed: 0.75f);
            PatchUvScroll(e, vScrollAdd: -0.042f, vScrollAddCoef: 0.96f, resetOffset: true);
            SetRibbonNodeBudget(e, 28);
            SetWaterDissolveFade(e, 1.20f);

            var rp = RequireAttr<EFXAttributeTypeRibbonParticle>(e);
            rp.color1 = OceanMidBlue;
            rp.ukn22  = WithAlpha(OceanFoamCyan, 0x00);
            rp.ukn23  = OceanDeepBlue;
            rp.ukn24  = WithAlpha(OceanDeepBlue, 0x00);
            rp.ukn12  = 1.20f;
            rp.ukn27  = 0.32f;
            rp.ukn29  = 0.34f;
            // Never touch rp.color4 (bitflag 26)

            var rgb = RequireAttr<EFXAttributeRgbCommon>(e);
            rgb.GreenChColor       = OceanDeepBlue;
            rgb.GreenChIntensity   = 4.8f;
            rgb.GreenChVanishFrame = new RangeI { r = 54, s = 0 };
            rgb.RedChColor         = OceanFoamWhite;
            rgb.RedChIntensity     = 3.0f;
            rgb.RedChVanishFrame   = new RangeI { r = 74, s = 0 };

            Console.WriteLine($"  [4_ribbon] CustomWB 8-Pat UVS, Nodes=28, Width={rp.ukn12:F2}, Head={rp.ukn27:F2}, Tail={rp.ukn29:F2}, G={Fmt(rgb.GreenChColor)}@{rgb.GreenChIntensity}, R={Fmt(rgb.RedChColor)}@{rgb.RedChIntensity}");
        }

        PatchPlgTrail(RequireEntry(efx, "1_PLG_trail"), vanishFrame: null);
    }

    private static void PatchRibbonR(EfxFile efx, string name, uint nodes, float ukn5, float width, float posZ, int vanishFrame, int greenVanish, float gInt, float rInt)
    {
        var e = RequireEntry(efx, name);
        PatchUvSeq(e, CustomWaterUvsPath, seqMin: 0, seqMax: 1, patMin: 0, patMax: 8, playSpeed: 0.85f);
        PatchUvScroll(e, vScrollAdd: -0.034f, vScrollAddCoef: 0.965f, resetOffset: true);
        SetRibbonNodeBudget(e, nodes);
        SetWaterDissolveFade(e, 1.20f);

        if (Math.Abs(posZ) > 0.001f)
            RequireAttr<EFXAttributeTransform3D>(e).LocalPosition = new System.Numerics.Vector3(0f, 0f, posZ);

        var rp = RequireAttr<EFXAttributeTypeRibbonParticle>(e);
        rp.color1 = OceanDeepBlue;
        rp.ukn22  = WithAlpha(OceanDeepBlue, 0x00);
        rp.ukn23  = OceanDeepBlue;
        rp.ukn24  = WithAlpha(OceanDeepBlue, 0x00);
        rp.ukn5   = ukn5;
        rp.ukn12  = width;
        rp.ukn27  = 0.30f;
        rp.ukn29  = 0.30f;

        var life = RequireAttr<EFXAttributeLife>(e);
        life.AppearFrame = new RangeI { r = 2, s = 2 };
        life.KeepFrame   = new RangeI { r = 3, s = 3 };
        life.VanishFrame = new RangeI { r = vanishFrame, s = vanishFrame };

        var rgb = RequireAttr<EFXAttributeRgbCommon>(e);
        rgb.GreenChColor       = OceanDeepBlue;
        rgb.GreenChIntensity   = gInt;
        rgb.GreenChVanishFrame = new RangeI { r = greenVanish, s = 0 };
        rgb.RedChColor         = OceanFoamCyan;
        rgb.RedChIntensity     = rInt;
        rgb.RedChVanishFrame   = new RangeI { r = vanishFrame, s = 0 };

        Console.WriteLine($"  [{name}] CustomWB UVS, Nodes={nodes}, PosZ={posZ:F2}, Width={rp.ukn12:F2}, Life=2+3+{vanishFrame}f, ukn5={rp.ukn5}");
    }

    private static void PatchRibbonG(EfxFile efx, string name, uint nodes, float ukn5, float width, float posZ, int vanishFrame, float rInt)
    {
        var e = RequireEntry(efx, name);
        PatchUvSeq(e, CustomWaterUvsPath, seqMin: 0, seqMax: 1, patMin: 0, patMax: 8, playSpeed: 0.70f);
        if (e.Attributes.OfType<EFXAttributeUVScroll>().Any())
            PatchUvScroll(e, vScrollAdd: -0.026f, vScrollAddCoef: 0.98f, resetOffset: true);
        SetRibbonNodeBudget(e, nodes);
        SetWaterDissolveFade(e, 1.35f);

        if (Math.Abs(posZ) > 0.001f)
            RequireAttr<EFXAttributeTransform3D>(e).LocalPosition = new System.Numerics.Vector3(0f, 0f, posZ);

        var rp = RequireAttr<EFXAttributeTypeRibbonParticle>(e);
        rp.color1 = OceanFoamCyan;
        rp.ukn22  = WithAlpha(OceanFoamWhite, 0x00);
        rp.ukn23  = OceanFoamCyan;
        rp.ukn24  = WithAlpha(OceanFoamCyan, 0x00);
        rp.ukn5   = ukn5;
        rp.ukn12  = width;
        rp.ukn27  = 0.26f;
        rp.ukn29  = 0.24f;

        var life = RequireAttr<EFXAttributeLife>(e);
        life.AppearFrame = new RangeI { r = 2, s = 2 };
        life.KeepFrame   = new RangeI { r = 2, s = 2 };
        life.VanishFrame = new RangeI { r = vanishFrame, s = vanishFrame };

        var rgb = RequireAttr<EFXAttributeRgbCommon>(e);
        rgb.GreenChColor       = WithAlpha(OceanDeepBlue, 0x00);
        rgb.GreenChIntensity   = 0.5f;
        rgb.GreenChKeepFrame   = new RangeI { r = 2, s = 0 };
        rgb.GreenChVanishFrame = new RangeI { r = vanishFrame - 4, s = 0 };
        rgb.RedChColor         = OceanFoamWhite;
        rgb.RedChIntensity     = rInt;
        rgb.RedChVanishFrame   = new RangeI { r = vanishFrame, s = 0 };

        Console.WriteLine($"  [{name}] CustomWB FoamAccent, Nodes={nodes}, PosZ={posZ:F2}, Width={rp.ukn12:F2}, Life=2+2+{vanishFrame}f, ukn5={rp.ukn5}, R@{rInt}");
    }

    private static void Verify001(EfxFile efx, List<string> failures)
    {
        {
            var e = RequireEntry(efx, "0_ribbon");
            AssertUvSeq(e, CustomWaterUvsPath, 0, 1, 0, 8, 0.85f, "11_it03_001", failures);
            AssertUvScrollOffsetZero(e, "11_it03_001", failures);
            AssertRibbonNodeBudget(e, 32, "11_it03_001", failures);
            AssertWaterDissolveFade(e, 1.20f, "11_it03_001", failures);
            AssertFloat("0_ribbon.LocalPosition.Z", RequireAttr<EFXAttributeTransform3D>(e).LocalPosition.Z, -0.58f, "11_it03_001", failures);
            var rp = RequireAttr<EFXAttributeTypeRibbonParticle>(e);
            AssertFloat("0_ribbon.Width(ukn12)", rp.ukn12, 1.22f, "11_it03_001", failures);
            AssertFloat("0_ribbon.HeadScale(ukn27)", rp.ukn27, 0.32f, "11_it03_001", failures);
            AssertFloat("0_ribbon.ScalePlace2(ukn29)", rp.ukn29, 0.32f, "11_it03_001", failures);
            if (rp.color4 != 5) failures.Add($"11_it03_001[0_ribbon.color4]: must stay 5 (got {rp.color4}).");
            var life = RequireAttr<EFXAttributeLife>(e);
            AssertRangeI("0_ribbon.AppearFrame", life.AppearFrame, 2, 2, "11_it03_001", failures);
            AssertRangeI("0_ribbon.KeepFrame", life.KeepFrame, 4, 4, "11_it03_001", failures);
            AssertRangeI("0_ribbon.VanishFrame", life.VanishFrame, 48, 48, "11_it03_001", failures);
            var rgb = RequireAttr<EFXAttributeRgbCommon>(e);
            AssertFloat("0_ribbon.GreenChIntensity", rgb.GreenChIntensity, 4.8f, "11_it03_001", failures);
            AssertRangeI("0_ribbon.GreenChVanishFrame", rgb.GreenChVanishFrame, 30, 0, "11_it03_001", failures);
            AssertFloat("0_ribbon.RedChIntensity", rgb.RedChIntensity, 5.2f, "11_it03_001", failures);
            AssertRangeI("0_ribbon.RedChVanishFrame", rgb.RedChVanishFrame, 48, 0, "11_it03_001", failures);
        }
        {
            var e = RequireEntry(efx, "1_ribbon_R");
            AssertUvSeq(e, CustomWaterUvsPath, 0, 1, 0, 8, 0.85f, "11_it03_001", failures);
            AssertUvScrollOffsetZero(e, "11_it03_001", failures);
            AssertRibbonNodeBudget(e, 28, "11_it03_001", failures);
            AssertWaterDissolveFade(e, 1.20f, "11_it03_001", failures);
            var rp = RequireAttr<EFXAttributeTypeRibbonParticle>(e);
            AssertFloat("1_ribbon_R.Width(ukn12)", rp.ukn12, 1.15f, "11_it03_001", failures);
            AssertFloat("1_ribbon_R.ukn5", rp.ukn5, 30f, "11_it03_001", failures);
            AssertRangeI("1_ribbon_R.VanishFrame", RequireAttr<EFXAttributeLife>(e).VanishFrame, 48, 48, "11_it03_001", failures);
            var rgb = RequireAttr<EFXAttributeRgbCommon>(e);
            AssertFloat("1_ribbon_R.GreenChIntensity", rgb.GreenChIntensity, 4.4f, "11_it03_001", failures);
            AssertRangeI("1_ribbon_R.GreenChVanishFrame", rgb.GreenChVanishFrame, 32, 0, "11_it03_001", failures);
            AssertFloat("1_ribbon_R.RedChIntensity", rgb.RedChIntensity, 2.4f, "11_it03_001", failures);
        }
        {
            var e = RequireEntry(efx, "3_ribbon_R");
            AssertUvSeq(e, CustomWaterUvsPath, 0, 1, 0, 8, 0.85f, "11_it03_001", failures);
            AssertUvScrollOffsetZero(e, "11_it03_001", failures);
            AssertRibbonNodeBudget(e, 24, "11_it03_001", failures);
            AssertWaterDissolveFade(e, 1.20f, "11_it03_001", failures);
            var rp = RequireAttr<EFXAttributeTypeRibbonParticle>(e);
            AssertFloat("3_ribbon_R.Width(ukn12)", rp.ukn12, 0.96f, "11_it03_001", failures);
            AssertFloat("3_ribbon_R.ukn5", rp.ukn5, 26f, "11_it03_001", failures);
            AssertRangeI("3_ribbon_R.VanishFrame", RequireAttr<EFXAttributeLife>(e).VanishFrame, 38, 38, "11_it03_001", failures);
            var rgb = RequireAttr<EFXAttributeRgbCommon>(e);
            AssertFloat("3_ribbon_R.GreenChIntensity", rgb.GreenChIntensity, 4.0f, "11_it03_001", failures);
            AssertRangeI("3_ribbon_R.GreenChVanishFrame", rgb.GreenChVanishFrame, 24, 0, "11_it03_001", failures);
            AssertFloat("3_ribbon_R.RedChIntensity", rgb.RedChIntensity, 2.0f, "11_it03_001", failures);
        }
        {
            var e = RequireEntry(efx, "1_ribbon_G");
            AssertUvSeq(e, CustomWaterUvsPath, 0, 1, 0, 8, 0.70f, "11_it03_001", failures);
            AssertRibbonNodeBudget(e, 28, "11_it03_001", failures);
            AssertWaterDissolveFade(e, 1.35f, "11_it03_001", failures);
            var rp = RequireAttr<EFXAttributeTypeRibbonParticle>(e);
            AssertFloat("1_ribbon_G.Width(ukn12)", rp.ukn12, 0.95f, "11_it03_001", failures);
            AssertFloat("1_ribbon_G.ukn5", rp.ukn5, 18f, "11_it03_001", failures);
            AssertRangeI("1_ribbon_G.VanishFrame", RequireAttr<EFXAttributeLife>(e).VanishFrame, 40, 40, "11_it03_001", failures);
            AssertFloat("1_ribbon_G.RedChIntensity", RequireAttr<EFXAttributeRgbCommon>(e).RedChIntensity, 2.4f, "11_it03_001", failures);
        }
        {
            var e = RequireEntry(efx, "3_ribbon_G");
            AssertUvSeq(e, CustomWaterUvsPath, 0, 1, 0, 8, 0.70f, "11_it03_001", failures);
            AssertRibbonNodeBudget(e, 24, "11_it03_001", failures);
            AssertWaterDissolveFade(e, 1.35f, "11_it03_001", failures);
            var rp = RequireAttr<EFXAttributeTypeRibbonParticle>(e);
            AssertFloat("3_ribbon_G.Width(ukn12)", rp.ukn12, 0.78f, "11_it03_001", failures);
            AssertFloat("3_ribbon_G.ukn5", rp.ukn5, 16f, "11_it03_001", failures);
            AssertRangeI("3_ribbon_G.VanishFrame", RequireAttr<EFXAttributeLife>(e).VanishFrame, 34, 34, "11_it03_001", failures);
            AssertFloat("3_ribbon_G.RedChIntensity", RequireAttr<EFXAttributeRgbCommon>(e).RedChIntensity, 2.0f, "11_it03_001", failures);
        }
        {
            var e = RequireEntry(efx, "4_ribbon");
            AssertUvSeq(e, CustomWaterUvsPath, 0, 1, 0, 8, 0.75f, "11_it03_001", failures);
            AssertUvScrollOffsetZero(e, "11_it03_001", failures);
            AssertRibbonNodeBudget(e, 28, "11_it03_001", failures);
            AssertWaterDissolveFade(e, 1.20f, "11_it03_001", failures);
            var rp = RequireAttr<EFXAttributeTypeRibbonParticle>(e);
            AssertFloat("4_ribbon.Width(ukn12)", rp.ukn12, 1.20f, "11_it03_001", failures);
            if (rp.color4 != 26) failures.Add($"11_it03_001[4_ribbon.color4]: must stay 26 (got {rp.color4}).");
            var rgb = RequireAttr<EFXAttributeRgbCommon>(e);
            AssertFloat("4_ribbon.GreenChIntensity", rgb.GreenChIntensity, 4.8f, "11_it03_001", failures);
            AssertRangeI("4_ribbon.GreenChVanishFrame", rgb.GreenChVanishFrame, 54, 0, "11_it03_001", failures);
            AssertFloat("4_ribbon.RedChIntensity", rgb.RedChIntensity, 3.0f, "11_it03_001", failures);
            AssertRangeI("4_ribbon.RedChVanishFrame", rgb.RedChVanishFrame, 74, 0, "11_it03_001", failures);
        }
        VerifyPlgTrail(RequireEntry(efx, "1_PLG_trail"), "11_it03_001", "1_PLG_trail", null, failures);
    }

    // =========================================================================
    // 11_it03_002.efx.5571972 : Iai Spirit Slash Counter-Flash / Impact-Burst
    // =========================================================================
    private static void Patch002(EfxFile efx)
    {
        var child = GetEmbeddedEfx(efx, "ACT_PT");

        // Filter (RadialBlur subtle icy tint instead of pinkish-red #FFBFBFFF)
        {
            var e = RequireEntry(child, "Filter");
            var nd = RequireAttr<EFXAttributeTypeNoDraw>(e);
            nd.Color = FilterIceTint;
            Console.WriteLine($"  [ACT_PT -> Filter] TypeNoDraw.Color -> {Fmt(nd.Color)}");
        }

        // P_line (Horizontal counter slash beam -> deep-blue/cyan water jet)
        {
            var e = RequireEntry(child, "P_line");
            PatchUvSeq(e, WaterUvsPath, seqMin: 4, seqMax: 5, patMin: 10, patMax: 24, playSpeed: 1.15f);
            PatchUvScroll(e, vScrollAdd: -0.018f, vScrollAddCoef: 0.98f);

            var rl = RequireAttr<EFXAttributeTypeRibbonLength>(e);
            rl.Color       = DeepOceanBlue;
            rl.ColorRate   = 45f; // Original: 50f
            rl.HeadColor   = WithAlpha(FoamCyan, 0x00);
            rl.ColorPlace1 = FoamCyan;
            rl.ColorPlace2 = WithAlpha(CobaltWaveBlue, 0x00);

            var rgb = RequireAttr<EFXAttributeRgbCommon>(e);
            rgb.GreenChColor     = WithAlpha(CobaltWaveBlue, 0x80); // preserve original 0x80 alpha
            rgb.GreenChIntensity = 2.5f;
            rgb.RedChColor       = FoamWhite;
            rgb.RedChIntensity   = 8.0f; // Original: 10f

            Console.WriteLine($"  [ACT_PT -> P_line] UVS=water(4-5,10-24), Color={Fmt(rl.Color)}@{rl.ColorRate}, Place1={Fmt(rl.ColorPlace1)}");
        }

        // P_glow1 & P_glow2 (Ocean-blue & Ice-cyan flash glow, no red/magenta)
        {
            var e1 = RequireEntry(child, "P_glow1");
            var rl1 = RequireAttr<EFXAttributeTypeRibbonLength>(e1);
            rl1.Color     = WithAlpha(DeepOceanBlue, 0xBF); // preserve original 0xBF alpha
            rl1.ColorRate = 1.2f;
            Console.WriteLine($"  [ACT_PT -> P_glow1] Color={Fmt(rl1.Color)}@{rl1.ColorRate}");

            var e2 = RequireEntry(child, "P_glow2");
            var rl2 = RequireAttr<EFXAttributeTypeRibbonLength>(e2);
            rl2.Color     = FoamCyan;
            rl2.ColorRate = 8.0f; // Original: 10f
            Console.WriteLine($"  [ACT_PT -> P_glow2] Color={Fmt(rl2.Color)}@{rl2.ColorRate}");
        }

        // P_dist (Distortion subtle ice-blue specular)
        {
            var e = RequireEntry(child, "P_dist");
            var dist = RequireAttr<EFXAttributeDistortion>(e);
            dist.SpecularColor = TrailSpecular;
            Console.WriteLine($"  [ACT_PT -> P_dist] Distortion.SpecularColor={Fmt(dist.SpecularColor)}");
        }

        // GPUP (Flying GPU water droplets)
        {
            var e = RequireEntry(child, "GPUP");
            PatchUvSeq(e, WaterGpuUvsPath, seqMin: 0, seqMax: 1, patMin: 0, patMax: 1, playSpeed: 1.0f);
            var gpu = RequireAttr<EFXAttributeTypeGpuRibbonLength>(e);
            gpu.Color     = FoamCyan;
            gpu.ColorRate = 28f; // Original: 40f
            Console.WriteLine($"  [ACT_PT -> GPUP] UVS=water_900(0-1), Color={Fmt(gpu.Color)}@{gpu.ColorRate}");
        }
    }

    private static void Verify002(EfxFile efx, List<string> failures)
    {
        var child = GetEmbeddedEfx(efx, "ACT_PT");
        AssertColor("ACT_PT/Filter", RequireAttr<EFXAttributeTypeNoDraw>(RequireEntry(child, "Filter")).Color, FilterIceTint, "11_it03_002", failures);

        var pl = RequireEntry(child, "P_line");
        AssertUvSeq(pl, WaterUvsPath, 4, 5, 10, 24, 1.15f, "11_it03_002", failures);
        AssertColor("ACT_PT/P_line.Color", RequireAttr<EFXAttributeTypeRibbonLength>(pl).Color, DeepOceanBlue, "11_it03_002", failures);

        AssertColor("ACT_PT/P_glow1", RequireAttr<EFXAttributeTypeRibbonLength>(RequireEntry(child, "P_glow1")).Color, WithAlpha(DeepOceanBlue, 0xBF), "11_it03_002", failures);
        AssertColor("ACT_PT/P_glow2", RequireAttr<EFXAttributeTypeRibbonLength>(RequireEntry(child, "P_glow2")).Color, FoamCyan, "11_it03_002", failures);
        AssertColor("ACT_PT/P_dist.Spec", RequireAttr<EFXAttributeDistortion>(RequireEntry(child, "P_dist")).SpecularColor, TrailSpecular, "11_it03_002", failures);

        var gpu = RequireEntry(child, "GPUP");
        AssertUvSeq(gpu, WaterGpuUvsPath, 0, 1, 0, 1, 1.0f, "11_it03_002", failures);
        AssertColor("ACT_PT/GPUP.Color", RequireAttr<EFXAttributeTypeGpuRibbonLength>(gpu).Color, FoamCyan, "11_it03_002", failures);
    }

    // =========================================================================
    // 11_it03_003.efx.5571972 : Spirit Charge (3-Stage Aura + Weapon Loop)
    // =========================================================================
    private static void Patch003(EfxFile efx)
    {
        // INV_P_fire (Weapon swirling water loop on R_Wep)
        {
            var e = RequireEntry(efx, "INV_P_fire");
            PatchUvSeq(e, WaterUvsPath, seqMin: 2, seqMax: 5, patMin: 10, patMax: 24, playSpeed: 0.6f);
            var rgb = RequireAttr<EFXAttributeRgbCommon>(e);
            rgb.GreenChColor     = DeepOceanBlue;
            rgb.GreenChIntensity = 1.4f;
            rgb.RedChColor       = FoamCyan;
            rgb.RedChIntensity   = 1.6f;
            Console.WriteLine($"  [INV_P_fire] UVS=water(2-5), G={Fmt(rgb.GreenChColor)}@{rgb.GreenChIntensity}, R={Fmt(rgb.RedChColor)}@{rgb.RedChIntensity}");
        }

        // GPUP_loop (Swirling water droplets loop)
        {
            var e = RequireEntry(efx, "GPUP_loop");
            PatchUvSeq(e, WaterGpuUvsPath, seqMin: 0, seqMax: 1, patMin: 0, patMax: 1, playSpeed: 1.0f);
            var gpu = RequireAttr<EFXAttributeTypeGpuRibbonLength>(e);
            gpu.Color     = FoamCyan;
            gpu.ColorRate = 6.0f;
            Console.WriteLine($"  [GPUP_loop] UVS=water_900(0-1), Color={Fmt(gpu.Color)}@{gpu.ColorRate}");
        }

        // 3-Stage Body/Leg/IMP Emissives matching 11_it03_000
        var pleColors = new Dictionary<string, Color>
        {
            ["0_PLE_Body"] = AuraWhiteStage,
            ["0_PLE_Leg"]  = AuraWhiteStage,
            ["0_PLE_IMP"]  = AuraWhiteStage,
            ["1_PLE_Body"] = AuraYellowStage,
            ["1_PLE_Leg"]  = AuraYellowStage,
            ["1_PLE_IMP"]  = AuraYellowStage,
            ["2_PLE_Body"] = AuraRedStage,
            ["2_PLE_Leg"]  = AuraRedStage,
            ["2_PLE_IMP"]  = AuraRedImpact,
        };
        foreach (var (name, col) in pleColors)
        {
            var nd = RequireAttr<EFXAttributeTypeNoDraw>(RequireEntry(efx, name));
            nd.Color = col;
            Console.WriteLine($"  [{name}] TypeNoDraw.Color -> {Fmt(col)}");
        }

        // 2_P_fire (Stage 2 ribbon -> water stream)
        {
            var e = RequireEntry(efx, "2_P_fire");
            PatchUvSeq(e, WaterUvsPath, seqMin: 2, seqMax: 5, patMin: 10, patMax: 24, playSpeed: 1.0f);
            var rgb = RequireAttr<EFXAttributeRgbCommon>(e);
            rgb.GreenChColor     = CobaltWaveBlue;
            rgb.GreenChIntensity = 2.2f;
            rgb.RedChColor       = FoamCyan;
            rgb.RedChIntensity   = 1.6f;
            Console.WriteLine($"  [2_P_fire] UVS=water(2-5), G={Fmt(rgb.GreenChColor)}@{rgb.GreenChIntensity}, R={Fmt(rgb.RedChColor)}@{rgb.RedChIntensity}");
        }

        // 2_fire (Stage 2 billboard -> whitewater mist/spray)
        {
            var e = RequireEntry(efx, "2_fire");
            PatchUvSeq(e, WaterUvsPath, seqMin: 6, seqMax: 7, patMin: 0, patMax: 32, playSpeed: 0.85f);
            var rgb = RequireAttr<EFXAttributeRgbCommon>(e);
            rgb.GreenChColor     = DeepOceanBlue;
            rgb.GreenChIntensity = 1.5f;
            rgb.RedChColor       = FoamWhite;
            rgb.RedChIntensity   = 1.5f;
            Console.WriteLine($"  [2_fire] UVS=water(6-7), G={Fmt(rgb.GreenChColor)}@{rgb.GreenChIntensity}, R={Fmt(rgb.RedChColor)}@{rgb.RedChIntensity}");
        }

        // 2_glow
        {
            var bb = RequireAttr<EFXAttributeTypeBillboard3D>(RequireEntry(efx, "2_glow"));
            bb.Color = FoamCyan;
            Console.WriteLine($"  [2_glow] Color -> {Fmt(bb.Color)}");
        }

        // 2_GPUP (Stage 2 GPU water droplets)
        {
            var e = RequireEntry(efx, "2_GPUP");
            PatchUvSeq(e, WaterGpuUvsPath, seqMin: 0, seqMax: 1, patMin: 0, patMax: 1, playSpeed: 1.0f);
            var gbb = RequireAttr<EFXAttributeTypeGpuBillboard>(e);
            gbb.Color     = FoamCyan;
            gbb.ColorRate = 10f;
            Console.WriteLine($"  [2_GPUP] UVS=water_900(0-1), Color={Fmt(gbb.Color)}@{gbb.ColorRate}");
        }

        // 2_dist
        {
            var dist = RequireAttr<EFXAttributeDistortion>(RequireEntry(efx, "2_dist"));
            dist.SpecularColor = TrailSpecular;
            Console.WriteLine($"  [2_dist] Distortion.SpecularColor={Fmt(dist.SpecularColor)}");
        }
    }

    private static void Verify003(EfxFile efx, List<string> failures)
    {
        AssertUvSeq(RequireEntry(efx, "INV_P_fire"), WaterUvsPath, 2, 5, 10, 24, 0.6f, "11_it03_003", failures);
        AssertUvSeq(RequireEntry(efx, "GPUP_loop"), WaterGpuUvsPath, 0, 1, 0, 1, 1.0f, "11_it03_003", failures);
        AssertUvSeq(RequireEntry(efx, "2_P_fire"), WaterUvsPath, 2, 5, 10, 24, 1.0f, "11_it03_003", failures);
        AssertUvSeq(RequireEntry(efx, "2_fire"), WaterUvsPath, 6, 7, 0, 32, 0.85f, "11_it03_003", failures);
        AssertUvSeq(RequireEntry(efx, "2_GPUP"), WaterGpuUvsPath, 0, 1, 0, 1, 1.0f, "11_it03_003", failures);
        AssertColor("0_PLE_Body", RequireAttr<EFXAttributeTypeNoDraw>(RequireEntry(efx, "0_PLE_Body")).Color, AuraWhiteStage,  "11_it03_003", failures);
        AssertColor("1_PLE_Body", RequireAttr<EFXAttributeTypeNoDraw>(RequireEntry(efx, "1_PLE_Body")).Color, AuraYellowStage, "11_it03_003", failures);
        AssertColor("2_PLE_Body", RequireAttr<EFXAttributeTypeNoDraw>(RequireEntry(efx, "2_PLE_Body")).Color, AuraRedStage,    "11_it03_003", failures);
        AssertColor("2_glow",     RequireAttr<EFXAttributeTypeBillboard3D>(RequireEntry(efx, "2_glow")).Color, FoamCyan,       "11_it03_003", failures);
    }

    // =========================================================================
    // 11_it03_004.efx.5571972 : Spirit-Gauge Level-Up Body Aura & Water Droplets
    // =========================================================================
    private static void Patch004(EfxFile efx)
    {
        var pleColors = new Dictionary<string, Color>
        {
            ["0_PLE_Body"]     = AuraWhiteStage,
            ["0_PLE_Body_IMP"] = AuraWhiteStage,
            ["1_PLE_Body"]     = AuraYellowStage,
            ["1_PLE_Body_IMP"] = AuraYellowStage,
            ["2_PLE_Body"]     = AuraRedStage,
            ["2_PLE_Body_IMP"] = AuraRedImpact,
        };
        foreach (var (name, col) in pleColors)
        {
            var nd = RequireAttr<EFXAttributeTypeNoDraw>(RequireEntry(efx, name));
            nd.Color = col;
            Console.WriteLine($"  [{name}] TypeNoDraw.Color -> {Fmt(col)}");
        }

        var gpuSpecs = new (string Name, Color Color, float Rate)[]
        {
            ("0_GPUP", FoamWhite,       20f),
            ("1_GPUP", AuraYellowStage, 28f),
            ("2_GPUP", DeepOceanBlue,   34f),
        };
        foreach (var (name, col, rate) in gpuSpecs)
        {
            var e = RequireEntry(efx, name);
            PatchUvSeq(e, WaterGpuUvsPath, seqMin: 0, seqMax: 1, patMin: 0, patMax: 1, playSpeed: 1.0f);
            var gpu = RequireAttr<EFXAttributeTypeGpuRibbonLength>(e);
            gpu.Color     = col;
            gpu.ColorRate = rate;
            Console.WriteLine($"  [{name}] UVS=water_900(0-1), Color={Fmt(col)}@{rate}");
        }
    }

    private static void Verify004(EfxFile efx, List<string> failures)
    {
        AssertColor("0_PLE_Body",     RequireAttr<EFXAttributeTypeNoDraw>(RequireEntry(efx, "0_PLE_Body")).Color,     AuraWhiteStage,  "11_it03_004", failures);
        AssertColor("1_PLE_Body",     RequireAttr<EFXAttributeTypeNoDraw>(RequireEntry(efx, "1_PLE_Body")).Color,     AuraYellowStage, "11_it03_004", failures);
        AssertColor("2_PLE_Body",     RequireAttr<EFXAttributeTypeNoDraw>(RequireEntry(efx, "2_PLE_Body")).Color,     AuraRedStage,    "11_it03_004", failures);
        AssertColor("2_PLE_Body_IMP", RequireAttr<EFXAttributeTypeNoDraw>(RequireEntry(efx, "2_PLE_Body_IMP")).Color, AuraRedImpact,   "11_it03_004", failures);

        foreach (var (name, col) in new[] { ("0_GPUP", FoamWhite), ("1_GPUP", AuraYellowStage), ("2_GPUP", DeepOceanBlue) })
        {
            var e = RequireEntry(efx, name);
            AssertUvSeq(e, WaterGpuUvsPath, 0, 1, 0, 1, 1.0f, "11_it03_004", failures);
            AssertColor($"{name}.Color", RequireAttr<EFXAttributeTypeGpuRibbonLength>(e).Color, col, "11_it03_004", failures);
        }
    }

    // =========================================================================
    // 11_it03_005.efx.5571972 : Delayed Multi-Hit Air Slashes (Finalized Upgrade)
    // =========================================================================
    private static void Patch005(EfxFile efx)
    {
        var specs = new (string ActionName, string RibbonName, string TrailName, float ColorRate)[]
        {
            ("0_ACT_PT",   "0_P",   "0_PLG_trail",   95f),
            ("1_ACT_PT",   "1_P",   "1_PLG_trail",   95f),
            ("234_ACT_PT", "234_P", "234_PLG_trail", 68f),
        };

        foreach (var (actName, ribName, trailName, colorRate) in specs)
        {
            var childEfx = GetEmbeddedEfx(efx, actName);

            var rib = RequireEntry(childEfx, ribName);
            PatchUvSeq(rib, WaterUvsPath, seqMin: 2, seqMax: 5, patMin: 10, patMax: 24, playSpeed: 1.15f);
            PatchUvScroll(rib, vScrollAdd: -0.018f, vScrollAddCoef: 0.98f);

            var rf = RequireAttr<EFXAttributeTypeRibbonFollow>(rib);
            rf.Color       = DeepOceanBlue;
            rf.HeadColor   = WithAlpha(FoamWhite, 0x00);
            rf.ColorPlace1 = FoamCyan;
            rf.ColorPlace2 = WithAlpha(CobaltWaveBlue, 0x00);
            rf.ColorRate   = colorRate;
            rf.SizeScalar  = new ReeLib.via.Range { r = 0f, s = 0.72f };

            var life = RequireAttr<EFXAttributeLife>(rib);
            life.KeepFrame   = new RangeI { r = 3, s = 3 };
            life.VanishFrame = new RangeI { r = 24, s = 24 };

            var rgb = RequireAttr<EFXAttributeRgbCommon>(rib);
            rgb.GreenChColor       = CobaltWaveBlue;
            rgb.GreenChIntensity   = 1.9f;
            rgb.GreenChKeepFrame   = new RangeI { r = 3, s = 0 };
            rgb.GreenChVanishFrame = new RangeI { r = 22, s = 0 };
            rgb.RedChColor         = FoamWhite;
            rgb.RedChIntensity     = 2.4f;
            rgb.RedChKeepFrame     = new RangeI { r = 3, s = 0 };
            rgb.RedChVanishFrame   = new RangeI { r = 22, s = 0 };

            Console.WriteLine($"  [{actName} -> {ribName}] SizeScalar=0..{rf.SizeScalar.s:F2}, Life=5+3+{life.VanishFrame.r}f, Rate={rf.ColorRate}");
            PatchPlgTrail(RequireEntry(childEfx, trailName), vanishFrame: 16);
        }
    }

    private static void Verify005(EfxFile efx, List<string> failures)
    {
        var specs = new (string ActionName, string RibbonName, string TrailName, float ColorRate)[]
        {
            ("0_ACT_PT",   "0_P",   "0_PLG_trail",   95f),
            ("1_ACT_PT",   "1_P",   "1_PLG_trail",   95f),
            ("234_ACT_PT", "234_P", "234_PLG_trail", 68f),
        };

        foreach (var (actName, ribName, trailName, expectedRate) in specs)
        {
            var childEfx = GetEmbeddedEfx(efx, actName);
            var rib = RequireEntry(childEfx, ribName);
            AssertUvSeq(rib, WaterUvsPath, 2, 5, 10, 24, 1.15f, "11_it03_005", failures);
            var rf = RequireAttr<EFXAttributeTypeRibbonFollow>(rib);
            AssertColor($"{actName}/{ribName}.Color", rf.Color, DeepOceanBlue, "11_it03_005", failures);
            AssertFloat($"{actName}/{ribName}.ColorRate", rf.ColorRate, expectedRate, "11_it03_005", failures);
            AssertFloat($"{actName}/{ribName}.SizeScalar", rf.SizeScalar.s, 0.72f, "11_it03_005", failures);
            AssertRangeI($"{actName}/{ribName}.VanishFrame", RequireAttr<EFXAttributeLife>(rib).VanishFrame, 24, 24, "11_it03_005", failures);
            VerifyPlgTrail(RequireEntry(childEfx, trailName), "11_it03_005", $"{actName}/{trailName}", 16, failures);
        }
    }

    // =========================================================================
    // 11_it03_007.efx.5571972 : Body Emissive + Spray Burst
    // =========================================================================
    private static void Patch007(EfxFile efx)
    {
        RequireAttr<EFXAttributeTypeNoDraw>(RequireEntry(efx, "1_PLE_Body")).Color = BrightOcean;
        RequireAttr<EFXAttributeTypeNoDraw>(RequireEntry(efx, "1_PLE_Leg")).Color  = AuraYellowStage;

        var glow = RequireAttr<EFXAttributeTypeBillboard3D>(RequireEntry(efx, "glow"));
        glow.Color = WithAlpha(IceCyan, 0xBF); // preserve original 0xBF alpha

        var fire = RequireEntry(efx, "fire");
        PatchUvSeq(fire, WaterUvsPath, seqMin: 6, seqMax: 7, patMin: 0, patMax: 32, playSpeed: 1.0f);
        var rgb = RequireAttr<EFXAttributeRgbCommon>(fire);
        rgb.GreenChColor     = DeepOceanBlue;
        rgb.GreenChIntensity = 4.0f; // Original: 5f
        rgb.RedChColor       = FoamWhite;
        rgb.RedChIntensity   = 2.2f;

        var dist = RequireAttr<EFXAttributeDistortion>(RequireEntry(efx, "dist"));
        dist.SpecularColor = TrailSpecular;

        Console.WriteLine($"  [1_PLE_Body/Leg] {Fmt(BrightOcean)} / {Fmt(AuraYellowStage)}, [glow] {Fmt(glow.Color)}, [fire] UVS=water(6-7)");
    }

    private static void Verify007(EfxFile efx, List<string> failures)
    {
        AssertColor("1_PLE_Body", RequireAttr<EFXAttributeTypeNoDraw>(RequireEntry(efx, "1_PLE_Body")).Color, BrightOcean, "11_it03_007", failures);
        AssertColor("1_PLE_Leg",  RequireAttr<EFXAttributeTypeNoDraw>(RequireEntry(efx, "1_PLE_Leg")).Color,  AuraYellowStage, "11_it03_007", failures);
        AssertColor("glow",       RequireAttr<EFXAttributeTypeBillboard3D>(RequireEntry(efx, "glow")).Color,  WithAlpha(IceCyan, 0xBF), "11_it03_007", failures);
        AssertUvSeq(RequireEntry(efx, "fire"), WaterUvsPath, 6, 7, 0, 32, 1.0f, "11_it03_007", failures);
        AssertColor("dist.Spec",  RequireAttr<EFXAttributeDistortion>(RequireEntry(efx, "dist")).SpecularColor, TrailSpecular, "11_it03_007", failures);
    }

    // =========================================================================
    // 11_it03_008.efx.5571972 : Spirit Release Slash Finisher (80f Trail + CamShake)
    // =========================================================================
    private static void Patch008(EfxFile efx)
    {
        var child = GetEmbeddedEfx(efx, "ACT_PT");

        var rib = RequireEntry(child, "ribbon");
        PatchUvSeq(rib, CustomWaterUvsPath, seqMin: 0, seqMax: 1, patMin: 0, patMax: 8, playSpeed: 0.75f);
        SetWaterDissolveFade(rib, 1.20f);

        var rp = RequireAttr<EFXAttributeTypeRibbonParticle>(rib);
        rp.color1 = OceanDeepBlue;
        rp.ukn5   = 20f;
        rp.ukn12  = 1.08f;
        rp.ukn22  = WithAlpha(OceanFoamCyan, 0x00);
        rp.ukn23  = OceanDeepBlue;
        rp.ukn24  = WithAlpha(OceanDeepBlue, 0x00);
        rp.ukn29  = 0.36f;

        var rgb = RequireAttr<EFXAttributeRgbCommon>(rib);
        rgb.GreenChColor     = OceanDeepBlue;
        rgb.GreenChIntensity = 5.2f;
        rgb.RedChColor       = OceanFoamWhite;
        rgb.RedChIntensity   = 2.8f;

        Console.WriteLine($"  [ACT_PT -> ribbon] CustomWB 8-Pat UVS, Width={rp.ukn12:F2}, ukn5={rp.ukn5}, G={Fmt(rgb.GreenChColor)}@{rgb.GreenChIntensity}, R={Fmt(rgb.RedChColor)}@{rgb.RedChIntensity}");
        PatchPlgTrail(RequireEntry(child, "PLG_trail"), vanishFrame: null);
    }

    private static void Verify008(EfxFile efx, List<string> failures)
    {
        var child = GetEmbeddedEfx(efx, "ACT_PT");
        var rib = RequireEntry(child, "ribbon");
        AssertUvSeq(rib, CustomWaterUvsPath, 0, 1, 0, 8, 0.75f, "11_it03_008", failures);
        AssertWaterDissolveFade(rib, 1.20f, "11_it03_008", failures);
        var rp = RequireAttr<EFXAttributeTypeRibbonParticle>(rib);
        AssertColor("ACT_PT/ribbon.color1", rp.color1, OceanDeepBlue, "11_it03_008", failures);
        AssertFloat("ACT_PT/ribbon.Width(ukn12)", rp.ukn12, 1.08f, "11_it03_008", failures);
        var rgb = RequireAttr<EFXAttributeRgbCommon>(rib);
        AssertFloat("ACT_PT/ribbon.GreenChIntensity", rgb.GreenChIntensity, 5.2f, "11_it03_008", failures);
        AssertFloat("ACT_PT/ribbon.RedChIntensity", rgb.RedChIntensity, 2.8f, "11_it03_008", failures);
        VerifyPlgTrail(RequireEntry(child, "PLG_trail"), "11_it03_008", "ACT_PT/PLG_trail", null, failures);
    }

    // =========================================================================
    // 11_it03_900.efx.5571972 : Weapon Gimmick / Blade Scrape Water Sparks
    // =========================================================================
    private static void Patch900(EfxFile efx)
    {
        var elec = RequireEntry(efx, "0_elec");
        PatchUvSeq(elec, WaterUvsPath, seqMin: 2, seqMax: 5, patMin: 10, patMax: 24, playSpeed: 1.5f);
        var rgb = RequireAttr<EFXAttributeRgbCommon>(elec);
        rgb.GreenChColor     = DeepOceanBlue;
        rgb.GreenChIntensity = 5.0f;
        rgb.RedChColor       = FoamCyan;
        rgb.RedChIntensity   = 18.0f; // Tuned from 30f

        var g0 = RequireEntry(efx, "0_GPUP");
        PatchUvSeq(g0, WaterGpuUvsPath, seqMin: 0, seqMax: 1, patMin: 0, patMax: 1, playSpeed: 1.0f);
        var gr0 = RequireAttr<EFXAttributeTypeGpuRibbonLength>(g0);
        gr0.Color     = FoamCyan;
        gr0.ColorRate = 6.0f;

        var g1 = RequireEntry(efx, "1_GPUP");
        PatchUvSeq(g1, WaterGpuUvsPath, seqMin: 0, seqMax: 1, patMin: 0, patMax: 1, playSpeed: 1.0f);
        var gr1 = RequireAttr<EFXAttributeTypeGpuRibbonLength>(g1);
        gr1.Color     = FoamWhite;
        gr1.ColorRate = 6.0f;

        Console.WriteLine($"  [0_elec] UVS=water(2-5), [0_GPUP] water_900 {Fmt(gr0.Color)}, [1_GPUP] water_900 {Fmt(gr1.Color)}");
    }

    private static void Verify900(EfxFile efx, List<string> failures)
    {
        AssertUvSeq(RequireEntry(efx, "0_elec"), WaterUvsPath, 2, 5, 10, 24, 1.5f, "11_it03_900", failures);
        var g0 = RequireEntry(efx, "0_GPUP");
        AssertUvSeq(g0, WaterGpuUvsPath, 0, 1, 0, 1, 1.0f, "11_it03_900", failures);
        AssertColor("0_GPUP.Color", RequireAttr<EFXAttributeTypeGpuRibbonLength>(g0).Color, FoamCyan, "11_it03_900", failures);
        var g1 = RequireEntry(efx, "1_GPUP");
        AssertUvSeq(g1, WaterGpuUvsPath, 0, 1, 0, 1, 1.0f, "11_it03_900", failures);
        AssertColor("1_GPUP.Color", RequireAttr<EFXAttributeTypeGpuRibbonLength>(g1).Color, FoamWhite, "11_it03_900", failures);
    }

    // =========================================================================
    // 11_pl_swordtrail_000.efx.5571972 : Tier 1 Blue Water Veil (ONLY Group_4 = LS)
    // =========================================================================
    private static void PatchSwordTrail(EfxFile efx)
    {
        // 4_PLG_trail originally uses a Refraction/Distortion-only shader (invisible color).
        // Replace ONLY 4_PLG_trail's attributes (Group_4 = Longsword only!) with a clean
        // TypeRibbonParticle cloned from original 11_it03_001's 0_ribbon shader, tuned to a
        // thin, sleek translucent blue veil (like vanilla Crimson Slash in blue!).
        // 0_PLG_trail & 1_PLG_trail (other weapons) stay 100% untouched!
        using var srcFh = new FileHandler(Path.Combine(OriginalsDir, "11_it03_001.efx.5571972"));
        var src001 = new EfxFile(srcFh);
        if (!src001.Read())
            throw new InvalidOperationException("Failed to read 11_it03_001 original as ribbon template.");

        var template = RequireEntry(src001, "0_ribbon");
        var e = RequireEntry(efx, "4_PLG_trail");

        e.Attributes.Clear();
        e.Attributes.AddRange(template.Attributes);

        // Configure sleek Tier-1 thin blue water veil (Custom seamless 8-pattern Water-Breathing texture)
        PatchUvSeq(e, CustomWaterUvsPath, seqMin: 0, seqMax: 1, patMin: 0, patMax: 8, playSpeed: 0.85f);
        PatchUvScroll(e, vScrollAdd: -0.030f, vScrollAddCoef: 0.965f, resetOffset: true);
        SetRibbonNodeBudget(e, 24);
        SetWaterDissolveFade(e, 1.20f);

        RequireAttr<EFXAttributeTransform3D>(e).LocalPosition = new System.Numerics.Vector3(0f, 0f, -0.35f);

        var rp = RequireAttr<EFXAttributeTypeRibbonParticle>(e);
        rp.color1 = OceanMidBlue;
        rp.ukn22  = WithAlpha(OceanFoamCyan, 0x00);
        rp.ukn23  = OceanDeepBlue;
        rp.ukn24  = WithAlpha(OceanDeepBlue, 0x00);
        rp.ukn5   = 18f;
        rp.ukn12  = 0.50f;
        rp.ukn27  = 0.25f; // HeadScale
        rp.ukn29  = 0.22f; // ScalePlace2
        // Never touch rp.color4 (bitflag 5)

        var life = RequireAttr<EFXAttributeLife>(e);
        life.AppearFrame = new RangeI { r = 1, s = 1 };
        life.KeepFrame   = new RangeI { r = 2, s = 2 };
        life.VanishFrame = new RangeI { r = 24, s = 24 };

        var rgb = RequireAttr<EFXAttributeRgbCommon>(e);
        rgb.GreenChColor       = OceanDeepBlue;
        rgb.GreenChIntensity   = 2.8f;
        rgb.GreenChVanishFrame = new RangeI { r = 15, s = 0 };
        rgb.RedChColor         = OceanFoamCyan;
        rgb.RedChIntensity     = 3.2f;
        rgb.RedChAlphaToB      = 0.10f;
        rgb.RedChVanishFrame   = new RangeI { r = 24, s = 0 };

        Console.WriteLine($"  [4_PLG_trail] Tier-1 LS ribbon veil: CustomWB 8-Pat UVS, Nodes=24, PosZ=-0.35, Width=0.50, Life=1+2+24f, ukn5=18");
    }

    private static void VerifySwordTrail(EfxFile efx, List<string> failures)
    {
        var e = RequireEntry(efx, "4_PLG_trail");
        AssertUvSeq(e, CustomWaterUvsPath, 0, 1, 0, 8, 0.85f, "11_pl_swordtrail_000", failures);
        AssertUvScrollOffsetZero(e, "11_pl_swordtrail_000", failures);
        AssertRibbonNodeBudget(e, 24, "11_pl_swordtrail_000", failures);
        AssertWaterDissolveFade(e, 1.20f, "11_pl_swordtrail_000", failures);
        var rp = RequireAttr<EFXAttributeTypeRibbonParticle>(e);
        AssertColor("4_PLG_trail.color1", rp.color1, OceanMidBlue, "11_pl_swordtrail_000", failures);
        AssertFloat("4_PLG_trail.Width(ukn12)", rp.ukn12, 0.50f, "11_pl_swordtrail_000", failures);
        AssertFloat("4_PLG_trail.HeadScale(ukn27)", rp.ukn27, 0.25f, "11_pl_swordtrail_000", failures);
        AssertFloat("4_PLG_trail.ScalePlace2(ukn29)", rp.ukn29, 0.22f, "11_pl_swordtrail_000", failures);
        if (rp.color4 != 5) failures.Add($"11_pl_swordtrail_000[4_PLG_trail.color4]: must stay 5 (got {rp.color4}).");
        var life = RequireAttr<EFXAttributeLife>(e);
        AssertRangeI("4_PLG_trail.AppearFrame", life.AppearFrame, 1, 1, "11_pl_swordtrail_000", failures);
        AssertRangeI("4_PLG_trail.KeepFrame", life.KeepFrame, 2, 2, "11_pl_swordtrail_000", failures);
        AssertRangeI("4_PLG_trail.VanishFrame", life.VanishFrame, 24, 24, "11_pl_swordtrail_000", failures);
        var rgb = RequireAttr<EFXAttributeRgbCommon>(e);
        AssertRangeI("4_PLG_trail.GreenChVanishFrame", rgb.GreenChVanishFrame, 15, 0, "11_pl_swordtrail_000", failures);
        AssertRangeI("4_PLG_trail.RedChVanishFrame", rgb.RedChVanishFrame, 24, 0, "11_pl_swordtrail_000", failures);
        // Ensure other weapon trails stay untouched (#FFFFFFFF)
        AssertColor("0_PLG_trail.Color", RequireAttr<EFXAttributeTypePolygonTrail>(RequireEntry(efx, "0_PLG_trail")).Color, Hex("#FFFFFFFF"), "11_pl_swordtrail_000", failures);
        AssertColor("1_PLG_trail.Color", RequireAttr<EFXAttributeTypePolygonTrail>(RequireEntry(efx, "1_PLG_trail")).Color, Hex("#FFFFFFFF"), "11_pl_swordtrail_000", failures);
    }

    // =========================================================================
    // Helpers & Automated Remnant Audit
    // =========================================================================
    private static void PatchPlgTrail(EFXEntry e, int? vanishFrame)
    {
        var rw = RequireAttr<EFXAttributeRgbWater>(e);
        rw.SpecularColor     = TrailSpecular;
        rw.SheetColor        = TrailSheet;
        rw.SpecularIntensity = 1.15f;

        var dist = e.Attributes.OfType<EFXAttributeDistortion>().FirstOrDefault();
        if (dist != null)
            dist.SpecularColor = TrailSpecular;

        if (vanishFrame.HasValue)
        {
            var life = RequireAttr<EFXAttributeLife>(e);
            life.VanishFrame = new RangeI { r = vanishFrame.Value, s = vanishFrame.Value };
        }

        Console.WriteLine($"  [{e.name}] RgbWater Specular={Fmt(rw.SpecularColor)}@{rw.SpecularIntensity}, Sheet={Fmt(rw.SheetColor)}" +
                          (vanishFrame.HasValue ? $", VanishFrame={vanishFrame.Value}f" : ""));
    }

    private static void VerifyPlgTrail(EFXEntry e, string file, string label, int? expVanish, List<string> failures)
    {
        var rw = RequireAttr<EFXAttributeRgbWater>(e);
        AssertColor($"{label}.Specular", rw.SpecularColor, TrailSpecular, file, failures);
        AssertColor($"{label}.Sheet",    rw.SheetColor,    TrailSheet,    file, failures);
        AssertFloat($"{label}.SpecularInt", rw.SpecularIntensity, 1.15f, file, failures);
        if (expVanish.HasValue)
            AssertRangeI($"{label}.VanishFrame", RequireAttr<EFXAttributeLife>(e).VanishFrame, expVanish.Value, expVanish.Value, file, failures);
    }

    private static void AuditNoWarmRemnants(EfxFile efx, string file, string prefix, List<string> failures)
    {
        foreach (var entry in efx.Entries)
        {
            foreach (var attr in entry.Attributes)
            {
                foreach (var f in attr.GetType().GetFields(BindingFlags.Public | BindingFlags.Instance))
                {
                    if (f.FieldType != typeof(Color)) continue;
                    var c = (Color)f.GetValue(attr)!;
                    // Flag any warm red/orange/pink/magenta color where R clearly dominates B
                    if (c.R > 180 && c.R > c.B + 40)
                        failures.Add($"{file}[{prefix}{entry.name}.{attr.GetType().Name}.{f.Name}]: Warm color remnant detected ({Fmt(c)})!");
                }
            }
        }
        foreach (var act in efx.Actions)
        {
            foreach (var pe in act.Attributes.OfType<EFXAttributePlayEmitter>())
            {
                if (pe.efxrData != null)
                    AuditNoWarmRemnants(pe.efxrData, file, $"{prefix}{act.name}/", failures);
            }
        }
    }

    private static void PatchUvSeq(EFXEntry entry, string uvsPath, int seqMin, int seqMax, int patMin, int patMax, float playSpeed)
    {
        var uvs = RequireAttr<EFXAttributeUVSequence>(entry);
        uvs.UVSPath    = uvsPath;
        uvs.SequenceNo = new RangeI { r = seqMin, s = seqMax };
        uvs.PatternNo  = new RangeI { r = patMin, s = patMax };
        uvs.PlaySpeed  = new ReeLib.via.Range { r = playSpeed, s = playSpeed };
    }

    private static void PatchUvScroll(EFXEntry entry, float vScrollAdd, float vScrollAddCoef, bool resetOffset = false)
    {
        var scr = RequireAttr<EFXAttributeUVScroll>(entry);
        scr.vScrollAdd     = new ReeLib.via.Range { r = 0f, s = vScrollAdd };
        scr.vScrollAddCoef = new ReeLib.via.Range { r = 0f, s = vScrollAddCoef };
        if (resetOffset)
            scr.vScrollOffset = new ReeLib.via.Range { r = 0f, s = 0f };
    }

    private static void SetRibbonNodeBudget(EFXEntry entry, uint nodes)
    {
        var sp = RequireAttr<EFXAttributeSpawn>(entry);
        sp.MaxParticles     = nodes;
        sp.ParticleInterval = nodes;
        var rp = RequireAttr<EFXAttributeTypeRibbonParticle>(entry);
        rp.ukn15 = BitConverter.Int32BitsToSingle((int)nodes);
    }

    private static void SetWaterDissolveFade(EFXEntry entry, float lowPass)
    {
        var alpha = RequireAttr<EFXAttributeAlphaCorrection>(entry);
        alpha.Flags      = 3; // Organic alpha-dissolve/erosion over lifetime
        alpha.LowPass    = lowPass;
        alpha.HighPass   = 1.0f;
        alpha.CurveConst = 0.0f;
    }

    private static void AssertRibbonNodeBudget(EFXEntry entry, uint expectedNodes, string file, List<string> failures)
    {
        var sp = RequireAttr<EFXAttributeSpawn>(entry);
        var rp = RequireAttr<EFXAttributeTypeRibbonParticle>(entry);
        int ukn15Int = BitConverter.SingleToInt32Bits(rp.ukn15);
        if (sp.MaxParticles != expectedNodes || sp.ParticleInterval != expectedNodes || ukn15Int != (int)expectedNodes)
            failures.Add($"{file}[{entry.name}]: Ribbon node budget mismatch (Max={sp.MaxParticles}, Int={sp.ParticleInterval}, ukn15={ukn15Int} vs {expectedNodes}).");
    }

    private static void AssertWaterDissolveFade(EFXEntry entry, float expectedLowPass, string file, List<string> failures)
    {
        var alpha = RequireAttr<EFXAttributeAlphaCorrection>(entry);
        if (alpha.Flags != 3)
            failures.Add($"{file}[{entry.name}]: AlphaCorrection.Flags mismatch ({alpha.Flags} vs 3).");
        AssertFloat($"{entry.name}.AlphaCorrection.LowPass", alpha.LowPass, expectedLowPass, file, failures);
        AssertFloat($"{entry.name}.AlphaCorrection.HighPass", alpha.HighPass, 1.0f, file, failures);
        AssertFloat($"{entry.name}.AlphaCorrection.CurveConst", alpha.CurveConst, 0.0f, file, failures);
    }

    private static void AssertUvScrollOffsetZero(EFXEntry entry, string file, List<string> failures)
    {
        var scr = RequireAttr<EFXAttributeUVScroll>(entry);
        AssertFloat($"{entry.name}.vScrollOffset.r", scr.vScrollOffset.r, 0f, file, failures);
        AssertFloat($"{entry.name}.vScrollOffset.s", scr.vScrollOffset.s, 0f, file, failures);
    }

    private static EfxFile GetEmbeddedEfx(EfxFile parent, string actionName)
    {
        var act = parent.Actions.FirstOrDefault(a => a.name == actionName)
            ?? throw new InvalidOperationException($"Action '{actionName}' not found.");
        var play = act.Attributes.OfType<EFXAttributePlayEmitter>().FirstOrDefault()
            ?? throw new InvalidOperationException($"PlayEmitter not found in action '{actionName}'.");
        return play.efxrData
            ?? throw new InvalidOperationException($"efxrData is null in action '{actionName}'.");
    }

    private static EFXEntry RequireEntry(EfxFile efx, string name) =>
        efx.Entries.FirstOrDefault(e => e.name == name)
        ?? throw new InvalidOperationException($"Entry '{name}' not found.");

    private static T RequireAttr<T>(EFXEntry entry) where T : EFXAttribute =>
        entry.Attributes.OfType<T>().FirstOrDefault()
        ?? throw new InvalidOperationException($"Attribute {typeof(T).Name} not found in entry '{entry.name}'.");

    private static Color Hex(string rgbaHex)
    {
        string h = rgbaHex.TrimStart('#');
        byte r = Convert.ToByte(h.Substring(0, 2), 16);
        byte g = Convert.ToByte(h.Substring(2, 2), 16);
        byte b = Convert.ToByte(h.Substring(4, 2), 16);
        byte a = h.Length >= 8 ? Convert.ToByte(h.Substring(6, 2), 16) : (byte)0xFF;
        return new Color(r, g, b, a);
    }

    private static Color WithAlpha(Color c, byte alpha) => new((byte)c.R, (byte)c.G, (byte)c.B, alpha);

    private static string Fmt(Color c) => $"#{c.R:X2}{c.G:X2}{c.B:X2}{c.A:X2}";

    private static void AssertColor(string label, Color actual, Color expected, string file, List<string> failures)
    {
        if (actual.R != expected.R || actual.G != expected.G || actual.B != expected.B || actual.A != expected.A)
            failures.Add($"{file}[{label}]: Color mismatch ({Fmt(actual)} vs expected {Fmt(expected)}).");
    }

    private static void AssertFloat(string label, float actual, float expected, string file, List<string> failures)
    {
        if (Math.Abs(actual - expected) > 0.001f)
            failures.Add($"{file}[{label}]: Float mismatch ({actual} vs expected {expected}).");
    }

    private static void AssertRangeI(string label, RangeI actual, int expR, int expS, string file, List<string> failures)
    {
        if (actual.r != expR || actual.s != expS)
            failures.Add($"{file}[{label}]: RangeI mismatch ({actual.r}..{actual.s} vs expected {expR}..{expS}).");
    }

    private static void AssertUvSeq(EFXEntry e, string expPath, int seqR, int seqS, int patR, int patS, float expSpeed, string file, List<string> failures)
    {
        var uvs = RequireAttr<EFXAttributeUVSequence>(e);
        if (uvs.UVSPath != expPath)
            failures.Add($"{file}[{e.name}]: UVSPath mismatch '{uvs.UVSPath}'.");
        if (uvs.SequenceNo.r != seqR || uvs.SequenceNo.s != seqS)
            failures.Add($"{file}[{e.name}]: SequenceNo mismatch ({uvs.SequenceNo.r}..{uvs.SequenceNo.s}).");
        if (uvs.PatternNo.r != patR || uvs.PatternNo.s != patS)
            failures.Add($"{file}[{e.name}]: PatternNo mismatch ({uvs.PatternNo.r}..{uvs.PatternNo.s}).");
        if (Math.Abs(uvs.PlaySpeed.r - expSpeed) > 0.001f || Math.Abs(uvs.PlaySpeed.s - expSpeed) > 0.001f)
            failures.Add($"{file}[{e.name}]: PlaySpeed mismatch ({uvs.PlaySpeed.r}..{uvs.PlaySpeed.s} vs {expSpeed}).");
    }
}
