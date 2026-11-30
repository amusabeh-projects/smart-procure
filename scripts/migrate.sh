#!/usr/bin/env bash
# Applies migrations to the local docker-compose database, then creates the dev principals.
# Production uses `dotnet ef migrations bundle` in the pipeline (see README).
set -euo pipefail
export PATH="$PATH:$HOME/.dotnet/tools"

PERSISTENCE=src/SmartProcure.Persistence
STARTUP=src/SmartProcure.Persistence  # design-time factories live here

dotnet ef database update --context PlatformDbContext --project "$PERSISTENCE" --startup-project "$STARTUP"
dotnet ef database update --context AppDbContext --project "$PERSISTENCE" --startup-project "$STARTUP"

docker compose exec -T sqlserver /opt/mssql-tools18/bin/sqlcmd -C -S localhost -U sa -P 'SmartProcure_Dev_2026!' \
  -i /dev/stdin < deploy/sql/principals.dev.sql

echo "Database ready."
