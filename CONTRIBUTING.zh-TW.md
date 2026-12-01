# 貢獻指南

[簡體中文](CONTRIBUTING.md) | **繁體中文** | [English](CONTRIBUTING.en.md)

感謝你願意改進 LiteReader。本專案刻意保持小而直接：一個 exe、零安裝、零執行階段相依。提交變更前，請先讀 [AGENTS.md](AGENTS.md)（建置、測試與程式碼約束的完整說明，目前僅有簡體中文）。

## 適合貢獻的方向

- 修正錯誤：渲染、捲動、選取、DPI、視窗行為、快速鍵。
- 相容性：不同 PDF 特性（加密、旋轉、異常頁面框）、Win10/Win11、多螢幕 DPI。
- 效能與記憶體：首次顯示時間、捲動流暢度、快取策略。
- 說明文件與測試：重現步驟、截圖、補充自檢案例。

不在範圍內（除非先開 Issue 討論）：文字搜尋、書籤/目錄、註解、表單、列印、OCR、跨平台。

## 環境

- Windows 10 / 11 x64
- PowerShell 5.1（系統內建）
- .NET Framework 4.8 的 `csc.exe`（系統內建，**不需要** .NET SDK 或 Visual Studio）
- 儲存庫內建的 `vendor/pdfium.dll`

## 建置與測試

```powershell
powershell -NoProfile -ExecutionPolicy Bypass -File scripts\build.ps1
powershell -NoProfile -ExecutionPolicy Bypass -File scripts\build-tests.ps1
out\tests\EngineTests.exe samples\4x3-text.pdf
out\tests\UiSelTests.exe samples\4x3-text.pdf samples\rotated.pdf
```

變更 UI 時建議再執行一次冒煙測試：

```powershell
powershell -NoProfile -ExecutionPolicy Bypass -File scripts\build-tools.ps1
powershell -NoProfile -ExecutionPolicy Bypass -File scripts\smoke.ps1
```

如果 `dist\LiteReader.exe` 正在執行，建置會因檔案被占用而失敗。先關閉視窗，或用 `-OutDir out\check` 輸出到別處。

## 程式碼風格

- C# 5：不能使用字串插值、`?.`、`nameof`、運算式主體成員、元組、模式比對等新語法。
- 4 空格縮排，Allman 大括號，沿用周圍程式碼的寫法。
- 註解和使用者可見文字用中文；識別字用英文。
- `scripts\*.ps1` 必須保持純 ASCII（PowerShell 5.1 無 BOM 時依 ANSI 讀取）。
- 不引入 NuGet 套件、WPF、.NET SDK 或新的執行階段相依；需要原生程式庫時走內嵌資源 + 執行時釋放的模式。
- 新增使用者可見開關時，同時更新 `Settings`、選單/快速鍵和 README 的設定表。

## 提交訊息與 PR

- 提交訊息建議使用 [Conventional Commits](https://www.conventionalcommits.org/zh-hant/): `fix(selection): 修正旋轉頁面反白偏移`。
- PR 標題：`[模組] 摘要`，例如 `[渲染] 修正高 DPI 下圖磚縫隙`。
- 一個 PR 只做一件事；避免夾帶格式化或無關重構。
- PR 描述裡寫清：問題、重現步驟、變更點、驗證方式。UI 變更請附前後截圖。
- 提交前確認：
  - [ ] `scripts\build.ps1` 成功，產物仍是單一檔案；
  - [ ] `EngineTests`（以及相關時的 `UiSelTests`）通過；
  - [ ] 沒有提交 `dist\`、`build\`、`out\`、`*.exe`、`settings.ini`；
  - [ ] 使用者可見行為變化已更新 README / CHANGELOG；
  - [ ] 新增第三方程式碼或二進位已寫入 `THIRD-PARTY-NOTICES.zh-TW.md`，且授權條款與 MIT 相容。

## CI 與發行

- 每個 PR / push 到 `main` 都會執行 [`.github/workflows/ci.yml`](.github/workflows/ci.yml)：建置、引擎測試、選取測試。
- 發行由 tag 觸發：維護者把 `src/AssemblyInfo.cs` 的版本改成目標版本並提交，然後推送 `v1.2.3` 形式的 tag。`release.yml` 會建置 exe，產生 `SHA256SUMS.txt`，連同 `LICENSE`、`THIRD-PARTY-NOTICES.md` 一起上傳到 GitHub Release。
- 一般貢獻者不需要手動打 tag 或上傳產物。

## 授權條款

提交即表示你同意以 [MIT License](LICENSE) 授權你的貢獻。第三方素材必須相容 MIT，並在 `THIRD-PARTY-NOTICES.zh-TW.md` 中記錄來源、版本和授權條款。
