<#
.SYNOPSIS
Runs the self-test and compares what it prints with tests/expected.txt.

.DESCRIPTION
Runs the project (with -Godot, or the environment variable GODOT) or an exported
game (with -Exe), headless and at a fixed 60 frames per second, with the user
argument --selftest. The lines of the run that start with PASS, FAIL or SELFTEST
must be exactly the lines of tests/expected.txt, and the exit code must be 0.

With -Editor it runs the editor test instead: Godot's editor, headless, with the
script tests/editor/editor_test.gd, which checks what the editor does with the C#
classes (a class without [Tool] runs no code there). Its lines start with PASS,
FAIL or EDITORTEST and are compared with tests/editor/expected.txt.

.EXAMPLE
tests/run.ps1 -Godot <godot console executable> -Runtime il2x

.EXAMPLE
tests/run.ps1 -Exe export/il2x/GodotIL2X.exe

.EXAMPLE
tests/run.ps1 -Godot <godot console executable> -Editor
#>
param(
    # The Godot console executable, to run the project. Default: the environment variable GODOT.
    [string]$Godot = $env:GODOT,
    # An exported game to run instead of the project.
    [string]$Exe,
    # The C# runtime: dotnet or il2x. Default: what the project's settings say.
    [string]$Runtime,
    # Runs the editor test (tests/editor/editor_test.gd in Godot's editor) instead of the self-test. Not with -Exe.
    [switch]$Editor,
    # Writes the lines of this run to the file of expected lines instead of comparing. Look at the diff before committing.
    [switch]$Update
)

$ErrorActionPreference = 'Stop'
$projectDir = Split-Path -Parent $PSScriptRoot
$expectedPath = Join-Path $PSScriptRoot 'expected.txt'
$linePattern = '^(PASS |FAIL |SELFTEST )'
$title = 'SELFTEST'

if ($Editor) {
    if ($Exe -or -not $Godot) {
        throw 'The editor test needs the Godot editor: pass -Godot <path of the Godot console executable> or set the environment variable GODOT, and no -Exe.'
    }
    $program = $Godot
    $arguments = @('--headless', '--editor', '--path', $projectDir, '--script', 'res://tests/editor/editor_test.gd')
    $expectedPath = Join-Path $PSScriptRoot 'editor/expected.txt'
    $linePattern = '^(PASS |FAIL |EDITORTEST )'
    $title = 'EDITORTEST'
} elseif ($Exe) {
    $program = (Resolve-Path $Exe).Path
    $arguments = @('--headless', '--fixed-fps', '60', '--', '--selftest')
} else {
    if (-not $Godot) {
        throw 'Godot is not known. Pass -Godot <path of the Godot console executable>, set the environment variable GODOT, or pass -Exe <exported game>.'
    }
    $program = $Godot
    $arguments = @('--headless', '--path', $projectDir, '--fixed-fps', '60', '--', '--selftest')
}

$previousRuntime = $env:GODOT_IL2X_RUNTIME
if ($Runtime) {
    $env:GODOT_IL2X_RUNTIME = $Runtime
}
try {
    # The error output (Godot's errors, the deliberate exception of one test) goes to the console as it is.
    # Through a pipe, because PowerShell waits for a windowed program (an exported game) only then.
    $output = @(& $program @arguments | ForEach-Object { $_ })
    $exitCode = $LASTEXITCODE
} finally {
    $env:GODOT_IL2X_RUNTIME = $previousRuntime
}

$runtimeLine = $output | Where-Object { $_ -like 'GodotIL2X:*' } | Select-Object -First 1
$actual = @($output | Where-Object { $_ -match $linePattern })

if ($Update) {
    [System.IO.File]::WriteAllLines($expectedPath, [string[]]$actual, (New-Object System.Text.UTF8Encoding($false)))
    Write-Host "Wrote $($actual.Count) lines to $expectedPath."
    exit 0
}

$expected = @(Get-Content -LiteralPath $expectedPath -Encoding UTF8)
$differences = @(Compare-Object -ReferenceObject $expected -DifferenceObject $actual -CaseSensitive -SyncWindow 0)
if ($expected.Count -ne $actual.Count -and $differences.Count -eq 0) {
    $differences = @(Compare-Object -ReferenceObject $expected -DifferenceObject $actual -CaseSensitive)
}

Write-Host $runtimeLine
foreach ($line in $actual) {
    if ($line -like 'FAIL *') {
        Write-Host $line
    }
}
Write-Host ($actual | Select-Object -Last 1)

$ok = $true
if ($differences.Count -gt 0) {
    $ok = $false
    Write-Host "The output differs from $expectedPath ('<=' is expected, '=>' is this run):"
    foreach ($difference in $differences) {
        Write-Host "  $($difference.SideIndicator) $($difference.InputObject)"
    }
}
if ($exitCode -ne 0) {
    $ok = $false
    Write-Host "The exit code is $exitCode, not 0."
}
if ($ok) {
    Write-Host "$title OK: $($actual.Count) lines, as expected."
    exit 0
}
Write-Host "$title FAILED"
exit 1
