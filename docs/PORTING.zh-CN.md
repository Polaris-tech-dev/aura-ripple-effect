# 适配其他键盘 / 其他 Aura Creator 版本

目前只验证了 **Aura Creator 4.7.4.0 + G815LW**。下面说明哪些内容是设备相关的，以及如何改模板。

## 哪些内容是设备相关的

| 文件 | 设备相关部分 |
|---|---|
| `template/ripple_effect.xml` | `<viewport><group key="Layer Probe_0">` 里的键盘 `<device>` 块：`<model>`、`<model_name>`、`<csv>`、`<type>`、`<location>` 以及 `<usage><led key="..."/>` 列表（G815LW 是 117 个 LED）；另外还有与工程图层名对应的 group/viewport 名和 effect key。 |
| `template/ripple_probe.project.xml` | 工程 `<space>` 里的设备（G815LW、ROG GLADIUS II CORE、WallPaper）、图层里选中的 LED 索引（`<devices><device name="G815LW" ...>`），以及 Ripple 效果 type `10`。 |

其余内容（`CustomLinearWave` 的 18 个节点、`duration=3000`、`freq=0.166667`、`length=120`、`initColor` 处理、脚本和 exe）与设备无关。

## 适配其他键盘

以下步骤**没有**在第二把键盘上验证过，只是复现已验证模板的构造方法。

1. **准备一个探针工程**
   - 关闭 Aura Creator，先备份 `%LOCALAPPDATA%\Packages\<AuraCreator PFN>\LocalState\UserFiles\`。
   - 打开 Aura Creator，为你的键盘新建工程，添加一个名为 `Layer Probe` 的图层（或保留默认名），效果选内置的 **Ripple**；如果要求选择按键，随意选几个。把工程保存/命名为 `ripple_probe`（文件必须是 `UserFiles\ripple_probe.xml`）。
   - 点一次“保存并应用”。

2. **保存 Aura Creator 生成的 Ripple 占位脚本作为参照**
   - 保存后复制 `LocalState\UserScripts\ripple_probe.xml` 到别处。它是 Aura Creator 为你这把键盘生成的占位脚本，里面有真实的 `<device>` 条目和 LED 列表，也能看出你的工程/图层名对应的 `<group key="...">` 与 `<viewport>` 名称。已验证的工程里是 `Layer Probe_0` / `Ripple0`。

3. **把设备块搬进 `ripple_effect.xml`**
   - 在占位脚本里找到 `<viewport>` 下的 `<group key="...">...</group>`。
   - 把其中键盘的 `<device>` 元素（`<usage>` 非空的那个）复制到 `template/ripple_effect.xml`（或 live 的 `ripple_effect.xml`）的 `<group key="...">` 里，替换 G815LW 的设备块。
   - 只保留你真正想驱动的设备；非键盘占位项可以保留空 `<usage />` 或删掉。
   - 让 group key 与 `<effect key="Ripple0"><viewport>...</viewport>` 的值和参照脚本一致（或者在 Aura Creator 里把图层改名为 `Layer Probe` 来匹配）。

4. **确认径向变换**
   - 效果里必须包含 `<viewportTransform><method key="radius"><input>keyPressX</input><input>keyPressY</input></method></viewportTransform>`，这样每个 LED 的波形值取决于它离被按按键的距离。和参照脚本对比，如果版本用的是别的 input 名就相应调整。

5. **保留波形和颜色块**
   - 整段复制 `template/ripple_effect.xml` 里的 `<effectList><effect key="Ripple0">...`：带 18 个 `<customized>` 节点的 `CustomLinearWave`、`bindToSlot` = `ALPHA`、`<initColor>`。
   - 键盘更大或更小时，环离开键盘的时间会变。可调项：`length`（环的尺度/速度）、`freq`、`duration`（保持 `duration < 1 / freq` 避免第二轮），以及 `0..0.025` 节点区间的宽度（环宽）。

6. **测试**
   - 把改好的文件存为 exe 同目录的 `ripple_effect.xml`，运行 `scripts\apply_ripple.ps1`，检查 `inject_log.json` 是否 `"ok": true`，以及 LightingService 日志是否有 `Apply Success, ModelName = ...`。
   - 如果完全没有波纹，把改后的模板和占位脚本对照（标签名、device/usage、group 与 effect key）。

7. **分享**：其他键盘能用的模板很值得 PR——可以加 `template/devices/<model>.xml` 或在本文件里补一节，写明键盘型号、Aura Creator 版本和固件。

## 适配其他 Aura Creator 版本

- UI Automation 依赖控件 AutomationId：`FileListComboBox`、`SaveAndApplyButton`。可用 Accessibility Insights 或 Windows SDK 的 `inspect.exe` 查看；如果改名了，需要同步改 `scripts/apply_ripple.ps1` 与 `scripts/uia_invoke.ps1`。
- 工程/脚本格式不是公开协议。把你新生成的 `UserScripts\ripple_probe.xml` 与 [HOW_IT_WORKS.zh-CN.md](HOW_IT_WORKS.zh-CN.md) 里记录的格式对比；如果标签或保存顺序变了，`src/InjectRipple.cs` 里的注入时序可能要调整。
- `template/ripple_effect.xml` 里的 `<version>` 是 `4.7.4.0`；如果 Aura Creator 生成的脚本版本头变了，把它改成一致。

## 故意没有自动化的部分

`scripts/apply_ripple.ps1` 不会自动生成工程或 LED 映射。自动生成需要逆向 Aura Creator 的每设备 CSV/key 表，且没有经过验证；上面的手工步骤能保证项目只声称自己验证过的内容。
