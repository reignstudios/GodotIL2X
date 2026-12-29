extends Node3D
## The test runner. It stays in GDScript on purpose: it is a neutral observer,
## so the same run checks every C# runtime.
##
## It does nothing unless the user argument --selftest is given:
##   godot --headless --path . --fixed-fps 60 -- --selftest
## Then it removes the rest of the main scene and loads the test scenes one
## after another. The root of a test scene has two properties: "finished"
## (bool) and "results" (text: one line per check, "PASS area.name" or
## "FAIL area.name: what"). The runner prints the lines, then a summary, and
## quits with exit code 0 only when no check failed.
##
## tests/expected.txt holds the lines a correct run prints; tests/run.ps1
## runs the game and compares.
##
## With the user argument --stress it starts the long run instead, which is a
## scene of its own (tests/stress/stress.tscn). An exported game takes no scene
## on its command line, so this is how the long run starts there.

## The test scenes, in the order they run. A new test scene is added here.
const TESTS: Array[String] = [
	"res://tests/rotating_box/rotating_box_test.tscn",
	"res://tests/objects/objects_test.tscn",
	"res://tests/exports/exports_test.tscn",
	"res://tests/variant/variant_test.tscn",
	"res://tests/resources/resources_test.tscn",
	"res://tests/singletons/singletons_test.tscn",
	"res://tests/collections/collections_test.tscn",
	"res://tests/packed/packed_test.tscn",
	"res://tests/callables/callables_test.tscn",
	"res://tests/signals/signals_test.tscn",
	"res://tests/methods/methods_test.tscn",
	"res://tests/virtuals/virtuals_test.tscn",
	"res://tests/pointers/pointers_test.tscn",
	"res://tests/classes/classes_test.tscn",
	"res://tests/scripts/scripts_test.tscn",
	"res://tests/async/async_test.tscn",
	"res://tests/math/math_test.tscn",
	"res://tests/api/api_test.tscn",
	"res://tests/car/car_test.tscn",
	"res://tests/menu/menu_test.tscn",
]

## The long run, which the user argument --stress starts.
const STRESS := "res://tests/stress/stress.tscn"

## A scene that has not finished after this many frames, and this much time, has failed.
## Both, because without a window a frame takes no time, and a test that waits for a
## timer or for another thread needs real time.
const MAX_FRAMES := 2000
const MAX_MSEC := 30000

var _index := -1
var _scene: Node
var _frames := 0
var _started_msec := 0
var _passed := 0
var _failed := 0


func _ready() -> void:
	if OS.get_cmdline_user_args().has("--stress"):
		set_process(false)
		get_tree().change_scene_to_file.call_deferred(STRESS)
		return
	if not OS.get_cmdline_user_args().has("--selftest"):
		set_process(false)
		return
	for child in get_children():
		child.free()


func _process(_delta: float) -> void:
	if _scene == null:
		_index += 1
		if _index == TESTS.size():
			print("SELFTEST passed=%d failed=%d" % [_passed, _failed])
			get_tree().quit(0 if _failed == 0 and _passed > 0 else 1)
			set_process(false)
			return
		_start(TESTS[_index])
		return

	_frames += 1
	if _scene.get("finished") == true:
		_report(str(_scene.get("results")))
		_stop()
	elif _frames > MAX_FRAMES and Time.get_ticks_msec() - _started_msec > MAX_MSEC:
		_report("FAIL %s.finished: the scene did not finish in %d frames and %d seconds" % [_name_of(TESTS[_index]), MAX_FRAMES, MAX_MSEC / 1000])
		_stop()


func _start(path: String) -> void:
	var packed := load(path) as PackedScene
	if packed == null:
		_report("FAIL %s.load: the scene cannot be loaded" % _name_of(path))
		return
	_scene = packed.instantiate()
	_frames = 0
	_started_msec = Time.get_ticks_msec()
	add_child(_scene)


func _stop() -> void:
	_scene.free()
	_scene = null


func _report(lines: String) -> void:
	for line in lines.split("\n", false):
		print(line)
		if line.begins_with("PASS "):
			_passed += 1
		elif line.begins_with("FAIL "):
			_failed += 1


func _name_of(path: String) -> String:
	return path.get_file().get_basename()
