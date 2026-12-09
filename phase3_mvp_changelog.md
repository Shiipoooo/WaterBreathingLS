# Monster Hunter Wilds – Water-Breathing Longsword VFX Mod
## Phase 3 (MVP) Changelog & Ingame-Test-Checkliste

**Build-Datum:** 2026-12-09  
**Quelle (unveränderte Originale):** `E:\Modding\WaterBreathingLS\Original_Extracts\natives\stm\art\vfx\effecteditor\weapon\it03\`  
**Mod-Build:** `E:\Modding\WaterBreathingLS\Mod_Build\natives\stm\art\vfx\effecteditor\weapon\it03\`  
**Deployed (REFramework LooseFileLoader):** `E:\SteamLibrary\steamapps\common\MonsterHunterWilds\natives\stm\art\vfx\effecteditor\weapon\it03\`  
**Patch-Tool:** `E:\Modding\WaterBreathingLS\Tools\WaterBreathingPatcher\Program.cs` (`.NET 10` + `REE-Lib.dll`, inkl. automatischer `EfxFile.Read()` Round-Trip-Verifikation)

---

## 1. Übersicht der gebauten & verifizierten MVP-Dateien

| Datei | Original-Größe | Patch-Größe | Delta | Round-Trip (`REE-Lib.dll`) | SHA-256 (Mod_Build = Game natives) |
|---|---:|---:|---:|---|---|
| **`11_it03_000.efx.5571972`** | 6.551 B | 6.551 B | `0 B` | OK (`MHWilds`, 7 Entries, 0 Actions) | `4BAE21A749F9A457AEA645C9B0507EDA786D6FF8B57A0EBA17D9DE8E6796ADB2` |
| **`11_it03_001.efx.5571972`** | 8.736 B | 8.676 B | `-60 B` *(6× UVS-Pfad 5 Chars kürzer)* | OK (`MHWilds`, 8 Entries, 0 Actions) | `400AEC7D7C850E2CB39B71B5A95104D5995369DDE6403227017CAFECCAC748CA` |
| **`11_it03_005.efx.5571972`** | 14.163 B | 14.133 B | `-30 B` *(3× UVS-Pfad 5 Chars kürzer)* | OK (`MHWilds`, 8 Entries, 3 Actions) | `52741E7FA9E956385C6BD9D267B03924104D2184F60FE984C8C31E6712F2512A` |

> **Hinweis zur Dateigröße & Sauberkeit:** Alle 3 Dateien wurden per `EfxFile.WriteTo()` in frische Streams geschrieben (keine überhängenden Tail-Bytes). Alte Neon-Marker-Testdateien wurden sowohl aus `Mod_Build\` als auch aus dem Spielordner vollständig entfernt. Normale Basis-Schläge (`11_pl_swordtrail_000.efx`) bleiben unangetastet und dezent.

---

## 2. Detailliertes Parameter-Changelog

### 2.1 `11_it03_001.efx.5571972` (Spirit-Schwertschweife an `VFX_Attack`)
*Spirit Blade I–III, Spirit Roundslash, Crimson Slash, Spirit Helm Breaker Abwärts-Slash, Spirit Release Slash, Focus Strike*

| Entry | `UVSequence.UVSPath` | `SequenceNo` / `PatternNo` | `TypeRibbonParticle` (RGBA & Intensity `ukn5`) | `RgbCommon` / `RgbWater` / `Distortion` |
|---|---|---|---|---|
| **`0_ribbon`** (`Group_0`) | `Art/VFX/UVS/Common/11_cm_water_000.uvs` *(vorher `11_cm_electrical_000.uvs`)* | `Seq 2–5` / `Pat 10–24` *(vorher `4–5` / `0–1`)* | `color1`: `#0077FFFF`<br>`ukn22` (Head): `#66ECFF00`<br>`ukn23` (Body): `#0088FFFF`<br>`ukn24` (Tail): `#66ECFFFF`<br>`ukn5`: `35` *(vorher `50`)* | `GreenChColor`: `#0066FFFF` (`Int=6.0`, vorher `10.0`)<br>`RedChColor`: `#66ECFFFF` (`Int=10.0`, vorher `20.0`) |
| **`1_ribbon_R`** (`Group_1/2`, Wasserstrom) | `Art/VFX/UVS/Common/11_cm_water_000.uvs` | `Seq 2–5` / `Pat 10–24` | `color1`: `#0066FFFF`<br>`ukn22`: `#0088FF1A`<br>`ukn23`: `#0066FFFF`<br>`ukn24`: `#0088FFFF`<br>`ukn5`: `45` *(vorher `80`)* | `GreenChColor`: `#0066FF00` *(muted, A=0)*<br>`RedChColor`: `#0088FFFF` (`Int=1.2`, vorher `1.0`) |
| **`1_ribbon_G`** (`Group_1/2`, Gischt/Weißwasser) | `Art/VFX/UVS/Common/11_cm_water_000.uvs` | `Seq 6–7` / `Pat 0–32` | `color1`: `#66ECFFFF`<br>`ukn22`: `#E6FAFF00`<br>`ukn23`: `#E6FAFFFF`<br>`ukn24`: `#66ECFFFF`<br>`ukn5`: `28` *(vorher `80`)* | `GreenChColor`: `#E6FAFFFF` (`Int=1.15`, vorher `1.0`)<br>`RedChColor`: `#66ECFF00` *(muted, A=0)* |
| **`3_ribbon_R`** (`Group_3`, Wasserstrom) | `Art/VFX/UVS/Common/11_cm_water_000.uvs` | `Seq 2–5` / `Pat 10–24` | `color1`: `#0066FFFF`<br>`ukn22`: `#0088FF1A`<br>`ukn23`: `#0066FFFF`<br>`ukn24`: `#0088FFFF`<br>`ukn5`: `38` *(vorher `60`)* | `GreenChColor`: `#0066FF00` *(muted, A=0)*<br>`RedChColor`: `#0088FFFF` (`Int=1.2`, vorher `1.0`) |
| **`3_ribbon_G`** (`Group_3`, Gischt/Weißwasser) | `Art/VFX/UVS/Common/11_cm_water_000.uvs` | `Seq 6–7` / `Pat 0–32` | `color1`: `#66ECFFFF`<br>`ukn22`: `#E6FAFF00`<br>`ukn23`: `#E6FAFFFF`<br>`ukn24`: `#66ECFFFF`<br>`ukn5`: `24` *(vorher `60`)* | `GreenChColor`: `#E6FAFFFF` (`Int=1.15`, vorher `1.0`)<br>`RedChColor`: `#66ECFF00` *(muted, A=0)* |
| **`4_ribbon`** (`Group_4`, 80f-Spirit-Trail) | `Art/VFX/UVS/Common/11_cm_water_000.uvs` | `Seq 2–5` / `Pat 10–24` | `color1`: `#0088FFFF`<br>`ukn22`: `#E6FAFF00`<br>`ukn23`: `#66ECFFFF`<br>`ukn24`: `#0066FF00`<br>`ukn5`: `1` *(unverändert)* | `GreenChColor`: `#0066FFFF` (`Int=4.5`, vorher `5.0`)<br>`RedChColor`: `#66ECFFFF` (`Int=2.0`, vorher `1.0`) |
| **`1_PLG_trail`** (`Group_1/2`, Refraktion) | `Art/VFX/UVS/Common/11_cm_null.uvs` *(unverändert)* | `Seq 1–2` / `Pat 0–1` *(unverändert)* | *(TypePolygonTrail unverändert)* | `RgbWater.SpecularColor`: `#99EEFFFF` (`Int=1.1`)<br>`RgbWater.SheetColor`: `#B8F0FFFF` (`Int=1.0`)<br>`Distortion.SpecularColor`: `#99EEFFFF` |

---

### 2.2 `11_it03_005.efx.5571972` (Verzögerte Multi-Hit-Luft-Schnitte)
*Iai Spirit Slash Counter, Spirit Helm Breaker Luft-Schnitte, Spirit Release Slash Multi-Slashes — alle 3 eingebetteten `Actions → PlayEmitter → efxrData`*

| Action → Entry | `UVSequence.UVSPath` | `SequenceNo` / `PatternNo` | `TypeRibbonFollow` (RGBA & `ColorRate`) | `RgbCommon` / `RgbWater` / `Distortion` |
|---|---|---|---|---|
| **`0_ACT_PT` → `0_P`** | `Art/VFX/UVS/Common/11_cm_water_000.uvs` | `Seq 2–5` / `Pat 10–24` | `Color`: `#0077FFFF`<br>`HeadColor`: `#E6FAFF00`<br>`ColorPlace1`: `#66ECFFFF`<br>`ColorPlace2`: `#0066FF00`<br>`ColorRate`: `75` *(vorher `200`)* | `GreenChColor`: `#0066FFFF` (`Int=1.4`, vorher `1.0`)<br>`RedChColor`: `#66ECFFFF` (`Int=1.8`, vorher `1.0`) |
| **`1_ACT_PT` → `1_P`** | `Art/VFX/UVS/Common/11_cm_water_000.uvs` | `Seq 2–5` / `Pat 10–24` | `Color`: `#0077FFFF`<br>`HeadColor`: `#E6FAFF00`<br>`ColorPlace1`: `#66ECFFFF`<br>`ColorPlace2`: `#0066FF00`<br>`ColorRate`: `75` *(vorher `200`)* | `GreenChColor`: `#0066FFFF` (`Int=1.4`)<br>`RedChColor`: `#66ECFFFF` (`Int=1.8`) |
| **`234_ACT_PT` → `234_P`** | `Art/VFX/UVS/Common/11_cm_water_000.uvs` | `Seq 2–5` / `Pat 10–24` | `Color`: `#0077FFFF`<br>`HeadColor`: `#E6FAFF00`<br>`ColorPlace1`: `#66ECFFFF`<br>`ColorPlace2`: `#0066FF00`<br>`ColorRate`: `50` *(vorher `100`)* | `GreenChColor`: `#0066FFFF` (`Int=1.4`)<br>`RedChColor`: `#66ECFFFF` (`Int=1.8`) |
| **`0/1/234_PLG_trail`** | `Art/VFX/UVS/Common/11_cm_null.uvs` *(unverändert)* | `Seq 1–2` / `Pat 0–1` *(unverändert)* | *(TypePolygonTrail unverändert)* | `RgbWater.SpecularColor`: `#99EEFFFF` (`Int=1.1`)<br>`RgbWater.SheetColor`: `#B8F0FFFF`<br>`Distortion.SpecularColor`: `#99EEFFFF` |

---

### 2.3 `11_it03_000.efx.5571972` (Globale Spirit-Gauge-Klingen-Aura)
*Steuert `app.EffectPlEmissiveControl` auf allen Langschwertern*

| Spirit-Stufe | Entry | Vorher (`TypeNoDraw.Color`) | Neu (`TypeNoDraw.Color`) | Visuelle Rolle |
|---|---|---|---|---|
| **Stufe 1 (Weiß / `Group_0`)** | `0_PLE_wep`, `1_PLE_wep_IMP0` | `#CCEEFFFF` | **`#CCF4FFFF`** | Sanftes Eis-Weiß / Hell-Cyan |
| **Stufe 2 (Gelb / `Group_1`)** | `1_PLE_wep`, `1_PLE_wep_IMP` | `#FF661AFF` | **`#1AA3FFFF`** | Leuchtendes Aquablau |
| **Stufe 3 (Rot / `Group_2`)** | `2_PLE_wep` | `#FF000DFF` | **`#0055FFFF`** | Intensives, tiefes Water-Breathing-Saphir (klar von Stufe 1 & 2 unterscheidbar) |
| **Stufe 3 Impuls (`Group_2`)** | `2_PLE_wep_IMP` | `#FF000DFF` | **`#00CCFFFF`** | Kurzer, heller Cyan-Impuls (10 Frames) beim Erreichen der höchsten Stufe |

---

## 3. Ingame-Test-Checkliste (Trainingsbereich)

1. **Normale Basis-Combo (`△ → △ → △`):**  
   Muss weiterhin **neutral/dezent transparent** bleiben (`11_pl_swordtrail_000.efx` unverändert).
2. **Spirit Blade I → II → III → Spirit Roundslash (`R2`-Combo):**  
   - Tiefe ozeanblaue Wasser-Ribbons (`*_R`) + helle Eis-Cyan/Schaum-Gischt (`*_G`) sichtbar?
   - Klingen-Aura wechselt sauber: **Eis-Weiß (`#CCF4FF`) → Aquablau (`#1AA3FF`) → Tiefes Saphir (`#0055FF`)** mit kurzem Cyan-Flash beim Stufenaufstieg?
3. **Crimson Slash I–III (auf höchster Spirit-Stufe `△ → △ → △`):**  
   - Harmonieren die tiefblauen Klingen-Aura-Reflexe und die blauen/cyan Wasser-Trails ohne Rot-Stich?
4. **Special Sheathe (`R2 + ×`) → Iai Spirit Slash (`R2` gegen Puppen-Angriff):**  
   - Verzögerte Multi-Hit-Luft-Schnitte (`11_it03_005`) erscheinen als dynamische blau-cyan Wasser-Schnitte mit wasserblauem Glanz-Trail?
5. **Spirit Helm Breaker (`R2 + △ → R2`) → Spirit Release Slash (`R2`):**  
   - Abwärts-Slash (`11_it03_001`) und alle verzögerten Luft-Treffer-Salven (`11_it03_005`) sauber in Wasserblau/Gischt-Cyan ohne HDR-Überstrahlung?
6. **Licht-Check (Tag / Schatten / Nacht):**  
   - Sind die Trails sowohl im hellen Trainingsbereich als auch im Schatten klar erkennbar, ohne ins reine Weiß auszubrennen?

---

## 4. Schnell-Tuning-Hebel (falls Nachjustierung gewünscht)

Alle Werte liegen zentral in `E:\Modding\WaterBreathingLS\Tools\WaterBreathingPatcher\Program.cs` und lassen sich per `dotnet run` in 2 Sekunden neu bauen:

| Beobachtung Ingame | Parameter zum Anpassen in `Program.cs` | Empfohlene Richtung |
|---|---|---|
| **Spirit-Trails zu hell / überstrahlen ins Weiß** | `11_it03_001`: `ukn5` (`0_ribbon`: `35`, `1_ribbon_R`: `45`, `1_ribbon_G`: `28`) & `RgbCommon.*Intensity`<br>`11_it03_005`: `ColorRate` (`75` / `50`) | Um 30–40 % senken (z. B. `ukn5` auf `20–30`, `ColorRate` auf `35–50`) |
| **Spirit-Trails bei Tageslicht zu blass / schwach** | `ukn5` / `ColorRate` & `RgbCommon.GreenChIntensity` / `RedChIntensity` | Um 25–50 % erhöhen (z. B. `ukn5` auf `55–65`, `RedChIntensity` auf `1.5–2.0`) |
| **Zu wenig weißer Schaum / Gischt-Kontrast** | `1_ribbon_G` / `3_ribbon_G`: `ukn5` (`28`/`24`) & `GreenChIntensity` (`1.15`) | `ukn5` auf `35–45` erhöhen, `GreenChIntensity` auf `1.5` |
| **Wasser-Textur wirkt zu statisch oder zu „punktförmig“** | `PatchUvSeq`: `SequenceNo` (`2–5`) & `PatternNo` (`10–24`) | Auf `Seq 4–5` (längere Wasserstrahlen wie `0_P_wat1`) oder `Seq 6–7` (dichtere Weißwasser-Strömung) einschränken |
| **Trails zu kurz / verschwinden zu schnell** | `EFXAttributeLife.VanishFrame` (`0_ribbon`: `20`, `1_ribbon_G`: `20`, `1_ribbon_R`: `50`) | `VanishFrame` um `+10` bis `+15` Frames anheben |
| **Klingen-Aura Stufe 2 vs. Stufe 3 zu ähnlich** | `AuraYellowStage` (`#1AA3FFFF`) vs. `AuraRedStage` (`#0055FFFF`) | `AuraYellowStage` heller/türkiser (`#33E6FFFF`) oder `AuraRedStage` tiefer/violett-saphir (`#0033FFFF`) setzen |
