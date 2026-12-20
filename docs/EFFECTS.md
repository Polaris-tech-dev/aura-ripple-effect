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

## Project presets (Theme Presets)

`profiles/<id>/presets/<name>/` stores a ready Aura Creator script (`script.xml`) plus `preset.ini`. `src/Presets.cs` parses the queue layers, exposes independent recolorable targets (each target effect's `initColor` is patched separately), derives lighter follower layers from the first target (`lighter_effects` + `lighter_boost`, added to HSL lightness) and samples the layers for the preview.

Layer priority follows Aura Creator: earlier queue entries / lower `layer` indexes are **upper** layers and win on shared keys. In `profiles/G815LW/presets/heartbeat/`:

- top → `Comet3` (流星 / Comet, recolorable, default `#FFFFFF`);
- `Strobing4` (爱心 / Heart, flashing, recolorable, default `#FF00CA`; owns the two bottom-row keys);
- `Static3` (34-key steady white outer ring; the two bottom-row heart keys `RightMenu` / `Snapshot` are removed from its LED usage, so they stay black while the heart pulse is off instead of showing white beneath it);
- `Static2` (top 5 auxiliary LEDs) and `Static0` (13 LEDs: 12 edge LEDs + the rear ROG eye LED 570), both lighter followers of the heart color (`+0.235` lightness);
- `Static1` (2-zone mouse layer, not shown on the keyboard preview).

Color targets are configured per preset in `preset.ini` (`color_effect`, `default_color`, then optional `color2_effect`, `color2_default`, `color2_zh`, `color2_en`, ...). The original `UserFiles\love.xml` is never modified.

### Aurora Veil theme presets

`profiles/G815LW/presets/{aurora,sakura,abyss,neon}/` hold four palette variants (**极光之息 / Aurora Veil**, **樱花夜 / Sakura Night**, **深海微光 / Abyss Glow**, **赛博霓虹 / Neon Pulse**). Each script has 13 layers applied top-to-bottom in this priority order:

- `Comet0` — warm/white comet sweep over all 98 keys;
- `Breathing1`, `Breathing2`, `Breathing3` — 10 + 10 + 9 = 29 twinkling star keys, `SineWave` freqs 0.52 / 0.60 / 0.68;
- `Breathing4` … `Breathing9` — six breathing row bands (`SineWave` 0.30–0.40) partitioning all 98 keys: F-row, number row, QWERTY, home row, lower letters, bottom row (base palette `#5B3CFF → #4B6BFF → #2EA8FF → #22E0D0 → #38F2A4 → #2AB7C9`, violet → blue → cyan → mint);
- `Static10` — dark night-sky base over all 98 keys;
- `Breathing11` — 13 bottom-edge LEDs (12 edge LEDs + the rear ROG eye LED 570); `Breathing12` — top 5 auxiliary LEDs.

Slider metadata lives in `preset.ini`: `star_effects=Breathing1,Breathing2,Breathing3`, `comet_effects=Comet0`, `speed_min`/`speed_max` (0.4–1.8), `star_min`/`star_max` (0.0–1.2), `comet_min`/`comet_max` (0.0–1.0). Flow speed multiplies `<freq>` of every `SineWave`/breath layer. Star and comet brightness multiply HSL lightness of their `initColor`; at 0% those layers also get `<max>0</max><min>0</min>` so they become transparent instead of drawing dark bands. `Matches` normalizes those wave ranges/frequencies and reads all values back from the live script.

## Not in this version

- More than one color per key-press effect (separate color slots / rainbow rings) — needs more experiments with wave slots. (Project presets can already patch multiple layers; see above.)
- Linear / column / row scan transforms.
- Ambient background effects layered under the key-press effect.
- External JSON preset packs and community effect sharing.
