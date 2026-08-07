using System.Collections.ObjectModel;
using System.Globalization;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Microsoft.Extensions.Logging;
using PVNext.Core.Instrumentation;
using PVNext.Core.Reporting;
using PVNext.Core.Security;
using PVNext.Core.Testing;
using PVNext.Infrastructure;
using PVNext.Infrastructure.Communication;
using PVNext.Simulator;

namespace PVNext.App.ViewModels;

public partial class MainViewModel : ViewModelBase, IAsyncDisposable
{
    private readonly IRunRepository _runRepository;
    private readonly IRunReportExporter _reportExporter;
    private readonly IDeviceDriver _deviceDriver;
    private readonly RuntimePaths _paths;
    private readonly ILogger<MainViewModel> _logger;
    private IInstrumentSession? _session;
    private CancellationTokenSource? _runCancellation;
    private CancellationTokenSource? _monitorCancellation;
    private Task? _monitorTask;
    private TestPlan _plan = TestPlan.CreateDemo();

    public MainViewModel(
        IRunRepository runRepository,
        IRunReportExporter reportExporter,
        IDeviceDriver deviceDriver,
        RuntimePaths paths,
        ILogger<MainViewModel> logger)
    {
        _runRepository = runRepository;
        _reportExporter = reportExporter;
        _deviceDriver = deviceDriver;
        _paths = paths;
        _logger = logger;
        ReplaceSteps(_plan.Steps);
    }

    public event EventHandler<MeasurementRecord>? MeasurementReceived;

    public IReadOnlyList<TransportKind> TransportKinds { get; } = Enum.GetValues<TransportKind>();

    public IReadOnlyList<TestStepKind> StepKinds { get; } = Enum.GetValues<TestStepKind>();

    public IReadOnlyList<UserRole> Roles { get; } = Enum.GetValues<UserRole>();

    public ObservableCollection<TestStepDefinition> Steps { get; } = [];

    public ObservableCollection<StepResult> StepResults { get; } = [];

    public ObservableCollection<string> ConsoleEntries { get; } = [];

    [ObservableProperty]
    public partial TransportKind SelectedTransport { get; set; } = TransportKind.Simulator;

    [ObservableProperty]
    public partial string ResourceAddress { get; set; } = "SIM::PVNEXT";

    [ObservableProperty]
    public partial UserRole SelectedRole { get; set; } = UserRole.Engineer;

    [ObservableProperty]
    public partial bool IsConnected { get; set; }

    [ObservableProperty]
    public partial bool IsRunning { get; set; }

    [ObservableProperty]
    public partial string ConnectionStatus { get; set; } = "OFFLINE";

    [ObservableProperty]
    public partial string DeviceIdentity { get; set; } = "No instrument connected";

    [ObservableProperty]
    public partial string CurrentStep { get; set; } = "Ready";

    [ObservableProperty]
    public partial double RunProgress { get; set; }

    [ObservableProperty]
    public partial string RunResult { get; set; } = "NOT RUN";

    [ObservableProperty]
    public partial double LastVoltage { get; set; }

    [ObservableProperty]
    public partial double LastCurrent { get; set; }

    [ObservableProperty]
    public partial string ManualCommand { get; set; } = "*IDN?";

    [ObservableProperty]
    public partial string StatusMessage { get; set; } = "Simulator-ready workspace";

    [ObservableProperty]
    public partial TestStepDefinition? SelectedStep { get; set; }

    public bool IsEngineerMode => SelectedRole is UserRole.Engineer or UserRole.Administrator;

    public bool IsOperatorMode => SelectedRole == UserRole.Operator;

    public bool CanEditPlan => RolePolicy.IsAllowed(SelectedRole, AppCapability.EditPlan);

    public async Task InitializeAsync()
    {
        try
        {
            await _runRepository.InitializeAsync().ConfigureAwait(true);
            if (File.Exists(_paths.DefaultPlanPath))
            {
                _plan = await TestPlanSerializer.LoadAsync(_paths.DefaultPlanPath).ConfigureAwait(true);
                ReplaceSteps(_plan.Steps);
                StatusMessage = $"Loaded plan: {_plan.Name} Rev {_plan.Revision}";
            }
            else
            {
                await TestPlanSerializer.SaveAsync(_paths.DefaultPlanPath, _plan).ConfigureAwait(true);
            }
        }
        catch (Exception exception)
        {
            LogInitializationFailed(exception);
            StatusMessage = $"Initialization warning: {exception.Message}";
        }
    }

    [RelayCommand(CanExecute = nameof(CanConnect))]
    private async Task ConnectAsync()
    {
        try
        {
            await DisposeSessionAsync().ConfigureAwait(true);
            _session = CreateSession(SelectedTransport);
            var resource = CreateResource();
            await _session.OpenAsync(resource).ConfigureAwait(true);
            var identity = await _deviceDriver.IdentifyAsync(_session).ConfigureAwait(true);
            DeviceIdentity = identity.ToString();
            IsConnected = true;
            ConnectionStatus = "CONNECTED";
            StatusMessage = $"Connected to {_session.ResourceName}";
            ConsoleEntries.Insert(0, $"{DateTime.Now:HH:mm:ss}  << {DeviceIdentity}");
            LogConnected(_session.ResourceName, DeviceIdentity);
            StartMonitor();
        }
        catch (Exception exception)
        {
            await DisposeSessionAsync().ConfigureAwait(true);
            ConnectionStatus = "FAULT";
            StatusMessage = exception.Message;
            ConsoleEntries.Insert(0, $"{DateTime.Now:HH:mm:ss}  ERROR {exception.Message}");
            LogConnectionFailed(exception);
        }
    }

    private bool CanConnect() => !IsRunning;

    [RelayCommand(CanExecute = nameof(CanDisconnect))]
    private async Task DisconnectAsync()
    {
        await DisposeSessionAsync().ConfigureAwait(true);
        StatusMessage = "Instrument disconnected";
    }

    private bool CanDisconnect() => IsConnected && !IsRunning;

    [RelayCommand(CanExecute = nameof(CanSendManualCommand))]
    private async Task SendManualCommandAsync()
    {
        if (_session is null || string.IsNullOrWhiteSpace(ManualCommand))
        {
            return;
        }

        var command = ManualCommand.Trim();
        try
        {
            ConsoleEntries.Insert(0, $"{DateTime.Now:HH:mm:ss}  >> {command}");
            if (command.EndsWith('?'))
            {
                var response = await _session.QueryAsync(command).ConfigureAwait(true);
                ConsoleEntries.Insert(0, $"{DateTime.Now:HH:mm:ss}  << {response}");
            }
            else
            {
                await _session.WriteAsync(command).ConfigureAwait(true);
                ConsoleEntries.Insert(0, $"{DateTime.Now:HH:mm:ss}  OK");
            }
        }
        catch (Exception exception)
        {
            ConsoleEntries.Insert(0, $"{DateTime.Now:HH:mm:ss}  ERROR {exception.Message}");
            StatusMessage = exception.Message;
        }
    }

    private bool CanSendManualCommand() => IsConnected
        && !IsRunning
        && RolePolicy.IsAllowed(SelectedRole, AppCapability.SendManualCommand);

    [RelayCommand(CanExecute = nameof(CanRun))]
    private async Task RunAsync()
    {
        if (!IsConnected)
        {
            await ConnectAsync().ConfigureAwait(true);
        }

        if (_session is null || !IsConnected)
        {
            return;
        }

        IsRunning = true;
        RunResult = "RUNNING";
        RunProgress = 0;
        StepResults.Clear();
        _runCancellation = new CancellationTokenSource();
        SyncPlanFromEditor();

        try
        {
            await TestPlanSerializer.SaveAsync(_paths.DefaultPlanPath, _plan, _runCancellation.Token)
                .ConfigureAwait(true);
            var progress = new Progress<TestExecutionEvent>(HandleProgress);
            var engine = new TestEngine();
            var run = await engine.RunAsync(
                _plan,
                _session,
                SelectedRole.ToString(),
                progress,
                _runCancellation.Token).ConfigureAwait(true);

            run.DeviceIdentity = DeviceIdentity;
            foreach (var result in run.StepResults)
            {
                StepResults.Add(result);
            }

            await _runRepository.SaveAsync(run).ConfigureAwait(true);
            var artifacts = await _reportExporter.ExportAsync(run, _paths.ReportDirectory).ConfigureAwait(true);
            RunResult = run.Status.ToString().ToUpperInvariant();
            StatusMessage = $"Reports saved: {Path.GetFileName(artifacts.PdfPath)}";
            LogRunCompleted(
                run.Id,
                run.Status,
                artifacts.CsvPath,
                artifacts.PdfPath);
        }
        catch (Exception exception)
        {
            RunResult = "FAULTED";
            StatusMessage = exception.Message;
            LogRunFailed(exception);
        }
        finally
        {
            IsRunning = false;
            CurrentStep = "Ready";
            _runCancellation.Dispose();
            _runCancellation = null;
        }
    }

    private bool CanRun() => !IsRunning
        && RolePolicy.IsAllowed(SelectedRole, AppCapability.RunPublishedPlan);

    [RelayCommand(CanExecute = nameof(CanStop))]
    private void Stop()
    {
        _runCancellation?.Cancel();
        StatusMessage = "Stop requested; waiting for the current operation to cancel safely";
    }

    private bool CanStop() => IsRunning;

    [RelayCommand(CanExecute = nameof(CanModifyPlan))]
    private void AddStep()
    {
        var step = TestStepDefinition.Query("New measurement", "MEAS:VOLT?", "voltage");
        Steps.Add(step);
        SelectedStep = step;
    }

    [RelayCommand(CanExecute = nameof(CanRemoveStep))]
    private void RemoveStep()
    {
        if (SelectedStep is not null)
        {
            Steps.Remove(SelectedStep);
            SelectedStep = Steps.FirstOrDefault();
        }
    }

    private bool CanRemoveStep() => CanModifyPlan() && SelectedStep is not null;

    [RelayCommand(CanExecute = nameof(CanMoveStepUp))]
    private void MoveStepUp()
    {
        if (SelectedStep is null)
        {
            return;
        }

        var index = Steps.IndexOf(SelectedStep);
        if (index > 0)
        {
            Steps.Move(index, index - 1);
        }
    }

    private bool CanMoveStepUp() => CanModifyPlan()
        && SelectedStep is not null
        && Steps.IndexOf(SelectedStep) > 0;

    [RelayCommand(CanExecute = nameof(CanMoveStepDown))]
    private void MoveStepDown()
    {
        if (SelectedStep is null)
        {
            return;
        }

        var index = Steps.IndexOf(SelectedStep);
        if (index >= 0 && index < Steps.Count - 1)
        {
            Steps.Move(index, index + 1);
        }
    }

    private bool CanMoveStepDown() => CanModifyPlan()
        && SelectedStep is not null
        && Steps.IndexOf(SelectedStep) < Steps.Count - 1;

    [RelayCommand(CanExecute = nameof(CanModifyPlan))]
    private async Task SavePlanAsync()
    {
        SyncPlanFromEditor();
        await TestPlanSerializer.SaveAsync(_paths.DefaultPlanPath, _plan).ConfigureAwait(true);
        StatusMessage = $"Plan saved: {_paths.DefaultPlanPath}";
    }

    private bool CanModifyPlan() => !IsRunning && CanEditPlan;

    private void HandleProgress(TestExecutionEvent update)
    {
        CurrentStep = string.IsNullOrWhiteSpace(update.CurrentStep) ? CurrentStep : update.CurrentStep;
        RunProgress = update.TotalSteps == 0 ? 0 : (update.CompletedSteps * 100.0 / update.TotalSteps);
        if (update.Measurement is not null)
        {
            if (update.Measurement.Channel.Contains("voltage", StringComparison.OrdinalIgnoreCase))
            {
                LastVoltage = update.Measurement.Value;
            }
            else if (update.Measurement.Channel.Contains("current", StringComparison.OrdinalIgnoreCase))
            {
                LastCurrent = update.Measurement.Value;
            }

            MeasurementReceived?.Invoke(this, update.Measurement);
        }
    }

    private void StartMonitor()
    {
        _monitorCancellation?.Cancel();
        _monitorCancellation?.Dispose();
        _monitorCancellation = new CancellationTokenSource();
        var progress = new Progress<DeviceSnapshot>(HandleSnapshot);
        _monitorTask = MonitorAsync(progress, _monitorCancellation.Token);
    }

    private async Task MonitorAsync(
        IProgress<DeviceSnapshot> progress,
        CancellationToken cancellationToken)
    {
        while (!cancellationToken.IsCancellationRequested)
        {
            try
            {
                if (!IsRunning && _session is not null && _session.IsConnected)
                {
                    var snapshot = await _deviceDriver
                        .ReadStateAsync(_session, cancellationToken)
                        .ConfigureAwait(false);
                    progress.Report(snapshot);
                }

                await Task.Delay(200, cancellationToken).ConfigureAwait(false);
            }
            catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
            {
                return;
            }
            catch (Exception exception)
            {
                LogMonitorFailed(exception);
                await Task.Delay(1_000, cancellationToken).ConfigureAwait(false);
            }
        }
    }

    private void HandleSnapshot(DeviceSnapshot snapshot)
    {
        LastVoltage = snapshot.Voltage;
        LastCurrent = snapshot.Current;
        MeasurementReceived?.Invoke(
            this,
            new MeasurementRecord(snapshot.Timestamp, "voltage-monitor", snapshot.Voltage, "V"));
    }

    private static IInstrumentSession CreateSession(TransportKind kind) => kind switch
    {
        TransportKind.Simulator => new SimulatedInstrumentSession(),
        TransportKind.Tcp => new TcpScpiSession(),
        TransportKind.Visa => new NiVisaSession(),
        _ => throw new NotSupportedException($"Unsupported transport: {kind}.")
    };

    private ResourceDescriptor CreateResource() => new(
        SelectedTransport,
        ResourceAddress.Trim(),
        3_000);

    private void SyncPlanFromEditor()
    {
        _plan.Resource = CreateResource();
        _plan.Steps = [.. Steps];
    }

    private void ReplaceSteps(IEnumerable<TestStepDefinition> steps)
    {
        Steps.Clear();
        foreach (var step in steps)
        {
            Steps.Add(step);
        }

        SelectedStep = Steps.FirstOrDefault();
    }

    private async Task DisposeSessionAsync()
    {
        if (_monitorCancellation is not null)
        {
            _monitorCancellation.Cancel();
            if (_monitorTask is not null)
            {
                try
                {
                    await _monitorTask.ConfigureAwait(true);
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
            await _session.DisposeAsync().ConfigureAwait(true);
            _session = null;
        }

        IsConnected = false;
        ConnectionStatus = "OFFLINE";
        DeviceIdentity = "No instrument connected";
    }

    partial void OnSelectedTransportChanged(TransportKind value)
    {
        ResourceAddress = value switch
        {
            TransportKind.Simulator => "SIM::PVNEXT",
            TransportKind.Tcp => "192.168.1.100:5025",
            TransportKind.Visa => "USB0::0x0000::0x0000::INSTR",
            _ => string.Empty
        };
    }

    partial void OnSelectedRoleChanged(UserRole value)
    {
        OnPropertyChanged(nameof(IsEngineerMode));
        OnPropertyChanged(nameof(IsOperatorMode));
        OnPropertyChanged(nameof(CanEditPlan));
        SendManualCommandCommand.NotifyCanExecuteChanged();
        AddStepCommand.NotifyCanExecuteChanged();
        RemoveStepCommand.NotifyCanExecuteChanged();
        MoveStepUpCommand.NotifyCanExecuteChanged();
        MoveStepDownCommand.NotifyCanExecuteChanged();
        SavePlanCommand.NotifyCanExecuteChanged();
    }

    partial void OnIsConnectedChanged(bool value)
    {
        DisconnectCommand.NotifyCanExecuteChanged();
        SendManualCommandCommand.NotifyCanExecuteChanged();
    }

    partial void OnIsRunningChanged(bool value)
    {
        ConnectCommand.NotifyCanExecuteChanged();
        DisconnectCommand.NotifyCanExecuteChanged();
        SendManualCommandCommand.NotifyCanExecuteChanged();
        RunCommand.NotifyCanExecuteChanged();
        StopCommand.NotifyCanExecuteChanged();
        AddStepCommand.NotifyCanExecuteChanged();
        RemoveStepCommand.NotifyCanExecuteChanged();
        MoveStepUpCommand.NotifyCanExecuteChanged();
        MoveStepDownCommand.NotifyCanExecuteChanged();
        SavePlanCommand.NotifyCanExecuteChanged();
    }

    partial void OnSelectedStepChanged(TestStepDefinition? value)
    {
        RemoveStepCommand.NotifyCanExecuteChanged();
        MoveStepUpCommand.NotifyCanExecuteChanged();
        MoveStepDownCommand.NotifyCanExecuteChanged();
    }

    public async ValueTask DisposeAsync()
    {
        _runCancellation?.Cancel();
        _runCancellation?.Dispose();
        await DisposeSessionAsync().ConfigureAwait(false);
        GC.SuppressFinalize(this);
    }

    [LoggerMessage(EventId = 1001, Level = LogLevel.Error, Message = "Application initialization failed")]
    private partial void LogInitializationFailed(Exception exception);

    [LoggerMessage(EventId = 1002, Level = LogLevel.Information, Message = "Connected to {resource}: {identity}")]
    private partial void LogConnected(string resource, string identity);

    [LoggerMessage(EventId = 1003, Level = LogLevel.Error, Message = "Instrument connection failed")]
    private partial void LogConnectionFailed(Exception exception);

    [LoggerMessage(
        EventId = 1004,
        Level = LogLevel.Information,
        Message = "Run {runId} completed with {status}. CSV={csvPath}, PDF={pdfPath}")]
    private partial void LogRunCompleted(
        Guid runId,
        TestRunStatus status,
        string csvPath,
        string pdfPath);

    [LoggerMessage(EventId = 1005, Level = LogLevel.Error, Message = "Test run failed")]
    private partial void LogRunFailed(Exception exception);

    [LoggerMessage(EventId = 1006, Level = LogLevel.Warning, Message = "Background measurement monitor failed")]
    private partial void LogMonitorFailed(Exception exception);
}
