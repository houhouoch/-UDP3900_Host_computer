# macOS 开发指南

## 1. 可行性结论

Mac 可以直接继续开发和运行 PVNext 的 Avalonia UI、业务逻辑、Mock 模拟器、TCP/SCPI、SQLite、日志和大部分报告功能。现有 CANalyst-II 的 Windows USB 驱动和 `ControlCAN.dll` 不能被 macOS 直接加载；这部分必须通过 Windows 网关或更换 Mac 兼容 CAN 适配器解决。

## 2. 首次安装

适用于 Apple Silicon (`arm64`) 和 Intel (`x86_64`)：

```bash
git clone https://github.com/houhouoch/-UDP3900_Host_computer.git UDP3900-Host-Computer
cd UDP3900-Host-Computer
chmod +x scripts/bootstrap-macos.sh scripts/publish-macos.sh
./scripts/bootstrap-macos.sh
```

引导脚本读取 `global.json`，把匹配架构的 .NET 10 SDK 安装到仓库的 `.dotnet` 目录，并执行：

```text
restore --locked-mode -> Release build -> Release test
```

SDK 不会写入系统目录。删除本地克隆即可移除该仓库私有 SDK。

## 3. 使用 Mock 启动

```bash
./.dotnet/dotnet run --project src/PVNext.App/PVNext.App.csproj
```

Mock 是默认传输方式，不需要接入仪器。先用它完成页面、ViewModel、状态机、趋势和协议编码测试，再进入实机验证。

运行数据位于：

```text
~/Library/Application Support/ITECH/PVNext
```

## 4. 常用命令

```bash
./.dotnet/dotnet restore PVNext.sln --locked-mode
./.dotnet/dotnet build PVNext.sln --configuration Release --no-restore
./.dotnet/dotnet test PVNext.sln --configuration Release --no-build
./.dotnet/dotnet list PVNext.sln package --vulnerable --include-transitive
./scripts/publish-macos.sh
```

VS Code 的 Restore、Build、Test、Run Simulator UI 和 Publish macOS 任务已提供 macOS 命令。打开仓库目录而不是单独打开某个 `.csproj`，这样 `global.json`、集中包版本和工程规则会同时生效。

## 5. Mac 与仪器通信方案

优先级建议：

1. **仪器原生 TCP/SCPI**：Mac 直接连接仪器 IP；无需 USB 驱动，是维护成本最低的路径。
2. **Mac 兼容 USB-CAN**：采购前确认厂商明确提供 macOS arm64 驱动和 C/.NET API，或设备实现标准 USB CDC 串口 SLCAN。
3. **网络 CAN 网关**：采购以太网/Wi-Fi CAN 网关，Mac 通过 TCP/UDP/WebSocket 调用。
4. **保留 CANalyst-II**：Windows 小主机连接分析仪，运行只负责 CAN 收发的 TCP 网关；Mac 上位机连接网关。

不建议让 Avalonia UI 直接 P/Invoke 任意厂商 DLL。新增 CAN 时采用如下边界：

```csharp
public interface ICanAdapter : IAsyncDisposable
{
    Task OpenAsync(CanChannelOptions options, CancellationToken cancellationToken);
    Task SendAsync(CanFrame frame, CancellationToken cancellationToken);
    IAsyncEnumerable<CanFrame> ReceiveAsync(CancellationToken cancellationToken);
}
```

建议适配器：

- `FakeCanAdapter`：Windows/macOS 自动测试。
- `ControlCanAdapter`：Windows 专用，在内部调用 `ControlCAN.dll`。
- `SlcanAdapter`：通过跨平台串口与 SLCAN 设备通信。
- `RemoteCanAdapter`：通过 TCP 连接 Windows 或网络 CAN 网关。

协议编码和 ACK 状态机放在 `PVNext.Product`，不要放进上述平台适配器。这样更换 CAN 硬件不会重写页面和 UDP3900 协议逻辑。

## 6. 发布限制

`scripts/publish-macos.sh` 会按本机架构生成 self-contained 单文件输出：

```text
artifacts/publish/osx-arm64
artifacts/publish/osx-x64
```

该输出适合本机开发测试，尚未签名、公证或封装为 `.app/.dmg`。对外分发前还需 Apple Developer ID、Hardened Runtime、代码签名、公证和安装包验证；这些凭据不得提交 Git。

## 7. 验证边界

- GitHub 的 macOS CI 证明代码能在所选 macOS runner 上还原、编译和执行自动测试。
- Mock 证明上位机内部状态与模拟协议路径，不证明真实仪器工作。
- `SendAsync` 成功只证明调用/写入完成，不等于收到 DSP/设备 ACK。
- ACK 也不自动证明输出端产生了正确物理电压/电流；需要状态读回和安全实测。
- 每次实机结论要记录 Mac 型号/架构、macOS 版本、适配器型号、驱动/固件、波特率、终端电阻和测试日期。
