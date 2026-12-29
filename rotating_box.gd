extends MeshInstance3D
## Stand-in for the C# class that will replace it in the next step.

## Rotation speed in radians per second.
@export var speed: float = 1.0


func _process(delta: float) -> void:
	rotate_y(speed * delta)
