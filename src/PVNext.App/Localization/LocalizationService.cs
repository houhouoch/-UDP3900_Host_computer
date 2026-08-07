using System.ComponentModel;
using System.Globalization;
using System.Runtime.CompilerServices;
using System.Text.Json;
using PVNext.Infrastructure;

namespace PVNext.App.Localization;

public sealed record LanguageOption(string Code, string NativeName)
{
    public override string ToString() => NativeName;
}

public sealed record LocalizedOption<T>(T Value, string DisplayName)
{
    public override string ToString() => DisplayName;
}

public sealed class LocalizationService : INotifyPropertyChanged
{
    public const string ChineseCode = "zh-CN";
    public const string EnglishCode = "en-US";

    private static readonly Dictionary<string, IReadOnlyDictionary<string, string>> Translations =
        new Dictionary<string, IReadOnlyDictionary<string, string>>(StringComparer.OrdinalIgnoreCase)
        {
            [ChineseCode] = new Dictionary<string, string>(StringComparer.Ordinal)
            {
                ["WindowTitle"] = "PVNext — 自动化测试工作台",
                ["WorkbenchSubtitle"] = "自动化测试工作台",
                ["Language"] = "语言",
                ["ActiveRole"] = "当前角色",
                ["ModePolicy"] = "模式权限",
                ["EngineerPolicy"] = "工程师：方案 + SCPI",
                ["OperatorPolicy"] = "操作员：仅运行测试",
                ["BuildTarget"] = "发布目标",
                ["ResourceAddress"] = "资源地址",
                ["Connect"] = "连接",
                ["Disconnect"] = "断开",
                ["Overview"] = "概览",
                ["Voltage"] = "电压",
                ["Current"] = "电流",
                ["RunResult"] = "测试结果",
                ["Progress"] = "进度",
                ["LiveMeasurement"] = "实时测量",
                ["VoltageBuffer"] = "电压采样 · 有限 10,000 点缓存",
                ["ViewRefresh"] = "10 Hz 刷新",
                ["TestControl"] = "测试控制",
                ["StartPlan"] = "启动方案",
                ["SafeStop"] = "安全停止",
                ["StepResults"] = "步骤结果",
                ["ScpiConsole"] = "SCPI 控制台",
                ["ScpiPlaceholder"] = "输入 SCPI 命令，例如 MEAS:VOLT?",
                ["Send"] = "发送",
                ["SequenceEditor"] = "流程编辑器",
                ["VisualTestPlan"] = "可视化测试方案",
                ["JsonFormat"] = "JSON 存储 · 格式版本 1",
                ["SaveJson"] = "保存 JSON",
                ["Add"] = "添加",
                ["Remove"] = "删除",
                ["MoveUp"] = "上移",
                ["MoveDown"] = "下移",
                ["StepProperties"] = "步骤属性",
                ["Name"] = "名称",
                ["Type"] = "类型",
                ["ScpiOrMarker"] = "SCPI 命令 / 标记",
                ["Variable"] = "变量",
                ["Minimum"] = "最小值",
                ["Maximum"] = "最大值",
                ["DelayMs"] = "延时（毫秒）",
                ["TimeoutMs"] = "超时（毫秒）",
                ["ContinueAfterFailure"] = "失败后继续",
                ["OperatorStation"] = "操作员工作站",
                ["StartTest"] = "开始测试",
                ["LocalOfflineFirst"] = "本地运行 · 离线优先",
                ["RoleOperator"] = "操作员",
                ["RoleEngineer"] = "工程师",
                ["RoleAdministrator"] = "管理员",
                ["TransportSimulator"] = "模拟器",
                ["TransportTcp"] = "TCP 网络",
                ["TransportVisa"] = "NI-VISA",
                ["StatusOffline"] = "未连接",
                ["StatusConnected"] = "已连接",
                ["StatusFault"] = "故障",
                ["NoInstrument"] = "未连接仪器",
                ["Ready"] = "就绪",
                ["ResultNotRun"] = "未测试",
                ["ResultRunning"] = "测试中",
                ["ResultPassed"] = "通过",
                ["ResultFailed"] = "失败",
                ["ResultCancelled"] = "已取消",
                ["ResultFaulted"] = "异常",
                ["WorkspaceReady"] = "模拟器工作区已就绪",
                ["LoadedPlan"] = "已加载方案：{0} Rev {1}",
                ["InitializationWarning"] = "初始化警告：{0}",
                ["ConnectedTo"] = "已连接到 {0}",
                ["Disconnected"] = "仪器已断开",
                ["ReportsSaved"] = "报告已保存：{0}",
                ["StopRequested"] = "已请求停止，正在等待当前操作安全取消",
                ["PlanSaved"] = "方案已保存：{0}",
                ["NewMeasurement"] = "新测量步骤"
            },
            [EnglishCode] = new Dictionary<string, string>(StringComparer.Ordinal)
            {
                ["WindowTitle"] = "PVNext — Automated Test Workbench",
                ["WorkbenchSubtitle"] = "AUTOMATED TEST WORKBENCH",
                ["Language"] = "LANGUAGE",
                ["ActiveRole"] = "ACTIVE ROLE",
                ["ModePolicy"] = "MODE POLICY",
                ["EngineerPolicy"] = "Engineer: plan + SCPI",
                ["OperatorPolicy"] = "Operator: run only",
                ["BuildTarget"] = "BUILD TARGET",
                ["ResourceAddress"] = "Resource address",
                ["Connect"] = "CONNECT",
                ["Disconnect"] = "DISCONNECT",
                ["Overview"] = "OVERVIEW",
                ["Voltage"] = "VOLTAGE",
                ["Current"] = "CURRENT",
                ["RunResult"] = "RUN RESULT",
                ["Progress"] = "PROGRESS",
                ["LiveMeasurement"] = "LIVE MEASUREMENT",
                ["VoltageBuffer"] = "Voltage samples · bounded 10,000 point buffer",
                ["ViewRefresh"] = "10 Hz VIEW",
                ["TestControl"] = "TEST CONTROL",
                ["StartPlan"] = "START PLAN",
                ["SafeStop"] = "SAFE STOP",
                ["StepResults"] = "STEP RESULTS",
                ["ScpiConsole"] = "SCPI CONSOLE",
                ["ScpiPlaceholder"] = "Enter SCPI command, for example MEAS:VOLT?",
                ["Send"] = "SEND",
                ["SequenceEditor"] = "SEQUENCE EDITOR",
                ["VisualTestPlan"] = "VISUAL TEST PLAN",
                ["JsonFormat"] = "JSON-backed · format version 1",
                ["SaveJson"] = "SAVE JSON",
                ["Add"] = "ADD",
                ["Remove"] = "REMOVE",
                ["MoveUp"] = "MOVE UP",
                ["MoveDown"] = "MOVE DOWN",
                ["StepProperties"] = "STEP PROPERTIES",
                ["Name"] = "Name",
                ["Type"] = "Type",
                ["ScpiOrMarker"] = "SCPI command / marker",
                ["Variable"] = "Variable",
                ["Minimum"] = "Minimum",
                ["Maximum"] = "Maximum",
                ["DelayMs"] = "Delay ms",
                ["TimeoutMs"] = "Timeout ms",
                ["ContinueAfterFailure"] = "Continue after failure",
                ["OperatorStation"] = "OPERATOR STATION",
                ["StartTest"] = "START TEST",
                ["LocalOfflineFirst"] = "LOCAL · OFFLINE-FIRST",
                ["RoleOperator"] = "Operator",
                ["RoleEngineer"] = "Engineer",
                ["RoleAdministrator"] = "Administrator",
                ["TransportSimulator"] = "Simulator",
                ["TransportTcp"] = "TCP",
                ["TransportVisa"] = "NI-VISA",
                ["StatusOffline"] = "OFFLINE",
                ["StatusConnected"] = "CONNECTED",
                ["StatusFault"] = "FAULT",
                ["NoInstrument"] = "No instrument connected",
                ["Ready"] = "Ready",
                ["ResultNotRun"] = "NOT RUN",
                ["ResultRunning"] = "RUNNING",
                ["ResultPassed"] = "PASSED",
                ["ResultFailed"] = "FAILED",
                ["ResultCancelled"] = "CANCELLED",
                ["ResultFaulted"] = "FAULTED",
                ["WorkspaceReady"] = "Simulator-ready workspace",
                ["LoadedPlan"] = "Loaded plan: {0} Rev {1}",
                ["InitializationWarning"] = "Initialization warning: {0}",
                ["ConnectedTo"] = "Connected to {0}",
                ["Disconnected"] = "Instrument disconnected",
                ["ReportsSaved"] = "Reports saved: {0}",
                ["StopRequested"] = "Stop requested; waiting for the current operation to cancel safely",
                ["PlanSaved"] = "Plan saved: {0}",
                ["NewMeasurement"] = "New measurement"
            }
        };

    private static readonly JsonSerializerOptions SettingsJsonOptions = new()
    {
        WriteIndented = true
    };

    private readonly string _settingsPath;
    private LanguageOption _currentLanguage;

    public LocalizationService(RuntimePaths paths)
    {
        _settingsPath = paths.SettingsPath;
        SupportedLanguages =
        [
            new(ChineseCode, "中文"),
            new(EnglishCode, "English")
        ];

        var savedCode = LoadSavedLanguageCode();
        var fallbackCode = CultureInfo.CurrentUICulture.TwoLetterISOLanguageName == "zh"
            ? ChineseCode
            : EnglishCode;
        _currentLanguage = FindLanguage(savedCode ?? fallbackCode);
        ApplyCulture(_currentLanguage.Code);
    }

    public event PropertyChangedEventHandler? PropertyChanged;

    public IReadOnlyList<LanguageOption> SupportedLanguages { get; }

    public LanguageOption CurrentLanguage
    {
        get => _currentLanguage;
        set
        {
            var language = FindLanguage(value?.Code);
            if (_currentLanguage.Code.Equals(language.Code, StringComparison.OrdinalIgnoreCase))
            {
                return;
            }

            _currentLanguage = language;
            ApplyCulture(language.Code);
            SaveLanguageCode(language.Code);
            OnPropertyChanged();
            OnPropertyChanged(string.Empty);
        }
    }

    public string this[string key] => Get(key);

    public string WindowTitle => Get("WindowTitle");
    public string WorkbenchSubtitle => Get("WorkbenchSubtitle");
    public string Language => Get("Language");
    public string ActiveRole => Get("ActiveRole");
    public string ModePolicy => Get("ModePolicy");
    public string EngineerPolicy => Get("EngineerPolicy");
    public string OperatorPolicy => Get("OperatorPolicy");
    public string BuildTarget => Get("BuildTarget");
    public string ResourceAddress => Get("ResourceAddress");
    public string Connect => Get("Connect");
    public string Disconnect => Get("Disconnect");
    public string Overview => Get("Overview");
    public string Voltage => Get("Voltage");
    public string Current => Get("Current");
    public string RunResult => Get("RunResult");
    public string Progress => Get("Progress");
    public string LiveMeasurement => Get("LiveMeasurement");
    public string VoltageBuffer => Get("VoltageBuffer");
    public string ViewRefresh => Get("ViewRefresh");
    public string TestControl => Get("TestControl");
    public string StartPlan => Get("StartPlan");
    public string SafeStop => Get("SafeStop");
    public string StepResults => Get("StepResults");
    public string ScpiConsole => Get("ScpiConsole");
    public string ScpiPlaceholder => Get("ScpiPlaceholder");
    public string Send => Get("Send");
    public string SequenceEditor => Get("SequenceEditor");
    public string VisualTestPlan => Get("VisualTestPlan");
    public string JsonFormat => Get("JsonFormat");
    public string SaveJson => Get("SaveJson");
    public string Add => Get("Add");
    public string Remove => Get("Remove");
    public string MoveUp => Get("MoveUp");
    public string MoveDown => Get("MoveDown");
    public string StepProperties => Get("StepProperties");
    public string Name => Get("Name");
    public string Type => Get("Type");
    public string ScpiOrMarker => Get("ScpiOrMarker");
    public string Variable => Get("Variable");
    public string Minimum => Get("Minimum");
    public string Maximum => Get("Maximum");
    public string DelayMs => Get("DelayMs");
    public string TimeoutMs => Get("TimeoutMs");
    public string ContinueAfterFailure => Get("ContinueAfterFailure");
    public string OperatorStation => Get("OperatorStation");
    public string StartTest => Get("StartTest");
    public string LocalOfflineFirst => Get("LocalOfflineFirst");

    public string Get(string key)
    {
        var language = Translations[_currentLanguage.Code];
        if (language.TryGetValue(key, out var value))
        {
            return value;
        }

        return Translations[EnglishCode].TryGetValue(key, out value) ? value : key;
    }

    public string Format(string key, params object?[] arguments) =>
        string.Format(CultureInfo.CurrentCulture, Get(key), arguments);

    private LanguageOption FindLanguage(string? code) =>
        SupportedLanguages.FirstOrDefault(
            option => option.Code.Equals(code, StringComparison.OrdinalIgnoreCase))
        ?? SupportedLanguages[0];

    private string? LoadSavedLanguageCode()
    {
        try
        {
            if (!File.Exists(_settingsPath))
            {
                return null;
            }

            using var document = JsonDocument.Parse(File.ReadAllText(_settingsPath));
            return document.RootElement.TryGetProperty("language", out var language)
                ? language.GetString()
                : null;
        }
        catch (JsonException)
        {
            return null;
        }
        catch (IOException)
        {
            return null;
        }
    }

    private void SaveLanguageCode(string code)
    {
        try
        {
            var json = JsonSerializer.Serialize(new { language = code }, SettingsJsonOptions);
            File.WriteAllText(_settingsPath, json);
        }
        catch (IOException)
        {
        }
        catch (UnauthorizedAccessException)
        {
        }
    }

    private static void ApplyCulture(string code)
    {
        var culture = CultureInfo.GetCultureInfo(code);
        CultureInfo.CurrentCulture = culture;
        CultureInfo.CurrentUICulture = culture;
        CultureInfo.DefaultThreadCurrentCulture = culture;
        CultureInfo.DefaultThreadCurrentUICulture = culture;
    }

    private void OnPropertyChanged([CallerMemberName] string? propertyName = null) =>
        PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(propertyName));
}
