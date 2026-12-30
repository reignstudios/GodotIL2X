extends SceneTree
## The play test: Play builds and starts the game from an editor that stays open. Run with
##   tests/run.ps1 -Godot <godot console executable> -Play [-Runtime dotnet|nativeaot|il2x] [-Compiler ...]
## which starts the editor headless with this script. It writes a C# script and a scene into
## tests/editor/, and plays the scene again and again, as the Play button does: Godot asks the
## build plugin to build, and starts the game as a program of its own. The game says in a
## file under user:// which build it is and what it runs on (the target: the runtime, and
## for IL2X the compiler; and the version of the .NET that runs it).
##
## What is played, all in one session of the editor:
##   - the new script, then again with nothing changed, then with the script changed;
##   - while an earlier game and a game started outside the editor still run;
##   - after the source of the addon's loader changed (the editor runs the loader);
##   - after everything a build writes was removed;
##   - on every target of the GodotIL2X menu, chosen as the menu does, and on every one again
##     (nothing is compiled the second time);
##   - with the C# made for the other .NET version, chosen in the menu, and for the first again.
## Every one of these writes files that a running editor or game uses. They run copies
## (addons/godot_il2x/native/src/run_copy.c), so each build succeeds.
##
## It prints one line per check ("PASS play.<name>" or "FAIL play.<name>: <what>") and a last
## line "PLAYTEST passed=<n> failed=<n>", and ends the editor. The files it wrote are removed
## at the end, the loader's source is as it was, and a last build brings the C# code back to
## what the project has. The editor runs C# on .NET here; -Runtime names the runtime of the
## game for all but the targets of the menu. The environment variable IL2X may name the IL2X
## compiler, which every run needs.

const SOURCE := "res://tests/editor/PlayTestProbe.cs"
const SCENE := "res://tests/editor/play_test_scene.tscn"
const SETTINGS := "res://addons/godot_il2x/godot_il2x.cfg"
const GAME_SETTINGS := "res://addons/godot_il2x/bin/godot_il2x_game.cfg"
const LOADER := "res://addons/godot_il2x/bin/GodotIL2X.Loader.dll"
const LOADER_CONFIG := "res://addons/godot_il2x/bin/GodotIL2X.Loader.runtimeconfig.json"
const LOADER_SOURCE := "res://addons/godot_il2x/managed/GodotIL2X.Loader/Entry.cs"
const LOADER_SOURCE_MARK := "\n// A line of tests/editor/play_test.gd, which removes it again.\n"
const GAME_LIBRARIES := "res://addons/godot_il2x/bin/game"
const LOCAL_SETTINGS := "res://.godot/godot_il2x/local.cfg"
const RUN_FOLDER := "res://.godot/godot_il2x/run"
## The game is told through this variable under which name it writes its file.
const NAME_VARIABLE := "GODOT_IL2X_PLAY_TEST"
const VERSION_VARIABLE := "GODOT_IL2X_DOTNET"
const VERSIONS := ["10", "11"]
const RUNTIME_VARIABLE := "GODOT_IL2X_RUNTIME"
const COMPILER_VARIABLE := "GODOT_IL2X_COMPILER"
const IL2X_PATH_SETTING := "godot_il2x/il2x_compiler_path"
const IL2X_VARIABLE := "IL2X"
const IL2X_FOLDER := "res://.godot/godot_il2x/play_test_il2x"
const RUN_ARGUMENTS := "editor/run/main_run_args"

const SOURCE_TEXT := """using Godot;

/// <summary>Written by tests/editor/play_test.gd: says in a file that the game runs, and which build it is.</summary>
public partial class PlayTestProbe : Node
{
    public override void _Ready()
    {
        string name = OS.GetEnvironment("GODOT_IL2X_PLAY_TEST");
        if (name.Length == 0)
        {
            return;
        }
        using FileAccess file = FileAccess.Open("user://play_test_" + name + ".txt", FileAccess.ModeFlags.Write);
        // The native library notes what this process runs as "<process id>|<target>".
        string mark = OS.GetEnvironment("GODOT_IL2X_TARGET");
        string target = mark.StartsWith(OS.GetProcessId() + "|") ? mark.Substring(mark.IndexOf('|') + 1) : "?";
        // The version of the .NET that runs, whatever the C# was made for. (IL2X has its own library.)
        string version = CSharpRuntime.Name == "il2x" ? "" : " " + System.Environment.Version.Major;
        file.StoreString("TOKEN " + (target.StartsWith(CSharpRuntime.Name) ? target : CSharpRuntime.Name + "?") + version);
    }
}
"""

const SCENE_TEXT := """[gd_scene load_steps=2 format=3]

[ext_resource type="Script" path="res://tests/editor/PlayTestProbe.cs" id="1"]

[node name="PlayTest" type="Node"]
script = ExtResource("1")
"""

## How long a game may take to start and write its file, and the editor to do what it is asked.
const WAIT_MSEC := 120000

## The targets of the menu on this system, with their titles.
var TARGETS := ["dotnet", "dotnet-selfcontained", "nativeaot", "il2x-clang", "il2x-llvm"]
var TITLES := [".NET", ".NET Self-Contained", ".NET AOT", "IL2X (Clang)", "IL2X (LLVM)"]
var _passed := 0
var _failed := 0
var _target := ""
var _runtime_before := ""
var _compiler_before := ""
var _version_before := ""
var _project_before := PackedByteArray()
var _local_before := ""
var _il2x_path_before: Variant
var _il2x_variable_before := OS.get_environment(IL2X_VARIABLE)
var _arguments_before: Variant
var _loader_source_before := ""
var _outside_game := -1


func _initialize() -> void:
	if OS.get_name() == "Windows":
		TARGETS.insert(3, "il2x-msvc")
		TITLES.insert(3, "IL2X (MSVC)")
	elif OS.get_name() == "Linux":
		TARGETS.insert(3, "il2x-gcc")
		TITLES.insert(3, "IL2X (GCC)")
	_run()


func _run() -> void:
	if not await _wait(func() -> bool: return root.is_node_ready() and not EditorInterface.get_resource_filesystem().is_scanning() and _plugin() != null):
		_check("editor_started", false)
		_end()
		return
	_runtime_before = OS.get_environment(RUNTIME_VARIABLE)
	_compiler_before = OS.get_environment(COMPILER_VARIABLE)
	_version_before = OS.get_environment(VERSION_VARIABLE)
	_project_before = FileAccess.get_file_as_bytes(_project())
	_local_before = FileAccess.get_file_as_string(LOCAL_SETTINGS) if FileAccess.file_exists(LOCAL_SETTINGS) else ""
	_il2x_path_before = EditorInterface.get_editor_settings().get_setting(IL2X_PATH_SETTING)
	_target = _plugin().call("game_target")
	# The game runs without a window when the editor of this test has none. (The setting is
	# changed in memory only.)
	_arguments_before = ProjectSettings.get_setting(RUN_ARGUMENTS)
	if DisplayServer.get_name() == "headless":
		ProjectSettings.set_setting(RUN_ARGUMENTS, "--headless")
	_loader_source_before = FileAccess.get_file_as_string(LOADER_SOURCE)
	if _loader_source_before.ends_with(LOADER_SOURCE_MARK):
		# An earlier run was stopped half way.
		_loader_source_before = _loader_source_before.trim_suffix(LOADER_SOURCE_MARK)
		_write(LOADER_SOURCE, _loader_source_before)
	_remove_files()

	_check("editor.runs_a_copy_of_the_loader", _loader_of_the_editor().begins_with(ProjectSettings.globalize_path(RUN_FOLDER)) and FileAccess.file_exists(_loader_of_the_editor()),
		_loader_of_the_editor())
	_check("editor.runs_the_loader_that_is_built", not _plugin().call("loader_changed"))
	_check("loader.is_the_same_after_a_git_commit", not _contains(FileAccess.get_file_as_bytes(LOADER), "1.0.0+".to_utf8_buffer()))

	# A new script, played for the first time.
	_write(SCENE, SCENE_TEXT)
	_write(SOURCE, SOURCE_TEXT.replace("TOKEN", "one"))
	var what := await _play("one " + _runs(_target))
	_check("new_script.play_builds_and_runs", what.is_empty(), what)

	# (a) Nothing changed: Play writes none of the files a program runs.
	var times := _file_times()
	what = await _play("one " + _runs(_target))
	_check("nothing_changed.play_runs", what.is_empty(), what)
	_check("nothing_changed.nothing_is_written", _file_times() == times, "%s, before %s" % [_file_times(), times])

	# (b) The script changed.
	_write(SOURCE, SOURCE_TEXT.replace("TOKEN", "two"))
	what = await _play("two " + _runs(_target))
	_check("changed_script.play_runs_the_new_code", what.is_empty(), what)

	# (f) Games that still run: the one Play started, and one started outside the editor.
	OS.set_environment(NAME_VARIABLE, "outside")
	_remove(_game_file("outside"))
	_outside_game = OS.create_process(OS.get_executable_path(), ["--headless", "--path", ProjectSettings.globalize_path("res://"), SCENE])
	what = await _wait_for_game("outside", "two " + _runs(_target))
	_check("running_games.a_game_outside_the_editor_runs", what.is_empty(), what)
	_write(SOURCE, SOURCE_TEXT.replace("TOKEN", "three"))
	var built: bool = _plugin().call("build_now")
	_check("running_games.build_succeeds", built, "\n".join(_plugin().call("error_lines")))
	_check("running_games.games_go_on", EditorInterface.is_playing_scene() and OS.is_process_running(_outside_game))
	what = await _play("three " + _runs(_target))
	_check("running_games.play_runs_the_new_code", what.is_empty(), what)
	_check("running_games.the_game_outside_goes_on", OS.is_process_running(_outside_game) and FileAccess.get_file_as_string(_game_file("outside")) == "two " + _runs(_target))
	OS.kill(_outside_game)
	_outside_game = -1

	# (c) The loader's own source changed. The editor runs the loader, and goes on running the
	# one it started with; the build writes the new one, and a game takes it.
	_write(LOADER_SOURCE, _loader_source_before + LOADER_SOURCE_MARK)
	what = await _play("three " + _runs(_target))
	_check("changed_loader.play_builds_and_runs", what.is_empty(), what)
	_check("changed_loader.editor_says_that_it_runs_another_loader", _plugin().call("loader_changed"))
	_check("changed_loader.a_game_on_dotnet_runs_a_copy_of_the_new_one", _target != "dotnet" or _copies_of_the_loader() >= 2, "%d copies" % _copies_of_the_loader())
	_write(LOADER_SOURCE, _loader_source_before)
	what = await _play("three " + _runs(_target))
	_check("changed_loader.back.play_builds_and_runs", what.is_empty(), what)
	_check("changed_loader.back.the_same_source_is_the_same_loader", not _plugin().call("loader_changed"))

	# (d) Everything a build writes is removed, with the editor open.
	await _stop()
	what = _clean()
	_check("clean.nothing_is_held_by_the_editor", what.is_empty(), what)
	what = await _play("three " + _runs(_target))
	_check("clean.play_builds_everything_and_runs", what.is_empty(), what)
	_check("clean.the_loader_is_built_the_same_again", FileAccess.file_exists(LOADER) and not _plugin().call("loader_changed"))

	await _test_menu()

	# The project as it was.
	await _stop()
	_remove_files()
	var loads := _load_count()
	_check("cleanup.builds", _plugin().call("build_now"), "\n".join(_plugin().call("error_lines")))
	await _wait(func() -> bool: return _load_count() == loads + 1 and _plugin() != null)
	_check("cleanup.the_class_is_gone", not ClassDB.class_exists("PlayTestProbe"))
	# After each load the editor makes its class reference again, on another thread. Asking
	# for a page waits for that thread: an editor that is closed while the thread still works
	# crashes in Godot's own code.
	await _wait(func() -> bool: return _help_text("ReloadProbe").contains("For the reload test"))
	await process_frame
	await process_frame
	await process_frame
	_end()


## The GodotIL2X menu: every target is chosen and played, in one session of the editor.
func _test_menu() -> void:
	# While an environment variable names the runtime, the menu cannot.
	OS.set_environment(RUNTIME_VARIABLE, "dotnet")
	_check("menu.environment_wins", not _plugin().call("choose_target", "nativeaot") and _plugin().call("game_target") == "dotnet"
		and _plugin().call("menu_lines")[0].contains(RUNTIME_VARIABLE))
	OS.unset_environment(RUNTIME_VARIABLE)
	OS.unset_environment(COMPILER_VARIABLE)
	OS.set_environment(VERSION_VARIABLE, "11")
	_check("versions.environment_wins", not _plugin().call("choose_dotnet_version", "10") and _plugin().call("dotnet_version") == "11"
		and "\n".join(_plugin().call("menu_lines")).contains("Set by " + VERSION_VARIABLE))
	OS.unset_environment(VERSION_VARIABLE)

	var titles := PackedStringArray()
	for line: String in _plugin().call("target_lines"):
		titles.append(line)
	var wanted := PackedStringArray()
	for i in TARGETS.size():
		wanted.append("%s|%s|" % [TARGETS[i], TITLES[i]])
	_check("menu.lists_every_target_and_all_can_be_built", titles == wanted, ", ".join(titles))
	_check("menu.refuses_an_unknown_target", not _plugin().call("choose_target", "il2x-gcc" if OS.get_name() == "Windows" else "il2x-msvc"))

	_test_il2x_path()
	# A target whose tool is missing cannot be chosen in the menu, and the entry says why.
	OS.unset_environment(IL2X_VARIABLE)
	_plugin().call("set_il2x_path", "Z:/no/such/il2x.exe")
	_plugin().call("choose_target", "dotnet")
	var lines := "\n".join(_plugin().call("menu_lines"))
	_check("menu.says_what_is_missing", lines.contains("(x) .NET\n( ) .NET Self-Contained\n( ) .NET AOT\n( ) %s  (IL2X was not found at the path that is set) [disabled]" % TITLES[3]), lines)
	_plugin().call("set_il2x_path", _il2x_path_before)
	_restore_il2x_variable()

	_write(SOURCE, SOURCE_TEXT.replace("TOKEN", "four"))
	for i in TARGETS.size():
		_check("menu.%s.can_be_chosen" % TARGETS[i], _plugin().call("choose_target", TARGETS[i])
			and _plugin().call("menu_button_text") == "GodotIL2X: " + TITLES[i] + ("" if TARGETS[i].begins_with("il2x") else " (%s)" % _plugin().call("dotnet_version"))
			and "\n".join(_plugin().call("menu_lines")).contains("(x) " + TITLES[i]))
		var what := await _play("four " + _runs(TARGETS[i]))
		_check("menu.%s.play_builds_and_runs" % TARGETS[i], what.is_empty(), what)
	var times := _library_times()
	for i in TARGETS.size():
		_plugin().call("choose_target", TARGETS[i])
		var what := await _play("four " + _runs(TARGETS[i]))
		_check("menu.again.%s.play_runs" % TARGETS[i], what.is_empty(), what)
	_check("menu.again.nothing_is_compiled", _library_times() == times, "%s, before %s" % [_library_times(), times])

	await _test_versions()

	# A build that fails for a native target starts no game, and the editor's own list has the error.
	_write(SOURCE, SOURCE_TEXT.replace("TOKEN", "five").replace("string name =", "strin name ="))
	EditorInterface.play_custom_scene(SCENE)
	_check("menu.an_error_starts_no_game", not EditorInterface.is_playing_scene()
		and "\n".join(_plugin().call("error_lines")).contains("PlayTestProbe.cs("), "\n".join(_plugin().call("error_lines")))
	_restore_choice()


## The .NET version: the project is made for the other one, played on each kind of .NET and on
## IL2X, and made for the first one again. The choice is in the project file.
func _test_versions() -> void:
	var first: String = _plugin().call("dotnet_version")
	var other: String = VERSIONS[1] if first == VERSIONS[0] else VERSIONS[0]
	var lines := "\n".join(_plugin().call("menu_lines"))
	_check("versions.the_menu_lists_them", lines.contains(".NET Version: %s\n" % first) and lines.contains("(x) .NET %s\n" % first) and lines.contains("( ) .NET %s\n" % other), lines)
	_check("versions.refuses_one_that_is_not_offered", not _plugin().call("choose_dotnet_version", "8") and _plugin().call("dotnet_version") == first)
	_check("versions.the_other_can_be_chosen", _plugin().call("choose_dotnet_version", other) and _plugin().call("dotnet_version") == other
		and FileAccess.get_file_as_string(_project()).contains("<TargetFramework>net%s.0</TargetFramework>" % other))
	for target: String in ["dotnet", "dotnet-selfcontained", "nativeaot", TARGETS.back()]:
		_plugin().call("choose_target", target)
		var what := await _play("four " + _runs(target))
		_check("versions.other.%s.play_builds_and_runs" % target, what.is_empty(), what)
	_check("versions.the_first_again", _plugin().call("choose_dotnet_version", first) and FileAccess.get_file_as_bytes(_project()) == _project_before)
	_plugin().call("choose_target", "dotnet-selfcontained")
	var time := _library_times()
	var what := await _play("four " + _runs("dotnet-selfcontained"))
	_check("versions.the_first_again.play_runs", what.is_empty(), what)
	_check("versions.the_first_again.is_still_built", _library_times() == time, "%s, before %s" % [_library_times(), time])


## The C# project of the game.
func _project() -> String:
	for file in DirAccess.get_files_at("res://"):
		if file.ends_with(".csproj"):
			return "res://" + file
	return ""


## What a game on a target says of itself: the target, and the .NET version for the kinds of .NET.
func _runs(target: String) -> String:
	return target if target.begins_with("il2x") else "%s %s" % [target, _plugin().call("dotnet_version")]


## Where IL2X is: what may be picked, what is said about a wrong pick, and the order of the places.
func _test_il2x_path() -> void:
	var program: String = _plugin().call("il2x_program")
	var file := "il2x.exe" if OS.get_name() == "Windows" else "il2x"
	_check("il2x_path.is_found", program.get_file() == file and FileAccess.file_exists(program), program)
	OS.unset_environment(IL2X_VARIABLE)

	# Neither the variable nor the setting: the PATH may have one, and no other place is searched.
	_plugin().call("set_il2x_path", "")
	var other: String = _plugin().call("il2x_program")
	_check("il2x_path.no_folder_is_guessed", OS.get_environment("PATH").replace("\\", "/").contains(other.get_base_dir()) if not other.is_empty()
		else "\n".join(_plugin().call("menu_lines")).contains("(the IL2X path is not set) [disabled]"), other)

	# The program, the folder it is in, folders above it and the folder of the repository.
	var picks := {"program": program, "folder": program.get_base_dir(), "release": program.get_base_dir().get_base_dir(),
		"repository": program.get_base_dir().path_join("../../../..").simplify_path()}
	for pick: String in picks:
		_plugin().call("set_il2x_path", "")
		var said: String = _plugin().call("pick_il2x", picks[pick])
		_check("il2x_path.picking_the_%s" % pick, said.is_empty() and EditorInterface.get_editor_settings().get_setting(IL2X_PATH_SETTING) == program, said)
	_check("il2x_path.the_menu_says_where_from", "\n".join(_plugin().call("menu_lines")).contains("Found through the editor's settings"))

	# Something else changes nothing, and the message says what is expected.
	var said: String = _plugin().call("pick_il2x", ProjectSettings.globalize_path("res://car"))
	_check("il2x_path.a_wrong_folder_is_explained", said.contains("Pick the file %s, or the folder of the IL2X repository" % file)
		and EditorInterface.get_editor_settings().get_setting(IL2X_PATH_SETTING) == program, said)
	var folder := ProjectSettings.globalize_path(IL2X_FOLDER)
	DirAccess.make_dir_recursive_absolute(folder.path_join("IL2X.CLI/bin/Release/net10.0"))
	_write(folder.path_join("IL2X.CLI/IL2X.CLI.csproj"), "<Project />")
	said = _plugin().call("pick_il2x", folder)
	_check("il2x_path.source_that_is_not_built_is_explained", said.contains("not built") and said.contains("dotnet build IL2X.CLI -c Release"), said)

	# A program that knows nothing of libraries, as an IL2X of before they were there.
	var old := folder.path_join("IL2X.CLI/bin/Release/net10.0").path_join(file)
	if OS.get_name() == "Windows":
		DirAccess.copy_absolute(OS.get_environment("SystemRoot").path_join("System32/whoami.exe"), old)
	else:
		_write(old, "#!/bin/sh\necho 'publish <program> [options]'\n")
		FileAccess.set_unix_permissions(old, FileAccess.UNIX_READ_OWNER | FileAccess.UNIX_WRITE_OWNER | FileAccess.UNIX_EXECUTE_OWNER)
	said = _plugin().call("pick_il2x", folder)
	_check("il2x_path.an_old_il2x_is_explained", said.contains("too old") and said.contains("git pull"), said)
	OS.set_environment(IL2X_VARIABLE, folder)
	var lines := "\n".join(_plugin().call("menu_lines"))
	_check("il2x_path.the_environment_variable_wins", lines.contains("(IL2X needs an update)") and lines.contains("Set the IL2X Path... [disabled]"), lines)
	OS.unset_environment(IL2X_VARIABLE)
	_remove_folder(folder, PackedStringArray())
	_plugin().call("set_il2x_path", _il2x_path_before)
	_restore_il2x_variable()


func _restore_il2x_variable() -> void:
	if not _il2x_variable_before.is_empty():
		OS.set_environment(IL2X_VARIABLE, _il2x_variable_before)


func _restore_choice() -> void:
	_restore_il2x_variable()
	if _plugin() != null and EditorInterface.get_editor_settings().get_setting(IL2X_PATH_SETTING) != _il2x_path_before:
		_plugin().call("set_il2x_path", _il2x_path_before)
	if _local_before.is_empty():
		_remove(LOCAL_SETTINGS)
	else:
		_write(LOCAL_SETTINGS, _local_before)
	for pair: Array in [[RUNTIME_VARIABLE, _runtime_before], [COMPILER_VARIABLE, _compiler_before], [VERSION_VARIABLE, _version_before]]:
		if pair[1].is_empty():
			OS.unset_environment(pair[0])
		else:
			OS.set_environment(pair[0], pair[1])


func _library(target: String) -> String:
	if target == "dotnet-selfcontained":
		var version: String = _plugin().call("dotnet_version") if _plugin() != null else VERSIONS[0]
		return "%s/%s/%s/dotnet/%s.dll" % [GAME_LIBRARIES, target, version, _project().get_file().get_basename()]
	var name := "godot_il2x_game_aot" if target == "nativeaot" else "godot_il2x_game"
	match OS.get_name():
		"Windows":
			name += ".dll"
		"macOS":
			name = "lib" + name + ".dylib"
		_:
			name = "lib" + name + ".so"
	return "%s/%s/%s" % [GAME_LIBRARIES, target, name]


func _library_times() -> String:
	var times := PackedStringArray()
	for target: String in TARGETS:
		times.append("%s %d" % [target, FileAccess.get_modified_time(_library(target)) if target != "dotnet" else 0])
	return ", ".join(times)


func _end() -> void:
	if _outside_game > 0:
		OS.kill(_outside_game)
	if EditorInterface.is_playing_scene():
		EditorInterface.stop_playing_scene()
	OS.set_environment(NAME_VARIABLE, "")
	_restore_choice()
	if not _project_before.is_empty() and FileAccess.get_file_as_bytes(_project()) != _project_before:
		FileAccess.open(_project(), FileAccess.WRITE).store_buffer(_project_before)
	ProjectSettings.set_setting(RUN_ARGUMENTS, _arguments_before)
	if not _loader_source_before.is_empty() and FileAccess.get_file_as_string(LOADER_SOURCE) != _loader_source_before:
		_write(LOADER_SOURCE, _loader_source_before)
	_remove_files()
	print("PLAYTEST passed=%d failed=%d" % [_passed, _failed])
	quit(0 if _failed == 0 and _passed > 0 else 1)


func _check(name: String, condition: bool, what: String = "") -> void:
	if condition:
		_passed += 1
		print("PASS play.%s" % name)
	else:
		_failed += 1
		print("FAIL play.%s%s" % [name, "" if what.is_empty() else ": " + what])


## Waits, a frame at a time, until the condition holds. False when the time is up.
func _wait(condition: Callable) -> bool:
	var limit := Time.get_ticks_msec() + WAIT_MSEC
	while Time.get_ticks_msec() < limit:
		if condition.call():
			return true
		await process_frame
	return false


## What the Play button does, for the scene of this test: the editor stops a game that still
## runs, has the plugins build, and starts the game. Empty when the game then says what is
## expected ("<build> <runtime>"), otherwise what happened instead.
func _play(expected: String) -> String:
	_remove(_game_file("played"))
	OS.set_environment(NAME_VARIABLE, "played")
	EditorInterface.play_custom_scene(SCENE)
	if not EditorInterface.is_playing_scene():
		return "no game was started. The build says: " + "\n".join(_plugin().call("error_lines"))
	return await _wait_for_game("played", expected)


func _wait_for_game(name: String, expected: String) -> String:
	var path := _game_file(name)
	if await _wait(func() -> bool: return FileAccess.get_file_as_string(path) == expected):
		# The editor has loaded the build by now, when there was something to load.
		await _wait(func() -> bool: return _plugin() != null)
		return ""
	return "the game says \"%s\", not \"%s\"" % [FileAccess.get_file_as_string(path), expected]


func _stop() -> void:
	if EditorInterface.is_playing_scene():
		EditorInterface.stop_playing_scene()
	await _wait(func() -> bool: return not EditorInterface.is_playing_scene())


func _game_file(name: String) -> String:
	return "user://play_test_%s.txt" % name


## The build plugin, which the editor makes of the C# class by itself: a new one after each load.
func _plugin() -> Node:
	var found := root.find_children("*", "CSharpBuildPlugin", true, false)
	return found[0] if found.size() == 1 else null


func _load_count() -> int:
	return ClassDB.class_call_static("ReloadProbe", "load_count") if ClassDB.class_exists("ReloadProbe") else -1


## The value of a key in a "key = value" file of the addon.
func _setting(file: String, key: String) -> String:
	var value := ""
	for line in FileAccess.get_file_as_string(file).split("\n"):
		line = line.strip_edges()
		if not line.begins_with(";") and not line.begins_with("#") and line.get_slice("=", 0).strip_edges() == key:
			value = line.get_slice("=", 1).strip_edges()
	return value


## The loader this editor runs: the native library notes it as "<process id>|<path>".
func _loader_of_the_editor() -> String:
	var mark := OS.get_environment("GODOT_IL2X_LOADER")
	if mark.get_slice("|", 0) != str(OS.get_process_id()):
		return ""
	return mark.get_slice("|", 1).replace("\\", "/")


## How many copies of a loader there are to run: one for each loader that a program runs.
func _copies_of_the_loader() -> int:
	var count := 0
	for folder in DirAccess.get_directories_at(RUN_FOLDER):
		if folder.begins_with("loader-"):
			count += 1
	return count


## The files a running program uses, with the times they were written.
func _file_times() -> String:
	var times := PackedStringArray()
	var assembly := _setting(GAME_SETTINGS, "dotnet_assembly").replace("\\", "/")
	for path in [LOADER, _library(_target), ProjectSettings.globalize_path("res://addons/godot_il2x/bin").path_join(assembly).simplify_path()]:
		times.append("%s %d" % [path.get_file(), FileAccess.get_modified_time(path)])
	return ", ".join(times)


func _contains(bytes: PackedByteArray, part: PackedByteArray) -> bool:
	return bytes.hex_encode().contains(part.hex_encode())


## Removes what a build writes: what "dotnet clean" removes, then the folders themselves.
## Empty when all of it could be removed, otherwise what could not.
func _clean() -> String:
	var project := ""
	for file in DirAccess.get_files_at("res://"):
		if file.ends_with(".csproj"):
			project = ProjectSettings.globalize_path("res://" + file)
	for configuration in ["Debug", "Release"]:
		OS.execute("dotnet", ["clean", project, "-c", configuration, "-nologo", "-v:q"], [], true)
	var left := PackedStringArray()
	var folders := ["res://.godot/godot_il2x/obj", "res://.godot/godot_il2x/bin", "res://addons/godot_il2x/managed/GodotIL2X.Loader/obj/Release"]
	var files := [LOADER, LOADER_CONFIG, GAME_SETTINGS]
	if _target != "dotnet":
		folders.append_array(["res://.godot/godot_il2x/il2x", "res://.godot/godot_il2x/nativeaot", "res://.godot/godot_il2x/selfcontained", GAME_LIBRARIES])
	for folder: String in folders:
		_remove_folder(folder, left)
	for file: String in files:
		_remove(file)
		if FileAccess.file_exists(file):
			left.append(file)
	return ", ".join(left)


## Removes a folder that a build made, with everything in it.
func _remove_folder(folder: String, left: PackedStringArray) -> void:
	if not folder.contains("godot_il2x") or not DirAccess.dir_exists_absolute(folder):
		return
	var access := DirAccess.open(folder)
	access.include_hidden = true
	for file in access.get_files():
		if access.remove(file) != OK:
			left.append(folder.path_join(file))
	for inner in access.get_directories():
		_remove_folder(folder.path_join(inner), left)
	DirAccess.remove_absolute(ProjectSettings.globalize_path(folder))


func _write(path: String, text: String) -> void:
	var file := FileAccess.open(path, FileAccess.WRITE)
	file.store_string(text)
	file.close()


func _remove(path: String) -> void:
	if FileAccess.file_exists(path):
		DirAccess.remove_absolute(ProjectSettings.globalize_path(path))


func _remove_files() -> void:
	for path in [SOURCE, SOURCE + ".uid", SCENE, _game_file("played"), _game_file("outside")]:
		_remove(path)


## What the editor's help shows for a class: the text of its page, without the marks.
func _help_text(class_name_: String) -> String:
	var editor := EditorInterface.get_script_editor()
	if Engine.get_process_frames() % 30 == 1:
		editor.goto_help("class_name:" + class_name_)
	for help in editor.find_children("*", "EditorHelp", true, false):
		for label in help.find_children("*", "RichTextLabel", true, false):
			var text: String = label.get_parsed_text()
			if text.contains(class_name_):
				return text
	return ""
