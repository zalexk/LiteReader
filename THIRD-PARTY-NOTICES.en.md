# Third-Party Notices

[简体中文](THIRD-PARTY-NOTICES.md) | [繁體中文](THIRD-PARTY-NOTICES.zh-TW.md) | **English**

LiteReader's application code (`src/`, `tools/`, `tests/`) is original to this project. The only third-party binary distributed with the app is the PDF rendering engine **PDFium**.

## PDFium

- File: `vendor/pdfium.dll` (compressed with deflate into the resource `pdfium.dll.deflate`, embedded in `dist/LiteReader.exe`, and extracted to a cache directory at runtime)
- Version source: the 64-bit `pdfium.dll` inside the `pypdfium2_raw` package of `pypdfium2` 5.13.0
- Size: 7,260,672 bytes
- SHA-256: `FB898A1F5ACE57805834F390407500BDB6EF93EFF326A252AD334A8AAE809D8E`
- License: BSD 3-Clause (PDFium project)

To use a self-built PDFium, replace `vendor/pdfium.dll` and rerun `scripts/build.ps1`; update the SHA-256 above as well. We use the public PDFium C API without modifying the binary.

### License text (BSD 3-Clause)

The English text below is the authoritative license.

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

## Other

- The .NET Framework 4.8 runtime and compiler, and Windows components (GDI+, WinForms), are provided by Windows and are not distributed with this project.
- Test PDFs (`samples/`) are generated on demand by `tools/make_samples.py`; they contain no third-party material.
