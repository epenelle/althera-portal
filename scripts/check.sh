#!/usr/bin/env bash
set -euo pipefail

repo_root="$(cd "$(dirname "${BASH_SOURCE[0]}")/.." && pwd)"
cd "$repo_root"

dotnet build althera-portal.slnx
dotnet test althera-portal.slnx --no-build --filter 'Category!=FunctionsHost'

cd app/clinic-client
npm ci
npm run typecheck
npm run lint
npm test
npm run build
