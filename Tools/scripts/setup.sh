#!/usr/bin/env bash
# make setup — verify the toolchain a fresh clone needs before it can build.
set -euo pipefail

UNITY="${1:-unity-not-found}"
WANT_VERSION="${2:-unknown}"
ok=0

say()  { printf "  \033[32m✓\033[0m %s\n" "$1"; }
warn() { printf "  \033[33m!\033[0m %s\n" "$1"; ok=1; }
fail() { printf "  \033[31m✗\033[0m %s\n" "$1"; ok=1; }

echo "Wareef's World — setup check"

# Unity
if [ -x "$UNITY" ]; then say "Unity found: $UNITY"; else fail "Unity $WANT_VERSION not found (set UNITY=/path/to/Unity)"; fi

# Git LFS — art will be tracked via LFS; the hooks must be installed.
if command -v git-lfs >/dev/null 2>&1; then
  say "Git LFS installed ($(git lfs version | head -1))"
  git lfs install --local >/dev/null 2>&1 && say "Git LFS hooks installed for this repo" || warn "Could not install LFS hooks"
else
  warn "Git LFS not installed — needed once an artist adds binary assets (brew install git-lfs)"
fi

# Packages resolve — presence of the manifest and (after first open) the lock file.
if [ -f "Packages/manifest.json" ]; then say "Package manifest present"; else fail "Packages/manifest.json missing"; fi
if [ -f "Packages/packages-lock.json" ]; then say "Packages resolved (lock file present)"; else warn "No packages-lock yet — open the project once or run 'make build-ios'"; fi

# dotnet for lint (optional but recommended)
if command -v dotnet >/dev/null 2>&1; then say "dotnet SDK present ($(dotnet --version))"; else warn "dotnet SDK not found — 'make lint' will be skipped"; fi

echo
[ "$ok" -eq 0 ] && echo "Setup looks good." || echo "Setup finished with warnings above."
exit 0
