# Aura FX Lab

一个独立的本地 **Aura Creator 灯效脚本 XML 生成、编辑与管理工具**，内置多个可直接使用的按键灯效预设，并提供虚拟键盘实时预览与深色取色器。**非官方项目，与 ASUS 无关联、未获其认可。**

[English README](README.md) · [在线预览站](https://polaris-tech-dev.github.io/aura-ripple-effect/) · [效果参考](docs/EFFECTS.zh-CN.md) · [原理说明](docs/HOW_IT_WORKS.zh-CN.md) · [机型适配](docs/PORTING.zh-CN.md)

![Aura FX Lab](docs/screenshots/color-picker.png)

## 在线交互预览站

仓库里的 `site/` 是一个纯静态网站，其内容也同步放在专门的 **`gh-pages`** 分支上，用于 GitHub Pages 发布：**https://polaris-tech-dev.github.io/aura-ripple-effect/**

启用方式：打开仓库 **Settings → Pages → Build and deployment**，把 **Source** 选为 **Deploy from a branch**，Branch 选 **`gh-pages`**，目录选 **`/ (root)`**，点击 **Save**；大约一分钟后 GitHub 会自动构建并发布。不需要 GitHub Actions workflow。

- `index.html`：预览站首页，入口导航 + 项目介绍。
- `effects.html`：8 个按键特效交互预览；点击虚拟键盘任意键触发波纹，可切换默认色 / 统一自定义色，支持暂停动画。
- `heartbeat.html`：心跳节奏 / Heartbeat；爱心与流星两层分别取色，底部光环（12 灯）+ 背面 ROG 眼（LED 570）+ 顶部 5 灯同步浅色，白色外圈不盖住爱心最底两键。
- `aurora.html`：极光之息 / Aurora Veil；可切换 4 套主题（极光之息 / 樱花夜 / 深海微光 / 赛博霓虹），实时调节流动速度、星光亮度和流星亮度（0% 即关闭）。

桌面软件内置同一套预览逻辑；网站用于无需安装即可在浏览器中试玩这些效果。

### 一键下载 Windows 桌面版

下载地址：**https://polaris-tech-dev.github.io/aura-ripple-effect/download/Aura-FX-Lab.zip**（预览站首页与顶部导航栏也有“一键下载桌面版”按钮）。

压缩包内含 `AuraRippleColor.exe`、`inject_ripple.exe`、`scripts/`、`profiles/`、`src/`、文档与 README。请完整解压后运行 `AuraRippleColor.exe`；需要 Windows 10/11、Aura Creator 4.7.x 以及你自己创建的 `ripple_probe` 工程。需要重新打包时运行 `powershell -ExecutionPolicy Bypass -File .\scripts\package_release.ps1`：它会调用 `build.ps1` 编译最新源码、整理干净的发布目录，并生成 `site/download/Aura-FX-Lab.zip` 及对应 `.sha256`。

## 项目定位与合规说明

Aura FX Lab 用于**生成、编辑和管理你自己 Aura Creator 工程的 XML 脚本**，同时提供一组好看的预设：

- **生成**：根据设备 profile 与效果预设，合成 Aura Creator 脚本 XML（duration、length、freq、波形节点、`initColor`）。
- **编辑**：切换预设，用取色器或 `scripts/set_color.ps1` 改颜色，在 `src/Effects.cs` 中调参数，管理自定义色槽。
- **管理**：从 live 的 `ripple_effect.xml` 自动识别上次应用的效果和颜色；应用前备份、失败回滚；记住自定义色槽；支持随时重新应用当前 XML。
- **预设**：8 个按键触发灯效，外加 **主题预设** 页签里的 5 个多图层预设：由原 `love` 工程整合的 **心跳节奏 / Heartbeat**，以及四套极光主题 **极光之息 / Aurora Veil**、**樱花夜 / Sakura Night**、**深海微光 / Abyss Glow**、**赛博霓虹 / Neon Pulse**（带流动速度、星光亮度、流星亮度滑块）。

本项目**不是**破解工具、DRM 绕过工具、刷机工具、Aura Creator 修改版或服务替代品：不修改 ASUS 的二进制文件或服务，不绕过授权或付费功能，不需要管理员权限，也不联网。它只配合你自己已安装的 Aura Creator，以及你自己创建/导入的 `ripple_probe`（Ripple 效果）工程使用。点击“应用”时，程序通过 Windows UI Automation 触发 Aura Creator 自身的**保存并应用**按钮，并把生成好的 XML 写入你当前用户目录下的脚本文件；完整说明和限制见 [DISCLAIMER.md](DISCLAIMER.md) 与 [docs/HOW_IT_WORKS.zh-CN.md](docs/HOW_IT_WORKS.zh-CN.md)。

## 功能

- **8 个按键触发特效**（全部基于 Aura Creator 的 `CustomLinearWave` 径向波）：不按键时全黑，按哪个键就从哪个键的位置起效。
- **虚拟键盘物理键帽实时预览**：按物理坐标 `px,py` 绘制 G815LW 的真实键帽（117 个 LED，含背面 ROG 眼 LED 570，绘制为原创眼睛图标，带真实键宽/键高），波纹距离仍按逻辑灯效网格 `gx,gy` 计算。点击预览里的任意按键即可从该键触发当前按键特效；同一画布也用于预览“主题预设”图层。
- **取色器**：色环、饱和度/明度方块、RGB 输入、预设菜单、标准色块、自定义色槽。每个按键效果有自己的默认色，也可以随意改成任意颜色。
- **中 / 英双语界面（中文 / ENG）**：点窗口左下角的 **中文 / ENG** 即可即时切换，所有标签、提示、预设菜单、预设卡片和状态文案同步更新，当前选中的效果/预设、颜色和滑块不会丢失；选择会保存到 `ui_lang.txt`（环境变量 `AURARIPPLE_LANG` 仍可临时覆盖）。
- **主题预设：心跳节奏 / Heartbeat**：保存在 `profiles/G815LW/presets/heartbeat/` 的 `love` 生成脚本副本，经 `ripple_probe` 载体应用。Aura Creator 中层号越小/队列越靠前越在上层，所以从上到下是 `Comet3` → `Strobing4` → `Static3` → `Static2` → `Static0` → `Static1`：
  - `Comet3`（22 键流星，可改色，默认 `#FFFFFF`）在爱心**上方**，扫过时会贯穿爱心而不是被挡住；
  - `Strobing4`（21 键闪烁爱心，可改色，默认 `#FF00CA`）独占最底下一排的 `RightMenu` / `Snapshot` 两键；
  - `Static3`（34 键，整个键盘最外圈含 F 区和小键盘，但**排除**爱心最底两键）常亮白光；白圈完全不照这两键，所以爱心粉色不亮时它们保持全黑，不会透出白光；
  - `Static2`（顶部 5 个辅助灯）和 `Static0`（底部边缘光环 12 灯 + 背面 ROG 眼 LED 570，共 13 灯）同步跟随爱心颜色，同色相/同饱和度、亮度 +0.235；
  - `Static1`（鼠标 2 区）保持原设计；原 `love.xml` 全程不修改、不保存。
- **预设独立改色**：在“主题预设”页签，点预览下方的 **爱心 / Heart** 或 **流星 / Comet**，再用右侧取色器改色；两个图层颜色相互独立，底部光环、背面 ROG 眼与顶部 5 灯始终同步为爱心的浅色版本。再次打开窗口会从 `ripple_effect.xml` 自动识别两个图层的当前颜色。
- **极光主题预设（4 套）**：`profiles/G815LW/presets/{aurora,sakura,abyss,neon}/` 各含一份 13 层脚本：最上层流星 `Comet0`、3 组星点呼吸层 `Breathing1`–`Breathing3`（共 29 键）、6 条渐变呼吸光带 `Breathing4`–`Breathing9`（覆盖全部 98 键）、深色夜空底色 `Static10`、底部边缘 12 灯 + 背面 ROG 眼 LED 570 `Breathing11`（共 13 灯）、顶部 5 灯 `Breathing12`。四套主题结构相同，只替换配色与夜空底色。
- **预设滑块**：四套极光主题在预设页显示 **流动速度**（0.40×–1.80×，按比例重写所有 `SineWave` 呼吸层的 `freq`）、**星光亮度**（0%–120%，按比例缩放星点 `initColor` 的 HSL 亮度）和 **流星亮度**（0%–100%，缩放流星层亮度）。0% 时星点/流星层会写成透明（`<max>0</max><min>0</min>` + 黑色），干净关闭且不会压暗下层。滑块实时更新预览，并在重新打开软件时从 live 脚本自动识别。
- **一键应用**：把“选中的效果/预设 + 当前颜色/滑块”合成为脚本，复用 Aura Creator 的“保存并应用”链路注入；自动启动/还原 Aura Creator，只保存 `ripple_probe` 工程；**应用完成后自动最小化 Aura Creator，Aura FX Lab 保持打开**并显示绿色“已应用到键盘 ✓”，可以继续调整再点应用。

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

参数与效果模型见 [docs/EFFECTS.zh-CN.md](docs/EFFECTS.zh-CN.md)。

### 主题预设：心跳节奏 / Heartbeat

![心跳节奏预设（中文界面）](docs/screenshots/heartbeat-zh.png)

英文界面：[docs/screenshots/heartbeat-en.png](docs/screenshots/heartbeat-en.png)

### 主题预设：极光之息 / Aurora Veil + 樱花夜 / Sakura Night + 深海微光 / Abyss Glow + 赛博霓虹 / Neon Pulse

四个主题分别位于 `profiles/G815LW/presets/` 下的 `aurora`、`sakura`、`abyss`、`neon`，也可以在线试玩：[aurora.html](https://polaris-tech-dev.github.io/aura-ripple-effect/aurora.html)。每个主题各自包含 13 层脚本；心跳节奏保留自己的双图层改色，不显示极光的三条滑块。

## 状态与兼容性

- 已验证：**Aura Creator 4.7.4.0**、Windows 11（150% 缩放）、**G815LW** 配置（117 个 LED：98 个按键 + 19 个边缘/辅助灯，其中包含背面 ROG 眼 LED 570，`WDL_NB_KB_RGB_LIGHTING`）。
- 单峰（18 节点）、双峰（35 节点）、三峰（52 节点）脚本均已实测注入并被 LightingService 接受（`Apply Success`）；**心跳节奏**（6 图层、2 个独立改色目标、流星在爱心之上、白色外圈不含爱心最底两键）与**极光之息**（13 图层、11 个 `SineWave` 呼吸层、3 组星点、顶层流星）预设也已通过 `ripple_probe` 应用并被接受；三个滑块支持写入与回读，星光 0% 已在 live 脚本上验证。预览是校准过的近似模拟，最终观感以键盘为准。
- **背面 ROG 眼（LED 570）**：在已验证的 ROG Strix G18 G815LW 上，Aura Creator 只暴露 G815LW 键盘（117 个 LED）、鼠标和 Wallpaper 三个设备；Armoury Crate 仍报 `SupportMatrixLED = 0`、`[NotebookMatrix] IsLEDMatrix = 0`（未暴露 AniMe 矩阵接口），`LedMatrix_LastScript.xml` 为空队列。但实测点亮确认 **LED 570**（G815LW 键盘 `<usage>` 里的 `<led key="570" />`）控制的正是背面 ROG 眼 logo：在 `ripple_probe` 中只点亮 570 时，背面 ROG 大眼睛亮起洋红。因此心跳节奏的 `Static0` 与极光主题的 `Breathing11` 等边缘跟随层都加入了 LED 570，让它跟随边缘灯同步变浅/呼吸；预览把 LED 570 画成原创风格的眼睛图标（不使用 ASUS/ROG 官方标志素材）。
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

3. **运行 `AuraRippleColor.exe`**，在 **按键特效** 里点选效果卡片，或切到 **主题预设** 选中 **心跳节奏** 或四套极光主题之一，按需调整颜色 / 滑块后点 **应用**。

   后续流程：
   - 窗口基于 profile 的基础脚本，合成按键特效脚本（length、freq、duration、波形节点、initColor），或按预设修改脚本（改色目标、浅色跟随图层、流动速度频率、星光/流星亮度）；
   - `scripts/apply_ripple.ps1`：Aura Creator 没打开会自动启动，最小化会自动还原并等界面加载完成，确认当前工程是 `ripple_probe`（若当前是 `love` 或其他工程会先切到 `ripple_probe`），然后点击“保存并应用”；
   - `inject_ripple.exe`：等 Aura Creator 重写完 `LocalState\UserScripts\ripple_probe.xml` 后，用生成的脚本覆盖并读回校验；
   - 键盘切换到新效果；**Aura Creator 自动最小化，Aura FX Lab 保持打开**并显示绿色“已应用到键盘 ✓”，可以立刻继续调整并再次应用。

   如果 Aura Creator 原本没打开，会自动启动并在应用后最小化。失败时窗口保持打开、弹出提示并还原之前的 `ripple_effect.xml`，当前已生效的灯效不受影响。下次打开窗口会从 live 的 `ripple_effect.xml` 自动识别效果/预设、颜色与滑块数值。

> 全新克隆后第一次运行可能会出现 `inject_ripple.exe not found, building it...`：apply 脚本会自动调用 `csc.exe` 从 `src/InjectRipple.cs` 编译注入器。

## 安全说明

- **绝不保存或修改 `love` 原工程**：`apply_ripple.ps1` 只有确认当前选中的是 `ripple_probe` 才会点“保存并应用”，否则直接报错退出。
- 仓库不包含任何 ASUS 二进制、DLL 或反汇编代码；只分发本工具自己的源码、文档、截图和 profile 数据。
- 只操作当前用户目录下的本地文件和你自己安装的 Aura Creator 界面；不需要管理员权限、不装服务/驱动、不联网。
- 同目录的 `inject_log.json` 是最近一次注入日志，成功时包含 `"ok": true`。

## 命令行

```powershell
# Aura FX Lab 窗口（点左下角 中文 / ENG 即可切换语言，选择保存到 ui_lang.txt；
# 默认使用已保存的选择，否则跟随 Windows 界面语言；AURARIPPLE_LANG=en 或 zh 可临时覆盖）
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
ui_lang.txt                 保存的界面语言选择 zh 或 en（gitignore）
inject_log.json             最近一次注入日志（gitignore）
build.ps1                   用系统自带 csc.exe 编译两个 exe
src/
  AuraRippleColor.cs        程序入口、颜色换算、色环控件
  MainForm.cs               Aura FX Lab 主窗口：预览、效果/预设卡片、改色图层按钮、取色器、应用流程
  Effects.cs                8 个效果目录、波形数学、节点生成、脚本合成、profile 加载
  Presets.cs                工程预设（preset.ini + script.xml）：图层、改色目标、速度/星光/流星滑块、预览采样
  ProjectGallery.cs         预设卡片画廊（图层颜色块、可改色标记）
  Preview.cs                设备布局加载 + 物理键帽动画预览控件（按键特效与预设）
  InjectRipple.cs           注入器源码（等写入 → 覆盖 → 校验）
  app.manifest              DPI 感知 + 通用控件
  app.ico                   彩色色环图标（自绘原创）
scripts/
  apply_ripple.ps1          启动/还原 Aura Creator、等界面就绪、选择 ripple_probe、应用
  uia_invoke.ps1            UIA 点击按钮（InvokePattern → LegacyIAccessible → 鼠标回退）
  set_color.ps1             十六进制/预设色 → HSL initColor，并调用 apply
  color-cli.cmd             set_color.ps1 的命令行包装
  package_release.ps1       编译两个 exe 并打包 site/download/Aura-FX-Lab.zip 与 .sha256
profiles/G815LW/
  profile.ini               profile 元数据（id、设备型号/csv、文件名）
  layout.csv                key,gx,gy,px,py,name[,role]（117 个 LED）：gx,gy 为灯效逻辑网格（算波纹距离），px,py 为物理坐标（画键帽）；可选 role=eye 标记背面 ROG 眼（LED 570）
  effect_base.xml           G815LW 的 CustomLinearWave 基础脚本（纯白涟漪、纯白）
  ripple_probe.project.xml  创建 ripple_probe 工程所用的 Aura Creator 工程文件
  presets/heartbeat/        心跳节奏预设：preset.ini（名称、改色目标、浅色跟随图层、亮度增量）+ script.xml（6 效果脚本）
  presets/{aurora,sakura,abyss,neon}/  四套极光主题预设（各 13 层；配色与滑块元数据在 preset.ini）
site/
  index.html                预览站首页（GitHub Pages）
  effects.html              8 个按键特效在线预览 + layout.json
  heartbeat.html            心跳节奏在线预览（两层独立取色）
  aurora.html               极光之息在线预览（4 主题 + 流动/星光/流星滑块）
  download/Aura-FX-Lab.zip  Windows 桌面版一键下载包及 .sha256（由 scripts/package_release.ps1 生成）
docs/
  EFFECTS.zh-CN.md          效果模型、全部参数、如何新增/微调效果
  HOW_IT_WORKS.zh-CN.md     波形、颜色、注入时序与预览原理
  PORTING.zh-CN.md          其他键盘的 profile 适配 / 其他 Aura Creator 版本
  screenshots/              Aura FX Lab 窗口截图（中/英）+ 心跳节奏预设截图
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
