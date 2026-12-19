# CLAUDE.md

This file provides guidance to Claude Code (claude.ai/code) when working with code in this repository.

## Project Overview

Awaitick is a cross-platform event countdown application built with **Uno Platform** targeting Android, iOS, Windows, macOS, Desktop, and WebAssembly. It allows users to create and manage countdowns for important events with customizable backgrounds, notifications, and themes.

**Technology Stack:**
- Framework: Uno Platform with .NET 10.0
- UI: XAML with WinUI controls
- Architecture: MVVM using CommunityToolkit.Mvvm
- Data Storage: SQLite (sqlite-net) in `awaitick.db`
- Dependencies: Plugin.InAppBilling, CommunityToolkit.WinUI, MZikmund.Toolkit.WinUI

## Build and Development Commands

### Setup and Build
```bash
# Restore .NET workloads (required for Uno Platform)
dotnet workload restore Awaitick.slnx
dotnet workload install wasm-tools

# Build the main project (builds all target frameworks)
msbuild src/Awaitick/Awaitick.csproj /r

# Build solution
msbuild Awaitick.slnx /r
```

### Platform-Specific Development
- **Solution file**: `Awaitick.slnx`
- **Main project**: `src/Awaitick/Awaitick.csproj`
- **Core library**: `src/Awaitick.Core/Awaitick.Core.csproj`

The project uses **Central Package Management** with versions defined in `src/Directory.Packages.props`.

## Architecture and Code Organization

### Project Structure
```
src/
├── Awaitick/              # Main application with UI and platform-specific implementations
│   ├── Views/            # XAML pages (MainView, AllEventsView, CountdownEditorView, etc.)
│   ├── Controls/         # Custom UI controls
│   ├── Platforms/        # Platform-specific entry points (Android, iOS, Desktop, WASM)
│   ├── Services/         # Platform-specific service implementations
│   ├── Converters/       # XAML value converters
│   ├── Business/         # App-specific business logic
│   └── WindowShell.xaml  # App shell with navigation frame
│
└── Awaitick.Core/         # Platform-agnostic shared library
    ├── ViewModels/       # All ViewModels (MainViewModel, CountdownEditorViewModel, etc.)
    ├── Services/         # Service interfaces and shared implementations
    ├── Models/           # Data models and entities
    ├── Infrastructure/   # Core infrastructure (IoC, IApplication, IWindowShell)
    ├── Messages/         # CommunityToolkit.Mvvm messages for MVVM communication
    └── Configuration/    # App configuration classes
```

### Key Architectural Patterns

**Dependency Injection:**
- All services and ViewModels are registered in `App.xaml.cs` (`ConfigureServices` method)
- Uses Microsoft.Extensions.DependencyInjection with scoped lifetimes per window
- `WindowShell` creates a scoped `IServiceProvider` for each window instance
- Static `IoC` class (`Awaitick.Core.Infrastructure.IoC`) provides service locator pattern for scenarios where DI isn't available

**MVVM Pattern:**
- ViewModels use `[ObservableProperty]` and `[RelayCommand]` source generators from CommunityToolkit.Mvvm
- All ViewModels inherit from `ViewModelBase` (which extends `ObservableRecipient`)
- Views are linked to ViewModels via navigation service registration
- `IMessenger` (WeakReferenceMessenger) used for cross-ViewModel communication (e.g., `CountdownDeletedMessage`)

**Navigation:**
- `INavigationService` handles type-based navigation (e.g., `Navigate<MainViewModel>()`)
- Views registered automatically via `RegisterViewsFromAssembly`
- Navigation parameters passed as typed models (e.g., `CountdownEditorViewModel.NavigationModel`)
- ViewModels can implement `ViewNavigatedTo(object? parameter)` lifecycle method

**Data Layer:**
- `IDataService` interface abstracts data operations
- `SqliteDataService` stores events in `awaitick.db` (table `EventCountdowns`); `FileDataService` (`events.data` JSON) is legacy and not registered
- Schema changes go through `CreateTableAsync`, so new columns must be nullable; `SqliteMigrationTests` opens a database made by the shipped schema
- SQLite returns dates in UTC; `EventCountdownMapper` hands them out in local time
- Data initialized asynchronously during app startup (`Host.Services.GetRequiredService<IDataService>().InitializeAsync()`)
- `ICountdownsDataService` provides higher-level countdown-specific operations

**Platform Abstraction:**
- Service interfaces defined in `Awaitick.Core/Services/` subdirectories
- Platform implementations in `Awaitick/Services/` or platform-specific using conditional compilation
- Common platform abstractions:
  - `IFileService`: File I/O operations
  - `IScheduledNotificationService`: Local notifications
  - `ITileService`: Live tiles (Windows)
  - `IImagePickerService`: Image selection
  - `IThemeManager`: Theme switching
  - `IStoreService`: In-app purchases (with `FakeStoreService` for DEBUG, `ProStoreService` for HAS_UNO)

**Conditional Compilation:**
- `HAS_UNO`: Defined for non-Windows platforms (Android, iOS, WASM, etc.)
- Platform-specific: `__ANDROID__`, `__IOS__`, `__WASM__`, etc.
- Example in `App.xaml.cs:149-155` for store service registration

## MVVM Conventions

**ViewModel Implementation:**
```csharp
public partial class MyViewModel : ViewModelBase
{
    [ObservableProperty]
    private string title = "Default";  // Generates public Title property

    [RelayCommand]
    private async Task LoadDataAsync()  // Generates LoadDataCommand
    {
        // Implementation
    }
}
```

**Service Registration:**
```csharp
// In App.xaml.cs ConfigureServices():
services.AddScoped<MainViewModel>();           // ViewModels typically scoped
services.AddSingleton<IDataService, SqliteDataService>();  // Data services singleton
services.AddTransient<CountdownEditorViewModel>();       // Editor can be transient
```

**Navigation with Parameters:**
```csharp
// Define navigation model as nested class in ViewModel
public class NavigationModel
{
    public EditorMode Mode { get; set; }
}

// Navigate with typed parameter
_navigationService.Navigate<CountdownEditorViewModel>(new NavigationModel { Mode = EditorMode.Add });

// Handle in target ViewModel
public override void ViewNavigatedTo(object? parameter)
{
    var model = parameter as NavigationModel;
    // Use model
}
```

## Key Components and Services

**Window Shell (`WindowShell.xaml`):**
- Root page containing navigation Frame (`InnerFrame`)
- Creates scoped ServiceProvider per window
- Handles custom title bar and Mica backdrop on Windows
- Initializes theme via `IThemeManager`

**Home page (`MainView`, `MainViewModel`):**
- One immersive page: the shown event fills the window as an `EventStage` (photo, shade, text layout, celebration effect). There is no separate detail page.
- Two modes: previews (strip of event tiles, `EventStrip`) and dots (`PageDots`, the calm mode). `HomeModeController` (Core, `Services/Home`) decides the mode, what fades and when; `HomeMetrics` sizes the strip and tiles; `Views/Home/HomeChrome` applies it. Buttons and strip fade after 8 s (previews) or 3 s (dots, one event); a key or touch wakes them.
- Swiping between events is `Controls/Composition/StageSwiper` (`.Windows.cs` with InteractionTracker, `.Uno.cs` with manipulation events and storyboards).
- All events (`AllEventsView`, `TileGrid`) lists every event with sorting; `NewCountdownView` picks a starting point; `OnboardingView` is the first start; `WelcomePanel` shows when there are no events.
- `MainViewModel` keeps `ObservableCollection<CountdownViewModel>`, listens to `IMessenger` and checks the Pro licence.

**EventStage (`Controls/EventStage`):**
- Takes a `CountdownViewModel`; shows one layout from `Controls/Layouts` (Big number, Classic, Photo first, Cards, Rings, Sleeps), the photo (`MovingPhoto`), the shade (`StageShade`) and celebration effects (`CelebrationOverlay`).
- The editor uses the same stage, so editing happens on the photo.
- Rules live in Core, so they have tests: `Services/Display` (`TextLegibility`, `PhotoFrame`, `PhotoLoads`, `LayoutAccess`, `CelebrationPlanner`, `CelebrationCue`, `StageMetrics`, `DigitFit`, text formatters) and `Services/Home`.

**Countdown Editor (`CountdownEditorViewModel`, `CountdownEditorView`):**
- Add/Edit via `EditorMode`; the event is edited live on the stage, with four panels in `Controls/Editor`: When (name, date, repeat), Photo (picker, strength, position, movement), Style (layout, font, text colour), Party (celebration message, effect, try it).
- Pro-gated parts (Cards, Rings, Sleeps, repeat) go through `LayoutAccess` and the store service; saving updates scheduled notifications.

**Services Organization:**
- Each service type in its own subdirectory under `Services/`
- Interface file (e.g., `INavigationService.cs`) alongside implementation
- Platform-specific implementations in main `Awaitick` project
- Shared implementations in `Awaitick.Core`

## Testing

Unit tests live in `tests/Awaitick.Core.Tests` (MSTest on Microsoft.Testing.Platform) and target `Awaitick.Core` through its plain `net10.0` target framework.

```bash
dotnet test tests/Awaitick.Core.Tests/Awaitick.Core.Tests.csproj
```

- Tests read the real `Resources.resw` files (`ReswStringLocalizer`), so user-facing strings are checked in English and Czech
- Hand-written fakes live in `tests/Awaitick.Core.Tests/Helpers`; keep UI-free logic in small classes so it can be tested without the app

## Recurring events

- An event repeats when it has a `Recurrence` rule and a `SeriesStart`; `TargetDateTime` is always the occurrence being counted down to
- `RecurrenceCalculator` (pure; time zone and "now" passed in) works out occurrences; `CountdownRolloverService` moves `TargetDateTime` forward once the celebration (`CelebrationMinutes`) is over: at start-up, on the main page and live
- Rules are stored as iCalendar `RRULE` text (`RecurrenceRuleSerializer`), calculated dates such as Easter as `X-AWAITICK-DATE`
- Only the editor is Pro-gated; rollover and notifications never check the licence
- Add strings to both languages with `perl tools/Add-ResourceStrings.pl <tsv>` (key, en-US, cs-CZ per line)

## Development Notes

**Nullable Reference Types:** Enabled project-wide via `<Nullable>enable</Nullable>`

**Implicit Usings:** Enabled via `<ImplicitUsings>enable</ImplicitUsings>` with global usings in `GlobalUsings.cs`

**Hot Reload:** Supported via Uno Platform - use during development for faster iteration

**Uno Features:** Configured in `.csproj` files via `<UnoFeatures>` (Hosting, Mvvm, Configuration, Localization, Serialization, Toolkit, SkiaRenderer)

**WebAssembly:** Enables IndexedDB file system via `<WasmShellEnableIDBFS>true</WasmShellEnableIDBFS>`

**Localization:** Configured via `UseLocalization()` in app builder, resources in `Strings/` directory

**Source Generators:** Uses CommunityToolkit.Mvvm source generators - be aware of generated code when debugging (partial properties/commands)

## Extending the stage

- **A layout:** add a value to `CountdownLayout` (Core), a `<Name>Layout.xaml` control in `Controls/Layouts` reading `StageState`, one line in `EventStage.ShowLayout`, a name string and a tile in `StylePanel`; decide in `LayoutAccess` whether it is free or Pro. Add rules (what shows when) to Core with tests first.
- **A font:** add a value to `CountdownFont`, the file to `Assets/Fonts` and one line in `CountdownFonts`; all fonts are free. Check the licence and, if the file is modified, the Reserved Font Name.
- **A celebration effect:** add a value to `CelebrationEffect`, a recipe in `CelebrationPlanner` (pure, seeded, tested at several sizes) and let `CelebrationOverlay` play it; effects play once per celebration (`CelebrationCue`), never with system animations off or in high contrast.
- Anything that needs composition APIs Uno lacks goes in `<Name>.Windows.cs` (`#if !HAS_UNO`) with a plainer `<Name>.Uno.cs` and a `// Uno:` note.

## Checking a change

- Tests: `dotnet test tests/Awaitick.Core.Tests/Awaitick.Core.Tests.csproj`.
- Build the Windows head with MSBuild (`/p:TargetFramework=net10.0-windows10.0.26100`); `dotnet build` of the app fails by design (UNOB0008). Other heads: `net10.0-desktop`, `-android`, `-ios`, `-browserwasm`.
- Run it in the Windows Sandbox (`winapp run <bin folder> --on sandbox --detach`, then `winapp ui ... --on sandbox`) and look at every screen in light, dark and high contrast, at phone and laptop sizes, in Czech, and with system animations off.
