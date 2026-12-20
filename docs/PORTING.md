# Porting to other keyboards or Aura Creator versions

Only **Aura Creator 4.7.4.0 + G815LW** has been tested. Device-specific data lives in **profiles** so adding another keyboard does not require code changes.

## How a profile is organised

```
profiles/
  G815LW/
    profile.ini              profile metadata (read by the window and layout loader)
    layout.csv               key,gx,gy,px,py,name[,role] for every LED (logical grid + physical preview position; optional role)
    effect_base.xml          base script: device mapping + default Pure Ripple waveform (pure white)
    ripple_probe.project.xml Aura Creator project (Ripple effect type 10) used to create ripple_probe
    presets/heartbeat/       optional project preset (preset.ini + script.xml) shown in the Theme Presets tab
```

`profile.ini` keys:

```ini
id=G815LW
name=G815LW laptop keyboard (117 LEDs: 98 keys + 19 edge/aux LEDs)
device_model=G815LW
device_csv=WDL_G815LW
grid_width=56
grid_height=19
layout=layout.csv
base_script=effect_base.xml
project=ripple_probe.project.xml
notes=...
```

`Aura FX Lab` picks the first directory under `profiles/` that contains a `profile.ini`. Different key counts and layouts (60 %, 65 %, 75 %, TKL, 96 %, full-size with numpad, laptops with or without numpad) are handled by `layout.csv`; the preview auto-fits the physical bounds (`px,py`) and draws named keys as physical keycaps with approximate real widths/heights, while unnamed edge/aux LEDs are drawn as small dots unless they carry the optional 7th `role` value `eye` (drawn as an original stylized eye glyph). Wave distances always use the logical lighting grid (`gx,gy`). A legacy 4-column `key,gx,gy,name` file still loads (physical coordinates then fall back to the grid coordinates), but physical keycaps need the 6-column format and the 7th `role` column is optional.

## What is device-specific

| File | Device-specific parts |
|---|---|
| `profiles/<id>/effect_base.xml` | In `<viewport><group key="Layer Probe_0">`, the keyboard `<device>` block: `<model>`, `<model_name>`, `<csv>`, `<type>`, `<location>` and the `<usage><led key="..."/>` list (117 LEDs for G815LW). Also the group/viewport names and effect key derived from the project layer. |
| `profiles/<id>/ripple_probe.project.xml` | The project's `<space>` devices (G815LW, ROG GLADIUS II CORE, WallPaper), the selected LED indexes in the layer (`<devices><device name="G815LW" ...>`), and the Ripple effect type `10`. |
| `profiles/<id>/layout.csv` | One row per LED used in `effect_base.xml`: `key,gx,gy,px,py,name[,role]`. `gx,gy` = logical lighting grid (`grid_x`,`grid_y`); `px,py` = physical key/LED position (`phy_x`,`phy_y`); `name` is the key name from the Aura Creator device CSV (empty for edge/aux LEDs); optional 7th column `role` selects a special preview glyph (`eye` for the G815LW rear ROG eye, LED 570). For G815LW it was derived from `LocalState\Devices\G815\WDL_G815LW.csv` (117 rows, grid bounds 0..50 × 0..13, physical bounds 0..40 × 0..29; named keys 3.6..36.7 × 7.8..16.9). |

Everything else (the 8 effects in `src/Effects.cs`, waveform math, node builder, preview math, scripts and executables) is device-independent.

## Adapting another keyboard

These steps have **not** been verified on a second keyboard. They describe how the tested G815LW profile was constructed from a Ripple project.

1. **Create a probe project.**
   - With Aura Creator closed, back up `%LOCALAPPDATA%\Packages\<AuraCreator PFN>\LocalState\UserFiles\`.
   - Start Aura Creator, create a new project for your keyboard, add a layer named `Layer Probe` (or keep the default name) and give it the built-in **Ripple** effect; select some keys on the keyboard if Aura Creator asks for a selection. Name/save the project `ripple_probe` (the file must be `UserFiles\ripple_probe.xml`).
   - Click **Save and Apply** once.

2. **Capture the generated Ripple script as a reference.**
   - After saving, copy `LocalState\UserScripts\ripple_probe.xml` somewhere safe. It is the placeholder script Aura Creator generated for your keyboard and contains your device's real `<device>` entry and LED list.
   - It also shows the exact `<group key="...">` and `<viewport>` names Aura Creator expects for your project/layer names. In the tested project these are `Layer Probe_0` / `Ripple0`.

3. **Create `profiles/<YOURID>/`.**
   - `ripple_probe.project.xml`: copy your saved `UserFiles\ripple_probe.xml`.
   - `effect_base.xml`: start from `profiles/G815LW/effect_base.xml` and replace the keyboard `<device>` block inside `<viewport><group key="...">` with your keyboard's `<device>` element (the one with a non-empty `<usage>`) from your captured script. Keep the G815LW non-keyboard placeholders only if your project has the same devices, otherwise use your own. Make the group key / effect viewport match the names from your captured script (or rename the layer in Aura Creator to `Layer Probe`). Update `<version>` to the version header Aura Creator wrote in your captured script.
   - `layout.csv`: copy the header line `key,gx,gy,px,py,name,role` and add one line for every `<led key="N"/>` in your `effect_base.xml` `<usage>`, reading `grid_x`, `grid_y`, `phy_x`, `phy_y` and `virtual_key` from Aura Creator's device definition CSV (`LocalState\Devices\<device folder>\<csv name>.csv`, rows `LED N,grid_x,grid_y,...`, columns: `grid_x`=2nd, `grid_y`=3rd, `phy_x`=6th, `phy_y`=7th, `virtual_key`=10th; write an empty name and `None` as empty).
   - `profile.ini`: copy the G815LW one and change `id`, `name`, `device_model`, `device_csv`, `grid_width`, `grid_height`.

4. **Keep the wave and color blocks.**
   - `profiles/G815LW/effect_base.xml` already contains the `<effectList><effect key="Ripple0">...` block with `CustomLinearWave` (18 nodes), `bindToSlot` = `ALPHA` and `<initColor>`. Do not change it when adapting a device.
   - The 8 effects and any future peak parameters are generated on top of this base script at apply time; see [EFFECTS.md](EFFECTS.md).

5. **Check the radial transform.**
   - The effect must contain `<viewportTransform><method key="radius"><input>keyPressX</input><input>keyPressY</input></method></viewportTransform>` so each LED's wave value is based on its distance from the pressed key. Compare with your captured script and adjust if your version uses different input names.

6. **Test.**
   - Keep only one profile folder while testing (or put your profile first alphabetically), run `AuraRippleColor.exe`, confirm the preview shows your layout and that clicking a key triggers the ring from the right place.
   - Apply an effect and check `inject_log.json` for `"ok": true` and LightingService's log for `Apply Success, ModelName = ...`.
   - If the ring does not appear at all, compare `effect_base.xml` against your captured placeholder script (tag names, device/usage, group and effect keys).

7. **Share it.** A working profile for another keyboard is a great pull request: add `profiles/<MODEL>/` and a section in this document with the tested keyboard model, Aura Creator version and firmware.

## Preview notes for other layouts

- Preview coordinates come from `px,py` in `layout.csv`; a TKL or 60 % keyboard simply yields a narrower layout. No numpad is required.
- Every LED with a `name` is drawn as a physical rounded keycap using approximate real widths/heights (Space, Backspace, Tab, CapsLock, Enter, Shifts, Controls, numpad keys and Add are handled); other keys use a standard 1.74 × 1.66 unit cap. `src/Preview.cs` holds the keycap table if a different model needs tuning.
- Edge/aux LEDs (empty `name`) are drawn as small dots, or as the stylized eye glyph when the optional `role` is `eye` (LED 570 on G815LW). Outer edge LEDs whose physical `py` lies far outside the key area (for example the G815LW chassis corner LEDs at `py` 0 and 29) are pulled into a compact frame around the keys in preset previews so they stay visible.
- A profile with fewer LEDs just means fewer keys/circles; nothing else changes.
- Project presets under `profiles/<id>/presets/<name>/` are optional per-profile data. Their `script.xml` must match the profile's device/group names; `preset.ini` lists editable color targets, layers that follow the first target in a lighter shade (`lighter_effects`, `lighter_boost`) and the script file.

## Adapting a different Aura Creator version

- UI Automation relies on these automation IDs: `FileListComboBox`, `SaveAndApplyButton`. You can inspect them with Accessibility Insights or Windows SDK `inspect.exe`; update `scripts/apply_ripple.ps1` and `scripts/uia_invoke.ps1` if they were renamed.
- The project/script file formats are not official. Compare a freshly generated `UserScripts\ripple_probe.xml` with the captured format in [HOW_IT_WORKS.md](HOW_IT_WORKS.md); if tags or the save order changed, the injector timing in `src/InjectRipple.cs` may need adjustment.

## What is intentionally not automated

`scripts/apply_ripple.ps1` and the GUI do not try to build profiles or LED mappings for you. Automatic capture of an arbitrary device's skeleton and layout (first-run wizard) is planned for a later phase; it needs samples from other devices to be verified. The manual steps above keep this release honest about what is tested.
