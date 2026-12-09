# Monster Hunter Wilds – Water-Breathing Longsword VFX Mod
## Phase 2: Vollständiges EFX- & EPVR-Mapping (`weapon/it03`)

**Projektpfad:** `E:\Modding\WaterBreathingLS\`  
**Analysierte Basis:** `Original_Extracts\natives\stm\art\vfx\effecteditor\weapon\it03\11_it03_*.efx.5571972` (11 Dateien), `epvr_it03.pfb.18`, `epvr_it03_wep.pfb.18`, `11_pl_swordtrail_000.efx.5571972` sowie die Wasser-Referenz-EFX (`11_hit_elem_water.efx`, `11_em_waterbullet_000.efx`, `11_st101_waterfall_000.efx`) und Wasser-Texturen.  
**Ziel-Editor:** **REE Content Editor** (`E:\Modding\REE-Content-Editor\ContentEditor.App.exe`, Parser-Engine `REE-Lib.dll`).

---

## 1. Zentrale technische Erkenntnisse aus der Binäranalyse

1. **Keine direkten `.tex`-Pfade in den `.efx`-Dateien (`.uvs`-Architektur):**  
   Monster Hunter Wilds referenziert in EFX-Emittern (`UVSequence`-Attribut) keine `.tex`-Dateien direkt, sondern **UV-Sequence-Dateien (`.uvs`)** über `UVSPath`, `SequenceNo` und `PatternNo`. Die 11 Langschwert-EFX nutzen aktuell folgende UVS-Bibliotheken:
   - `Art/VFX/UVS/Common/11_cm_electrical_000.uvs` → Energie-/Slash-Ribbons (`Seq 4–5`) & Funken (`Seq 1–2`)
   - `Art/VFX/UVS/Common/11_cm_null.uvs` → Verzerrungs-/Refraktions-Trails (`TypePolygonTrail` + `Distortion`, `Seq 1–2` & `3–4`)
   - `Art/VFX/UVS/Common/11_cm_fire_000.uvs` → Flammen-/Aura-Bänder (`Seq 1–2` & `5–6`)
   - `Art/VFX/UVS/Common/11_cm_glow_900.uvs` → Glüh-/Flash-Billboards & Funken (`Seq 1–2`, `2–3`, `6–7`)
   - `Art/VFX/UVS/Common/11_cm_gpu_900.uvs` → GPU-Partikel-Spuren (`TypeGpuRibbonLength`, `Seq 0–1`)
   - `Art/VFX/UVS/Common/11_cm_smoke_000.uvs` → Nebel-/Rauch-Billboards (`Seq 1–2`)
   - `Art/VFX/UVS/Common/11_cm_lens_900.uvs` → Lens-Flare-/Glitzer-Partikel (`Seq 0–1`)
   - **Mesh-Referenz (nur `11_it03_901.efx`):** `Art/VFX/Mesh/Common/Debris/stone/11_stone_00.mesh` + `.mdf2`

2. **Saubere Trennung zwischen normalen Basis-Schlägen und Spirit-Moves:**  
   `epvr_it03.pfb.18` (Container `10_epvs_etc`) referenziert für normale Basis-Schläge die waffenübergreifende Datei `Art/VFX/EffectEditor/Player/pl_cm/pl_etc/11_pl_swordtrail_000.efx` (`Group_4`, Joint `VFX_Attack`, reines transparentes `TypePolygonTrail` + `Distortion`). Alle roten Spirit-Schwertschweife liegen davon getrennt in `11_it03_001.efx` (`Group_0`–`Group_4`), `11_it03_005.efx` und `11_it03_008.efx`. **Basis-Schläge bleiben daher automatisch unverändert und dezent.**

3. **Eingebettete Child-EFX über `Actions → PlayEmitter` (wichtig für REE Content Editor!):**  
   Die drei Dateien **`11_it03_002.efx`**, **`11_it03_005.efx`** und **`11_it03_008.efx`** enthalten auf oberster Ebene nur unsichtbare Steuer-Entries (`PT` mit `TypeNoDraw` + `PtLife`). Die eigentlich sichtbaren Ribbons, Trails und Partikel liegen **innerhalb von `Actions` → `PlayEmitter` → eingebettetes `efxrData`**! Im REE Content Editor müssen für diese Dateien die jeweiligen `Actions` aufgeklappt werden.

4. **Gruppen-Multiplexing (`VFX_group_common.uvar`):**  
   Mehrere Moves bzw. Gauge-Stufen teilen sich dieselbe `.efx`-Datei und werden vom Provider (`epvr_it03.pfb.18` / `epvr_it03_wep.pfb.18`) über `Group_0` bis `Group_4` selektiv aktiviert:
   - **`11_it03_000.efx`**: Alle 3 Spirit-Gauge-Klingen-Auren (**Weiß** = `Group_0`, **Gelb** = `Group_1`, **Rot** = `Group_2`) via `app.EffectPlEmissiveControl` (steuert den Emissive-Shader über `it03*_vfx_msk4.tex` auf allen Langschwertern global!).
   - **`11_it03_004.efx`**: Alle 3 Spirit-Gauge-Level-Up-Körper-Auren (**Weiß** = `Group_0`, **Gelb** = `Group_1`, **Rot** = `Group_2`).
   - **`11_it03_001.efx`**: Alle 5 Spirit-Slash-Trail-Varianten (`Group_0`–`Group_4`) an `VFX_Attack`.
   - **`11_it03_005.efx`**: Alle 5 verzögerten Multi-Hit-/Luft-Slash-Varianten (`Group_0`–`Group_4`).
   - **`11_it03_006.efx`**: Alle nativ **blauen** LS-Techniken — Foresight Slash (`Group_0`/`Group_1`) & Special Sheathe / Iai-Glint (`Group_2`/`Group_3`).

---

## 2. EPVR-Provider-Auswertung (`epvr_it03.pfb.18` & `epvr_it03_wep.pfb.18`)

| Provider-Datei | Container-Name | Element-Slot | EFX-Datei | Aktivierte Gruppe | Joint / Bone | Rolle im Provider |
|---|---|---|---|---|---|---|
| `epvr_it03.pfb.18` | `epve_it03` | `[0]`–`[2]` | `11_it03_000.efx` | `Group_0`, `Group_1`, `Group_2` | `Spine_1` | Spirit-Gauge Klingen-Aura (Weiß / Gelb / Rot) |
| `epvr_it03.pfb.18` | `epve_it03` | `[3]` | `11_it03_002.efx` | *(alle)* | *(Root)* | RadialBlur + roter Slash-Flash + Funken |
| `epvr_it03.pfb.18` | `epve_it03` | `[4]`–`[6]` | `11_it03_003.efx` | `Group_0`, `Group_1`, `Group_2` | `Spine_1` (+ intern `R_Wep`) | 3-stufige Spirit-Aufladung / Feuer-Aura |
| `epvr_it03.pfb.18` | `epve_it03` | `[7]`–`[9]` | `11_it03_004.efx` | `Group_0`, `Group_1`, `Group_2` | *(Root)* | Spirit-Gauge Level-Up Körper-Aura + Funken (W/G/R) |
| `epvr_it03.pfb.18` | `epve_it03` | `[10]`, `[12]` | `11_it03_006.efx` | `Group_0`, `Group_1` | `Spine_1`, `Spine_2` | Blauer Counter-/Ausweich-Effekt (Foresight Slash) |
| `epvr_it03.pfb.18` | `epve_it03` | `[11]` | `11_it03_007.efx` | *(alle)* | `Spine_2` | Orange-roter Körper-Emissive + Feuer-Burst |
| `epvr_it03.pfb.18` | `epve_it03` | `[13]`–`[16]` | `11_it03_005.efx` | `Group_2`, `Group_3` (×2), `Group_4` | *(Root)* | Multi-Slash-Salven (Helm Breaker / Spirit Release) |
| `epvr_it03.pfb.18` | `10_epvs_etc` | `[0]` | `11_pl_swordtrail_000.efx` | `Group_4` | `VFX_Attack` | **Normaler Basis-Schwertschweif** (gemeinsam) |
| `epvr_it03.pfb.18` | `10_epvs_etc` | `[1]`–`[4]`, `[7]` | `11_it03_001.efx` | `Group_0`, `Group_1`, `Group_2`, `Group_3`, `Group_4` | `VFX_Attack` | **Rote Spirit-Schwertschweife** (Spirit Blade / Combos) |
| `epvr_it03.pfb.18` | `10_epvs_etc` | `[5]`, `[6]` | `11_it03_005.efx` | `Group_0`, `Group_1` | *(Root)* | Verzögerte Luft-Slashes (Iai Spirit Slash / Helm Breaker) |
| `epvr_it03.pfb.18` | `10_epvs_etc` | `[8]` | `11_it03_008.efx` | *(alle)* | *(Root)* | Schwerer Finisher-Slash mit `CamShake` + 80f-Trail |
| `epvr_it03.pfb.18` | `10_epvs_etc` | `[9]`, `[10]` | `11_it03_006.efx` | `Group_2`, `Group_3` | `Base` | Blauer Scheiden-Glint & Iai-Aura (Special Sheathe / Iai) |
| `epvr_it03_wep.pfb.18` | `90_epvs_wpg` | `[0]`, `[1]` | `11_it03_900.efx` | `Group_0`, `Group_1` | `Base`, `VFX_Attack` | Waffen-Gimmick / Klingen-Funken (`#FF401A`) |
| `epvr_it03_wep.pfb.18` | `90_epvs_wpg` | `[2]` | `11_it03_901.efx` | *(alle)* | `Base` | Stein-Debris bei Bodenkontakt (`11_stone_00.mesh`) |
| `epvr_it03_wep.pfb.18` | `90_epvs_wpg` | `[3]` | `11_it03_902.efx` | *(alle)* | `Base` | *(Fehlt im Release-Build / nicht in `MHWs_STM_Release.list`)* |

*(Hinweis: Weitere Container in `epvr_it03.pfb.18` sind generische Treffer-/Boden-Effekte `epve_hm_hit_slash`, `epve_hm_hit_stab`, `00_epvs_hm_land`, `02_epvs_hm_land` sowie `epve_SurfaceIntersection` in `epvr_it03_wep.pfb.18` — alle bleiben unverändert.)*

---

## 3. Vollständige Mapping-Tabelle aller 11 `11_it03_*.efx.5571972` (+ Zusatzreferenzen)

| Datei & Größe | Zugeordnete(r) Move(s) / Spirit-Gauge-Zustand | Wichtige Sub-Emitter-Namen (REE Content Editor) & Attribut-Typen | Aktuelle `.uvs` / `.mesh` / Farb-Referenzen | Mod-Kategorie | Status |
|---|---|---|---|---|---|
| **`11_it03_000.efx.5571972`**<br>(6.551 B) | **Spirit-Gauge Klingen-Aura (global für alle Langschwerter):**<br>• `Group_0`: Weiß-Stufe<br>• `Group_1`: Gelb-Stufe<br>• `Group_2`: Rot-Stufe | `0_PLE_wep`, `1_PLE_wep_IMP0` (`Group_0`)<br>`1_PLE_wep`, `1_PLE_wep_IMP` (`Group_1`)<br>`2_PLE_wep`, `2_PLE_wep_IMP` (`Group_2`)<br>*(Alle: `TypeNoDraw` + `PtBehavior: app.EffectPlEmissiveControl` mit `BladeOffsetSpd`, `BladeAnimSpd`, `BladeTiling`, `BladeMaskIntensity`)* | Keine `.uvs` (direkter Waffen-Shader über `it03*_vfx_msk4.tex`).<br>Farben (`TypeNoDraw.Color`):<br>• Weiß: `#CCEEFFFF`<br>• Gelb: `#FF661AFF`<br>• Rot: `#FF000DFF` | `Rollout (Phase 4)` | **Bestätigt** |
| **`11_it03_001.efx.5571972`**<br>(8.736 B) | **Spirit-Slash-Schwertschweife an `VFX_Attack` (Ingame per Video bestätigt):**<br>• `Group_0` (`0_ribbon`): Rote-Gauge-Angriffe & Spirit Helm Breaker Abwärts-Slash<br>• `Group_1`/`2` (`1_ribbon_R/G`, `1_PLG_trail`): Spirit Blade III, Spirit Release Slash (weiter Bogen), Focus Strike: Unbound Thrust<br>• `Group_3`/`4`: Weitere Spirit-Varianten | `0_ribbon` (`Group_0`, `TypeRibbonParticle`)<br>`1_PLG_trail` (`Group_1,2`, `TypePolygonTrail` + `Distortion` + `RgbWater`)<br>`1_ribbon_R`, `1_ribbon_G` (`Group_1,2`, `TypeRibbonParticle`)<br>`3_ribbon_R`, `3_ribbon_G` (`Group_3`, `TypeRibbonParticle`)<br>`4_ribbon` (`Group_4`, `TypeRibbonParticle`) | `11_cm_electrical_000.uvs` (`Seq 4–5`, alle Ribbons)<br>`11_cm_null.uvs` (`Seq 1–2`, `1_PLG_trail`)<br>Farben: Rot `#FF1A1AFF` / `#FF002BFF` (`RgbCommon` + `TypeRibbonParticle.color1`) | **`MVP (Phase 3)`** | **Bestätigt** *(Ingame-Video 09.12.)* |
| **`11_it03_002.efx.5571972`**<br>(8.312 B) | **Vermutlich Iai Spirit Slash Counter-Flash / Spirit-Release-Impact-Burst** *(RadialBlur + rote Blitz-Linie + Funken)* | Top-Level: `PT` (`TypeNoDraw` + `PtLife`)<br>In **`Action[0] 'ACT_PT' → PlayEmitter`**:<br>• `Filter` (`EffectRadialBlur`, 16f)<br>• `P_line` (`TypeRibbonLength`, 24f)<br>• `P_glow1`, `P_glow2` (`TypeRibbonLength`)<br>• `P_dist` (`TypeRibbonLength` + `Distortion`)<br>• `GPUP` (`TypeGpuRibbonLength`, 15 Partikel) | `11_cm_electrical_000.uvs` (`P_line`, `Seq 4–5`)<br>`11_cm_glow_900.uvs` (`P_glow1/2`, `Seq 1–2`)<br>`11_cm_null.uvs` (`P_dist`, `Seq 3–4`)<br>`11_cm_gpu_900.uvs` (`GPUP`, `Seq 0–1`)<br>Farben: Rot/Magenta `#FF3333FF`, `#D580FFFF`, `#FF3355BF` | `MVP (Phase 3)` *(nach Marker-Test)* / `Rollout (Phase 4)` | `Unklar (Ingame-Marker-Test nötig)` |
| **`11_it03_003.efx.5571972`**<br>(16.191 B) | **Vermutlich Spirit Charge (R2 halten) / Spirit Release Slash Aufladung** (3 eskalierende Stufen + Waffen-Feuer-Loop an `R_Wep`) | Ohne Gruppe (Bone `R_Wep`): `INV_P_fire` (`TypeRibbonLength`), `GPUP_loop` (`TypeGpuRibbonLength`)<br>`Group_0`: `0_PLE_Body`, `0_PLE_Leg`, `0_PLE_IMP`<br>`Group_1`: `1_PLE_Body`, `1_PLE_Leg`, `1_PLE_IMP`<br>`Group_2`: `2_PLE_Body`, `2_PLE_Leg`, `2_PLE_IMP`, `2_P_fire` (`TypeRibbonLength`), `2_fire` (`TypeBillboard3D`), `2_glow` (`TypeBillboard3D`), `2_GPUP` (`TypeGpuBillboard`, 50 Partikel), `2_dist` (`Distortion`) | `11_cm_fire_000.uvs` (`Seq 1–2` & `5–6`)<br>`11_cm_gpu_900.uvs` (`GPUP_loop`, `Seq 0–1`)<br>`11_cm_glow_900.uvs` (`2_glow`, `2_GPUP`)<br>`11_cm_null.uvs` (`2_dist`, `Seq 3–4`)<br>Farben: Orange → Feuerrot `#FF7A4D` → `#FF7040` → `#FF531A` / `#FF6633` | `Rollout (Phase 4)` | `Unklar (Ingame-Marker-Test nötig)` |
| **`11_it03_004.efx.5571972`**<br>(8.701 B) | **Spirit-Gauge Level-Up Körper-Aura & Funken (bei Stufenaufstieg):**<br>• `Group_0`: Weiß-Stufe<br>• `Group_1`: Gelb-Stufe<br>• `Group_2`: Rot-Stufe | `Group_0`: `0_PLE_Body`, `0_PLE_Body_IMP`, `0_GPUP` (`TypeGpuRibbonLength`)<br>`Group_1`: `1_PLE_Body`, `1_PLE_Body_IMP`, `1_GPUP` (`TypeGpuRibbonLength`)<br>`Group_2`: `2_PLE_Body`, `2_PLE_Body_IMP`, `2_GPUP` (`TypeGpuRibbonLength`) | `11_cm_gpu_900.uvs` (`Seq 0–1`, alle `*_GPUP`)<br>Farben:<br>• Weiß: `#CCEEFFFF` / `#FFFFFFFF`<br>• Gelb: `#FF661AFF` / `#FF7733FF`<br>• Rot: `#FF1A25FF` / `#FF1A1AFF` | `Rollout (Phase 4)` | **Bestätigt** |
| **`11_it03_005.efx.5571972`**<br>(14.163 B) | **Verzögerte Multi-Hit- / Luft-Schnitt-Salven:**<br>Iai Spirit Slash (Folge-Schnitte), Spirit Helm Breaker (Luft-Treffer), Spirit Release Slash (Multi-Slashes) (`Group_0`–`Group_4`) | Top-Level (`TypeNoDraw` + `PtLife`): `0_PT` (`G0`), `1_PT` (`G1`), `2_PT1`/`2_PT2` (`G2`), `3_PT1` (`G3`), `4_PT1`/`4_PT2` (`G4`)<br>In **3 `Actions → PlayEmitter`**:<br>• `0_ACT_PT`: `0_P` (`TypeRibbonFollow`) + `0_PLG_trail` (`TypePolygonTrail`)<br>• `1_ACT_PT`: `1_P` (`TypeRibbonFollow`) + `1_PLG_trail` (`TypePolygonTrail`)<br>• `234_ACT_PT`: `234_P` (`TypeRibbonFollow`) + `234_PLG_trail` (`TypePolygonTrail`) | `11_cm_electrical_000.uvs` (`Seq 4–5`, `0_P`, `1_P`, `234_P`)<br>`11_cm_null.uvs` (`Seq 1–2`, `*_PLG_trail` + `Distortion` + `RgbWater`)<br>Farben: Intensives Rot `#FF1A1AFF` / `#FF1A2DFF` (`ColorRate=100–200`!) | **`MVP (Phase 3)`** | **Bestätigt** (Multi-Slash-Typ)<br>`Unklar (Ingame-Marker-Test nötig)` für exakte `Group_0`–`4` → Move-Trennung |
| **`11_it03_006.efx.5571972`**<br>(21.593 B) | **Nativ blaue Konter- & Iai-Effekte:**<br>• `Group_0`/`1`: **Foresight Slash** (Counter-Ausweichen + Rauch + Trail + Glitzer)<br>• `Group_2`/`3`: **Special Sheathe / Iai-Scheiden-Glint & Iai-Aura** | `Group_0/1`: `0_Filter` (`EffectRadialBlur`), `01_PLE_Body`, `01_PLE_Leg`, `1_PLE_IMP`, `01_P_trail` (`TypeRibbonFollow`), `0_smk` (`TypeBillboard3D`), `0_glow`, `0_GPU1`/`0_GPU2` (`TypeGpuBillboard`), `0_dist`<br>`Group_2`: `2_LIGHT` (`EffectLight1500lm`), `2_PLE_wep`, `2_P_fire` (`TypeRibbonFollow`), `2_glow1`/`2_glow2`/`2_glow3`<br>`Group_3`: `3_glow`, `3_fire`, `3_GPUP` (`TypeGpuRibbonLength`), `3_dist` | `11_cm_electrical_000.uvs` (`01_P_trail`)<br>`11_cm_smoke_000.uvs` (`0_smk`)<br>`11_cm_glow_900.uvs` (`*_glow*`)<br>`11_cm_lens_900.uvs` (`0_GPU1/2`, `2_glow3`)<br>`11_cm_fire_000.uvs` (`2_P_fire`, `3_fire`)<br>`11_cm_gpu_900.uvs` (`3_GPUP`)<br>`11_cm_null.uvs` (`0_dist`, `3_dist`)<br>Farben: Komplett Blau `#3355FF` / `#1A41FF` / `#668CFF` / `#99B2FF` | `Rollout (Phase 4)` | **Bestätigt** |
| **`11_it03_007.efx.5571972`**<br>(4.729 B) | **Vermutlich Focus Strike / Spirit-Treffer-Burst / Counter-Übergang** *(orange-roter Körper-Emissive + Feuer-Flash an `Spine_2`, direkt neben `11_it03_006` im Provider)* | `1_PLE_Body`, `1_PLE_Leg` (`app.EffectPlEmissiveControl`)<br>`glow` (`TypeBillboard3D`, `SizeScalar=5`)<br>`fire` (`TypeBillboard3D`)<br>`dist` (`TypeBillboard3D` + `Distortion`) | `11_cm_glow_900.uvs` (`glow`, `Seq 1–2`)<br>`11_cm_fire_000.uvs` (`fire`, `Seq 5–6`)<br>`11_cm_null.uvs` (`dist`, `Seq 3–4`)<br>Farben: Orange-Rot `#FF7040FF`, `#FF8C66BF`, `#FF6633FF` | `Rollout (Phase 4)` | `Unklar (Ingame-Marker-Test nötig)` |
| **`11_it03_008.efx.5571972`**<br>(4.640 B) | **Vermutlich Spirit Release Slash (Final-Schlag) oder Focus Strike Finisher** *(Kamera-Shake + extrem lang nachleuchtender roter Trail: 80 Frames!)* | Top-Level: `CamShake` (`app.EffectShakeCameraCustom`, Delay 5f), `PT` (`PtLife`)<br>In **`Action[0] 'ACT_PT' → PlayEmitter`**:<br>• `ribbon` (`TypeRibbonParticle`, `VanishFrame=80`, `RgbCommon` G-Int=20)<br>• `PLG_trail` (`TypePolygonTrail` + `Distortion` + `RgbWater`) | `11_cm_electrical_000.uvs` (`ribbon`, `Seq 4–5`)<br>`11_cm_null.uvs` (`PLG_trail`, `Seq 1–2`)<br>Farben: Rot `#FF1A1AFF` / `#FF1A2DFF` | `Rollout (Phase 4)` | `Unklar (Ingame-Marker-Test nötig)` |
| **`11_it03_900.efx.5571972`**<br>(3.747 B) | **Waffen-Gimmick / Klingen-Schleif-Funken (`90_epvs_wpg`):** Elektro-Funken + GPU-Spuren an `Base` (`G0`) & `VFX_Attack` (`G1`) | `0_elec` (`Group_0`, `TypeBillboard3D`)<br>`0_GPUP` (`Group_0`, `TypeGpuRibbonLength`)<br>`1_GPUP` (`Group_1`, `TypeGpuRibbonLength`, 50 Partikel) | `11_cm_electrical_000.uvs` (`0_elec`, `Seq 1–2`)<br>`11_cm_gpu_900.uvs` (`0_GPUP`, `1_GPUP`, `Seq 0–1`)<br>Farben: Orange-Rot `#FF401AFF` | `Unverändert lassen` *(oder optional Phase 4)* | `Unklar (Ingame-Marker-Test nötig)` |
| **`11_it03_901.efx.5571972`**<br>(1.375 B) | **Boden-Stein-Debris (`90_epvs_wpg`):** Fliegende Steinchen bei Klingen-Bodenkontakt | `GPUMOD` (`TypeMesh`, 4 Partikel, `RotateAnim`) | `Art/VFX/Mesh/Common/Debris/stone/11_stone_00.mesh` & `.mdf2` (`#FFFFFFFF`) | **`Unverändert lassen`** | **Bestätigt** |
| *(Zusatz)* **`11_pl_swordtrail_000.efx.5571972`**<br>(4.322 B) | **Normale Basis-Schläge** (Standard-Combo Overhead/Thrust/Rising Slash via `10_epvs_etc` `Group_4`) | `4_PLG_trail` (`Group_4`, `TypePolygonTrail` + `Distortion` + `RgbWater`)<br>`4_Wind_Emitter` (`Group_4`, `VortexelWindEmitter`) | `11_cm_null.uvs` (`Seq 1–2`, transparent/weiß `#FFFFFFFF`) | **`Unverändert lassen`** | **Bestätigt** |
| *(Zusatz)* **`11_it03_902.efx`** | Ungenutzte Referenz in `epvr_it03_wep.pfb.18` (`90_epvs_wpg[3]`) | *(Datei existiert nicht in den Spiel-PAKs / `MHWs_STM_Release.list`)* | — | **`Unverändert lassen`** | **Bestätigt** |

---

## 4. Zuordnungsmatrix: Alle Ziel-Moves & Spirit-Gauge-Stufen

| Ziel-Move / Zustand (Mod-Ziel) | Primäre EFX-Datei(en) | Relevante Gruppen / Emitter | Status |
|---|---|---|---|
| **Normale Basis-Schläge** *(unverändert/dezent lassen)* | `11_pl_swordtrail_000.efx` | `Group_4` (`4_PLG_trail`) | **Bestätigt** → nicht anfassen |
| **Spirit-Gauge Klingen-Aura – Weiß** | `11_it03_000.efx` (+ Level-Up: `11_it03_004.efx`) | `Group_0` (`0_PLE_wep`, `1_PLE_wep_IMP0`; `0_PLE_Body`, `0_GPUP`) | **Bestätigt** |
| **Spirit-Gauge Klingen-Aura – Gelb** | `11_it03_000.efx` (+ Level-Up: `11_it03_004.efx`) | `Group_1` (`1_PLE_wep`, `1_PLE_wep_IMP`; `1_PLE_Body`, `1_GPUP`) | **Bestätigt** |
| **Spirit-Gauge Klingen-Aura – Rot** | `11_it03_000.efx` (+ Level-Up: `11_it03_004.efx`) | `Group_2` (`2_PLE_wep`, `2_PLE_wep_IMP`; `2_PLE_Body`, `2_GPUP`) | **Bestätigt** |
| **Spirit Blade I–III** | `11_it03_001.efx` | `Group_0`–`Group_3` (`0_ribbon`, `1_ribbon_R/G`, `3_ribbon_R/G`, `1_PLG_trail`) | Datei **Bestätigt** / exakte Gruppen per Marker-Test |
| **Spirit Roundslash** | `11_it03_001.efx` (ggf. + `11_it03_004.efx` bei Level-Up) | `Group_1`–`Group_4` (`1/3_ribbon_R/G`, `4_ribbon`) | Datei **Bestätigt** / exakte Gruppe per Marker-Test |
| **Crimson Slash I–III** *(Red-Gauge-Combo)* | `11_it03_001.efx` (ggf. + `11_it03_007.efx`) | `Group_3` / `Group_4` (`3_ribbon_R/G`, `4_ribbon`) | Marker-Test empfohlen |
| **Foresight Slash / Foresight Whirl Slash** | `11_it03_006.efx` | `Group_0` & `Group_1` (`0_Filter`, `01_PLE_*`, `01_P_trail`, `0_smk`, `0_glow`, `0_GPU1/2`) | **Bestätigt** |
| **Special Sheathe & Iai Slash / Iai Spirit Slash** | `11_it03_006.efx` (Glint/Stance) + `11_it03_001.efx` (Slash-Trail) + `11_it03_005.efx` (verzögerte Schnitte) + ggf. `11_it03_002.efx` (Counter-Flash) | `006`: `Group_2`/`Group_3`<br>`005`: `Group_0`/`Group_1` (`0_ACT_PT`, `1_ACT_PT`)<br>`002`: `ACT_PT` (`P_line`, `GPUP`) | `006` **Bestätigt** / `005` & `002` per Marker-Test präzisieren |
| **Spirit Helm Breaker** | `11_it03_001.efx` (Abwärts-Slash) + `11_it03_005.efx` (Multi-Hit-Luft-Schnitte) | `005`: `Group_2`–`Group_4` (`234_ACT_PT` → `234_P`, `234_PLG_trail`) | Marker-Test für exakte Gruppe |
| **Spirit Release Slash** *(MH Wilds Finisher)* | `11_it03_008.efx` (80f-Trail + `CamShake`) + `11_it03_005.efx` (Multi-Slash-Salve) + ggf. `11_it03_003.efx` (Charge) / `11_it03_002.efx` (Flash) | `008`: `ACT_PT` → `ribbon` + `PLG_trail`<br>`005`: `Group_2`–`Group_4` | Marker-Test empfohlen |

---

## 5. Verifikationsplan für unklare Dateien (Farb-Marker-Test im REE Content Editor)

Da `11_it03_000`, `11_it03_004`, `11_it03_006` und `11_it03_901` bereits eindeutig bestätigt sind, brauchst du nur **2 kurze Test-Durchläufe im Trainingsbereich** mit maximal auffälligen Marker-Farben (Neon-Grün, Magenta, Cyan, Knallgelb), um alle übrigen Dateien und Gruppen 100 % exakt zuzuordnen.

### Vorbereitung (gilt für beide Tests)
1. Kopiere **nur** die zu testenden Original-Dateien aus `E:\Modding\WaterBreathingLS\Original_Extracts\natives\stm\art\vfx\effecteditor\weapon\it03\` in den Mod-Ordner `E:\Modding\WaterBreathingLS\Mod_Build\natives\stm\art\vfx\effecteditor\weapon\it03\`.
2. Öffne die Kopien in **`E:\Modding\REE-Content-Editor\ContentEditor.App.exe`** (File → Open).
3. Speichere nach dem Ändern der unten genannten Properties, lade den Mod per Fluffy Mod Manager (oder Loose Files / PAK) und führe im **Trainingsbereich** nacheinander folgende Moves aus:
   - Normale Combo (△ → △ → △) *(muss unverändert bleiben)*
   - Spirit Blade I → II → III → Spirit Roundslash (R2-Combo)
   - Spirit Charge (R2 halten)
   - Foresight Slash (R2 + ○ bei Trainingspuppen-Angriff)
   - Special Sheathe (R2 + ×) → Iai Slash (△) & Iai Spirit Slash (R2)
   - Crimson Slash I–III (auf roter Gauge: △ → △ → △)
   - Spirit Helm Breaker (R2 + △ → R2) → **Spirit Release Slash** (R2 nach Helm Breaker)
   - Focus Strike: Unbound Thrust (L2 + R1 auf Wunde)

### Test-Batch A: Die 2 MVP-Dateien fein-mappen (`11_it03_001.efx` & `11_it03_005.efx`)
Hiermit ordnest du jede einzelne `Group_0`–`Group_4` dem exakten Move zu:

1. **`11_it03_001.efx.5571972`** (im REE Content Editor unter `Entries`):
   - **`0_ribbon`** (`Group_0`): `TypeRibbonParticle` → `color1` & `RgbCommon` → `GreenChColor` / `RedChColor` auf **Neon-Grün (`#00FF00`)** setzen.
   - **`1_ribbon_R` & `1_ribbon_G`** (`Group_1`/`Group_2`): `TypeRibbonParticle` → `color1` auf **Magenta (`#FF00FF`)** setzen.
   - **`3_ribbon_R` & `3_ribbon_G`** (`Group_3`): `TypeRibbonParticle` → `color1` auf **Cyan (`#00FFFF`)** setzen.
   - **`4_ribbon`** (`Group_4`): `TypeRibbonParticle` → `color1` & `RgbCommon` → `GreenChColor` auf **Knallgelb (`#FFFF00`)** setzen.
2. **`11_it03_005.efx.5571972`** (im REE Content Editor unter **`Actions`** aufklappen!):
   - **`0_ACT_PT`** → `PlayEmitter` → `efxrData` → Entry `0_P` → `TypeRibbonFollow` → `Color` (und `ColorPlace1`) auf **Neon-Grün (`#00FF00`)** setzen.
   - **`1_ACT_PT`** → `PlayEmitter` → `efxrData` → Entry `1_P` → `TypeRibbonFollow` → `Color` (und `ColorPlace1`) auf **Magenta (`#FF00FF`)** setzen.
   - **`234_ACT_PT`** → `PlayEmitter` → `efxrData` → Entry `234_P` → `TypeRibbonFollow` → `Color` (und `ColorPlace1`) auf **Knallgelb (`#FFFF00`)** setzen.

### Test-Batch B: Die 5 Phase-4-Kandidaten eindeutig bestätigen (`002`, `003`, `007`, `008`, `900`)
1. **`11_it03_002.efx.5571972`**: **`Actions`** → `ACT_PT` → `PlayEmitter` → `efxrData` → Entry `P_line` (`TypeRibbonLength.Color` & `ColorPlace1`) + Entry `GPUP` (`TypeGpuRibbonLength.Color`) auf **Neon-Grün (`#00FF00`)**.
2. **`11_it03_003.efx.5571972`**: `Entries` → `INV_P_fire` (`RgbCommon.GreenChColor`/`RedChColor`), `2_P_fire` (`RgbCommon.GreenChColor`) und `2_GPUP` (`TypeGpuBillboard.Color`) auf **Magenta (`#FF00FF`)**.
3. **`11_it03_007.efx.5571972`**: `Entries` → `glow` (`TypeBillboard3D.Color`) & `fire` (`RgbCommon.GreenChColor`) auf **Cyan (`#00FFFF`)**.
4. **`11_it03_008.efx.5571972`**: **`Actions`** → `ACT_PT` → `PlayEmitter` → `efxrData` → Entry `ribbon` (`TypeRibbonParticle.color1` & `RgbCommon.GreenChColor`) auf **Knallgelb (`#FFFF00`)**.
5. **`11_it03_900.efx.5571972`**: `Entries` → `0_elec` (`RgbCommon.GreenChColor`/`RedChColor`) + `0_GPUP` & `1_GPUP` (`TypeGpuRibbonLength.Color`) auf **Giftgrün (`#00FF80`)**.

> **Wichtig nach dem Marker-Test (Aufräum-Regel):**  
> Lösche nach der Notiz im Mapping-Dokument **alle** temporären Test-`.efx`-Dateien aus `E:\Modding\WaterBreathingLS\Mod_Build\natives\stm\art\vfx\effecteditor\weapon\it03\`, damit keine vergessenen Neon-Test-Overrides im Build zurückbleiben!

---

## 6. Konkreter Startpunkt für Phase 3 (MVP: Spirit Blade + Iai Spirit Slash)

Für einen schnellen, visuell beeindruckenden **MVP-Durchstich** in Phase 3 starten wir mit **exakt 2 EFX-Dateien** (die sofort alle roten Spirit-Blade-Schwertschweife und verzögerten Iai-/Multi-Slashes in fließendes Wasser-Breathing verwandeln):

### Exakte MVP-Dateien & Ziel-Emitter
1. **`11_it03_001.efx.5571972`** *(Spirit Blade I–III, Roundslash, Crimson Slash & Spirit-Schwertschweife)*:
   - **Haupt-Ribbons (Farb- & UVS-Umbau):** `0_ribbon`, `1_ribbon_R`, `1_ribbon_G`, `3_ribbon_R`, `3_ribbon_G`, `4_ribbon` (`TypeRibbonParticle` + `UVSequence` + `RgbCommon`)
   - **Verzerrungs-/Wasser-Glanz-Trail:** `1_PLG_trail` (`TypePolygonTrail` + `Distortion` + `RgbWater` — hier `SpecularColor` & `SheetColor` leicht auf Eisblau/Cyan tönen)
2. **`11_it03_005.efx.5571972`** *(Iai Spirit Slash Folge-Schnitte & Multi-Hit-Luft-Slashes)*:
   - **Eingebettete Ribbon-Emitter (in `Actions` → `PlayEmitter` → `efxrData`):**
     - `0_ACT_PT` → `0_P` (`TypeRibbonFollow`) & `0_PLG_trail` (`TypePolygonTrail`)
     - `1_ACT_PT` → `1_P` (`TypeRibbonFollow`) & `1_PLG_trail` (`TypePolygonTrail`)
     - `234_ACT_PT` → `234_P` (`TypeRibbonFollow`) & `234_PLG_trail` (`TypePolygonTrail`)
   - *(Optional nach Marker-Test-Bestätigung als 3. Datei für den Iai-Counter-Flash: `11_it03_002.efx.5571972` → `ACT_PT` → `P_line`, `P_glow1/2`, `GPUP`.)*

### Die 3 am besten passenden Wasser-/Schaum-Texturen aus `Original_Extracts\` (inkl. UVS-Nutzung)

Da MH-Wilds-EFX über `.uvs`-Dateien auf Texturen zugreifen, empfiehlt sich in Phase 3 **zuerst der native UVS-Swap** auf `Art/VFX/UVS/Common/11_cm_water_000.uvs` (und `11_cm_water_900.uvs` für GPU-Partikel) + Wasserblau/Cyan-Tönung (`#00A8FF` / `#66E0FF` / `#E6FAFF`), ergänzt um folgende **3 Top-Texturen** aus `Original_Extracts\natives\stm\art\vfx\texture\common\sequence\` (für direkte Zuordnung / Custom-Texturen in `Textures_WIP\`):

1. **`11_loopwater_000_alba.tex.241106027`** (`512×256` Base / `270 KB` Streaming)  
   - **Einsatz:** Primäre **Schwert-Ribbon-Textur** (`0_ribbon`, `1_ribbon_R/G`, `3_ribbon_R/G`, `4_ribbon` & `0_P`/`1_P`/`234_P`). Da es sich um eine nahtlos scrollbare Wasserstreifen-Textur handelt, harmoniert sie perfekt mit dem bereits vorhandenen `UVScroll`-Attribut der Longsword-Ribbons!
2. **`11_whitewater_000_alba.tex.241106027`** (`2048×2048`, `2,44 MB`, unstreamed)  
   - **Einsatz:** **Weißwasser-Gischt & Schaum-Kämme** (nativ angesprochen über `11_cm_water_000.uvs`, `SequenceNo = Range(6, 7)`, wie in `11_hit_elem_water.efx` `1_ww`/`2_ww` und `11_st101_waterfall_000.efx`). Ideal für die hellen, kontraststarken Anime-Schaumkanten auf dem zweiten Ribbon-Layer (`*_ribbon_G`).
3. **`11_water_000_alba.tex.241106027`** (`1024×1024` Base / `1,34 MB` Streaming) — *ergänzt durch **`11_water_900_alba.tex.241106027`** (`128×256` / `36 KB` Streaming)*  
   - **Einsatz:** **Dynamische Wasser-Spritzer & Tropfen-Streifen** (`11_cm_water_000.uvs` `SequenceNo = Range(2, 5)` für `TypeRibbonLength`/`TypeRibbonFollow` und `11_cm_water_900.uvs` `SequenceNo = Range(0, 1)` für `TypeGpuRibbonLength`-Spritzpartikel wie in `11_hit_elem_water.efx` `0_GPUP`/`1_GPUP`).

> **Phase-3-Kurzrezept im REE Content Editor:**  
> Ersetze in den MVP-Ribbons `UVSequence.UVSPath` von `Art/VFX/UVS/Common/11_cm_electrical_000.uvs` auf `Art/VFX/UVS/Common/11_cm_water_000.uvs` (`SequenceNo` `2–5` für Wasserstrahlen bzw. `6–7` für Gischt) und färbe `TypeRibbonParticle.color1` / `TypeRibbonFollow.Color` + `RgbCommon.GreenChColor` (Tiefblau `#0066FF`) & `RedChColor` (Gischt-Cyan `#80F0FF`) um.
