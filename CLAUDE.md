# CLAUDE.md

This file provides guidance to Claude Code (claude.ai/code) when working with code in this repository.

## Build & Run

```bash
# Build the solution
dotnet build TrendAlert.sln

# Build in release mode
dotnet build TrendAlert.sln -c Release

# Run the Blazor app (opens on https://localhost:5001)
dotnet run --project TrendAlert/TrendAlert.csproj

# Watch for changes and hot-reload
dotnet watch run --project TrendAlert/TrendAlert.csproj
```

There is no test project. The `TrendAlert` Blazor Server app serves as the manual test harness. Press **F5** in VSCode to build, launch, and auto-open the browser.

## Architecture

**Two-project solution:**

- `SecuritiesDataLibrary/` — .NET 10 class library (cross-platform); the reusable core
- `TrendAlert/` — .NET 10 Blazor Server app; exercises the library via a single-page UI

**Core classes in the library:**

- `PriceDataManager` — ETL pipeline: fetches historical OHLCV data from Alpha Vantage (`TIME_SERIES_DAILY` CSV endpoint), transforms it into a `DataTable`, then writes to SQL Server via `SqlBulkCopy` (full refresh) or `SqlDataAdapter` (incremental upsert). Constructor takes `(connectionInfo, alphaVantageApiKey)`. Entry point is `RefreshPriceData(ref message, fullRefresh)`.
- `TickerManager` — **Static class.** Manages ticker symbols in the `Tickers` SQL table via `AddTicker`, `RemoveTicker`, and `RetrieveStockTickersFromDatabase`. All methods are static; never instantiate it.

**Data flow:**
```
Home.razor UI → TickerManager.AddTicker() / RemoveTicker()
                    → Tickers table (SQL Server)
                        → TickerManager.RetrieveStockTickersFromDatabase()
                            → PriceDataManager.RefreshPriceData() per ticker
                                → Alpha Vantage HTTP CSV download
                                    → DataTable → PriceData table
```

**Database access:** ADO.NET only (`SqlConnection`, `SqlCommand`, `SqlDataAdapter`, `SqlBulkCopy`). No ORM. Connection string and Alpha Vantage API key are passed into `PriceDataManager`'s constructor; connection string is passed by ref into `TickerManager` static methods. The Blazor app reads both through `IConfiguration`: the connection string from `appsettings.json`, and the API key (`AlphaVantage:ApiKey`) from .NET User Secrets in development or the `AlphaVantage__ApiKey` environment variable elsewhere. Never commit the key; set it with `dotnet user-secrets set "AlphaVantage:ApiKey" "<key>" --project TrendAlert`.

**Refresh modes** (controlled by `fullRefresh` bool in `RefreshPriceData`):

- Full: truncates `PriceData`, then bulk-copies all rows
- Incremental: upserts via `SqlDataAdapter` with duplicate prevention

**Blazor app structure** (`TrendAlert/`):
- `Components/App.razor` — root HTML shell; loads Bootstrap 5.3.3 from CDN (local copies under `wwwroot/lib/bootstrap/` are unused)
- `Components/Routes.razor` — router
- `Components/Layout/MainLayout.razor` — main layout shell
- `Components/Layout/NavMenu.razor` — navigation sidebar
- `Components/Layout/ReconnectModal.razor` — overlay shown when the SignalR connection drops; driven by `ReconnectModal.razor.js` (client-side only, no C#)
- `Components/Pages/Home.razor` — the single page; calls `PriceDataManager` via `Task.Run` (library is sync)
- `Components/Pages/NotFound.razor` — 404 page
- `appsettings.json` — holds the `TrendAlert` connection string; `AlphaVantage:ApiKey` is an intentionally empty placeholder
- `@using static Microsoft.AspNetCore.Components.Web.RenderMode` is in `_Imports.razor` — required for `@rendermode InteractiveServer` to resolve
- `wwwroot/css/app.css` — custom styles; referenced as `css/app.css` in `App.razor`

## Key Known Issues

- `PriceDataManager.GetPriceDataForTicker()` is an unimplemented stub returning an empty `DataTable`.
- Assembly metadata in `SecuritiesDataLibrary.csproj` still uses the old product name `TrendAlertLibrary`.
