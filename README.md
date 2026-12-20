# Aura FX Lab

An independent, local **Aura Creator script XML generation, editing and management tool** with ready-to-use key-press lighting presets and static pixel-icon presets, a realistic live virtual-keyboard preview and a dark color picker. **Unofficial — not affiliated with or endorsed by ASUS.**

[中文说明](README.zh-CN.md) · [Effect reference](docs/EFFECTS.md) · [How it works](docs/HOW_IT_WORKS.md) · [Porting](docs/PORTING.md)

![Aura FX Lab](docs/screenshots/color-picker-en.png)

![Static icons](docs/screenshots/static-icons-en.png)

## Project positioning and compliance

Aura FX Lab helps you **generate, edit and manage the XML script of your own Aura Creator project**, and ships with a set of good-looking presets:

- **Generate** — composes an Aura Creator script XML from a device profile plus an effect preset (duration, length, frequency, waveform nodes, `initColor`).
- **Edit** — switch presets, change colors with the picker or `scripts/set_color.ps1`, tune key effects in `src/Effects.cs` or static icons in `src/StaticFx.cs`, and manage custom swatches.
- **Manage** — detects the applied preset and color from the live `ripple_effect.xml`, backs it up and rolls back on failure, remembers custom swatches, and re-applies the live XML on demand.
- **Presets** — eight key-press effects plus twelve static pixel-icon presets (each icon supports a custom color and five blink modes), all with a live preview on the real G815LW key layout.

It is **not** a crack, DRM bypass, firmware tool, modified build of Aura Creator or a replacement service. It does not modify ASUS binaries or services, does not bypass licensing or paid features, requires no administrator rights and never touches the network. It only works with your own installed copy of Aura Creator and a `ripple_probe` Ripple project that you create or import. Applying an edited XML uses Windows UI Automation to trigger Aura Creator's own **Save and Apply** button and writes the generated XML to your own per-user script file; the details and limitations are documented in [DISCLAIMER.md](DISCLAIMER.md) and [docs/HOW_IT_WORKS.md](docs/HOW_IT_WORKS.md).

## What it does

- **Two tabs: 按键特效 (Key Effects) and 静止灯效 (Static Icons).**
- **8 key-press effects** built on Aura Creator's custom radial waveform (`CustomLinearWave`): press a key and the effect reacts from that key's position. No key pressed = black keyboard.
- **12 static pixel icons** drawn on the keys (heart, smile, star, moon, check, cross, arrow, bolt, note, crown, ghost, gem). Each icon is single-color with its own default color and supports **five blink modes**: Steady, Breath, Slow blink, Fast blink and Heartbeat. Icons are generated as native Aura Creator XML waves (`ConstantWave`, `SineWave`, time-axis `CustomLinearWave`) that drive only the lit keys.
- **Live preview** on a realistic virtual keyboard drawn from the physical key coordinates of the device definition (`px, py`, wide keys included, 117 LEDs). In the key-effects tab, click any key to trigger the effect from it; static icons preview live with the selected blink envelope and color.
- **Static icons and key-press effects are exclusive:** applying a static icon replaces the current key-press effect on the keyboard; switch back to the key-effects tab and apply to restore it.
- **Color picker**: color ring, saturation/brightness square, RGB inputs, presets, standard swatches and custom swatches. Each preset has its own default color; you can override it freely.
- **Apply in one click**: the generated XML + color are written to `ripple_effect.xml` and applied through Aura Creator's Save and Apply flow; Aura Creator is started/restored automatically and only the `ripple_probe` project is ever saved.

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

**Static icons (静止灯效):** 心形 Heart `#FF3399` · 笑脸 Smile `#FFC24A` · 星星 Star `#FFD24A` · 月亮 Moon `#7FD8FF` · 对勾 Check `#51FFB0` · 叉号 Cross `#FF3B4E` · 箭头 Arrow `#00E5FF` · 闪电 Bolt `#B366FF` · 音符 Note `#7DF9FF` · 王冠 Crown `#FFB020` · 幽灵 Ghost `#B9E6FF` · 钻石 Gem `#66F0FF`. A “ROG” logo preset is intentionally not included: the key matrix is too coarse for a legible logo and official trademarks are avoided for compliance.

Parameters and the effect model are documented in [docs/EFFECTS.md](docs/EFFECTS.md).

## Status and compatibility

- Tested with **Aura Creator 4.7.4.0** on Windows 11 (150% DPI) with the **G815LW** profile (117 LEDs: 98 keys + 19 edge/aux LEDs, `WDL_NB_KB_RGB_LIGHTING`).
- Single-peak (18 nodes), double-peak (35 nodes) and triple-peak (52 nodes) key-effect scripts were injected and accepted by LightingService (`Apply Success`).
- Static icon scripts (Steady `ConstantWave`, Breath `SineWave` freq 0.4, Slow/Fast/Heartbeat time-axis `CustomLinearWave`, limited to the icon's LED subset) were injected and accepted by LightingService (`Apply Success`).
- The preview is a calibrated approximation; the real keyboard is the reference. Unlisted LEDs outside an icon's subset are expected to stay dark (confirm on hardware when validating a new profile).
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

3. **Run `AuraRippleColor.exe`**, choose the **Key Effects** or **Static Icons** tab, pick a card, adjust the color (and blink mode for icons), click **Apply**.

   What happens next:
   - the window composes the script for the selected effect + color (length, frequency, duration, waveform nodes, `initColor`) on top of the profile's base script;
   - `scripts/apply_ripple.ps1` starts Aura Creator if it is not running, restores it if it is minimized, confirms that `ripple_probe` is selected (switching to it when another project such as `love` is selected), and clicks **Save and Apply**;
   - `inject_ripple.exe` waits for Aura Creator to rewrite `LocalState\UserScripts\ripple_probe.xml`, replaces it with the generated script and verifies the bytes stuck;
   - the keyboard switches to the new effect.

   If Aura Creator was minimized, it is briefly restored for automation and minimized again afterwards. If it was closed, it is started and left open. If applying fails, the window shows an error and restores the previous `ripple_effect.xml`; the currently active lighting is not changed. Opening the window again detects the effect and color from the live `ripple_effect.xml`.

> First run on a fresh checkout may show `inject_ripple.exe not found, building it...`; the apply script can build the injector automatically from `src/InjectRipple.cs`.

## Safety

- The tool **never clicks Save for, or modifies, the original `love` project**. `apply_ripple.ps1` confirms that `ripple_probe` is selected and refuses to continue otherwise.
- No ASUS binaries, DLLs or decompiled code are included. Only this project's own source, documentation, screenshots and profile data are distributed.
- Only local files under your own user profile and the UI of your own installed Aura Creator are used. No admin rights, no service, no driver, no network.
- `inject_log.json` is written next to the window for diagnostics (`"ok": true` on success).

## Command line

```powershell
# Aura FX Lab window (set AURARIPPLE_LANG=en or zh to force a language; default follows Windows UI language)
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
inject_log.json              last injector log (gitignored)
build.ps1                    builds both executables with the .NET Framework csc.exe
src/
  AuraRippleColor.cs         entry point, color math, color wheel control
  MainForm.cs                Aura FX Lab window: preview, effect gallery, color picker, apply flow
  Effects.cs                 8-effect catalog, waveform math, node builder, script composer, profile loader
  StaticFx.cs                12 static icon presets, 5x5 icon mapping, blink envelopes, static/blink script builder + detection
  Preview.cs                 device layout loader + animated virtual keyboard preview control (wave + static modes)
  InjectRipple.cs            injector source (wait for write -> overwrite -> verify)
  app.manifest               DPI awareness + common controls
  app.ico                    color-ring application icon (original artwork)
scripts/
  apply_ripple.ps1           start/restore Aura Creator, wait for UI, pick ripple_probe, apply
  uia_invoke.ps1             invokes a UIA button (InvokePattern -> LegacyIAccessible -> mouse)
  set_color.ps1              RGB/hex/preset -> HSL initColor, then apply
  color-cli.cmd              thin wrapper around set_color.ps1
profiles/G815LW/
  profile.ini                profile metadata (id, device model/csv, file names)
  layout.csv                 key,gx,gy,px,py,name for the 117 LEDs (lighting grid + physical key coordinates, derived from Aura Creator's WDL_G815LW.csv)
  effect_base.xml            G815LW CustomLinearWave base script (Pure Ripple, pure white)
  ripple_probe.project.xml   Aura Creator project file used to create the ripple_probe project
docs/
  EFFECTS.md                 key-press effect model, static icons, blink modes, parameters, tuning
  HOW_IT_WORKS.md            how the wave, the color, the injection and the preview work
  PORTING.md                 how to add device profiles for other keyboards / Aura Creator versions
  screenshots/               Aura FX Lab: key effects and static icons (Chinese and English)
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
