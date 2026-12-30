# Publishes the game's C#, and on request exports the game.
#
# For the runtime "il2x" (the default) it compiles the C# with IL2X to the native game
# library of the compiler and puts it where a game run and an export take it:
# addons/godot_il2x/bin/game/il2x-<compiler>/godot_il2x_game.dll.
#
#   addons/godot_il2x/tools/publish.ps1 -IL2X <il2x.exe> [-Compiler msvc|clang|llvm]
#
# For the runtime "nativeaot" it compiles the C# with .NET's own ahead-of-time compiler:
# addons/godot_il2x/bin/game/nativeaot/godot_il2x_game_aot.dll.
#
#   addons/godot_il2x/tools/publish.ps1 -Runtime nativeaot
#
# For the runtime "dotnet" it builds the C# projects in Release.
#
#   addons/godot_il2x/tools/publish.ps1 -Runtime dotnet
#
# With -Export it exports the game with Godot's export preset of that name, for that
# runtime whatever the preset says. Godot's export builds the C# itself then (the export
# plugin of the addon, the same one the Export window of the editor uses) and puts the
# files of the runtime next to the exported executable:
#
#   addons/godot_il2x/tools/publish.ps1 -IL2X <il2x.exe> -Export "Windows Desktop" -Godot <godot>
#   addons/godot_il2x/tools/publish.ps1 -Runtime nativeaot -Export "Windows Desktop" -Godot <godot>
#   addons/godot_il2x/tools/publish.ps1 -Runtime dotnet -Export "Windows Desktop" -Godot <godot>
#
# The environment variables IL2X and GODOT work in place of -IL2X and -Godot.
# The project is the folder three levels above this script unless -ProjectDir names another.
param(
    # The C# runtime the game is published for.
    [ValidateSet('il2x', 'nativeaot', 'dotnet')]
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

if ($Runtime -eq 'il2x') {
    if (-not $IL2X) {
        throw "The IL2X compiler is not known. Pass -IL2X <path of il2x.exe>, or set the environment variable IL2X."
    }
    if (-not (Test-Path $IL2X)) {
        throw "The IL2X compiler was not found: $IL2X"
    }
    $IL2X = (Resolve-Path $IL2X).Path
}

# Puts a game library where the native library of the addon looks for it in a project:
# a folder for each target, so that every target stays built while another one is used.
function Set-GameLibrary([string]$Built, [string]$Target, [string]$File) {
    if (-not (Test-Path $Built)) {
        throw "The publish did not write the game library: $Built"
    }
    $folder = Join-Path $binDir "game\$Target"
    New-Item -ItemType Directory -Force $folder | Out-Null
    $gameLibrary = Join-Path $folder $File
    Copy-Item $Built $gameLibrary -Force
    # The note of the editor's build about what the library was made of: it writes a new one
    # when it finds the library newer than every source file.
    $stamp = Join-Path $folder 'built.txt'
    if (Test-Path $stamp) {
        Remove-Item $stamp
    }
    Write-Host "Game library: $gameLibrary ($((Get-Item $gameLibrary).Length) bytes)"
}

# ---- 1. The game's C# for the runtime ----

if ($Runtime -ne 'dotnet' -or $Export) {
    # The editor runs C# on .NET whatever the game runs on, the export plugin among it.
    Write-Host "dotnet build $($project.FullName) -c Debug"
    & dotnet build $project.FullName -c Debug --nologo -v q
    if ($LASTEXITCODE -ne 0) {
        throw "dotnet build failed (exit code $LASTEXITCODE)."
    }
}
# With -Export Godot's export does this itself. It is done here first only for options
# that the export does not know (-IL2XOptions): the export then finds the library built.

if ($Runtime -eq 'il2x' -and (-not $Export -or $IL2XOptions.Count -gt 0)) {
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
    Set-GameLibrary $built "il2x-$Compiler" 'godot_il2x_game.dll'
} elseif ($Runtime -eq 'nativeaot' -and -not $Export) {
    # The build asks Visual Studio where its linker is. With Visual Studio 2026 that question
    # prints an error unless the folder of Visual Studio's installer is on the PATH, and the
    # build then takes the error for the linker's place.
    $installer = Join-Path "$env:ProgramFiles (x86)" 'Microsoft Visual Studio\Installer'
    $previousPath = $env:PATH
    if ((Test-Path (Join-Path $installer 'vswhere.exe')) -and $env:PATH -notlike "*$installer*") {
        $env:PATH = "$env:PATH;$installer"
    }
    try {
        Write-Host "dotnet publish $($project.FullName) -c Release -p:GodotIL2XNativeAot=true"
        & dotnet publish $project.FullName -c Release -p:GodotIL2XNativeAot=true --nologo -v q
        if ($LASTEXITCODE -ne 0) {
            throw "dotnet publish failed (exit code $LASTEXITCODE)."
        }
    } finally {
        $env:PATH = $previousPath
    }
    Set-GameLibrary (Join-Path $workDir "nativeaot\publish\$name.dll") 'nativeaot' 'godot_il2x_game_aot.dll'
} elseif ($Runtime -eq 'dotnet' -and -not $Export) {
    Write-Host "dotnet build $($project.FullName) -c Release"
    & dotnet build $project.FullName -c Release --nologo -v q
    if ($LASTEXITCODE -ne 0) {
        throw "dotnet build failed (exit code $LASTEXITCODE)."
    }
}

if (-not $Export) {
    return
}

# ---- 2. Godot's export, which builds the C# for the runtime and adds its files ----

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

$mode = if ($ExportDebug) { '--export-debug' } else { '--export-release' }
$godotArguments = @('--headless', '--path', "`"$ProjectDir`"", $mode, "`"$Export`"", "`"$executable`"")
Write-Host "$Godot $($godotArguments -join ' ')"
# What this script was asked for wins over the options of the preset.
$previous = @{ Runtime = $env:GODOT_IL2X_RUNTIME; Compiler = $env:GODOT_IL2X_COMPILER; IL2X = $env:IL2X }
$env:GODOT_IL2X_RUNTIME = $Runtime
if ($Runtime -eq 'il2x') {
    $env:GODOT_IL2X_COMPILER = $Compiler
    $env:IL2X = $IL2X
}
try {
    # Start-Process, because -Wait also waits for the windowed Godot that the console executable starts.
    $godotRun = Start-Process -FilePath $Godot -ArgumentList $godotArguments -NoNewWindow -Wait -PassThru
} finally {
    $env:GODOT_IL2X_RUNTIME = $previous.Runtime
    $env:GODOT_IL2X_COMPILER = $previous.Compiler
    $env:IL2X = $previous.IL2X
}
if ($godotRun.ExitCode -ne 0) {
    throw "Godot's export failed (exit code $($godotRun.ExitCode)). The errors of the C# build are above."
}
if (-not (Test-Path $executable)) {
    throw "Godot did not write $executable. Is `"$Export`" the name of an export preset, and are the export templates installed?"
}
if (-not (Test-Path (Join-Path $ExportDir 'godot_il2x.dll'))) {
    throw "Godot did not copy the native library godot_il2x.dll into $ExportDir. Build it first: addons/godot_il2x/native/build.ps1"
}

Write-Host "Exported for the runtime ${Runtime}: $ExportDir"
Get-ChildItem $ExportDir -File | Sort-Object Name | ForEach-Object { Write-Host ("  {0,12:N0}  {1}" -f $_.Length, $_.Name) }
