#!/usr/bin/env bash
set -euo pipefail

cd "$(dirname "$0")/.."

missing=0
require_env() {
  if [[ -z "${!1:-}" ]]; then
    echo "Missing required environment variable: $1" >&2
    missing=1
  fi
}

require_env Authentication__SigningKey
require_env ConnectionStrings__Credora
require_env Authentication__DataProtectionKeysPath

if (( missing != 0 )); then
  exit 2
fi

if [[ ${#Authentication__SigningKey} -lt 32 ]]; then
  echo "Authentication__SigningKey must contain at least 32 bytes." >&2
  exit 2
fi

dotnet ef migrations has-pending-model-changes \
  --project src/Credora.Infrastructure \
  --startup-project src/Credora.Api

./scripts/release-verify.sh

echo "Go-live configuration checks passed."
