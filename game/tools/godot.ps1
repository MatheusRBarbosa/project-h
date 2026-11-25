# Runs the Godot 4.7.2 .NET (mono) console build with the arguments given.
# This is the only place that knows where Godot lives on this machine.
# Override with the GODOT4_MONO environment variable.
#
#   ./game/tools/godot.ps1 --headless --path game --build-solutions --quit

$godot = $env:GODOT4_MONO
if (-not $godot) {
    $godot = 'D:\GodotCS\Godot_v4.7.2-stable_mono_win64_console.exe'
}

if (-not (Test-Path -LiteralPath $godot)) {
    Write-Error "Godot executable not found at '$godot'. Set GODOT4_MONO to the mono console build."
    exit 1
}

& $godot @args
exit $LASTEXITCODE
