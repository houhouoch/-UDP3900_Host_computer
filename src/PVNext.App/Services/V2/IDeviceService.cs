using PVNext.App.Models.V2;

namespace PVNext.App.Services.V2;

public interface IDeviceService : IAsyncDisposable
{
    event EventHandler<ChannelTelemetry>? TelemetryReceived;

    bool IsConnected { get; }

    bool IsMock { get; }

    IReadOnlyList<ChannelDescriptor> Channels { get; }

    Task ConnectAsync(DeviceConnectionOptions options, CancellationToken cancellationToken = default);

    Task DisconnectAsync(CancellationToken cancellationToken = default);

    Task SetOutputAsync(int channel, bool enabled, CancellationToken cancellationToken = default);
}
