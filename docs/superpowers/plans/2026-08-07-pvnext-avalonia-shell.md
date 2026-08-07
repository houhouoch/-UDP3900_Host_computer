# PVNext Avalonia Desktop Shell Implementation Plan

> **For agentic workers:** REQUIRED SUB-SKILL: Use superpowers:subagent-driven-development (recommended) or superpowers:executing-plans to implement this plan task-by-task. Steps use checkbox (`- [ ]`) syntax for tracking.

**Goal:** Translate the approved Open Design shell into the production Avalonia application with eight-page navigation, bilingual labels, and persistent Light/Dark appearance while preserving the working instrument and test features.

**Architecture:** Add UI-framework-independent navigation and appearance services, inject them into the existing `MainViewModel`, and let `App` map appearance state to Avalonia theme variants. Rebuild only the XAML shell; existing device sessions, test engine, persistence, reports, and live plot remain the functional core.

**Tech Stack:** C# 14, .NET 10, Avalonia 12.1.1, CommunityToolkit.Mvvm 8.4.2, xUnit, ScottPlot.Avalonia.

## Global Constraints

- Windows 10/11 x64; no Windows 7 support.
- Production is Avalonia XAML + MVVM; do not embed Open Design HTML, React, Electron, browser controls, or generated JavaScript.
- Light and Dark are both supported; first-run default is Light.
- Simplified Chinese and English switch at runtime and persist independently of appearance.
- Preserve simulator, TCP, NI-VISA, SCPI, test engine, SQLite, CSV/PDF, and live-chart behavior.
- Use `.dotnet/dotnet.exe` for restore, build, test, and run commands.
- Do not claim physical-instrument validation from simulator results.

---

### Task 1: Persistent appearance state

**Files:**
- Create: `src/PVNext.App/Appearance/AppTheme.cs`
- Create: `src/PVNext.App/Appearance/AppearanceService.cs`
- Modify: `src/PVNext.Infrastructure/RuntimePaths.cs`
- Test: `tests/PVNext.Integration.Tests/AppearanceServiceTests.cs`

**Interfaces:**
- Consumes: `RuntimePaths.AppearanceSettingsPath : string`.
- Produces: `enum AppTheme { Light, Dark }`; `AppearanceService.CurrentTheme : AppTheme`; `AppearanceService.SetTheme(AppTheme theme) : void`; `AppearanceService.PropertyChanged`.

- [ ] **Step 1: Write the failing appearance tests**

```csharp
[Fact]
public void MissingSettingsDefaultsToLight()
{
    using var sandbox = new TestDirectory();
    var service = new AppearanceService(new RuntimePaths(sandbox.Path));
    Assert.Equal(AppTheme.Light, service.CurrentTheme);
}

[Fact]
public void DarkThemeIsRestoredOnRestart()
{
    using var sandbox = new TestDirectory();
    var paths = new RuntimePaths(sandbox.Path);
    new AppearanceService(paths).SetTheme(AppTheme.Dark);
    Assert.Equal(AppTheme.Dark, new AppearanceService(paths).CurrentTheme);
}

[Fact]
public void MalformedSettingsFallBackToLight()
{
    using var sandbox = new TestDirectory();
    var paths = new RuntimePaths(sandbox.Path);
    File.WriteAllText(paths.AppearanceSettingsPath, "not-json");
    Assert.Equal(AppTheme.Light, new AppearanceService(paths).CurrentTheme);
}
```

- [ ] **Step 2: Run the focused tests and verify the red state**

Run: `.dotnet/dotnet.exe test tests/PVNext.Integration.Tests/PVNext.Integration.Tests.csproj --filter FullyQualifiedName~AppearanceServiceTests`

Expected: FAIL because `AppTheme`, `AppearanceService`, and `AppearanceSettingsPath` do not exist.

- [ ] **Step 3: Implement the minimal framework-independent service**

```csharp
public enum AppTheme { Light, Dark }

public sealed class AppearanceService(RuntimePaths paths) : INotifyPropertyChanged
{
    public AppTheme CurrentTheme { get; private set; } = Load(paths.AppearanceSettingsPath);

    public void SetTheme(AppTheme theme)
    {
        if (CurrentTheme == theme) return;
        CurrentTheme = theme;
        Save(paths.AppearanceSettingsPath, theme);
        PropertyChanged?.Invoke(this, new(nameof(CurrentTheme)));
    }
}
```

Use `JsonSerializer` with a small `{ "theme": "Dark" }` payload. Catch `IOException`, `UnauthorizedAccessException`, and `JsonException`; startup fallback is `AppTheme.Light`.

- [ ] **Step 4: Run focused and full tests**

Run: `.dotnet/dotnet.exe test tests/PVNext.Integration.Tests/PVNext.Integration.Tests.csproj --filter FullyQualifiedName~AppearanceServiceTests`

Expected: PASS (3 tests).

Run: `.dotnet/dotnet.exe test PVNext.sln`

Expected: all existing tests remain green.

- [ ] **Step 5: Commit the service slice**

```bash
git add src/PVNext.App/Appearance src/PVNext.Infrastructure/RuntimePaths.cs tests/PVNext.Integration.Tests/AppearanceServiceTests.cs
git commit -m "feat: persist application appearance"
```

### Task 2: Testable eight-page navigation

**Files:**
- Create: `src/PVNext.App/Navigation/WorkspacePage.cs`
- Create: `src/PVNext.App/Navigation/WorkspaceNavigationService.cs`
- Test: `tests/PVNext.Integration.Tests/WorkspaceNavigationServiceTests.cs`

**Interfaces:**
- Consumes: no UI framework types.
- Produces: `WorkspacePage` with `Home`, `Configuration`, `Protection`, `Oscilloscope`, `Recorder`, `System`, `Energy`, `PowerAnalysis`; `WorkspaceNavigationService.SelectedPage`; `Select(WorkspacePage)`; `IsHomePage` through `IsPowerAnalysisPage`; `ShowChannelNavigation`.

- [ ] **Step 1: Write failing navigation tests**

```csharp
[Fact]
public void NavigationStartsOnHome()
{
    var navigation = new WorkspaceNavigationService();
    Assert.Equal(WorkspacePage.Home, navigation.SelectedPage);
    Assert.True(navigation.IsHomePage);
}

[Theory]
[InlineData(WorkspacePage.Configuration)]
[InlineData(WorkspacePage.Protection)]
[InlineData(WorkspacePage.Oscilloscope)]
[InlineData(WorkspacePage.Recorder)]
[InlineData(WorkspacePage.System)]
[InlineData(WorkspacePage.Energy)]
[InlineData(WorkspacePage.PowerAnalysis)]
public void SelectActivatesExactlyOnePage(WorkspacePage page)
{
    var navigation = new WorkspaceNavigationService();
    navigation.Select(page);
    Assert.Equal(page, navigation.SelectedPage);
}

[Fact]
public void PowerAnalysisHidesChannelNavigation()
{
    var navigation = new WorkspaceNavigationService();
    navigation.Select(WorkspacePage.PowerAnalysis);
    Assert.False(navigation.ShowChannelNavigation);
}
```

- [ ] **Step 2: Run focused tests and verify the red state**

Run: `.dotnet/dotnet.exe test tests/PVNext.Integration.Tests/PVNext.Integration.Tests.csproj --filter FullyQualifiedName~WorkspaceNavigationServiceTests`

Expected: FAIL because the navigation types do not exist.

- [ ] **Step 3: Implement selection and derived property notification**

`Select` returns immediately for the current page. Otherwise it updates `SelectedPage`, raises `PropertyChanged` for `SelectedPage`, all eight `Is...Page` properties, and `ShowChannelNavigation`. `ShowChannelNavigation` is `SelectedPage != WorkspacePage.PowerAnalysis`.

- [ ] **Step 4: Run focused and full tests**

Run: `.dotnet/dotnet.exe test tests/PVNext.Integration.Tests/PVNext.Integration.Tests.csproj --filter FullyQualifiedName~WorkspaceNavigationServiceTests`

Expected: PASS (10 test cases).

Run: `.dotnet/dotnet.exe test PVNext.sln`

Expected: all tests pass.

- [ ] **Step 5: Commit the navigation slice**

```bash
git add src/PVNext.App/Navigation tests/PVNext.Integration.Tests/WorkspaceNavigationServiceTests.cs
git commit -m "feat: add workspace navigation state"
```

### Task 3: View-model integration and bilingual shell vocabulary

**Files:**
- Modify: `src/PVNext.App/Localization/LocalizationService.cs`
- Modify: `src/PVNext.App/ViewModels/MainViewModel.cs`
- Modify: `src/PVNext.App/App.axaml.cs`
- Test: `tests/PVNext.Integration.Tests/LocalizationServiceTests.cs`

**Interfaces:**
- Consumes: `AppearanceService`, `WorkspaceNavigationService`, and existing `LocalizationService`.
- Produces: `MainViewModel.Appearance`; `MainViewModel.Navigation`; `ThemeOptions : IReadOnlyList<LocalizedOption<AppTheme>>`; `SelectedThemeOption`; `SelectPageCommand`; localized keys for all new shell labels.

- [ ] **Step 1: Extend the localization test with shell keys**

```csharp
Assert.Equal("主页", service["NavHome"]);
Assert.Equal("浅色", service["ThemeLight"]);
service.CurrentLanguage = service.SupportedLanguages.Single(x => x.Code == "en-US");
Assert.Equal("Home", service["NavHome"]);
Assert.Equal("Dark", service["ThemeDark"]);
```

- [ ] **Step 2: Run the localization test and verify it fails**

Run: `.dotnet/dotnet.exe test tests/PVNext.Integration.Tests/PVNext.Integration.Tests.csproj --filter FullyQualifiedName~LocalizationServiceTests`

Expected: FAIL because the new keys are absent.

- [ ] **Step 3: Add complete Chinese and English shell dictionaries**

Add matching entries for `NavHome`, `NavConfiguration`, `NavProtection`, `NavOscilloscope`, `NavRecorder`, `NavSystem`, `NavEnergy`, `NavPowerAnalysis`, `ThemeLight`, `ThemeDark`, `Appearance`, `PreviousChannel`, `NextChannel`, `EmergencyStop`, page headings, and simulator/reference notices. Both dictionaries must have identical key sets.

- [ ] **Step 4: Inject services and expose commands/options**

Extend the `MainViewModel` constructor with `AppearanceService appearance` and `WorkspaceNavigationService navigation`. Add `[RelayCommand] private void SelectPage(WorkspacePage page) => Navigation.Select(page);`. Rebuild `ThemeOptions` inside `RefreshLocalizedOptions()` and preserve the selected enum across language changes. In `OnSelectedThemeOptionChanged`, call `Appearance.SetTheme(value.Value)`.

Register both services as singletons in `App.axaml.cs` before resolving `MainViewModel`.

- [ ] **Step 5: Run build and tests**

Run: `.dotnet/dotnet.exe build PVNext.sln -c Debug`

Run: `.dotnet/dotnet.exe test PVNext.sln --no-build -c Debug`

Expected: build succeeds and all tests pass.

- [ ] **Step 6: Commit integration**

```bash
git add src/PVNext.App/Localization/LocalizationService.cs src/PVNext.App/ViewModels/MainViewModel.cs src/PVNext.App/App.axaml.cs tests/PVNext.Integration.Tests/LocalizationServiceTests.cs
git commit -m "feat: integrate navigation and appearance settings"
```

### Task 4: Dual-theme Avalonia resources

**Files:**
- Modify: `src/PVNext.App/App.axaml`
- Modify: `src/PVNext.App/App.axaml.cs`
- Modify: `src/PVNext.App/Views/MainWindow.axaml.cs`

**Interfaces:**
- Consumes: `AppearanceService.CurrentTheme` and `PropertyChanged`.
- Produces: runtime mapping to `ThemeVariant.Light`/`ThemeVariant.Dark`; semantic `DynamicResource` brushes used by the shell and plot.

- [ ] **Step 1: Add Light and Dark resource dictionaries**

Define identical keys in both theme dictionaries: `ShellBrush`, `PanelBrush`, `CardBrush`, `RaisedBrush`, `LineBrush`, `PrimaryTextBrush`, `SecondaryTextBrush`, `MutedTextBrush`, `AccentBrush`, `AccentDimBrush`, `WarningBrush`, `DangerBrush`, and `ChartGridBrush`. Replace every existing `StaticResource` reference to theme-dependent brushes with `DynamicResource`.

- [ ] **Step 2: Apply and observe the chosen Avalonia theme**

```csharp
private void ApplyTheme(AppTheme theme) => RequestedThemeVariant = theme switch
{
    AppTheme.Dark => ThemeVariant.Dark,
    _ => ThemeVariant.Light
};
```

Call it before creating `MainWindow`, and subscribe to `AppearanceService.PropertyChanged` so changes redraw immediately.

- [ ] **Step 3: Keep the ScottPlot surface legible in both variants**

In the existing view-only code-behind, set plot figure/data background, axes, and grid colors from `ActualThemeVariant` before `plot.Refresh()`. Preserve the `LivePlot` name and 10 Hz bounded-buffer behavior.

- [ ] **Step 4: Build and run theme tests**

Run: `.dotnet/dotnet.exe build PVNext.sln -c Debug`

Run: `.dotnet/dotnet.exe test PVNext.sln --no-build -c Debug`

Expected: no XAML compile errors and all tests pass.

- [ ] **Step 5: Commit theme resources**

```bash
git add src/PVNext.App/App.axaml src/PVNext.App/App.axaml.cs src/PVNext.App/Views/MainWindow.axaml.cs
git commit -m "feat: add light and dark Avalonia themes"
```

### Task 5: Eight-page production shell

**Files:**
- Modify: `src/PVNext.App/Views/MainWindow.axaml`
- Modify: `DESIGN.md`
- Modify: `docs/ui-guidelines.md`

**Interfaces:**
- Consumes: `Navigation.Is...Page`, `SelectPageCommand`, `Localizer[...]`, existing connection/run/SCPI/plan commands, and `SelectedThemeOption`.
- Produces: the production desktop layout and user-visible System appearance selector.

- [ ] **Step 1: Replace the outer layout while preserving functional bindings**

Build a three-row root grid for app bar, primary navigation, and workspace. The workspace contains a compact device rail, connection toolbar, and page host. Bind eight navigation buttons to `SelectPageCommand` with enum parameters. Use `IsVisible="{Binding Navigation.IsHomePage}"` through `Navigation.IsPowerAnalysisPage` for page roots.

- [ ] **Step 2: Place existing working functions on their destination pages**

Home: live voltage/current metrics, `LivePlot`, test progress/result, run/stop. Configuration: transport/resource connect controls and engineer-only SCPI console. Recorder: sequence editor, step results, plan save/load, CSV/PDF export. System: role, language, Light/Dark appearance selectors and runtime paths. Keep `CanEditPlan`, `IsEngineerMode`, `IsOperatorMode`, command `CanExecute`, and existing validation bindings intact.

- [ ] **Step 3: Add bounded reference surfaces for the remaining pages**

Protection, Oscilloscope, Energy, and Power Analysis receive localized headings, channel context where applicable, and explicit simulator/reference labels. Do not fabricate working hardware controls. Use flat bordered sections and real engineering units; no hero cards, gradients, glass, or large shadows.

- [ ] **Step 4: Update the design contract**

Revise `DESIGN.md` and `docs/ui-guidelines.md` to describe the Expo-derived dual-theme shell, Light-first default, eight destinations, 1440 x 900 target, 1180 x 720 minimum, and hardware-validation boundary.

- [ ] **Step 5: Build, test, audit, and simulator-smoke**

Run: `.dotnet/dotnet.exe build PVNext.sln -c Debug`

Run: `.dotnet/dotnet.exe test PVNext.sln --no-build -c Debug`

Run: `.dotnet/dotnet.exe list PVNext.sln package --vulnerable --include-transitive`

Run: `pwsh -File scripts/run-ui-smoke.ps1`

Expected: build and tests pass, vulnerability output lists no vulnerable packages, and UI smoke exits successfully without an unhandled exception.

- [ ] **Step 6: Perform native visual checks**

At 1440 x 900, verify all eight navigation destinations, Chinese/English switch, Light/Dark switch, persistence after restart, channel navigation visibility, emergency-stop enablement, and absence of horizontal clipping. Save one Light and one Dark screenshot under `evidence/` only if that directory is already part of the repository's evidence policy; otherwise report the visual check without adding binary artifacts.

- [ ] **Step 7: Commit and push**

```bash
git add src/PVNext.App/Views/MainWindow.axaml DESIGN.md docs/ui-guidelines.md
git commit -m "feat: deliver PVNext desktop shell"
git push
```

If no remote is configured, keep the local commits and report that push is blocked by missing remote configuration.
