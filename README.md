# ReportsApp - Starter (ASP.NET Core 9.0 MVC)

## What this contains
- Minimal ASP.NET Core 9 MVC project scaffold
- EF Core DbContext and simple models (Station, FIR, ImportLog)
- Dashboard controller + view with date filter
- ClosedXML package added for future Excel export

## How to start (step-by-step)

1. **Extract** the zip to a folder, e.g. `D:\Reports\ReportsApp`.
2. **Open** the folder in Visual Studio 2022 (17.10+) or VS Code.
3. **Update** the connection string in `appsettings.json` if needed:
   ```json
   "ReportDB": "Server=.;Database=ReportDB;Trusted_Connection=True;MultipleActiveResultSets=True"
   ```
4. **Create the database** `ReportDB` in SQL Server (SSMS 21). You can create DB manually, then create tables, or use EF Migrations:
   - From a terminal in project folder:
     ```
     dotnet tool install --global dotnet-ef
     dotnet ef migrations add InitialCreate
     dotnet ef database update
     ```
   - If you prefer, create tables manually in SSMS using scripts (examples below).
5. **Run** the app:
   - In Visual Studio: hit F5 or Ctrl+F5.
   - Or use CLI:
     ```
     dotnet restore
     dotnet run
     ```
6. **Test**: Open `https://localhost:5001` (or port shown), go to Dashboard. If DB empty, add a test row using SSMS.

## Example SQL to create basic tables quickly (run in SSMS):
```sql
CREATE DATABASE ReportDB;
GO
USE ReportDB;
GO

CREATE TABLE Stations (
    StationId INT IDENTITY(1,1) PRIMARY KEY,
    StationName NVARCHAR(200) NOT NULL,
    District NVARCHAR(200) NOT NULL
);

CREATE TABLE FIRs (
    FIRId INT IDENTITY(1,1) PRIMARY KEY,
    StationId INT NOT NULL FOREIGN KEY REFERENCES Stations(StationId),
    FIRDate DATETIME NOT NULL,
    CrimeType NVARCHAR(200) NOT NULL,
    ChargeSheetDate DATETIME NULL,
    CreatedOn DATETIME NOT NULL DEFAULT GETDATE()
);

CREATE TABLE ImportLogs (
    ImportId INT IDENTITY(1,1) PRIMARY KEY,
    SourceFile NVARCHAR(500) NOT NULL,
    ImportedOn DATETIME NOT NULL DEFAULT GETDATE(),
    RowsProcessed INT NOT NULL
);
```

## Next steps I can help with (pick any)
- Add EF migrations + seed data for 56 stations.
- Implement import script / UI to run daily restore & merge.
- Add Excel/Word/PPT export endpoints.
- Add authentication/authorization (Windows Auth + roles).
