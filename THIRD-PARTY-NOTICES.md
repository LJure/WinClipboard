# 第三方声明

本文件记录工程基线中的直接包依赖。新增、移除或重新分发任何包时，必须同步更新本文件。

| 包 | 版本 | 许可证或声明来源 |
| --- | ---: | --- |
| CommunityToolkit.Mvvm | 8.4.2 | NuGet 包元数据声明为 MIT |
| Microsoft.Data.Sqlite | 10.0.10 | NuGet 包元数据声明为 MIT |
| Microsoft.WindowsAppSDK | 2.3.1 | NuGet 包内附带的 `license.txt`：Microsoft Windows App SDK 许可证 |
| Microsoft.Windows.SDK.BuildTools | 10.0.28000.2270 | NuGet 包元数据声明的 Microsoft 软件许可条款 |
| Microsoft.Windows.SDK.BuildTools.WinApp | 0.4.0 | NuGet 包元数据声明的 Microsoft 软件许可条款 |
| SQLitePCLRaw.lib.e_sqlite3 | 2.1.12 | NuGet 包元数据声明为 Apache-2.0；直接固定该版本以覆盖被标为高危的传递版本 2.1.11 |
| xUnit 与测试平台包 | 版本锁定于测试项目 | 仅用于开发与 CI；重新分发测试产物前应复核其包声明 |

应用源码与项目自有的官方组件使用 Apache-2.0；第三方组件仍受各自作者许可证约束。
