# 更新日志

**简体中文** | [繁體中文](CHANGELOG.zh-TW.md) | [English](CHANGELOG.en.md)

本项目的版本号遵循 [Semantic Versioning](https://semver.org/lang/zh-CN/)，格式参考 [Keep a Changelog](https://keepachangelog.com/zh-CN/1.1.0/)。

## [Unreleased]

### 新增

- 文档提供简体中文、繁体中文与 English 三个版本：README、贡献指南、安全策略、更新日志、人工验收清单与 GitHub Issue/PR 模板。

### 计划中

- 文字搜索、书签/目录（未排期）
- 多显示器混合 DPI 适配

## [1.0.0] - 2026-12-01

首个开源版本。

### 新增

- 单文件便携发布：PDF 引擎（PDFium）以压缩资源内嵌，运行时释放，无需安装或额外 DLL。
- 连续滚动与单页/演示两种阅读模式；演示模式下窗口按页面宽高比自动调整。
- 打开文件时窗口自动贴合页面比例；拖拽缩放默认锁定比例。
- 首页：大号打开入口、带缩略图的最近打开列表（最多 6 条，可删除记录）、可选启动时自动打开上次文件。
- 无边框窗口、贴靠式顶部工具条、置顶、全屏、系统边框切换。
- 日间 / 暗黑 / 跟随系统三态主题，支持 `--dark` / `--light` 启动参数。
- 文字选择、复制、全选；旋转页面的高亮与命中测试。
- 全局方向键翻页与全局 `Ctrl+Q` 页面截图（可在菜单中分别开关）。
- 页面区域截图到剪贴板（不含顶部条、背景与滚动条）。
- 便携配置 `settings.ini`（exe 目录不可写时回落 `%APPDATA%\LiteReader`）。
- 单实例：重复启动会把文件转交给已运行的窗口。
- 构建、自检与开发探针脚本；GitHub Actions 持续集成与 tag 发布。

### 已知限制

- 仅支持 Windows 10 / 11 x64。
- 不含文字搜索、书签、批注、表单、打印、OCR。
- 全局快捷键在提权窗口前台时受 Windows UIPI 限制。
- 数千页的大文档首次打开需要预扫描页面尺寸，可能耗时 1–3 秒。

[Unreleased]: https://github.com/zalexk/LiteReader/compare/v1.0.0...HEAD
[1.0.0]: https://github.com/zalexk/LiteReader/releases/tag/v1.0.0
