# Contributing to LiteReader

[简体中文](CONTRIBUTING.md) | [繁體中文](CONTRIBUTING.zh-TW.md) | **English**

Thanks for improving LiteReader. The project is deliberately small and direct: one exe, zero installation, zero runtime dependencies. Before you start, read [AGENTS.md](AGENTS.md) for the complete build, test, and coding rules (currently maintained in Simplified Chinese; the commands below are the practical summary).

## Good areas to contribute

- Bug fixes: rendering, scrolling, selection, DPI, window behavior, hotkeys.
- Compatibility: different PDF features (encryption, rotation, unusual page boxes), Windows 10/11, mixed-DPI multi-monitor setups.
- Performance and memory: first paint, scrolling smoothness, caching.
- Documentation and tests: reproduction steps, screenshots, additional self-test cases.

Out of scope unless discussed in an issue first: text search, bookmarks/outline, annotations, forms, printing, OCR, and cross-platform support.

## Environment

- Windows 10 / 11 x64
- PowerShell 5.1 (included with Windows)
- The .NET Framework 4.8 `csc.exe` (included with Windows; **no** .NET SDK or Visual Studio required)
- The bundled `vendor/pdfium.dll`

## Build and test

```powershell
powershell -NoProfile -ExecutionPolicy Bypass -File scripts\build.ps1
powershell -NoProfile -ExecutionPolicy Bypass -File scripts\build-tests.ps1
out\tests\EngineTests.exe samples\4x3-text.pdf
out\tests\UiSelTests.exe samples\4x3-text.pdf samples\rotated.pdf
```

For UI changes, also run the smoke test:

```powershell
powershell -NoProfile -ExecutionPolicy Bypass -File scripts\build-tools.ps1
powershell -NoProfile -ExecutionPolicy Bypass -File scripts\smoke.ps1
```

If `dist\LiteReader.exe` is running, the build fails because the file is locked. Close the window first, or build with `-OutDir out\check`.

## Code style

- C# 5: no string interpolation, `?.`, `nameof`, expression-bodied members, tuples, pattern matching, or other newer syntax.
- 4-space indentation, Allman braces, follow the surrounding code.
- Comments and user-facing strings are in Chinese; identifiers are in English.
- `scripts\*.ps1` must stay pure ASCII (PowerShell 5.1 reads BOM-less scripts as ANSI).
- Do not add NuGet packages, WPF, the .NET SDK, or new runtime dependencies. Native libraries must follow the embedded-resource + runtime-extraction pattern.
- When adding a user-facing toggle, update `Settings`, the menu/hotkey, and the README configuration table at the same time.

## Commit messages and PRs

- Use [Conventional Commits](https://www.conventionalcommits.org/en/v1.0.0/): `fix(selection): correct highlight offset on rotated pages`.
- PR title: `[module] summary`, for example `[rendering] fix tile seams at high DPI`.
- One concern per PR; avoid drive-by formatting or unrelated refactors.
- Describe the problem, reproduction steps, changes, and verification. Include before/after screenshots for UI changes.
- Before submitting, confirm:
  - [ ] `scripts\build.ps1` succeeds and the output is still a single exe;
  - [ ] `EngineTests` (and `UiSelTests` when relevant) pass;
  - [ ] no `dist\`, `build\`, `out\`, `*.exe`, or `settings.ini` is committed;
  - [ ] user-visible changes are reflected in README / CHANGELOG;
  - [ ] new third-party code or binaries are recorded in `THIRD-PARTY-NOTICES.en.md` and are MIT-compatible.

## CI and releases

- Every PR and push to `main` runs [`.github/workflows/ci.yml`](.github/workflows/ci.yml): build, engine tests, selection tests.
- Releases are tag-driven: a maintainer sets the version in `src/AssemblyInfo.cs`, commits it, and pushes a tag such as `v1.2.3`. `release.yml` builds the exe, writes `SHA256SUMS.txt`, and uploads it with `LICENSE` and `THIRD-PARTY-NOTICES.md` to a GitHub Release.
- Regular contributors do not need to create tags or upload artifacts.

## License

By submitting a contribution, you agree to license it under the [MIT License](LICENSE). Third-party assets must be MIT-compatible and recorded in `THIRD-PARTY-NOTICES.en.md` with their source, version, and license.
