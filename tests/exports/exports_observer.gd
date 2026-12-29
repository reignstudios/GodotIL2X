extends Node
## What Godot knows about the C# classes of the exports test, told by GDScript.


## The properties a class registered itself, as "name:type name:type ...".
func properties_of(class_name_: String) -> String:
	var parts := PackedStringArray()
	for property in ClassDB.class_get_property_list(class_name_, true):
		if property.usage & PROPERTY_USAGE_STORAGE:
			parts.append("%s:%d" % [property.name, property.type])
	return " ".join(parts)


func parent_of(class_name_: String) -> String:
	return ClassDB.get_parent_class(class_name_)


func can_instantiate(class_name_: String) -> bool:
	return ClassDB.can_instantiate(class_name_)


## Reads and writes a property of a C# node the way a script does.
func read(node: Node, property: String):
	return node.get(property)


func write(node: Node, property: String, value) -> void:
	node.set(property, value)


func make(class_name_: String) -> Object:
	return ClassDB.instantiate(class_name_)
