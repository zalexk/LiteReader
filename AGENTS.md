# AGENTS.md

本文件面向在本仓库中工作的 AI 编码代理，也给人类贡献者当速查表。格式遵循 [agents.md](https://agents.md) 约定：把构建、测试、代码约束和提交规则放在一个稳定、可预测的位置。

在动手前请先读本文件与 [README.md](README.md)。如果本文件与代码不一致，以代码为准，并顺手修正本文件。

## 项目概览

LiteReader 是一个 Windows PDF 阅读器：无边框、可置顶、单文件、便携。

- **技术栈**：C# 5 + .NET Framework 4.8（Windows 自带）+ WinForms + GDI+ + PDFium（P/Invoke）。
- **发布形态**：一个 `LiteReader.exe`（约 3.7 MB）。PDFium 以 deflate 资源内嵌，运行时释放到缓存目录；不写注册表、不需要安装、不依赖 .NET SDK。
- **平台**：仅 Windows 10 / 11 x64。没有跨平台计划。
- **第三方依赖**：只有 PDFium（BSD-3-Clause），来源与校验值见 [THIRD-PARTY-NOTICES.md](THIRD-PARTY-NOTICES.md)。**不要**引入 NuGet 包或其他运行时依赖。

## 开发环境

- Windows 10 / 11 x64，PowerShell 5.1。
- `csc.exe` 来自 .NET Framework 4.8：`%WINDIR%\Microsoft.NET\Framework64\v4.0.30319\csc.exe`。不需要安装 .NET SDK 或 Visual Studio。
- PDFium 二进制位于 `vendor/pdfium.dll`（7,260,672 字节，SHA-256 `FB898A1F5ACE57805834F390407500BDB6EF93EFF326A252AD334A8AAE809D8E`）。缺失时构建会直接报错。
- 源码是 **UTF-8 无 BOM**；`scripts\build.ps1` 用 `/codepage:65001` 编译，不要给 `.cs` 文件加 BOM。

## 构建

```powershell
# 编译应用，输出 dist\LiteReader.exe（同时复制 THIRD-PARTY-NOTICES.md）
powershell -NoProfile -ExecutionPolicy Bypass -File scripts\build.ps1

# 清理后重建
powershell -NoProfile -ExecutionPolicy Bypass -File scripts\build.ps1 -Clean

# 输出到其他目录（dist 里的 exe 正在运行时用这个）
powershell -NoProfile -ExecutionPolicy Bypass -File scripts\build.ps1 -OutDir out\check
```

构建脚本会把 `vendor\pdfium.dll` 压缩成 `build\pdfium.dll.deflate`，然后编译 `src\**\*.cs`、嵌入清单/图标/PDFium 资源。新增 `.cs` 文件会被通配符自动纳入，不需要改工程文件（本项目没有 `.csproj`）。

## 测试

```powershell
# 先编译自检程序，输出到 out\tests\
powershell -NoProfile -ExecutionPolicy Bypass -File scripts\build-tests.ps1

# 引擎：页面尺寸 / 文字 / 坐标 / 瓦片渲染（无需交互桌面）
out\tests\EngineTests.exe samples\4x3-text.pdf

# 选区 + 窗口：命中测试 / 高亮 / 剪贴板 / 4 种旋转 / 比例菜单与缩放（需要交互桌面，会弹出窗口）
out\tests\UiSelTests.exe samples\4x3-text.pdf samples\rotated.pdf
```

- 两个程序都以 `0` 表示通过、非 `0` 表示失败，输出 `RESULT PASS` / `ALL PASS`。
- 改动渲染、坐标、旋转、文字选择、DPI 相关代码后，**必须**跑 `EngineTests`；改动选区/剪贴板/窗口行为后再加跑 `UiSelTests`。
- 新增测试：优先加到现有两个测试程序里（它们通过反射直接驱动 `MainForm` / `PdfEngine` 的私有成员），保持“无测试框架、直接编译成 exe”的风格。
- CI 在 `.github/workflows/ci.yml`（`windows-latest`）中执行构建、引擎测试和选区测试。本地能过不代表 CI 能过，提交前按同样顺序跑一遍。

## 开发探针与冒烟

```powershell
powershell -NoProfile -ExecutionPolicy Bypass -File scripts\build-tools.ps1   # 探针编译到 out\tools\
powershell -NoProfile -ExecutionPolicy Bypass -File scripts\smoke.ps1          # 引擎 + 选区 + 启动截图 + 内存
powershell -NoProfile -ExecutionPolicy Bypass -File scripts\run.ps1 samples\4x3-text.pdf
```

`out\tools\uiprobe.exe` 会启动应用、按动作脚本发键鼠消息并截图，例如：

```text
out\tools\uiprobe.exe dist\LiteReader.exe samples\4x3-text.pdf out\shot.png "M,wait:600,wheel:down,wait:700"
```

探针会删除 exe 同目录的 `settings.ini`（`LITEREADER_KEEP_SETTINGS=1` 可保留），不要直接拿用户的 `dist` 目录做实验。

## 代码约束（最容易踩的坑）

### 语言版本固定为 C# 5

编译器只能吃 C# 5。不要使用：

- 字符串插值 `$"{x}"`（用 `+` 拼接）
- `?.`、`?[`、`nameof`、表达式体成员（`=>`）、自动属性初始化器
- 元组、`out var`、模式匹配、局部函数、`using static`、文件范围命名空间
- `async` / `await`（项目用显式线程 + 消息泵，不要引入）

沿用现有风格：4 空格缩进、Allman 大括号、`internal` 优先、匿名方法写 `delegate { }`、注释与用户可见文案用中文。

### PowerShell 脚本必须保持 ASCII

`scripts\*.ps1` 只允许 ASCII 字符。Windows PowerShell 5.1 在没有 BOM 时按 ANSI 读取脚本，中文注释会导致解析失败。需要中文说明就写进 README/AGENTS.md。

### 单文件约束

发布物只有一个 exe。任何新增的原生 DLL 都必须走 `App\ResourceDll.cs` 的模式（嵌入 → 释放 → `LoadLibrary`），不能要求用户旁边放文件。不要把 `vendor\pdfium.dll` 复制进 `dist\` 当作发布方式。

### PDFium 线程规则

所有 `FPDF_*` 调用只能发生在 `PdfEngine` 的工作线程上。UI 线程通过 `Post`（异步投递）和 `Sync`（带超时的同步调用）访问引擎；`TileReady` 事件也在工作线程触发，`MainForm` 用 `BeginInvoke` 切回 UI 线程。新增 PDFium 调用时不要绕过这条边界。

### 其他约定

- 窗口尺寸、边距、字体等一律经 `App\DpiUtil.cs` 的 `Px()` 做 DPI 换算，不要写死物理像素。
- 配置集中在 `App\Settings.cs`（`settings.ini`，exe 同目录；不可写时回落 `%APPDATA%\LiteReader`）。新增开关要同时更新 `Settings`、菜单/快捷键、README 的配置表。
- 界面文案统一放在 `App\UiStrings.cs`（`UiString` 枚举 + 简 / 繁 / 英三语表），不要在 UI 代码里硬编码界面字面量；新增文案时三种语言一起补，占位符保持一致。语言由 `MainForm.Language.cs` 切换，切完要 `UiFont.Reset()`、重设 `Font`、`DisposeHomeFonts()` 并重绘。
- 渲染缓存有上限（`CacheLimitMb`，默认 192 MB）。改动瓦片缓存时注意 LRU 与释放。
- 单实例通过命名互斥量实现；测试可用环境变量 `LITEREADER_INSTANCE` 覆盖实例名，避免和正在运行的窗口冲突。
- `tests\*.cs` 通过反射读取 `MainForm` 的私有字段（`_layout`、`_selAnchorPage`、`_selAnchorChar`、`_selFocusPage`、`_selFocusChar`、`_selRects`、`_engine`）。重命名字段时同步改测试，或改用公开 API。
- 描述 PDF 文字时注意 PDFium 返回 UTF-16LE（`unsigned short*`），不要按单字节处理。

## 目录结构

```text
src\                      应用源码（C# 5，全部由通配符编译）
  Program.cs              入口：单实例、--dark/--light、异常处理
  MainForm.cs             窗口/绘制/布局/顶部条/滚动条/主题
  MainForm.Input.cs       命中测试、拖拽缩放、键鼠、选区、全局按键状态
  MainForm.Actions.cs     打开/缩放/模式/全屏/最大化/置顶/截图
  MainForm.Menu.cs        右键菜单
  MainForm.Update.cs      检查 GitHub Release、运行期定时检查、关闭时提示更新
  MainForm.Home.cs        首页：打开入口 / 最近打开 / 缩略图 / 拖放提示
  MainForm.Theme.cs       主题应用与切换
  MainForm.Language.cs    界面语言切换（简 / 繁 / 英）
  Pdf\Pdfium.cs           PDFium P/Invoke 声明
  Pdf\PdfEngine.cs        渲染线程、页面/文字缓存、瓦片渲染
  Pdf\PageLayout.cs       连续/单页布局与坐标换算
  Pdf\PageTransform.cs    页面旋转坐标变换
  Pdf\TileCache.cs        LRU 瓦片缓存
  App\Settings.cs         settings.ini 读写
  App\UiStrings.cs        界面文案表（简 / 繁 / 英）
  App\UiFont.cs           按语言选择界面字体
  App\ResourceDll.cs      内置 PDFium 释放与加载
  App\SingleInstance.cs   单实例 + WM_COPYDATA 传文件
  App\ThumbnailLoader.cs  首页缩略图异步渲染
  App\UpdateChecker.cs    GitHub Release 检查（跳转解析，不依赖 API）
  App\WindowFx.cs         Win11 圆角 + 深色标题栏
  App\SystemTheme.cs      读取系统深浅色设置
  App\DpiUtil.cs          DPI 缩放
  Input\GlobalKeys.cs     低级键盘钩子 + RegisterHotKey
  Ui\                    Toast / 密码框 / 关于对话框 / 更新提示框 / 菜单主题渲染器
assets\                   应用清单与图标
docs\                     使用说明、截图与人工验收清单
samples\                  测试用 PDF（由 tools\make_samples.py 生成）
scripts\                  构建、测试、运行、冒烟脚本（ASCII-only）
tests\                    引擎与选区自检源码
tools\                    探针与素材生成器
vendor\pdfium.dll         构建输入（不随源码分发副本）
dist\、build\、out\       生成物，已被 .gitignore 忽略
.github\                  CI、Release 工作流与 Issue/PR 模板
```

## 提交与 PR

- **推送必须人工批准**：任何 `git push`（分支或 tag，包括会触发 Release 的版本 tag）都必须先得到用户的明确同意；可以本地 `git commit`，但不得自动推送。一次批准只对当次推送有效。
- 主分支是 `main`。直接向 `main` 提交仅限维护者；其他改动走 PR。
- 提交信息建议用 Conventional Commits：`fix(selection): 修正旋转页高亮偏移`、`docs: 更新构建说明`。类型：`feat` / `fix` / `docs` / `refactor` / `perf` / `test` / `build` / `ci` / `chore`。
- PR 标题格式：`[模块] 摘要`，例如 `[渲染] 修复高 DPI 下瓦片缝隙`。
- 提交前自查：
  1. `scripts\build.ps1` 成功，产物仍是单文件；
  2. 相关测试通过（见上文）；
  3. 改了 UI 就附截图（放 `docs/screenshots/`，文件名小写连字符）；
  4. 改了用户可见行为就更新 README，改了对外行为/版本就更新 CHANGELOG；
  5. 新增第三方代码/二进制必须更新 `THIRD-PARTY-NOTICES.md` 并确认许可证兼容 MIT。
- 不要提交 `dist\`、`build\`、`out\`、`tests\*.exe`、`settings.ini` 或任何本机缓存。
- 版本号在 `src\AssemblyInfo.cs`（`AssemblyVersion` / `AssemblyFileVersion`）。发布由 tag 触发：推送 `v1.2.3` 形式的 tag 后，`.github/workflows/release.yml` 会构建并把 exe、许可证与校验值上传到 GitHub Release。

## 代理工作方式

1. 先读本文件、README 和相关源码，再给方案；改动尽量小而聚焦，不做无关重构。
2. 优先复用现有模式（`DpiUtil`、`Settings`、`ResourceDll`、`PdfEngine` 的线程模型），不要引入新框架。
3. 改完必须实际构建并跑相关测试，不要只做静态推断。
4. 遇到需要真机验证的交互（拖拽、钩子、剪贴板、多显示器 DPI），在回复里明确列出未验证项，不要声称已经验证。
5. 不修改 `vendor\pdfium.dll`，不提交二进制产物，不动用户的 `settings.ini`。
