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

**Database access:** ADO.NET only (`SqlConnection`, `SqlCommand`, `SqlDataAdapter`, `SqlBulkCopy`). No ORM. Connection string and Alpha Vantage API key are passed into `PriceDataManager`'s constructor; connection string is passed by ref into `TickerManager` static methods. Both are read from `appsettings.json` by the Blazor app.

**Refresh modes** (controlled by `fullRefresh` bool in `RefreshPriceData`):

- Full: truncates `PriceData`, then bulk-copies all rows
- Incremental: upserts via `SqlDataAdapter` with duplicate prevention

**Blazor app structure** (`TrendAlert/`):
- `Components/App.razor` — root HTML shell
- `Components/Routes.razor` — router
- `Components/Pages/Home.razor` — the single page; calls `PriceDataManager` via `Task.Run` (library is sync)
- `appsettings.json` — holds the `TrendAlert` connection string
- `@using static Microsoft.AspNetCore.Components.Web.RenderMode` is in `_Imports.razor` — required for `@rendermode InteractiveServer` to resolve

## Key Known Issues

- The Yahoo Finance URL (`http://ichart.finance.yahoo.com`) is a legacy endpoint and likely non-functional; any replacement should go in `PriceDataManager.GetCSV()`.
- `PriceDataManager.GetPriceDataForTicker()` is an unimplemented stub returning an empty `DataTable`.
- Assembly metadata in `SecuritiesDataLibrary.csproj` still uses the old product name `TrendAlertLibrary`.
