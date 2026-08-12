using System.Collections.ObjectModel;
using PVNext.App.Models.V2;

namespace PVNext.App.ViewModels.V2;

public abstract class PageViewModel(string key, string title) : ViewModelBase
{
    public string Key { get; } = key;

    public string Title { get; } = title;
}

public sealed partial class ConfigurationPageViewModel(HomePageViewModel home) : PageViewModel("config", "配置")
{
    public HomePageViewModel Home { get; } = home;

    public IReadOnlyList<string> Tabs { get; } = ["基本", "输出", "测量", "触发", "瞬变 / 任意波", "仿真"];

    [CommunityToolkit.Mvvm.ComponentModel.ObservableProperty]
    public partial string SelectedTab { get; set; } = "基本";

    [CommunityToolkit.Mvvm.ComponentModel.ObservableProperty]
    public partial string StatusMessage { get; set; } = "修改将先进行设备范围校验，再写入当前通道。";

    [CommunityToolkit.Mvvm.Input.RelayCommand]
    private void Apply() => StatusMessage = "配置已应用到当前通道";

    [CommunityToolkit.Mvvm.Input.RelayCommand]
    private void ReadDevice() => StatusMessage = "已从设备读取当前通道配置";
}

public sealed partial class ProtectionPageViewModel() : PageViewModel("protection", "保护")
{
    public IReadOnlyList<string> Categories { get; } = ["过压保护", "过流保护", "过功率保护", "过温保护", "远端感测异常"];

    [CommunityToolkit.Mvvm.ComponentModel.ObservableProperty]
    public partial string SelectedCategory { get; set; } = "过压保护";

    [CommunityToolkit.Mvvm.ComponentModel.ObservableProperty]
    public partial double PositiveThreshold { get; set; } = 80;

    [CommunityToolkit.Mvvm.ComponentModel.ObservableProperty]
    public partial double NegativeThreshold { get; set; } = -5;

    [CommunityToolkit.Mvvm.ComponentModel.ObservableProperty]
    public partial bool IsEnabled { get; set; } = true;

    [CommunityToolkit.Mvvm.ComponentModel.ObservableProperty]
    public partial string StatusMessage { get; set; } = "保护参数尚未修改";

    [CommunityToolkit.Mvvm.Input.RelayCommand]
    private void Apply() => StatusMessage = "保护参数已应用";
}

public sealed partial class ScopePageViewModel() : PageViewModel("scope", "示波")
{
    [CommunityToolkit.Mvvm.ComponentModel.ObservableProperty]
    public partial bool IsRunning { get; set; }

    [CommunityToolkit.Mvvm.ComponentModel.ObservableProperty]
    public partial string TriggerMode { get; set; } = "自动";

    public IReadOnlyList<string> TriggerModes { get; } = ["自动", "单次", "正常"];

    [CommunityToolkit.Mvvm.Input.RelayCommand]
    private void ToggleRun() => IsRunning = !IsRunning;
}

public sealed partial class RecorderPageViewModel() : PageViewModel("recorder", "记录仪")
{
    [CommunityToolkit.Mvvm.ComponentModel.ObservableProperty]
    public partial bool IsRecording { get; set; }

    [CommunityToolkit.Mvvm.ComponentModel.ObservableProperty]
    public partial bool IsHolding { get; set; }

    public ObservableCollection<LogEntry> Entries { get; } =
    [
        new(DateTimeOffset.Now.AddMinutes(-8), "INFO", "CH01 记录会话已建立"),
        new(DateTimeOffset.Now.AddMinutes(-3), "INFO", "通道切换，缓存历史已保留")
    ];

    [CommunityToolkit.Mvvm.Input.RelayCommand]
    private void ToggleRecording()
    {
        IsRecording = !IsRecording;
        if (!IsRecording)
        {
            IsHolding = false;
        }
        Entries.Insert(0, new(DateTimeOffset.Now, "INFO", IsRecording ? "记录已开始" : "记录已停止"));
    }

    [CommunityToolkit.Mvvm.Input.RelayCommand]
    private void ToggleHold()
    {
        if (IsRecording)
        {
            IsHolding = !IsHolding;
        }
    }
}

public sealed partial class SystemPageViewModel() : PageViewModel("system", "系统")
{
    public IReadOnlyList<string> Tabs { get; } = ["常规", "偏好设置", "输出耦合", "通道分组", "数字 I/O", "软件"];

    [CommunityToolkit.Mvvm.ComponentModel.ObservableProperty]
    public partial string SelectedTab { get; set; } = "常规";

    [CommunityToolkit.Mvvm.ComponentModel.ObservableProperty]
    public partial bool KeyClickEnabled { get; set; } = true;

    [CommunityToolkit.Mvvm.ComponentModel.ObservableProperty]
    public partial bool RestoreLastPage { get; set; } = true;
}

public sealed partial class EnergyPageViewModel() : PageViewModel("energy", "能量")
{
    [CommunityToolkit.Mvvm.ComponentModel.ObservableProperty]
    public partial bool IsRunning { get; set; }

    [CommunityToolkit.Mvvm.ComponentModel.ObservableProperty]
    public partial double WattHours { get; set; } = 12.641;

    [CommunityToolkit.Mvvm.ComponentModel.ObservableProperty]
    public partial double AmpHours { get; set; } = 0.284;

    [CommunityToolkit.Mvvm.Input.RelayCommand]
    private void Toggle() => IsRunning = !IsRunning;

    [CommunityToolkit.Mvvm.Input.RelayCommand]
    private void Clear()
    {
        WattHours = 0;
        AmpHours = 0;
    }
}

public sealed partial class AnalysisPageViewModel() : PageViewModel("analysis", "功率分析")
{
    [CommunityToolkit.Mvvm.ComponentModel.ObservableProperty]
    public partial bool IsRunning { get; set; }

    [CommunityToolkit.Mvvm.ComponentModel.ObservableProperty]
    public partial double Efficiency { get; set; } = 94.72;

    [CommunityToolkit.Mvvm.ComponentModel.ObservableProperty]
    public partial double InputPower { get; set; } = 162.81;

    [CommunityToolkit.Mvvm.ComponentModel.ObservableProperty]
    public partial double OutputPower { get; set; } = 154.21;

    [CommunityToolkit.Mvvm.Input.RelayCommand]
    private void Toggle() => IsRunning = !IsRunning;
}
