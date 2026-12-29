<#
.SYNOPSIS
Builds the native library of GodotIL2X (godot_il2x.dll) with MSVC for Windows x64.

.DESCRIPTION
1. Dumps gdextension_interface.h and extension_api.json from the Godot editor
   into native/godot_api (ignored by git), if they are not there yet.
2. Compiles native/src/*.c with the newest Visual Studio that has the C++ x64 tools.
3. Writes addons/godot_il2x/bin/godot_il2x.dll.

.PARAMETER Godot
The Godot 4.8 editor executable. Only needed when the files in native/godot_api
are missing or -RedumpApi is given. Defaults to the environment variable GODOT.

.PARAMETER RedumpApi
Dump the header and the API description again, for example after a Godot update.

.PARAMETER DebugSymbols
Build without optimization and with a .pdb.

.EXAMPLE
./build.ps1 -Godot "C:\path\to\Godot_v4.8-stable_win64_console.exe"
#>
param(
    [string]$Godot = $env:GODOT,
    [switch]$RedumpApi,
    [switch]$DebugSymbols
)

$ErrorActionPreference = 'Stop'

$nativeDir = Split-Path -Parent $MyInvocation.MyCommand.Path
$addonDir = Split-Path -Parent $nativeDir
$apiDir = Join-Path $nativeDir 'godot_api'
$objDir = Join-Path $nativeDir 'obj'
$binDir = Join-Path $addonDir 'bin'

function Invoke-Godot([string[]]$Arguments) {
    # Start-Process waits for the editor whether or not it is the console executable.
    $process = Start-Process -FilePath $Godot -ArgumentList $Arguments -WorkingDirectory $apiDir -Wait -NoNewWindow -PassThru
    if ($process.ExitCode -ne 0) {
        throw "Godot exited with code $($process.ExitCode): $Godot $Arguments"
    }
}

# ---- 1. Godot's header and API description ----

$header = Join-Path $apiDir 'gdextension_interface.h'
$apiJson = Join-Path $apiDir 'extension_api.json'
if ($RedumpApi -or -not (Test-Path $header) -or -not (Test-Path $apiJson)) {
    if (-not $Godot) {
        throw "The Godot editor is needed to dump its GDExtension header. Pass -Godot <path> or set the environment variable GODOT."
    }
    if (-not (Test-Path $Godot)) {
        throw "The Godot editor was not found: $Godot"
    }
    New-Item -ItemType Directory -Force $apiDir | Out-Null
    Write-Host "Dumping gdextension_interface.h and extension_api.json from Godot"
    Invoke-Godot @('--headless', '--dump-gdextension-interface')
    Invoke-Godot @('--headless', '--dump-extension-api')
    if (-not (Test-Path $header) -or -not (Test-Path $apiJson)) {
        throw "Godot did not write its header and API description into $apiDir"
    }
}

# ---- 2. Visual Studio ----

$vswhere = Join-Path ${env:ProgramFiles(x86)} 'Microsoft Visual Studio\Installer\vswhere.exe'
if (-not (Test-Path $vswhere)) {
    throw "vswhere.exe was not found. Install Visual Studio with the C++ desktop workload."
}
$vsDir = & $vswhere -latest -products * -requires Microsoft.VisualStudio.Component.VC.Tools.x86.x64 -property installationPath
if (-not $vsDir) {
    throw "No Visual Studio with the C++ x64 tools was found."
}
$vsDir = @($vsDir)[0]
$vcvars = Join-Path $vsDir 'VC\Auxiliary\Build\vcvars64.bat'
if (-not (Test-Path $vcvars)) {
    throw "vcvars64.bat was not found in $vsDir"
}

# ---- 3. Compile and link ----

New-Item -ItemType Directory -Force $objDir | Out-Null
New-Item -ItemType Directory -Force $binDir | Out-Null

$sources = Get-ChildItem (Join-Path $nativeDir 'src') -Filter *.c | ForEach-Object { '"' + $_.FullName + '"' }
$output = Join-Path $binDir 'godot_il2x.dll'

$compile = @('/nologo', '/TC', '/std:c11', '/utf-8', '/W4', '/MT', '/LD', '/DUNICODE', '/D_UNICODE')
if ($DebugSymbols) {
    $compile += @('/Od', '/Zi', "/Fd`"$objDir\godot_il2x_compile.pdb`"")
} else {
    $compile += @('/O2', '/DNDEBUG')
}
$compile += @("/I`"$apiDir`"", "/Fo`"$objDir\\`"", "/Fe`"$output`"")

$link = @('/link', '/NOLOGO', "/IMPLIB:`"$objDir\godot_il2x.lib`"")
if ($DebugSymbols) {
    $link += @('/DEBUG', "/PDB:`"$binDir\godot_il2x.pdb`"")
}

# cl runs inside the environment of vcvars64.bat, so both go into one batch file.
$batch = Join-Path $objDir 'build.cmd'
$lines = @(
    '@echo off',
    # vcvars64.bat looks for vswhere.exe on the PATH.
    "set `"PATH=%PATH%;$(Split-Path -Parent $vswhere)`"",
    "call `"$vcvars`" >nul",
    'if errorlevel 1 exit /b 1',
    "cl $($compile -join ' ') $($sources -join ' ') $($link -join ' ')"
)
Set-Content -Path $batch -Value $lines -Encoding Ascii

Write-Host "Compiling with $vsDir"
& cmd.exe /c "`"$batch`""
if ($LASTEXITCODE -ne 0) {
    throw "The build of godot_il2x.dll failed."
}
Write-Host "Built $output"
