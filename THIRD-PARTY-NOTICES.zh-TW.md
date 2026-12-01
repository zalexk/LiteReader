# 第三方聲明

[簡體中文](THIRD-PARTY-NOTICES.md) | **繁體中文** | [English](THIRD-PARTY-NOTICES.en.md)

LiteReader 的應用程式程式碼（`src/`、`tools/`、`tests/`）為本專案原創。隨程式散佈的第三方二進位只有 PDF 渲染引擎 **PDFium**。

## PDFium

- 檔案：`vendor/pdfium.dll`（建置時以 deflate 壓縮為資源 `pdfium.dll.deflate` 嵌入 `dist/LiteReader.exe`，執行時釋放到快取目錄）
- 版本來源：`pypdfium2` 5.13.0 的 `pypdfium2_raw` 套件內 64 位元 `pdfium.dll`
- 大小：7,260,672 位元組
- SHA-256：`FB898A1F5ACE57805834F390407500BDB6EF93EFF326A252AD334A8AAE809D8E`
- 授權條款：BSD 3-Clause（PDFium 專案）

若需要換成自己編譯的 PDFium：替換 `vendor/pdfium.dll` 後重新執行 `scripts/build.ps1` 即可；建議同步更新上面的 SHA-256。介面依 PDFium 公開 C API 使用，沒有修改二進位。

### 授權條款原文（BSD 3-Clause）

以下為英文授權條款原文，具拘束力。

```text
Copyright 2014 The PDFium Authors. All rights reserved.

Redistribution and use in source and binary forms, with or without
modification, are permitted provided that the following conditions are
met:

   * Redistributions of source code must retain the above copyright
notice, this list of conditions and the following disclaimer.
   * Redistributions in binary form must reproduce the above
copyright notice, this list of conditions and the following disclaimer
in the documentation and/or other materials provided with the
distribution.
   * Neither the name of Google Inc. nor the names of its
contributors may be used to endorse or promote products derived from
this software without specific prior written permission.

THIS SOFTWARE IS PROVIDED BY THE COPYRIGHT HOLDERS AND CONTRIBUTORS
"AS IS" AND ANY EXPRESS OR IMPLIED WARRANTIES, INCLUDING, BUT NOT
LIMITED TO, THE IMPLIED WARRANTIES OF MERCHANTABILITY AND FITNESS FOR
A PARTICULAR PURPOSE ARE DISCLAIMED. IN NO EVENT SHALL THE COPYRIGHT
OWNER OR CONTRIBUTORS BE LIABLE FOR ANY DIRECT, INDIRECT, INCIDENTAL,
SPECIAL, EXEMPLARY, OR CONSEQUENTIAL DAMAGES (INCLUDING, BUT NOT
LIMITED TO, PROCUREMENT OF SUBSTITUTE GOODS OR SERVICES; LOSS OF USE,
DATA, OR PROFITS; OR BUSINESS INTERRUPTION) HOWEVER CAUSED AND ON ANY
THEORY OF LIABILITY, WHETHER IN CONTRACT, STRICT LIABILITY, OR TORT
(INCLUDING NEGLIGENCE OR OTHERWISE) ARISING IN ANY WAY OUT OF THE USE
OF THIS SOFTWARE, EVEN IF ADVISED OF THE POSSIBILITY OF SUCH DAMAGE.
```

## 其他

- .NET Framework 4.8 執行階段與編譯器、Windows 系統元件（GDI+、WinForms）由 Windows 提供，不隨本專案散佈。
- 測試用 PDF（`samples/`）由 `tools/make_samples.py` 現場產生，無第三方素材。
