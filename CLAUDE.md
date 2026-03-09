# EPIC — EVE Personal Industry Calculator

A cross-platform desktop application for EVE Online industry and market analysis, built with .NET 9, Avalonia UI, and CommunityToolkit.Mvvm.

## Tech Stack

- **.NET 9** (preview SDK 10.0.100-rc.1)
- **Avalonia UI 11.3.2** with FluentTheme and DataGrid
- **CommunityToolkit.Mvvm 8.4.0** — `[ObservableProperty]`, `[RelayCommand]`, `ObservableObject`
- **Flurl.Http 4.0.2** — fluent HTTP client for ESI API
- **EF Core 9 + SQLite** — two databases (read-only SDE, read-write local)
- **NodaTime 3.2.2** — `Instant` for all timestamps
- **HybridCache** — in-process caching with ETag support for ESI responses
- **Polly** — resilience (retry, circuit breaker, concurrency limiter)
- **Serilog** — logging to console
- **Central Package Management** — all versions in `Directory.Packages.props`

## Solution Structure

```
EveOnline.Industry.sln
├── EveOnline.Core/                        # Strongly-typed ID primitives (26 types)
├── EveOnline.Esi.Client/                  # ESI HTTP client (Market, Industry, Wallet, Skill)
├── EveOnline.Esi.Client.Extensions.DI/    # DI registration for ESI client
├── EveOnline.Industry/                    # Main app library (Views, ViewModels, Services)
│   ├── Authentication/                    # OAuth 2.0 PKCE flow for EVE SSO
│   ├── Helpers/                           # BindingProxy for DataGrid column binding
│   ├── Services/                          # AuthenticationService, StructureSettingsService
│   ├── ViewModels/                        # MainViewModel, StructureOrders, MyOrders, Settings, BlueprintLibrary
│   ├── Views/                             # Avalonia XAML views
│   └── Assets/sde/evedata.sqlite          # EVE SDE database (read-only, committed)
├── EveOnline.Industry.Desktop/            # WinExe entry point (thin bootstrap)
├── EveOnline.Industry.Domain/             # Domain aggregates (Character, Blueprint, AuthToken)
├── EveOnline.Industry.Infrastructure.Local/       # Local SQLite DB (characters, auth tokens)
├── EveOnline.Industry.Infrastructure.DummyExecutable/  # EF CLI host for migrations/scaffold
├── EveOnline.Industry.StaticData.Infrastructure/  # EF DbContext for SDE (~60 DbSets)
├── EveOnline.StaticDataExport.Core/       # YAML SDE domain models
├── EveOnline.StaticDataExport.Parser/     # YAML SDE parser console app
└── EveOnline.StaticDataExport.Tests.Unit/ # TUnit tests for SDE parsers
```

## Key Architectural Patterns

### Two SQLite Databases
- **`Assets/sde/evedata.sqlite`** — read-only EVE static data (types, market groups, blueprints, etc.). Registered as `EveOnlineDbContext` with `Mode=ReadOnly`.
- **`localdata.db`** — read-write local state (character auth tokens). Registered as `LocalDbContext` with EF migrations. Migrated on app startup.

### Strongly-Typed IDs
Every EVE entity ID is a `readonly record struct` in `EveOnline.Core.Ids` (e.g. `CharacterId`, `RegionId`, `TypeId`). They have JSON converters, `IParsable<T>`, implicit `long` conversion, and EF value converters registered in `LocalDbContext.ConfigureConventions`.

### MVVM Navigation
- `MainViewModel` owns a `NavigationItems` collection of `NavigationItem` objects with lazy `Factory` functions.
- `SelectedNavigationItem` triggers `CurrentView = item.Factory()`.
- `ViewLocator` resolves View type from ViewModel type by replacing `"ViewModel"` with `"View"` in the type name.
- Nav items can require authentication; they're hidden when `IsAuthenticated` is false.

### DI Setup
Manual DI in `App.axaml.cs` using `Microsoft.Extensions.DependencyInjection`. No generic host. `MainViewModel` is the only VM registered; child VMs are created by navigation factories.

### BindingProxy Pattern
DataGrid columns aren't in the visual tree, so they can't inherit DataContext. `Helpers/BindingProxy` (an `AvaloniaObject` with a `StyledProperty<object?> Data`) is declared as a `StaticResource` and bound to the VM. Columns bind `IsVisible` through it: `{Binding Data.ShowXColumn, Source={StaticResource Proxy}}`.

### Compiled Bindings
`AvaloniaUseCompiledBindingsByDefault=true` in the main csproj. The DataGrid in `StructureOrdersView` opts out with `x:CompileBindings="False"` for reflection-based bindings.

### ESI Client
- Sub-clients: `MarketClient`, `IndustryClient`, `WalletClient`, `SkillClient` — all inherit `EsiClientBase`.
- All use `HybridCache.GetOrCreateAsync()` with per-endpoint TTLs matching ESI cache timers.
- ETag conditional requests via `EsiCachingExtensions`.
- Named `"esi"` HttpClient with resilience pipeline: concurrency limiter (10) → circuit breaker → retry (3x exponential backoff).
- Bearer token injected via `BearerTokenHttpClientMiddleware`.

### Authentication
OAuth 2.0 PKCE flow against `login.eveonline.com`. Local `HttpListener` on `http://localhost:6789/` handles the callback. Tokens stored in `localdata.db`, auto-refreshed when within 60s of expiry. `TryRestoreSession()` on startup for auto-login.

## Build & Run

```bash
dotnet build
dotnet run --project EveOnline.Industry.Desktop
```

## EF Migrations (Local DB)

```bash
# From EveOnline.Industry.Infrastructure.Local/
dotnet ef migrations add <Name> -s ../EveOnline.Industry.Infrastructure.DummyExecutable/
```

## SDE Scaffold

```bash
# From EveOnline.Industry.StaticData.Infrastructure/
dotnet ef dbcontext scaffold "Data Source=../EveOnline.Industry/Assets/sde/evedata.sqlite" \
  Microsoft.EntityFrameworkCore.Sqlite \
  -s ../EveOnline.Industry.Infrastructure.DummyExecutable/ \
  -c EveOnlineDbContext --output-dir "./Entities" --force
```

## Current Views

| View | ViewModel | Status |
|------|-----------|--------|
| BlueprintLibraryView | BlueprintLibraryViewModel | Stub |
| MyOrdersView | MyOrdersViewModel | Functional |
| StructureOrdersView | StructureOrdersViewModel | Functional — grouped DataGrid with column visibility toggles |
| SettingsView | SettingsViewModel | Functional — add/remove known structures |

## Config

`appsettings.json` contains the ESI OAuth `ClientId`, `CallbackUrl`, and 26 ESI scopes. The client ID is for the EPIC app registered on the EVE developer portal.
