# PVNext Avalonia Desktop Shell Design

## Status and approved baseline

This specification translates the user-approved Open Design prototype into the shipping Avalonia application. The approved baseline is the eight-page desktop shell in `pvnext-expo-functional-v1`, including top-level navigation, device/channel context, Simplified Chinese and English, and user-selectable light and dark appearance.

The Open Design HTML remains a visual reference only. Production stays C# + .NET 10 + Avalonia XAML + MVVM and does not embed a browser, React, Electron, or generated JavaScript.

## Delivery boundary

This increment delivers a usable application shell without replacing proven functional code:

- Eight top-level destinations: Home, Configuration, Protection, Oscilloscope, Recorder, System, Energy, and Power Analysis.
- A persistent Light/Dark selector in System settings, with Light as the first-run default.
- Runtime Simplified Chinese/English switching for all new shell text.
- Existing simulator connection, TCP/NI-VISA selection, live measurements, ScottPlot chart, SCPI console, sequence editor, test execution, results, and export functions remain reachable.
- The shell must work without physical instruments and must not claim that placeholder/reference views are hardware-validated.

Hardware-specific expansion of every PV2700 screen is outside this increment. Each new page is a stable navigation destination and hosts either an existing working function or an explicitly labeled simulator/reference surface.

## Information architecture

The window uses three persistent regions:

1. App bar: ITECH/PVNext identity, current connection state, language access, System settings access, and emergency stop.
2. Primary navigation: eight destinations with stable order and localized labels.
3. Workspace: a compact device/channel rail, a connection toolbar, and the selected page content.

Home is the operational overview and contains live voltage/current/power metrics, the live plot, run controls, progress, and results. Configuration contains transport/resource selection and engineer-only SCPI tools. Recorder contains the plan/sequence workflow. System contains role, language, appearance, data locations, and runtime diagnostics. Protection, Oscilloscope, Energy, and Power Analysis are first-class destinations with simulator/reference content ready for later hardware wiring.

Channel previous/next controls are shown on channel-oriented pages and hidden on Power Analysis, which aggregates channels.

## State and interfaces

### Navigation

`WorkspacePage` is an enum with the eight stable destinations. `WorkspaceNavigationService` owns `SelectedPage`, defaults to `Home`, exposes `Select(WorkspacePage)`, and raises `PropertyChanged` for the selected page and derived visibility properties. It contains no Avalonia types so it can be tested without a UI runtime.

`MainViewModel` exposes the navigation service and a relay command that accepts `WorkspacePage`. XAML uses derived boolean properties (`IsHomePage`, `IsConfigurationPage`, and so on) rather than a converter layer.

### Appearance

`AppTheme` contains `Light` and `Dark`. `AppearanceService` owns `CurrentTheme`, defaults to `Light`, persists a case-insensitive string value to `%LOCALAPPDATA%\ITECH\PVNext\data\appearance.json`, and falls back to Light for missing, malformed, or unsupported values.

Avalonia integration is confined to `App.axaml.cs`: map `AppTheme.Light` to `ThemeVariant.Light` and `AppTheme.Dark` to `ThemeVariant.Dark` at startup and after changes. The service itself has no Avalonia dependency.

Theme colors are supplied through `ResourceDictionary.ThemeDictionaries`. All brushes referenced by views use `DynamicResource`, allowing an immediate runtime redraw. Both variants preserve semantic colors: green for connected/PASS, amber for warning, and red for fault/stop.

### Localization

The existing `LocalizationService` remains the language authority and continues to persist language independently. It gains keys for the eight page names, appearance settings, channel navigation, page headings, and reference/simulator notices. Theme choices are exposed as localized `LocalizedOption<AppTheme>` values while the persisted value remains the stable enum name.

## Visual rules

- Desktop application chrome, not a marketing dashboard: no hero card, gradient, glass effect, floating panel, or exaggerated shadow.
- Flat Expo-derived hierarchy: restrained borders, 4-8 px radii, aligned 8 px spacing, compact controls, clear group labels.
- Light theme uses neutral off-white workspace surfaces and dark text. Dark theme uses graphite/navy surfaces, not pure black.
- Inter is used for UI with Microsoft YaHei UI fallback; numeric and SCPI content use Cascadia Mono/Consolas.
- Target 1440 x 900; minimum 1180 x 720. Horizontal clipping is a failure.
- Color never carries state alone; state text and icons remain present.

## Error handling and persistence

- Appearance persistence failures must not prevent startup; use the safe Light fallback and keep the current session usable.
- Invalid persisted page state is not supported because page selection is session-only and always starts at Home.
- Instrument errors continue through existing status/error handling and are not swallowed by the new shell.
- Emergency stop remains visually distinct and invokes the existing stop command only when a run is active.

## Verification

The increment is complete only when:

- Tests prove Light is the default, Dark persists across service recreation, and malformed appearance JSON falls back to Light.
- Tests prove navigation starts on Home, selects every destination, and hides channel navigation on Power Analysis.
- The solution builds with the repository-local `.dotnet/dotnet.exe`.
- All existing and new tests pass.
- Dependency vulnerability audit reports no known vulnerable packages.
- The simulator UI smoke script starts the application without an unhandled exception.
- A manual/native screenshot check confirms both themes, Chinese/English text, all eight destinations, and no clipping at 1440 x 900.

Physical NI-VISA hardware verification remains reported separately and is not implied by simulator success.
