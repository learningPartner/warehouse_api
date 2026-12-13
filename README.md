# Warehouse API

Standalone ASP.NET Core 8 Web API for the warehouse project. The original FreeProjectApi remains unchanged.

## Modules and routes

All module routes retain the `/api/Warehouse` prefix and action paths from the source API:

- `WarehouseUsersController` — register, login, update and delete users
- `WarehouseClientsController` — client management
- `WarehouseStorageSpacesController` — storage space management
- `WarehouseStorageEntriesController` — storage entries, checkout and charge details
- `WarehousePaymentsController` — payment management
- `WarehouseDashboardController` — dashboard summary

## Run

Set the database connection string using .NET configuration. For example, in PowerShell:

```powershell
$env:ConnectionStrings__WarehouseDb = "Server=...;Database=...;User ID=...;Password=...;TrustServerCertificate=True;MultipleActiveResultSets=true"
dotnet run
```

The default `appsettings.json` uses placeholders. Configure the same database containing `userMasterNew`, `warehouse_clients`, `warehouse_storage_spaces`, `warehouse_storage_entries`, and `warehouse_payments`.

Run the `WarehouseApi` profile from Visual Studio to open Swagger automatically. Swagger is available at `https://localhost:65225/swagger` or `http://localhost:65226/swagger`.


## Database setup

Run [WarehouseDatabase.sql](Database/WarehouseDatabase.sql) against the database configured as WarehouseDb. The script creates the warehouse tables and indexes. It expects the shared userMasterNew table to exist already, because the API authenticates warehouse users from that table. For a completely new database, create userMasterNew first with the columns used by the existing application.

