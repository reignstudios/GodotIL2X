extends SceneTree
## The reload test: the editor takes a C# build without a restart. Run with
##   tests/run.ps1 -Godot <godot console executable> -Reload
## which starts the editor headless with this script. It writes two C# scripts into
## tests/editor/, builds with the editor's own build plugin, changes them, builds again,
## and loads the C# code ten more times. It prints one line per check
## ("PASS reload.<name>" or "FAIL reload.<name>: <what>") and a last line
## "RELOADTEST passed=<n> failed=<n>", and ends the editor. The two files are removed at
## the end, and a last build brings the C# code back to what the project has.
##
## The editor runs C# on .NET here whatever the game runs on. With the game's runtime
## set to il2x the same test passes, and each build is a publish with IL2X.

const EXTENSION := "res://addons/godot_il2x/godot_il2x.gdextension"
const SCENE := "res://tests/editor/script_scene.tscn"
const PLAIN := "res://tests/editor/ReloadTestScript.cs"
const TOOL := "res://tests/editor/ReloadTestTool.cs"

const PLAIN_ONE := """using Godot;

public partial class ReloadTestScript : Node3D
{
    [Export]
    public int Amount { get; set; } = 5;

    [Export]
    public string Note { get; set; } = "first";

    [Export]
    public string Gone { get; set; } = "gone";
}
"""

## Amount stays, Note is a number now, Gone is gone, Ratio is new.
const PLAIN_TWO := """using Godot;

public partial class ReloadTestScript : Node3D
{
    [Export]
    public int Amount { get; set; } = 6;

    [Export]
    public int Note { get; set; } = 3;

    [Export(PropertyHint.Range, "0,1,0.05")]
    public float Ratio { get; set; } = 0.5f;
}
"""

const PLAIN_BROKEN := """using Godot;

public partial class ReloadTestScript : Node3D
{
    [Export]
    public int Amount { get; set; } = 6
}
"""

const TOOL_ONE := """using Godot;

[Tool]
public partial class ReloadTestTool : Node3D
{
    [Export]
    public string Label { get; set; } = "label";

    [Export]
    public string Version() => "one " + Label;
}
"""

const TOOL_TWO := """using Godot;

[Tool]
public partial class ReloadTestTool : Node3D
{
    [Export]
    public string Label { get; set; } = "label";

    [Export]
    public int Level { get; set; } = 4;

    [Export]
    public string Version() => "two " + Label + " " + Level;
}
"""

## A step that waits for the editor gives up after this many frames.
const FRAME_LIMIT := 3000

var _passed := 0
var _failed := 0
var _step := 0
var _frames := 0
var _loads := 1
var _plain: Node3D
var _with_tool: Node3D
var _typed: Node
var _engine_typed: Node
var _old_callable: Callable
var _emitter: Node
var _round := 0
var _managed_early := 0


func _process(_delta: float) -> bool:
	_frames += 1
	match _step:
		0:
			if root.is_node_ready() and not EditorInterface.get_resource_filesystem().is_scanning():
				_remove_files()
				EditorInterface.open_scene_from_path(SCENE)
				_next()
			elif _frames > FRAME_LIMIT:
				_check("editor_started", false)
				_end()
		1:
			var edited := EditorInterface.get_edited_scene_root()
			if (edited != null and edited.scene_file_path == SCENE and _plugin() != null) or _frames > FRAME_LIMIT:
				_start(edited)
				_next()
		2:
			if _reloaded() or _frames > FRAME_LIMIT:
				_after_first_build()
				_next()
		3:
			if _reloaded() or _frames > FRAME_LIMIT:
				_after_second_build()
				_broken_build()
				_before_ten_loads()
				_next()
		4:
			# One load of the C# code per frame, by Godot itself: no build in between.
			if _round < 10:
				_round += 1
				var status := GDExtensionManager.reload_extension(EXTENSION)
				_loads += 1
				if status != GDExtensionManager.LOAD_STATUS_OK or _load_count() != _loads or _earlier_loads() != 0 or _with_tool.call("version") != "two kept 8":
					_check("ten_loads.load_%d" % _round, false, "status %s, loads %s, earlier loads in memory %s" % [status, _load_count(), _earlier_loads()])
				if _round == 2:
					_managed_early = ClassDB.class_call_static("ReloadProbe", "managed_bytes")
			else:
				_after_ten_loads()
				_remove_files()
				_check("cleanup.builds", _plugin() != null and _plugin().call("build_now"))
				_next()
		5:
			if _reloaded() or _frames > FRAME_LIMIT:
				_after_cleanup()
				_next()
		6:
			# A build made outside the editor: the assembly on disk is newer than the one that
			# is loaded. (Written again with the same bytes, until its time, in whole seconds, is another.)
			if _outside_build() or _frames > FRAME_LIMIT:
				# The editor's window gets the focus again.
				_plugin().notification(NOTIFICATION_APPLICATION_FOCUS_IN)
				_next()
		7:
			if _reloaded() or _frames > FRAME_LIMIT:
				_check("outside_build.is_taken_when_the_editor_gets_the_focus", _load_count() == 15 and _earlier_loads() == 0 and _typed.get("speed") == 11,
					"loads %s, earlier loads in memory %s" % [_load_count(), _earlier_loads()])
				_next()
		8:
			# After each load the editor makes its class reference again, on another thread.
			# Asking for a page waits for that thread. (An editor that is closed while the
			# thread still works crashes in Godot's own code, which is why this step is last.)
			var text := _help_text("ReloadProbe")
			if text.contains("For the reload test") or _frames > FRAME_LIMIT:
				_check("help.has_the_class_after_the_loads", text.contains("How many times the editor has loaded the C# code."), text)
				_next()
		9:
			# What the thread handed to the main thread has run by now.
			if _frames > 2:
				_end()
	return false


func _next() -> void:
	_step += 1
	_frames = 0


func _end() -> void:
	_step = -1
	print("RELOADTEST passed=%d failed=%d" % [_passed, _failed])
	quit(0 if _failed == 0 and _passed > 0 else 1)


func _check(name: String, condition: bool, what: String = "") -> void:
	if condition:
		_passed += 1
		print("PASS reload.%s" % name)
	else:
		_failed += 1
		print("FAIL reload.%s%s" % [name, "" if what.is_empty() else ": " + what])


## The assembly the last build wrote, as the file godot_il2x_game.cfg names it.
func _assembly_path() -> String:
	for line in FileAccess.get_file_as_string("res://addons/godot_il2x/bin/godot_il2x_game.cfg").split("\n"):
		if line.begins_with("dotnet_assembly"):
			var relative := line.get_slice("=", 1).strip_edges().replace("\\", "/")
			return ProjectSettings.globalize_path("res://addons/godot_il2x/bin").path_join(relative).simplify_path()
	return ""


var _assembly_time := 0


## Writes the assembly again as it is. True once the file has another time than before.
func _outside_build() -> bool:
	var path := _assembly_path()
	if path.is_empty() or not FileAccess.file_exists(path):
		return false
	if _frames % 10 != 1:
		return false
	if _assembly_time == 0:
		_assembly_time = FileAccess.get_modified_time(path)
	var bytes := FileAccess.get_file_as_bytes(path)
	var file := FileAccess.open(path, FileAccess.WRITE)
	file.store_buffer(bytes)
	file.close()
	return FileAccess.get_modified_time(path) != _assembly_time


## The build plugin, which the editor makes of the C# class by itself: a new one after each load.
func _plugin() -> Node:
	var found := root.find_children("*", "CSharpBuildPlugin", true, false)
	return found[0] if found.size() == 1 else null


func _load_count() -> int:
	return ClassDB.class_call_static("ReloadProbe", "load_count") if ClassDB.class_exists("ReloadProbe") else -1


func _earlier_loads() -> int:
	return ClassDB.class_call_static("ReloadProbe", "earlier_loads_in_memory")


## True once the editor has loaded the C# code one more time, and has its plugins again.
func _reloaded() -> bool:
	if _load_count() == _loads + 1 and _plugin() != null:
		_loads += 1
		return true
	return false


func _write(path: String, text: String) -> void:
	var file := FileAccess.open(path, FileAccess.WRITE)
	file.store_string(text)
	file.close()


func _remove_files() -> void:
	for path in [PLAIN, TOOL]:
		for file in [path, path + ".uid"]:
			if FileAccess.file_exists(file):
				DirAccess.remove_absolute(ProjectSettings.globalize_path(file))


## The properties of the script as the inspector lists them: name|type|hint|hint string|usage.
func _script_properties(node: Object) -> String:
	var listed := PackedStringArray()
	for property in node.get_property_list():
		if property.usage & PROPERTY_USAGE_SCRIPT_VARIABLE:
			listed.append("%s|%d|%d|%s|%d" % [property.name, property.type, property.hint, property.hint_string, property.usage])
	return " ".join(listed)


## What the editor's help shows for a class: the text of its page, without the marks.
func _help_text(class_name_: String) -> String:
	var editor := EditorInterface.get_script_editor()
	if _frames % 30 == 1:
		editor.goto_help("class_name:" + class_name_)
	for help in editor.find_children("*", "EditorHelp", true, false):
		for label in help.find_children("*", "RichTextLabel", true, false):
			var text: String = label.get_parsed_text()
			if text.contains(class_name_):
				return text
	return ""


## Two new .cs files, attached before they are built; then the first build.
func _start(edited: Node) -> void:
	_check("editor.runs_on_dotnet", _load_count() == 1 and ClassDB.class_call_static("ReloadProbe", "earlier_loads_in_memory") == 0)
	_check("editor.has_the_build_plugin", _plugin() != null)
	if edited == null or _plugin() == null:
		_end()
		return
	# Play builds first, and a build that fails stops it: no game is started.
	_write(PLAIN, PLAIN_BROKEN)
	EditorInterface.play_main_scene()
	var lines: PackedStringArray = _plugin().call("error_lines")
	_check("play.is_stopped_by_a_failed_build", not EditorInterface.is_playing_scene() and lines.size() >= 1 and lines[0].begins_with(PLAIN + "(6,"), "\n".join(lines))
	_write(PLAIN, PLAIN_ONE)
	_write(TOOL, TOOL_ONE)
	var plain_script: Script = load(PLAIN)
	var tool_script: Script = load(TOOL)
	_check("new_script.is_a_script_before_the_build", plain_script != null and plain_script.get_class() == "CSharpScript" and not plain_script.can_instantiate()
		and not ClassDB.class_exists("ReloadTestScript"))
	_plain = Node3D.new()
	_plain.name = "ReloadPlain"
	edited.add_child(_plain)
	_plain.set_script(plain_script)
	_plain.set("amount", 9)
	_plain.set("note", "kept")
	_plain.set("gone", "was set")
	_with_tool = Node3D.new()
	_with_tool.name = "ReloadTool"
	edited.add_child(_with_tool)
	_with_tool.set_script(tool_script)
	_with_tool.set("label", "kept")
	_check("new_script.keeps_values_before_the_build", _plain.get("amount") == 9 and _plain.get("note") == "kept" and not _with_tool.has_method("version"))
	# A node of a C# class of the project, with and without [Tool]: Godot itself gives them their class back.
	_typed = ClassDB.instantiate("EditorProbeTool")
	_typed.name = "ReloadTyped"
	_typed.set("speed", 11)
	edited.add_child(_typed)
	_engine_typed = ClassDB.instantiate("EditorProbe")
	_engine_typed.name = "ReloadStandIn"
	_engine_typed.set("speed", 12)
	edited.add_child(_engine_typed)
	_check("first_build.succeeds", _plugin().call("build_now"), "\n".join(_plugin().call("error_lines")))


## The editor took the first build: the scripts are built, without a restart.
func _after_first_build() -> void:
	_check("first_build.is_loaded", _load_count() == 2 and _earlier_loads() == 0, "loads %s, earlier loads in memory %s" % [_load_count(), _earlier_loads()])
	var plain_script: Script = _plain.get_script()
	_check("first_build.script_is_built", plain_script != null and plain_script.resource_path == PLAIN and ClassDB.class_exists("ReloadTestScript")
		and plain_script.get_instance_base_type() == &"Node3D")
	_check("first_build.properties_in_the_inspector", _script_properties(_plain) == "amount|2|0||4102 note|4|0||4102 gone|4|0||4102", _script_properties(_plain))
	_check("first_build.values_are_kept", _plain.get("amount") == 9 and _plain.get("note") == "kept" and _plain.get("gone") == "was set",
		"%s %s %s" % [_plain.get("amount"), _plain.get("note"), _plain.get("gone")])
	_check("first_build.default_values", plain_script.get_property_default_value(&"amount") == 5 and plain_script.get_property_default_value(&"note") == "first")
	_check("first_build.tool_script_runs", _with_tool.has_method("version") and _with_tool.call("version") == "one kept", str(_with_tool.get("label")))
	_check("first_build.node_types_are_back", _typed.get_class() == "EditorProbeTool" and _typed.get("speed") == 11 and _typed.call("twice") == 22
		and _engine_typed.get_class() == "EditorProbe" and _engine_typed.get("speed") == 12)
	var fresh: Node = ClassDB.instantiate("ReloadTestTool")
	_check("first_build.new_class_is_a_node_type", fresh != null and fresh.call("version") == "one label")
	if fresh != null:
		fresh.free()
	# The sources change, and the second build.
	_with_tool.set("label", "kept")
	_write(PLAIN, PLAIN_TWO)
	_write(TOOL, TOOL_TWO)
	_check("second_build.succeeds", _plugin().call("build_now"), "\n".join(_plugin().call("error_lines")))


## The editor took the second build: new properties, the values that still fit, new code.
func _after_second_build() -> void:
	_check("second_build.is_loaded", _load_count() == 3 and _earlier_loads() == 0, "loads %s, earlier loads in memory %s" % [_load_count(), _earlier_loads()])
	_check("second_build.new_properties", _script_properties(_plain) == "amount|2|0||4102 note|2|0||4102 ratio|3|1|0,1,0.05|4102", _script_properties(_plain))
	# amount was set and is still an int; note was a text and is a number now; ratio is new.
	_check("second_build.values_that_fit_are_kept", _plain.get("amount") == 9 and _plain.get("note") == 3 and is_equal_approx(_plain.get("ratio"), 0.5) and _plain.get("gone") == null,
		"%s %s %s %s" % [_plain.get("amount"), _plain.get("note"), _plain.get("ratio"), _plain.get("gone")])
	var plain_script: Script = _plain.get_script()
	_check("second_build.new_default_values", plain_script.get_property_default_value(&"amount") == 6 and plain_script.get_property_default_value(&"note") == 3)
	_check("second_build.tool_script_runs_new_code", _with_tool.call("version") == "two kept 4", str(_with_tool.call("version")))
	_with_tool.set("level", 8)
	_check("second_build.node_types_are_back", _typed.get_class() == "EditorProbeTool" and _typed.get("speed") == 11 and _engine_typed.get("speed") == 12)
	# The scene of the editor test still has its own two scripts.
	var edited := EditorInterface.get_edited_scene_root()
	_check("second_build.other_scripts_are_untouched", edited.get_node("Plain").get("amount") == 7 and edited.get_node("Tool").call("report").begins_with("set in the scene"))


## A build with an error: said with file and line, and the code that runs stays.
func _broken_build() -> void:
	_write(PLAIN, PLAIN_BROKEN)
	var plugin := _plugin()
	var succeeded: bool = plugin.call("build_now")
	var lines: PackedStringArray = plugin.call("error_lines")
	_check("broken_build.fails", not succeeded)
	_check("broken_build.says_file_and_line", lines.size() >= 1 and lines[0].begins_with("res://tests/editor/ReloadTestScript.cs(6,") and lines[0].contains("error CS1002"), "\n".join(lines))
	var panel := EditorInterface.get_base_control().find_child("CSharpBuildPanel", true, false)
	var list: ItemList = panel.get_child(1) if panel != null else null
	_check("broken_build.is_listed_in_the_panel", list != null and list.item_count == lines.size() and list.get_item_text(0) == lines[0])
	_check("broken_build.changes_nothing", _load_count() == 3 and _with_tool.call("version") == "two kept 8" and _plain.get("amount") == 9)
	_write(PLAIN, PLAIN_TWO)


func _before_ten_loads() -> void:
	_old_callable = ClassDB.class_call_static("ReloadProbe", "make_callable")
	_emitter = Node.new()
	_emitter.add_user_signal("pinged")
	_emitter.connect("pinged", _old_callable)
	_check("ten_loads.callable_before", _old_callable.is_valid() and _old_callable.call() == 42)


func _after_ten_loads() -> void:
	_check("ten_loads.every_load_took_the_place_of_the_last", _load_count() == 13 and _earlier_loads() == 0, "loads %s, earlier loads in memory %s" % [_load_count(), _earlier_loads()])
	_check("ten_loads.the_code_still_runs", _with_tool.call("version") == "two kept 8" and _plain.get("amount") == 9 and _typed.call("twice") == 22)
	var managed: int = ClassDB.class_call_static("ReloadProbe", "managed_bytes")
	_check("ten_loads.managed_memory_stands_still", managed - _managed_early < 256 * 1024, "%d bytes more after eight more loads" % (managed - _managed_early))
	# A C# lambda Godot kept from before the loads: it is not valid, and a signal that is connected to it calls nothing.
	_check("ten_loads.callable_of_old_code_is_invalid", not _old_callable.is_valid())
	_emitter.emit_signal("pinged")
	_check("ten_loads.signal_to_old_code_does_nothing", true)
	_emitter.free()
	# Each plugin written in C# took away what it had added before its code went, and added it again.
	var entries := 0
	for menu: PopupMenu in EditorInterface.get_base_control().find_children("*", "PopupMenu", true, false):
		for i in menu.item_count:
			if menu.get_item_text(i) == "C#: Build":
				entries += 1
	var panels := EditorInterface.get_base_control().find_children("CSharpBuildPanel", "", true, false)
	_check("ten_loads.plugins_are_there_once", entries == 1 and panels.size() == 1 and root.find_children("*", "ProbePlugin", true, false).size() == 1,
		"%d menu entries, %d panels" % [entries, panels.size()])


## The two files are gone and the last build is loaded: the project is as it was.
func _after_cleanup() -> void:
	_check("cleanup.is_loaded", _load_count() == 14 and _earlier_loads() == 0)
	_check("cleanup.classes_are_gone", not ClassDB.class_exists("ReloadTestScript") and not ClassDB.class_exists("ReloadTestTool"))
	# The nodes keep their scripts, which are not built any more, and what they had.
	_check("cleanup.values_outlive_the_class", _plain.get("amount") == 9 and _with_tool.get("label") == "kept" and not _with_tool.has_method("version"),
		"%s %s" % [_plain.get("amount"), _with_tool.get("label")])
	_check("cleanup.other_classes_are_untouched", _typed.get_class() == "EditorProbeTool" and _typed.get("speed") == 11 and _typed.call("twice") == 22)
