#!/usr/bin/env bash
set -euo pipefail

repo_root="$(cd "$(dirname "${BASH_SOURCE[0]}")/.." && pwd)"
cd "$repo_root"

command -v func >/dev/null || { echo "Install Azure Functions Core Tools v4 (func) first." >&2; exit 1; }
command -v azurite >/dev/null || { echo "Install Azurite (azurite) first." >&2; exit 1; }

test_dir="$(mktemp -d)"
azurite_pid=
cleanup() {
  if [[ -n "$azurite_pid" ]]; then
    kill "$azurite_pid" 2>/dev/null || true
    wait "$azurite_pid" 2>/dev/null || true
  fi
  rm -rf "$test_dir"
}
trap cleanup EXIT

dotnet publish app/backend/azure-functions/azure-functions.csproj \
  --configuration Debug --output "$test_dir/app"

azurite --silent --location "$test_dir/storage" >"$test_dir/azurite.log" 2>&1 &
azurite_pid=$!
azurite_ready() {
  kill -0 "$azurite_pid" 2>/dev/null &&
    awk '/successfully listening/ { count++ } END { exit count != 3 }' "$test_dir/azurite.log"
}
for ((attempt = 0; attempt < 100; attempt++)); do
  if ! kill -0 "$azurite_pid" 2>/dev/null; then break; fi
  if azurite_ready; then break; fi
  sleep 0.1
done
if ! azurite_ready; then
  cat "$test_dir/azurite.log" >&2
  exit 1
fi

FUNCTIONS_TEST_APP_DIR="$test_dir/app" \
  dotnet test app/backend/ApiIntegrationTests/ApiIntegrationTests.csproj --filter 'Category=FunctionsHost'
