# Windows version of migrate.sh. Applies migrations to the local docker-compose database, then creates the dev principals.
$ErrorActionPreference = 'Stop'
Set-Location (Split-Path $PSScriptRoot -Parent)
$env:PATH += ";$env:USERPROFILE\.dotnet\tools"

$persistence = 'src/SmartProcure.Persistence'  # design-time factories live here

foreach ($context in 'PlatformDbContext', 'AppDbContext') {
    dotnet ef database update --context $context --project $persistence --startup-project $persistence
    if ($LASTEXITCODE -ne 0) { throw "Migrating $context failed." }
}

Get-Content deploy/sql/principals.dev.sql -Raw |
    docker compose exec -T sqlserver /opt/mssql-tools18/bin/sqlcmd -C -S localhost -U sa -P 'SmartProcure_Dev_2026!' -i /dev/stdin
if ($LASTEXITCODE -ne 0) { throw "Creating the dev principals failed." }

Write-Host "Database ready."
