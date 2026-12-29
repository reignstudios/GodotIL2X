# Publishes the game's C#, and on request exports the game.
#
# For the runtime "il2x" (the default) it compiles the C# with IL2X to the native
# game library and puts it where a game run and an export take it:
# addons/godot_il2x/bin/godot_il2x_game.dll.
#
#   addons/godot_il2x/tools/publish.ps1 -IL2X <il2x.exe> [-Compiler msvc|clang|llvm]
#
# For the runtime "dotnet" it builds the C# projects in Release.
#
#   addons/godot_il2x/tools/publish.ps1 -Runtime dotnet
#
# With -Export it then exports the game with Godot's export preset of that name and
# puts the files of the runtime next to the exported executable:
#
#   addons/godot_il2x/tools/publish.ps1 -IL2X <il2x.exe> -Export "Windows Desktop" -Godot <godot>
#   addons/godot_il2x/tools/publish.ps1 -Runtime dotnet -Export "Windows Desktop" -Godot <godot>
#
# The environment variables IL2X and GODOT work in place of -IL2X and -Godot.
# The project is the folder three levels above this script unless -ProjectDir names another.
param(
    # The C# runtime the game is published for.
    [ValidateSet('il2x', 'dotnet')]
    [string]$Runtime = 'il2x',
    # The IL2X compiler (il2x.exe). Runtime il2x only.
    [string]$IL2X = $env:IL2X,
    # What builds the game library: msvc or clang (C), or llvm (LLVM IR). Runtime il2x only.
    [ValidateSet('msvc', 'clang', 'llvm')]
    [string]$Compiler = 'msvc',
    # More options for "il2x publish", passed on as they are.
    [string[]]$IL2XOptions = @(),
    # The name of an export preset of the project. Without it nothing is exported.
    [string]$Export,
    # The Godot editor (console executable) that exports.
    [string]$Godot = $env:GODOT,
    # The folder the game is exported into. Default: export/<runtime> in the project.
    [string]$ExportDir,
    # The name of the exported executable, without ".exe". Default: the name of the .csproj.
    [string]$ExportName,
    # Export with Godot's debug template instead of the release one.
    [switch]$ExportDebug,
    # The Godot project folder, which holds the game's .csproj.
    [string]$ProjectDir
)

$ErrorActionPreference = 'Stop'

$addonDir = Split-Path -Parent $PSScriptRoot
if (-not $ProjectDir) {
    $ProjectDir = Split-Path -Parent (Split-Path -Parent $addonDir)
}
$ProjectDir = (Resolve-Path $ProjectDir).Path
$binDir = Join-Path $addonDir 'bin'
$workDir = Join-Path $ProjectDir '.godot\godot_il2x'

$projects = @(Get-ChildItem $ProjectDir -Filter *.csproj -File)
if ($projects.Count -ne 1) {
    throw "Expected one .csproj in $ProjectDir, found $($projects.Count)."
}
$project = $projects[0]
$name = [System.IO.Path]::GetFileNameWithoutExtension($project.Name)

# The files each runtime adds to an exported game, next to the executable.
# Godot itself copies the native library (godot_il2x.dll), which is the same for both.
$il2xGameLibrary = 'godot_il2x_game.dll'
$dotnetSettings = 'godot_il2x.cfg'
$dotnetLoaderFiles = @('GodotIL2X.Loader.dll', 'GodotIL2X.Loader.runtimeconfig.json')

# ---- 1. The game's C# for the runtime ----

if ($Runtime -eq 'il2x') {
    if (-not $IL2X) {
        throw "The IL2X compiler is not known. Pass -IL2X <path of il2x.exe>, or set the environment variable IL2X."
    }
    if (-not (Test-Path $IL2X)) {
        throw "The IL2X compiler was not found: $IL2X"
    }
    $outDir = Join-Path $workDir "il2x\$Compiler"
    # --strict: a place IL2X cannot compile is an error here, not an exception when the game runs.
    $arguments = @('publish', $project.FullName, '--output-type', 'library', '--compiler', $Compiler, '--strict', '-o', $outDir) + $IL2XOptions
    Write-Host "$IL2X $($arguments -join ' ')"
    & $IL2X @arguments
    if ($LASTEXITCODE -ne 0) {
        throw "il2x publish failed (exit code $LASTEXITCODE)."
    }
    if ($Compiler -eq 'llvm') {
        $built = Join-Path $outDir "llvm\bin\$name.dll"
    } else {
        $built = Join-Path $outDir "c\bin\$Compiler\$name.dll"
    }
    if (-not (Test-Path $built)) {
        throw "il2x did not write the game library: $built"
    }
    # Under the fixed name the native library looks for.
    New-Item -ItemType Directory -Force $binDir | Out-Null
    $gameLibrary = Join-Path $binDir $il2xGameLibrary
    Copy-Item $built $gameLibrary -Force
    Write-Host "Game library: $gameLibrary ($((Get-Item $gameLibrary).Length) bytes, $Compiler)"
} else {
    Write-Host "dotnet build $($project.FullName) -c Release"
    & dotnet build $project.FullName -c Release --nologo -v q
    if ($LASTEXITCODE -ne 0) {
        throw "dotnet build failed (exit code $LASTEXITCODE)."
    }
}

if (-not $Export) {
    return
}

# ---- 2. Godot's export ----

if (-not $Godot) {
    throw "The Godot editor is not known. Pass -Godot <path of the Godot console executable>, or set the environment variable GODOT."
}
if (-not (Test-Path $Godot)) {
    throw "The Godot editor was not found: $Godot"
}
if (-not $ExportDir) {
    $ExportDir = Join-Path $ProjectDir "export\$Runtime"
}
if (-not $ExportName) {
    $ExportName = $name
}
New-Item -ItemType Directory -Force $ExportDir | Out-Null
$ExportDir = (Resolve-Path $ExportDir).Path
$executable = Join-Path $ExportDir "$ExportName.exe"

# What an earlier export left in this folder, perhaps for the other runtime:
# the files this script puts there, by their names.
$managedDir = Join-Path $workDir 'bin\Release'
$managedFiles = @()
if (Test-Path $managedDir) {
    $managedFiles = @(Get-ChildItem $managedDir -File | Where-Object { $_.Extension -in '.dll', '.json' -and $_.Name -ne "$name.runtimeconfig.json" })
}
foreach ($file in @($il2xGameLibrary, $dotnetSettings) + $dotnetLoaderFiles + @($managedFiles | ForEach-Object { $_.Name })) {
    $stale = Join-Path $ExportDir $file
    if (Test-Path $stale) {
        Remove-Item $stale
    }
}

$mode = if ($ExportDebug) { '--export-debug' } else { '--export-release' }
$godotArguments = @('--headless', '--path', "`"$ProjectDir`"", $mode, "`"$Export`"", "`"$executable`"")
Write-Host "$Godot $($godotArguments -join ' ')"
# Start-Process, because -Wait also waits for the windowed Godot that the console executable starts.
$godotRun = Start-Process -FilePath $Godot -ArgumentList $godotArguments -NoNewWindow -Wait -PassThru
if ($godotRun.ExitCode -ne 0) {
    throw "Godot's export failed (exit code $($godotRun.ExitCode))."
}
if (-not (Test-Path $executable)) {
    throw "Godot did not write $executable. Is `"$Export`" the name of an export preset, and are the export templates installed?"
}
if (-not (Test-Path (Join-Path $ExportDir 'godot_il2x.dll'))) {
    throw "Godot did not copy the native library godot_il2x.dll into $ExportDir. Build it first: addons/godot_il2x/native/build.ps1"
}

# ---- 3. The files of the runtime, next to the executable ----

if ($Runtime -eq 'il2x') {
    # The game library next to the native library is what says "IL2X" in an exported game:
    # no settings file is needed.
    Copy-Item (Join-Path $binDir $il2xGameLibrary) $ExportDir -Force
} else {
    foreach ($file in $dotnetLoaderFiles) {
        Copy-Item (Join-Path $binDir $file) $ExportDir -Force
    }
    # The game's assembly and what it references (the bindings, packages), without debug symbols.
    foreach ($file in $managedFiles) {
        Copy-Item $file.FullName $ExportDir -Force
    }
    Set-Content -Path (Join-Path $ExportDir $dotnetSettings) -Encoding ascii -Value @(
        '# Written by addons/godot_il2x/tools/publish.ps1.',
        'runtime = dotnet',
        "dotnet_assembly = $name.dll"
    )
}

Write-Host "Exported for the runtime ${Runtime}: $ExportDir"
Get-ChildItem $ExportDir -File | Sort-Object Name | ForEach-Object { Write-Host ("  {0,12:N0}  {1}" -f $_.Length, $_.Name) }
