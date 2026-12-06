# LiteReader

[![CI](https://github.com/zalexk/LiteReader/actions/workflows/ci.yml/badge.svg)](https://github.com/zalexk/LiteReader/actions/workflows/ci.yml)
[![Release](https://img.shields.io/github/v/release/zalexk/LiteReader?sort=semver)](https://github.com/zalexk/LiteReader/releases)
[![License: MIT](https://img.shields.io/badge/License-MIT-yellow.svg)](LICENSE)
![Platform](https://img.shields.io/badge/platform-Windows%2010%20%7C%2011%20x64-0078D4)

[簡體中文](README.md) | **繁體中文** | [English](README.en.md)

輕量、可攜、無邊框、可置頂的 Windows PDF 閱讀器。一個 exe，雙擊即用。

- **單一檔案**：`LiteReader.exe` 約 3.5 MB，內建 PDF 引擎（PDFium），複製即可用，不寫登錄檔、不需要安裝。
- **輕量**：開啟一般文件常駐記憶體約 60–85 MB，首次顯示約 0.3–0.5 秒（175% DPI / 2560×1600 環境實測）。
- **連續 + 簡報兩種模式**：連續捲動閱讀，或像 PPT 一樣一次一頁、視窗自動貼合頁面比例。
- **閱讀記憶**：從「最近開啟」再次開啟檔案時，自動回到上次關閉時所在的那一頁（可在設定中關閉）。
- **全域截圖提問**：開啟全域快速鍵後，任何程式在前景按 `Ctrl+Q`，把目前頁面區域複製到剪貼簿，直接貼到 AI 對話或筆記裡提問。
- **檢查更新**：啟動時與執行期間自動檢查 GitHub Release（可在右鍵選單關閉），關閉視窗時若發現新版本會提示下載；也可手動執行「檢查更新…」。

技術架構：C# 5（.NET Framework 4.8，Windows 內建，無需安裝執行階段）+ WinForms + GDI+ + PDFium（P/Invoke）。PDFium 以 deflate 資源內嵌在 exe 中，執行時釋放到快取目錄。

## 下載

從 [Releases](https://github.com/zalexk/LiteReader/releases/latest) 下載最新的 `LiteReader.exe`，放到任意目錄雙擊執行即可，沒有安裝程式。

- 系統需求：Windows 10 / 11 x64。ARM64 與 32 位元系統尚未支援。
- 可攜：設定寫在 exe 同目錄的 `settings.ini`；目錄不可寫時回退到 `%APPDATA%\LiteReader\`。
- 校驗：每個 Release 附帶 `SHA256SUMS.txt`。

```powershell
Get-FileHash .\LiteReader.exe -Algorithm SHA256
```

> exe 未做程式碼簽章，首次執行可能出現 SmartScreen「Windows 已保護你的電腦」提示。可選擇「更多資訊 → 仍要執行」，或自行從原始碼建置。程式不收集資料、不寫入登錄檔；檢查更新只會存取 GitHub Releases 頁面。如果安全軟體誤報，請到 [Issues](https://github.com/zalexk/LiteReader/issues) 附上軟體名稱、版本與提示截圖。

## 截圖

連續閱讀（淺色，頁面貼邊）/ 深色背景：

![continuous](docs/screenshots/continuous-light.png)
![dark](docs/screenshots/continuous-dark.png)

簡報模式：4:3 頁面自動變成 4:3 視窗、16:9 頁面變成 16:9 視窗、直向（旋轉 90°）頁面自動變直向視窗：

![4x3](docs/screenshots/presentation-4x3.png)
![16x9](docs/screenshots/presentation-16x9.png)
![rotated](docs/screenshots/presentation-rotated.png)

文字選取：

![selection](docs/screenshots/text-selection.png)

## 功能

- **閱讀**：連續捲動 / 單頁簡報兩種模式；適合寬度、適合頁面、實際大小、以游標為中心縮放。
- **文字**：拖曳選取反白（拖到視窗上下邊緣會自動捲動續選）、雙擊選字、`Ctrl+C` 複製；支援 0°/90°/180°/270° 旋轉頁面。
- **截圖**：`Ctrl+Q` 截取目前頁面區域到剪貼簿，只含頁面、不含頂端列/背景/捲軸；開啟全域快速鍵後，任何程式在前景也能截，方便在學習或使用過程中貼到 AI 對話裡提問。

## 快速開始

```text
LiteReader.exe                 直接啟動
LiteReader.exe D:\book.pdf     開啟指定檔案
```

把 PDF 拖進視窗也可以。重複啟動會把檔案交給已在執行的視窗（單一實例）。

從原始碼目錄執行：

```powershell
powershell -NoProfile -ExecutionPolicy Bypass -File scripts\run.ps1 samples\4x3-text.pdf
```

## 使用

開啟 PDF 後，滾輪捲動或翻頁，`Ctrl+滾輪` 縮放，拖曳選取文字，`Ctrl+C` 複製，`Ctrl+Q` 截圖。完整操作、快速鍵、右鍵選單與設定項見 [使用說明](docs/usage.zh-TW.md)。

## 從原始碼建置

不需要 .NET SDK 或 Visual Studio。相依元件都已隨 Windows 提供：

- Windows 10 / 11 x64
- .NET Framework 4.8 的 `csc.exe`（`C:\Windows\Microsoft.NET\Framework64\v4.0.30319\csc.exe`，**只支援 C# 5**，原始碼依 C# 5 撰寫）
- `vendor\pdfium.dll`：64 位元 PDFium（BSD-3-Clause），來源與校驗值見 [THIRD-PARTY-NOTICES.zh-TW.md](THIRD-PARTY-NOTICES.zh-TW.md)

```powershell
# 編譯，輸出 dist\LiteReader.exe（同時複製 THIRD-PARTY-NOTICES.md）
powershell -NoProfile -ExecutionPolicy Bypass -File scripts\build.ps1

# 清理後重建
powershell -NoProfile -ExecutionPolicy Bypass -File scripts\build.ps1 -Clean

# 輸出到其他目錄（dist 裡的 exe 正在執行時用這個）
powershell -NoProfile -ExecutionPolicy Bypass -File scripts\build.ps1 -OutDir out\check
```

指令碼會：把 `vendor\pdfium.dll` 壓成 `build\pdfium.dll.deflate` → 用 `csc` 編譯 `src\**\*.cs` → 嵌入資訊清單/圖示/PDFium 資源 → 輸出單一檔案 exe。新增 `.cs` 檔案會被萬用字元自動納入，本專案沒有 `.csproj`。

`scripts\*.ps1` 故意只用 ASCII 字元：Windows PowerShell 5.1 在無 BOM 時依 ANSI 讀取指令碼，中文會破壞解析。

圖示可以重新產生：

```powershell
powershell -NoProfile -ExecutionPolicy Bypass -File scripts\build-tools.ps1
out\tools\make_icon.exe assets\app.ico
```

## 測試

測試不依賴測試框架，直接編譯成 exe，以結束代碼表示結果（`0` = 通過）。

```powershell
# 編譯自檢程式到 out\tests\
powershell -NoProfile -ExecutionPolicy Bypass -File scripts\build-tests.ps1

# 引擎：頁面尺寸 / 文字 / 座標 / 圖磚渲染（無需互動桌面）
out\tests\EngineTests.exe samples\4x3-text.pdf

# 選取：命中測試 / 反白 / 剪貼簿 / 4 種旋轉（會彈出視窗）
out\tests\UiSelTests.exe samples\4x3-text.pdf samples\rotated.pdf
```

冒煙測試會依序執行引擎、選取、啟動應用程式並截圖、檢查記憶體：

```powershell
powershell -NoProfile -ExecutionPolicy Bypass -File scripts\build-tools.ps1
powershell -NoProfile -ExecutionPolicy Bypass -File scripts\smoke.ps1
```

UI 自動化探針 `out\tools\uiprobe.exe` 可以啟動 exe、依動作指令碼送出鍵鼠訊息並截圖：

```text
out\tools\uiprobe.exe dist\LiteReader.exe samples\4x3-text.pdf out\shot.png "M,wait:600,wheel:down,wait:700"
```

探針會刪除 exe 同目錄的 `settings.ini`，保證每次從預設狀態啟動；驗證 `dist\LiteReader.exe` 時建議先複製到暫存目錄，或備份設定。

改渲染、座標、旋轉、DPI 相關程式碼必須執行 `EngineTests`；改選取/剪貼簿/視窗行為再執行 `UiSelTests`。真機人工驗收項目見 [docs/manual-testing.zh-TW.md](docs/manual-testing.zh-TW.md)。

## 持續整合與發行

- [`.github/workflows/ci.yml`](.github/workflows/ci.yml)：在 `windows-latest` 上建置、執行兩個自檢，並上傳 exe 建置產物。
- [`.github/workflows/release.yml`](.github/workflows/release.yml)：推送 `v*` 標籤後建置、執行引擎測試、產生 SHA-256 校驗檔，並把 exe/校驗值/授權條款上傳到 GitHub Release。

發行前先把 `src\AssemblyInfo.cs` 的 `AssemblyVersion` 改成與標籤一致（例如 `1.2.3.0` 對應 `v1.2.3`），否則 Release 工作流程會失敗。版本策略與提交規範見 [CONTRIBUTING.zh-TW.md](CONTRIBUTING.zh-TW.md)。

## 專案結構

```text
src\                      應用程式原始碼（C# 5，萬用字元編譯）
  Program.cs              入口：單一實例、--dark/--light、例外處理
  MainForm.cs             視窗/繪製/版面/頂端列/捲軸/主題
  MainForm.Input.cs       命中測試、拖曳縮放、鍵鼠、選取、全域按鍵狀態
  MainForm.Actions.cs     開啟/縮放/模式/全螢幕/最大化/置頂/截圖
  MainForm.Menu.cs        右鍵選單
  MainForm.Home.cs        首頁：開啟入口 / 最近開啟 / 縮圖 / 拖放提示
  MainForm.Theme.cs       主題套用與切換
  MainForm.Language.cs    介面語言切換（簡 / 繁 / 英）
  Pdf\                    PDFium 宣告、渲染執行緒、版面、旋轉、圖磚快取
  App\                    設定、介面文案（三語）、單一實例、DPI、主題、資源 DLL、縮圖
  Input\GlobalKeys.cs     低階鍵盤鉤子 + RegisterHotKey
  Ui\                     Toast / 密碼框 / 關於對話框 / 選單主題渲染器
assets\                   應用程式資訊清單與圖示
docs\                     使用說明、截圖與人工驗收清單
samples\                  測試用 PDF（由 tools\make_samples.py 產生）
scripts\                  建置、測試、執行、冒煙指令碼（ASCII-only）
tests\                    引擎與選取自檢原始碼
tools\                    探針、截圖與素材產生器
vendor\pdfium.dll         建置輸入（內嵌進 exe，不單獨散佈）
dist\、build\、out\       產生物（已 gitignore）
.github\                  CI、Release、Dependabot、Issue/PR 範本
```

## 已知限制

- 單一實例：同一時間只執行一個視窗（重複啟動會轉送檔案）。
- 不含文字搜尋、書籤/目錄、註解、表單填寫、列印、OCR——這些不在目前範圍。
- 開啟數千頁的超大 PDF 時，首次開啟需要預掃頁面尺寸，可能耗時 1–3 秒。
- 視窗依**系統 DPI** 縮放；多螢幕混合 DPI 未實測。
- 全域快速鍵在提高權限的視窗前景時失效（Windows UIPI 限制）。

## 貢獻

歡迎 Issue 和 PR。開始之前請讀 [CONTRIBUTING.zh-TW.md](CONTRIBUTING.zh-TW.md)；安全漏洞請依 [SECURITY.zh-TW.md](SECURITY.zh-TW.md) 私密回報，不要公開提交。參與本專案即表示同意遵守 [CODE_OF_CONDUCT.zh-TW.md](CODE_OF_CONDUCT.zh-TW.md)。

## 授權條款

[MIT](LICENSE) © 2026 LiteReader contributors。

非官方中文譯本：[簡體中文](docs/licenses/LICENSE.zh-CN.md) · [繁體中文](docs/licenses/LICENSE.zh-TW.md)。以 `LICENSE` 中的英文原文為準。

隨程式散佈的第三方二進位只有 PDFium（BSD-3-Clause），來源、版本與校驗值見 [THIRD-PARTY-NOTICES.zh-TW.md](THIRD-PARTY-NOTICES.zh-TW.md)。
