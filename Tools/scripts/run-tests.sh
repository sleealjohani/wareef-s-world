#!/usr/bin/env bash
# make test — run EditMode then PlayMode tests via Unity's test runner, non-zero on any failure.
set -euo pipefail

UNITY="${1:?Unity path required}"
PROJECT="${2:?Project path required}"
RESULTS_DIR="$PROJECT/build-output/test-results"
mkdir -p "$RESULTS_DIR"

run_mode() {
  local mode="$1"
  echo "── Running $mode tests ──"
  "$UNITY" -batchmode -nographics -quit \
    -projectPath "$PROJECT" \
    -runTests -testPlatform "$mode" \
    -testResults "$RESULTS_DIR/$mode-results.xml" \
    -logFile - || return $?
}

# EditMode covers the pure logic (recurrence, streak, progression, save). PlayMode covers scene wiring.
run_mode EditMode
edit_rc=$?

play_rc=0
run_mode PlayMode || play_rc=$?

echo
if [ "${edit_rc:-0}" -ne 0 ] || [ "$play_rc" -ne 0 ]; then
  echo "Tests FAILED (EditMode=$edit_rc PlayMode=$play_rc). Results in $RESULTS_DIR"
  exit 1
fi
echo "All tests passed. Results in $RESULTS_DIR"
