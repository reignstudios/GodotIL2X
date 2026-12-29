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
const CAR := "res://car/car.tscn"
const KIT := "res://car/tuning_sport.tres"

## The settings of the car as the inspector lists them: name|type|hint|hint string|usage.
## A heading is an entry of type 0 with the usage 64, an enum of the class has the usage 65542.
const CAR_SETTINGS := """tuning|24|17|CarTuning|6
Engine|0|0||64
max_speed|3|1|5,60,0.5,suffix:m/s|6
max_reverse_speed|3|1|1,30,0.5,suffix:m/s|6
acceleration|3|1|1,60,0.5,suffix:m/s²|6
Brakes|0|0||64
brake_power|3|1|5,100,1,suffix:m/s²|6
drag|3|1|0,30,0.5,suffix:m/s²|6
Steering|0|0||64
turn_rate|3|1|0.5,6,0.1,suffix:rad/s|6
handling|2|2|Normal:0,Sporty:1,Ice:2|65542
Body|0|0||64
paint|20|0||6
fall_acceleration|3|1|5,60,0.5,suffix:m/s²|6"""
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
				_plugin()
				_next()
		2:
			# The inspector shows the node that was chosen a little later.
			var notes := EditorInterface.get_base_control().find_children("CSharpInspectorNote", "Label", true, false)
			if notes.size() > 0 or _frames > FRAME_LIMIT:
				_inspector_plugin(notes)
				EditorInterface.open_scene_from_path(CAR)
				_next()
		3:
			var edited := EditorInterface.get_edited_scene_root()
			if (edited != null and edited.scene_file_path == CAR) or _frames > FRAME_LIMIT:
				_car(edited)
				_next()
		4:
			# The editor makes its class reference on another thread while it starts.
			var text := _help_text("EditorDocProbe")
			if text.contains("meters per second") or _frames > FRAME_LIMIT:
				_documentation(text)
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


## The plugin written in C# (tests/editor/ProbePlugin.cs): the editor has made one by itself.
func _plugin() -> void:
	_check("plugin.editor_classes_are_known", ClassDB.class_exists("ProbePlugin") and ClassDB.is_parent_class("ProbePlugin", "EditorPlugin")
		and ClassDB.is_parent_class("ProbeInspectorPlugin", "EditorInspectorPlugin"))
	var plugins := root.find_children("*", "ProbePlugin", true, false)
	_check("plugin.added_by_itself", plugins.size() == 1 and plugins[0].is_inside_tree(), str(plugins.size()))
	if plugins.size() != 1:
		return
	var plugin: Node = plugins[0]
	_check("plugin.enter_tree_ran", plugin.get("entered") == 1, str(plugin.get("entered")))
	_check("plugin.uses_the_editors_interface", plugin.call("editor_answers") == true)
	# The entry it added to the menu Project > Tools, chosen as a click chooses it.
	var chosen := 0
	for menu: PopupMenu in EditorInterface.get_base_control().find_children("*", "PopupMenu", true, false):
		for i in menu.item_count:
			if menu.get_item_text(i) == "GodotIL2X: count (a C# plugin)":
				chosen += 1
				menu.index_pressed.emit(i)
	_check("plugin.menu_entry", chosen == 1 and plugin.get("menu_runs") == 1, "%d %s" % [chosen, plugin.get("menu_runs")])
	# Its inspector plugin is asked when a node is chosen.
	var edited := EditorInterface.get_edited_scene_root()
	if edited != null and edited.has_node("WithTool"):
		EditorInterface.inspect_object(edited.get_node("WithTool"))


func _inspector_plugin(notes: Array) -> void:
	_check("plugin.inspector_plugin_adds_a_control", notes.size() == 1 and notes[0].text == "Speed 5: says an inspector plugin written in C#",
		"" if notes.is_empty() else notes[0].text)


## The car of the main scene, opened in the editor: the settings the inspector shows.
## The car has no [Tool], so what the editor holds is a stand-in for it.
## What the editor's help shows for a class: the text of its page, without the marks.
## Asks for the page again every now and then, until the class reference has the class.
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


## The doc comments of a C# class, as the editor's help shows them.
func _documentation(text: String) -> void:
	_check("help.class_summary", text.contains("A class whose doc comments the editor's help shows."), text)
	_check("help.class_remarks", text.contains("The long description, with some code, a word about Speed, a bracket [like this] and bold text.")
			and text.contains("And a second paragraph."))
	_check("help.property", text.contains("How fast it is, in meters per second."))
	_check("help.method", text.contains("Takes health away.") and text.contains("amount_taken: How much is taken.")
			and text.contains("Returns: What is left, see amount_taken."))
	_check("help.signal", text.contains("Emitted when the health has changed."))
	_check("help.constant_and_enum", text.contains("The most health there is.") and text.contains("It waits.") and text.contains("It runs about."))


func _car(car: Node) -> void:
	_check("car.opens", car != null and car.get_class() == "Car" and car.is_class("CharacterBody3D"))
	if car == null or car.get_class() != "Car":
		return
	var listed := _listed(car, "Car")
	if listed != CAR_SETTINGS:
		print("The settings of the car, for CAR_SETTINGS:\n" + listed)
	_check("car.settings_as_the_inspector_lists_them", listed == CAR_SETTINGS)
	_check("car.default_values", car.get("max_speed") == 22.0 and car.get("handling") == 0 and car.get("tuning") == null
		and car.get("paint") == Color(0.85, 0.12, 0.1) and ClassDB.class_get_property_default_value("Car", "brake_power") == 30.0)
	_check("car.enum_of_the_class", ClassDB.class_get_enum_constants("Car", "HandlingMode") == PackedStringArray(["NORMAL", "SPORTY", "ICE"]))

	# What a person does in the inspector: other values, and a tuning kit from a file.
	var kit: Resource = load(KIT)
	_check("car.tuning_kit_loads_in_the_editor", kit != null and kit.get_class() == "CarTuning" and kit.get("label") == "Sport kit" and kit.get("speed_factor") == 1.5)
	car.set("max_speed", 40.0)
	car.set("handling", 2)
	car.set("paint", Color.BLUE)
	car.set("tuning", kit)
	_check("car.keeps_what_is_set", car.get("max_speed") == 40.0 and car.get("handling") == 2 and car.get("paint") == Color.BLUE and car.get("tuning") == kit)
	var packed := PackedScene.new()
	var error := packed.pack(car)
	var state := packed.get_state()
	var stored := PackedStringArray()
	for i in state.get_node_property_count(0):
		stored.append(state.get_node_property_name(0, i))
	_check("car.scene_stores_what_differs", error == OK and " ".join(stored) == "tuning max_speed handling paint", " ".join(stored))
	var copy: Node = packed.instantiate()
	_check("car.scene_gives_it_back", copy.get("max_speed") == 40.0 and copy.get("handling") == 2 and copy.get("tuning") == kit and copy.get("acceleration") == 14.0)
	copy.free()
