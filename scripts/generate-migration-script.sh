#!/usr/bin/env bash
set -euo pipefail

cd "$(dirname "$0")/.."

output="${1:-./backups/credora-migration.sql}"
mkdir -p "$(dirname "$output")"

dotnet ef migrations script \
  --idempotent \
  --project src/Credora.Infrastructure \
  --startup-project src/Credora.Api \
  --output "$output"

echo "$output"
