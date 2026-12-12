#!/usr/bin/env bash
set -euo pipefail

if [[ -z "${PGDATABASE:-}" ]]; then
  echo "PGDATABASE must be set." >&2
  exit 2
fi

output_dir="${1:-./backups}"
mkdir -p "$output_dir"
timestamp="$(date -u +%Y%m%dT%H%M%SZ)"
output_file="${output_dir%/}/credora-${PGDATABASE}-${timestamp}.dump"

pg_dump --format=custom --no-owner --no-acl --file="$output_file" "$PGDATABASE"
pg_restore --list "$output_file" >/dev/null

echo "$output_file"
