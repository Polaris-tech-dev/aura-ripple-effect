# 原理说明

Aura FX Lab 是一个面向你自己 Aura Creator 脚本文件的独立 XML 生成、编辑与管理工具，并内置多个灯效预设。以下内容来自对 Aura Creator 4.7.4.0 及其本地文件的观察和实验，不是官方文档，版本升级后可能失效。

## 1. Aura Creator 的工程与脚本位置

MSIX 版 Aura Creator（`B9ECED6F.AURACreator`）的每用户数据位于：

```
%LOCALAPPDATA%\Packages\<PackageFamilyName>\LocalState\
  UserFiles\<工程名>.xml      右上角下拉框里的工程文件
  UserScripts\<工程名>.xml    点击“保存并应用”时生成的脚本
```

对当前选中的工程点击 **保存并应用** 时，Aura Creator 会：

1. 重写 `UserScripts\<工程名>.xml`（先截断为 0 字节，再写入占位脚本）；
2. 把该脚本送入灯光管线（`SetScript` → `SaveLastScript`）；
3. LightingService 加载它，并复制到 `C:\Program Files (x86)\LightingService\script\LastScript.xml`，日志出现 `Apply Success, ModelName = WDL_NB_KB_RGB_LIGHTING`。

工程文件（`profiles/G815LW/ripple_probe.project.xml`）是一个普通的 Aura Creator 工程：

- 一个图层 `Layer Probe`，触发器 `OneClick`，可见；
- 设备为 G815LW 键盘，另有 WallPaper 和 ROG GLADIUS II CORE 鼠标的占位项；
- 一个 type=`10` 的效果（Aura Creator 内置的 Ripple）。

之所以用带 Ripple 效果的工程，是因为 Aura Creator 会为 `ripple_probe` 生成 Ripple 形式的脚本，而 `UserScripts\ripple_probe.xml` 正是 Save and Apply 会重写的文件——本工具就在这个文件上做覆盖。

## 2. 自定义脚本结构

`profiles/G815LW/effect_base.xml` 是 Aura Creator 内部的 `AURA_Creator` 脚本格式（不是工程格式）。关键部分（原文件是单行，这里为便于阅读加了换行）：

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
      <usage><led key="0" /><led key="1" /> ... 共 117 个 LED ... </usage>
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
        ... 共 18 个节点 ...
        <node><phase>1</phase><fx>1</fx></node>
      </customized>
      <bindToSlot><slot key="ALPHA" /></bindToSlot>
    </wave></waveList>
    <initColor><hue>0</hue><saturation>0</saturation><lightness>1</lightness><alpha>1</alpha></initColor>
  </effect></effectList>
</root>
```

- `group key="Layer Probe_0"` 对应效果的 `<viewport>Layer Probe_0</viewport>`，这个命名来自工程的图层名 `Layer Probe`。
- `G815LW` 的 `<usage>` 里列出了该键盘的 117 个 LED key；group 里其他设备的 `<usage />` 为空，所以只有键盘会被驱动。
- `viewportTransform` 用 `radius` 方式，输入是按键坐标（`keyPressX`、`keyPressY`），因此每个 LED 的波形值取决于它离被按按键的距离。

## 3. 单环波形

`CustomLinearWave` 由 18 个 `<node>` 定义。`phase` 是归一化到 `0..1` 的相位，`fx` 是输出值，绑定到 `ALPHA` 槽，因此 `fx` 直接作为 LED 亮度系数（0 为全黑，1 为全亮）。

节点（前后两半互为镜像）：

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

也就是说：除了 phase 0 / 1 附近一个窄而平滑的凸起外，波形几乎处处为 0（黑色）。随着波前推进，这个凸起向外扫过，这就是“单环”而不是重复花纹的原因：

- `length=120`、`freq=0.166667`：实测环在约 2.1 秒后离开键盘映射区域（最大半径约 51.7 grid），环宽约 3 grid。
- 效果上的 `duration=3000` 毫秒小于一个波形周期（`1 / 0.166667` = 6 秒），所以波不会绕回起点产生第二轮。
- 调参时：速度与 `length * freq` 成正比；`duration` 必须小于 `1 / freq` 才不会出现第二轮；把 `0..0.025` 的节点区间加宽会让环更宽。

### Aura FX Lab 如何合成波形

上面的 18 节点手写表是 `src/Effects.cs` 通用生成器的特例。一个效果由若干波峰 `(Center, Width, Amp)` 组成：每个峰按 `cos²(π/2 · s)` 每侧 8 步生成控制点，并补上 phase 0 / 1 端点；单峰正好得到与原模板相同的 18 个节点，双峰 35 个，三峰 52 个。`Center` 略小于 1 的峰会滞后于主环，形成内侧尾环（心跳脉冲、流星拖尾、脉冲星）；把 `duration` 设得大于 `1 / freq` 会让同一个峰按周期再次从按键发出新环（回声声呐）。窗口基于 profile 的 `profiles/G815LW/effect_base.xml` 合成脚本，只替换 `duration`、`length`、`freq`、`<customized>` 和 `<initColor>`。窗口里的实时预览用同一套模型在 `profiles/G815LW/layout.csv` 的 G815LW 逻辑灯效网格（`gx,gy`）上计算亮度，并用物理坐标与键帽尺寸（`px,py`）渲染键位；`layout.csv` 还可带可选的第 7 列 `role`，`role=eye`（G815LW 的 LED 570，即背面 ROG 眼）会画成原创风格的眼睛图标而不是辅助灯圆点。全部 8 个按键预设与参数见 [EFFECTS.zh-CN.md](EFFECTS.zh-CN.md)。

工程预设（**主题预设** 页签，例如 **心跳节奏 / Heartbeat**）在同一个预览画布上使用另一种模式：`src/Presets.cs` 按脚本里的图层顺序模拟各层，而不是径向波数学。Aura Creator 中队列越靠前 / `layer` 号越小越在上层，因此预览从最底层开始向上叠加，重叠键以上层为准。心跳节奏预设不修改原 `UserFiles\love.xml`，应用的是 `profiles/G815LW/presets/heartbeat/` 里的副本，经 `ripple_probe` 写入；`preset.ini` 让爱心层和流星层可以独立改色，而 `Static0`（底部边缘光环：12 个边缘灯 + 背面 ROG 眼 LED 570）和 `Static2`（顶部 5 灯）按爱心颜色加 0.235 HSL 亮度重新计算。白色外圈（`Static3`，34 键）特意从它的 `<usage>` 列表中移除了最底下一排的爱心两键（`RightMenu`、`Snapshot`）：Aura Creator 的图层叠加会让下方静态层在顶层 alpha 为 0 时透出来，因此直接不让白圈照这两键，保证爱心两次脉冲之间它们保持全黑。

## 4. 颜色

颜色保存在效果的 `<initColor>` 块中：

```xml
<initColor><hue>0</hue><saturation>0</saturation><lightness>1</lightness><alpha>1</alpha></initColor>
```

- `hue`、`saturation` 归一化到 `0..1`；
- `lightness` 是 HSL 的亮度（0..1），不是 HSV 的 value；
- `alpha` 固定为 1；
- 纯白为 `hue=0, saturation=0, lightness=1`。

波形只绑定 `ALPHA`，颜色由 `initColor` 提供，所以改 `<initColor>` 只改变波纹颜色，不影响形状、宽度、速度或时长。

`AuraRippleColor.exe` 用 `RgbToHsl` 把所选 RGB 转成 HSL，对按键特效只替换 `ripple_effect.xml` 中唯一一处 `<initColor>...</initColor>`，并保持 UTF-8 带 BOM；对工程预设则分别替换各改色目标的 `<initColor>`（心跳节奏里是爱心和流星），并按爱心颜色重算浅色跟随图层（`Static0`（含 LED 570）、`Static2`，同色相/饱和度、亮度 +0.235）。`scripts/set_color.ps1` 在 PowerShell 里做单色换算，供命令行使用。

## 5. 注入时序

Aura Creator 没有公开的插件接口来注册自定义效果脚本，所以本工具利用它自己的“保存并应用”流程替换脚本文件：

1. `apply_ripple.ps1` 用 `Get-AppxPackage` 定位 Aura Creator 的 `LocalState` 目录，确定 `UserScripts\ripple_probe.xml`；确保 Aura Creator 正在运行、已从最小化还原、界面已加载（`FileListComboBox` 可用）。
2. 确认当前选中的工程是 `ripple_probe` 且“保存并应用”按钮（`SaveAndApplyButton`）可用。
3. 启动 `inject_ripple.exe candidate target log`：记录目标文件的时间戳/大小，把 `"phase": "waiting"` 写入日志并开始每 1 毫秒轮询。
4. `apply_ripple.ps1` 等到日志进入 `waiting`（就绪握手，不再依赖固定 sleep），然后通过 UI Automation（`uia_invoke.ps1`：`InvokePattern` → `LegacyIAccessible` → 鼠标点击）触发“保存并应用”。
5. Aura Creator 先截断再重写 `ripple_probe.xml`；注入器检测到大小/时间变化（包括截断为 0 字节），等文件稳定约 30 毫秒后用候选脚本覆盖并读回比对；如果 Aura Creator 又写回，会重试最多 10 次（间隔 80 毫秒）。
6. 字节一致后日志以 `"phase": "done", "ok": true` 结束。Aura Creator 带着我们的脚本完成保存，LightingService 记录 `Apply Success, ModelName = WDL_NB_KB_RGB_LIGHTING`，键盘开始运行自定义波形。

这套时序对 Aura Creator 4.7.4.0 敏感；如果新版本改变了保存步骤的顺序，注入可能失败，此时日志会出现 `"ok": false` 或 `"phase": "no-write-detected"`。

## 6. UI Automation 与安全

- 先按标题 `Aura Creator` 找窗口；找不到时回退为“标题含 Aura 且内部有 `FileListComboBox` 的顶层窗口”。
- 最小化窗口的 UI Automation 子树为空，所以脚本会先 `ShowWindow(SW_RESTORE)` 还原、等控件加载、完成保存，**完成后总是自动最小化 Aura Creator**（`ShowWindow(SW_MINIMIZE)`）。Aura FX Lab 自身成功后不再关闭：保持打开、显示绿色“已应用到键盘 ✓”提示、重新启用所有控件以便继续调整，并把自身带回前台。
- Aura Creator 没运行时，脚本启动 `shell:AppsFolder\<AuraCreator PFN>!App`（包家族名通过 `Get-AppxPackage` 解析，通常是 `B9ECED6F.AURACreator_qmba6cd70vzyy`），最多等 60 秒窗口出现、再最多等 60 秒界面就绪。
- 工程选择用 `FileListComboBox` 的 `SelectionPattern` 校验。如果当前不是 `ripple_probe`（例如 `love`），会在下拉框里选择 `ripple_probe`，并等到“已选中 `ripple_probe` 且保存按钮可用”才继续；绝不会对别的工程点保存。

## 7. 局限

- 只验证了 G815LW / 117 LED 映射，其他键盘见 [PORTING.zh-CN.md](PORTING.zh-CN.md)。
- UI Automation 依赖 Aura Creator 4.7.4.0 的控件 AutomationId 与工程/脚本格式。
- 未测试其他 Windows 显示语言、其他 Aura Creator 版本或其他键盘。
- Aura Creator 最小化时，自动化期间会短暂出现在屏幕上，应用尝试结束后仍会自动缩回任务栏。
- 已验证的 ROG Strix G18 G815LW 上，AniMe 矩阵接口没有暴露（`SupportMatrixLED = 0`、`IsLEDMatrix = 0`、`LedMatrix_LastScript.xml` 为空），但背面 ROG 眼就是 G815LW 键盘 `<usage>` 里的物理 **LED 570**，可以通过 Aura Creator 脚本控制。已在实际键盘上验证：只点亮 LED 570 时，背面 ROG 大眼睛亮起洋红。目前只支持键盘、鼠标和 Wallpaper 的脚本控制。
