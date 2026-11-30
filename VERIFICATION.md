# RouteWatch Verification Record

## Automated Test Suite (`dotnet test RouteWatch.sln`)

- **Command:** `dotnet test RouteWatch.sln`
- **Result:** 9 passed, 0 failed, 0 skipped

| ID | Description | Status |
|---|---|---|
| ExampleHttpHandlerTest | Fake HTTP handler sample check | Passed |
| TC-01 | Valid API Response Processing and branch mismatch rejection | Passed |
| TC-02 | HTTP Failure Preservation | Passed |
| TC-03 | Invalid JSON Recovery | Passed |
| TC-04 | Idempotent Synchronization (upsert, update, retain omitted, empty payload) | Passed |
| TC-05 | Branch Isolation | Passed |
| TC-06 | Filtering and Summary Accuracy (`InTransit` count and `All` filter) | Passed |
| TC-07 | CSV Export Correctness (commas, quotes, newlines, column order) | Passed |
| TC-08 | Persistence Across Application Sessions | Passed |

## Manual Acceptance Checks

### MA-01 - Responsive External Operations
- Verified `MainViewModel` uses `AsyncRelayCommand` with `IsBusy` guards and async HTTP calls with a 15-second timeout.
- Verified against `HubLink.Api.exe` on `http://127.0.0.1:5080`:
  - `/api/shipments?branchCode=BR-001` returned 5 shipments.
  - `/api/test/shipments?branchCode=BR-001&mode=delay` completed in ~10,041 ms with 5 shipments.
  - Stopping `HubLink.Api.exe` produced an unavailable-service connection error without overwriting saved records.

### MA-02 - Self-Contained Application Release
- **Command:** `dotnet publish .\RouteWatch.Desktop\RouteWatch.Desktop.csproj -c Release -r win-x64 --self-contained true -o .\publish\win-x64`
- **Result:** 243 files generated in `publish\win-x64`, including `RouteWatch.Desktop.exe`, `appsettings.json`, `e_sqlite3.dll`, `coreclr.dll`, `hostfxr.dll`, and `libSkiaSharp.dll`.
- Launched `publish\win-x64\RouteWatch.Desktop.exe` outside Visual Studio and confirmed it started and remained running without error.
