# UNI-T PVNext Control

PVNext 是面向 Windows 10/11 x64 的多通道仪器上位机，采用 C#、.NET 10、Avalonia 12 和 MVVM。当前默认界面按照最新 Open Design 的页面结构重新实现，旧项目仅提供通信、持久化、日志和报告等底层能力。

## 当前可运行内容

- 8 个一级页面：首页、配置、保护、示波、记录仪、系统、能量、功率分析。
- 左侧 8 通道设备列表、Mock/TCP/NI-VISA 传输选择与连接状态。
- Mock 模式无需仪器即可持续产生 8 通道数据并显示 ScottPlot 趋势。
- 每通道独立保存趋势；切换通道不会清空历史；输出关闭时后台仍记录待机数据。
- 首页工作模式、输出控制、曲线设置和工作模式编辑浮层。
- 浅色/深色主题以及中文/英文主导航。
- 旧工程的 TCP SCPI、NI-VISA、产品驱动、SQLite、日志、CSV/PDF 服务仍保留并可继续接入新版 ViewModel。

实现状态和边界见 [UI_IMPLEMENTATION_STATUS](docs/UI_IMPLEMENTATION_STATUS.md)，设计映射见 [OPEN_DESIGN_PAGE_MAP](docs/OPEN_DESIGN_PAGE_MAP.md)，旧工程复用分类见 [OLD_PROJECT_REUSE_MAP](docs/OLD_PROJECT_REUSE_MAP.md)。

## 在 VS Code 打开

```powershell
cd D:\ITECH\PVNext
code .
```

项目使用仓库内的 .NET 10 SDK，不要求安装 Visual Studio。VS Code 中可以执行：

- `PVNext: Build`
- `PVNext: Test`
- `PVNext: Run Simulator UI`
- `PVNext: Publish win-x64`

## 命令行构建和启动

```powershell
cd D:\ITECH\PVNext
.\.dotnet\dotnet.exe restore PVNext.sln
.\.dotnet\dotnet.exe build PVNext.sln
.\.dotnet\dotnet.exe test PVNext.sln
.\.dotnet\dotnet.exe run --project .\src\PVNext.App\PVNext.App.csproj
```

Mock 是默认连接。程序启动后可以直接切换通道、开启输出、查看趋势和进入其他页面。

## 验证和发布

```powershell
pwsh -NoProfile -File .\scripts\run-ui-smoke.ps1
pwsh -NoProfile -File .\scripts\capture-ui.ps1
pwsh -NoProfile -File .\scripts\publish.ps1
```

用户数据保存在 `%LOCALAPPDATA%\ITECH\PVNext`：

- `data\pvnext.db`
- `plans\default-plan.json`
- `reports\*.csv`、`*.pdf`
- `logs\pvnext-*.log`

NI-VISA 真实连接需要目标电脑安装 NI-VISA 运行时，并且资源可由 NI MAX 识别。Mock 验证不代表真实仪器已经通过验证。
