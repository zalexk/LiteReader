# Third-Party Notices

**简体中文** | [繁體中文](THIRD-PARTY-NOTICES.zh-TW.md) | [English](THIRD-PARTY-NOTICES.en.md)

LiteReader 的应用代码（`src/`、`tools/`、`tests/`）为本项目原创。随程序分发的第三方二进制只有 PDF 渲染引擎 **PDFium**。

## PDFium

- 文件：`vendor/pdfium.dll`（构建时以 deflate 压缩为资源 `pdfium.dll.deflate` 嵌入 `dist/LiteReader.exe`，运行时释放到缓存目录）
- 版本来源：`pypdfium2` 5.13.0 的 `pypdfium2_raw` 包内 64 位 `pdfium.dll`
- 大小：7,260,672 字节
- SHA-256：`FB898A1F5ACE57805834F390407500BDB6EF93EFF326A252AD334A8AAE809D8E`
- 许可证：BSD 3-Clause（PDFium 项目）

若需要换成自己编译的 PDFium：替换 `vendor/pdfium.dll` 后重新运行 `scripts/build.ps1` 即可；建议同步更新上面的 SHA-256。接口按 PDFium 公开 C API 使用，没有修改二进制。

### 许可证原文（BSD 3-Clause）

以下为英文许可证原文，具有约束力。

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

- .NET Framework 4.8 运行时与编译器、Windows 系统组件（GDI+、WinForms）由 Windows 提供，不随本项目分发。
- 测试用 PDF（`samples/`）由 `tools/make_samples.py` 现场生成，无第三方素材。
