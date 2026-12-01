# 贡献指南

**简体中文** | [繁體中文](CONTRIBUTING.zh-TW.md) | [English](CONTRIBUTING.en.md)

感谢你愿意改进 LiteReader。这个项目刻意保持小而直接：一个 exe、零安装、零运行时依赖。提交改动前，请先读 [AGENTS.md](AGENTS.md)（构建、测试与代码约束的完整说明）。

## 适合贡献的方向

- 修 Bug：渲染、滚动、选区、DPI、窗口行为、快捷键。
- 兼容性：不同 PDF 特性（加密、旋转、异常页面框）、Win10/Win11、多显示器 DPI。
- 性能与内存：首屏时间、滚动流畅度、缓存策略。
- 文档与测试：复现步骤、截图、补充自检用例。

不在范围内（除非先开 Issue 讨论）：文字搜索、书签/目录、批注、表单、打印、OCR、跨平台。

## 环境

- Windows 10 / 11 x64
- PowerShell 5.1（系统自带）
- .NET Framework 4.8 的 `csc.exe`（系统自带，**不需要** .NET SDK 或 Visual Studio）
- 仓库自带的 `vendor/pdfium.dll`

## 构建与测试

```powershell
powershell -NoProfile -ExecutionPolicy Bypass -File scripts\build.ps1
powershell -NoProfile -ExecutionPolicy Bypass -File scripts\build-tests.ps1
out\tests\EngineTests.exe samples\4x3-text.pdf
out\tests\UiSelTests.exe samples\4x3-text.pdf samples\rotated.pdf
```

改动 UI 时建议再跑一次冒烟：

```powershell
powershell -NoProfile -ExecutionPolicy Bypass -File scripts\build-tools.ps1
powershell -NoProfile -ExecutionPolicy Bypass -File scripts\smoke.ps1
```

如果 `dist\LiteReader.exe` 正在运行，构建会因文件被占用失败。先关闭窗口，或用 `-OutDir out\check` 输出到别处。

## 代码风格

- C# 5：不能用字符串插值、`?.`、`nameof`、表达式体成员、元组、模式匹配等新语法。
- 4 空格缩进，Allman 大括号，沿用周围代码的写法。
- 注释和用户可见文案用中文；标识符用英文。
- `scripts\*.ps1` 必须保持纯 ASCII（PowerShell 5.1 无 BOM 时按 ANSI 读取）。
- 不引入 NuGet 包、WPF、.NET SDK 或新的运行时依赖；需要原生库时走内嵌资源 + 运行时释放的模式。
- 新增用户可见开关时，同时更新 `Settings`、菜单/快捷键和 README 的配置表。

## 提交信息与 PR

- 提交信息建议使用 [Conventional Commits](https://www.conventionalcommits.org/zh-hans/)：`fix(selection): 修正旋转页高亮偏移`。
- PR 标题：`[模块] 摘要`，例如 `[渲染] 修复高 DPI 下瓦片缝隙`。
- 一个 PR 只做一件事；避免夹带格式化或无关重构。
- PR 描述里写清：问题、复现步骤、改动点、验证方式。UI 改动请附前后截图。
- 提交前确认：
  - [ ] `scripts\build.ps1` 成功，产物仍是单文件；
  - [ ] `EngineTests`（以及相关时的 `UiSelTests`）通过；
  - [ ] 没有提交 `dist\`、`build\`、`out\`、`*.exe`、`settings.ini`；
  - [ ] 用户可见行为变化已更新 README / CHANGELOG；
  - [ ] 新增第三方代码或二进制已写入 `THIRD-PARTY-NOTICES.md`，且许可证与 MIT 兼容。

## CI 与发布

- 每个 PR / push 到 `main` 都会运行 [`.github/workflows/ci.yml`](.github/workflows/ci.yml)：构建、引擎测试、选区测试。
- 发布由 tag 触发：维护者把 `src/AssemblyInfo.cs` 的版本改成目标版本并提交，然后推送 `v1.2.3` 形式的 tag。`release.yml` 会构建 exe，生成 `SHA256SUMS.txt`，连同 `LICENSE`、`THIRD-PARTY-NOTICES.md` 一起上传到 GitHub Release。
- 普通贡献者不需要手动打 tag 或上传产物。

## 许可证

提交即表示你同意以 [MIT License](LICENSE) 授权你的贡献。第三方素材必须兼容 MIT，并在 `THIRD-PARTY-NOTICES.md` 中记录来源、版本和许可证。
