# Monster Hunter Wilds – Water-Breathing Longsword VFX Mod
## Schritt-1-Upgrade Changelog (Wellen-Volumen, Nachziehen & Demon-Slayer-Kontrast)

**Build-Datum:** 2026-12-09  
**Scope:** Gezieltes visuelles Upgrade von `11_it03_001.efx.5571972` & `11_it03_005.efx.5571972` (`11_it03_000.efx.5571972` unverändert wie in Phase 3 mitgebaut; alle übrigen Phase-4-Dateien bleiben bis nach dem Ingame-Test unberührt).  
**Quelle (Originale):** `E:\Modding\WaterBreathingLS\Original_Extracts\natives\stm\art\vfx\effecteditor\weapon\it03\`  
**Mod-Build:** `E:\Modding\WaterBreathingLS\Mod_Build\natives\stm\art\vfx\effecteditor\weapon\it03\`  
**Deployed (REFramework LooseFileLoader):** `E:\SteamLibrary\steamapps\common\MonsterHunterWilds\natives\stm\art\vfx\effecteditor\weapon\it03\`  
**Patch-Tool:** `E:\Modding\WaterBreathingLS\Tools\WaterBreathingPatcher\Program.cs` (`.NET 10` + `REE-Lib.dll`, frischer `FileHandler`-Stream + automatische `EfxFile.Read()` Round-Trip-Verifikation)

---

## 1. Gebaute & verifizierte Dateien (SHA-256: `Mod_Build` = Game `natives`)

| Datei | Original | Patch | Delta | Round-Trip (`REE-Lib.dll`) | SHA-256 (identisch in `Mod_Build` & Spielordner) |
|---|---:|---:|---:|---|---|
| **`11_it03_000.efx.5571972`** | 6.551 B | 6.551 B | `0 B` | OK (`MHWilds`, 7 Entries, 0 Actions) | `4BAE21A749F9A457AEA645C9B0507EDA786D6FF8B57A0EBA17D9DE8E6796ADB2` *(unverändert zu Phase 3)* |
| **`11_it03_001.efx.5571972`** | 8.736 B | 8.676 B | `-60 B` | OK (`MHWilds`, 8 Entries, 0 Actions) | `282D20C726DF303260DC4BD39CEACED6A0F82B473D59FF00E1E4BB21C68F0367` |
| **`11_it03_005.efx.5571972`** | 14.163 B | 14.133 B | `-30 B` | OK (`MHWilds`, 8 Entries, 3 Actions) | `98F830439A70E86CA15021D82CB27F4CB176BA555C6C9EF92EBAD25F7903C92A` |

> Keine weiteren Dateien im `it03\`-Ordner (Phase-4-Dateien `002`, `003`, `004`, `007`, `008`, `900` sowie Basis-Schläge `11_pl_swordtrail_000.efx` sind unberührt).

---

## 2. Vorher / Nachher (Phase 3 MVP → Schritt-1-Wellen-Upgrade)

### 2.1 Binär verifizierte Geometrie- & Bewegungsfelder (`REE-Lib.dll`)
- **`EFXAttributeTypeRibbonParticle` (`11_it03_001`):** `ukn12` = Ribbon-Breite (Basis), `ukn29` = `ScalePlace2` (Tail-Skalierung entlang des Bogens), `ukn5` = `ColorRate`.
- **`EFXAttributeTypeRibbonFollow` (`11_it03_005`):** `SizeScalar` (`Range(0..s)`) = Ribbon-Breiten-/Größenskala, `ColorRate` = Leuchtkraft-Faktor.
- **`EFXAttributeLife` & `EFXAttributeRgbCommon`:** `KeepFrame` / `VanishFrame` sowie `GreenChVanishFrame` / `RedChVanishFrame` steuern das Nachziehen in der Luft.
- **`EFXAttributeUVScroll` & `EFXAttributeUVSequence`:** `vScrollAdd` / `vScrollAddCoef` und `PlaySpeed` steuern die Strömungsgeschwindigkeit entlang des Schwungs.

### 2.2 `11_it03_001.efx.5571972` (Spirit-Slash-Schwertschweife an `VFX_Attack`)

| Entry | Breite / Tail-Scale | Lebensdauer (`Life` & `RgbCommon`) | Kontrast & Leuchtkraft (`TypeRibbonParticle` + `RgbCommon`) | Strömung (`UVSequence` / `UVScroll`) |
|---|---|---|---|---|
| **`0_ribbon`** *(Crimson Slash / Spirit Blade I)* | `LocalPosition.Z`: `0` → **`-0.52`**<br>`Width (ukn12)`: `0.20` → **`0.90`**<br>`Nodes (color4)`: `5` → **`20`** *(4× längerer Bogen)*<br>`HeadScale (ukn27)`: `0.20` → **`0.35`** | `Keep`: `1` → **`4`**, `Vanish`: `20` → **`48f`**<br>`G-Vanish`: `9` → **`30f`**, `R-Vanish`: `20` → **`48f`** | `ukn5`: `35` → **`52`**<br>`G`: `#0066FF@6.0` → **`#0044FF@8.0`** (Kobalt-Kern)<br>`R`: `#66ECFF@10.0` → **`#E6FAFF@13.0`** (Weißwasser-Kamm) | `PlaySpeed`: `1.0` → **`1.15`**<br>`vScrollAdd`: `0` → **`-0.015`** (`Coef=0.98`) |
| **`1_ribbon_R`** *(Kern-Welle G1/2)* | `Width (ukn12)`: `0.50` → **`0.72`** (+44 %)<br>`ScalePlace2 (ukn29)`: `0.10` → **`0.28`** | `Keep`: `1` → **`3`** (`Vanish` bleibt `50f`) | `color1/ukn23`: `#0066FF` → **`#0044FF`** (Kobalt)<br>`ukn5`: `45` → **`58`**, `R`: `#0088FF@1.2` → **`#0066FF@1.55`** | `PlaySpeed`: `1.0` → **`1.15`**<br>`vScrollAdd`: `-0.001` → **`-0.018`** (`Coef=0.98`) |
| **`3_ribbon_R`** *(Kern-Welle G3)* | `Width (ukn12)`: `0.50` → **`0.72`** (+44 %)<br>`ScalePlace2 (ukn29)`: `0.10` → **`0.28`** | `Keep`: `1` → **`3`** (`Vanish` bleibt `50f`) | `color1/ukn23`: `#0066FF` → **`#0044FF`** (Kobalt)<br>`ukn5`: `38` → **`48`**, `R`: `#0088FF@1.2` → **`#0066FF@1.55`** | `PlaySpeed`: `1.0` → **`1.15`**<br>`vScrollAdd`: `-0.001` → **`-0.018`** (`Coef=0.98`) |
| **`1_ribbon_G`** *(Weißwasser-Gischt G1/2, `Seq 6–7`)* | `Width (ukn12)`: `0.40` → **`0.56`** (+40 %)<br>`ScalePlace2 (ukn29)`: `0.10` → **`0.28`** | `Keep`: `0` → **`2`**, `Vanish`: `20` → **`38f`**<br>`G-Keep`: `1` → **`3`**, `G-Vanish`: `20` → **`38f`** | `color1/ukn24`: `#66ECFF` → **`#80F4FF`** (Eis-Cyan)<br>`ukn5`: `28` → **`42`**, `G`: `#E6FAFF@1.15` → **`#E6FAFF@1.65`** | `PlaySpeed`: `1.0` → **`0.85`** *(weiche Schaumkämme wie `11_st101_waterfall`)* |
| **`3_ribbon_G`** *(Weißwasser-Gischt G3, `Seq 6–7`)* | `Width (ukn12)`: `0.40` → **`0.56`** (+40 %)<br>`ScalePlace2 (ukn29)`: `0.10` → **`0.28`** | `Keep`: `0` → **`2`**, `Vanish`: `20` → **`38f`**<br>`G-Keep`: `1` → **`3`**, `G-Vanish`: `20` → **`38f`** | `color1/ukn24`: `#66ECFF` → **`#80F4FF`** (Eis-Cyan)<br>`ukn5`: `24` → **`36`**, `G`: `#E6FAFF@1.15` → **`#E6FAFF@1.65`** | `PlaySpeed`: `1.0` → **`0.85`** |
| **`4_ribbon`** *(80f-Spirit-Welle)* | `Width (ukn12)`: `0.60` → **`0.84`** (+40 %)<br>`ScalePlace2 (ukn29)`: `0.20` → **`0.35`** | `Vanish` bleibt `80f`<br>`R-Vanish`: `50` → **`65f`** | `G`: `#0066FF@4.5` → **`#0044FF@6.0`**<br>`R`: `#66ECFF@2.0` → **`#E6FAFF@2.8`** | `PlaySpeed`: `1.0` → **`1.10`** (`vScrollAdd=-0.1` nativ erhalten) |
| **`1_PLG_trail`** *(Refraktion)* | unverändert | unverändert | `RgbWater.Specular`: `#99EEFF@1.10` → **`@1.15`**, `Sheet`: `#B8F0FF` | unverändert |

### 2.3 `11_it03_005.efx.5571972` (Verzögerte Multi-Hit-Luft-Schnitte — alle 3 `Actions → PlayEmitter`)

| Action → Entry | Größe (`SizeScalar`) | Lebensdauer (`Life` & `RgbCommon`) | Kontrast & Leuchtkraft (`TypeRibbonFollow` + `RgbCommon`) | Strömung (`UVSequence` / `UVScroll`) |
|---|---|---|---|---|
| **`0_ACT_PT` → `0_P`**<br>**`1_ACT_PT` → `1_P`** | `0..0.50` → **`0..0.72`** (+44 %) | `Keep`: `1` → **`3`**, `Vanish`: `14` → **`24f`**<br>`G/R-Keep`: `1` → **`3`**, `G/R-Vanish`: `12` → **`22f`** | `ColorRate`: `75` → **`95`**<br>`Color`: `#0066FF`, `Place1`: **`#80F4FF`**, `Place2`: **`#0044FF00`**<br>`G`: **`#0044FF@1.9`**, `R`: **`#E6FAFF@2.4`** | `PlaySpeed`: `1.0` → **`1.15`**<br>`vScrollAdd`: `0` → **`-0.018`** (`Coef=0.98`) |
| **`234_ACT_PT` → `234_P`** | `0..0.50` → **`0..0.72`** (+44 %) | `Keep`: `1` → **`3`**, `Vanish`: `14` → **`24f`**<br>`G/R-Keep`: `1` → **`3`**, `G/R-Vanish`: `12` → **`22f`** | `ColorRate`: `50` → **`68`**<br>`G`: **`#0044FF@1.9`**, `R`: **`#E6FAFF@2.4`** | `PlaySpeed`: `1.0` → **`1.15`**<br>`vScrollAdd`: `0` → **`-0.018`** (`Coef=0.98`) |
| **`0/1/234_PLG_trail`** | unverändert | `VanishFrame`: `10` → **`16f`** | `RgbWater.Specular`: `#99EEFF@1.15`, `Sheet`: `#B8F0FF` | unverändert |

---

## 3. Ingame-Test-Checkliste (Trainingsbereich)

1. **Crimson Slash I–III** *(auf roter/blauer Max-Gauge: `△ → △ → △`)*:  
   - Zieht `0_ribbon` jetzt deutlich breiter (+50 %) und fast doppelt so lange (`38f`) als klar erkennbare tiefblaue Welle mit weißer Gischt nach?
2. **Spirit Blade I → II → III → Spirit Roundslash** *(`R2`-Combo)*:  
   - Stehen die großen Wasserbögen (`1_ribbon_R/G`, `3_ribbon_R/G`) geschwungen in der Luft, statt sofort abzureißen?
   - Liegen die weißen Weißwasser-Gischtkämme (`*_G`, `38f`) klar kontrastreich über dem satten Kobaltblau (`*_R`)?
3. **Special Sheathe (`R2 + ×`) → Iai Spirit Slash (`R2`)**:  
   - Zeichnen die verzögerten Luft-Schnitte (`11_it03_005`) breitere, kräftigere und länger sichtbare (`24f`) Wasser-Schnitte?
4. **Spirit Helm Breaker (`R2 + △ → R2`) → Spirit Release Slash (`R2`)**:  
   - Harmonieren Abwärts-Slash (`11_it03_001`) und Multi-Hit-Salve (`11_it03_005`) ohne weißes HDR-Ausbrennen und ohne die Sicht auf die Puppe zu blockieren?
5. **Basis-Schläge (`△ → △ → △` ohne rote Gauge)**:  
   - Weiterhin unverändert neutral/dezent (`11_pl_swordtrail_000.efx`).

---

## 4. Direkte Tuning-Hebel (`Program.cs`)

| Beobachtung im Trainingsbereich | Parameter in `WaterBreathingPatcher\Program.cs` | Empfohlene Anpassung |
|---|---|---|
| **Wellen noch zu schmal / oder zu wuchtig** | `001`: `rp.ukn12` (`0.30` / `0.72` / `0.56` / `0.84`) & `rp.ukn29` (`0.28` / `0.35`)<br>`005`: `rf.SizeScalar.s` (`0.72`) | ±15–20 % anpassen |
| **Wellen stehen zu kurz / zu lang in der Luft** | `001`: `0_ribbon` & `*_ribbon_G` `VanishFrame` (`38`) + `RgbCommon.*VanishFrame`<br>`005`: `VanishFrame` (`24`) + `RgbCommon.*VanishFrame` (`22`) | ±6–10 Frames verschieben |
| **Gischt überstrahlt bei Tag ins flache Weiß** | `001`: `1/3_ribbon_G` `ukn5` (`42`/`36`), `GreenChIntensity` (`1.65`), `0_ribbon` `RedChIntensity` (`13.0`)<br>`005`: `ColorRate` (`95`/`68`), `RedChIntensity` (`2.4`) | Um 20–30 % senken |
| **Tiefblau wirkt zu dunkel oder zu blass** | `CobaltWaveBlue` (`#0044FFFF`), `1/3_ribbon_R` `ukn5` (`58`/`48`), `RedChIntensity` (`1.55`) | `ukn5` auf `65–72` oder Farbe leicht Richtung `#0055FF` heben |
| **Strömung wirkt zu schnell / zu langsam** | `PatchUvScroll(..., vScrollAdd: -0.015f / -0.018f)` & `playSpeed` (`1.15f` / `0.85f`) | `vScrollAdd` Richtung `-0.010` (ruhiger) oder `-0.030` (schneller) |
