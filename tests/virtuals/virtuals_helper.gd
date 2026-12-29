extends Node
## The Godot side of the virtuals test: what a script sees of an object whose C# class
## overrides _Get, _Set, _GetPropertyList and the other methods of Godot's own handling.


## The properties of the object whose names start with "dyn_", or are "locked" or "free_":
## "name:type:hint:hint string:usage", in the order Godot lists them.
func listed(object: Object) -> String:
	var parts := PackedStringArray()
	for property in object.get_property_list():
		if property.name.begins_with("dyn_") or property.name == "locked" or property.name == "free_":
			parts.append("%s:%d:%d:%s:%d" % [property.name, property.type, property.hint, property.hint_string, property.usage])
	return " ".join(parts)


func read_write(object: Object) -> String:
	var parts := PackedStringArray()
	parts.append(str(object.get("dyn_speed")))
	object.set("dyn_speed", 2.5)
	parts.append(str(object.get("dyn_speed")))
	object.dyn_label = "label"
	parts.append(str(object.dyn_label))
	parts.append(str(object.get("dyn_missing")))
	parts.append(str(object.get("missing")))
	parts.append(str("dyn_label" in object))
	parts.append(str(object.locked))
	object.set("dyn_speed", 5.0)
	return " ".join(parts)


func revert(object: Object) -> String:
	return "%s %s %s" % [object.property_can_revert("dyn_speed"), object.property_get_revert("dyn_speed"), object.property_can_revert("dyn_label")]


func text_of(object: Object) -> String:
	return str(object)


func notify(object: Object, what: int) -> void:
	object.notification(what)
