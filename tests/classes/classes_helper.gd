extends Node
## The Godot side of the classes test: what Godot knows about the C# classes, and objects
## of them made and kept by a script.

var kept: Object


## "KindLeaf < KindMiddle < KindBase < Node3D": the class and its base classes up to one of the engine.
func chain(class_name_: StringName) -> String:
	var names := PackedStringArray([class_name_])
	var current := class_name_
	while ClassDB.class_exists(current) and not current in ["Node3D", "Node", "Object", "RefCounted", "Resource"]:
		current = ClassDB.get_parent_class(current)
		names.append(current)
	return " < ".join(names)


func facts() -> String:
	return "%s %s %s %s %s %s" % [ClassDB.can_instantiate("KindBase"), ClassDB.can_instantiate("KindLeaf"), ClassDB.class_exists("KindSpaced"),
		ClassDB.class_exists("KindGeneric"), ClassDB.is_parent_class("KindLeaf", "KindBase"), ClassDB.is_parent_class("KindOfInt", "Node")]


## Objects made by a script, each of a C# class.
func make_all() -> Array:
	return [KindLeaf.new(), KindObject.new(), KindCounted.new(), KindResource.new(), KindSpaced.new(), KindOfInt.new(), ClassDB.instantiate("KindOfText")]


func make_and_keep() -> Object:
	kept = KindLeaf.new()
	kept.write_mark(41)
	return kept


func get_kept() -> Object:
	return kept


func free_kept() -> void:
	kept.free()


func kept_is_valid() -> bool:
	return is_instance_valid(kept)


func echo(object: Object) -> Object:
	return object


func types_of(object: Object) -> String:
	return "%s %s %s %s %s" % [object is KindBase, object is KindMiddle, object is KindLeaf, object is Node3D, object is KindSpaced]


func typed(leaf: KindLeaf) -> String:
	var as_base: KindBase = leaf
	return "%s %d %d %d" % [as_base.describe(), as_base.rank(), leaf.level, leaf.extra]


func free_object(object: Object) -> void:
	object.free()


func is_valid(object) -> bool:
	return is_instance_valid(object)


func make_counted() -> RefCounted:
	var counted := KindCounted.new()
	counted.write_mark(17)
	return counted
