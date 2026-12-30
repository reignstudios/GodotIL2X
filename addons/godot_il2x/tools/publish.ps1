# Builds the game's C# for a runtime, and on request exports the game. -Help lists the options.
# What it does is in addons/godot_il2x/tools/godot_il2x.cs, the same on every system.
& dotnet run --file "$PSScriptRoot/godot_il2x.cs" -- publish @args
exit $LASTEXITCODE
