# Runs the self-test, the editor tests or the long run. -Help lists the options.
# What it does is in addons/godot_il2x/tools/godot_il2x.cs, the same on every system.
& dotnet run --file "$PSScriptRoot/../addons/godot_il2x/tools/godot_il2x.cs" -- test @args
exit $LASTEXITCODE
