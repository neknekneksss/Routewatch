# RouteWatch

Brent Marcus C. Ocaya
Darryl Macarandan
BSIT 3C

RouteWatch is a shipment monitoring application that retrieves shipment information from HubLink, stores shipment records locally using Entity Framework Core and SQLite, and provides shipment summaries and CSV reports.

## Requirements

- .NET 10 SDK
- Windows x64 for the published executable
- HubLink service running at `http://127.0.0.1:5080`

## Project Structure

- `RouteWatch.Core` – Shipment data access, synchronization, and reporting logic.
- `RouteWatch.Desktop` – Desktop application interface.
- `RouteWatch.Tests` – Automated tests for shipment functionality.

## Running the Application

1. Start the HubLink service using `Start-HubLink.cmd`.
2. Open `RouteWatch.sln` in Visual Studio.
3. Set `RouteWatch.Desktop` as the startup project.
4. Run the application.
5. Confirm the server address and branch code, then refresh shipment data.

## Running Automated Tests

From the solution directory, execute:

```powershell
dotnet test RouteWatch.sln
```

## Publishing

To create a self-contained Windows x64 build:

```powershell
dotnet publish RouteWatch.Desktop/RouteWatch.Desktop.csproj -c Release -r win-x64 --self-contained true
```

The published application is located at:

`RouteWatch.Desktop/bin/Release/net10.0/win-x64/publish/`

Run `RouteWatch.Desktop.exe` from the publish folder.

## Notes

The application retains previously saved shipment records when the server is unavailable or a refresh fails. The application reports the refresh error instead of treating the failed request as a successful update.