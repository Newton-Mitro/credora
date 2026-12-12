#!/usr/bin/env bash
set -euo pipefail

cd "$(dirname "$0")/.."

dotnet build Credora.slnx --no-restore
dotnet test tests/Credora.Tests/Credora.Tests.csproj --no-build
dotnet ef migrations has-pending-model-changes \
  --project src/Credora.Infrastructure \
  --startup-project src/Credora.Api
npm run build --prefix staff-portal
