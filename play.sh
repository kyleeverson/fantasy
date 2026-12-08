#!/usr/bin/env bash
set -euo pipefail
cd "$(dirname "$0")"

if command -v dotnet >/dev/null 2>&1; then
  sdk="$(command -v dotnet)"
elif [[ -x "$HOME/.dotnet/dotnet" ]]; then
  sdk="$HOME/.dotnet/dotnet"
else
  printf 'Aetheria needs the .NET 10 SDK: https://dotnet.microsoft.com/download/dotnet/10.0\n' >&2
  exit 1
fi

exec "$sdk" run --project src/Aetheria --no-launch-profile --urls "${AETHERIA_URL:-http://localhost:5180}"
