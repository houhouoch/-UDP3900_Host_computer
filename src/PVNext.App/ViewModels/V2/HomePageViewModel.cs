using System.Collections.ObjectModel;
using Avalonia.Threading;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using PVNext.App.Models.V2;
using PVNext.App.Services.V2;

namespace PVNext.App.ViewModels.V2;

public sealed partial class HomePageViewModel : PageViewModel, IAsyncDisposable
{
    private const int MaximumTrendPoints = 3_600;
    private readonly IDeviceService _deviceService;
    private readonly ITrendExportService _trendExporter;
    private readonly Dictionary<int, List<TrendSample>> _trendBuffers = [];
    private readonly Dictionary<int, DateTimeOffset> _recordStart = [];
    private readonly Dictionary<int, bool> _outputStates = [];

    public HomePageViewModel(IDeviceService deviceService, ITrendExportService trendExporter) : base("home", "首页")
    {
        _deviceService = deviceService;
        _trendExporter = trendExporter;
        Channels = new ObservableCollection<ChannelDescriptor>(deviceService.Channels);
        foreach (var channel in Channels)
        {
            _trendBuffers[channel.Number] = [];
            _recordStart[channel.Number] = DateTimeOffset.UtcNow;
            _outputStates[channel.Number] = false;
        }
        SelectedChannel = Channels[0];

        OperatingModes =
        [
            new("fixed", "固定模式", "Fixed", "▣"),
            new("list", "列表", "List", "☷"),
            new("arbitrary", "任意波", "Arbitrary", "∿"),
            new("sequence", "序列", "Sequence", "≋"),
            new("dwell", "恒定驻留", "Dwell", "⌁"),
            new("sineSweep", "正弦波扫描", "Sine sweep", "⌇"),
            new("batterySim", "电池模拟", "Battery simulation", "▤"),
            new("batteryCharge", "电池充电", "Battery charge", "⇥"),
            new("batteryDischarge", "电池放电", "Battery discharge", "⇤"),
            new("batterySequence", "电池序列", "Battery sequence", "↔")
        ];
        SelectedMode = OperatingModes[0];
        _deviceService.TelemetryReceived += OnTelemetryReceived;
    }

    public event EventHandler? TrendChanged;

    public event EventHandler? ResetViewRequested;

    public event Action<string>? ExportImageRequested;

    public ObservableCollection<ChannelDescriptor> Channels { get; }

    public IReadOnlyList<OperatingModeItem> OperatingModes { get; }

    public IReadOnlyList<DeviceTransportKind> TransportKinds { get; } = Enum.GetValues<DeviceTransportKind>();

    [ObservableProperty]
    public partial ChannelDescriptor SelectedChannel { get; set; }

    [ObservableProperty]
    public partial OperatingModeItem SelectedMode { get; set; }

    [ObservableProperty]
    public partial DeviceTransportKind SelectedTransport { get; set; } = DeviceTransportKind.Mock;

    [ObservableProperty]
    public partial string ResourceAddress { get; set; } = "SIM::PVNEXT";

    [ObservableProperty]
    public partial bool IsConnected { get; set; }

    [ObservableProperty]
    public partial bool IsOutputEnabled { get; set; }

    [ObservableProperty]
    public partial bool ShowTrend { get; set; } = true;

    [ObservableProperty]
    public partial bool IsCurveSettingsOpen { get; set; }

    [ObservableProperty]
    public partial bool IsModeEditorOpen { get; set; }

    [ObservableProperty]
    public partial double Voltage { get; set; }

    [ObservableProperty]
    public partial double Current { get; set; }

    [ObservableProperty]
    public partial double Power { get; set; }

    [ObservableProperty]
    public partial double Energy { get; set; }

    [ObservableProperty]
    public partial string ConnectionStatus { get; set; } = "未连接";

    [ObservableProperty]
    public partial string StatusMessage { get; set; } = "Mock 模式可直接运行";

    [ObservableProperty]
    public partial string EditorTitle { get; set; } = "工作模式编辑";

    [ObservableProperty]
    public partial bool ShowVoltage { get; set; } = true;

    [ObservableProperty]
    public partial bool ShowCurrent { get; set; } = true;

    [ObservableProperty]
    public partial bool ShowPower { get; set; } = true;

    [ObservableProperty]
    public partial bool VoltageUsesY2 { get; set; }

    [ObservableProperty]
    public partial bool CurrentUsesY2 { get; set; }

    [ObservableProperty]
    public partial bool PowerUsesY2 { get; set; } = true;

    [ObservableProperty]
    public partial double VoltageSetpoint { get; set; } = 12;

    [ObservableProperty]
    public partial double CurrentPositiveLimit { get; set; } = 20.4;

    [ObservableProperty]
    public partial double CurrentNegativeLimit { get; set; } = -20.4;

    [ObservableProperty]
    public partial double PowerLimit { get; set; } = 510;

    [ObservableProperty]
    public partial double PositiveSlewRate { get; set; } = 12;

    [ObservableProperty]
    public partial double NegativeSlewRate { get; set; } = 10;

    public int TrendPointCount => _trendBuffers[SelectedChannel.Number].Count;

    public string OutputButtonText => IsOutputEnabled ? "输出关闭" : "输出开启";

    public string RecordingElapsed
    {
        get
        {
            var elapsed = DateTimeOffset.UtcNow - _recordStart[SelectedChannel.Number];
            return $"{(int)elapsed.TotalHours:00}:{elapsed.Minutes:00}:{elapsed.Seconds:00}";
        }
    }

    public async Task InitializeAsync()
    {
        await ConnectAsync().ConfigureAwait(true);
    }

    [RelayCommand]
    private async Task ConnectAsync()
    {
        ConnectionStatus = "连接中";
        try
        {
            await _deviceService.ConnectAsync(new DeviceConnectionOptions(SelectedTransport, ResourceAddress));
            IsConnected = true;
            ConnectionStatus = _deviceService.IsMock ? "Mock 已连接" : "设备已连接";
            StatusMessage = _deviceService.IsMock ? "模拟数据服务运行中" : "真实设备监测运行中";
        }
        catch (Exception exception)
        {
            IsConnected = false;
            ConnectionStatus = "连接异常";
            StatusMessage = exception.Message;
        }
    }

    [RelayCommand]
    private async Task DisconnectAsync()
    {
        await _deviceService.DisconnectAsync();
        IsConnected = false;
        ConnectionStatus = "未连接";
        IsOutputEnabled = false;
    }

    [RelayCommand]
    private void SelectChannel(ChannelDescriptor channel)
    {
        SelectedChannel = channel;
        OnPropertyChanged(nameof(TrendPointCount));
        OnPropertyChanged(nameof(RecordingElapsed));
        TrendChanged?.Invoke(this, EventArgs.Empty);
    }

    [RelayCommand]
    private void SelectMode(OperatingModeItem mode)
    {
        SelectedMode = mode;
        StatusMessage = $"已切换到{mode.ChineseName}";
    }

    [RelayCommand]
    private async Task ToggleOutputAsync()
    {
        var next = !IsOutputEnabled;
        await _deviceService.SetOutputAsync(SelectedChannel.Number, next);
        _outputStates[SelectedChannel.Number] = next;
        IsOutputEnabled = next;
        StatusMessage = next ? "输出已开启，趋势继续记录" : "输出已关闭，待机数据仍持续记录";
    }

    [RelayCommand]
    private async Task EmergencyStopAsync()
    {
        if (IsOutputEnabled)
        {
            await _deviceService.SetOutputAsync(SelectedChannel.Number, false);
            _outputStates[SelectedChannel.Number] = false;
            IsOutputEnabled = false;
        }

        StatusMessage = "紧急停止已执行，当前通道输出关闭";
    }

    [RelayCommand]
    private void ToggleTrend() => ShowTrend = !ShowTrend;

    [RelayCommand]
    private void OpenCurveSettings() => IsCurveSettingsOpen = true;

    [RelayCommand]
    private void CloseCurveSettings() => IsCurveSettingsOpen = false;

    [RelayCommand]
    private void OpenModeEditor()
    {
        EditorTitle = $"{SelectedMode.ChineseName} · CH{SelectedChannel.Number:00}";
        IsModeEditorOpen = true;
    }

    [RelayCommand]
    private void CloseModeEditor() => IsModeEditorOpen = false;

    [RelayCommand]
    private void ClearTrend()
    {
        _trendBuffers[SelectedChannel.Number].Clear();
        _recordStart[SelectedChannel.Number] = DateTimeOffset.UtcNow;
        OnPropertyChanged(nameof(TrendPointCount));
        OnPropertyChanged(nameof(RecordingElapsed));
        TrendChanged?.Invoke(this, EventArgs.Empty);
    }

    [RelayCommand]
    private void PreviousChannel() => MoveChannel(-1);

    [RelayCommand]
    private void NextChannel() => MoveChannel(1);

    [RelayCommand]
    private void ResetView() => ResetViewRequested?.Invoke(this, EventArgs.Empty);

    [RelayCommand]
    private async Task ExportTrendAsync()
    {
        var path = await _trendExporter.ExportCsvAsync(SelectedChannel.Number, GetTrendSnapshot());
        StatusMessage = $"趋势数据已导出：{path}";
    }

    [RelayCommand]
    private void ExportImage() => ExportImageRequested?.Invoke(_trendExporter.CreateImagePath(SelectedChannel.Number));

    public void NotifyImageExported(string path) => StatusMessage = $"趋势图片已导出：{path}";

    private void MoveChannel(int offset)
    {
        var index = Channels.IndexOf(SelectedChannel);
        var next = (index + offset + Channels.Count) % Channels.Count;
        SelectedChannel = Channels[next];
        TrendChanged?.Invoke(this, EventArgs.Empty);
    }

    public IReadOnlyList<TrendSample> GetTrendSnapshot(int? channel = null)
    {
        var source = _trendBuffers[channel ?? SelectedChannel.Number];
        lock (source)
        {
            return source.ToArray();
        }
    }

    private void OnTelemetryReceived(object? sender, ChannelTelemetry telemetry)
    {
        var source = _trendBuffers[telemetry.Channel];
        lock (source)
        {
            source.Add(new TrendSample(
                (telemetry.Timestamp - _recordStart[telemetry.Channel]).TotalSeconds,
                telemetry.Voltage,
                telemetry.Current,
                telemetry.Power));
            if (source.Count > MaximumTrendPoints)
            {
                source.RemoveRange(0, source.Count - MaximumTrendPoints);
            }
        }

        if (telemetry.Channel != SelectedChannel.Number)
        {
            return;
        }

        Dispatcher.UIThread.Post(() =>
        {
            Voltage = telemetry.Voltage;
            Current = telemetry.Current;
            Power = telemetry.Power;
            Energy = telemetry.Energy;
            OnPropertyChanged(nameof(TrendPointCount));
            OnPropertyChanged(nameof(RecordingElapsed));
            TrendChanged?.Invoke(this, EventArgs.Empty);
        });
    }

    partial void OnSelectedTransportChanged(DeviceTransportKind value)
    {
        ResourceAddress = value switch
        {
            DeviceTransportKind.Mock => "SIM::PVNEXT",
            DeviceTransportKind.Tcp => "192.168.1.100:5025",
            DeviceTransportKind.Visa => "USB0::0x0000::0x0000::INSTR",
            _ => string.Empty
        };
    }

    partial void OnSelectedChannelChanged(ChannelDescriptor value)
    {
        IsOutputEnabled = _outputStates[value.Number];
        OnPropertyChanged(nameof(TrendPointCount));
        OnPropertyChanged(nameof(RecordingElapsed));
    }

    partial void OnIsOutputEnabledChanged(bool value) => OnPropertyChanged(nameof(OutputButtonText));

    public async ValueTask DisposeAsync()
    {
        _deviceService.TelemetryReceived -= OnTelemetryReceived;
        await _deviceService.DisposeAsync();
    }
}
