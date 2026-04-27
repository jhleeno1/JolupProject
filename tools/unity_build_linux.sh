#!/usr/bin/env bash
set -euo pipefail

SCRIPT_DIR="$(cd "$(dirname "${BASH_SOURCE[0]}")" && pwd)"
PROJECT_ROOT="$(cd "$SCRIPT_DIR/.." && pwd)"
LOG_DIR="$PROJECT_ROOT/Logs"
BUILD_DIR="$PROJECT_ROOT/Builds/Linux"
LOG_FILE="$LOG_DIR/build-linux.log"

mkdir -p "$LOG_DIR" "$BUILD_DIR"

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

UNITY_BIN="$(resolve_unity)"
export BUILD_PATH="${BUILD_PATH:-$BUILD_DIR/JolupProject.x86_64}"

"$UNITY_BIN" \
  -batchmode \
  -nographics \
  -quit \
  -projectPath "$PROJECT_ROOT" \
  -logFile "$LOG_FILE" \
  -executeMethod BuildScript.BuildLinux
