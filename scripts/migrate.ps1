# Windows version of migrate.sh. Applies migrations to the local docker-compose database, then creates the dev principals.
$ErrorActionPreference = 'Stop'
Set-Location (Split-Path $PSScriptRoot -Parent)
$env:PATH += ";$env:USERPROFILE\.dotnet\tools"

$persistence = 'src/SmartProcure.Persistence'  # design-time factories live here

foreach ($context in 'PlatformDbContext', 'AppDbContext') {
    dotnet ef database update --context $context --project $persistence --startup-project $persistence
    if ($LASTEXITCODE -ne 0) { throw "Migrating $context failed." }
}

# Copy the file in rather than piping it: Windows PowerShell adds a byte-order mark to piped text, which sqlcmd rejects.
# -b makes sqlcmd fail on the first SQL error instead of carrying on.
docker compose cp deploy/sql/principals.dev.sql sqlserver:/tmp/principals.dev.sql
if ($LASTEXITCODE -ne 0) { throw "Copying principals.dev.sql into the container failed." }
docker compose exec -T sqlserver /opt/mssql-tools18/bin/sqlcmd -C -b -S localhost -U sa -P 'SmartProcure_Dev_2026!' -i /tmp/principals.dev.sql
if ($LASTEXITCODE -ne 0) { throw "Creating the dev principals failed." }

Write-Host "Database ready."
