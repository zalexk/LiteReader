# Security Policy

[简体中文](SECURITY.md) | [繁體中文](SECURITY.zh-TW.md) | **English**

## Supported Versions

Only the version in the [latest release](https://github.com/zalexk/LiteReader/releases/latest) receives security fixes. Please confirm the issue reproduces on the latest version first; problems in older versions are usually fixed only in the newest release.

## Reporting a Vulnerability

**Please do not open a public issue.** Use GitHub's private reporting channel:

1. Open the repository's **Security** tab;
2. Click **Report a vulnerability** (GitHub Security Advisories);
3. Describe the problem, affected versions, reproduction steps, and, if possible, a minimal reproduction PDF.

If you cannot use that channel, contact a maintainer privately on GitHub and mention `LiteReader security`.

We will acknowledge reports as soon as possible and credit you in the fix release if you wish. This is a volunteer-maintained project, so we cannot promise a fixed response time.

## Scope

LiteReader parses untrusted PDFs and calls PDFium through P/Invoke. The following are in scope:

- Crashes, out-of-bounds reads or writes, arbitrary code execution, or denial of service caused by a malicious PDF;
- Path traversal or permission issues in parsing paths, the cache directory, or temporary-file handling;
- Input-validation issues in single-instance communication (`WM_COPYDATA`);
- Tampering with update or release artifacts (checksums, build pipeline).

The following are usually not security vulnerabilities:

- Issues that require local administrator privileges or physical access to exploit;
- Global hotkeys not working while an elevated window is focused (a Windows UIPI design limitation);
- Rendering differences that affect appearance only and do not involve memory safety;
- Known upstream PDFium issues (please also report them to [PDFium](https://pdfium.googlesource.com/pdfium/); we follow up when updating).

## Build and Release Integrity

- Release artifacts are built by GitHub Actions on `windows-latest` from this repository's source.
- Every release ships `SHA256SUMS.txt`; after downloading, verify with `Get-FileHash .\LiteReader.exe -Algorithm SHA256`.
- The project does not self-update or download components over the network; PDFium is embedded into the exe at build time.

## Third-Party Components

See [THIRD-PARTY-NOTICES.en.md](THIRD-PARTY-NOTICES.en.md) for PDFium's version, SHA-256, and license. Update that file when upgrading PDFium.
