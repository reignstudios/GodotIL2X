extends KindLeaf
## A script on a node of a C# class: the script sees the exported members of the class.

var script_ready := false


func _ready() -> void:
	script_ready = true


func from_script() -> String:
	return "script sees %s %d %d" % [describe(), rank(), level]
