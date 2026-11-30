#!/usr/bin/env bash
# Creates the first migrations. Run once from the repository root on a machine with the .NET 10 SDK.
# Order matters: platform first (tenant tables reference platform.Tenants), then app, then security.
set -euo pipefail

dotnet tool update --global dotnet-ef >/dev/null 2>&1 || dotnet tool install --global dotnet-ef
export PATH="$PATH:$HOME/.dotnet/tools"

PERSISTENCE=src/SmartProcure.Persistence
STARTUP=src/SmartProcure.Persistence  # design-time factories live here

dotnet ef migrations add Platform_0001_Foundation \
  --context PlatformDbContext --project "$PERSISTENCE" --startup-project "$STARTUP" \
  --output-dir Migrations/Platform

dotnet ef migrations add App_0002_Organization_Catalog \
  --context AppDbContext --project "$PERSISTENCE" --startup-project "$STARTUP" \
  --output-dir Migrations/App

# Empty migration (no model change) whose Up applies RLS + composite tenant FKs.
dotnet ef migrations add App_0003_TenantSecurity \
  --context AppDbContext --project "$PERSISTENCE" --startup-project "$STARTUP" \
  --output-dir Migrations/App

FILE=$(ls "$PERSISTENCE"/Migrations/App/*_App_0003_TenantSecurity.cs | grep -v Designer)
python3 - "$FILE" <<'PY'
import re, sys
path = sys.argv[1]
src = open(path).read()
src = src.replace("using Microsoft.EntityFrameworkCore.Migrations;",
                  "using Microsoft.EntityFrameworkCore.Migrations;\nusing SmartProcure.Persistence.Security;", 1)
src = re.sub(r"(protected override void Up\(MigrationBuilder migrationBuilder\)\s*\{)",
             r"\1\n            migrationBuilder.ApplyTenantSecurity();", src, count=1)
down_sql = 'migrationBuilder.Sql("IF OBJECT_ID(N\'[security].[TenantIsolation]\') IS NOT NULL DROP SECURITY POLICY [security].[TenantIsolation];");'
src = re.sub(r"(protected override void Down\(MigrationBuilder migrationBuilder\)\s*\{)",
             lambda m: m.group(1) + "\n            " + down_sql, src, count=1)
open(path, "w").write(src)
PY

echo "Migrations created. Apply with: scripts/migrate.sh"
