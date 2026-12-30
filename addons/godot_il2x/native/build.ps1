# Builds the native library of GodotIL2X for this system. -Help lists the options.
# What it does is in addons/godot_il2x/tools/godot_il2x.cs, the same on every system.
& dotnet run --file "$PSScriptRoot/../tools/godot_il2x.cs" -- native @args
exit $LASTEXITCODE
