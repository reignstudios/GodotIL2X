extends Node
## The Godot side of the singletons test: what GDScript gets for the same calls.


func first_random_after_seed(base: int) -> int:
	seed(base)
	return randi()


func hash_of(value) -> int:
	return hash(value)


func text_of(value) -> String:
	return var_to_str(value)


func physics_ticks() -> int:
	return Engine.physics_ticks_per_second
