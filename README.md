# Aura FX Lab

An independent, local **Aura Creator script XML generation, editing and management tool** with ready-to-use key-press lighting presets, a live virtual-keyboard preview and a dark color picker. **Unofficial — not affiliated with or endorsed by ASUS.**

[中文说明](README.zh-CN.md) · [Preview website](https://polaris-tech-dev.github.io/aura-ripple-effect/) · [Effect reference](docs/EFFECTS.md) · [How it works](docs/HOW_IT_WORKS.md) · [Porting](docs/PORTING.md)

![Aura FX Lab](docs/screenshots/color-picker-en.png)

## Interactive preview website

The `site/` folder is a dependency-free static website. Its contents are also mirrored to the dedicated **`gh-pages`** branch for GitHub Pages: **https://polaris-tech-dev.github.io/aura-ripple-effect/**

To publish it on your own fork: open the repository **Settings → Pages → Build and deployment**, set **Source** to **Deploy from a branch**, choose branch **`gh-pages`** and folder **`/ (root)`**, then click **Save**. GitHub builds the site automatically within about a minute. (No GitHub Actions workflow is required.)

- `index.html` — hub linking all demos and the repository/docs.
- `effects.html` — all 8 key-press effects; click any virtual key to trigger its ripple, switch between default colors and a custom color, pause the animation.
- `heartbeat.html` — 心跳节奏 / Heartbeat with independent Heart and Comet color pickers, synced lighter edge ring + rear ROG eye (LED 570) + top 5 lights, and the white outer ring that never covers the heart's bottom two keys.
- `aurora.html` — 极光之息 / Aurora Veil with 4 selectable themes (极光之息 / 樱花夜 / 深海微光 / 赛博霓虹) and live sliders for flow speed, star glow and comet glow (0% turns stars/comet off).

The same preview logic is built into the desktop app; the website is for trying the looks in any browser without installing anything.

### Download the Windows desktop app

One-click download: **https://polaris-tech-dev.github.io/aura-ripple-effect/download/Aura-FX-Lab.zip** (also linked from the preview site header and landing page).

The zip contains `AuraRippleColor.exe`, `inject_ripple.exe`, `scripts/`, `profiles/`, `src/`, docs and README. Extract the whole folder and run `AuraRippleColor.exe`; it needs Windows 10/11, Aura Creator 4.7.x and your own `ripple_probe` project. To rebuild the package, run `powershell -ExecutionPolicy Bypass -File .\scripts\package_release.ps1` — it runs `build.ps1`, stages a clean copy and writes `site/download/Aura-FX-Lab.zip` plus its `.sha256`.

## Project positioning and compliance

Aura FX Lab helps you **generate, edit and manage the XML script of your own Aura Creator project**, and ships with a set of good-looking presets:

- **Generate** — composes an Aura Creator script XML from a device profile plus an effect preset (duration, length, frequency, waveform nodes, `initColor`).
- **Edit** — switch presets, change colors with the picker or `scripts/set_color.ps1`, tune effect parameters in `src/Effects.cs`, and manage custom swatches.
- **Manage** — detects the applied preset and color from the live `ripple_effect.xml`, backs it up and rolls back on failure, remembers custom swatches, and re-applies the live XML on demand.
- **Presets** — eight ready-to-use key-press effects, plus the **Theme Presets** tab with five multi-layer presets: **心跳节奏 / Heartbeat** integrated from the original `love` project, and the four Aurora Veil themes (**极光之息 / Aurora Veil**, **樱花夜 / Sakura Night**, **深海微光 / Abyss Glow**, **赛博霓虹 / Neon Pulse**) with live flow-speed, star-glow and comet-glow sliders.

It is **not** a crack, DRM bypass, firmware tool, modified build of Aura Creator or a replacement service. It does not modify ASUS binaries or services, does not bypass licensing or paid features, requires no administrator rights and never touches the network. It only works with your own installed copy of Aura Creator and a `ripple_probe` Ripple project that you create or import. Applying an edited XML uses Windows UI Automation to trigger Aura Creator's own **Save and Apply** button and writes the generated XML to your own per-user script file; the details and limitations are documented in [DISCLAIMER.md](DISCLAIMER.md) and [docs/HOW_IT_WORKS.md](docs/HOW_IT_WORKS.md).

## What it does

- **8 key-press effects** built on Aura Creator's custom radial waveform (`CustomLinearWave`): press a key and the effect reacts from that key's position. No key pressed = black keyboard.
- **Live physical-keyboard preview**: renders the real G815LW keycaps from physical coordinates (`px,py`, 117 LEDs including the rear ROG eye at LED 570 drawn as an original eye glyph, realistic key widths/heights) while wave distances use the logical lighting grid (`gx,gy`). Click any key on the preview to trigger the selected key-press effect from that key; the same canvas previews Theme Presets layers.
- **Color picker**: color ring, saturation/brightness square, RGB inputs, presets, standard swatches and custom swatches. Each effect has its own default color; you can override it freely.
- **Bilingual UI (中文 / ENG)**: switch instantly with the **中文 / ENG** buttons at the bottom-left. Every label, tooltip, preset menu, gallery card and status message updates without losing the selected effect/preset, colors or sliders; the choice is saved to `ui_lang.txt` (and `AURARIPPLE_LANG` can still override it for one run).
- **Theme Presets — 心跳节奏 / Heartbeat**: a copied/generated script from the original `love` project stored in `profiles/G815LW/presets/heartbeat/`, applied through the `ripple_probe` carrier. Aura Creator treats earlier queue entries / lower `layer` indexes as upper layers, so the stack from top to bottom is `Comet3` → `Strobing4` → `Static3` → `Static2` → `Static0` → `Static1`:
  - `Comet3` (22-key comet, recolorable, default `#FFFFFF`) is on **top** of the heart, so it passes through the heart instead of being blocked;
  - `Strobing4` (21-key flashing heart, recolorable, default `#FF00CA`) owns the two bottom-row heart keys (`RightMenu` / `Snapshot`);
  - `Static3` (34 keys, the keyboard outer ring including the F-row and numpad **minus** those two heart keys) is steady white; because the white ring never targets the heart's bottom two keys, they stay black whenever the heart pulse is off instead of showing white underneath;
  - `Static2` (top 5 auxiliary lights, 5 LEDs) and `Static0` (edge ring: 12 edge LEDs plus the rear ROG eye LED 570, 13 LEDs) both follow the heart color with the same hue/saturation and +0.235 lightness;
  - `Static1` (2-zone mouse layer) stays as designed and the original `love.xml` is never modified or saved.
- **Independent preset colors**: in Theme Presets, click **爱心 / Heart** or **流星 / Comet** under the preview and use the color picker. The two target colors are independent; edge ring, rear ROG eye and top 5 lights stay synced to the heart's lighter shade. Opening the window auto-detects both colors from the live `ripple_effect.xml`.
- **Aurora Veil theme presets (4)**: `profiles/G815LW/presets/{aurora,sakura,abyss,neon}/` each contain a 13-layer script: a top Comet layer (`Comet0`), 3 star-breathing layers (`Breathing1`–`Breathing3`, 29 keys total), 6 rainbow-row breathing bands (`Breathing4`–`Breathing9`, covering all 98 keys), a dark night-sky base (`Static10`), bottom edge 12 LEDs + rear ROG eye LED 570 (`Breathing11`, 13 LEDs) and top 5 auxiliary lights (`Breathing12`). The four themes share the structure and differ only in palette and night-sky base color.
- **Preset sliders**: for the four Aurora themes the preset tab shows **Flow speed** (0.40×–1.80×, scales every `SineWave` breathing layer's `freq`), **Star glow** (0%–120%, scales star `initColor` HSL lightness) and **Comet glow** (0%–100%, scales the comet layer's `initColor` lightness). At 0% star/comet layers are written as transparent (`<max>0</max><min>0</min>` plus black color) so they turn off cleanly without darkening lower layers. Sliders update the preview instantly and are auto-detected from the live `ripple_effect.xml` when the app reopens.
- **Apply in one click**: the effect/preset + selected color(s) and slider values are written to `ripple_effect.xml` and applied through Aura Creator's Save and Apply flow; Aura Creator is started/restored automatically, only the `ripple_probe` project is ever saved, and **Aura Creator is minimized after applying while Aura FX Lab stays open** with a green “Applied to keyboard ✓” status so you can keep adjusting and apply again.

| # | Effect | Feel | Default color |
|---|---|---|---|
| 1 | 纯白涟漪 / Pure Ripple | classic clean single ring | `#FFFFFF` |
| 2 | 回声声呐 / Echo Sonar | three sonar rings leave the key one after another | `#66CCFF` |
| 3 | 心跳脉冲 / Heartbeat | lub-dub pair of rings, the second one softer | `#FF3399` |
| 4 | 静水滴 / Raindrop | wide, slow, soft ripple | `#7FD8FF` |
| 5 | 流星拖尾 / Comet Tail | bright thin ring with a soft fading tail | `#FFC24A` |
| 6 | 按键火星 / Key Spark | small warm spark around the pressed key (typing feedback) | `#FF7A00` |
| 7 | 柔光护盾 / Soft Halo | small mint halo blooming around the key | `#51FFB0` |
| 8 | 脉冲星 / Pulsar | bright ring followed by two weaker trailing rings | `#7DF9FF` |

Parameters and the effect model are documented in [docs/EFFECTS.md](docs/EFFECTS.md).

### Theme Presets: 心跳节奏 / Heartbeat

![Heartbeat preset, English UI](docs/screenshots/heartbeat-en.png)

Chinese UI: [docs/screenshots/heartbeat-zh.png](docs/screenshots/heartbeat-zh.png)

### Theme Presets: 极光之息 / Aurora Veil + 樱花夜 / Sakura Night + 深海微光 / Abyss Glow + 赛博霓虹 / Neon Pulse

All four themes live in `profiles/G815LW/presets/` (`aurora`, `sakura`, `abyss`, `neon`) and can be previewed online at [aurora.html](https://polaris-tech-dev.github.io/aura-ripple-effect/aurora.html). Each has an independent 13-layer script; Heartbeat has its own two color targets and does not show the three Aurora sliders.

## Status and compatibility

- Tested with **Aura Creator 4.7.4.0** on Windows 11 (150% DPI) with the **G815LW** profile (117 LEDs: 98 keys + 19 edge/aux LEDs including the rear ROG eye LED 570, `WDL_NB_KB_RGB_LIGHTING`).
- Single-peak (18 nodes), double-peak (35 nodes) and triple-peak (52 nodes) scripts were injected and accepted by LightingService (`Apply Success`). The **Heartbeat** preset (6 layers, 2 independent color targets, comet above heart, white outer ring excluding the heart's two bottom keys) and the **Aurora Veil** preset (13 layers, 11 `SineWave` breathing layers, 3 star layers, top comet, 34-key outer ring in Heartbeat) were applied through `ripple_probe` and accepted the same way. Sliders write/read back flow speed, star glow and comet glow; star 0% was verified on the live script. The preview is a calibrated approximation; real keyboard look is the reference.
- **Rear ROG eye (LED 570)**: on the tested ROG Strix G18 G815LW, Aura Creator exposes only the G815LW keyboard (117 LEDs), mouse and wallpaper; Armoury Crate still reports `SupportMatrixLED = 0` and `IsLEDMatrix = 0` (the AniMe matrix surface is not exposed), and `LedMatrix_LastScript.xml` is empty. However, a physical LED probe confirmed that **LED 570** (`<led key="570" />` in the G815LW keyboard `<usage>`) lights the rear ROG eye logo: lighting only LED 570 turned the rear eye magenta. The presets therefore include LED 570 in the edge followers (Heartbeat `Static0`, Aurora Veil `Breathing11`) so the rear eye follows their shade, and the preview draws LED 570 as an original stylized eye glyph (not an ASUS/ROG logo asset).
- **Device profiles**: everything device-specific lives in `profiles/<id>/`. Only `profiles/G815LW/` is included and tested; layouts without a numpad or with a different key count can be added as new profiles without touching code — see [docs/PORTING.md](docs/PORTING.md).
- Aura Creator updates can change its UI Automation IDs or project/script format and break this tool. Treat it as experimental.
- Requirements: Windows 10/11, Aura Creator 4.7.x, Windows PowerShell 5.1, .NET Framework 4.x (`csc.exe`, included with Windows 10/11; only needed to build).
- No Python, no admin rights, no background service, no network access.

## Quick start

```powershell
# 1. Clone this repository, then build both executables and the live script
powershell -ExecutionPolicy Bypass -File .\build.ps1
```

`build.ps1` produces `AuraRippleColor.exe` (Aura FX Lab window) and `inject_ripple.exe` (the overwrite helper) in the repository root. If `ripple_effect.xml` does not exist yet, it is initialized from the G815LW profile's pure-white base script (`profiles/G815LW/effect_base.xml`).

2. **Make sure Aura Creator has a project named `ripple_probe`.**
   - Close Aura Creator.
   - Copy `profiles\G815LW\ripple_probe.project.xml` to
     `%LOCALAPPDATA%\Packages\<AuraCreator package family name>\LocalState\UserFiles\ripple_probe.xml`
     (the package family name is normally `B9ECED6F.AURACreator_qmba6cd70vzyy`; the apply script finds it automatically via `Get-AppxPackage`).
   - Start Aura Creator and select `ripple_probe` in the top-right project dropdown.
   - This project file was exported on a machine with a G815LW keyboard, a ROG GLADIUS II CORE mouse and a Wallpaper device. If it does not fit your setup, create your own Ripple project as described in [docs/PORTING.md](docs/PORTING.md) and save it as `ripple_probe`.

3. **Run `AuraRippleColor.exe`**, pick an effect card in **Key effects** or open **Theme Presets** and pick **Heartbeat** or one of the four Aurora themes, adjust colors/sliders if you like, click **Apply**.

   What happens next:
   - the window composes the script for the selected effect + color (length, frequency, duration, waveform nodes, `initColor`) on top of the profile's base script, or patches the pattern script for a preset (color targets, lighter followers, flow-speed frequencies, star/comet brightness);
   - `scripts/apply_ripple.ps1` starts Aura Creator if it is not running, restores it if it is minimized, confirms that `ripple_probe` is selected (switching to it when another project such as `love` is selected), and clicks **Save and Apply**;
   - `inject_ripple.exe` waits for Aura Creator to rewrite `LocalState\UserScripts\ripple_probe.xml`, replaces it with the generated script and verifies the bytes stuck;
   - the keyboard switches to the new effect, **Aura Creator is minimized automatically and Aura FX Lab stays open** with the green status `已应用到键盘 ✓ / Applied to keyboard ✓` so you can keep adjusting and apply again.

   If Aura Creator was closed, it is started for automation and minimized afterwards. If applying fails, the window stays open, shows an error and restores the previous `ripple_effect.xml`; the currently active lighting is not changed. Opening the window again detects the effect/preset, colors and slider values from the live `ripple_effect.xml`.

> First run on a fresh checkout may show `inject_ripple.exe not found, building it...`; the apply script can build the injector automatically from `src/InjectRipple.cs`.

## Safety

- The tool **never clicks Save for, or modifies, the original `love` project**. `apply_ripple.ps1` confirms that `ripple_probe` is selected and refuses to continue otherwise.
- No ASUS binaries, DLLs or decompiled code are included. Only this project's own source, documentation, screenshots and profile data are distributed.
- Only local files under your own user profile and the UI of your own installed Aura Creator are used. No admin rights, no service, no driver, no network.
- `inject_log.json` is written next to the window for diagnostics (`"ok": true` on success).

## Command line

```powershell
# Aura FX Lab window (switch 中文 / ENG in the bottom-left; the choice is saved to ui_lang.txt.
# Default is the saved choice, or Windows UI language; AURARIPPLE_LANG=en|zh overrides it for this run)
.\AuraRippleColor.exe

# Re-apply the current live ripple_effect.xml (starts/restores Aura Creator as needed)
powershell -ExecutionPolicy Bypass -File .\scripts\apply_ripple.ps1

# Change the color of the current live effect without the GUI (#RRGGBB, #RGB, or preset name such as white, pink, purple, cyan ...)
powershell -ExecutionPolicy Bypass -File .\scripts\set_color.ps1 "#FF3399"
.\scripts\color-cli.cmd pink

# Only edit the initColor in ripple_effect.xml without applying
powershell -ExecutionPolicy Bypass -File .\scripts\set_color.ps1 purple -NoApply
```

`apply_ripple.ps1` also accepts `-Candidate <xml>`, `-Target <UserScripts xml>`, `-Log <json>` and `-TimeoutSeconds <n>`; `inject_ripple.exe <candidate> <target> <log> [timeoutSeconds]` can be tested on its own.

## Repository layout

```
AuraRippleColor.exe          built Aura FX Lab window (gitignored; run build.ps1)
inject_ripple.exe            built injector (gitignored; run build.ps1)
ripple_effect.xml            live script used for the next apply (gitignored; initialized from the profile)
custom_colors.txt            live custom swatches (gitignored; created with purple + white)
ui_lang.txt                  saved UI language choice, zh or en (gitignored)
inject_log.json              last injector log (gitignored)
build.ps1                    builds both executables with the .NET Framework csc.exe
src/
  AuraRippleColor.cs         entry point, color math, color wheel control
  MainForm.cs                Aura FX Lab window: preview, effect/preset galleries, color targets, color picker, apply flow
  Effects.cs                 8-effect catalog, waveform math, node builder, script composer, profile loader
  Presets.cs                 project presets (preset.ini + script.xml): layers, color targets, speed/star/comet sliders, preview sampling
  ProjectGallery.cs          preset card gallery (layer color chips, recolorable markers)
  Preview.cs                 device layout loader + animated physical-keyboard preview control (effects and presets)
  InjectRipple.cs            injector source (wait for write -> overwrite -> verify)
  app.manifest               DPI awareness + common controls
  app.ico                    color-ring application icon (original artwork)
scripts/
  apply_ripple.ps1           start/restore Aura Creator, wait for UI, pick ripple_probe, apply
  uia_invoke.ps1             invokes a UIA button (InvokePattern -> LegacyIAccessible -> mouse)
  set_color.ps1              RGB/hex/preset -> HSL initColor, then apply
  color-cli.cmd              thin wrapper around set_color.ps1
  package_release.ps1        build both exes and package site/download/Aura-FX-Lab.zip + .sha256
profiles/G815LW/
  profile.ini                profile metadata (id, device model/csv, file names)
  layout.csv                 key,gx,gy,px,py,name[,role] for the 117 LEDs: logical grid (gx,gy) for wave distances, physical (px,py) for rendering; optional role=eye marks the rear ROG eye (LED 570)
  effect_base.xml            G815LW CustomLinearWave base script (Pure Ripple, pure white)
  ripple_probe.project.xml   Aura Creator project file used to create the ripple_probe project
  presets/heartbeat/         Heartbeat preset: preset.ini (names, color targets, lighter layers, boost) + script.xml (6-effect script)
  presets/{aurora,sakura,abyss,neon}/  four Aurora Veil theme presets (13 layers each; palette + slider metadata in preset.ini)
site/
  index.html                 static preview-site landing page (GitHub Pages)
  effects.html               online preview of the 8 key-press effects + layout.json
  heartbeat.html             online Heartbeat preview (two layer color pickers)
  aurora.html                online Aurora Veil preview (4 themes, flow/star/comet sliders)
  download/Aura-FX-Lab.zip   one-click Windows desktop download + .sha256 (built by scripts/package_release.ps1)
docs/
  EFFECTS.md                 effect model, all parameters, how to add or tune effects
  HOW_IT_WORKS.md            how the wave, the color, the injection and the preview work
  PORTING.md                 how to add device profiles for other keyboards / Aura Creator versions
  screenshots/               Aura FX Lab window (Chinese and English) + Heartbeat preset screenshots
```

## Files Aura Creator touches

| Path | Purpose |
|---|---|
| `%LOCALAPPDATA%\Packages\<AuraCreator PFN>\LocalState\UserFiles\ripple_probe.xml` | Aura Creator project (`ripple_probe`) |
| `%LOCALAPPDATA%\Packages\<AuraCreator PFN>\LocalState\UserScripts\ripple_probe.xml` | script written by Aura Creator on Save and Apply; overwritten by this tool |
| `%ProgramFiles(x86)%\LightingService\script\LastScript.xml` | active script loaded by LightingService (written by Aura Creator, read-only for this tool) |

## Uninstall / restore

- Delete this folder (and the shortcut). Nothing is installed as a service or driver and no registry keys are created by this tool.
- To leave Aura Creator in its normal state, select another project in Aura Creator and click Save and Apply, or remove `ripple_probe.xml` from `UserFiles` with Aura Creator closed.

## License and disclaimer

MIT License. See [LICENSE](LICENSE) and [DISCLAIMER.md](DISCLAIMER.md). This project is not affiliated with or endorsed by ASUSTeK Computer Inc. ASUS, ROG, Aura, Aura Creator and Armoury Crate are trademarks of ASUSTeK Computer Inc.
