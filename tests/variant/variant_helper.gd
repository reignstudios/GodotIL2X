extends Node
## The Godot side of the Variant test: values made by GDScript, and functions
## that tell what GDScript received from C#.

var stored = null


func sample(sample_name: String):
	match sample_name:
		"nil": return null
		"bool": return true
		"int": return -1234567890123
		"float": return 0.1
		"string": return "héllo wörld"
		"empty_string": return ""
		"vector2": return Vector2(1.5, -2)
		"vector2i": return Vector2i(3, -4)
		"rect2": return Rect2(1, 2, 3, 4)
		"rect2i": return Rect2i(1, 2, 3, 4)
		"vector3": return Vector3(1.5, -2, 0.25)
		"vector3i": return Vector3i(1, -2, 3)
		"transform2d": return Transform2D(Vector2(1, 2), Vector2(3, 4), Vector2(5, 6))
		"vector4": return Vector4(1, 2, 3, 4)
		"vector4i": return Vector4i(1, 2, 3, 4)
		"plane": return Plane(0, 1, 0, 5)
		"quaternion": return Quaternion(0.5, 0.5, 0.5, 0.5)
		"aabb": return AABB(Vector3(1, 2, 3), Vector3(4, 5, 6))
		"basis": return Basis(Vector3(1, 2, 3), Vector3(4, 5, 6), Vector3(7, 8, 9))
		"transform3d": return Transform3D(Basis(Vector3(1, 2, 3), Vector3(4, 5, 6), Vector3(7, 8, 9)), Vector3(10, 11, 12))
		"projection": return Projection(Vector4(1, 2, 3, 4), Vector4(5, 6, 7, 8), Vector4(9, 10, 11, 12), Vector4(13, 14, 15, 16))
		"color": return Color(0.25, 0.5, 0.75, 1)
		"string_name": return &"a name"
		"node_path": return ^"A/B:c"
		"rid": return rid_from_int64(42)
		"object": return self
		"array": return [1, "two", 3.0]
		"dictionary": return {"a": 1}
		"callable": return echo
		"packed_int32_array": return PackedInt32Array([1, 2, 3])
	return null


## True when C# passed the same value as sample() makes, with the same type.
func same_as_sample(sample_name: String, value) -> bool:
	var expected = sample(sample_name)
	return typeof(value) == typeof(expected) and value == expected


func echo(value):
	return value


func type_of(value) -> int:
	return typeof(value)


func text_of(value) -> String:
	return str(value)


func set_stored(value) -> void:
	stored = value


func sum(a, b):
	return a + b


func count_arguments(a0, a1, a2, a3, a4, a5, a6, a7, a8, a9, a10, a11, a12, a13, a14, a15, a16, a17, a18, a19) -> int:
	return a0 + a1 + a2 + a3 + a4 + a5 + a6 + a7 + a8 + a9 + a10 + a11 + a12 + a13 + a14 + a15 + a16 + a17 + a18 + a19
