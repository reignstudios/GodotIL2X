extends SceneTree
## The editor test: what Godot's editor does with the C# classes. Run with
##   tests/run.ps1 -Godot <godot console executable> -Editor
## which starts the editor headless with this script. It prints one line per check
## ("PASS editor.<name>" or "FAIL editor.<name>: <what>") and a last line
## "EDITORTEST passed=<n> failed=<n>", and ends the editor.
##
## It is a script of its own, and not a scene of the self-test, because an exported
## game has no editor.

var _passed := 0
var _failed := 0


const SCENE := "res://tests/editor/editor_scene.tscn"
const ICON := "res://tests/editor/probe_icon.svg"
## A step that waits for the editor gives up after this many frames.
const FRAME_LIMIT := 3000

var _step := 0
var _frames := 0


## The checks run in frames, and only once the root of the tree is ready and the editor
## has read the project's files: before that a node that is added to the tree is not made
## ready, and the editor opens no scene.
func _process(_delta: float) -> bool:
	_frames += 1
	match _step:
		0:
			if root.is_node_ready() and not EditorInterface.get_resource_filesystem().is_scanning():
				_check("runs_in_the_editor", Engine.is_editor_hint())
				_class_without_tool()
				_class_with_tool()
				EditorInterface.open_scene_from_path(SCENE)
				_next()
			elif _frames > FRAME_LIMIT:
				_check("editor_started", false, "the editor was not ready after %d frames" % FRAME_LIMIT)
				_end()
		1:
			# The scene dock has a line for each node once the scene is open.
			var lines := _scene_dock_lines()
			if lines.size() == 2 or _frames > FRAME_LIMIT:
				_opened_scene(lines)
				_car()
				_end()
	return false


func _next() -> void:
	_step += 1
	_frames = 0


func _end() -> void:
	_step = -1
	print("EDITORTEST passed=%d failed=%d" % [_passed, _failed])
	quit(0 if _failed == 0 and _passed > 0 else 1)


func _check(check_name: String, passed: bool, what: String = "") -> void:
	if passed:
		_passed += 1
		print("PASS editor." + check_name)
	else:
		_failed += 1
		print("FAIL editor." + check_name + ("" if what.is_empty() else ": " + what))


## One line for each property a class registered itself: "name|type|hint|hint string|usage".
func _describe(class_name_: String) -> String:
	var lines := PackedStringArray()
	for property in ClassDB.class_get_property_list(class_name_, true):
		lines.append("%s|%d|%d|%s|%d" % [property.name, property.type, property.hint, property.hint_string, property.usage])
	return "\n".join(lines)


## The same for an object, as the inspector lists it: only the entries of the given class.
func _listed(object: Object, class_name_: String) -> String:
	var own := {}
	for property in ClassDB.class_get_property_list(class_name_, true):
		own[property.name] = true
	var lines := PackedStringArray()
	for property in object.get_property_list():
		if own.has(property.name):
			lines.append("%s|%d|%d|%s|%d" % [property.name, property.type, property.hint, property.hint_string, property.usage])
	return "\n".join(lines)


func _class_without_tool() -> void:
	var probe: Node = ClassDB.instantiate("EditorProbe")
	_check("plain.is_made", probe != null and probe.get_class() == "EditorProbe" and probe.is_class("Node"))
	root.add_child(probe)
	_check("plain.runs_no_code", probe.get("ready_runs") == 0, str(probe.get("ready_runs")))
	_check("plain.has_the_default_values", probe.get("speed") == 3 and ClassDB.class_get_property_default_value("EditorProbe", "speed") == 3)
	_check("plain.lists_its_properties", _listed(probe, "EditorProbe") == "speed|2|0||6\nready_runs|2|0||6", _listed(probe, "EditorProbe"))
	probe.set("speed", 9)
	_check("plain.keeps_a_value", probe.get("speed") == 9)
	var packed := PackedScene.new()
	var error := packed.pack(probe)
	var state := packed.get_state()
	var stored := PackedStringArray()
	for i in state.get_node_property_count(0):
		stored.append(state.get_node_property_name(0, i))
	_check("plain.scene_stores_what_differs", error == OK and " ".join(stored) == "speed", " ".join(stored))
	var copy: Node = packed.instantiate()
	_check("plain.scene_gives_it_back", copy.get_class() == "EditorProbe" and copy.get("speed") == 9)
	copy.free()
	probe.free()


func _class_with_tool() -> void:
	var probe: Node = ClassDB.instantiate("EditorProbeTool")
	root.add_child(probe)
	_check("tool.runs_its_code", probe.get("ready_runs") == 1, str(probe.get("ready_runs")))
	probe.set("speed", 21)
	_check("tool.method", probe.call("twice") == 42)
	var button: Variant = probe.get("count_button")
	_check("tool.button_is_listed", _listed(probe, "EditorProbeTool").ends_with("count_button|25|39|Count,Add|4"), _listed(probe, "EditorProbeTool"))
	button.call()
	_check("tool.button_runs", probe.get("ready_runs") == 11, str(probe.get("ready_runs")))
	probe.free()


## The lines of the scene dock below the root of the scene that is open: name -> icon.
func _scene_dock_lines() -> Dictionary:
	var lines := {}
	if EditorInterface.get_edited_scene_root() == null:
		return lines
	for dock in EditorInterface.get_base_control().find_children("*", "SceneTreeEditor", true, false):
		for child in dock.get_children():
			if child is Tree and child.get_root() != null and child.get_root().get_text(0) == EditorInterface.get_edited_scene_root().name:
				for line in child.get_root().get_children():
					lines[line.get_text(0)] = line.get_icon(0)
	return lines


## A scene with a node of each class, opened in the editor as a person opens it.
func _opened_scene(lines: Dictionary) -> void:
	var scene_root := EditorInterface.get_edited_scene_root()
	_check("scene.opens", scene_root != null and scene_root.get_child_count() == 2 and lines.size() == 2)
	if scene_root == null or scene_root.get_child_count() != 2 or lines.size() != 2:
		return
	var with_tool := scene_root.get_node("WithTool")
	var plain := scene_root.get_node("Plain")
	_check("scene.tool_class_runs", with_tool.get("ready_runs") == 1 and with_tool.call("twice") == 10, str(with_tool.get("ready_runs")))
	_check("scene.plain_class_does_not_run", plain.get("ready_runs") == 0, str(plain.get("ready_runs")))
	_check("scene.plain_class_keeps_its_values", plain.get_class() == "EditorProbe" and plain.get("speed") == 12)
	var tool_icon: Texture2D = lines.get("WithTool")
	var plain_icon: Texture2D = lines.get("Plain")
	_check("scene.icon_of_the_class", tool_icon != null and tool_icon.resource_path == ICON, "" if tool_icon == null else tool_icon.resource_path)
	_check("scene.no_icon_is_the_one_of_the_base_class", plain_icon != null and plain_icon == EditorInterface.get_base_control().get_theme_icon("Node", "EditorIcons"))


## The settings of the car of the main scene, as the inspector shows them.
func _car() -> void:
	pass
