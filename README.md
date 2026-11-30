# RouteWatch

Desktop application for monitoring, persisting, filtering, and exporting branch shipment records.

## Team
- Marc Randolph H. Arpon
- Jose Gilberto Sadicon

## Requirements
- Windows x64
- .NET 10 SDK

## Build & Test
```powershell
dotnet restore RouteWatch.sln
dotnet build RouteWatch.sln --no-restore
dotnet test RouteWatch.sln --no-build
```

## Configuration
Edit `RouteWatch.Desktop/appsettings.json` (or `appsettings.json` next to the published executable):
- `ApiBaseAddress`: Base URL of the HubLink service (e.g. `http://127.0.0.1:5080`)
- `DefaultBranch`: Default branch code loaded at startup (e.g. `BR-001`)

## Launch
From the solution directory:
```powershell
dotnet run --project RouteWatch.Desktop
```

Or publish as a self-contained Windows x64 build and run `RouteWatch.Desktop.exe`:
```powershell
dotnet publish .\RouteWatch.Desktop\RouteWatch.Desktop.csproj -c Release -r win-x64 --self-contained true -o .\publish\win-x64
```

## Acknowledgement
AI-assisted tools were used to help fix the existing developer code and to prepare the verification record. All changes, test outputs, and release checks were reviewed and verified by the team.
