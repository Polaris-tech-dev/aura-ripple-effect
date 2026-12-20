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

## 静止灯效图标

**静止灯效**页签在 5×5 的键位块上显示单色像素图标。每个图标有默认色和 5 种闪烁方式可选，点**应用**前都可以在窗口里修改。

| 图标 | 默认色 | 点亮键数 | 图标 | 默认色 | 点亮键数 |
|---|---|---|---|---|---|
| 心形 Heart | `#FF3399` | 16 | 笑脸 Smile | `#FFC24A` | 9 |
| 星星 Star | `#FFD24A` | 12 | 月亮 Moon | `#7FD8FF` | 12 |
| 对勾 Check | `#51FFB0` | 6 | 叉号 Cross | `#FF3B4E` | 9 |
| 箭头 Arrow | `#00E5FF` | 11 | 闪电 Bolt | `#B366FF` | 12 |
| 音符 Note | `#7DF9FF` | 10 | 王冠 Crown | `#FFB020` | 19 |
| 幽灵 Ghost | `#B9E6FF` | 20 | 钻石 Gem | `#66F0FF` | 8 |

5×5 位图定义在 `StaticIconCatalog`（`src/StaticFx.cs`）。`StaticIconMapper` 把每个格子映射到 profile 前五个主键行（按键名不少于 8 个的行）中距离固定物理列网格最近的键，因此不管每行有多少键，图标都落在同一块规整的键位上。G815LW 上的映射块为：

```
F5           F6        F7        F8           F9
Number7      Number8   Number9   Number0      VK_OEM_MINUS
Y            U         I         O            P
H            J         K         L            VK_OEM_1
B            N         M         VK_OEM_COMMA VK_OEM_PERIOD
```

生成的脚本里，键盘 `<usage>` 列表只包含该图标点亮的键；未列入的 LED 预计保持熄灭。

### 闪烁方式

| 模式 | 脚本里生成的波 | 预览包络 |
|---|---|---|
| 常亮 Steady | `ConstantWave`（原生静态，effect key `Static0`） | 恒为 `1` |
| 呼吸 Breath | `SineWave`，`freq = 0.4`（2.5 秒周期），`start = 1`（effect key `Breathing0`） | `0.5 - 0.5·cos(2π·freq·t)` |
| 慢闪 Slow | `CustomLinearWave`，`freq = 0.8`（1.25 秒周期），开关节点 `(0,1) (0.46,1) (0.5,0) (0.96,0) (1,1)` | 同一组分段线性节点 |
| 快闪 Fast | 同样的开关节点，`freq = 3.2`（0.3125 秒周期） | 同一组分段线性节点 |
| 心跳 Heartbeat | `CustomLinearWave`，`freq = 0.833333333333`（1.2 秒周期），峰 `(0, .07, 1)` 与 `(.25, .085, .8)` → 35 个节点 | 时间相位上的 `WaveMath` |

所有闪烁脚本共用从 Aura Creator 4.7.4.0 观察到的原生静态脚本结构：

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

`StaticScriptBuilder.Build` 从 profile 的 `effect_base.xml` 出发，只替换 `effectProvider`、键盘 `<usage>` 块和 `<effectList>`，设备映射原样保留。`StaticScriptBuilder.Detect` 通过这些特征（point 变换、`OneTime`、波形类型/频率/节点、LED 子集）识别脚本，因此重新打开窗口能恢复当前图标、闪烁方式和颜色。

**ROG logo**：没有加入 logo 预设。5×5～6×14 的键位块画不出可辨认的 ROG 眼睛 logo，同时出于合规考虑也避免使用官方 ASUS/ROG 商标与标志。

## 本版本未包含

- 多色静止图标 / 彩色像素画（多颜色分组）。
- 更大/滚动文字、时钟/进度小组件、自由画板。
- 本地视觉模型辅助的图标生成（后续讨论）。
- 按键特效内的多颜色（颜色槽分离 / 彩虹环）。
- 行/列/对角扫描类变换；常驻底座叠加按键效果。
- 外部 JSON 预设包与社区效果分享。
