#!/usr/bin/env bash
# Shared paths and the guarded Unity runner, sourced by the other scripts in tools/.
# No `set -e`: callers capture a non-zero status from a Unity run and then read the log.
set -uo pipefail

PROJECT_ROOT="$(cd "$(dirname "${BASH_SOURCE[0]}")/.." && pwd)"
LOG_DIR="$PROJECT_ROOT/.logs"
RESULTS_DIR="$PROJECT_ROOT/.artifacts/tests"

# Outputs live outside the repo, in the one artifacts path for this game.
ARTIFACTS="${HIDDEN_ARTIFACTS:-$HOME/Desktop/games/game-artifacts/Hidden}"
mkdir -p "$LOG_DIR"

UNITY_VERSION="${UNITY_VERSION:-6000.6.4f1}"
UNITY_ROOT="${UNITY_ROOT:-$HOME/Unity/Hub/Editor/$UNITY_VERSION/Editor}"
UNITY_BIN="${UNITY_PATH:-$UNITY_ROOT/Unity}"

# Budget that leaves the desktop room; game-guard refuses heavy runs below its own floor too.
MEM_HIGH="${MEM_HIGH:-4G}"
MEM_MAX="${MEM_MAX:-5G}"
CPU_QUOTA="${CPU_QUOTA:-400%}"
MIN_AVAIL_MB="${MIN_AVAIL_MB:-1536}"

say()  { printf '  %s\n' "$*"; }
fail() { printf '  FAIL  %s\n' "$*" >&2; }

# Identity comes from /proc/<pid>/exe because comm is truncated and a command line can mention the editor without being it.
running_unity_pids() {
  local pid exe
  for pid in $(pgrep -f "Editor/Unity" 2>/dev/null); do
    [ "$pid" = "$$" ] && continue
    exe=$(readlink -f "/proc/$pid/exe" 2>/dev/null) || continue
    case "$exe" in */Editor/Unity) echo "$pid" ;; esac
  done
}

# Prints pids only: an editor's command line carries an access token.
assert_no_other_unity() {
  local pids
  pids=$(running_unity_pids)
  [ -z "$pids" ] && return 0
  fail "another Unity editor is running (pid $(echo "$pids" | tr '\n' ' ')); one at a time, machine-wide"
  return 1
}

# run_unity <log-name> <args...>: detached, memory-capped, logging to a file.
run_unity() {
  local log_name="$1"; shift
  local log_file="$LOG_DIR/$log_name.log"

  assert_no_other_unity || return 1

  local avail
  avail=$(free -m | awk '/^Mem:/ {print $7}')
  if [ "$avail" -lt "$MIN_AVAIL_MB" ]; then
    fail "only ${avail} MB available, need ${MIN_AVAIL_MB}; not starting"
    return 1
  fi

  # Truncated only now: an earlier refusal must not wipe the log of a run still going.
  : > "$log_file"

  # A killed editor leaves its lock behind; safe to clear because nothing is running.
  if [ -f "$PROJECT_ROOT/Temp/UnityLockfile" ]; then
    say "clearing a stale project lock left by a killed editor"
    rm -f "$PROJECT_ROOT/Temp/UnityLockfile"
  fi

  local scope=(systemd-run --user --scope -q
               -p "MemoryHigh=$MEM_HIGH" -p "MemoryMax=$MEM_MAX" -p "CPUQuota=$CPU_QUOTA"
               nice -n 10)
  if ! systemd-run --user --scope -q true 2>/dev/null; then
    say "cgroup budget unavailable; running unbudgeted and watching instead"
    scope=(nice -n 10)
  fi

  say "unity: $log_name (log: ${log_file#$PROJECT_ROOT/})"
  "${scope[@]}" "$UNITY_BIN" -batchmode -projectPath "$PROJECT_ROOT" \
      -logFile "$log_file" "$@" &
  local pid=$!

  watch_run "$pid" "$log_file"
  wait "$pid"
}

# A hung editor looks like a working one from outside, so no new log output for STALL_LIMIT seconds ends the run.
STALL_LIMIT="${STALL_LIMIT:-600}"
RUN_LIMIT="${RUN_LIMIT:-5400}"

watch_run() {
  local pid="$1" log_file="$2" rising=0 prev_swap=0 ticks=0
  local last_size=-1 stalled=0 elapsed=0

  while kill -0 "$pid" 2>/dev/null; do
    sleep 20
    ticks=$((ticks + 1))
    elapsed=$((elapsed + 20))

    local avail swap disk size
    avail=$(free -m | awk '/^Mem:/ {print $7}')
    swap=$(free -m | awk '/^Swap:/ {print $3}')
    disk=$(df -BG --output=avail "$PROJECT_ROOT" | tail -1 | tr -dc '0-9')
    size=$(stat -c %s "$log_file" 2>/dev/null || echo 0)

    if [ "$size" -eq "$last_size" ]; then stalled=$((stalled + 20)); else stalled=0; fi
    last_size="$size"

    if [ "$swap" -gt "$prev_swap" ]; then rising=$((rising + 1)); else rising=0; fi
    prev_swap="$swap"

    if [ "$stalled" -ge "$STALL_LIMIT" ]; then
      fail "no log output for ${stalled}s; the editor is hung. Aborting."
      kill "$pid" 2>/dev/null; sleep 5; kill -9 "$pid" 2>/dev/null || true
      return 1
    fi

    if [ "$elapsed" -ge "$RUN_LIMIT" ]; then
      fail "run exceeded ${RUN_LIMIT}s; aborting"
      kill "$pid" 2>/dev/null; sleep 5; kill -9 "$pid" 2>/dev/null || true
      return 1
    fi

    # Swap climbing while memory is nearly gone is thrashing; below the hard floor stop regardless.
    if [ "$avail" -lt "$MIN_AVAIL_MB" ] || { [ "$rising" -ge 3 ] && [ "$avail" -lt 2048 ]; } || [ "$disk" -lt 5 ]; then
      fail "resource rule hit (avail ${avail}M, swap ${swap}M, disk ${disk}G); aborting"
      kill "$pid" 2>/dev/null; sleep 5; kill -9 "$pid" 2>/dev/null || true
      return 1
    fi

    if [ $((ticks % 6)) -eq 0 ]; then
      say "  ... ${elapsed}s, avail ${avail}M, swap ${swap}M, $(wc -l < "$log_file" 2>/dev/null) log lines"
    fi
  done
}

# A batch editor can exit 0 after logging a compile failure, so the log gets read too.
assert_log_clean() {
  local log_file="$1"
  if grep -nE "error CS|Scripts have compiler errors|Unhandled exception|Aborting batchmode" "$log_file" | head -20 | grep .; then
    fail "errors found in ${log_file#$PROJECT_ROOT/}"
    return 1
  fi
  return 0
}
