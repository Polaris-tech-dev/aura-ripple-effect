# Porting to other keyboards or Aura Creator versions

Only **Aura Creator 4.7.4.0 + G815LW** has been tested. This page explains what is device-specific and how to adapt the templates.

## What is device-specific

| File | Device-specific parts |
|---|---|
| `template/ripple_effect.xml` | In `<viewport><group key="Layer Probe_0">`, the keyboard `<device>` block: `<model>`, `<model_name>`, `<csv>`, `<type>`, `<location>` and the `<usage><led key="..."/>` list (117 LEDs for G815LW). Also the group/viewport names and effect key derived from the project layer. |
| `template/ripple_probe.project.xml` | The project's `<space>` devices (G815LW, ROG GLADIUS II CORE, WallPaper), the selected LED indexes in the layer (`<devices><device name="G815LW" ...>`), and the Ripple effect type `10`. |

Everything else (the `CustomLinearWave` 18-node table, `duration=3000`, `freq=0.166667`, `length=120`, `initColor` handling, scripts and executables) is device-independent.

## Adapting another keyboard

These steps have **not** been verified on a second keyboard. They describe how the tested template was constructed from a Ripple project.

1. **Create a probe project.**
   - With Aura Creator closed, back up `%LOCALAPPDATA%\Packages\<AuraCreator PFN>\LocalState\UserFiles\`.
   - Start Aura Creator, create a new project for your keyboard, add a layer named `Layer Probe` (or keep the default name) and give it the built-in **Ripple** effect; select some keys on the keyboard if Aura Creator asks for a selection. Name/save the project `ripple_probe` (the file must be `UserFiles\ripple_probe.xml`).
   - Click **Save and Apply** once.

2. **Capture the generated Ripple script as a reference.**
   - After saving, copy `LocalState\UserScripts\ripple_probe.xml` somewhere safe. It is the placeholder script Aura Creator generated for your keyboard and contains your device's real `<device>` entry and LED list.
   - It also shows the exact `<group key="...">` and `<viewport>` names Aura Creator expects for your project/layer names. In the tested project these are `Layer Probe_0` / `Ripple0`.

3. **Transfer the device block into `ripple_effect.xml`.**
   - Open your captured script and locate `<group key="...">...</group>` inside `<viewport>`.
   - Copy your keyboard's `<device>` element (the one with a non-empty `<usage>`) into `template/ripple_effect.xml` (or your live `ripple_effect.xml`) inside the `<group key="...">` block, replacing the G815LW device block.
   - Keep only entries for devices you actually want to drive; non-keyboard placeholders can keep an empty `<usage />` or be removed.
   - Make the group key and the `<effect key="Ripple0"><viewport>...</viewport>` value match the names from your captured script (or rename the layer in Aura Creator to match `Layer Probe`).

4. **Check the radial transform.**
   - The effect must contain `<viewportTransform><method key="radius"><input>keyPressX</input><input>keyPressY</input></method></viewportTransform>` so each LED's wave value is based on its distance from the pressed key. Compare with your captured script and adjust if your version uses different input names.

5. **Keep the wave and color blocks.**
   - Copy the whole `<effectList><effect key="Ripple0">...` block from `template/ripple_effect.xml`: `CustomLinearWave` with the 18 `<customized>` nodes, `bindToSlot` = `ALPHA`, and `<initColor>`.
   - If your keyboard is much larger or smaller, the ring leaves the keyboard at a different time. Useful knobs: `length` (ring scale/speed), `freq`, `duration` (keep `duration < 1 / freq` to avoid a second ring), and the width of the `0..0.025` node window (ring width).

6. **Test.**
   - Save the edited file as `ripple_effect.xml` next to `AuraRippleColor.exe`, run `scripts\apply_ripple.ps1`, and check `inject_log.json` for `"ok": true` and LightingService's log for `Apply Success, ModelName = ...`.
   - If the ring does not appear at all, compare your edited template against the captured placeholder script (tag names, device/usage, group and effect keys).

7. **Share it.** A working template for another keyboard is a great pull request: add `template/devices/<model>.xml` or a section in this document with the tested keyboard model, Aura Creator version and firmware.

## Adapting a different Aura Creator version

- UI Automation relies on these automation IDs: `FileListComboBox`, `SaveAndApplyButton`. You can inspect them with Accessibility Insights or Windows SDK `inspect.exe`; update `scripts/apply_ripple.ps1` and `scripts/uia_invoke.ps1` if they were renamed.
- The project/script file formats are not official. Compare a freshly generated `UserScripts\ripple_probe.xml` with the captured format in [HOW_IT_WORKS.md](HOW_IT_WORKS.md); if tags or the save order changed, the injector timing in `src/InjectRipple.cs` may need adjustment.
- The `<version>` tag in `template/ripple_effect.xml` is `4.7.4.0`; update it to match the version header Aura Creator writes in your generated script.

## What is intentionally not automated

`scripts/apply_ripple.ps1` does not try to build projects or LED mappings for you. Generating mappings automatically would require reverse engineering Aura Creator's per-device CSV/key tables and is untested; the manual steps above keep the tool honest about what is verified.
