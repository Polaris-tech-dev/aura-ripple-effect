# How it works

Aura FX Lab is an independent XML generation, editing and management tool for your own Aura Creator script files, with built-in lighting presets. Everything below was determined by observing Aura Creator 4.7.4.0 and its local files. It is not official documentation and may change between versions.

## 1. Where Aura Creator keeps projects and scripts

For the MSIX-packaged Aura Creator (`B9ECED6F.AURACreator`), per-user data lives under:

```
%LOCALAPPDATA%\Packages\<PackageFamilyName>\LocalState\
  UserFiles\<project>.xml      project files shown in the top-right dropdown
  UserScripts\<project>.xml    script generated when "Save and Apply" is clicked
```

When **Save and Apply** is clicked for the selected project, Aura Creator:

1. rewrites `UserScripts\<project>.xml` (truncating it to 0 bytes first, then writing the placeholder script),
2. hands that script to the lighting pipeline (`SetScript` -> `SaveLastScript`),
3. LightingService loads it and copies it to `C:\Program Files (x86)\LightingService\script\LastScript.xml` and logs `Apply Success, ModelName = WDL_NB_KB_RGB_LIGHTING`.

The project file (`profiles/G815LW/ripple_probe.project.xml`) is a normal Aura Creator project:

- one layer `Layer Probe`, trigger `OneClick`, visibility on;
- the G815LW keyboard plus placeholder entries for a WallPaper and a ROG GLADIUS II CORE mouse;
- one effect of type `10` (the built-in Ripple effect).

A project with the Ripple effect is used because Aura Creator then generates a Ripple-shaped script for `ripple_probe`, and `UserScripts\ripple_probe.xml` is the file it rewrites on Save and Apply. That file is what this tool replaces.

## 2. The custom script

`profiles/G815LW/effect_base.xml` is a script in Aura Creator's internal `AURA_Creator` format, not the project format. Important parts (single line, abridged):

```xml
<root>
  <header>AURA_Creator</header><version>4.7.4.0</version>
  <effectProvider><period>0</period><queue>
    <effect key="Ripple0">
      <viewport>Layer Probe_0</viewport>
      <trigger>OneClick</trigger><delay>0</delay><duration>3000</duration><layer>0</layer>
    </effect>
  </queue></effectProvider>
  <viewport><group key="Layer Probe_0">
    <device>...<model>G815LW</model>...
      <location><x>0</x><y>3</y></location>
      <usage><led key="0" /><led key="1" /> ... 117 LEDs ... </usage>
    </device>
    ...
  </group></viewport>
  <effectList><effect key="Ripple0">
    <viewportTransform>
      <rotate><x>0</x><y>0</y><angle>0</angle></rotate>
      <method key="radius"><input>keyPressX</input><input>keyPressY</input></method>
    </viewportTransform>
    <waveList><wave>
      <type>CustomLinearWave</type>
      <max>1</max><min>0</min>
      <length>120</length><freq>0.166667</freq>
      <velocity>15</velocity><phase>0</phase><start>0</start><isCycle>0</isCycle>
      <customized>
        <node><phase>0</phase><fx>1</fx></node>
        ... 18 nodes in total ...
        <node><phase>1</phase><fx>1</fx></node>
      </customized>
      <bindToSlot><slot key="ALPHA" /></bindToSlot>
    </wave></waveList>
    <initColor><hue>0</hue><saturation>0</saturation><lightness>1</lightness><alpha>1</alpha></initColor>
  </effect></effectList>
</root>
```

- `group key="Layer Probe_0"` matches `<viewport>Layer Probe_0</viewport>` of the effect; this naming comes from the project layer name (`Layer Probe`).
- The `G815LW` `<usage>` block lists the 117 LED keys of the keyboard. Other devices in the group have empty `<usage />`, so only the keyboard is driven.
- `viewportTransform` uses the `radius` method with the pressed key coordinates (`keyPressX`, `keyPressY`) as inputs, so the wave value depends on each LED's distance from the key that was pressed.

## 3. The single-ring waveform

`CustomLinearWave` is evaluated with 18 `<node>` entries. `phase` is a normalized position in `0..1` and `fx` is the output, bound to the `ALPHA` slot, so `fx` directly scales the LED brightness.

Nodes (one half is a mirror of the other):

| phase | fx |
|---|---|
| 0 | 1 |
| 0.003125 | 0.961939766 |
| 0.00625 | 0.853553391 |
| 0.009375 | 0.691341716 |
| 0.0125 | 0.5 |
| 0.015625 | 0.308658284 |
| 0.01875 | 0.146446609 |
| 0.021875 | 0.038060234 |
| 0.025 | 0 |
| 0.975 | 0 |
| 0.978125 | 0.038060234 |
| 0.98125 | 0.146446609 |
| 0.984375 | 0.308658284 |
| 0.9875 | 0.5 |
| 0.990625 | 0.691341716 |
| 0.99375 | 0.853553391 |
| 0.996875 | 0.961939766 |
| 1 | 1 |

So the waveform is 0 (black) almost everywhere except a narrow, smooth bump around phase 0 / 1. That bump is what sweeps outward as the wave advances, and it is why there is only a single ring rather than a repeating pattern:

- `length=120`, `freq=0.166667`: in the running effect the ring leaves the mapped keyboard area (maximum radius about 51.7 grid units) after roughly 2.1 seconds. The ring is about 3 grid units wide.
- `duration=3000` ms on the effect is shorter than one wave period (`1 / 0.166667` = 6 s), so the wave never wraps around to launch a second ring.
- When tuning: speed scales with `length * freq`; keep `duration` below `1 / freq` to avoid a second ring; widening the `0..0.025` node window widens the ring.

### How Aura FX Lab builds the waveform

The hand-made 18-node table above is the base case of a general builder in `src/Effects.cs`. An effect is a list of peaks `(Center, Width, Amp)`. Each peak contributes a `cos²(π/2 · s)` bump with 8 steps per side plus the phase 0 / 1 endpoints, so one peak yields the same 18 nodes as the original template, two peaks yield 35 nodes and three peaks yield 52 nodes. Peaks with `Center` below 1 lag behind the main ring and become inner trailing rings (Heartbeat, Comet Tail, Pulsar). Setting `duration` above `1 / freq` lets the same peak start another ring from the pressed key (Echo Sonar). The window builds the script on top of the profile's `profiles/G815LW/effect_base.xml`, replacing only `duration`, `length`, `freq`, `<customized>` and `<initColor>`. The live preview in the window evaluates the same model on the G815LW LED grid from `profiles/G815LW/layout.csv`. See [EFFECTS.md](EFFECTS.md) for all eight presets and their parameters.

## 3b. Static icon scripts (静止灯效)

Aura Creator writes different script shapes depending on the effect type of the project layer. Saving temporary probe projects with a Static (type 0), Breathing (type 1) and Flash (type 4) layer produced these native scripts in 4.7.4.0:

| UI effect | effect key | `<wave>` type | wave parameters (speed 2) |
|---|---|---|---|
| 恒亮 Static | `Static0` | `ConstantWave` | `length=10 freq=0 start=0` |
| 呼吸 Breathing | `Breathing0` | `SineWave` | `length=23 freq=0.8 start=1` |
| 闪烁 Flash | `Strobing0` | `SawToothWave` | `length=23 freq=1.6 start=0` |

All of them use `<trigger>OneTime</trigger>`, `<duration>-1</duration>`, `<period>4700</period>`, `<method key="point" />` and bind the wave to `ALPHA`. The single non-self-closing `<usage>...</usage>` block of the keyboards lists exactly which LEDs are driven.

`src/StaticFx.cs` builds static icon scripts on this basis:

- `StaticScriptBuilder.Build` starts from the profile's `effect_base.xml` and replaces only `effectProvider` (key `Static0` / `Breathing0` / `Strobing0`, period 4700, OneTime, duration -1), the keyboard `<usage>` block (only the lit LEDs of the icon) and `<effectList>` (point transform, one wave, `initColor`).
- Blink modes map to native waves: Steady = `ConstantWave`; Breath = `SineWave` freq 0.4 (2.5 s); Slow/Fast = `CustomLinearWave` freq 0.8 / 3.2 with a squared on/off node list; Heartbeat = `CustomLinearWave` freq 0.833333 with two soft peaks per 1.2 s cycle.
- `StaticScriptBuilder.Detect` recognises the live script (point transform, `OneTime`, wave type/frequency/nodes and the LED subset) and restores the selected icon, blink mode and color when the window is reopened.
- Icons are 5×5 bitmaps in `StaticIconCatalog`; `StaticIconMapper` maps them onto the first five main key rows of the profile using physical `px` coordinates, so one icon definition adapts to the physical row lengths.

### Preview rendering

The virtual keyboard uses the physical key positions (`px, py`) from `profiles/<id>/layout.csv` and draws realistic keycap sizes (Space, Backspace, Tab, Caps Lock, Enter, Shift, Ctrl, numpad keys have per-name width/height overrides). Radial distance for key-press effects still uses the logical lighting grid (`gx, gy`). Static icons are previewed with the same blink envelopes as the generated waves, and the keycap that was pressed is only marked in the key-effects tab.

## 4. Color

The color is stored in the effect's `<initColor>` block:

```xml
<initColor><hue>0</hue><saturation>0</saturation><lightness>1</lightness><alpha>1</alpha></initColor>
```

- `hue` and `saturation` are normalized to `0..1`.
- `lightness` is HSL lightness (`0..1`), not HSV value.
- `alpha` stays `1`.
- Pure white is `hue=0, saturation=0, lightness=1`.

The wave is bound only to `ALPHA`, while `initColor` supplies the color, so changing `<initColor>` changes the ring color without affecting shape, width, speed or duration.

`AuraRippleColor.exe` converts the chosen RGB color to HSL (`RgbToHsl`) and replaces exactly one `<initColor>...</initColor>` block in `ripple_effect.xml`, keeping the file as UTF-8 with BOM. `scripts/set_color.ps1` does the same conversion in PowerShell for command-line use.

## 5. Injection

There is no public plugin API to register a custom effect script, so the tool replaces the script file during Aura Creator's own Save and Apply flow:

1. `apply_ripple.ps1` resolves the Aura Creator `LocalState` folder via `Get-AppxPackage`, picks `UserScripts\ripple_probe.xml`, and makes sure Aura Creator is running, restored from minimized, and its UI is loaded (`FileListComboBox` enabled).
2. It confirms the selected project is `ripple_probe` and that `SaveAndApplyButton` is enabled.
3. It starts `inject_ripple.exe candidate target log`. The injector records the target's timestamp/size, writes a `"phase": "waiting"` state to the log, then polls every 1 ms.
4. `apply_ripple.ps1` waits for that `waiting` state (readiness handshake instead of a fixed sleep), then invokes Save and Apply through UI Automation (`uia_invoke.ps1`: `InvokePattern`, falling back to `LegacyIAccessible` and finally a mouse click).
5. Aura Creator truncates and rewrites `ripple_probe.xml`. The injector detects the size/timestamp change (including the 0-byte truncation), waits until the file is stable for about 30 ms, then overwrites it with the candidate and reads it back. Up to 10 overwrite attempts (80 ms apart) are made in case Aura Creator writes again.
6. When the bytes stick, the log ends with `"phase": "done", "ok": true`. Aura Creator finishes the save with our script, LightingService logs `Apply Success, ModelName = WDL_NB_KB_RGB_LIGHTING`, and the keyboard runs the custom wave.

This is timing-sensitive and specific to Aura Creator 4.7.4.0. If Aura Creator changes the order of its save operations, injection can fail; in that case the log reports `"ok": false` or `"phase": "no-write-detected"`.

## 6. UI Automation and safety

- The window is located by the title `Aura Creator` (with a fallback that looks for an `Aura*` top-level window containing `FileListComboBox`).
- Minimized windows have no UI Automation descendants, so the script restores the window (`ShowWindow(SW_RESTORE)`), waits for the controls, performs the save, and minimizes it again afterwards if it was originally minimized.
- When Aura Creator is not running, the script launches `shell:AppsFolder\<AuraCreator PFN>!App` (the package family name is resolved via `Get-AppxPackage`, normally `B9ECED6F.AURACreator_qmba6cd70vzyy`) and waits up to 60 seconds for the window and up to another 60 seconds for the UI to load.
- Project selection is verified through `SelectionPattern` on `FileListComboBox`. If the selected project is not `ripple_probe` (for example `love`), the script selects `ripple_probe` in the dropdown and waits until it is selected **and** Save and Apply is enabled. It never clicks Save for another project.

## 7. Limitations

- Only G815LW / 117-LED mapping is tested. See [PORTING.md](PORTING.md).
- UI Automation depends on control automation IDs and the project/script format of Aura Creator 4.7.4.0.
- The tool was not tested with other Windows display languages, other Aura Creator versions or other keyboards.
- A minimized Aura Creator briefly appears on screen during automation.
