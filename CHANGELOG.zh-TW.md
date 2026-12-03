# 更新日誌

[簡體中文](CHANGELOG.md) | **繁體中文** | [English](CHANGELOG.en.md)

本專案的版本號遵循 [Semantic Versioning](https://semver.org/)，格式參考 [Keep a Changelog](https://keepachangelog.com/zh-TW/1.1.0/)。

## [Unreleased]

## [1.2.0] - 2026-12-03

### 變更

- 頂端列按鈕順序調整為「置頂、最小化、最大化、關閉」；最大化按鈕只切換視窗狀態，全螢幕仍透過右鍵選單或 `F11` 進入。

### 修正

- 從最大化狀態進入全螢幕再退出後，視窗沒有恢復為最大化狀態的問題。

## [1.1.0] - 2026-12-03

### 新增

- 新增 GitHub Release 檢查更新：啟動時與執行期間自動檢查（預設開啟，可在「設定」關閉），發現新版本不打斷閱讀，關閉視窗時詢問是否開啟下載頁面；「檢查更新…」可手動檢查。
- 介面支援簡體中文、繁體中文與 English 三語切換：右鍵「設定 ▸ 語言」可選「跟隨系統 / 簡體中文 / 繁體中文 / English」，選單、首頁、關於、密碼框與引擎錯誤提示即時換語言；簡 / 繁 / 英分別使用微軟雅黑、微軟正黑、Segoe UI，缺字型時自動回落。
- 說明文件提供簡體中文、繁體中文與 English 三個版本：README、貢獻指南、安全策略、更新日誌、人工驗收清單與 GitHub Issue/PR 範本。
- README 補充安全軟體誤報提示與 Issues 回饋入口。

### 變更

- README 重新聚焦核心賣點：移除「無選單列」「首頁」等 UI 細節，把操作、快速鍵與設定說明移到 `docs/usage*`；補充「全域 `Ctrl+Q` 截圖，方便向 AI 提問」賣點。
- 內建 PDFium 不再解壓到 `%TEMP%`，優先使用 exe 旁的 `.cache` 與 `%LOCALAPPDATA%\LiteReader`，並移除 `SetDllDirectory` 呼叫。
- 連續捲動模式下調整視窗大小不再保持頁面比例；「鎖定視窗比例」「比例跟隨頁面」只在單頁簡報模式下生效（連續捲動時選單項目置灰）。
- 移除全域方向鍵翻頁與鍵盤鉤子：與其它程式的按鍵衝突、實際體驗不佳；視窗內的 ↑/↓ 翻頁維持不變，全域 `Ctrl+Q` 截圖仍可透過 `RegisterHotKey` 開關。

### 規劃中

- 文字搜尋、書籤/目錄（未排程）
- 多螢幕混合 DPI 適配

## [1.0.0] - 2026-12-01

首個開源版本。

### 新增

- 單一檔案可攜發行：PDF 引擎（PDFium）以壓縮資源內嵌，執行時釋放，無需安裝或額外 DLL。
- 連續捲動與單頁/簡報兩種閱讀模式；簡報模式下視窗依頁面寬高比自動調整。
- 開啟檔案時視窗自動貼合頁面比例；拖曳縮放預設鎖定比例。
- 首頁：大號開啟入口、帶縮圖的最近開啟清單（最多 6 筆，可刪除紀錄）、可選啟動時自動開啟上次檔案。
- 無邊框視窗、貼靠式頂端工具列、置頂、全螢幕、系統邊框切換。
- 日間 / 暗黑 / 跟隨系統三態主題，支援 `--dark` / `--light` 啟動參數。
- 文字選取、複製、全選；旋轉頁面的反白與命中測試。
- 全域方向鍵翻頁與全域 `Ctrl+Q` 頁面截圖（可在選單中分別開關）。
- 頁面區域截圖到剪貼簿（不含頂端列、背景與捲軸）。
- 可攜設定 `settings.ini`（exe 目錄不可寫時回退 `%APPDATA%\LiteReader`）。
- 單一實例：重複啟動會把檔案轉交給已執行的視窗。
- 建置、自檢與開發探針指令碼；GitHub Actions 持續整合與 tag 發行。

### 已知限制

- 僅支援 Windows 10 / 11 x64。
- 不含文字搜尋、書籤、註解、表單、列印、OCR。
- 全域快速鍵在提高權限的視窗前景時受 Windows UIPI 限制。
- 數千頁的大型文件首次開啟需要預掃頁面尺寸，可能耗時 1–3 秒。

[Unreleased]: https://github.com/zalexk/LiteReader/compare/v1.2.0...HEAD
[1.2.0]: https://github.com/zalexk/LiteReader/releases/tag/v1.2.0
[1.1.0]: https://github.com/zalexk/LiteReader/releases/tag/v1.1.0
[1.0.0]: https://github.com/zalexk/LiteReader/releases/tag/v1.0.0
