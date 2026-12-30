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
FAIL or EDITORTEST and are compared with tests/editor/expected.txt. The editor runs
C# on .NET whatever the game runs on; with -Runtime il2x this test puts the editor
itself on IL2X (the setting editor_runtime), so the same checks cover IL2X.

With -Reload it runs the reload test: the editor, headless, with the script
tests/editor/reload_test.gd, which writes C# scripts, builds them with the editor's
own build, changes them, builds again and loads the C# code ten more times, all in
one session of the editor. Its lines start with PASS, FAIL or RELOADTEST and are
compared with tests/editor/reload_expected.txt. The editor is on .NET; -Runtime
names the runtime of the game, and with il2x every build of the test is a publish
with IL2X (the environment variable IL2X names the compiler).

With -Play it runs the play test: the editor, headless, with the script
tests/editor/play_test.gd, which plays a scene again and again as the Play button does
(the editor builds, then starts the game as a program of its own): with a new script,
with nothing changed, with a changed script, while earlier games still run, after the
source of the addon's loader changed, after everything a build writes was removed, and
on the other runtime and back. Its lines start with PASS, FAIL or PLAYTEST and are
compared with tests/editor/play_expected.txt. -Runtime names the runtime of the game;
the environment variable IL2X names the IL2X compiler, which the test needs either way.

With -Stress it runs the long run instead (tests/stress/stress.tscn): thousands of
nodes and resources made and freed over 3000 frames, with forced collections. It
prints what it counted, and fails when a check of the scene fails or when Godot
reports at the end that something was left behind.

.EXAMPLE
tests/run.ps1 -Godot <godot console executable> -Runtime il2x

.EXAMPLE
tests/run.ps1 -Exe export/il2x/GodotIL2X.exe

.EXAMPLE
tests/run.ps1 -Godot <godot console executable> -Editor

.EXAMPLE
tests/run.ps1 -Godot <godot console executable> -Reload

.EXAMPLE
tests/run.ps1 -Godot <godot console executable> -Play -Runtime il2x

.EXAMPLE
tests/run.ps1 -Exe export/il2x/GodotIL2X.exe -Stress
#>
param(
    # The Godot console executable, to run the project. Default: the environment variable GODOT.
    [string]$Godot = $env:GODOT,
    # An exported game to run instead of the project.
    [string]$Exe,
    # The C# runtime: dotnet, nativeaot or il2x. Default: what the project's settings say.
    [string]$Runtime,
    # With the runtime il2x in the project: which game library runs, by the compiler that built it
    # (msvc, clang, llvm). Default: what the project's settings say, msvc without them.
    [string]$Compiler,
    # Runs the editor test (tests/editor/editor_test.gd in Godot's editor) instead of the self-test. Not with -Exe.
    [switch]$Editor,
    # Runs the reload test (tests/editor/reload_test.gd in Godot's editor) instead of the self-test. Not with -Exe.
    [switch]$Reload,
    # Runs the play test (tests/editor/play_test.gd in Godot's editor) instead of the self-test. Not with -Exe.
    [switch]$Play,
    # Runs the long run (tests/stress/stress.tscn) instead of the self-test.
    [switch]$Stress,
    # Writes the lines of this run to the file of expected lines instead of comparing. Look at the diff before committing.
    [switch]$Update
)

$ErrorActionPreference = 'Stop'
$projectDir = Split-Path -Parent $PSScriptRoot
$expectedPath = Join-Path $PSScriptRoot 'expected.txt'
$linePattern = '^(PASS |FAIL |SELFTEST )'
$title = 'SELFTEST'

if ($Editor -or $Reload -or $Play) {
    if ($Exe -or -not $Godot) {
        throw 'The editor test, the reload test and the play test need the Godot editor: pass -Godot <path of the Godot console executable> or set the environment variable GODOT, and no -Exe.'
    }
    if (@($Editor, $Reload, $Play | Where-Object { $_ }).Count -gt 1) {
        throw '-Editor, -Reload and -Play are different runs.'
    }
    $program = $Godot
    if ($Play) {
        if (-not $env:IL2X) {
            throw 'The play test also plays the game on IL2X: set the environment variable IL2X to the path of the IL2X compiler.'
        }
        $arguments = @('--headless', '--editor', '--path', $projectDir, '--script', 'res://tests/editor/play_test.gd')
        $expectedPath = Join-Path $PSScriptRoot 'editor/play_expected.txt'
        $linePattern = '^(PASS |FAIL |PLAYTEST )'
        $title = 'PLAYTEST'
    } elseif ($Reload) {
        $arguments = @('--headless', '--editor', '--path', $projectDir, '--script', 'res://tests/editor/reload_test.gd')
        $expectedPath = Join-Path $PSScriptRoot 'editor/reload_expected.txt'
        $linePattern = '^(PASS |FAIL |RELOADTEST )'
        $title = 'RELOADTEST'
    } else {
        $arguments = @('--headless', '--editor', '--path', $projectDir, '--script', 'res://tests/editor/editor_test.gd')
        $expectedPath = Join-Path $PSScriptRoot 'editor/expected.txt'
        $linePattern = '^(PASS |FAIL |EDITORTEST )'
        $title = 'EDITORTEST'
    }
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
$previousEditorRuntime = $env:GODOT_IL2X_EDITOR_RUNTIME
$previousCompiler = $env:GODOT_IL2X_COMPILER
if ($Compiler) {
    $env:GODOT_IL2X_COMPILER = $Compiler
}
if ($Runtime) {
    $env:GODOT_IL2X_RUNTIME = $Runtime
    if ($Editor) {
        # The editor test checks the runtime itself, so the editor runs on it.
        $env:GODOT_IL2X_EDITOR_RUNTIME = $Runtime
    }
}

if ($Stress) {
    if ($Editor -or $Reload -or $Play) {
        throw '-Stress is a run of its own: not with -Editor, -Reload or -Play.'
    }
    # The user argument --stress makes the main scene start the long run (an exported game
    # takes no scene on its command line); --verbose makes Godot name what is left at the end.
    # The scene ends itself after 3000 frames; --quit-after ends a run in which it could not start.
    if ($Exe) {
        $arguments = @('--headless', '--verbose', '--quit-after', '6000', '--', '--stress')
    } else {
        $arguments = @('--headless', '--verbose', '--quit-after', '6000', '--path', $projectDir, '--', '--stress')
    }
    try {
        # With the error output, where Godot reports what was left behind.
        $ErrorActionPreference = 'Continue'
        $output = @(& $program @arguments 2>&1 | ForEach-Object { "$_" })
        $exitCode = $LASTEXITCODE
    } finally {
        $ErrorActionPreference = 'Stop'
        $env:GODOT_IL2X_RUNTIME = $previousRuntime
        $env:GODOT_IL2X_COMPILER = $previousCompiler
    }
    $output | Where-Object { $_ -like 'GodotIL2X:*' } | Select-Object -First 1 | Write-Host
    $output | Where-Object { $_ -match '^(STRESS |PASS |FAIL )' } | Write-Host
    $left = @($output | Where-Object { $_ -match 'leaked at exit|still in use at exit|Leaked instance|RID allocations? of type|were leaked' })
    $failed = @($output | Where-Object { $_ -like 'FAIL *' })
    $summary = $output | Where-Object { $_ -match '^STRESS passed=' } | Select-Object -Last 1
    $ok = $exitCode -eq 0 -and $failed.Count -eq 0 -and $left.Count -eq 0 -and $summary
    foreach ($line in $left) {
        Write-Host "Left behind: $line"
    }
    if ($exitCode -ne 0) {
        Write-Host "The exit code is $exitCode, not 0."
    }
    if ($ok) {
        Write-Host 'STRESS OK: every check passed, and Godot reports nothing left behind.'
        exit 0
    }
    Write-Host 'STRESS FAILED'
    exit 1
}
try {
    # The error output (Godot's errors, the deliberate exception of one test) goes to the console as it is.
    # Through a pipe, because PowerShell waits for a windowed program (an exported game) only then.
    $output = @(& $program @arguments | ForEach-Object { $_ })
    $exitCode = $LASTEXITCODE
} finally {
    $env:GODOT_IL2X_RUNTIME = $previousRuntime
    $env:GODOT_IL2X_EDITOR_RUNTIME = $previousEditorRuntime
    $env:GODOT_IL2X_COMPILER = $previousCompiler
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
