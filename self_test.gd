extends Node3D
## Neutral observer for automated runs. It stays in GDScript on purpose, so
## the same check works whichever C# runtime drives the box.
##
## Does nothing unless the user argument --selftest is given:
##   godot --headless --path . --fixed-fps 60 -- --selftest
## It then prints one line on frame 60 and quits with exit code 0.

const TEST_FRAME := 60

var _frame := 0


func _ready() -> void:
	if not OS.get_cmdline_user_args().has("--selftest"):
		set_process(false)


func _process(_delta: float) -> void:
	_frame += 1
	if _frame == TEST_FRAME:
		print("SELFTEST frame=%d rotation_y=%.6f" % [_frame, $Box.rotation.y])
		get_tree().quit(0)
