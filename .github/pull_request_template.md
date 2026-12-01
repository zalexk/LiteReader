<!--
请选择你使用的语言，填写其中一段，并删除另外两段。
請選擇你使用的語言，填寫其中一段，並刪除另外兩段。
Pick your language, fill in one section, and delete the other two.
-->

<details open>
<summary><b>简体中文</b></summary>

## 改动说明

<!-- 这个 PR 解决了什么问题？为什么这样改？ -->

## 类型

- [ ] Bug 修复
- [ ] 新功能
- [ ] 重构 / 性能
- [ ] 文档
- [ ] 构建 / CI

## 验证

<!-- 贴出实际执行的命令与结果；UI 改动请附前后截图。 -->

```text
powershell -NoProfile -ExecutionPolicy Bypass -File scripts\build.ps1
out\tests\EngineTests.exe samples\4x3-text.pdf
out\tests\UiSelTests.exe samples\4x3-text.pdf samples\rotated.pdf
```

## 自查

- [ ] 产物仍是单文件 exe，没有新增运行时依赖
- [ ] 相关自检通过（EngineTests / UiSelTests）
- [ ] 用户可见行为变化已更新 README（必要时更新 CHANGELOG）
- [ ] 新增第三方代码/二进制已更新 `THIRD-PARTY-NOTICES.md`
- [ ] 没有提交 `dist\`、`build\`、`out\`、`*.exe`、`settings.ini`
- [ ] 保持 C# 5 与脚本 ASCII-only 约束

## 关联 Issue

<!-- 例如：Closes #12 -->

</details>

<details>
<summary><b>繁體中文</b></summary>

## 變更說明

<!-- 這個 PR 解決了什麼問題？為什麼這樣改？ -->

## 類型

- [ ] 錯誤修正
- [ ] 新功能
- [ ] 重構 / 效能
- [ ] 說明文件
- [ ] 建置 / CI

## 驗證

<!-- 貼出實際執行的命令與結果；UI 變更請附前後截圖。 -->

```text
powershell -NoProfile -ExecutionPolicy Bypass -File scripts\build.ps1
out\tests\EngineTests.exe samples\4x3-text.pdf
out\tests\UiSelTests.exe samples\4x3-text.pdf samples\rotated.pdf
```

## 自查

- [ ] 產物仍是單一檔案 exe，沒有新增執行階段相依
- [ ] 相關自檢通過（EngineTests / UiSelTests）
- [ ] 使用者可見行為變化已更新 README（必要時更新 CHANGELOG）
- [ ] 新增第三方程式碼/二進位已更新 `THIRD-PARTY-NOTICES.md`
- [ ] 沒有提交 `dist\`、`build\`、`out\`、`*.exe`、`settings.ini`
- [ ] 保持 C# 5 與指令碼 ASCII-only 約束

## 關聯 Issue

<!-- 例如：Closes #12 -->

</details>

<details>
<summary><b>English</b></summary>

## What changed

<!-- What problem does this PR solve? Why this approach? -->

## Type

- [ ] Bug fix
- [ ] New feature
- [ ] Refactor / performance
- [ ] Documentation
- [ ] Build / CI

## Verification

<!-- Paste the commands you actually ran and their results; include before/after screenshots for UI changes. -->

```text
powershell -NoProfile -ExecutionPolicy Bypass -File scripts\build.ps1
out\tests\EngineTests.exe samples\4x3-text.pdf
out\tests\UiSelTests.exe samples\4x3-text.pdf samples\rotated.pdf
```

## Checklist

- [ ] The output is still a single exe with no new runtime dependencies
- [ ] Relevant self-tests pass (EngineTests / UiSelTests)
- [ ] User-visible changes are reflected in README (and CHANGELOG when needed)
- [ ] New third-party code/binaries are recorded in `THIRD-PARTY-NOTICES.md`
- [ ] No `dist\`, `build\`, `out\`, `*.exe`, or `settings.ini` is committed
- [ ] C# 5 and ASCII-only script constraints are preserved

## Related issue

<!-- e.g. Closes #12 -->

</details>
