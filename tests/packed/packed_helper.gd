extends Node
## The Godot side of the packed array test: packed arrays made by GDScript,
## and functions that tell what GDScript received from C#.

var kept = null


func make(kind: String):
	match kind:
		"byte": return PackedByteArray([0, 1, 127, 128, 255])
		"int32": return PackedInt32Array([-2147483648, -1, 0, 1, 2147483647])
		"int64": return PackedInt64Array([-9223372036854775807, -1, 0, 1, 9223372036854775807])
		"float32": return PackedFloat32Array([0.5, -1.25, 3.0])
		"float64": return PackedFloat64Array([0.1, -1e300, 3.0])
		"string": return PackedStringArray(["", "héllo", "wörld 😀"])
		"vector2": return PackedVector2Array([Vector2(1, 2), Vector2(-3.5, 4)])
		"vector3": return PackedVector3Array([Vector3(1, 2, 3), Vector3(-4, 5.5, 6)])
		"color": return PackedColorArray([Color(0.25, 0.5, 0.75, 1), Color(1, 0, 0, 0.5)])
		"vector4": return PackedVector4Array([Vector4(1, 2, 3, 4), Vector4(-5, 6, 7.5, 8)])
	return null


func make_empty(kind: String):
	var array = make(kind)
	array.clear()
	return array


func same_as_made(kind: String, value) -> bool:
	return typeof(value) == typeof(make(kind)) and value == make(kind)


func kind_of(value) -> int:
	return typeof(value)


func size_of(value) -> int:
	return value.size()


func echo(value):
	return value


func text(value) -> String:
	return str(value)


func keep(value) -> void:
	kept = value


## Makes the kept array one longer.
func change_kept() -> void:
	kept.append(kept[0])


func count_bytes(bytes: PackedByteArray, value: int) -> int:
	return bytes.count(value)


func make_large_bytes(count: int) -> PackedByteArray:
	var bytes := PackedByteArray()
	bytes.resize(count)
	bytes.fill(7)
	bytes[count - 1] = 9
	return bytes


func typed_parameters(bytes: PackedByteArray, names: PackedStringArray, points: PackedVector3Array) -> String:
	return "%d %s %s" % [bytes.size(), ",".join(names), points[0]]


func array_type(array: Array) -> String:
	return "%s/%d" % [array.is_typed(), array.get_typed_builtin()]


## Sets and reads the exported packed arrays of the C# node.
func use_exported(target: Node) -> String:
	target.numbers = PackedInt32Array([1, 2, 3])
	target.names = PackedStringArray(["a", "b"])
	target.points = PackedVector2Array([Vector2(1, 2)])
	return str(target.numbers) + str(target.names) + str(target.points)
