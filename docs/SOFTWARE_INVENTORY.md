# 软件与依赖清单

## 1. 当前 PVNext 技术栈

| 类别 | 软件/包 | 版本 | 用途与平台 |
|---|---|---:|---|
| 语言与 SDK | C# / .NET SDK | 10.0.302 | Windows、macOS；由 `global.json` 固定 |
| UI | Avalonia / Desktop / DataGrid / Fluent / Inter | 12.1.1 | 跨平台桌面 UI |
| MVVM | CommunityToolkit.Mvvm | 8.4.2 | ViewModel、命令和属性通知 |
| 图表 | ScottPlot.Avalonia | 5.1.59 | 实时趋势和曲线 |
| 宿主 | Microsoft.Extensions.Hosting | 10.0.10 | DI、服务生命周期和配置 |
| 数据库 | Microsoft.Data.Sqlite | 10.0.10 | 本地运行记录 |
| SQLite 原生库 | SQLitePCLRaw.lib.e_sqlite3 | 2.1.12 | SQLite 运行时 |
| 仪器总线 | NationalInstruments.Visa | 25.5.0.13 | 当前仅作为 Windows NI-VISA 路径 |
| 报告 | PDFsharp-MigraDoc | 6.2.4 | PDF 报告 |
| 日志 | Serilog.Extensions.Logging | 10.0.0 | 日志桥接 |
| 日志输出 | Serilog.Sinks.File | 7.0.0 | 滚动文件日志 |
| Avalonia 开发诊断 | AvaloniaUI.DiagnosticsSupport | 2.2.3 | Debug UI 诊断 |

所有 NuGet 版本集中在 `Directory.Packages.props`，项目通过 `packages.lock.json` 固定传递依赖。

## 2. 测试与质量工具

| 软件/包 | 版本/要求 | 用途 |
|---|---:|---|
| xUnit | 2.9.3 | 单元与集成测试 |
| xunit.runner.visualstudio | 3.1.4 | `dotnet test` 发现与执行 |
| Microsoft.NET.Test.Sdk | 17.14.1 | 测试宿主 |
| coverlet.collector | 6.0.4 | 覆盖率采集 |
| GitHub Actions | `windows-latest`、`macos-14` | Windows/macOS 构建测试 |
| PowerShell 7 | 建议最新稳定版 | Windows 构建、发布与冒烟脚本 |
| Bash + curl | macOS 系统工具 | SDK 引导和 macOS 发布脚本 |

## 3. 开发软件

最低必需：

- Git：克隆、分支、提交和推送。
- VS Code 或 JetBrains Rider：编辑 C# 与 Avalonia；Visual Studio 不是必需。
- 仓库内 .NET SDK：Windows 由 `.dotnet/dotnet.exe` 使用，macOS 由引导脚本安装 `.dotnet/dotnet`。

VS Code 建议扩展：C# Dev Kit/C#、Avalonia for VS Code、GitLens。Open Design/设计导出工具只用于视觉协作，不是编译依赖。Windows 安装包如继续采用 Inno Setup，也应在 Windows 发布阶段生成。

## 4. 真实硬件所需软件

| 通信路径 | Windows | macOS |
|---|---|---|
| Mock | 无额外软件 | 无额外软件 |
| TCP/SCPI | 系统网络 | 系统网络 |
| NI-VISA | 安装 NI-VISA Runtime；资源应能被 NI MAX 识别 | 当前项目不承诺此路径 |
| CANalyst-II / ControlCAN | 厂商 USB 驱动 + 匹配架构的 `ControlCAN.dll`，只在本机部署 | 无原生驱动，不能直接使用该 DLL |
| Mac 直连 CAN | 选择相应 Windows SDK | 购买明确提供 macOS 驱动/API、串口 SLCAN 或网络 API 的 CAN 适配器 |
| 跨机 CAN 网关 | Windows 主机连接 CANalyst-II，运行网关服务 | Mac 通过 TCP 连接该 Windows 网关 |

厂商 DLL、驱动和安装程序不进入 GitHub；使用者从正版介质/厂商渠道安装，并在本机配置路径。

## 5. PV2700 历史参考栈（不作为新项目依赖）

恢复工程显示旧系统使用：

- .NET Framework 4.7.2 与 WPF。
- DevExpress WPF 22.1：Core、Charts、Grid、LayoutControl、MVVM、Printing、Docking、Dialogs、Data 等组件。
- System.Data.SQLite。
- `PVMain`、`PVBasic`、`PV2700` 及厂商内部程序集。

这些内容仅用于理解旧界面的职责划分。Mac 端不需要安装 DevExpress、.NET Framework 4.7.2，也不需要携带恢复工程；新代码统一使用 Avalonia/.NET 10。

## 6. 版本更新规则

升级 SDK 或包时同时更新：

1. `global.json` 或 `Directory.Packages.props`。
2. 所有受影响的 `packages.lock.json`。
3. Windows 与 macOS CI。
4. 本文版本表及必要的兼容性说明。

不要在单个 `.csproj` 中临时写散落版本号，也不要把本机绝对安装路径提交到仓库。
