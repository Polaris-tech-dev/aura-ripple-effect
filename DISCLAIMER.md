# Disclaimer and compliance notes

## What Aura FX Lab is

Aura FX Lab is an independent, local **XML generation, editing and management tool for your own Aura Creator lighting scripts**, bundled with lighting presets. It helps you compose Aura Creator script XML from a device profile and an effect preset, edit colors and parameters, preview the result, and apply the edited XML to your own `ripple_probe` project. No part of this project is a crack, licence/DRM bypass, firmware flasher, modified copy of Aura Creator or replacement for ASUS services.

## How it applies changes

- The window generates the script XML locally (`src/Effects.cs` + `src/MainForm.cs`) and writes it to its own live file `ripple_effect.xml`; `scripts/set_color.ps1` edits the `initColor` block of that XML from the command line.
- When you click **Apply** (or run `scripts/apply_ripple.ps1`), Windows UI Automation is used to click the same **Save and Apply** button in your installed Aura Creator that you could click yourself. During that save, `inject_ripple.exe` (a local script-file writer) replaces `LocalState\UserScripts\ripple_probe.xml` with your generated XML and verifies the bytes stuck, so Aura Creator loads your edited script.
- The tool never modifies Aura Creator binaries, LightingService, drivers or system settings. It does not click Save for any project other than `ripple_probe` and never saves or modifies the `love` project.
- Everything happens inside the current user's own profile directories (`%LOCALAPPDATA%\Packages\B9ECED6F.AURACreator_*\LocalState\`). No administrator rights, no service, no network, no telemetry.

## Trademarks

- **Unofficial.** This project is not affiliated with, sponsored by, or endorsed by ASUSTeK Computer Inc. "ASUS", "ROG", "Republic of Gamers", "Aura", "Aura Creator", "Armoury Crate" and related names are trademarks of ASUSTeK Computer Inc. All trademarks are the property of their respective owners.
- The application icon (`src/app.ico`) and the stylized rear-eye preview glyph in `src/Preview.cs` / the website are original artwork, not ASUS or ROG logo assets. No ASUS logos, icons, fonts or screenshots of ASUS software are redistributed.

## No ASUS software is redistributed

This repository contains only original source code, documentation, screenshots and profile data under `profiles/G815LW/`:

- `effect_base.xml` and `ripple_probe.project.xml` — two small XML configuration files in formats used by Aura Creator (a generated lighting script base and a user project layout);
- `layout.csv` — a minimal `key,gx,gy,px,py,name[,role]` table derived from the local Aura Creator device definition `WDL_G815LW.csv` (LED index, grid position, physical preview position, key name and an optional `eye` role marker only; no binary data, images or ASUS code).

No ASUS executables, DLLs, installers, images or decompiled code are included.

## Experimental technique and scope

- The file formats and timing behaviour were determined by observing Aura Creator 4.7.4.0 and may change in any update.
- Tested only with Aura Creator 4.7.4.0 on Windows 11 with the G815LW keyboard. Other keyboards, firmware versions, Aura Creator versions and Windows display languages are untested; see `docs/PORTING.md` for adding a profile.
- The preview is a calibrated approximation; the keyboard is the final reference.

## Use at your own risk

This project is provided "AS IS", without warranty of any kind. It may stop working after an Aura Creator update, and it writes files inside Aura Creator's per-user package data. Keep backups of your own Aura Creator projects. The authors are not responsible for lost lighting profiles, broken effects or any other damage.

## Respect the vendor's terms

Reverse engineering and automation of third-party software may be restricted by the Aura Creator licence agreement or local law in your jurisdiction. This project does not bypass licensing, DRM or paid features; it only generates and edits XML for local configuration of software you already have installed and use. If you are unsure whether this is acceptable for you, do not use or redistribute it.
