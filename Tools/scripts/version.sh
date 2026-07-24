#!/usr/bin/env bash
# make version v=X.Y.Z — bump bundleVersion in ProjectSettings, commit, and tag.
set -euo pipefail
PROJECT="${1:?Project path required}"
VER="${2:-}"

if [ -z "$VER" ]; then echo "Usage: make version v=0.2.0"; exit 1; fi
if ! echo "$VER" | grep -qE '^[0-9]+\.[0-9]+\.[0-9]+$'; then echo "Version must be semantic (X.Y.Z)."; exit 1; fi

SETTINGS="$PROJECT/ProjectSettings/ProjectSettings.asset"
if [ ! -f "$SETTINGS" ]; then echo "ProjectSettings.asset not found."; exit 1; fi

# bundleVersion is the human-facing version; bump it in place.
if grep -qE '^\s*bundleVersion:' "$SETTINGS"; then
  sed -i.bak -E "s/^(\s*bundleVersion:).*/\1 $VER/" "$SETTINGS" && rm -f "$SETTINGS.bak"
  echo "Set bundleVersion to $VER in ProjectSettings.asset"
else
  echo "Could not find bundleVersion in ProjectSettings.asset"; exit 1
fi

cd "$PROJECT"
if git rev-parse --git-dir >/dev/null 2>&1; then
  git add "$SETTINGS"
  git commit -m "Release v$VER" >/dev/null && echo "Committed release v$VER"
  git tag -a "v$VER" -m "Wareef's World v$VER" && echo "Tagged v$VER"
  echo "Push with: git push && git push --tags"
fi
