# Effect reference

All effects in Aura FX Lab are pure radial `CustomLinearWave` profiles. They only change:

1. the effect `duration` (ms),
2. the wave `length` and `freq`,
3. the `<customized>` node list,
4. the `<initColor>` block.

The device mapping, viewport, trigger, `CustomLinearWave` tag and `bindToSlot ALPHA` come from the selected profile's `effect_base.xml` unchanged.

## Effect model (`src/Effects.cs`)

```csharp
WavePeak  { Center, Width, Amp }   // normalized phase, half-width, amplitude 0..1
EffectDef { Id, Zh, En, DescZh, DescEn, MetaZh, MetaEn, DefaultColorHex,
            Length, Freq, DurationMs, Peaks[] }
```

- `Center = 0` is the main ring that starts at the pressed key.
- `Center` slightly below 1 (for example `0.93`) is a peak that **lags behind** the main ring. The lag in grid cells is `(1 - Center) * Length`.
- `Width` is the half-width in normalized phase; the ring thickness in grid cells is about `Width * Length`.
- `Amp` scales the brightness of that peak. Peaks are summed and clamped to 1.

### Node generation

Each peak contributes 17 control points (center + 8 steps per side) with the same `cos²(π/2 · s)` profile as the original hand-made template. Endpoints at phase `0` and `1` are always present.

| Peaks | Nodes | Example |
|---|---|---|
| 1 | 18 | Pure Ripple, Echo Sonar, Raindrop, Key Spark, Soft Halo |
| 2 | 35 | Heartbeat, Comet Tail |
| 3 | 52 | Pulsar |

`ScriptBuilder.Build(baseXml, effect, color)` replaces the four parts listed above and leaves the rest of the XML byte-identical. Building effect #1 (Pure Ripple, white) from `profiles/G815LW/effect_base.xml` reproduces the base file byte for byte.

## Built-in effects

| # | id | Name | Default | Length | Freq | Duration | Peaks `(Center, Width, Amp)` |
|---|---|---|---|---|---|---|---|
| 1 | `pure-ripple` | 纯白涟漪 / Pure Ripple | `#FFFFFF` | 120 | 0.166667 | 3000 ms | `(0, .025, 1)` |
| 2 | `echo-sonar` | 回声声呐 / Echo Sonar | `#66CCFF` | 120 | 0.34 | 6400 ms | `(0, .016, 1)` |
| 3 | `heartbeat` | 心跳脉冲 / Heartbeat | `#FF3399` | 110 | 0.19 | 2300 ms | `(0, .018, 1)`, `(.93, .024, .72)` |
| 4 | `raindrop` | 静水滴 / Raindrop | `#7FD8FF` | 110 | 0.12 | 4200 ms | `(0, .060, .9)` |
| 5 | `comet-tail` | 流星拖尾 / Comet Tail | `#FFC24A` | 120 | 0.18 | 3600 ms | `(0, .012, 1)`, `(.92, .050, .45)` |
| 6 | `key-spark` | 按键火星 / Key Spark | `#FF7A00` | 22 | 0.5 | 800 ms | `(0, .08, 1)` |
| 7 | `soft-halo` | 柔光护盾 / Soft Halo | `#51FFB0` | 45 | 0.3 | 1400 ms | `(0, .12, .8)` |
| 8 | `pulsar` | 脉冲星 / Pulsar | `#7DF9FF` | 120 | 0.16 | 3600 ms | `(0, .012, 1)`, `(.95, .02, .45)`, `(.89, .03, .25)` |

### Why these behave differently

- **Echo Sonar**: a ring cycle lasts `1 / freq ≈ 2.94 s`. Because `duration = 6400 ms` spans more than two cycles, a new ring leaves the key at 0 s, ~2.94 s and ~5.88 s (three pulses).
- **Heartbeat / Comet Tail / Pulsar**: more than one peak per cycle. Peaks with `Center < 1` lag behind the main ring, so they appear as inner trailing rings. For Heartbeat, `(1 - 0.93) * 110 ≈ 7.7` cells; for Comet Tail, `(1 - 0.92) * 120 = 9.6` cells; for Pulsar, 6 and 13.2 cells.
- **Raindrop**: a wide peak (`0.060 * 110 = 6.6` cells half-width) and a low frequency make a slow, soft ring.
- **Key Spark / Soft Halo**: a short `length` (22 / 45) keeps the effect close to the pressed key; the wide peak turns it into a local glow instead of a sweeping ring.

## Preview math

`src/Preview.cs` uses the same model as the design prototype:

- distance `d` = Euclidean distance in grid cells between two LEDs from `profiles/<id>/layout.csv`;
- wave speed = `SpeedCalibration * Length * Freq` grid cells per second, with `SpeedCalibration = 1.2`. For Pure Ripple this is about 24 cells/s, so the ring leaves the ~51.7-cell G815LW area in about 2.15 s (matches the observed behaviour);
- for time `t` since the key press, every cycle `k` that has started (`k * (1/Freq) <= t`) contributes `WaveAt(peaks, (d - speed * (t - k/Freq)) / Length)`;
- the preview loops after `duration + 0.9 s`, choosing the next demo key automatically (G, H, F, J, T, Y, B, N), or keeps the key you clicked on the preview.

The preview is an approximation calibrated for G815LW; the keyboard is the final reference.

## Tuning or adding an effect

1. Open `src/Effects.cs` and add or edit an `EffectDef` in `EffectCatalog.All`.
2. Keep `Center` slightly below 1 for trailing inner rings; keep `DurationMs` below `1000 / Freq` for a single pulse per press, or above it when you want repeating rings.
3. Rebuild: `powershell -ExecutionPolicy Bypass -File .\build.ps1`.
4. Run `AuraRippleColor.exe`, select the new card and click **Apply**. Check `inject_log.json` for `"ok": true`.

## Static icons (静止灯效)

The **Static Icons** tab draws a single-color pixel icon on a 5×5 block of keys. Every icon has a default color and one of five blink modes; both can be changed in the window before clicking **Apply**.

| Icon | Default color | Lit keys | Icon | Default color | Lit keys |
|---|---|---|---|---|---|
| 心形 Heart | `#FF3399` | 16 | 笑脸 Smile | `#FFC24A` | 9 |
| 星星 Star | `#FFD24A` | 12 | 月亮 Moon | `#7FD8FF` | 12 |
| 对勾 Check | `#51FFB0` | 6 | 叉号 Cross | `#FF3B4E` | 9 |
| 箭头 Arrow | `#00E5FF` | 11 | 闪电 Bolt | `#B366FF` | 12 |
| 音符 Note | `#7DF9FF` | 10 | 王冠 Crown | `#FFB020` | 19 |
| 幽灵 Ghost | `#B9E6FF` | 20 | 钻石 Gem | `#66F0FF` | 8 |

The 5×5 bitmaps live in `StaticIconCatalog` (`src/StaticFx.cs`). `StaticIconMapper` maps each cell to the key of the profile's first five main key rows (rows with at least 8 named keys) that is nearest to a fixed physical column grid, so the icon sits on a consistent block of keys regardless of the row lengths. On G815LW the block is:

```
F5           F6        F7        F8           F9
Number7      Number8   Number9   Number0      VK_OEM_MINUS
Y            U         I         O            P
H            J         K         L            VK_OEM_1
B            N         M         VK_OEM_COMMA VK_OEM_PERIOD
```

Only the lit keys of the icon are written into the keyboard `<usage>` list of the generated script; the other LEDs are expected to stay dark.

### Blink modes

| Mode | Generated wave in the script | Preview envelope |
|---|---|---|
| 常亮 Steady | `ConstantWave` (native static, effect key `Static0`) | constant `1` |
| 呼吸 Breath | `SineWave`, `freq = 0.4` (2.5 s period), `start = 1` (effect key `Breathing0`) | `0.5 - 0.5·cos(2π·freq·t)` |
| 慢闪 Slow blink | `CustomLinearWave`, `freq = 0.8` (1.25 s period), on/off nodes `(0,1) (0.46,1) (0.5,0) (0.96,0) (1,1)` | same piecewise-linear nodes |
| 快闪 Fast blink | same on/off nodes, `freq = 3.2` (0.3125 s period) | same piecewise-linear nodes |
| 心跳 Heartbeat | `CustomLinearWave`, `freq = 0.833333333333` (1.2 s period), peaks `(0, .07, 1)` and `(.25, .085, .8)` → 35 nodes | `WaveMath` on the time phase |

All blink scripts share the native static script layout discovered from Aura Creator 4.7.4.0:

```xml
<effectProvider><period>4700</period><queue>
  <effect key="Static0"><viewport>Layer Probe_0</viewport><trigger>OneTime</trigger><delay>0</delay><duration>-1</duration><layer>0</layer></effect>
</queue></effectProvider>
...
<effectList><effect key="Static0">
  <viewportTransform><rotate><x>0</x><y>0</y><angle>0</angle></rotate><method key="point" /></viewportTransform>
  <waveList><wave><type>ConstantWave</type><max>1</max><min>0</min><length>10</length><freq>0</freq><phase>0</phase><start>0</start><velocity>0</velocity><isCycle>0</isCycle><bindToSlot><slot key="ALPHA" /></bindToSlot></wave></waveList>
  <initColor>...</initColor>
</effect></effectList>
```

`StaticScriptBuilder.Build` starts from the profile's `effect_base.xml`, replaces only `effectProvider`, the keyboard `<usage>` block and `<effectList>`, and leaves the device mapping untouched. `StaticScriptBuilder.Detect` recognises these scripts (point transform, `OneTime`, wave type/frequency/nodes and LED subset) so reopening the window restores the active icon, blink mode and color.

**ROG logo:** no logo preset is included. The 5×5–6×14 key block is too coarse to draw the ROG eye logo recognisably, and official ASUS/ROG trademarks and logos are avoided for compliance reasons.

## Not in this version

- Multi-color static icons / pixel art (separate color groups).
- Larger or scrolling text, clock / progress widgets, a free drawing canvas.
- Local vision-model assisted icon generation (future discussion).
- More than one color per key-press effect (separate color slots / rainbow rings).
- Linear / column / row scan transforms; ambient backgrounds layered under key-press effects.
- External JSON preset packs and community effect sharing.
