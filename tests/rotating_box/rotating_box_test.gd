extends Node3D
## The first test, and the oldest: a C# node class rotates a box, and this
## script watches it. It stays in GDScript on purpose: it is a neutral observer,
## so the same check works whichever C# runtime drives the box.
##
## The value is 59/60 because this node is processed before its child Box.

const TEST_FRAME := 60
const EXPECTED := "SELFTEST frame=60 rotation_y=0.983334"

## Read by the runner.
var finished := false
var results := ""

var _frame := 0


func _process(_delta: float) -> void:
	_frame += 1
	if _frame == TEST_FRAME:
		var line := "SELFTEST frame=%d rotation_y=%.6f" % [_frame, $Box.rotation.y]
		results = line + "\n" + ("PASS" if line == EXPECTED else "FAIL") + " rotating_box.rotation_y\n"
		finished = true
