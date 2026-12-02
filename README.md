# LiteReader

[![CI](https://github.com/zalexk/LiteReader/actions/workflows/ci.yml/badge.svg)](https://github.com/zalexk/LiteReader/actions/workflows/ci.yml)
[![Release](https://img.shields.io/github/v/release/zalexk/LiteReader?sort=semver)](https://github.com/zalexk/LiteReader/releases)
[![License: MIT](https://img.shields.io/badge/License-MIT-yellow.svg)](LICENSE)
![Platform](https://img.shields.io/badge/platform-Windows%2010%20%7C%2011%20x64-0078D4)

**简体中文** | [繁體中文](README.zh-TW.md) | [English](README.en.md)

轻量、便携、无边框、可置顶的 Windows PDF 阅读器。一个 exe，双击即用。

A lightweight, portable, borderless, always-on-top PDF reader for Windows 10/11 x64. Single executable, no installer, no runtime to install. Docs are in Chinese; issues and PRs in English are welcome.

- **单文件**：`LiteReader.exe` 约 3.5 MB，内置 PDF 引擎（PDFium），复制即用，不写注册表、不需要安装。
- **轻量**：打开普通文档常驻内存约 60–85 MB，首屏约 0.3–0.5 秒（175% DPI / 2560×1600 环境实测）。
- **无菜单栏**：没有标题栏和菜单栏，所有命令在右键菜单里；顶部只有一条鼠标靠近时才浮现的贴靠式工具条。
- **连续 + 演示两种模式**：连续滚动阅读，或像 PPT 一样一次一页、窗口自动切换成页面比例。
- **打开即贴合页面比例**：打开文件时窗口自动调成页面宽高比；拖拽缩放时默认锁定比例。
- **首页**：大号「打开 PDF」入口 + 带缩略图的最近打开列表；可选启动时自动打开上次的文件。
- **主题**：日间 / 暗黑 / 跟随系统，启动参数 `--dark` / `--light` 也可指定。
- **界面语言**：简体中文 / 繁體中文 / English，右键「设置 ▸ 语言」切换，默认跟随系统界面语言。

技术栈：C# 5（.NET Framework 4.8，Windows 自带，无需安装运行库）+ WinForms + GDI+ + PDFium（P/Invoke）。PDFium 以 deflate 资源内嵌在 exe 中，运行时释放到缓存目录。

## 下载

从 [Releases](https://github.com/zalexk/LiteReader/releases/latest) 下载最新的 `LiteReader.exe`，放到任意目录双击运行即可，没有安装程序。

- 系统要求：Windows 10 / 11 x64。ARM64 与 32 位系统未支持。
- 便携：配置写在 exe 同目录的 `settings.ini`；目录不可写时回落到 `%APPDATA%\LiteReader\`。
- 校验：每个 Release 附带 `SHA256SUMS.txt`。

```powershell
Get-FileHash .\LiteReader.exe -Algorithm SHA256
```

> exe 未做代码签名，首次运行可能出现 SmartScreen「Windows 已保护你的电脑」提示。可选择「更多信息 → 仍要运行」，或自行从源码构建。程序不收集数据、不写注册表；如果安全软件误报，请到 [Issues](https://github.com/zalexk/LiteReader/issues) 附上软件名称、版本与提示截图。

## 截图

连续阅读（浅色，页面贴边）/ 深色背景：

![continuous](docs/screenshots/continuous-light.png)
![dark](docs/screenshots/continuous-dark.png)

演示模式：4:3 页面自动变成 4:3 窗口、16:9 页面变成 16:9 窗口、竖版（旋转 90°）页面自动变竖窗口：

![4x3](docs/screenshots/presentation-4x3.png)
![16x9](docs/screenshots/presentation-16x9.png)
![rotated](docs/screenshots/presentation-rotated.png)

首页（日间 / 暗黑，带最近打开缩略图）：

![home light](docs/screenshots/home-light.png)
![home dark](docs/screenshots/home-dark.png)

文字选择与右键菜单：

![selection](docs/screenshots/text-selection.png)
![menu](docs/screenshots/context-menu.png)

## 功能

- **阅读**：连续滚动 / 单页演示两种模式；适合宽度、适合页面、实际大小、以光标为中心缩放。
- **窗口**：无边框、可置顶、全屏、拖拽边缘缩放、打开时按页面比例调整、拖拽缩放锁定比例。
- **文字**：拖选高亮、双击选词、`Ctrl+C` 复制；支持 0°/90°/180°/270° 旋转页面。
- **首页**：最近打开最多 6 条，后台生成缩略图，可单独删除记录。
- **全局快捷键**：`Ctrl+Q` 截图，任意程序在前台都能用（需在右键菜单开启）；窗口内 `↑`/`↓` 翻页。
- **截图**：只截当前显示的页面区域（不含顶部条/背景/滚动条），按物理像素写入剪贴板。
- **其他**：拖放打开、单实例转发文件、主题三态、配置自动保存。

## 快速开始

```text
LiteReader.exe                 直接启动（停在首页）
LiteReader.exe D:\book.pdf     打开指定文件
```

把 PDF 拖进窗口，或右键 →「打开…」也可以。重复启动会把文件交给已在运行的窗口（单实例）。

从源码目录运行时：

```powershell
powershell -NoProfile -ExecutionPolicy Bypass -File scripts\run.ps1 samples\4x3-text.pdf
```

## 使用

### 首页

启动后先看到首页，而不是自动打开上次的文件：

- 大号「打开 PDF」按钮（`Ctrl+O`），或把任意 PDF 拖进窗口；
- 「最近打开」最多 6 条，带首页缩略图（后台异步生成，不拖慢启动）；鼠标移到某一行右侧会浮现 `×`，点击即可从列表移除（只删记录，不删文件）；
- 窗口较矮时首页内容自动变为可滚动：用滚轮或右侧滚动条上下查看；窗口很窄时底部还会出现横向滚动条，不会再把标题和记录挤在一起；
- 想恢复「启动自动打开上次文件」：右键 →「设置 → 启动时自动打开上次的文件」。

### 鼠标

| 操作 | 效果 |
|------|------|
| 滚轮 | 连续模式：上下滚动；单页模式：翻页 |
| Shift + 滚轮 | 横向滚动 |
| Ctrl + 滚轮 | 以光标为中心缩放 |
| 左键拖动 | 选择文字（蓝色高亮） |
| 双击 | 选中一个词 |
| 右键 | 打开菜单 |
| 左键拖动 | 划线选中文字，松开后保持高亮（默认不写入剪贴板），按 `Ctrl+C` 复制；可在「设置 → 选中文字后自动复制」改为松手即复制 |
| 顶部细条拖动 | 移动窗口（无边框模式） |
| 窗口边缘拖动 | 调整大小 |
| 拖入文件 | 打开该 PDF |
| 首页：点「打开 PDF」 | 选择文件打开 |
| 首页：点历史条目 | 打开该文件 |
| 首页：点条目右侧 × | 从最近打开中移除该记录 |

顶部条只在鼠标靠近窗口顶部时出现，2.4 秒后自动隐藏；单页/演示模式下默认隐藏，鼠标移到顶部会重新浮现。条上有：文件名、页码、置顶图钉、全屏、最小化、关闭。

### 键盘

| 按键 | 效果 |
|------|------|
| ↑ / ↓ | 单页模式翻页；连续模式上下滚动 |
| ← / →、PageUp / PageDown | 同上 |
| 空格 / Shift+空格 | 下一页 / 上一页 |
| Home / End | 第一页 / 最后一页 |
| M | 切换连续模式 / 单页（演示）模式 |
| F11 | 全屏 |
| Esc | 退出全屏 |
| Ctrl+O | 打开文件 |
| Ctrl+W | 关闭当前文档 |
| Ctrl+Q | 截图（页面显示区域 → 剪贴板） |
| Ctrl+C | 复制选中的文字 |
| Ctrl+A | 全选当前页文字 |
| Ctrl+0 | 实际大小（100%） |
| Ctrl+加号 / Ctrl+减号 | 放大 / 缩小 |

### 全局快捷键

需先在右键菜单 →「全局快捷键」中打开 `Ctrl+Q` 开关。

| 快捷键 | 行为 |
|--------|------|
| Ctrl+Q | 任意窗口在前台时，截取 LiteReader 当前显示的页面区域到剪贴板。若被其他程序占用，会提示「Ctrl+Q 已被其他程序占用」，此时仅窗口内有效 |

限制：当**以管理员权限运行的窗口**在前台时，Windows 会阻止普通权限程序注册全局热键（UIPI），全局快捷键会失效——这是系统限制。

### 演示模式（按页翻阅）

按 `M` 或右键 →「单页 / 演示」。窗口会在保持高度的前提下，把宽度改成当前页的宽高比：

- 4:3 的 PDF → 窗口 4:3，页面正好铺满，没有黑边；
- 16:9 的 PDF → 窗口 16:9；
- A4 竖版 → 高瘦窗口。

打开文件时会自动把窗口调成页面比例（按首页宽高比）；窗口已经缩到最小尺寸时也会等比放大，不会为了凑最小宽度把比例拉坏、在页面两侧留下黑边。拖拽边缘缩放时，若「锁定窗口比例」开启（默认），窗口会保持该比例，关掉后可自由缩放。翻页时如果页面比例变了，窗口会再次调整。最大化/全屏时不调整窗口尺寸。`Esc`/`F11` 退出全屏；再按 `M` 回到连续滚动——窗口大小保持不变，不会再跳一下。

### 页面截图

`Ctrl+Q`（或右键 →「截图」）把**当前显示的页面区域**按物理像素复制到剪贴板：不含顶部条、背景、滚动条，也不含滚动时露出的页面间隙。粘贴到画图 / 微信 / Word 即可。成功后右下角会提示截图尺寸。

### 右键菜单

```text
打开…                  Ctrl+O
最近打开 ▸（最多 8 项）
关闭文档               Ctrl+W
────────────────────
连续滚动               （勾选；点已启用项 = 切到单页）
单页 / 演示            （勾选；点已启用项 = 切到连续）
────────────────────
缩放 ▸  适合宽度 / 适合页面 / 实际大小 / 放大 / 缩小
窗口 ▸  置顶 / 无边框 / 比例跟随页面 / 锁定窗口比例 / 全屏 / 最小化 / 关闭窗口
全局快捷键 ▸  Ctrl+Q 截图
设置 ▸  语言（跟随系统 / 简体中文 / 繁體中文 / English）/ 主题（日间 / 暗黑 / 跟随系统）/ 启动时自动打开上次的文件
────────────────────
复制选区               Ctrl+C
截图（页面区域）       Ctrl+Q
────────────────────
关于 / 退出
```

## 配置

便携模式：配置写在 **exe 同目录**的 `settings.ini`；若目录只读，则回退到 `%APPDATA%\LiteReader\settings.ini`。所有开关自动保存，退出时写盘。

| 键 | 默认 | 说明 |
|----|------|------|
| X / Y / Width / Height / Maximized | 自动 | 窗口位置与大小 |
| TopMost | 0 | 窗口置顶 |
| Borderless | 1 | 无边框（0 = 系统边框，可拖动标题栏/系统缩放） |
| Theme | auto | 主题：auto = 跟随系统，light = 日间，dark = 暗黑 |
| Language | auto | 界面语言：auto = 跟随系统，zh-cn = 简体中文，zh-tw = 繁体中文，en = English |
| SinglePageMode | 0 | 启动时进入单页/演示模式 |
| ZoomMode | 0 | 0=适合宽度，1=适合页面，2=自定义 |
| CustomZoom | 1.0 | 自定义缩放（1.0 = 100%，相对 96 DPI） |
| FollowPageAspect | 1 | 演示模式自动按页面比例调整窗口 |
| LockAspect | 1 | 锁定窗口比例：拖拽缩放时保持页面宽高比（0 = 自由缩放） |
| GlobalScreenshot | 0 | 全局 Ctrl+Q 截图 |
| AutoCopySelection | 0 | 选中文字后自动复制；0 = 只高亮，按 Ctrl+C 才复制 |
| OpenLastOnStart | 0 | 启动时自动打开上次的文件（0 = 停在首页） |
| CacheLimitMb | 192 | 渲染缓存上限（MB），影响内存占用 |
| LastFile | — | 上次打开的文件 |
| Recent0 … Recent7 | — | 最近打开列表 |

## 从源码构建

不需要 .NET SDK 或 Visual Studio。依赖都已随 Windows 提供：

- Windows 10 / 11 x64
- .NET Framework 4.8 的 `csc.exe`（`C:\Windows\Microsoft.NET\Framework64\v4.0.30319\csc.exe`，**只支持 C# 5**，源码按 C# 5 编写）
- `vendor\pdfium.dll`：64 位 PDFium（BSD-3-Clause），来源与校验值见 [THIRD-PARTY-NOTICES.md](THIRD-PARTY-NOTICES.md)

```powershell
# 编译，输出 dist\LiteReader.exe（同时复制 THIRD-PARTY-NOTICES.md）
powershell -NoProfile -ExecutionPolicy Bypass -File scripts\build.ps1

# 清理后重建
powershell -NoProfile -ExecutionPolicy Bypass -File scripts\build.ps1 -Clean

# 输出到其他目录（dist 里的 exe 正在运行时用这个）
powershell -NoProfile -ExecutionPolicy Bypass -File scripts\build.ps1 -OutDir out\check
```

脚本会：把 `vendor\pdfium.dll` 压成 `build\pdfium.dll.deflate` → 用 `csc` 编译 `src\**\*.cs` → 嵌入清单/图标/PDFium 资源 → 输出单文件 exe。新增 `.cs` 文件会被通配符自动纳入，本项目没有 `.csproj`。

`scripts\*.ps1` 故意只用 ASCII 字符：Windows PowerShell 5.1 在无 BOM 时按 ANSI 读取脚本，中文会破坏解析。

图标可以重新生成：

```powershell
powershell -NoProfile -ExecutionPolicy Bypass -File scripts\build-tools.ps1
out\tools\make_icon.exe assets\app.ico
```

## 测试

测试不依赖测试框架，直接编译成 exe，以退出码表示结果（`0` = 通过）。

```powershell
# 编译自检程序到 out\tests\
powershell -NoProfile -ExecutionPolicy Bypass -File scripts\build-tests.ps1

# 引擎：页面尺寸 / 文字 / 坐标 / 瓦片渲染（无需交互桌面）
out\tests\EngineTests.exe samples\4x3-text.pdf

# 选区：命中测试 / 高亮 / 剪贴板 / 4 种旋转（会弹出窗口）
out\tests\UiSelTests.exe samples\4x3-text.pdf samples\rotated.pdf
```

冒烟测试会依次跑引擎、选区、启动应用并截图、检查内存：

```powershell
powershell -NoProfile -ExecutionPolicy Bypass -File scripts\build-tools.ps1
powershell -NoProfile -ExecutionPolicy Bypass -File scripts\smoke.ps1
```

UI 自动化探针 `out\tools\uiprobe.exe` 可以启动 exe、按动作脚本发键鼠消息并截图：

```text
out\tools\uiprobe.exe dist\LiteReader.exe samples\4x3-text.pdf out\shot.png "M,wait:600,wheel:down,wait:700"
```

探针会删除 exe 同目录的 `settings.ini`，保证每次从默认状态启动；验证 `dist\LiteReader.exe` 时建议先复制到临时目录，或备份配置。

改渲染、坐标、旋转、DPI 相关代码必须跑 `EngineTests`；改选区/剪贴板/窗口行为再跑 `UiSelTests`。真机人工验收项见 [docs/manual-testing.md](docs/manual-testing.md)。

## 持续集成与发布

- [`.github/workflows/ci.yml`](.github/workflows/ci.yml)：在 `windows-latest` 上构建、跑两个自检，并上传 exe 构建产物。
- [`.github/workflows/release.yml`](.github/workflows/release.yml)：推送 `v*` 标签后构建、跑引擎测试、生成 SHA-256 校验文件，并把 exe/校验值/许可证上传到 GitHub Release。

发布前先把 `src\AssemblyInfo.cs` 的 `AssemblyVersion` 改成与标签一致（例如 `1.2.3.0` 对应 `v1.2.3`），否则 Release 工作流会失败。版本策略与提交规范见 [CONTRIBUTING.md](CONTRIBUTING.md)。

## 项目结构

```text
src\                      应用源码（C# 5，通配符编译）
  Program.cs              入口：单实例、--dark/--light、异常处理
  MainForm.cs             窗口/绘制/布局/顶部条/滚动条/主题
  MainForm.Input.cs       命中测试、拖拽缩放、键鼠、选区、全局按键状态
  MainForm.Actions.cs     打开/缩放/模式/全屏/置顶/截图
  MainForm.Menu.cs        右键菜单
  MainForm.Home.cs        首页：打开入口 / 最近打开 / 缩略图 / 拖放提示
  MainForm.Theme.cs       主题应用与切换
  MainForm.Language.cs    界面语言切换（简 / 繁 / 英）
  Pdf\                    PDFium 声明、渲染线程、布局、旋转、瓦片缓存
  App\                    配置、界面文案（三语）、单实例、DPI、主题、资源 DLL、缩略图
  Input\GlobalKeys.cs     低级键盘钩子 + RegisterHotKey
  Ui\                     Toast / 密码框 / 关于对话框 / 菜单主题渲染器
assets\                   应用清单与图标
docs\                     截图与人工验收清单
samples\                  测试用 PDF（由 tools\make_samples.py 生成）
scripts\                  构建、测试、运行、冒烟脚本（ASCII-only）
tests\                    引擎与选区自检源码
tools\                    探针、截图与素材生成器
vendor\pdfium.dll         构建输入（内嵌进 exe，不单独分发）
dist\、build\、out\       生成物（已 gitignore）
.github\                  CI、Release、Dependabot、Issue/PR 模板
```

## 已知限制

- 单实例：同一时间只运行一个窗口（重复启动会转发文件）。
- 不含文字搜索、书签/目录、批注、表单填写、打印、OCR——这些不在当前范围。
- 打开几千页的超大 PDF 时，首次打开需要预扫描页面尺寸，可能耗时 1–3 秒。
- 窗口按**系统 DPI** 缩放；多显示器混合 DPI 未实测。
- 全局快捷键在提权窗口前台时失效（Windows UIPI 限制）。
- 首页缩略图只在第一次打开某个文件时渲染（约几十毫秒/个），之后直接用缓存；同一文件路径改动后需重新打开才刷新缩略图。

## 贡献

欢迎 Issue 和 PR。开始之前请读 [CONTRIBUTING.md](CONTRIBUTING.md)；安全漏洞请按 [SECURITY.md](SECURITY.md) 私密报告，不要公开提交。参与本项目即表示同意遵守 [CODE_OF_CONDUCT.md](CODE_OF_CONDUCT.md)。

## 许可证

[MIT](LICENSE) © 2026 LiteReader contributors。

非官方中文译本：[简体中文](docs/licenses/LICENSE.zh-CN.md) · [繁體中文](docs/licenses/LICENSE.zh-TW.md)。以 `LICENSE` 中的英文原文为准。

随程序分发的第三方二进制只有 PDFium（BSD-3-Clause），来源、版本与校验值见 [THIRD-PARTY-NOTICES.md](THIRD-PARTY-NOTICES.md)。
