# Monster Hunter Wilds – Water-Breathing Longsword VFX Mod
## Phase 4 Changelog – Voller Water-Breathing Rollout (`v0.2`)

**Build-Datum:** 2026-12-09  
**Quelle (unveränderte Originale):** `E:\Modding\WaterBreathingLS\Original_Extracts\natives\stm\art\vfx\effecteditor\weapon\it03\`  
**Mod-Build:** `E:\Modding\WaterBreathingLS\Mod_Build\natives\stm\art\vfx\effecteditor\weapon\it03\` (`modinfo.ini`: `version=0.2`)  
**Deployed (REFramework LooseFileLoader):** `E:\SteamLibrary\steamapps\common\MonsterHunterWilds\natives\stm\art\vfx\effecteditor\weapon\it03\`  
**Patch-Tool:** `E:\Modding\WaterBreathingLS\Tools\WaterBreathingPatcher\Program.cs` (`.NET 10` + `REE-Lib.dll`, frischer `FileHandler`-Stream, `EfxFile.Read()` Round-Trip-Verifikation + automatisches Warm-Color-Remnant-Audit über alle Top-Level- und eingebetteten Child-EFX)

---

## 1. Übersicht aller 9 gebauten, verifizierten & deployed Dateien (`MISMATCH=0`)

| Datei | Original | Patch | Delta | Round-Trip (`REE-Lib.dll`) | SHA-256 (`Mod_Build` = Spielordner) |
|---|---:|---:|---:|---|---|
| **`11_it03_000.efx.5571972`** | 6.551 B | 6.551 B | `0 B` | OK (`MHWilds`, 7 Entries, 0 Actions) | `4BAE21A749F9A457AEA645C9B0507EDA786D6FF8B57A0EBA17D9DE8E6796ADB2` |
| **`11_it03_001.efx.5571972`** | 8.736 B | 8.676 B | `-60 B` | OK (`MHWilds`, 8 Entries, 0 Actions) | `282D20C726DF303260DC4BD39CEACED6A0F82B473D59FF00E1E4BB21C68F0367` |
| **`11_it03_002.efx.5571972`** | 8.312 B | 8.306 B | `-6 B` | OK (`MHWilds`, 2 Entries, 1 Action) | `C05F130B3EE26898DEAB7383B35871B3CD3736C9635094594821239ECE87465C` |
| **`11_it03_003.efx.5571972`** | 16.191 B | 16.203 B | `+12 B` | OK (`MHWilds`, 17 Entries, 0 Actions) | `DF6FAB30D4FBC908B19F3776684FBA4E4857E8305002B6FE4965714115CCE0D1` |
| **`11_it03_004.efx.5571972`** | 8.701 B | 8.713 B | `+12 B` | OK (`MHWilds`, 10 Entries, 0 Actions) | `B588C8C904974CD34A9B5FA7B41F0F3764C9B1F0940F6C9FFFC29394916691D6` |
| **`11_it03_005.efx.5571972`** | 14.163 B | 14.133 B | `-30 B` | OK (`MHWilds`, 8 Entries, 3 Actions) | `98F830439A70E86CA15021D82CB27F4CB176BA555C6C9EF92EBAD25F7903C92A` |
| **`11_it03_007.efx.5571972`** | 4.729 B | 4.731 B | `+2 B` | OK (`MHWilds`, 6 Entries, 0 Actions) | `A0B6AD8431C5D70423A52C41A84C30720E529AC7E8420B09B3A052963DAAA9BF` |
| **`11_it03_008.efx.5571972`** | 4.640 B | 4.630 B | `-10 B` | OK (`MHWilds`, 3 Entries, 1 Action) | `DD702750A67118366E787F7D0429A6DEBBCD120826D3A57AE761F61F2722F8B4` |
| **`11_it03_900.efx.5571972`** | 3.747 B | 3.745 B | `-2 B` | OK (`MHWilds`, 4 Entries, 0 Actions) | `C3CAA92737C836B71011AB29A8D676FD9F17FA39D50AAA68B3FB6AB672B92D2B` |

> **Bewusst unverändert gelassen:**
> - **`11_pl_swordtrail_000.efx`** (normale Basis-△- & ○-Schläge bleiben komplett neutral und dezent)
> - **`11_it03_006.efx`** (bereits nativ blaues Foresight Slash & Special Sheathe / Iai-Glint)
> - **`11_it03_901.efx`** (Boden-Stein-Debris)

---

## 2. Zusammenfassung der Phase-4-Änderungen (6 neue Dateien + 3 finalisierte Dateien)

### 2.1 `11_it03_002.efx.5571972` (Iai Spirit Slash Counter-Flash / Impact-Burst — `ACT_PT → PlayEmitter`)
- **`Filter`** (`EffectRadialBlur`): `#FFBFBFFF` (rot-rosa) → **`#BFE8FFFF`** (dezentes Eisblau).
- **`P_line`** (`TypeRibbonLength`): `11_cm_water_000.uvs` (`Seq 4–5`, `Pat 10–24`, `PlaySpeed=1.15`, `vScrollAdd=-0.018`), `Color=#0066FFFF` (`ColorRate=45`), `ColorPlace1=#80F4FFFF`, `RgbCommon`: Kobaltblau `#0044FF80@2.5` + Weißwasser `#E6FAFFFF@8.0`.
- **`P_glow1` / `P_glow2`**: `#0066FFBF@1.2` & `#80F4FFFF@8.0` (kein Rot-/Magenta-Stich).
- **`P_dist`**: `Distortion.SpecularColor=#99EEFFFF`.
- **`GPUP`** (`TypeGpuRibbonLength`, 60 Partikel): `11_cm_water_900.uvs` (`Seq 0–1`), `#80F4FFFF@28` (fliegende Wassertropfen).

### 2.2 `11_it03_003.efx.5571972` (Spirit Charge — 3-stufige Auflade-Aura + Waffen-Loop)
- **`INV_P_fire`** (`TypeRibbonLength` an `R_Wep`): `11_cm_water_000.uvs` (`Seq 2–5`, `PlaySpeed=0.6`), `#0066FFFF@1.4` / `#80F4FFFF@1.6`.
- **`GPUP_loop`** & **`2_GPUP`**: `11_cm_water_900.uvs` (`Seq 0–1`), `#80F4FFFF` (`ColorRate=6` / `10`).
- **`0/1/2_PLE_Body`, `*_Leg`, `*_IMP`**: Stufenweise abgestimmt auf `11_it03_000`: `#CCF4FFFF` (Stufe 1) → `#1AA3FFFF` (Stufe 2) → `#0055FFFF` / `#00CCFFFF` (Stufe 3 + Impuls).
- **`2_P_fire`** (`Seq 2–5`, Kobalt/Cyan), **`2_fire`** (`Seq 6–7` Weißwasser-Gischt), **`2_glow`** (`#80F4FFFF`), **`2_dist`** (`Specular=#99EEFFFF`).

### 2.3 `11_it03_004.efx.5571972` (Spirit-Gauge Level-Up Körper-Aura & Wassertropfen)
- **`0/1/2_PLE_Body*`**: Exakt abgestimmt auf `11_it03_000` (`#CCF4FFFF` → `#1AA3FFFF` → `#0055FFFF` / `#00CCFFFF`).
- **`0/1/2_GPUP`** (`TypeGpuRibbonLength`): `11_cm_water_900.uvs` (`Seq 0–1`) in `#E6FAFFFF@20` / `#1AA3FFFF@28` / `#0066FFFF@34`.

### 2.4 `11_it03_007.efx.5571972` (Körper-Emissive + Gischt-Burst)
- **`1_PLE_Body` / `1_PLE_Leg`**: `#0088FFFF` / `#1AA3FFFF`.
- **`glow`**: `#66ECFFBF` (Alpha `0xBF` erhalten).
- **`fire`**: `11_cm_water_000.uvs` (`Seq 6–7` Weißwasser-Burst, `#0066FFFF@4.0` / `#E6FAFFFF@2.2`); **`dist`**: `Specular=#99EEFFFF`.

### 2.5 `11_it03_008.efx.5571972` (Spirit Release Slash Finisher — 80f-Trail + `CamShake`)
- **`ACT_PT → ribbon`** (`TypeRibbonParticle`, `VanishFrame=80`): `11_cm_water_000.uvs` (`Seq 2–5`, `Pat 10–24`, `PlaySpeed=1.10`), breitere Welle (`Width ukn12`: `0.50 → 0.72`, `ScalePlace2`: `0.30 → 0.38`), Kobaltblau `#0044FFFF` (`GreenChIntensity=12.0` statt `20.0` gegen HDR-Ausbrennen) + Weißwasser `#E6FAFFFF@3.0`.
- **`ACT_PT → PLG_trail`**: Eisblaue Wasser-Refraktion (`Specular=#99EEFFFF@1.15`, `Sheet=#B8F0FFFF`).

### 2.6 `11_it03_900.efx.5571972` (Waffen-Gimmick / Klingen-Schleif-Funken)
- **`0_elec`**: `11_cm_water_000.uvs` (`Seq 2–5`, `PlaySpeed=1.5`), `#0066FFFF@5.0` / `#80F4FFFF@18.0`.
- **`0_GPUP` / `1_GPUP`**: `11_cm_water_900.uvs` (`Seq 0–1`), `#80F4FFFF@6` & `#E6FAFFFF@6`.

### 2.7 Beibehaltene Basis-Dateien aus Phase 3 / Schritt 1
- **`11_it03_000.efx.5571972`**: 3-stufige blaue Klingen-Aura (`#CCF4FF` → `#1AA3FF` → `#0055FF` + `#00CCFF` Impuls).
- **`11_it03_001.efx.5571972`**: Finalisiertes Wellen-Upgrade inkl. `0_ribbon`-Klingenverlängerung (`PosZ=-0.52`, `Width=0.90`, `color4=20`, `Life=4+48f`) & hochkontrastige `1/3_ribbon_R/G` + `4_ribbon`.
- **`11_it03_005.efx.5571972`**: Finalisiertes Wellen-Upgrade für alle 3 eingebetteten Multi-Hit-Luft-Slashes (`SizeScalar=0..0.72`, `VanishFrame=24f`).

---

## 3. Ingame-Test-Checkliste (Trainingsbereich)

1. **Normale Basis-Schläge (`△ → △ → △`, `○` ohne rote Gauge):**  
   - Weiterhin neutral/transparent (`11_pl_swordtrail_000.efx` komplett unberührt).
2. **Spirit Charge (`R2` halten):**  
   - Wirbelnde Wasser-Aura + fliegende Wassertropfen um Waffe & Körper (`11_it03_003`), sauber eskalierend über 3 Blau-Stufen ohne Orange/Rot.
3. **Spirit-Gauge Level-Up (Weiß → Gelb → Rot via Roundslash / Counter):**  
   - Körper-Aura + fliegende Wassertropfen (`11_it03_004`) synchron zur Klingen-Aura (`11_it03_000`).
4. **Special Sheathe (`R2 + ×`) → Iai Spirit Slash (`R2` gegen Angriff):**  
   - Der vorher rote Horizontal-Counter-Blitz (`11_it03_002`) ist jetzt ein tiefblau-cyan Wasserstrahl mit fliegenden Wassertropfen (`GPUP`) + verzögerte Wasser-Schnitte (`11_it03_005`).
5. **Spirit Helm Breaker → Spirit Release Slash:**  
   - Schwerer 80f-Finisher-Trail mit `CamShake` (`11_it03_008`) als breite Kobalt-/Weißwasser-Welle ohne Rot-Stich oder HDR-Ausbrennen.
6. **Crimson Slash + Spirit Blade I–III & Focus Strike:**  
   - Durchgehender Water-Breathing-Look ohne rote/orangene Rest-Effekte (`11_it03_007` & `11_it03_900` ebenfalls komplett blau/gischt).
