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
- **连续 + 演示两种模式**：连续滚动阅读，或像 PPT 一样一次一页、窗口自动贴合页面比例。
- **阅读记忆**：从「最近打开」再次打开文件时，自动回到上次关闭时的那一页（可在设置中关闭）。
- **全局截图提问**：开启全局快捷键后，任意程序在前台按 `Ctrl+Q`，把当前页面区域复制到剪贴板，直接粘贴到 AI 对话或笔记里提问。
- **检查更新**：启动时和运行期间自动检查 GitHub Release（可在右键菜单关闭），关闭窗口时若发现新版本会提示下载；也可手动执行「检查更新…」。

技术栈：C# 5（.NET Framework 4.8，Windows 自带，无需安装运行库）+ WinForms + GDI+ + PDFium（P/Invoke）。PDFium 以 deflate 资源内嵌在 exe 中，运行时释放到缓存目录。

## 下载

从 [Releases](https://github.com/zalexk/LiteReader/releases/latest) 下载最新的 `LiteReader.exe`，放到任意目录双击运行即可，没有安装程序。

- 系统要求：Windows 10 / 11 x64。ARM64 与 32 位系统未支持。
- 便携：配置写在 exe 同目录的 `settings.ini`；目录不可写时回落到 `%APPDATA%\LiteReader\`。
- 校验：每个 Release 附带 `SHA256SUMS.txt`。

```powershell
Get-FileHash .\LiteReader.exe -Algorithm SHA256
```

> exe 未做代码签名，首次运行可能出现 SmartScreen「Windows 已保护你的电脑」提示。可选择「更多信息 → 仍要运行」，或自行从源码构建。程序不收集数据、不写注册表；检查更新只会访问 GitHub Releases 页面。如果安全软件误报，请到 [Issues](https://github.com/zalexk/LiteReader/issues) 附上软件名称、版本与提示截图。

## 截图

连续阅读（浅色，页面贴边）/ 深色背景：

![continuous](docs/screenshots/continuous-light.png)
![dark](docs/screenshots/continuous-dark.png)

演示模式：4:3 页面自动变成 4:3 窗口、16:9 页面变成 16:9 窗口、竖版（旋转 90°）页面自动变竖窗口：

![4x3](docs/screenshots/presentation-4x3.png)
![16x9](docs/screenshots/presentation-16x9.png)
![rotated](docs/screenshots/presentation-rotated.png)

文字选择：

![selection](docs/screenshots/text-selection.png)

## 功能

- **阅读**：连续滚动 / 单页演示两种模式；适合宽度、适合页面、实际大小、以光标为中心缩放。
- **文字**：拖选高亮（拖到窗口上下边缘会自动滚动续选）、双击选词、`Ctrl+C` 复制；支持 0°/90°/180°/270° 旋转页面。
- **截图**：`Ctrl+Q` 截取当前页面区域到剪贴板，只含页面、不含顶部条/背景/滚动条；开启全局快捷键后，任意程序前台也能截，方便在学习或使用过程中粘贴到 AI 对话里提问。

## 快速开始

```text
LiteReader.exe                 直接启动
LiteReader.exe D:\book.pdf     打开指定文件
```

把 PDF 拖进窗口也可以。重复启动会把文件交给已在运行的窗口（单实例）。

从源码目录运行时：

```powershell
powershell -NoProfile -ExecutionPolicy Bypass -File scripts\run.ps1 samples\4x3-text.pdf
```

## 使用

打开 PDF 后，滚轮滚动或翻页，`Ctrl+滚轮` 缩放，拖动选择文字，`Ctrl+C` 复制，`Ctrl+Q` 截图。完整操作、快捷键、右键菜单与配置项见 [使用说明](docs/usage.md)。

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
  MainForm.Actions.cs     打开/缩放/模式/全屏/最大化/置顶/截图
  MainForm.Menu.cs        右键菜单
  MainForm.Home.cs        首页：打开入口 / 最近打开 / 缩略图 / 拖放提示
  MainForm.Theme.cs       主题应用与切换
  MainForm.Language.cs    界面语言切换（简 / 繁 / 英）
  Pdf\                    PDFium 声明、渲染线程、布局、旋转、瓦片缓存
  App\                    配置、界面文案（三语）、单实例、DPI、主题、资源 DLL、缩略图
  Input\GlobalKeys.cs     低级键盘钩子 + RegisterHotKey
  Ui\                     Toast / 密码框 / 关于对话框 / 菜单主题渲染器
assets\                   应用清单与图标
docs\                     使用说明、截图与人工验收清单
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

## 贡献

欢迎 Issue 和 PR。开始之前请读 [CONTRIBUTING.md](CONTRIBUTING.md)；安全漏洞请按 [SECURITY.md](SECURITY.md) 私密报告，不要公开提交。参与本项目即表示同意遵守 [CODE_OF_CONDUCT.md](CODE_OF_CONDUCT.md)。

## 许可证

[MIT](LICENSE) © 2026 LiteReader contributors。

非官方中文译本：[简体中文](docs/licenses/LICENSE.zh-CN.md) · [繁體中文](docs/licenses/LICENSE.zh-TW.md)。以 `LICENSE` 中的英文原文为准。

随程序分发的第三方二进制只有 PDFium（BSD-3-Clause），来源、版本与校验值见 [THIRD-PARTY-NOTICES.md](THIRD-PARTY-NOTICES.md)。
