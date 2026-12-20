# 效果参考

Aura FX Lab 里的所有效果都是纯径向 `CustomLinearWave` 波形，只会改动以下四处：

1. 效果的 `duration`（毫秒）；
2. 波形的 `length` 与 `freq`；
3. `<customized>` 节点列表；
4. `<initColor>` 颜色块。

设备映射、viewport、trigger、`CustomLinearWave` 标签和 `bindToSlot ALPHA` 全部原样来自所选 profile 的 `effect_base.xml`。

## 效果模型（`src/Effects.cs`）

```csharp
WavePeak  { Center, Width, Amp }   // 归一化相位、半宽、幅度 0..1
EffectDef { Id, Zh, En, DescZh, DescEn, MetaZh, MetaEn, DefaultColorHex,
            Length, Freq, DurationMs, Peaks[] }
```

- `Center = 0` 是从按下键位出发的主环。
- `Center` 略小于 1（如 `0.93`）表示**滞后于主环**的内圈/尾环，滞后距离约为 `(1 - Center) * Length` 格。
- `Width` 是归一化相位的半宽；环的厚度约为 `Width * Length` 格。
- `Amp` 是该峰的亮度系数；多个峰叠加后上限截断到 1。

### 节点生成

每个峰用与原模板相同的 `cos²(π/2 · s)` 曲线生成 17 个控制点（中心 + 每侧 8 步），并始终补上 phase 0 和 1 两个端点。

| 峰数 | 节点数 | 效果 |
|---|---|---|
| 1 | 18 | 纯白涟漪、回声声呐、静水滴、按键火星、柔光护盾 |
| 2 | 35 | 心跳脉冲、流星拖尾 |
| 3 | 52 | 脉冲星 |

`ScriptBuilder.Build(baseXml, effect, color)` 只替换上面四处，其余 XML 逐字节不变。用“纯白涟漪 + 白色”从 `profiles/G815LW/effect_base.xml` 合成，结果与基础模板**逐字节相同**（已由单元测试确认）。

## 内置效果

| # | id | 名称 | 默认色 | Length | Freq | Duration | 峰 `(Center, Width, Amp)` |
|---|---|---|---|---|---|---|---|
| 1 | `pure-ripple` | 纯白涟漪 / Pure Ripple | `#FFFFFF` | 120 | 0.166667 | 3000 ms | `(0, .025, 1)` |
| 2 | `echo-sonar` | 回声声呐 / Echo Sonar | `#66CCFF` | 120 | 0.34 | 6400 ms | `(0, .016, 1)` |
| 3 | `heartbeat` | 心跳脉冲 / Heartbeat | `#FF3399` | 110 | 0.19 | 2300 ms | `(0, .018, 1)`, `(.93, .024, .72)` |
| 4 | `raindrop` | 静水滴 / Raindrop | `#7FD8FF` | 110 | 0.12 | 4200 ms | `(0, .060, .9)` |
| 5 | `comet-tail` | 流星拖尾 / Comet Tail | `#FFC24A` | 120 | 0.18 | 3600 ms | `(0, .012, 1)`, `(.92, .050, .45)` |
| 6 | `key-spark` | 按键火星 / Key Spark | `#FF7A00` | 22 | 0.5 | 800 ms | `(0, .08, 1)` |
| 7 | `soft-halo` | 柔光护盾 / Soft Halo | `#51FFB0` | 45 | 0.3 | 1400 ms | `(0, .12, .8)` |
| 8 | `pulsar` | 脉冲星 / Pulsar | `#7DF9FF` | 120 | 0.16 | 3600 ms | `(0, .012, 1)`, `(.95, .02, .45)`, `(.89, .03, .25)` |

### 各自的手感来源

- **回声声呐**：一个波形周期是 `1 / freq ≈ 2.94 秒`；`duration = 6400 ms` 跨过两个多周期，因此会在 0 / 约 2.94 / 约 5.88 秒各发出一圈（三连发）。
- **心跳脉冲 / 流星拖尾 / 脉冲星**：一个周期里有多个峰。`Center < 1` 的峰滞后于主环，表现为内侧的尾环。心跳滞后 `(1-0.93)*110 ≈ 7.7` 格；流星 `(1-0.92)*120 = 9.6` 格；脉冲星为 6 格和 13.2 格。
- **静水滴**：宽峰（`0.060*110 = 6.6` 格半宽）+ 低频，形成又慢又柔的宽环。
- **按键火星 / 柔光护盾**：很短的 `length`（22 / 45）让环停留在按键附近，配合宽峰就是局部光团/柔光而不是横扫键盘的环。

## 预览公式

`src/Preview.cs` 与设计原型使用同一套模型：

- 距离 `d` = 两个 LED 在 `profiles/<id>/layout.csv` 网格坐标中的欧氏距离（格）；
- 波速 = `SpeedCalibration * Length * Freq` 格/秒，`SpeedCalibration = 1.2`。对纯白涟漪约 24 格/秒，约 2.15 秒离开半径约 51.7 格的 G815LW 区域（与观察到的真机行为一致）；
- 按键后经过 `t` 秒，每个已开始的周期 `k`（`k * (1/Freq) <= t`）贡献 `WaveAt(peaks, (d - speed * (t - k/Freq)) / Length)`；
- 预览在 `duration + 0.9 秒` 后循环，自动轮换演示键（G、H、F、J、T、Y、B、N）；若你在预览上点了某个键，之后会一直从那个键触发。

预览是面向 G815LW 校准的近似模拟，最终以真机为准。

## 微调或新增效果

1. 打开 `src/Effects.cs`，在 `EffectCatalog.All` 中新增或修改 `EffectDef`。
2. 想做内侧尾环就把 `Center` 设为略小于 1；想“按一次只出一圈”就让 `DurationMs` 小于 `1000 / Freq`，想连续多圈则大于它。
3. 重新编译：`powershell -ExecutionPolicy Bypass -File .\build.ps1`。
4. 运行 `AuraRippleColor.exe`，选中新卡片点“应用”；检查 `inject_log.json` 是否 `"ok": true`。

## 工程预设（主题预设）

`profiles/<id>/presets/<name>/` 保存一份现成的 Aura Creator 脚本（`script.xml`）与 `preset.ini`。`src/Presets.cs` 解析队列图层，提供相互独立的可改色目标（分别替换各目标效果的 `initColor`），按第一个目标派生浅色跟随图层（`lighter_effects` + `lighter_boost`，叠加到 HSL 亮度），并为预览采样各图层。

图层优先级与 Aura Creator 行为一致：队列越靠前 / `layer` 号越小的图层越在**上层**，重叠键以上层为准。在 `profiles/G815LW/presets/heartbeat/` 里：

- 最上层 → `Comet3`（流星 / Comet，可改色，默认 `#FFFFFF`）；
- `Strobing4`（爱心 / Heart，闪烁，可改色，默认 `#FF00CA`，独占最底下一排的两键）；
- `Static3`（34 键常亮白色外圈；已从它的 LED usage 中移除最底下一排的 `RightMenu` / `Snapshot` 两键，爱心粉色不亮时这两键保持全黑，不会透出白光）；
- `Static2`（顶部 5 个辅助灯）与 `Static0`（13 灯：12 灯底部边缘光环 + 背面 ROG 眼 LED 570）同步跟随爱心变浅（HSL 亮度 +0.235）；
- `Static1`（鼠标 2 区，不在键盘预览里显示）。

改色目标按预设写在 `preset.ini`：`color_effect`、`default_color`，以及可选的 `color2_effect`、`color2_default`、`color2_zh`、`color2_en` 等。原 `UserFiles\love.xml` 全程不修改。

### 极光主题预设

`profiles/G815LW/presets/{aurora,sakura,abyss,neon}/` 是四套配色变体（**极光之息 / Aurora Veil**、**樱花夜 / Sakura Night**、**深海微光 / Abyss Glow**、**赛博霓虹 / Neon Pulse**）。每份脚本有 13 层，从上到下的优先级为：

- `Comet0`：横贯全部 98 键的柔光流星；
- `Breathing1`、`Breathing2`、`Breathing3`：10 + 10 + 9 = 29 颗错相闪烁星点，`SineWave` 频率 0.52 / 0.60 / 0.68；
- `Breathing4` … `Breathing9`：6 条呼吸渐变行光带（`SineWave` 0.30–0.40），把 98 键分为 F 区、数字行、QWERTY、主键区、下排字母、最底排（默认配色 `#5B3CFF → #4B6BFF → #2EA8FF → #22E0D0 → #38F2A4 → #2AB7C9`，紫 → 蓝 → 青 → 薄荷）；
- `Static10`：全部 98 键的深色夜空底色；
- `Breathing11`：底部边缘 13 灯（12 个边缘灯 + 背面 ROG 眼 LED 570）；`Breathing12`：顶部 5 个辅助灯。

滑块元数据写在 `preset.ini`：`star_effects=Breathing1,Breathing2,Breathing3`、`comet_effects=Comet0`、`speed_min`/`speed_max`（0.4–1.8）、`star_min`/`star_max`（0.0–1.2）、`comet_min`/`comet_max`（0.0–1.0）。流动速度按比例重写所有 `SineWave`/呼吸层的 `<freq>`；星光与流星亮度按比例缩放各自 `initColor` 的 HSL 亮度，0% 时同时写入 `<max>0</max><min>0</min>` 让该层透明关闭而不是压暗下层。`Matches` 会归一化这些频率/波形范围，并从 live 脚本回读全部数值。

## 本版本未包含

- 单个按键效果内多颜色（颜色槽分离 / 彩虹环）——需要继续实验 wave 槽位；工程预设已支持多图层分别改色，见上。
- 行/列/对角扫描类变换。
- 常驻氛围底座叠加按键效果。
- 外部 JSON 预设包与社区效果分享。
