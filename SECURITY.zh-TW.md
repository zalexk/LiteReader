# 安全策略

[簡體中文](SECURITY.md) | **繁體中文** | [English](SECURITY.en.md)

## 支援的版本

只有[最新 Release](https://github.com/zalexk/LiteReader/releases/latest) 中的版本會收到安全修正。請先確認問題能在最新版重現；舊版本的問題通常只會在新版本中修正。

## 回報漏洞

**請不要公開提交 Issue。** 請使用 GitHub 的私密回報管道：

1. 開啟儲存庫的 **Security** 分頁；
2. 點擊 **Report a vulnerability**（GitHub Security Advisories）；
3. 描述問題、影響版本、重現步驟，以及（如果可能）最小重現 PDF。

如果無法使用該管道，請透過 GitHub 私訊維護者，並註明 `LiteReader security`。

我們會在收到回報後儘快確認，並在修正發布後致謝（如果你願意）。這是一個由志工維護的專案，無法承諾固定的回應時限。

## 範圍

LiteReader 會解析不受信任的 PDF 檔案，並透過 P/Invoke 呼叫 PDFium。以下問題屬於安全範圍：

- 惡意 PDF 導致的當機、越界讀寫、任意程式碼執行或阻斷服務；
- 解析路徑、快取目錄、暫存檔案處理中的路徑穿越或權限問題；
- 單一實例通訊（`WM_COPYDATA`）中的輸入驗證問題；
- 更新/發行產物被竄改的風險（校驗值、建置流程）。

以下通常不屬於安全漏洞：

- 需要本機系統管理員權限或實體接觸才能利用的問題；
- 全域快速鍵在提高權限的視窗前景失效（Windows UIPI 的設計限制）；
- 僅影響外觀、不涉及記憶體安全的渲染差異；
- PDFium 上游的已知問題（請同時回報給 [PDFium](https://pdfium.googlesource.com/pdfium/)；我們會在版本更新時跟進）。

## 建置與發行完整性

- 發行產物由 GitHub Actions 在 `windows-latest` 上從本儲存庫原始碼建置。
- 每個 Release 附帶 `SHA256SUMS.txt`，下載後可用 `Get-FileHash .\LiteReader.exe -Algorithm SHA256` 校驗。
- 專案不自動更新、不連網下載元件；PDFium 在建置時嵌入 exe。

## 第三方元件

PDFium 的版本、SHA-256 與授權條款見 [THIRD-PARTY-NOTICES.zh-TW.md](THIRD-PARTY-NOTICES.zh-TW.md)。升級 PDFium 時請同步更新該檔案。
