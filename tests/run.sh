#!/bin/sh
# Runs the self-test, the editor tests or the long run. -Help lists the options.
# What it does is in addons/godot_il2x/tools/godot_il2x.cs, the same on every system.
exec dotnet run --file "$(dirname "$0")/../addons/godot_il2x/tools/godot_il2x.cs" -- test "$@"
