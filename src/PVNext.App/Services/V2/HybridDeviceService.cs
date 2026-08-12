using PVNext.App.Models.V2;
using PVNext.Core.Instrumentation;
using PVNext.Infrastructure.Communication;
using PVNext.Simulator;

namespace PVNext.App.Services.V2;

public sealed class HybridDeviceService(IDeviceDriver deviceDriver) : IDeviceService
{
    private readonly object _gate = new();
    private readonly bool[] _outputs = new bool[8];
    private CancellationTokenSource? _monitorCancellation;
    private Task? _monitorTask;
    private IInstrumentSession? _session;
    private DateTimeOffset _startedAt;

    public event EventHandler<ChannelTelemetry>? TelemetryReceived;

    public bool IsConnected { get; private set; }

    public bool IsMock { get; private set; } = true;

    public IReadOnlyList<ChannelDescriptor> Channels { get; } =
    [
        new(1, "双极源 (PS2Q)", "IT27300"),
        new(2, "单向电源", "IT-N6900"),
        new(3, "电子负载", "IT8900"),
        new(4, "双向电源", "IT6000C"),
        new(5, "单向电源", "IT-N6900"),
        new(6, "电子负载", "IT8900", false),
        new(7, "双极源 (PS2Q)", "IT27300"),
        new(8, "双向电源", "IT6000C")
    ];

    public async Task ConnectAsync(DeviceConnectionOptions options, CancellationToken cancellationToken = default)
    {
        await DisconnectAsync(cancellationToken).ConfigureAwait(false);
        IsMock = options.Transport == DeviceTransportKind.Mock;
        if (!IsMock)
        {
            _session = options.Transport switch
            {
                DeviceTransportKind.Tcp => new TcpScpiSession(),
                DeviceTransportKind.Visa => new NiVisaSession(),
                _ => new SimulatedInstrumentSession()
            };
            var transport = options.Transport == DeviceTransportKind.Tcp ? TransportKind.Tcp : TransportKind.Visa;
            await _session.OpenAsync(
                new ResourceDescriptor(transport, options.ResourceAddress, options.TimeoutMilliseconds),
                cancellationToken).ConfigureAwait(false);
            await deviceDriver.IdentifyAsync(_session, cancellationToken).ConfigureAwait(false);
        }

        IsConnected = true;
        _startedAt = DateTimeOffset.UtcNow;
        _monitorCancellation = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
        _monitorTask = MonitorAsync(_monitorCancellation.Token);
    }

    public async Task DisconnectAsync(CancellationToken cancellationToken = default)
    {
        if (_monitorCancellation is not null)
        {
            await _monitorCancellation.CancelAsync().ConfigureAwait(false);
            if (_monitorTask is not null)
            {
                try
                {
                    await _monitorTask.ConfigureAwait(false);
                }
                catch (OperationCanceledException)
                {
                }
            }
            _monitorCancellation.Dispose();
            _monitorCancellation = null;
            _monitorTask = null;
        }

        if (_session is not null)
        {
            await _session.DisposeAsync().ConfigureAwait(false);
            _session = null;
        }

        IsConnected = false;
    }

    public async Task SetOutputAsync(int channel, bool enabled, CancellationToken cancellationToken = default)
    {
        if (channel is < 1 or > 8)
        {
            throw new ArgumentOutOfRangeException(nameof(channel));
        }

        lock (_gate)
        {
            _outputs[channel - 1] = enabled;
        }

        if (!IsMock && _session is not null)
        {
            await _session.WriteAsync(enabled ? "OUTP ON" : "OUTP OFF", cancellationToken)
                .ConfigureAwait(false);
        }
    }

    private async Task MonitorAsync(CancellationToken cancellationToken)
    {
        using var timer = new PeriodicTimer(TimeSpan.FromMilliseconds(200));
        while (await timer.WaitForNextTickAsync(cancellationToken).ConfigureAwait(false))
        {
            if (IsMock)
            {
                PublishMockTelemetry();
            }
            else if (_session is not null && _session.IsConnected)
            {
                var snapshot = await deviceDriver.ReadStateAsync(_session, cancellationToken).ConfigureAwait(false);
                var output = GetOutput(1);
                TelemetryReceived?.Invoke(this, new ChannelTelemetry(
                    1,
                    snapshot.Timestamp,
                    output ? snapshot.Voltage : 0,
                    output ? snapshot.Current : 0,
                    output ? snapshot.Voltage * snapshot.Current : 0,
                    0,
                    output));
            }
        }
    }

    private void PublishMockTelemetry()
    {
        var now = DateTimeOffset.UtcNow;
        var seconds = (now - _startedAt).TotalSeconds;
        foreach (var channel in Channels)
        {
            var output = GetOutput(channel.Number);
            var voltage = output ? 12 + channel.Number * 1.5 + Math.Sin(seconds * .72 + channel.Number) * .18 : 0;
            var current = output ? 1.2 + channel.Number * .16 + Math.Cos(seconds * .48 + channel.Number) * .04 : 0;
            var power = voltage * current;
            TelemetryReceived?.Invoke(this, new ChannelTelemetry(
                channel.Number,
                now,
                voltage,
                current,
                power,
                power * seconds / 3600,
                output,
                channel.Number == 6));
        }
    }

    private bool GetOutput(int channel)
    {
        lock (_gate)
        {
            return _outputs[channel - 1];
        }
    }

    public async ValueTask DisposeAsync()
    {
        await DisconnectAsync().ConfigureAwait(false);
    }
}
