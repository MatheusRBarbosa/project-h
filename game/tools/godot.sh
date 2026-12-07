#!/usr/bin/env bash
# Runs the Godot 4.7.2 .NET (mono) build with the arguments given.
# This is the only place that knows where Godot lives on this machine.
# Override with the GODOT4_MONO environment variable.
#
#   ./game/tools/godot.sh --headless --path game --build-solutions --quit

godot="${GODOT4_MONO:-/mnt/M2/Godot/Godot_v4.7.2-stable_mono_linux.x86_64}"

if [[ ! -x "$godot" ]]; then
    echo "Godot executable not found at '$godot'. Set GODOT4_MONO to the mono build." >&2
    exit 1
fi

exec "$godot" "$@"
