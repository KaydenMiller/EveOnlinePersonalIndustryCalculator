# EPIC — EVE Personal Industry Calculator

A cross-platform desktop application for EVE Online industry and market analysis, built with .NET 9, Avalonia UI, and CommunityToolkit.Mvvm.

## General Project standards and Agent information
Please read all files in the `.agent` directory at the root of the repository.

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
- **TUnit** - Unit testing package

## Unit tests
Every new feature should include unit tests to cover the core functionailty of that feature. The tests should be comprehensive 
but should cover the behavior of the feature more than they should worry about test "coverage".

We use TUnit for our tests.

## Logging, Metrics, and Observability
The application is a desktop application so all logs, metrics and traces that are gathered need to be output to a file.
These files should be capped at 5MB in size and should be rolling over the period of a week. 
Logs, Metrics and traces should be split into different files so that they are easier to filter. The formats should be 
compatable with Open-Telemetry so that they can be added into a log or trace viewer like grafana. Logs themselves should be
in json format so that they can be queried.

The logging provider uses Microsoft's ILogger implementation but is powered by the Serilog provider. 
All telemetry such as metrics and traces should be done using the OpenTelemetry tools where possible.

### Requirements
All processing methods should be wrapped in a span
All methods that perform actions that can fail should be logged.
All methods that require user input should be logged.
All database calls should be logged, but the queries themselves should be debug logs.
All database calls should be wrapped in a span.
All calls to an external service should be wrapped in a span and logged.
All failures should be marked on the associated span.

## ESI Endpoints
All ESI Endpoints must follow the CCP guildlines for ESI. These guidelines are located here.
- https://developers.eveonline.com/docs/services/esi/overview/ 
- https://developers.eveonline.com/docs/services/esi/rate-limiting/ (Highly Improtant)
- https://developers.eveonline.com/docs/services/esi/pagination/cursor-based/ (Highly Important)
- https://developers.eveonline.com/docs/services/esi/best-practices/ (Highly Imporant)
- https://developers.eveonline.com/docs/services/esi/endpoints/

### Other Useful Information related to 3rd party developers
- https://developers.eveonline.com/docs/services/iec/
- https://developers.eveonline.com/docs/services/image-server/
- https://developers.eveonline.com/docs/guides/fitting/
- https://developers.eveonline.com/docs/guides/id-ranges/
- https://developers.eveonline.com/docs/guides/pi/
- https://developers.eveonline.com/docs/guides/system-security/
- https://developers.eveonline.com/docs/guides/useful-formulae/
- https://developers.eveonline.com/docs/community/

## Domain Driven Design
This project trys to follow the prinicpals of domain driven design. Where possible we should not have annemic domain models. 
We should use aggregates and aggregate roots based on the domain that they are associated with. Concepts and simple values should be created
as strongly typed Ids or as value objects where applicable.

## Database Tools
### Entity Framework Core

### Dapper
When to use:
    - High performance queries or queries that would be to complicated to represent with Entity Framework Linq / Fluent api queries.



## Solution Structure

```
EveOnline.Industry.sln
├── EveOnline.Core/                        # Strongly-typed ID primitives (26 types)
├── EveOnline.Esi.Client/                  # ESI HTTP client (Market, Industry, Wallet, Skill)
├── EveOnline.Esi.Client.Extensions.DI/    # DI registration for ESI client
├── EveOnline.Industry/                    # Main app library (Views, ViewModels, Services)
│   ├── Authentication/                    # OAuth 2.0 PKCE flow for EVE SSO
│   ├── Controls/                          # NumericTextBox custom control
│   ├── Helpers/                           # BindingProxy, LevenshteinDistance, SearchHelpers, IskConverter, DataGridAutoSizeBehavior
│   ├── Services/                          # Auth, MarketSync, StructureSettings, UserPreferences, Theme, Clipboard, Watchlist, HaulingRate
│   ├── ViewModels/                        # MainViewModel, StructureOrders, MarketComparison, MyOrders, Settings, HaulingRates, BlueprintLibrary
│   ├── Views/                             # Avalonia XAML views + ConfirmationDialog
│   └── Assets/
│       ├── sde/evedata.sqlite             # EVE SDE database (read-only, committed)
│       └── EPIC_Icon.png                  # App icon (used in MainWindow.axaml)
├── EveOnline.Industry.Desktop/            # WinExe entry point (thin bootstrap)
├── EveOnline.Industry.Domain/             # Domain aggregates (Character, Blueprint, AuthToken, StructureMarket)
├── EveOnline.Industry.Infrastructure.Local/       # Local SQLite DB (characters, auth tokens, market data)
│   └── Persistance/                       # StructureMarketRepository, DTOs, CharacterRepository
├── EveOnline.Industry.Infrastructure.DummyExecutable/  # EF CLI host for migrations/scaffold
├── EveOnline.Industry.StaticData.Infrastructure/  # EF DbContext for SDE (~60 DbSets)
├── EveOnline.StaticDataExport.Core/       # YAML SDE domain models
├── EveOnline.StaticDataExport.Parser/     # YAML SDE parser console app
└── EveOnline.StaticDataExport.Tests.Unit/ # TUnit tests for SDE parsers
```

## Key Architectural Patterns

### Three SQLite Databases
- **`Assets/sde/evedata.sqlite`** — read-only EVE static data (types, market groups, blueprints, etc.). Registered as `EveOnlineDbContext` with `Mode=ReadOnly`.
- **`localdata.db`** — read-write local state (characters, auth tokens, market data). Registered as `LocalDbContext` with EF migrations. Migrated on app startup.
- **`esicache.db`** — L2 distributed cache for ESI HTTP responses (ETag-based).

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
`AvaloniaUseCompiledBindingsByDefault=true` in the main csproj. DataGrids opt out with `x:CompileBindings="False"` for reflection-based bindings.

### ESI Client
- Sub-clients: `MarketClient`, `IndustryClient`, `WalletClient`, `SkillClient`, `UiClient` — all inherit `EsiClientBase`.
- All use `HybridCache.GetOrCreateAsync()` with per-endpoint TTLs matching ESI cache timers.
- ETag conditional requests via `EsiCachingExtensions`.
- Named `"esi"` HttpClient with resilience pipeline: concurrency limiter (10) → circuit breaker → retry (3x exponential backoff).
- Bearer token injected via `BearerTokenHttpClientMiddleware`.
- ESI pagination: `X-Pages` response header gives total page count.
- ESI rate limits: `X-ESI-Error-Limit-Remain` (100 errors/60s window), `X-ESI-Error-Limit-Reset`.

### Authentication
OAuth 2.0 PKCE flow against `login.eveonline.com`. Local `HttpListener` on `http://localhost:6789/` handles the callback. Tokens stored in `localdata.db`, auto-refreshed when within 60s of expiry. `TryRestoreSession()` on startup for auto-login.

### ESI Sync & Cooldown
- `MarketSyncService` syncs market data from ESI. Uses `SemaphoreSlim(5)` for concurrency.
- `MainViewModel` tracks last sync time and enforces a 30-minute cooldown. If user tries to sync faster, a `ConfirmationDialog` prompts for confirmation.
- `ConfirmAction` callback pattern (`Func<string, string, Task<bool>>`) allows ViewModel to trigger modal dialogs without referencing View types. Wired in `MainView.axaml.cs` via `DataContextChanged`.

### ESI UI Client (`UiClient`)
Fire-and-forget POST endpoints for in-game UI integration:
- `OpenMarketDetailsAsync(int typeId)` — opens market window for an item type
- `OpenInfoWindowAsync(int typeId)` — opens info window
- `SetWaypointAsync(long destinationId, ...)` — sets autopilot waypoint

### Clipboard Service (`ClipboardService`)
Singleton registered in DI. Provides `CopyCellAsync`, `CopyRowAsync`, `CopyGridAsync` for TSV clipboard operations. Uses `TopLevel.GetTopLevel(control)?.Clipboard`.

### Watchlist Service (`WatchlistService`)
Persists up to 10 pinned items (`TypeId`, `TypeName`, `AddedAt`) via `UserPreferencesService`. Sidebar in `MainView.axaml` shows watchlist; clicking navigates to Structure Orders pre-searched.

### Hauling Rate Service (`HaulingRateService`)
Manages hauling routes with per-m³ rate, minimum rate, full-load rate, and full-load capacity. Three-tier transport cost calculation:
- `CalculatePerUnitCost(route, volumeM3)` — returns per-unit cost, choosing min of per-m³ vs full-load effective rate
- `CalculateTotalTransportCost(route, volumeM3PerUnit, units)` — returns `(double Cost, TransportRateType RateType)` tuple. Applies minimum rate floor (`Math.Max`), then compares against full-load cost (`Math.Min`).
- `TransportRateType` enum: `PerM3`, `Minimum`, `FullLoad`

### DataGrid Patterns

#### Auto-Size Behavior (`DataGridAutoSizeBehavior`)
Attached behavior enabling Excel-like double-click on column header to auto-size. Usage: `helpers:DataGridAutoSizeBehavior.EnableAutoSize="True"`. Finds column index via visual tree parent's children.

#### Right-Aligned Financial Columns
Style `DataGridCell.right` sets `HorizontalContentAlignment="Right"`. Applied via `CellStyleClasses="right"` on `DataGridTextColumn`. For `DataGridTemplateColumn`, use `HorizontalAlignment="Right"` on the inner `TextBlock`.

#### ISK Formatting & Coloring
- `IskConverter` — `IValueConverter` formatting numbers as ISK (`N0`), volume (`N0`), percentage (`N1%`), m³ (`N1`). Parameter selects format: `isk`, `vol`, `pct`, `m3`.
- `IskBrushConverter` — `IValueConverter` returning colored brushes for positive/negative numeric values. Static `PositiveBrush`/`NegativeBrush` set by `ThemeService`.

### Volume: Packaged vs Unpackaged
Ships have two volumes in the SDE: unpackaged (assembled, e.g., Drake 252,000 m³) and packaged (transport, e.g., Drake 50,000 m³). The `invVolumes` table contains packaged volumes for ~548 ship types. `MarketSyncService` prefers packaged volume from `invVolumes` when available. ESI fallback uses `PackagedVolume ?? Volume` from `EsiTypeInfo`.

### Context Menus
DataGrid rows use context menus bound through `BindingProxy`. Common items: Copy Row, Copy All, Open Market in Game, Show Info in Game, Exclude Item, Add to Watchlist. Defined in `DataGrid.Styles > Style Selector="DataGridRow" > Setter Property="ContextMenu"`.

### Keyboard Shortcuts
- `Ctrl+1..6` → navigate to view by index (global, in `MainView.axaml`)
- `Ctrl+Shift+S` → sync ESI data (global)
- `Ctrl+F` → focus search box (per-view)
- `Enter` → execute primary action (per-view)
- `Escape` → clear search text (per-view)
- `Ctrl+C` → copy selected DataGrid rows (per-view)

## Market Data Architecture

### Domain
- `StructureMarket` aggregate in `Domain/Aggregates/Market/` — in-memory only, not persisted directly. Has `SyncedAt` (`NodaTime.Instant`) timestamp.
- `MarketOrder.MarketGroupId` is actually `type_id` from ESI (naming mismatch). Use `.Value` to look up `InvTypes.TypeId` in SDE.
- Domain project (`EveOnline.Industry.Domain`) references only `EveOnline.Core` — cannot reference ESI client models.

### Repository (`StructureMarketRepository`)
- `ReplaceAsync` — bulk replaces all market data for a structure.
- `GetItemSummariesAsync(StructureId)` — aggregate SQL query returning one row per item type with best prices, volumes, order counts. Used by Structure Orders left panel.
- `GetOrdersForTypeAsync(StructureId, typeId)` — detail SQL query for a single item's orders. Used by Structure Orders right panel.
- `CompareStructuresAsync(source, dest, filters...)` — cross-structure comparison with dynamic WHERE clauses via `SqliteParameter`. Used by Market Compare.
- `GetLatestSyncTimeAsync()` — returns most recent `SyncedAt` across all structures.
- `HasData(StructureId)` — quick existence check.

### DTOs
- `MarketItemSummaryDto` — item list with aggregated stats (TypeId, TypeName, CategoryPath, prices, volumes, counts).
- `OrderDetailDto` — individual order detail (OrderId, Price, VolumeRemaining, IsBuyOrder, etc.).
- `MarketComparisonDto` — cross-structure comparison result row.

## Structure Orders Page (Master-Detail)

Left panel is a `TreeView` of market categories built from `MarketCategoryNode`. Right panel shows sell/buy order `DataGrid`s for the selected item.

### Performance Patterns (Critical)
- **TreeView cannot handle thousands of expanded nodes.** When searching, `BuildFilteredTree` sets `IsExpanded = true` on all folders. With 10K+ matching items, the TreeView creates containers for each, freezing the UI for minutes.
- **Search results are capped at 200 items** (`BuildFilteredTree(maxResults: 200)`) to prevent TreeView render freezing. Status text shows "Showing 200 of N matches — narrow your search" when capped.
- **Collection swap, not Clear/Add loop.** `CategoryNodes` is an `[ObservableProperty]` of `IReadOnlyList<MarketCategoryNode>`, swapped in one shot. A single property-change notification makes the TreeView rebind once, vs. N removal + N addition notifications with layout passes for each.
- **Search debounce is 1000ms.** `OnSearchTextChanged` → `DebouncedSearchAsync()` cancels previous pending search, waits 1s, then builds tree on a background thread via `Task.Run`.
- **All SQL queries run on `Task.Run`** because SQLite async is synchronous under the hood and would block the UI thread.
- **Filter/tree building runs on background thread** — `ApplyItemFilters` and `MarketCategoryNode.BuildTree/BuildFilteredTree` execute inside `Task.Run`, only the final collection assignment happens on the UI thread.

### Fuzzy Search (`SearchHelpers.FuzzyMatch`)
Two-tier matching used by both Structure Orders and Market Compare:
1. **Case-insensitive substring contains** (fast path) — "Drake" matches "Drake Navy Issue".
2. **Levenshtein distance fallback** (typo tolerance) — text is split into words, each checked against the pattern. Threshold = `max(1, pattern.Length / 4)`. Handles "Drke" → "Drake" (distance 1 ≤ threshold 1).
- Patterns shorter than 3 characters use substring-only matching (Levenshtein produces too many false positives for very short terms).
- **Do NOT use pure subsequence matching** — checking if pattern characters appear anywhere in order (e.g., d...r...a...k...e scattered across "Standard Condenser Packs Large") produces massive false positive rates.

### Levenshtein Distance (`LevenshteinDistance.Compute`)
Wagner-Fischer algorithm with two-row space optimization. O(m×n) time, O(min(m,n)) space. Case-insensitive. Includes:
- Common prefix/suffix stripping to reduce effective string lengths.
- `IsWithinDistance(source, target, maxDistance)` — fast-path check using length difference before computing the full matrix.

## Shared Filter Panel

Reusable filter UI shared between Structure Orders and Market Compare.

### Components
- **`FilterField`** — labeled TextBox with watermark, width, default value. Parse helpers: `AsDouble()`, `AsLong()`, `AsInt()`. Call `Clear()` to reset to default.
- **`FilterGroup`** — named group of related `FilterField`s with a header label (e.g., "Sell Price" containing "Min" and "Max" fields).
- **`FilterToggle`** — labeled CheckBox with `IsChecked` and `Clear()`.
- **`MarketFilterPanelViewModel`** — owns `Groups` and `Toggles` collections. Fires `Applied` and `Cleared` events when user clicks Apply/Clear buttons. Parent VMs subscribe to these events.
- **`MarketFilterPanelView.axaml`** — renders groups in a `WrapPanel` (horizontal flow), each group showing a header and its fields horizontally. Toggles below as CheckBoxes. Apply/Clear buttons at the bottom.

### Usage Pattern
```csharp
// In parent VM constructor:
_minPrice = new FilterField("Min", "e.g. 1000");
_maxPrice = new FilterField("Max", "e.g. 1000000");
FilterPanel = new MarketFilterPanelViewModel();
FilterPanel.Groups.Add(new FilterGroup("Sell Price", _minPrice, _maxPrice));
FilterPanel.Applied += OnFiltersApplied;
FilterPanel.Cleared += OnFiltersCleared;
```

### Filter Settings Persistence
- `UserPreferencesService` stores filter values via `OrdersFilters` (`StructureOrdersFilterSettings`) and `ComparisonFilters` (`MarketComparisonFilterSettings`).
- Filter values are saved on every Apply/Clear and loaded in VM constructors.

## Market Compare Page

Compares prices between two structures. Uses `CompareStructuresAsync` SQL query with parameterized filters (sell price, source/dest volume, margin, margin %, volume m³, max results). Results displayed in a `DataGrid` with `DataGridCollectionView` for in-memory search filtering.

### Sort System
- `RoundedMarketComparer` — custom `IComparer<MarketComparisonRow>` with optional bucketed rounding on the primary sort column.
- Two-level sort: primary column (with optional rounding) + secondary column.
- Sort settings persisted via `MarketComparisonSortSettings`.

### Column Presets
Preset buttons ("Trader", "Hauler", "Full", "Minimal") in Columns flyout toggle predefined sets of columns. Active preset persisted in `UserPreferences`.

### Comparison History
Last 10 comparison runs saved (`SourceId`, `DestId`, `SourceName`, `DestName`, `ResultCount`). History dropdown next to Compare button lets user re-run previous comparisons.

### MDS (Market Day Supply)
`SourceMds` and `DestMds` columns: `SellVolume / DailyConsumption`. Daily consumption is user-configured (manual input in header bar). See `ROADMAP.md` Phase 4E for auto-calculation via ESI market history endpoint.

### Profit Calculator (Right Drawer)
Sliding drawer panel (280px) appears when a row is selected. Sections top-to-bottom:
1. **COSTS** — Buy Cost, Transport (with rate type label: per m³/minimum/full load), Broker Fee, Sales Tax → **Total Cost**
2. **REVENUE** — **Gross Revenue**
3. **Net Profit** (colored via `IskBrushConverter`) + Cargo space + ISK/m³

Warnings shown when:
- Cargo volume exceeds hauling route's full-load capacity (shows max units per load)
- Trade units exceed source sell volume available
- Trade units exceed destination sell volume

Trading fees (broker % and sales tax %) configurable in Settings, persisted in `UserPreferences`.

### Remember Last Comparison Pair
`LastCompareSourceId` and `LastCompareDestId` in `UserPreferences` auto-restore source/dest structures on next open.

## Structure Orders Page — Item Summary Panel
Selecting an item shows a summary card with: icon (64x64), name, category breadcrumb, 6-stat grid (Best Sell, Best Buy, Spread %, Sell Vol, Buy Vol, Volume m³), and Open in Game / Show Info buttons.

## Hauling Rates Page
Define hauling routes between locations. Fields: Pickup, Dropoff, Per m³ Rate, Minimum Rate, Full Load Rate, Full Load Capacity. Routes DataGrid supports inline editing on rate columns. Effective full-load per-m³ is calculated automatically.

## Settings Page Sections
- **Display** — accounting negatives format, color palette selection
- **Theme** — faction theme selection (accent colors)
- **Static Data** — SDE update check/apply with progress bar
- **Trading Fees** — default broker fee % and sales tax %
- **Excluded Items** — manage excluded TypeIds with remove/clear
- **Known Structures** — search by name (ESI), manual add, remove, set default
- **Debug Tools** (`#if DEBUG` only) — repair volumes button for fixing packaged ship volumes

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
| MyOrdersView | MyOrdersViewModel | Functional — context menus, clipboard |
| StructureOrdersView | StructureOrdersViewModel | Functional — master-detail TreeView + order DataGrids, item summary, context menus |
| MarketComparisonView | MarketComparisonViewModel | Functional — cross-structure comparison, profit calculator, column presets, history, MDS |
| HaulingRatesView | HaulingRatesViewModel | Functional — route management with inline editing |
| SettingsView | SettingsViewModel | Functional — structures, theme, display, fees, excluded items, debug tools |
| MarketFilterPanelView | MarketFilterPanelViewModel | Shared component — reusable grouped filter UI |
| ConfirmationDialog | (code-behind) | Modal dialog for sync cooldown confirmation |

## Config

`appsettings.json` contains the ESI OAuth `ClientId`, `CallbackUrl`, and 26 ESI scopes. The client ID is for the EPIC app registered on the EVE developer portal.

## Future Roadmap

See `ROADMAP.md` for Phase 4 planned features:
- **4A.** Blueprint Library with build cost calculator
- **4B.** Industry Jobs view with progress bars
- **4C.** Wallet Transaction History with P/L summaries
- **4D.** Price History Charts (LiveCharts2.Avalonia)
- **4E.** Market History endpoint (`GET /markets/{region_id}/history/`) for auto-calculated MDS
