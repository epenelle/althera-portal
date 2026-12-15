#!/usr/bin/env bash
set -euo pipefail

repo_root="$(cd "$(dirname "${BASH_SOURCE[0]}")/.." && pwd)"
cd "$repo_root"

dotnet build althera-portal.sln
dotnet test althera-portal.sln --no-build --filter 'Category!=FunctionsHost'

cd app/clinic-client
npm ci
npm run typecheck
npm run lint
npm run build
