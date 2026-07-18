# WinClipboard

WinClipboard 是使用 WinUI 3 与 C#/.NET 构建的 Windows 原生剪贴板历史与快速粘贴应用。

## 架构

```text
WinClipboard.App -> WinClipboard.Application -> WinClipboard.Domain
                     WinClipboard.Infrastructure 实现应用层和领域层端口
WinClipboard.PluginSdk 是对外插件唯一可用的契约边界。
```

本解决方案从分层单体开始：UI、应用用例、领域规则、Windows 集成与存储可分别测试，但作为一个桌面应用共同发布。

## 本地开发

使用 `global.json` 锁定的 SDK：

```powershell
& C:\Users\26856\.dotnet\dotnet.exe restore
& C:\Users\26856\.dotnet\dotnet.exe build --configuration Debug
& C:\Users\26856\.dotnet\dotnet.exe test --configuration Debug --no-build
```

当前开发版本启动后会监听 `WM_CLIPBOARDUPDATE`，将 Unicode 文本异步保存至
`%LOCALAPPDATA%\WinClipboard\dev-codex\history.sqlite3`。监听消息窗口不阻塞 UI，
SQLite 写入由应用层采集服务串行编排。选择器 UI、去重和敏感内容规则仍将在后续
垂直切片中实现。

## 仓库约定

- `src/` 存放生产项目；`tests/` 存放对应测试项目。
- 代码遵循 `.editorconfig`；所有手写源码注释、README、开发说明与 CI 注释均使用中文，术语、接口名和许可证原文除外。
- 不提交签名证书、本地 profile、剪贴板数据或诊断日志。
- 所有构建与测试改动经由 Pull Request 合入；CI 是最低验证要求。
