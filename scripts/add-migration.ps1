# Windows version of add-migration.sh. Adds an EF Core migration for AppDbContext (default) or PlatformDbContext.
#
#   .\scripts\add-migration.ps1 App_0007_Inventory            # tenant tables changed: wraps in tenant security
#   .\scripts\add-migration.ps1 Platform_0008_X -Platform     # platform/identity/ref tables
#
# For AppDbContext the generated migration is rewritten so that:
#   Up   = create/alter tables, then migrationBuilder.ApplyTenantSecurity()  (RLS policy + composite FKs)
#   Down = drop the RLS policy first (it is schema-bound to the tables), then undo the table changes.
param(
    [Parameter(Mandatory = $true)][string]$Name,
    [switch]$Platform
)
$ErrorActionPreference = 'Stop'
Set-Location (Split-Path $PSScriptRoot -Parent)

$context = if ($Platform) { 'PlatformDbContext' } else { 'AppDbContext' }
$out = if ($Platform) { 'Migrations/Platform' } else { 'Migrations/App' }
$persistence = 'src/SmartProcure.Persistence'

if (-not (Get-Command dotnet-ef -ErrorAction SilentlyContinue)) {
    dotnet tool install --global dotnet-ef
    $env:PATH += ";$env:USERPROFILE\.dotnet\tools"
}

dotnet ef migrations add $Name --context $context --project $persistence --startup-project $persistence --output-dir $out
if ($LASTEXITCODE -ne 0) { throw "dotnet ef failed." }

if (-not $Platform) {
    $file = Get-ChildItem "$persistence/$out" -Filter "*_$Name.cs" | Where-Object { $_.Name -notlike '*.Designer.cs' } | Select-Object -First 1
    $src = [IO.File]::ReadAllText($file.FullName)
    if ($src -notmatch 'ApplyTenantSecurity') {
        $nl = "`r`n"
        if ($src -notmatch "`r`n") { $nl = "`n" }
        $up = 'protected override void Up(MigrationBuilder migrationBuilder)'
        $down = 'protected override void Down(MigrationBuilder migrationBuilder)'
        $drop = 'migrationBuilder.Sql("IF OBJECT_ID(N''[security].[TenantIsolation]'') IS NOT NULL DROP SECURITY POLICY [security].[TenantIsolation];");'

        $src = ([regex]'using Microsoft\.EntityFrameworkCore\.Migrations;').Replace($src,
            "using Microsoft.EntityFrameworkCore.Migrations;${nl}using SmartProcure.Persistence.Security;", 1)
        $src = ([regex][regex]::Escape($up)).Replace($src,
            "$up$nl        {$nl            UpTables(migrationBuilder);$nl            migrationBuilder.ApplyTenantSecurity();$nl        }$nl$nl        private static void UpTables(MigrationBuilder migrationBuilder)", 1)
        $src = ([regex][regex]::Escape($down)).Replace($src,
            "$down$nl        {$nl            $drop$nl            DownTables(migrationBuilder);$nl        }$nl$nl        private static void DownTables(MigrationBuilder migrationBuilder)", 1)
        [IO.File]::WriteAllText($file.FullName, $src, (New-Object Text.UTF8Encoding $true))
        Write-Host "Wrapped $($file.Name) with tenant security."
    }
}

Write-Host "Created migration $Name. Review it, then: .\scripts\migrate.ps1"
