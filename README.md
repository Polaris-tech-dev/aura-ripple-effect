# Aura Ripple Effect

Single-ring key-press ripple lighting effect and a dark color picker for ASUS Aura Creator keyboards. **Unofficial, experimental.**

[中文说明](README.zh-CN.md)

![Color picker](docs/screenshots/color-picker-en.png)

## What it does

- **Idle:** the keyboard stays black.
- **Press a key:** a single ring expands from that key's position, in any solid color you choose, and fades out at the keyboard edge without bouncing back. After about 3 seconds the script ends and the keyboard goes black again.
- **Change color:** run `AuraRippleColor.exe` for a dark, native-looking "Color" window with a color ring, saturation/brightness square, RGB inputs, presets, standard swatches and custom swatches. Click **OK** and the keyboard updates in a few seconds.

The light effect itself is a custom `CustomLinearWave` script injected while Aura Creator saves its hidden Ripple project (see [How it works](docs/HOW_IT_WORKS.md)).

## Status and compatibility

- Tested with **Aura Creator 4.7.4.0** on Windows 11 (150% DPI) with the **G815LW** keyboard (117 LEDs, `WDL_NB_KB_RGB_LIGHTING`).
- The LED mapping is keyboard-specific. Only the G815LW template is tested; see [docs/PORTING.md](docs/PORTING.md) for adapting other keyboards.
- Aura Creator updates can change its UI automation IDs or project/script format and break this tool. Treat it as experimental.
- Requirements: Windows 10/11, Aura Creator 4.7.x installed, Windows PowerShell 5.1, .NET Framework 4.x (`csc.exe`, included with Windows 10/11; only needed to build the executables).
- No Python, no admin rights, no background service, no network access.

## Quick start

```powershell
# 1. Clone this repository, then build both executables and the live script
powershell -ExecutionPolicy Bypass -File .\build.ps1
```

`build.ps1` produces `AuraRippleColor.exe` (the color window) and `inject_ripple.exe` (the overwrite helper) in the repository root. If `ripple_effect.xml` does not exist yet, it is created from `template/ripple_effect.xml` (pure white).

2. **Make sure Aura Creator has a project named `ripple_probe`.**
   - Close Aura Creator.
   - Copy `template\ripple_probe.project.xml` to
     `%LOCALAPPDATA%\Packages\<AuraCreator package family name>\LocalState\UserFiles\ripple_probe.xml`
     (the package family name is normally `B9ECED6F.AURACreator_qmba6cd70vzyy`; the apply script finds it automatically via `Get-AppxPackage`).
   - Start Aura Creator and select `ripple_probe` in the top-right project dropdown.
   - This project file was exported on a machine with a G815LW keyboard, a ROG GLADIUS II CORE mouse and a Wallpaper device. If it does not load cleanly on your system, create your own Ripple project as described in [docs/PORTING.md](docs/PORTING.md) and save it as `ripple_probe`.

3. **Run `AuraRippleColor.exe`**, choose a color, click **OK**.

   What happens next:
   - the color (HSL) is written to `ripple_effect.xml` (only `<initColor>`, the waveform is untouched);
   - `scripts/apply_ripple.ps1` starts Aura Creator if it is not running, restores it if it is minimized, confirms that `ripple_probe` is selected (switching to it when another project such as `love` is selected), and clicks **Save and Apply**;
   - `inject_ripple.exe` waits for Aura Creator to rewrite `LocalState\UserScripts\ripple_probe.xml`, then replaces it with `ripple_effect.xml` and verifies the bytes stuck;
   - the new color appears on the keyboard.

   If Aura Creator was minimized, it is briefly restored for automation and minimized again afterwards. If it was closed, it is started and left open. If applying fails, the color window shows an error and restores `ripple_effect.xml`; the currently active lighting is not changed.

4. (Optional) Create a desktop shortcut to `AuraRippleColor.exe`.

> First run on a fresh checkout may show `inject_ripple.exe not found, building it...`; the apply script can build the injector automatically from `src/InjectRipple.cs`.

## Safety

- The tool **never clicks Save for, or modifies, the original `love` project**. `apply_ripple.ps1` confirms that `ripple_probe` is selected and refuses to continue otherwise.
- No ASUS binaries, DLLs or decompiled code are included. Only this project's own source, documentation and two small XML templates are distributed.
- Only local files under your own user profile and the UI of your own installed Aura Creator are used. No admin rights, no service, no driver, no network.
- `inject_log.json` is written next to the window for diagnostics (`"ok": true` on success).

## Command line

```powershell
# Color window (set AURARIPPLE_LANG=en or zh to force a language; default follows Windows UI language)
.\AuraRippleColor.exe

# Re-apply the current ripple_effect.xml (starts/restores Aura Creator as needed)
powershell -ExecutionPolicy Bypass -File .\scripts\apply_ripple.ps1

# Change the color without the GUI (#RRGGBB, #RGB, or a preset name such as white, pink, purple, cyan ...)
powershell -ExecutionPolicy Bypass -File .\scripts\set_color.ps1 "#FF3399"
.\scripts\color-cli.cmd pink

# Only edit ripple_effect.xml without applying
powershell -ExecutionPolicy Bypass -File .\scripts\set_color.ps1 purple -NoApply
```

`apply_ripple.ps1` also accepts `-Candidate <xml>`, `-Target <UserScripts xml>`, `-Log <json>` and `-TimeoutSeconds <n>`; `inject_ripple.exe <candidate> <target> <log> [timeoutSeconds]` can be tested on its own.

## Repository layout

```
AuraRippleColor.exe        built color window (gitignored; run build.ps1)
inject_ripple.exe          built injector (gitignored; run build.ps1)
ripple_effect.xml          live script used for the next apply (gitignored; initialized from template/)
custom_colors.txt          live custom swatches (gitignored; created with purple + white)
inject_log.json            last injector log (gitignored)
build.ps1                  builds both executables with the .NET Framework csc.exe
src/
  AuraRippleColor.cs       WinForms color picker source (Chinese/English UI)
  InjectRipple.cs          injector source (wait for write -> overwrite -> verify)
  app.manifest             DPI awareness + common controls
  app.ico                  color-ring application icon (original artwork)
scripts/
  apply_ripple.ps1         start/restore Aura Creator, wait for UI, pick ripple_probe, apply
  uia_invoke.ps1           invokes a UIA button (InvokePattern -> LegacyIAccessible -> mouse)
  set_color.ps1            RGB/hex/preset -> HSL initColor, then apply
  color-cli.cmd            thin wrapper around set_color.ps1
template/
  ripple_effect.xml        G815LW single-ring script, initColor = pure white
  ripple_probe.project.xml Aura Creator project file used to create the ripple_probe project
docs/
  HOW_IT_WORKS.md          how the wave, the color and the injection work
  PORTING.md               how to adapt other keyboards / Aura Creator versions
  screenshots/             color picker (Chinese and English)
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
