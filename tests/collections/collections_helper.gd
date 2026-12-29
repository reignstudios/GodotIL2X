extends Node
## The Godot side of the collections test: arrays and dictionaries made by
## GDScript, and functions that tell what GDScript received from C#.

var kept = null


func make_array() -> Array:
	return [1, "two", 3.5, Vector2(1, 2), null]


func make_int_array() -> Array[int]:
	return [3, 1, 2]


func make_node_array() -> Array[Node]:
	return [self, get_parent()]


func make_nested() -> Array:
	return [[1, 2], [3], {"k": [4, 5]}]


func make_dictionary() -> Dictionary:
	return {"a": 1, 2: "two", Vector2i(1, 2): [1, 2]}


func make_typed_dictionary() -> Dictionary[String, int]:
	return {"one": 1, "two": 2}


func text(value) -> String:
	return str(value)


func kind(value) -> int:
	return typeof(value)


func keep(value) -> void:
	kept = value


func change_kept() -> void:
	if kept is Array:
		kept.append("from GDScript")
	else:
		kept["from GDScript"] = true


func is_kept(value) -> bool:
	return is_same(kept, value)


func index_of(array: Array, value) -> int:
	return array.find(value)


func array_type(array: Array) -> String:
	return "%s/%d/%s" % [array.is_typed(), array.get_typed_builtin(), array.get_typed_class_name()]


func dictionary_type(dictionary: Dictionary) -> String:
	return "%s/%d/%d" % [dictionary.is_typed(), dictionary.get_typed_key_builtin(), dictionary.get_typed_value_builtin()]


func sum(values: Array[int]) -> int:
	var result := 0
	for value in values:
		result += value
	return result


func total(values: Dictionary[String, int]) -> int:
	var result := 0
	for key in values:
		result += values[key]
	return result


func no_arguments() -> String:
	return "none"


## Sets and reads the exported collections of the C# node.
func use_exported(target: Node) -> String:
	target.items = [1, 2]
	target.items.append(3)
	target.table = {"k": "v"}
	target.table["n"] = 5
	return str(target.items) + str(target.table)
