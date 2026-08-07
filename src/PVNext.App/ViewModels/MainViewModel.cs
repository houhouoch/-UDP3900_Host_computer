using System.Collections.ObjectModel;
using System.Globalization;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Microsoft.Extensions.Logging;
using PVNext.App.Localization;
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
    private string _connectionStatusKey = "StatusOffline";
    private string? _deviceIdentity;
    private string? _currentStep;
    private string _runResultKey = "ResultNotRun";
    private string? _statusMessageKey = "WorkspaceReady";
    private object?[] _statusMessageArguments = [];
    private string? _rawStatusMessage;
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
        LocalizationService localizer,
        ILogger<MainViewModel> logger)
    {
        _runRepository = runRepository;
        _reportExporter = reportExporter;
        _deviceDriver = deviceDriver;
        _paths = paths;
        Localizer = localizer;
        _logger = logger;
        Localizer.PropertyChanged += OnLanguageChanged;
        RefreshLocalizedOptions();
        ReplaceSteps(_plan.Steps);
    }

    public event EventHandler<MeasurementRecord>? MeasurementReceived;

    public LocalizationService Localizer { get; }

    public IReadOnlyList<LocalizedOption<TransportKind>> TransportKinds { get; private set; } = [];

    public IReadOnlyList<TestStepKind> StepKinds { get; } = Enum.GetValues<TestStepKind>();

    public IReadOnlyList<LocalizedOption<UserRole>> Roles { get; private set; } = [];

    public ObservableCollection<TestStepDefinition> Steps { get; } = [];

    public ObservableCollection<StepResult> StepResults { get; } = [];

    public ObservableCollection<string> ConsoleEntries { get; } = [];

    [ObservableProperty]
    public partial LocalizedOption<TransportKind>? SelectedTransportOption { get; set; }

    public TransportKind SelectedTransport => SelectedTransportOption?.Value ?? TransportKind.Simulator;

    [ObservableProperty]
    public partial string ResourceAddress { get; set; } = "SIM::PVNEXT";

    [ObservableProperty]
    public partial LocalizedOption<UserRole>? SelectedRoleOption { get; set; }

    public UserRole SelectedRole => SelectedRoleOption?.Value ?? UserRole.Engineer;

    [ObservableProperty]
    public partial bool IsConnected { get; set; }

    [ObservableProperty]
    public partial bool IsRunning { get; set; }

    public string ConnectionStatus => Localizer[_connectionStatusKey];

    public string DeviceIdentity => _deviceIdentity ?? Localizer["NoInstrument"];

    public string CurrentStep => _currentStep ?? Localizer["Ready"];

    [ObservableProperty]
    public partial double RunProgress { get; set; }

    public string RunResult => Localizer[_runResultKey];

    [ObservableProperty]
    public partial double LastVoltage { get; set; }

    [ObservableProperty]
    public partial double LastCurrent { get; set; }

    [ObservableProperty]
    public partial string ManualCommand { get; set; } = "*IDN?";

    public string StatusMessage => _statusMessageKey is null
        ? _rawStatusMessage ?? string.Empty
        : Localizer.Format(_statusMessageKey, _statusMessageArguments);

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
                SetStatusMessage("LoadedPlan", _plan.Name, _plan.Revision);
            }
            else
            {
                await TestPlanSerializer.SaveAsync(_paths.DefaultPlanPath, _plan).ConfigureAwait(true);
            }
        }
        catch (Exception exception)
        {
            LogInitializationFailed(exception);
            SetStatusMessage("InitializationWarning", exception.Message);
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
            _deviceIdentity = identity.ToString();
            OnPropertyChanged(nameof(DeviceIdentity));
            IsConnected = true;
            SetConnectionStatus("StatusConnected");
            SetStatusMessage("ConnectedTo", _session.ResourceName);
            ConsoleEntries.Insert(0, $"{DateTime.Now:HH:mm:ss}  << {DeviceIdentity}");
            LogConnected(_session.ResourceName, DeviceIdentity);
            StartMonitor();
        }
        catch (Exception exception)
        {
            await DisposeSessionAsync().ConfigureAwait(true);
            SetConnectionStatus("StatusFault");
            SetRawStatusMessage(exception.Message);
            ConsoleEntries.Insert(0, $"{DateTime.Now:HH:mm:ss}  ERROR {exception.Message}");
            LogConnectionFailed(exception);
        }
    }

    private bool CanConnect() => !IsRunning;

    [RelayCommand(CanExecute = nameof(CanDisconnect))]
    private async Task DisconnectAsync()
    {
        await DisposeSessionAsync().ConfigureAwait(true);
        SetStatusMessage("Disconnected");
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
            SetRawStatusMessage(exception.Message);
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
        SetRunResult("ResultRunning");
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
            SetRunResult(run.Status switch
            {
                TestRunStatus.Passed => "ResultPassed",
                TestRunStatus.Failed => "ResultFailed",
                TestRunStatus.Cancelled => "ResultCancelled",
                TestRunStatus.Faulted => "ResultFaulted",
                _ => "ResultRunning"
            });
            SetStatusMessage("ReportsSaved", Path.GetFileName(artifacts.PdfPath));
            LogRunCompleted(
                run.Id,
                run.Status,
                artifacts.CsvPath,
                artifacts.PdfPath);
        }
        catch (Exception exception)
        {
            SetRunResult("ResultFaulted");
            SetRawStatusMessage(exception.Message);
            LogRunFailed(exception);
        }
        finally
        {
            IsRunning = false;
            _currentStep = null;
            OnPropertyChanged(nameof(CurrentStep));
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
        SetStatusMessage("StopRequested");
    }

    private bool CanStop() => IsRunning;

    [RelayCommand(CanExecute = nameof(CanModifyPlan))]
    private void AddStep()
    {
        var step = TestStepDefinition.Query(Localizer["NewMeasurement"], "MEAS:VOLT?", "voltage");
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
        SetStatusMessage("PlanSaved", _paths.DefaultPlanPath);
    }

    private bool CanModifyPlan() => !IsRunning && CanEditPlan;

    private void HandleProgress(TestExecutionEvent update)
    {
        if (!string.IsNullOrWhiteSpace(update.CurrentStep))
        {
            _currentStep = update.CurrentStep;
            OnPropertyChanged(nameof(CurrentStep));
        }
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
        SetConnectionStatus("StatusOffline");
        _deviceIdentity = null;
        OnPropertyChanged(nameof(DeviceIdentity));
    }

    partial void OnSelectedTransportOptionChanged(LocalizedOption<TransportKind>? value)
    {
        OnPropertyChanged(nameof(SelectedTransport));
        ResourceAddress = value?.Value switch
        {
            TransportKind.Simulator => "SIM::PVNEXT",
            TransportKind.Tcp => "192.168.1.100:5025",
            TransportKind.Visa => "USB0::0x0000::0x0000::INSTR",
            _ => string.Empty
        };
    }

    partial void OnSelectedRoleOptionChanged(LocalizedOption<UserRole>? value)
    {
        OnPropertyChanged(nameof(SelectedRole));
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
        Localizer.PropertyChanged -= OnLanguageChanged;
        _runCancellation?.Cancel();
        _runCancellation?.Dispose();
        await DisposeSessionAsync().ConfigureAwait(false);
        GC.SuppressFinalize(this);
    }

    private void RefreshLocalizedOptions()
    {
        var selectedTransport = SelectedTransport;
        var selectedRole = SelectedRole;

        TransportKinds =
        [
            new(TransportKind.Simulator, Localizer["TransportSimulator"]),
            new(TransportKind.Tcp, Localizer["TransportTcp"]),
            new(TransportKind.Visa, Localizer["TransportVisa"])
        ];
        Roles =
        [
            new(UserRole.Administrator, Localizer["RoleAdministrator"]),
            new(UserRole.Engineer, Localizer["RoleEngineer"]),
            new(UserRole.Operator, Localizer["RoleOperator"])
        ];

        OnPropertyChanged(nameof(TransportKinds));
        OnPropertyChanged(nameof(Roles));
        SelectedTransportOption = TransportKinds.Single(option => option.Value == selectedTransport);
        SelectedRoleOption = Roles.Single(option => option.Value == selectedRole);
    }

    private void OnLanguageChanged(object? sender, System.ComponentModel.PropertyChangedEventArgs eventArgs)
    {
        if (!string.IsNullOrEmpty(eventArgs.PropertyName))
        {
            return;
        }

        RefreshLocalizedOptions();
        OnPropertyChanged(nameof(ConnectionStatus));
        OnPropertyChanged(nameof(DeviceIdentity));
        OnPropertyChanged(nameof(CurrentStep));
        OnPropertyChanged(nameof(RunResult));
        OnPropertyChanged(nameof(StatusMessage));
    }

    private void SetConnectionStatus(string key)
    {
        _connectionStatusKey = key;
        OnPropertyChanged(nameof(ConnectionStatus));
    }

    private void SetRunResult(string key)
    {
        _runResultKey = key;
        OnPropertyChanged(nameof(RunResult));
    }

    private void SetStatusMessage(string key, params object?[] arguments)
    {
        _statusMessageKey = key;
        _statusMessageArguments = arguments;
        _rawStatusMessage = null;
        OnPropertyChanged(nameof(StatusMessage));
    }

    private void SetRawStatusMessage(string message)
    {
        _statusMessageKey = null;
        _statusMessageArguments = [];
        _rawStatusMessage = message;
        OnPropertyChanged(nameof(StatusMessage));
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
