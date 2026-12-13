#!/usr/bin/env bash
# Runs the addon tests on a real Godot engine, headless.
# Phase 1 (game): [OnReady] puts the node at the path into the member.
# Phase 2 (editor): a [Tool] script runs inside the editor.
#
# Usage: ./run-godot-tests.sh
# Set GODOT to the engine binary when "godot" is not in PATH.

set -uo pipefail

cd "$(dirname "$0")/godot_tests" || exit 2

if [ -z "${GODOT:-}" ]; then
    if command -v godot >/dev/null 2>&1; then
        GODOT=godot
    elif command -v godot4 >/dev/null 2>&1; then
        GODOT=godot4
    else
        echo "Godot was not found. Set GODOT to the engine binary, for example:"
        echo "  GODOT=/c/Users/me/godot.exe ./run-godot-tests.sh"
        exit 2
    fi
fi

FAILED=0

dotnet build GdFeaturesGodotTests.csproj -nologo || exit 2

if [ ! -d .godot ]; then
    "$GODOT" --headless --path . --import >/dev/null 2>&1
fi

run_phase() {
    local title="$1"
    shift
    local output status

    echo ""
    echo "==> $title"
    output=$("$@" 2>&1)
    status=$?
    printf '%s\n' "$output" | grep -E '\[GodotTests\]|\[GdFeaturesToCs\]'

    if [ "$status" -ne 0 ]; then
        echo "    phase exit code: $status"
        FAILED=1
    fi

    if ! printf '%s\n' "$output" | grep -q '\[GodotTests\] RESULT'; then
        echo "    no result line: the test scene did not finish"
        FAILED=1
    fi
}

run_phase "[OnReady] runtime checks" \
    "$GODOT" --headless --path . res://OnReady/OnReadyTest.tscn --quit-after 600

run_phase "[Tool] editor checks" \
    "$GODOT" --headless --editor --path . --quit-after 600

echo ""
if [ "$FAILED" -ne 0 ]; then
    echo "Godot tests FAILED"
    exit 1
fi

echo "Godot tests passed"
