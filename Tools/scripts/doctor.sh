#!/usr/bin/env bash
# make doctor — diagnose the breakage that ships a black screen or a build that won't sign.
set -uo pipefail  # not -e: doctor reports every problem, it does not stop at the first.
PROJECT="${1:?Project path required}"
UNITY="${2:-unity-not-found}"
WANT_VERSION="${3:-unknown}"
issues=0

say()  { printf "  \033[32m✓\033[0m %s\n" "$1"; }
fail() { printf "  \033[31m✗\033[0m %s\n" "$1"; issues=$((issues+1)); }

echo "Wareef's World — doctor (Unity $WANT_VERSION)"

# 1. ProjectSettings present
[ -f "$PROJECT/ProjectSettings/ProjectSettings.asset" ] && say "ProjectSettings.asset present" || fail "ProjectSettings.asset missing"
[ -f "$PROJECT/ProjectSettings/ProjectVersion.txt" ] && say "ProjectVersion.txt present" || fail "ProjectVersion.txt missing"

# 2. Application identifier set (unsigned IPA still needs a bundle id)
if grep -qE 'iOS: com\.' "$PROJECT/ProjectSettings/ProjectSettings.asset" 2>/dev/null; then
  say "iOS bundle identifier set"
else
  fail "iOS bundle identifier not set (applicationIdentifier.iOS)"
fi

# 3. Scene list — an empty build scene list ships a black screen
if [ -f "$PROJECT/ProjectSettings/EditorBuildSettings.asset" ] && grep -q 'Scenes/Main.unity' "$PROJECT/ProjectSettings/EditorBuildSettings.asset" 2>/dev/null; then
  say "Build scene registered"
else
  fail "No build scene registered — run 'make setup' or Wareef ▸ Generate Project Assets (procedural boot still needs one scene)"
fi

# 4. iOS native plugins present and marked for iOS
for m in WareefKeychain.m WareefBiometrics.m WareefPrivacyShield.m; do
  f="$PROJECT/Assets/Plugins/iOS/$m"
  if [ ! -f "$f" ]; then fail "Missing native plugin $m"; continue; fi
  meta="$f.meta"
  if [ -f "$meta" ]; then
    if grep -q 'iOS: 1' "$meta" 2>/dev/null || grep -q "'iOS': 1" "$meta" 2>/dev/null; then
      say "$m present, iOS platform enabled"
    else
      fail "$m present but iOS platform flag not ticked in $m.meta"
    fi
  else
    say "$m present (meta will be generated on next import; verify iOS flag then)"
  fi
done

# 5. Info.plist usage descriptions — Face ID needs NSFaceIDUsageDescription or iOS kills the app
PLIST_SRC="$PROJECT/Assets/WareefsWorld/Scripts/Editor/IOSPostProcess.cs"
if [ -f "$PLIST_SRC" ] && grep -q 'NSFaceIDUsageDescription' "$PLIST_SRC"; then
  say "NSFaceIDUsageDescription injected by IOSPostProcess (PostProcessBuild)"
else
  fail "NSFaceIDUsageDescription not injected — the diary's Face ID prompt will crash without it"
fi

# 6. Unity presence
[ -x "$UNITY" ] && say "Unity editor found" || fail "Unity $WANT_VERSION not found (set UNITY=/path/to/Unity)"

echo
if [ "$issues" -eq 0 ]; then echo "doctor: no problems found."; exit 0; else echo "doctor: $issues issue(s) above."; exit 1; fi
