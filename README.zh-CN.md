# Aura FX Lab

一个独立的本地 **Aura Creator 灯效脚本 XML 生成、编辑与管理工具**，内置可直接使用的按键灯效预设和静止灯效图标预设，并提供真实键帽布局的虚拟键盘实时预览与深色取色器。**非官方项目，与 ASUS 无关联、未获其认可。**

[English README](README.md) · [效果参考](docs/EFFECTS.zh-CN.md) · [原理说明](docs/HOW_IT_WORKS.zh-CN.md) · [机型适配](docs/PORTING.zh-CN.md)

![Aura FX Lab](docs/screenshots/color-picker.png)

![静止灯效](docs/screenshots/static-icons.png)

## 项目定位与合规说明

Aura FX Lab 用于**生成、编辑和管理你自己 Aura Creator 工程的 XML 脚本**，同时提供一组好看的预设：

- **生成**：根据设备 profile 与效果预设，合成 Aura Creator 脚本 XML（duration、length、freq、波形节点、`initColor`）。
- **编辑**：切换预设，用取色器或 `scripts/set_color.ps1` 改颜色，在 `src/Effects.cs` 调整按键特效、在 `src/StaticFx.cs` 调整静止图标，管理自定义色槽。
- **管理**：从 live 的 `ripple_effect.xml` 自动识别上次应用的效果和颜色；应用前备份、失败回滚；记住自定义色槽；支持随时重新应用当前 XML。
- **预设**：8 个按键触发灯效 + 12 个静止灯效像素图标（每个图标可改颜色并选择 5 种闪烁方式），在 G815LW 真实键位布局上实时预览。

本项目**不是**破解工具、DRM 绕过工具、刷机工具、Aura Creator 修改版或服务替代品：不修改 ASUS 的二进制文件或服务，不绕过授权或付费功能，不需要管理员权限，也不联网。它只配合你自己已安装的 Aura Creator，以及你自己创建/导入的 `ripple_probe`（Ripple 效果）工程使用。点击“应用”时，程序通过 Windows UI Automation 触发 Aura Creator 自身的**保存并应用**按钮，并把生成好的 XML 写入你当前用户目录下的脚本文件；完整说明和限制见 [DISCLAIMER.md](DISCLAIMER.md) 与 [docs/HOW_IT_WORKS.zh-CN.md](docs/HOW_IT_WORKS.zh-CN.md)。

## 功能

- **两个页签：按键特效 / 静止灯效。**
- **8 个按键触发特效**（全部基于 Aura Creator 的 `CustomLinearWave` 径向波）：不按键时全黑，按哪个键就从哪个键的位置起效。
- **12 个静止灯效像素图标**：心形、笑脸、星星、月亮、对勾、叉号、箭头、闪电、音符、王冠、幽灵、钻石。单色图标，各有默认色，支持 **5 种闪烁方式**：常亮、呼吸、慢闪、快闪、心跳。图标用 Aura Creator 原生波形（`ConstantWave`、`SineWave`、时间轴 `CustomLinearWave`）生成，只驱动点亮的键位。
- **虚拟键盘实时预览**：按设备定义里的真实物理键位（`px, py`，含加宽大键，117 个 LED）绘制；按键特效页签可点击任意键从该键触发；静止图标按所选闪烁方式与颜色实时预览。
- **静止灯效与按键特效互斥**：应用静止图标后，键盘常亮该图标；切回“按键特效”页签并重新应用即可恢复按键触发效果。
- **取色器**：色环、饱和度/明度方块、RGB 输入、预设菜单、标准色块、自定义色槽。每个预设有自己的默认色，也可以随意改成任意颜色。
- **一键应用**：把生成的 XML + 当前颜色写入 `ripple_effect.xml`，复用 Aura Creator 的“保存并应用”链路；自动启动/还原 Aura Creator，只保存 `ripple_probe` 工程。

| # | 效果 | 手感 | 默认色 |
|---|---|---|---|
| 1 | 纯白涟漪 / Pure Ripple | 经典干净的单环 | `#FFFFFF` |
| 2 | 回声声呐 / Echo Sonar | 按一下连续荡出三圈声呐波 | `#66CCFF` |
| 3 | 心跳脉冲 / Heartbeat | “咚-哒”两圈，第二圈稍弱 | `#FF3399` |
| 4 | 静水滴 / Raindrop | 又宽又慢的柔和涟漪 | `#7FD8FF` |
| 5 | 流星拖尾 / Comet Tail | 亮细环拖着渐淡的柔尾 | `#FFC24A` |
| 6 | 按键火星 / Key Spark | 只在按键周围闪一团暖橙火星（打字反馈） | `#FF7A00` |
| 7 | 柔光护盾 / Soft Halo | 按键周围晕开一小圈薄荷色柔光 | `#51FFB0` |
| 8 | 脉冲星 / Pulsar | 亮窄环领跑，两道较弱尾环跟随 | `#7DF9FF` |

**静止灯效图标：** 心形 Heart `#FF3399` · 笑脸 Smile `#FFC24A` · 星星 Star `#FFD24A` · 月亮 Moon `#7FD8FF` · 对勾 Check `#51FFB0` · 叉号 Cross `#FF3B4E` · 箭头 Arrow `#00E5FF` · 闪电 Bolt `#B366FF` · 音符 Note `#7DF9FF` · 王冠 Crown `#FFB020` · 幽灵 Ghost `#B9E6FF` · 钻石 Gem `#66F0FF`。**没有加入 ROG logo 预设**：键位点阵太粗放不出清晰 logo，同时也为避免使用官方商标。

参数与效果模型见 [docs/EFFECTS.zh-CN.md](docs/EFFECTS.zh-CN.md)。

## 状态与兼容性

- 已验证：**Aura Creator 4.7.4.0**、Windows 11（150% 缩放）、**G815LW** 配置（117 个 LED：98 个按键 + 19 个边缘/辅助灯，`WDL_NB_KB_RGB_LIGHTING`）。
- 单峰（18 节点）、双峰（35 节点）、三峰（52 节点）按键特效脚本均已实测注入并被 LightingService 接受（`Apply Success`）。
- 静止图标脚本（常亮 `ConstantWave`、呼吸 `SineWave` freq 0.4、慢闪/快闪/心跳时间轴 `CustomLinearWave`，仅包含图标的按键子集）也已实测注入并被接受（`Apply Success`）。
- 预览是校准过的近似模拟，最终观感以键盘为准；图标未列入的键预计保持熄灭（适配新机型时需在真机确认）。
- **设备 Profile 抽象**：所有设备相关内容都放在 `profiles/<id>/` 下。目前只带并验证了 `profiles/G815LW/`；无小键盘或其他配列/型号可按 [docs/PORTING.zh-CN.md](docs/PORTING.zh-CN.md) 增加 profile，无需改代码。
- Aura Creator 升级可能改变界面自动化控件或工程/脚本格式导致失效，请视为实验性工具。
- 依赖：Windows 10/11、已安装 Aura Creator 4.7.x、Windows PowerShell 5.1、.NET Framework 4.x（`csc.exe`，Win10/11 自带，仅编译 exe 时需要）。
- 不需要 Python、不需要管理员权限、没有后台服务、不联网。

## 快速开始

```powershell
# 1. 克隆仓库后编译两个 exe，并初始化 live 用的 ripple_effect.xml
powershell -ExecutionPolicy Bypass -File .\build.ps1
```

`build.ps1` 会在仓库根目录生成 `AuraRippleColor.exe`（Aura FX Lab 窗口）和 `inject_ripple.exe`（覆盖注入器）。如果根目录没有 `ripple_effect.xml`，会从 G815LW profile 的纯白基础脚本（`profiles/G815LW/effect_base.xml`）复制一份。

2. **确保 Aura Creator 里有一个名为 `ripple_probe` 的工程。**
   - 关闭 Aura Creator；
   - 把 `profiles\G815LW\ripple_probe.project.xml` 复制为
     `%LOCALAPPDATA%\Packages\<AuraCreator 包家族名>\LocalState\UserFiles\ripple_probe.xml`
     （包家族名通常是 `B9ECED6F.AURACreator_qmba6cd70vzyy`；apply 脚本会用 `Get-AppxPackage` 自动探测）；
   - 打开 Aura Creator，在右上角工程下拉框选中 `ripple_probe`。
   - 该工程文件来自一台同时有 G815LW 键盘、ROG GLADIUS II CORE 鼠标和 Wallpaper 的机器。如果你的系统加载不正常，请按 [docs/PORTING.zh-CN.md](docs/PORTING.zh-CN.md) 用自己的设备新建 Ripple 工程并存为 `ripple_probe`。

3. **运行 `AuraRippleColor.exe`**，在顶部选择“按键特效”或“静止灯效”页签，点选卡片/图标、按需调整颜色与闪烁方式，点 **应用**。

   后续流程：
   - 窗口基于 profile 的基础脚本，合成“选中效果 + 当前颜色”的脚本（length、freq、duration、波形节点、initColor）；
   - `scripts/apply_ripple.ps1`：Aura Creator 没打开会自动启动，最小化会自动还原并等界面加载完成，确认当前工程是 `ripple_probe`（若当前是 `love` 或其他工程会先切到 `ripple_probe`），然后点击“保存并应用”；
   - `inject_ripple.exe`：等 Aura Creator 重写完 `LocalState\UserScripts\ripple_probe.xml` 后，用生成的脚本覆盖并读回校验；
   - 键盘切换到新效果。

   如果 Aura Creator 原本最小化，会在应用期间短暂还原、完成后自动再最小化回去；如果原本没打开，会自动启动并保持打开。失败时窗口会弹提示并还原之前的 `ripple_effect.xml`，当前已生效的灯效不受影响。下次打开窗口会从 live 的 `ripple_effect.xml` 自动识别上次应用的效果和颜色。

> 全新克隆后第一次运行可能会出现 `inject_ripple.exe not found, building it...`：apply 脚本会自动调用 `csc.exe` 从 `src/InjectRipple.cs` 编译注入器。

## 安全说明

- **绝不保存或修改 `love` 原工程**：`apply_ripple.ps1` 只有确认当前选中的是 `ripple_probe` 才会点“保存并应用”，否则直接报错退出。
- 仓库不包含任何 ASUS 二进制、DLL 或反汇编代码；只分发本工具自己的源码、文档、截图和 profile 数据。
- 只操作当前用户目录下的本地文件和你自己安装的 Aura Creator 界面；不需要管理员权限、不装服务/驱动、不联网。
- 同目录的 `inject_log.json` 是最近一次注入日志，成功时包含 `"ok": true`。

## 命令行

```powershell
# Aura FX Lab 窗口（可用环境变量 AURARIPPLE_LANG=en 或 zh 强制语言；默认跟随 Windows 界面语言）
.\AuraRippleColor.exe

# 重新注入当前 live 的 ripple_effect.xml（自动启动/还原 Aura Creator）
powershell -ExecutionPolicy Bypass -File .\scripts\apply_ripple.ps1

# 不改波形、只改当前 live 效果的颜色（#RRGGBB、#RGB 或预设名：white red orange yellow green cyan blue purple pink ice warm）
powershell -ExecutionPolicy Bypass -File .\scripts\set_color.ps1 "#FF3399"
.\scripts\color-cli.cmd pink

# 只改 ripple_effect.xml 里的 initColor 不应用
powershell -ExecutionPolicy Bypass -File .\scripts\set_color.ps1 purple -NoApply
```

`apply_ripple.ps1` 还支持 `-Candidate <xml>`、`-Target <UserScripts xml>`、`-Log <json>`、`-TimeoutSeconds <秒>`；`inject_ripple.exe <candidate> <target> <log> [timeoutSeconds]` 也可以单独测试。

## 仓库结构

```
AuraRippleColor.exe         编译产物：Aura FX Lab 窗口（gitignore；由 build.ps1 生成）
inject_ripple.exe           编译产物：注入器（gitignore；由 build.ps1 生成）
ripple_effect.xml           下次应用使用的 live 脚本（gitignore；首次由 profile 复制）
custom_colors.txt           live 自定义色槽（gitignore；默认紫 + 白）
inject_log.json             最近一次注入日志（gitignore）
build.ps1                   用系统自带 csc.exe 编译两个 exe
src/
  AuraRippleColor.cs        程序入口、颜色换算、色环控件
  MainForm.cs               Aura FX Lab 主窗口：预览、效果卡片、取色器、应用流程
  Effects.cs                8 个效果目录、波形数学、节点生成、脚本合成、profile 加载
  StaticFx.cs               12 个静止图标预设、5×5 图标映射、闪烁包络、静止/闪烁脚本合成与识别
  Preview.cs                设备布局加载 + 虚拟键盘动画预览控件（按键波纹 + 静止图标两种模式）
  InjectRipple.cs           注入器源码（等写入 → 覆盖 → 校验）
  app.manifest              DPI 感知 + 通用控件
  app.ico                   彩色色环图标（自绘原创）
scripts/
  apply_ripple.ps1          启动/还原 Aura Creator、等界面就绪、选择 ripple_probe、应用
  uia_invoke.ps1            UIA 点击按钮（InvokePattern → LegacyIAccessible → 鼠标回退）
  set_color.ps1             十六进制/预设色 → HSL initColor，并调用 apply
  color-cli.cmd             set_color.ps1 的命令行包装
profiles/G815LW/
  profile.ini               profile 元数据（id、设备型号/csv、文件名）
  layout.csv                key,gx,gy,px,py,name（117 个 LED：灯光网格 + 物理键位坐标，派生自 Aura Creator 的 WDL_G815LW.csv）
  effect_base.xml           G815LW 的 CustomLinearWave 基础脚本（纯白涟漪、纯白）
  ripple_probe.project.xml  创建 ripple_probe 工程所用的 Aura Creator 工程文件
docs/
  EFFECTS.zh-CN.md          按键特效模型、静止图标、闪烁方式、全部参数与微调方法
  HOW_IT_WORKS.zh-CN.md     波形、颜色、注入时序与预览原理
  PORTING.zh-CN.md          其他键盘的 profile 适配 / 其他 Aura Creator 版本
  screenshots/              Aura FX Lab 截图：按键特效与静止灯效（中/英）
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
