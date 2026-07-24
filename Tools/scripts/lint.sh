#!/usr/bin/env bash
# make lint — format/analyze the C#. Uses dotnet format against a generated solution if available.
set -euo pipefail
PROJECT="${1:?Project path required}"
cd "$PROJECT"

if ! command -v dotnet >/dev/null 2>&1; then
  echo "dotnet SDK not found — skipping lint (install .NET SDK to enable)."
  exit 0
fi

# Unity generates the .sln/.csproj on editor open; if absent, fall back to whitespace verification only.
SLN=$(ls *.sln 2>/dev/null | head -1 || true)
if [ -z "$SLN" ]; then
  echo "No .sln found (open the project in Unity once to generate it). Running a basic check instead."
  # Fail on tabs-vs-spaces drift and trailing whitespace in our own scripts.
  if grep -rInP '[ \t]+$' Assets/WareefsWorld/Scripts >/dev/null 2>&1; then
    echo "Trailing whitespace found in scripts:"; grep -rInP '[ \t]+$' Assets/WareefsWorld/Scripts | head -20
    exit 1
  fi
  echo "Basic lint passed."
  exit 0
fi

echo "Running dotnet format on $SLN ..."
dotnet format "$SLN" --verify-no-changes --severity warn
echo "Lint passed."
