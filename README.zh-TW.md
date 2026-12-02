# LiteReader

[![CI](https://github.com/zalexk/LiteReader/actions/workflows/ci.yml/badge.svg)](https://github.com/zalexk/LiteReader/actions/workflows/ci.yml)
[![Release](https://img.shields.io/github/v/release/zalexk/LiteReader?sort=semver)](https://github.com/zalexk/LiteReader/releases)
[![License: MIT](https://img.shields.io/badge/License-MIT-yellow.svg)](LICENSE)
![Platform](https://img.shields.io/badge/platform-Windows%2010%20%7C%2011%20x64-0078D4)

[簡體中文](README.md) | **繁體中文** | [English](README.en.md)

輕量、可攜、無邊框、可置頂的 Windows PDF 閱讀器。一個 exe，雙擊即用。

- **單一檔案**：`LiteReader.exe` 約 3.5 MB，內建 PDF 引擎（PDFium），複製即可用，不寫登錄檔、不需要安裝。
- **輕量**：開啟一般文件常駐記憶體約 60–85 MB，首次顯示約 0.3–0.5 秒（175% DPI / 2560×1600 環境實測）。
- **無選單列**：沒有標題列和選單列，所有命令都在右鍵選單裡；頂端只有一條滑鼠靠近時才浮現的貼靠式工具列。
- **連續 + 簡報兩種模式**：連續捲動閱讀，或像 PPT 一樣一次一頁、視窗自動切換成頁面比例。
- **開啟即貼合頁面比例**：開啟檔案時視窗自動調成頁面寬高比；拖曳縮放時預設鎖定比例。
- **首頁**：大號「開啟 PDF」入口 + 帶縮圖的最近開啟清單；可選啟動時自動開啟上次的檔案。
- **主題**：日間 / 暗黑 / 跟隨系統，啟動參數 `--dark` / `--light` 也可指定。
- **介面語言**：簡體中文 / 繁體中文 / English，右鍵「設定 ▸ 語言」切換，預設跟隨系統介面語言。

技術架構：C# 5（.NET Framework 4.8，Windows 內建，無需安裝執行階段）+ WinForms + GDI+ + PDFium（P/Invoke）。PDFium 以 deflate 資源內嵌在 exe 中，執行時釋放到快取目錄。

## 下載

從 [Releases](https://github.com/zalexk/LiteReader/releases/latest) 下載最新的 `LiteReader.exe`，放到任意目錄雙擊執行即可，沒有安裝程式。

- 系統需求：Windows 10 / 11 x64。ARM64 與 32 位元系統尚未支援。
- 可攜：設定寫在 exe 同目錄的 `settings.ini`；目錄不可寫時回退到 `%APPDATA%\LiteReader\`。
- 校驗：每個 Release 附帶 `SHA256SUMS.txt`。

```powershell
Get-FileHash .\LiteReader.exe -Algorithm SHA256
```

> exe 未做程式碼簽章，首次執行可能出現 SmartScreen「Windows 已保護你的電腦」提示。可選擇「更多資訊 → 仍要執行」，或自行從原始碼建置。程式不收集資料、不寫入登錄檔；如果安全軟體誤報，請到 [Issues](https://github.com/zalexk/LiteReader/issues) 附上軟體名稱、版本與提示截圖。

## 截圖

連續閱讀（淺色，頁面貼邊）/ 深色背景：

![continuous](docs/screenshots/continuous-light.png)
![dark](docs/screenshots/continuous-dark.png)

簡報模式：4:3 頁面自動變成 4:3 視窗、16:9 頁面變成 16:9 視窗、直向（旋轉 90°）頁面自動變直向視窗：

![4x3](docs/screenshots/presentation-4x3.png)
![16x9](docs/screenshots/presentation-16x9.png)
![rotated](docs/screenshots/presentation-rotated.png)

首頁（日間 / 暗黑，帶最近開啟縮圖）：

![home light](docs/screenshots/home-light.png)
![home dark](docs/screenshots/home-dark.png)

文字選取與右鍵選單：

![selection](docs/screenshots/text-selection.png)
![menu](docs/screenshots/context-menu.png)

## 功能

- **閱讀**：連續捲動 / 單頁簡報兩種模式；適合寬度、適合頁面、實際大小、以游標為中心縮放。
- **視窗**：無邊框、可置頂、全螢幕、拖曳邊緣縮放、開啟時依頁面比例調整、拖曳縮放鎖定比例。
- **文字**：拖曳選取反白、雙擊選字、`Ctrl+C` 複製；支援 0°/90°/180°/270° 旋轉頁面。
- **首頁**：最近開啟最多 6 筆，背景產生縮圖，可個別刪除紀錄。
- **全域快速鍵**：`Ctrl+Q` 截圖，任何程式在前景都能用（需在右鍵選單開啟）；視窗內 `↑`/`↓` 翻頁。
- **截圖**：只截目前顯示的頁面區域（不含頂端列/背景/捲軸），以實體像素寫入剪貼簿。
- **其他**：拖放開啟、單一實例轉送檔案、主題三態、設定自動儲存。

## 快速開始

```text
LiteReader.exe                 直接啟動（停在首頁）
LiteReader.exe D:\book.pdf     開啟指定檔案
```

把 PDF 拖進視窗，或右鍵 →「開啟…」也可以。重複啟動會把檔案交給已在執行的視窗（單一實例）。

從原始碼目錄執行：

```powershell
powershell -NoProfile -ExecutionPolicy Bypass -File scripts\run.ps1 samples\4x3-text.pdf
```

## 使用

### 首頁

啟動後先看到首頁，而不是自動開啟上次的檔案：

- 大號「開啟 PDF」按鈕（`Ctrl+O`），或把任意 PDF 拖進視窗；
- 「最近開啟」最多 6 筆，帶首頁縮圖（背景非同步產生，不拖慢啟動）；滑鼠移到某一列右側會浮現 `×`，點擊即可從清單移除（只刪紀錄，不刪檔案）；
- 想恢復「啟動自動開啟上次檔案」：右鍵 →「設定 → 啟動時自動開啟上次的檔案」。

### 滑鼠

| 操作 | 效果 |
|------|------|
| 滾輪 | 連續模式：上下捲動；單頁模式：翻頁 |
| Shift + 滾輪 | 水平捲動 |
| Ctrl + 滾輪 | 以游標為中心縮放 |
| 左鍵拖曳 | 選取文字（藍色反白） |
| 雙擊 | 選取一個詞 |
| 右鍵 | 開啟選單 |
| 頂端細條拖曳 | 移動視窗（無邊框模式） |
| 視窗邊緣拖曳 | 調整大小 |
| 拖入檔案 | 開啟該 PDF |
| 首頁：點「開啟 PDF」 | 選擇檔案開啟 |
| 首頁：點歷史項目 | 開啟該檔案 |
| 首頁：點項目右側 × | 從最近開啟中移除該紀錄 |

頂端列只在滑鼠靠近視窗頂端時出現，2.4 秒後自動隱藏；單頁/簡報模式下預設隱藏，滑鼠移到頂端會重新浮現。列上有：檔案名稱、頁碼、置頂圖釘、全螢幕、最小化、關閉。

### 鍵盤

| 按鍵 | 效果 |
|------|------|
| ↑ / ↓ | 單頁模式翻頁；連續模式上下捲動 |
| ← / →、PageUp / PageDown | 同上 |
| 空白鍵 / Shift+空白鍵 | 下一頁 / 上一頁 |
| Home / End | 第一頁 / 最後一頁 |
| M | 切換連續模式 / 單頁（簡報）模式 |
| F11 | 全螢幕 |
| Esc | 結束全螢幕 |
| Ctrl+O | 開啟檔案 |
| Ctrl+W | 關閉目前文件 |
| Ctrl+Q | 截圖（頁面顯示區域 → 剪貼簿） |
| Ctrl+C | 複製選取的文字 |
| Ctrl+A | 全選目前頁面文字 |
| Ctrl+0 | 實際大小（100%） |
| Ctrl+加號 / Ctrl+減號 | 放大 / 縮小 |

### 全域快速鍵

需先在右鍵選單 →「全域快速鍵」中開啟 `Ctrl+Q` 開關。

| 快速鍵 | 行為 |
|--------|------|
| Ctrl+Q | 任意視窗在前景時，截取 LiteReader 目前顯示的頁面區域到剪貼簿。若被其他程式佔用，會提示「Ctrl+Q 已被其他程式佔用」，此時僅視窗內有效 |

限制：當**提高權限的視窗**在前景時，Windows 會封鎖一般權限程式註冊全域快速鍵（UIPI），全域快速鍵會失效——這是系統限制。

### 簡報模式（按頁翻閱）

按 `M` 或右鍵 →「單頁 / 簡報」。視窗會在保持高度的前提下，把寬度改成目前頁面的寬高比：

- 4:3 的 PDF → 視窗 4:3，頁面正好鋪滿，沒有黑邊；
- 16:9 的 PDF → 視窗 16:9；
- A4 直向 → 高瘦視窗。

開啟檔案時會自動把視窗調成頁面比例（依首頁寬高比）；拖曳邊緣縮放時，若「鎖定視窗比例」開啟（預設），視窗會保持該比例，關掉後可自由縮放。翻頁時如果頁面比例變了，視窗會再次調整。最大化/全螢幕時不調整視窗尺寸。`Esc`/`F11` 結束全螢幕；再按 `M` 回到連續捲動——視窗大小保持不變，不會再跳一下。

### 頁面截圖

`Ctrl+Q`（或右鍵 →「截圖」）把**目前顯示的頁面區域**以實體像素複製到剪貼簿：不含頂端列、背景、捲軸，也不含捲動時露出的頁面間隙。貼到小畫家 / 微信 / Word 即可。成功後右下角會提示截圖尺寸。

### 右鍵選單

```text
開啟…                  Ctrl+O
最近開啟 ▸（最多 8 項）
關閉文件               Ctrl+W
────────────────────
連續捲動               （勾選；點已啟用項目 = 切到單頁）
單頁 / 簡報            （勾選；點已啟用項目 = 切到連續）
────────────────────
縮放 ▸  適合寬度 / 適合頁面 / 實際大小 / 放大 / 縮小
視窗 ▸  置頂 / 無邊框 / 比例跟隨頁面 / 鎖定視窗比例 / 全螢幕 / 最小化 / 關閉視窗
全域快速鍵 ▸  Ctrl+Q 截圖
設定 ▸  語言（跟隨系統 / 簡體中文 / 繁體中文 / English）/ 主題（日間 / 暗黑 / 跟隨系統）/ 啟動時自動開啟上次的檔案
────────────────────
複製選取               Ctrl+C
截圖（頁面區域）       Ctrl+Q
────────────────────
關於 / 結束
```

## 設定

可攜模式：設定寫在 **exe 同目錄**的 `settings.ini`；若目錄唯讀，則回退到 `%APPDATA%\LiteReader\settings.ini`。所有開關自動儲存，結束時寫入磁碟。

| 鍵 | 預設 | 說明 |
|----|------|------|
| X / Y / Width / Height / Maximized | 自動 | 視窗位置與大小 |
| TopMost | 0 | 視窗置頂 |
| Borderless | 1 | 無邊框（0 = 系統邊框，可拖曳標題列/系統縮放） |
| Theme | auto | 主題：auto = 跟隨系統，light = 日間，dark = 暗黑 |
| Language | auto | 介面語言：auto = 跟隨系統，zh-cn = 簡體中文，zh-tw = 繁體中文，en = English |
| SinglePageMode | 0 | 啟動時進入單頁/簡報模式 |
| ZoomMode | 0 | 0=適合寬度，1=適合頁面，2=自訂 |
| CustomZoom | 1.0 | 自訂縮放（1.0 = 100%，相對 96 DPI） |
| FollowPageAspect | 1 | 簡報模式自動依頁面比例調整視窗 |
| LockAspect | 1 | 鎖定視窗比例：拖曳縮放時保持頁面寬高比（0 = 自由縮放） |
| GlobalScreenshot | 0 | 全域 Ctrl+Q 截圖 |
| AutoCopySelection | 0 | 選取文字後自動複製；0 = 只高亮，按 Ctrl+C 才複製 |
| OpenLastOnStart | 0 | 啟動時自動開啟上次的檔案（0 = 停在首頁） |
| CacheLimitMb | 192 | 渲染快取上限（MB），影響記憶體用量 |
| LastFile | — | 上次開啟的檔案 |
| Recent0 … Recent7 | — | 最近開啟清單 |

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
  MainForm.Actions.cs     開啟/縮放/模式/全螢幕/置頂/截圖
  MainForm.Menu.cs        右鍵選單
  MainForm.Home.cs        首頁：開啟入口 / 最近開啟 / 縮圖 / 拖放提示
  MainForm.Theme.cs       主題套用與切換
  MainForm.Language.cs    介面語言切換（簡 / 繁 / 英）
  Pdf\                    PDFium 宣告、渲染執行緒、版面、旋轉、圖磚快取
  App\                    設定、介面文案（三語）、單一實例、DPI、主題、資源 DLL、縮圖
  Input\GlobalKeys.cs     低階鍵盤鉤子 + RegisterHotKey
  Ui\                     Toast / 密碼框 / 關於對話框 / 選單主題渲染器
assets\                   應用程式資訊清單與圖示
docs\                     截圖與人工驗收清單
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
- 首頁縮圖只在第一次開啟某個檔案時渲染（約數十毫秒/個），之後直接用快取；同一檔案路徑變更後需重新開啟才刷新縮圖。

## 貢獻

歡迎 Issue 和 PR。開始之前請讀 [CONTRIBUTING.zh-TW.md](CONTRIBUTING.zh-TW.md)；安全漏洞請依 [SECURITY.zh-TW.md](SECURITY.zh-TW.md) 私密回報，不要公開提交。參與本專案即表示同意遵守 [CODE_OF_CONDUCT.zh-TW.md](CODE_OF_CONDUCT.zh-TW.md)。

## 授權條款

[MIT](LICENSE) © 2026 LiteReader contributors。

非官方中文譯本：[簡體中文](docs/licenses/LICENSE.zh-CN.md) · [繁體中文](docs/licenses/LICENSE.zh-TW.md)。以 `LICENSE` 中的英文原文為準。

隨程式散佈的第三方二進位只有 PDFium（BSD-3-Clause），來源、版本與校驗值見 [THIRD-PARTY-NOTICES.zh-TW.md](THIRD-PARTY-NOTICES.zh-TW.md)。
