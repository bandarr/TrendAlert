# CLAUDE.md

This file provides guidance to Claude Code (claude.ai/code) when working with code in this repository.

## Build & Run

```bash
# Build the solution
dotnet build SecuritiesDataLibrary.sln

# Build in release mode
dotnet build SecuritiesDataLibrary.sln -c Release

# Run the TestApp (Windows only)
dotnet run --project TestApp/TestApp.csproj

# Watch for changes and rebuild
dotnet watch run --project SecuritiesDataLibrary.sln
```

There is no test project. The `TestApp` Windows Forms app serves as the manual test harness.

## Architecture

**Two-project solution:**

- `SecuritiesDataLibrary/` — .NET 8.0 class library (cross-platform); the reusable core
- `TestApp/` — .NET 8.0-windows WinForms app; exercises the library via a single "Do" button

**Core classes in the library:**

- `PriceDataManager` — ETL pipeline: fetches historical OHLCV data from Yahoo Finance (CSV endpoint), transforms it into a `DataTable`, then writes to SQL Server via `SqlBulkCopy` (full refresh) or `SqlDataAdapter` (incremental upsert). Entry point is `RefreshPriceData(connectionString, fullRefresh)`.
- `TickerManager` — Loads ticker symbols from a comma-delimited CSV file into the `Tickers` SQL table; also retrieves tickers back from the database for iteration by `PriceDataManager`.

**Data flow:**
```
CSV file → TickerManager.LoadTickersFromExternalFile()
               → Tickers table (SQL Server)
                   → TickerManager.RetrieveStockTickersFromDatabase()
                       → PriceDataManager.RefreshPriceData() per ticker
                           → Yahoo Finance HTTP CSV download
                               → DataTable → PriceData table
```

**Database access:** ADO.NET only (`SqlConnection`, `SqlCommand`, `SqlDataAdapter`, `SqlBulkCopy`). No ORM. Connection strings are passed as parameters from the caller (set in `TestApp/Form1.cs`).

**Refresh modes** (controlled by `fullRefresh` bool in `RefreshPriceData`):
- Full: truncates `PriceData` for the ticker, then bulk-copies all rows
- Incremental: upserts via `SqlDataAdapter` with duplicate prevention

## Key Known Issues

- The Yahoo Finance URL (`http://ichart.finance.yahoo.com`) is a legacy endpoint and likely non-functional; any replacement should go in `PriceDataManager.GetCSV()`.
- `PriceDataManager.GetPriceDataForTicker()` is an unimplemented stub returning an empty `DataTable`.
- Assembly metadata in `SecuritiesDataLibrary.csproj` still uses the old product name `TrendAlertLibrary`.
