#!/usr/bin/env bash
set -euo pipefail

if [[ $# -ne 1 ]]; then
  echo "Usage: $0 /absolute/path/to/backup.dump" >&2
  exit 2
fi

if [[ -z "${PGDATABASE:-}" ]]; then
  echo "PGDATABASE must be set." >&2
  exit 2
fi

backup_file="$1"
if [[ ! -f "$backup_file" ]]; then
  echo "Backup file not found: $backup_file" >&2
  exit 2
fi

if [[ "${CONFIRM_RESTORE_DATABASE:-}" != "$PGDATABASE" ]]; then
  echo "Set CONFIRM_RESTORE_DATABASE=$PGDATABASE to confirm this destructive restore." >&2
  exit 2
fi

pg_restore \
  --exit-on-error \
  --clean \
  --if-exists \
  --single-transaction \
  --no-owner \
  --no-acl \
  --dbname="$PGDATABASE" \
  "$backup_file"
