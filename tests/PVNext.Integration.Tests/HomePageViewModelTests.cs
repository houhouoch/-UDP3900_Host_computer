using PVNext.App.Models.V2;
using PVNext.App.Services.V2;
using PVNext.App.ViewModels.V2;

namespace PVNext.Integration.Tests;

public sealed class HomePageViewModelTests
{
    [Fact]
    public void ConstructorInitializesEightChannelsAndFirstSelection()
    {
        var viewModel = CreateViewModel();

        Assert.Equal(8, viewModel.Channels.Count);
        Assert.Equal(1, viewModel.SelectedChannel.Number);
        Assert.Equal("固定模式", viewModel.SelectedMode.ChineseName);
    }

    [Fact]
    public void ChannelNavigationWrapsWithoutClearingSelectionState()
    {
        var viewModel = CreateViewModel();

        viewModel.PreviousChannelCommand.Execute(null);
        Assert.Equal(8, viewModel.SelectedChannel.Number);

        viewModel.NextChannelCommand.Execute(null);
        Assert.Equal(1, viewModel.SelectedChannel.Number);
    }

    private static HomePageViewModel CreateViewModel() =>
        new(new StubDeviceService(), new StubTrendExporter());

    private sealed class StubDeviceService : IDeviceService
    {
        public event EventHandler<ChannelTelemetry>? TelemetryReceived
        {
            add { }
            remove { }
        }

        public bool IsConnected { get; private set; }

        public bool IsMock => true;

        public IReadOnlyList<ChannelDescriptor> Channels { get; } =
            Enumerable.Range(1, 8).Select(number => new ChannelDescriptor(number, "Mock", "SIM")).ToArray();

        public Task ConnectAsync(DeviceConnectionOptions options, CancellationToken cancellationToken = default)
        {
            IsConnected = true;
            return Task.CompletedTask;
        }

        public Task DisconnectAsync(CancellationToken cancellationToken = default)
        {
            IsConnected = false;
            return Task.CompletedTask;
        }

        public Task SetOutputAsync(int channel, bool enabled, CancellationToken cancellationToken = default) =>
            Task.CompletedTask;

        public ValueTask DisposeAsync() => ValueTask.CompletedTask;
    }

    private sealed class StubTrendExporter : ITrendExportService
    {
        public Task<string> ExportCsvAsync(int channel, IReadOnlyList<TrendSample> samples, CancellationToken cancellationToken = default) =>
            Task.FromResult("trend.csv");

        public string CreateImagePath(int channel) => "trend.png";
    }
}
