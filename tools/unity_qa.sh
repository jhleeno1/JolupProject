#!/usr/bin/env bash
set -euo pipefail

SCRIPT_DIR="$(cd "$(dirname "${BASH_SOURCE[0]}")" && pwd)"
PROJECT_ROOT="$(cd "$SCRIPT_DIR/.." && pwd)"
LOG_DIR="$PROJECT_ROOT/Logs"
RESULT_DIR="$PROJECT_ROOT/TestResults"
BUILD_DIR="$PROJECT_ROOT/Builds"
COMPILE_LOG="$LOG_DIR/compile.log"

mkdir -p "$LOG_DIR" "$RESULT_DIR" "$BUILD_DIR"

resolve_unity() {
  if [[ -n "${UNITY:-}" ]]; then
    printf '%s\n' "$UNITY"
    return
  fi

  local candidates=(
    "unity"
    "Unity"
    "/opt/unity/Editor/Unity"
    "/opt/Unity/Editor/Unity"
    "/Applications/Unity/Hub/Editor/6000.3.11f1/Unity.app/Contents/MacOS/Unity"
  )

  local candidate
  for candidate in "${candidates[@]}"; do
    if command -v "$candidate" >/dev/null 2>&1; then
      command -v "$candidate"
      return
    fi

    if [[ -x "$candidate" ]]; then
      printf '%s\n' "$candidate"
      return
    fi
  done

  printf 'Unity executable not found. Set UNITY=/path/to/Unity.\n' >&2
  return 127
}

run_step() {
  local name="$1"
  local log_file="$2"
  shift 2

  printf '[unity_qa] %s\n' "$name"
  set +e
  "$@"
  local status=$?
  set -e

  if [[ "$status" -eq 0 ]]; then
    printf '[unity_qa] %s passed\n' "$name"
    return 0
  fi

  printf '[unity_qa] %s failed with exit code %s\n' "$name" "$status" >&2
  if [[ -f "$log_file" ]]; then
    printf '[unity_qa] Last 80 lines from %s:\n' "$log_file" >&2
    tail -n 80 "$log_file" >&2
  fi
  return "$status"
}

UNITY_BIN="$(resolve_unity)"

run_step "compile" "$COMPILE_LOG" "$UNITY_BIN" \
  -batchmode \
  -nographics \
  -quit \
  -projectPath "$PROJECT_ROOT" \
  -logFile "$COMPILE_LOG" \
  -executeMethod BuildScript.CompileCheck

run_step "editmode tests" "$LOG_DIR/editmode.log" "$SCRIPT_DIR/unity_test_editmode.sh"
run_step "playmode tests" "$LOG_DIR/playmode.log" "$SCRIPT_DIR/unity_test_playmode.sh"
run_step "linux build" "$LOG_DIR/build-linux.log" "$SCRIPT_DIR/unity_build_linux.sh"
