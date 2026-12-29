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


## Everything Godot knows about the properties a class registered itself, one line
## each: "name|type|hint|hint_string|usage|class_name". Groups and categories are lines too.
func describe(class_name_: String) -> String:
	var lines := PackedStringArray()
	for property in ClassDB.class_get_property_list(class_name_, true):
		lines.append("%s|%d|%d|%s|%d|%s" % [property.name, property.type, property.hint, property.hint_string, property.usage, property.class_name])
	return "\n".join(lines)


## The names of the properties of the class as an object lists them, in order.
func names_listed_by(object: Object, class_name_: String) -> String:
	var own := {}
	for property in ClassDB.class_get_property_list(class_name_, true):
		own[property.name] = true
	var names := PackedStringArray()
	for property in object.get_property_list():
		if own.has(property.name):
			names.append(property.name)
	return " ".join(names)


func default_of(class_name_: String, property: String):
	return ClassDB.class_get_property_default_value(class_name_, property)


## Sets values of every kind the way a script does, and says what it read back.
func write_everything(node: Object, other: Node, resource: Resource) -> String:
	node.small = 5
	node.big = 1 << 40
	node.ratio = 0.5
	node.text = "from GDScript"
	node.color = Color(1, 0, 0, 1)
	node.current_state = 5
	node.affinity = 3
	node.any_node = other
	node.data = resource
	node.any_array = [1, "two"]
	node.numbers = [4, 5, 6] as Array[int]
	node.nodes = [other] as Array[Node]
	node.any_dictionary = {"a": 1}
	node.prices = {"tea": 2} as Dictionary[String, int]
	node.bytes = PackedByteArray([1, 2, 3])
	node.names = PackedStringArray(["x", "y"])
	node.points = PackedVector3Array([Vector3(1, 2, 3)])
	node.action = func(): return 77
	node.anything = Vector2i(3, 4)
	var parts := PackedStringArray()
	parts.append(str(node.small))
	parts.append(str(node.big))
	parts.append(str(node.ratio))
	parts.append(node.text)
	parts.append(str(node.color))
	parts.append(str(node.current_state))
	parts.append(str(node.affinity))
	parts.append(str(node.any_node == other))
	parts.append(str(node.data == resource))
	parts.append(str(node.any_array))
	parts.append(str(node.numbers))
	parts.append(str(node.numbers.is_typed()))
	parts.append(str(node.nodes.size()))
	parts.append(str(node.any_dictionary))
	parts.append(str(node.prices))
	parts.append(str(node.bytes))
	parts.append(str(node.names))
	parts.append(str(node.points))
	parts.append(str(node.action.call()))
	parts.append(str(node.anything))
	return " ; ".join(parts)


## What a wrong type does: Godot refuses it and the value stays.
func write_wrong_type(node: Object) -> bool:
	node.set("small", "not a number")
	return node.small != 0
