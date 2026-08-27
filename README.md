# UDP3900 Host Computer / PVNext

PVNext 是使用 C#、.NET 10、Avalonia 12 和 MVVM 开发的跨平台仪器上位机。仓库以独立重写方式记录 PV2700 的可观察功能和操作流程，并为 UDP3900 后续开发提供 Mock、TCP 与 Windows NI-VISA 通信基础。

本仓库不包含 ITECH 原始程序、反编译源码、XAML/BAML、厂商 DLL、驱动或安装包。PV2700 只作为行为参考，新的实现、测试和文档独立维护。

## Mac 接手时先读

1. [PV2700 行为基线](docs/PV2700_BEHAVIOR_BASELINE.md)：需要模仿的页面、模式和交互语义。
2. [macOS 开发指南](docs/MACOS_DEVELOPMENT.md)：安装、运行、发布和硬件边界。
3. [软件与依赖清单](docs/SOFTWARE_INVENTORY.md)：当前工程、历史参考和外部硬件所需软件。
4. [架构说明](docs/architecture.md)：分层和运行链路。
5. [公开仓库边界](docs/PUBLIC_REPOSITORY_BOUNDARY.md)：允许进入仓库与禁止上传的内容。

## 当前能力

- 8 个一级页面：首页、配置、保护、示波、记录仪、系统、能量、功率分析。
- 8 通道设备列表、连接状态与 Mock/TCP/NI-VISA 传输选择。
- Mock 默认运行，不连接仪器也能产生 8 通道数据并显示 ScottPlot 趋势。
- 10 类工作模式入口：定值、列表、任意波、序列、驻留、正弦扫频、电池模拟、充电、放电、电池序列。
- 每通道独立趋势缓存、输出控制、曲线设置、浅/深主题及中/英文主导航。
- TCP SCPI、NI-VISA、产品驱动、SQLite、日志和 CSV/PDF 服务已分层保留。

详细完成度见 [UI 实现状态](docs/UI_IMPLEMENTATION_STATUS.md)。设计映射见 [Open Design 页面映射](docs/OPEN_DESIGN_PAGE_MAP.md)。

## 在 macOS 克隆并运行

建议把远程仓库克隆到不带前导连字符的本地目录：

```bash
git clone https://github.com/houhouoch/-UDP3900_Host_computer.git UDP3900-Host-Computer
cd UDP3900-Host-Computer
chmod +x scripts/bootstrap-macos.sh scripts/publish-macos.sh
./scripts/bootstrap-macos.sh
./.dotnet/dotnet run --project src/PVNext.App/PVNext.App.csproj
```

脚本会按 `global.json` 安装仓库私有的 .NET SDK，并完成锁定依赖还原、Release 构建和测试。Apple Silicon 使用 `osx-arm64`，Intel Mac 使用 `osx-x64`。

## 在 Windows 构建

```powershell
cd D:\ITECH\PVNext
.\.dotnet\dotnet.exe restore PVNext.sln --locked-mode
.\.dotnet\dotnet.exe build PVNext.sln
.\.dotnet\dotnet.exe test PVNext.sln
.\.dotnet\dotnet.exe run --project .\src\PVNext.App\PVNext.App.csproj
```

Windows 发布与 UI 冒烟测试：

```powershell
pwsh -NoProfile -File .\scripts\run-ui-smoke.ps1
pwsh -NoProfile -File .\scripts\publish.ps1
```

## 平台与硬件边界

| 能力 | Windows | macOS | 说明 |
|---|---:|---:|---|
| Avalonia UI / Mock | 支持 | 支持 | 日常 UI 和协议开发首选 |
| TCP/SCPI | 支持 | 支持 | 仪器提供网络接口时可直接连接 |
| SQLite / 日志 / CSV | 支持 | 支持 | 用户数据存入系统应用数据目录 |
| NI-VISA | 支持 | 当前不作为 Mac 路径 | 目标 Windows 机需安装 NI-VISA 运行时 |
| 当前 CANalyst-II / ControlCAN | 支持 | 不支持直接加载 | 只有 Windows 驱动和 DLL |
| Mac 原生 CAN | 可扩展 | 可扩展 | 需使用带 macOS 驱动/API 的 USB-CAN，或 SLCAN/SocketCAN 网关 |

因此，Mac 可以直接开发和运行 UI、Mock 与 TCP。若继续使用现有 CANalyst-II，可让 Windows 设备作为 CAN 网关，Mac 通过 TCP 访问；若要求 Mac 直接接 CAN 总线，应更换为提供 macOS SDK、串口 SLCAN 或网络 API 的适配器。Avalonia 跨平台不等于厂商驱动也跨平台。

## 架构

```text
PVNext.App            Avalonia UI / MVVM
       ↓
PVNext.Core           领域模型和接口，不依赖操作系统
       ↓
PVNext.Product        UDP3900/PVNext 产品命令
       ↓
PVNext.Infrastructure TCP、NI-VISA、SQLite、日志、报告
PVNext.Simulator      无硬件模拟会话
```

UI 不直接调用 Socket、VISA 或未来的 CAN SDK。平台相关通信必须放在基础设施适配器中，并通过接口注入，这样 Mac 与 Windows 可以共享页面和业务逻辑。

## macOS 发布

```bash
./scripts/publish-macos.sh
```

输出位于 `artifacts/publish/osx-arm64` 或 `artifacts/publish/osx-x64`。该本地构建未进行 Apple Developer 签名与公证，不应直接作为公开安装包分发。

## 数据目录

- Windows：`%LOCALAPPDATA%\ITECH\PVNext`
- macOS：`~/Library/Application Support/ITECH/PVNext`

其中包含 SQLite 数据库、默认计划、报告和滚动日志。真实 NI-VISA、真实 CAN 和物理输出必须分别做硬件验证；Mock、构建通过或发送函数返回成功都不代表仪器已实际执行。

## 许可证

仓库当前没有附加开源许可证。公开可见不代表自动授予复制、修改或分发权；如计划让外部人员协作，应由仓库所有者明确选择并添加 `LICENSE`。
