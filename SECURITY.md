# 安全策略

**简体中文** | [繁體中文](SECURITY.zh-TW.md) | [English](SECURITY.en.md)

## 支持的版本

只有[最新 Release](https://github.com/zalexk/LiteReader/releases/latest) 中的版本会收到安全修复。请先确认问题能在最新版复现；旧版本的问题通常只会在新版本中修复。

## 报告漏洞

**请不要公开提交 Issue。** 请使用 GitHub 的私密报告渠道：

1. 打开仓库的 **Security** 标签页；
2. 点击 **Report a vulnerability**（GitHub Security Advisories）；
3. 描述问题、影响版本、复现步骤，以及（如果可能）最小复现 PDF。

如果无法使用该渠道，请通过 GitHub 私信维护者，并注明 `LiteReader security`。

我们会在收到报告后尽快确认，并在修复发布后致谢（如果你愿意）。这是一个由志愿者维护的项目，无法承诺固定的响应时限。

## 范围

LiteReader 会解析不可信的 PDF 文件，并通过 P/Invoke 调用 PDFium。以下问题属于安全范围：

- 恶意 PDF 导致的崩溃、越界读写、任意代码执行或拒绝服务；
- 解析路径、缓存目录、临时文件处理中的路径穿越或权限问题；
- 单实例通信（`WM_COPYDATA`）中的输入校验问题；
- 更新/发布产物被篡改的风险（校验值、构建流程）。

以下通常不属于安全漏洞：

- 需要本机管理员权限或物理接触才能利用的问题；
- 全局快捷键在提权窗口前台失效（Windows UIPI 的设计限制）；
- 仅影响外观、不涉及内存安全的渲染差异；
- PDFium 上游的已知问题（请同时报告给 [PDFium](https://pdfium.googlesource.com/pdfium/)；我们会在版本更新时跟进）。

## 构建与发布完整性

- 发布产物由 GitHub Actions 在 `windows-latest` 上从本仓库源码构建。
- 每个 Release 附带 `SHA256SUMS.txt`，下载后可用 `Get-FileHash .\LiteReader.exe -Algorithm SHA256` 校验。
- 项目不自动更新、不联网下载组件；PDFium 在构建时嵌入 exe。

## 第三方组件

PDFium 的版本、SHA-256 与许可证见 [THIRD-PARTY-NOTICES.md](THIRD-PARTY-NOTICES.md)。升级 PDFium 时请同步更新该文件。
