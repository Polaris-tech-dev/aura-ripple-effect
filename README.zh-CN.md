# Aura Ripple Effect

给 ASUS Aura Creator 键盘用的“按键单环扩散波纹”灯效 + 深色改色窗口。**非官方、实验性项目。**

[English README](README.md)

![色彩窗口](docs/screenshots/color-picker.png)

## 效果

- **不按键**：键盘保持全黑。
- **按下任意键**：从该键位置扩散出**纯色单环**，到键盘边缘淡出消失、不反弹；约 3 秒后脚本结束，键盘回到全黑。
- **改颜色**：运行 `AuraRippleColor.exe`，在仿原生的深色“色彩”窗口里选择颜色（色环、饱和度/明度方块、RGB 输入、预设、标准色块、自定义色槽），点 **确定** 几秒后键盘即更新。

灯效本体是 `CustomLinearWave` 自定义波形脚本，在 Aura Creator 保存隐藏的 Ripple 工程时注入（原理见 [docs/HOW_IT_WORKS.zh-CN.md](docs/HOW_IT_WORKS.zh-CN.md)）。

## 状态与兼容性

- 已验证：**Aura Creator 4.7.4.0**、Windows 11（150% 缩放）、**G815LW** 键盘（117 个 LED，`WDL_NB_KB_RGB_LIGHTING`）。
- LED 映射与键盘型号绑定，目前只带 G815LW 的已验证模板；其他键盘见 [docs/PORTING.zh-CN.md](docs/PORTING.zh-CN.md)。
- Aura Creator 升级可能改变界面自动化控件或工程/脚本格式导致失效，请视为实验性工具。
- 依赖：Windows 10/11、已安装 Aura Creator 4.7.x、Windows PowerShell 5.1、.NET Framework 4.x（`csc.exe`，Win10/11 自带，仅编译 exe 时需要）。
- 不需要 Python、不需要管理员权限、没有后台服务、不联网。

## 快速开始

```powershell
# 1. 克隆仓库后编译两个 exe，并生成 live 用的 ripple_effect.xml
powershell -ExecutionPolicy Bypass -File .\build.ps1
```

`build.ps1` 会在仓库根目录生成 `AuraRippleColor.exe`（色彩窗口）和 `inject_ripple.exe`（覆盖注入器）。如果根目录没有 `ripple_effect.xml`，会从 `template/ripple_effect.xml`（默认纯白）复制一份。

2. **确保 Aura Creator 里有一个名为 `ripple_probe` 的工程。**
   - 关闭 Aura Creator；
   - 把 `template\ripple_probe.project.xml` 复制为
     `%LOCALAPPDATA%\Packages\<AuraCreator 包家族名>\LocalState\UserFiles\ripple_probe.xml`
     （包家族名通常是 `B9ECED6F.AURACreator_qmba6cd70vzyy`；apply 脚本会用 `Get-AppxPackage` 自动探测）；
   - 打开 Aura Creator，在右上角工程下拉框选中 `ripple_probe`。
   - 该工程文件来自一台同时有 G815LW 键盘、ROG GLADIUS II CORE 鼠标和 Wallpaper 的机器。如果你的系统加载不正常，请按 [docs/PORTING.zh-CN.md](docs/PORTING.zh-CN.md) 用自己的键盘新建 Ripple 工程并存为 `ripple_probe`。

3. **运行 `AuraRippleColor.exe`**，选好颜色点 **确定**。

   后续流程：
   - 只把颜色（HSL）写入 `ripple_effect.xml` 的 `<initColor>`，不动波形；
   - `scripts/apply_ripple.ps1`：Aura Creator 没打开会自动启动，最小化会自动还原并等界面加载完成，确认当前工程是 `ripple_probe`（若当前是 `love` 或其他工程会先切到 `ripple_probe`），然后点击“保存并应用”；
   - `inject_ripple.exe`：等 Aura Creator 重写完 `LocalState\UserScripts\ripple_probe.xml` 后，用 `ripple_effect.xml` 覆盖并读回校验；
   - 键盘显示新颜色。

   如果 Aura Creator 原本最小化，会在应用期间短暂还原、完成后自动再最小化回去；如果原本没打开，会自动启动并保持打开。失败时窗口会弹提示并还原 `ripple_effect.xml`，当前已生效的灯效不受影响。

4. （可选）给 `AuraRippleColor.exe` 建一个桌面快捷方式。

> 全新克隆后第一次运行可能会出现 `inject_ripple.exe not found, building it...`：apply 脚本会自动调用 `csc.exe` 从 `src/InjectRipple.cs` 编译注入器。

## 安全说明

- **绝不保存或修改 `love` 原工程**：`apply_ripple.ps1` 只有确认当前选中的是 `ripple_probe` 才会点“保存并应用”，否则直接报错退出。
- 仓库不包含任何 ASUS 二进制、DLL 或反汇编代码；只分发本工具自己的源码、文档和两份小 XML 模板。
- 只操作当前用户目录下的本地文件和你自己安装的 Aura Creator 界面；不需要管理员权限、不装服务/驱动、不联网。
- 同目录的 `inject_log.json` 是最近一次注入日志，成功时包含 `"ok": true`。

## 命令行

```powershell
# 色彩窗口（可用环境变量 AURARIPPLE_LANG=en 或 zh 强制语言；默认跟随 Windows 界面语言）
.\AuraRippleColor.exe

# 重新注入当前 ripple_effect.xml（自动启动/还原 Aura Creator）
powershell -ExecutionPolicy Bypass -File .\scripts\apply_ripple.ps1

# 命令行改色（#RRGGBB、#RGB 或预设名：white red orange yellow green cyan blue purple pink ice warm）
powershell -ExecutionPolicy Bypass -File .\scripts\set_color.ps1 "#FF3399"
.\scripts\color-cli.cmd pink

# 只改 ripple_effect.xml 不应用
powershell -ExecutionPolicy Bypass -File .\scripts\set_color.ps1 purple -NoApply
```

`apply_ripple.ps1` 还支持 `-Candidate <xml>`、`-Target <UserScripts xml>`、`-Log <json>`、`-TimeoutSeconds <秒>`；`inject_ripple.exe <candidate> <target> <log> [timeoutSeconds]` 也可以单独测试。

## 仓库结构

```
AuraRippleColor.exe        编译产物：色彩窗口（gitignore；由 build.ps1 生成）
inject_ripple.exe          编译产物：注入器（gitignore；由 build.ps1 生成）
ripple_effect.xml          下次应用使用的 live 脚本（gitignore；首次由 template/ 复制）
custom_colors.txt          live 自定义色槽（gitignore；默认紫 + 白）
inject_log.json            最近一次注入日志（gitignore）
build.ps1                  用系统自带 csc.exe 编译两个 exe
src/
  AuraRippleColor.cs       取色窗口源码（中/英双语界面）
  InjectRipple.cs          注入器源码（等写入 → 覆盖 → 校验）
  app.manifest             DPI 感知 + 通用控件
  app.ico                  彩色色环图标（自绘原创）
scripts/
  apply_ripple.ps1         启动/还原 Aura Creator、等界面就绪、选择 ripple_probe、应用
  uia_invoke.ps1           UIA 点击按钮（InvokePattern → LegacyIAccessible → 鼠标回退）
  set_color.ps1            十六进制/预设色 → HSL initColor，并调用 apply
  color-cli.cmd            set_color.ps1 的命令行包装
template/
  ripple_effect.xml        G815LW 单环波纹脚本模板，initColor = 纯白
  ripple_probe.project.xml 创建 ripple_probe 工程所用的 Aura Creator 工程文件
docs/
  HOW_IT_WORKS.zh-CN.md    波形、颜色与注入时序原理
  PORTING.zh-CN.md         其他键盘/新版本的适配方法
  screenshots/             色彩窗口截图（中/英）
```

## 会涉及的 Aura Creator 文件

| 路径 | 用途 |
|---|---|
| `%LOCALAPPDATA%\Packages\<AuraCreator PFN>\LocalState\UserFiles\ripple_probe.xml` | Aura Creator 工程文件（`ripple_probe`） |
| `%LOCALAPPDATA%\Packages\<AuraCreator PFN>\LocalState\UserScripts\ripple_probe.xml` | 点“保存并应用”时 Aura Creator 写出的脚本；本工具在写入后覆盖它 |
| `%ProgramFiles(x86)%\LightingService\script\LastScript.xml` | LightingService 当前加载的生效脚本（由 Aura Creator 写入，本工具只读） |

## 卸载 / 恢复

- 删除本目录和快捷方式即可。本工具不安装服务/驱动，也不写注册表。
- 想让 Aura Creator 回到普通状态：在 Aura Creator 里选择其他工程点“保存并应用”，或关闭 Aura Creator 后删除 `UserFiles\ripple_probe.xml`。

## 许可与免责声明

MIT License，见 [LICENSE](LICENSE) 与 [DISCLAIMER.md](DISCLAIMER.md)。本项目与 ASUSTeK Computer Inc. 无关联、未获其认可；ASUS、ROG、Aura、Aura Creator、Armoury Crate 是其商标。
