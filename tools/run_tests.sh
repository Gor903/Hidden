#!/usr/bin/env bash
# The fast suite from the command line, after each batch of edits; the heavy suites run on CI.
#
#   tools/run_tests.sh cheap
set -uo pipefail
source "$(dirname "${BASH_SOURCE[0]}")/_unity.sh"

which="${1:-cheap}"
mkdir -p "$RESULTS_DIR"
failed=0

# The runner's XML is the answer; the log is tens of thousands of lines of everything else.
summarise() {
  local platform="$1" xml="$2"
  if [ ! -f "$xml" ]; then
    fail "$platform: no results file; the run did not reach the test runner"
    return 1
  fi
  python3 - "$platform" "$xml" <<'PY'
import sys, xml.etree.ElementTree as ET
platform, path = sys.argv[1], sys.argv[2]
root = ET.parse(path).getroot()
total, passed, failed, skipped = (int(root.get(k, 0)) for k in ("total", "passed", "failed", "skipped"))
print(f"  {platform}: {passed}/{total} passed, {failed} failed, {skipped} skipped")
for case in root.iter("test-case"):
    if case.get("result") == "Failed":
        msg = (case.findtext("failure/message") or "").strip().splitlines()
        print(f"    FAILED {case.get('fullname')}: {msg[0] if msg else ''}")
sys.exit(1 if failed or total == 0 else 0)
PY
}

run_suite() {
  local platform="$1" lower
  lower=$(echo "$platform" | tr '[:upper:]' '[:lower:]')
  local xml="$RESULTS_DIR/$lower.xml"
  rm -f "$xml"

  # -nographics is safe: tests need no rendering device, and asking for one on a headless run hangs.
  run_unity "tests-$lower" -nographics -runTests -testPlatform "$platform" \
            -testResults "$xml" || true

  summarise "$platform" "$xml" || failed=1
}

case "$which" in
  cheap) run_suite EditMode ;;
  *) echo "usage: $0 cheap" >&2; exit 2 ;;
esac

echo
if [ "$failed" -eq 0 ]; then echo "tests: OK"; exit 0; fi
echo "tests: FAILED" >&2
exit 1
