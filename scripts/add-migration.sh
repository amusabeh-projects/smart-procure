#!/usr/bin/env bash
# Adds an EF Core migration for AppDbContext (default) or PlatformDbContext.
#
#   ./scripts/add-migration.sh App_0004_Supplier            # tenant tables changed: wraps in tenant security
#   ./scripts/add-migration.sh Platform_0005_X --platform   # platform/identity/ref tables
#
# For AppDbContext the generated migration is rewritten so that:
#   Up   = create/alter tables, then migrationBuilder.ApplyTenantSecurity()  (RLS policy + composite FKs)
#   Down = drop the RLS policy first (it is schema-bound to the tables), then undo the table changes.
# After a Down, re-run `dotnet ef database update` to the target migration's successor to restore RLS.
set -euo pipefail

NAME="${1:?usage: add-migration.sh <Name> [--platform]}"
CONTEXT=AppDbContext
OUT=Migrations/App
if [[ "${2:-}" == "--platform" ]]; then
  CONTEXT=PlatformDbContext
  OUT=Migrations/Platform
fi

export PATH="$PATH:$HOME/.dotnet/tools"
command -v dotnet-ef >/dev/null 2>&1 || dotnet tool install --global dotnet-ef

PERSISTENCE=src/SmartProcure.Persistence

dotnet ef migrations add "$NAME" \
  --context "$CONTEXT" --project "$PERSISTENCE" --startup-project "$PERSISTENCE" \
  --output-dir "$OUT"

if [[ "$CONTEXT" == "AppDbContext" ]]; then
  FILE=$(ls "$PERSISTENCE/$OUT"/*_"$NAME".cs | grep -v Designer)
  python3 - "$FILE" <<'PY'
import sys
path = sys.argv[1]
src = open(path).read()
if "ApplyTenantSecurity" not in src:
    src = src.replace("using Microsoft.EntityFrameworkCore.Migrations;",
                      "using Microsoft.EntityFrameworkCore.Migrations;\nusing SmartProcure.Persistence.Security;", 1)
    up = "protected override void Up(MigrationBuilder migrationBuilder)"
    down = "protected override void Down(MigrationBuilder migrationBuilder)"
    drop = ('migrationBuilder.Sql("IF OBJECT_ID(N\'[security].[TenantIsolation]\') IS NOT NULL '
            'DROP SECURITY POLICY [security].[TenantIsolation];");')
    src = src.replace(up,
        up + "\n        {\n            UpTables(migrationBuilder);\n            migrationBuilder.ApplyTenantSecurity();\n        }\n\n"
        "        private static void UpTables(MigrationBuilder migrationBuilder)", 1)
    src = src.replace(down,
        down + "\n        {\n            " + drop + "\n            DownTables(migrationBuilder);\n        }\n\n"
        "        private static void DownTables(MigrationBuilder migrationBuilder)", 1)
    open(path, "w").write(src)
    print(f"Wrapped {path} with tenant security.")
PY
fi

echo "Created migration $NAME. Review it, then: ./scripts/migrate.sh"
