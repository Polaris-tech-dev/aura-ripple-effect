# 适配其他键盘 / 其他 Aura Creator 版本

目前只验证了 **Aura Creator 4.7.4.0 + G815LW**。所有设备相关内容都放在 **profile** 里，新增键盘无需改代码。

## Profile 目录结构

```
profiles/
  G815LW/
    profile.ini              profile 元数据（窗口与布局加载器读取）
    layout.csv               key,gx,gy,name：键盘全部 LED 的键位坐标（预览与触发距离用）
    effect_base.xml          基础脚本：设备映射 + 默认纯白涟漪波形
    ripple_probe.project.xml 用于创建 ripple_probe 的 Aura Creator 工程（Ripple 效果 type 10）
```

`profile.ini` 字段：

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

`Aura FX Lab` 会选取 `profiles/` 下第一个包含 `profile.ini` 的目录。不同键数和配列（60%、65%、75%、TKL、96%、带小键盘的全尺寸、有无小键盘的笔记本）都由 `layout.csv` 的网格数据决定：预览会按网格最小/最大边界自动缩放；`name` 非空的 LED 画成统一大小的圆角键帽，`name` 为空的画成小圆点辅助灯。

## 哪些内容是设备相关的

| 文件 | 设备相关部分 |
|---|---|
| `profiles/<id>/effect_base.xml` | `<viewport><group key="Layer Probe_0">` 里的键盘 `<device>` 块：`<model>`、`<model_name>`、`<csv>`、`<type>`、`<location>` 以及 `<usage><led key="..."/>` 列表（G815LW 是 117 个 LED）；另外还有与工程图层名对应的 group/viewport 名和 effect key。 |
| `profiles/<id>/ripple_probe.project.xml` | 工程 `<space>` 里的设备（G815LW、ROG GLADIUS II CORE、WallPaper）、图层里选中的 LED 索引（`<devices><device name="G815LW" ...>`），以及 Ripple 效果 type `10`。 |
| `profiles/<id>/layout.csv` | `effect_base.xml` 用到的每个 LED 一行：`key,gx,gy,px,py,name`。`name` 取自 Aura Creator 设备 CSV 的按键名，边缘/辅助灯留空。G815LW 的数据派生自 `LocalState\Devices\G815\WDL_G815LW.csv`（117 行，网格范围 0..50 × 0..13）。 |

其余部分（`src/Effects.cs` 里的 8 个效果、波形数学、节点生成、预览公式、脚本和 exe）与设备无关。

## 适配其他键盘

以下步骤**没有**在第二把键盘上验证过，只是复现已验证 G815LW profile 的构造方法。

1. **准备一个探针工程**
   - 关闭 Aura Creator，先备份 `%LOCALAPPDATA%\Packages\<AuraCreator PFN>\LocalState\UserFiles\`。
   - 打开 Aura Creator，为你的键盘新建工程，添加一个名为 `Layer Probe` 的图层（或保留默认名），效果选内置的 **Ripple**；如果要求选择按键，随意选几个。把工程保存/命名为 `ripple_probe`（文件必须是 `UserFiles\ripple_probe.xml`）。
   - 点一次“保存并应用”。

2. **保存 Aura Creator 生成的 Ripple 占位脚本作为参照**
   - 保存后复制 `LocalState\UserScripts\ripple_probe.xml` 到别处。它是 Aura Creator 为你这把键盘生成的占位脚本，里面有真实的 `<device>` 条目和 LED 列表，也能看出你的工程/图层名对应的 `<group key="...">` 与 `<viewport>` 名称。已验证的工程里是 `Layer Probe_0` / `Ripple0`。

3. **创建 `profiles/<你的ID>/`**
   - `ripple_probe.project.xml`：复制你保存的 `UserFiles\ripple_probe.xml`。
   - `effect_base.xml`：从 `profiles/G815LW/effect_base.xml` 出发，把 `<viewport><group key="...">` 里的键盘 `<device>` 块替换成参照脚本里你键盘的 `<device>` 元素（`<usage>` 非空的那个）。非键盘占位设备按你的工程实际情况保留或替换。让 group key 与 `<effect key="Ripple0"><viewport>...` 和参照脚本一致（或者在 Aura Creator 里把图层改名为 `Layer Probe`）。把 `<version>` 改成参照脚本里的版本头。
   - `layout.csv`：写表头 `key,gx,gy,px,py,name`，然后为 `effect_base.xml` 的 `<usage>` 里每个 `<led key="N"/>` 写一行：从 Aura Creator 设备定义 CSV（`LocalState\Devices\<设备文件夹>\<csv 名>.csv` 的 `LED N,...` 行）取第 2 列 `grid_x`、第 3 列 `grid_y`、第 6 列 `phy_x`、第 7 列 `phy_y`、第 10 列 `virtual_key`（`None` 写成空）。灯光网格（`gx, gy`）用于径向波的传播距离，物理坐标（`px, py`）用于真实键帽预览与 5×5 图标的摆放。
   - `profile.ini`：复制 G815LW 的，改 `id`、`name`、`device_model`、`device_csv`、`grid_width`、`grid_height`。

4. **保留波形和颜色块**
   - `profiles/G815LW/effect_base.xml` 已包含 `<effectList><effect key="Ripple0">...` 块（`CustomLinearWave` 18 节点、`bindToSlot` = `ALPHA`、`<initColor>`）；适配设备时不要改它。
   - 8 个效果与以后新增的波峰参数都会在应用时基于这份基础脚本合成，见 [EFFECTS.zh-CN.md](EFFECTS.zh-CN.md)。

5. **确认径向变换**
   - 效果里必须包含 `<viewportTransform><method key="radius"><input>keyPressX</input><input>keyPressY</input></method></viewportTransform>`，这样每个 LED 的波形值取决于它离被按按键的距离。和参照脚本对比，如果版本用的是别的 input 名就相应调整。

6. **测试**
   - 测试时只保留一个 profile 目录（或让你的 profile 按字母序排第一），运行 `AuraRippleColor.exe`，确认预览显示你的配列、点击按键能从正确位置触发。
   - 应用一个效果，检查 `inject_log.json` 是否 `"ok": true`，以及 LightingService 日志是否有 `Apply Success, ModelName = ...`。
   - 如果完全没有波纹，把 `effect_base.xml` 和占位脚本对照（标签名、device/usage、group 与 effect key）。

7. **分享**：其他键盘能用的 profile 很值得 PR——新增 `profiles/<型号>/` 并在本文件补一节，写明键盘型号、Aura Creator 版本和固件。

## 其他配列上的静止图标

静止图标在运行时由同一个 profile（`effect_base.xml` + `layout.csv`）生成，不需要额外的静态模板。`src/StaticFx.cs` 里的 5×5 图标位图会映射到 profile 的前五个主键行（按键名不少于 8 个、按物理 `py` 排序的行）：每行按固定的物理列网格挑选距离最近的键。没有顶部功能键行的键盘，只要有五个主键行也能映射。G815LW 上得到的是主键区中偏右的一块 5×5 键位；该映射尚未在其他 profile 上验证。

## 其他配列的预览说明

- 预览坐标只来自 `layout.csv`；TKL 或 60% 键盘只是网格更窄，不需要小键盘。
- 每个 `name` 非空的 LED 按物理坐标画成圆角键帽；空格、Backspace、Tab、Caps Lock、Enter、Shift、Ctrl、小键盘 0/+/Enter 等常见大键按名字加宽/加高。
- 边缘/辅助灯（`name` 为空）画成小圆点，和 G815LW 的 19 个额外 LED 一样。
- LED 数量更少的 profile 只会显示更少的圆点，其它逻辑不变。

## 适配其他 Aura Creator 版本

- UI Automation 依赖控件 AutomationId：`FileListComboBox`、`SaveAndApplyButton`。可用 Accessibility Insights 或 Windows SDK 的 `inspect.exe` 查看；如果改名了，需要同步改 `scripts/apply_ripple.ps1` 与 `scripts/uia_invoke.ps1`。
- 工程/脚本格式不是公开协议。把你新生成的 `UserScripts\ripple_probe.xml` 与 [HOW_IT_WORKS.zh-CN.md](HOW_IT_WORKS.zh-CN.md) 里记录的格式对比；如果标签或保存顺序变了，`src/InjectRipple.cs` 里的注入时序可能要调整。

## 故意没有自动化的部分

`scripts/apply_ripple.ps1` 和 GUI 不会自动生成 profile 或 LED 映射。任意机型的骨架自动捕获与首次引导计划放在后续阶段，需要其他机型的样本才能验证；当前版本只声称验证过 G815LW。
