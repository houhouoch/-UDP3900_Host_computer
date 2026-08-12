using System.Collections.ObjectModel;
using Avalonia;
using Avalonia.Styling;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using PVNext.App.Localization;

namespace PVNext.App.ViewModels.V2;

public sealed partial class ShellViewModel : ViewModelBase, IAsyncDisposable
{
    private readonly Dictionary<string, PageViewModel> _pages;

    public ShellViewModel(
        HomePageViewModel home,
        ConfigurationPageViewModel configuration,
        ProtectionPageViewModel protection,
        ScopePageViewModel scope,
        RecorderPageViewModel recorder,
        SystemPageViewModel system,
        EnergyPageViewModel energy,
        AnalysisPageViewModel analysis,
        LocalizationService localizer)
    {
        Home = home;
        Localizer = localizer;
        _pages = new Dictionary<string, PageViewModel>
        {
            [home.Key] = home,
            [configuration.Key] = configuration,
            [protection.Key] = protection,
            [scope.Key] = scope,
            [recorder.Key] = recorder,
            [system.Key] = system,
            [energy.Key] = energy,
            [analysis.Key] = analysis
        };
        NavigationItems = new ObservableCollection<NavigationItemViewModel>
        {
            new("home", "首页", "Home"),
            new("config", "配置", "Configuration"),
            new("protection", "保护", "Protection"),
            new("scope", "示波", "Oscilloscope"),
            new("recorder", "记录仪", "Recorder"),
            new("system", "系统", "System"),
            new("energy", "能量", "Energy"),
            new("analysis", "功率分析", "Power analysis")
        };
        CurrentPage = home;
        SelectedNavigation = NavigationItems[0];
        Localizer.PropertyChanged += OnLanguageChanged;
        ApplyNavigationLanguage();
    }

    public HomePageViewModel Home { get; }

    public LocalizationService Localizer { get; }

    public ObservableCollection<NavigationItemViewModel> NavigationItems { get; }

    [ObservableProperty]
    public partial PageViewModel CurrentPage { get; set; }

    [ObservableProperty]
    public partial NavigationItemViewModel SelectedNavigation { get; set; }

    [ObservableProperty]
    public partial bool IsSettingsOpen { get; set; }

    [ObservableProperty]
    public partial bool IsDarkTheme { get; set; }

    public async Task InitializeAsync()
    {
        await Home.InitializeAsync();
    }

    [RelayCommand]
    private void Navigate(NavigationItemViewModel item)
    {
        if (!_pages.TryGetValue(item.Key, out var page))
        {
            return;
        }
        SelectedNavigation = item;
        CurrentPage = page;
    }

    partial void OnSelectedNavigationChanged(NavigationItemViewModel value)
    {
        if (_pages.TryGetValue(value.Key, out var page))
        {
            CurrentPage = page;
        }
    }

    [RelayCommand]
    private void OpenConfiguration() => Navigate(NavigationItems.Single(item => item.Key == "config"));

    [RelayCommand]
    private void ToggleSettings() => IsSettingsOpen = !IsSettingsOpen;

    [RelayCommand]
    private void SetTheme(string theme)
    {
        IsDarkTheme = string.Equals(theme, "dark", StringComparison.OrdinalIgnoreCase);
        if (Application.Current is not null)
        {
            Application.Current.RequestedThemeVariant = IsDarkTheme ? ThemeVariant.Dark : ThemeVariant.Light;
        }
    }

    [RelayCommand]
    private void SelectLanguage(string languageCode)
    {
        var option = Localizer.SupportedLanguages.FirstOrDefault(language => language.Code == languageCode);
        if (option is not null)
        {
            Localizer.CurrentLanguage = option;
            ApplyNavigationLanguage();
        }
    }

    private void OnLanguageChanged(object? sender, System.ComponentModel.PropertyChangedEventArgs args) =>
        ApplyNavigationLanguage();

    private void ApplyNavigationLanguage()
    {
        var english = Localizer.CurrentLanguage.Code == LocalizationService.EnglishCode;
        foreach (var item in NavigationItems)
        {
            item.SetLanguage(english);
        }
    }

    public async ValueTask DisposeAsync()
    {
        Localizer.PropertyChanged -= OnLanguageChanged;
        await Home.DisposeAsync();
    }
}

public sealed partial class NavigationItemViewModel(string key, string chineseLabel, string englishLabel) : ObservableObject
{
    public string Key { get; } = key;

    public string ChineseLabel { get; } = chineseLabel;

    public string EnglishLabel { get; } = englishLabel;

    [ObservableProperty]
    public partial string Label { get; set; } = chineseLabel;

    public void SetLanguage(bool english) => Label = english ? EnglishLabel : ChineseLabel;
}
