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
