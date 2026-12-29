extends Node
## The Godot side of the methods test: what GDScript sees of the methods, constants
## and enums a C# class exports, and calls of them written the way a script writes them.


func _info(value: Dictionary) -> String:
	return "%d:%s:%d:%s:%d" % [value.type, value.class_name, value.hint, value.hint_string, value.usage]


## One line per method the class registered itself, sorted:
## "name|flags|result|argument name=type:class:hint:hint string:usage, ...|defaults".
func describe_methods(class_name_: String) -> String:
	var lines: Array[String] = []
	for method in ClassDB.class_get_method_list(class_name_, true):
		var arguments := PackedStringArray()
		for argument in method.args:
			arguments.append(argument.name + "=" + _info(argument))
		lines.append("%s|%d|%s|%s|%s" % [method.name, method.flags, _info(method["return"]), ", ".join(arguments), str(method.default_args)])
	lines.sort()
	return "\n".join(lines)


## The constants and enums the class registered itself.
func describe_constants(class_name_: String) -> String:
	var lines := PackedStringArray()
	var constants := ClassDB.class_get_integer_constant_list(class_name_, true)
	constants.sort()
	for constant in constants:
		lines.append("%s=%d %s" % [constant, ClassDB.class_get_integer_constant(class_name_, constant), ClassDB.class_get_integer_constant_enum(class_name_, constant, true)])
	var enums := ClassDB.class_get_enum_list(class_name_, true)
	enums.sort()
	for enum_name in enums:
		lines.append("%s: %s%s" % [enum_name, ",".join(ClassDB.class_get_enum_constants(class_name_, enum_name, true)), " (flags)" if ClassDB.is_class_enum_bitfield(class_name_, enum_name) else ""])
	return "\n".join(lines)


## Constants and enums by their names, as a script writes them.
func constants() -> String:
	var state: MethodsSample.State = MethodsSample.State.WHEN_PAUSED
	return "%d %d %d %d %d %d %d %d" % [MethodsSample.MAX_SPEED, MethodsSample.BIG, MethodsSample.ANSWER, state, MethodsSample.RUNNING,
		MethodsSample.Elements.EARTH, MethodsChild.CHILD_LIMIT, MethodsChild.MAX_SPEED]


## Calls with the types known to the script: Godot passes the values directly.
func typed_calls(sample: MethodsSample, other: Node) -> String:
	var parts := PackedStringArray()
	parts.append(str(sample.add(2, 3)))
	parts.append(str(MethodsSample.twice(21)))
	parts.append(sample.greet())
	parts.append(sample.greet("you", 2, true))
	parts.append(str(sample.stretch(2.0)))
	parts.append(str(sample.stretch(2.0, 4.0)))
	parts.append(str(sample.big_sum(1 << 40, 200, -3, 4000000000)))
	parts.append(str(sample.half(5.0)))
	parts.append(str(sample.not(false)))
	var next: MethodsSample.State = sample.next(MethodsSample.State.IDLE)
	parts.append(str(next == MethodsSample.State.RUNNING))
	parts.append(str(sample.mix(MethodsSample.Elements.FIRE)))
	parts.append(str(sample.mix(MethodsSample.Elements.FIRE, MethodsSample.Elements.EARTH)))
	parts.append(str(sample.mode()))
	parts.append(str(sample.echo(other) == other))
	parts.append(str(sample.echo(null) == null))
	parts.append(str(sample.make_counted().get_reference_count()))
	var data: MethodsData = sample.make_data(7)
	parts.append(str(data.triple()))
	parts.append(str(sample.read_data(data)))
	parts.append(str(sample.read_data()))
	parts.append(MethodsSample.describe())
	parts.append(MethodsSample.describe(other))
	parts.append(str(sample.any("text")))
	parts.append(str(sample.type_of()))
	parts.append(str(sample.type_of(Vector2.ONE)))
	var doubled: Array[int] = sample.doubled([1, 2, 3])
	parts.append(str(doubled))
	var counted: Dictionary[String, int] = sample.count(PackedStringArray(["a", "b", "a"]))
	parts.append(str(counted))
	parts.append(str(sample.reversed([1, "two", 3.0])))
	var children: Array[Node] = sample.children()
	parts.append(str(children.size() == 1 and children[0] == sample))
	parts.append(str(sample.corners(AABB(Vector3(1, 2, 3), Vector3(1, 1, 1)))))
	parts.append(str(sample.total(PackedInt32Array([1, 2, 3]))))
	parts.append(sample.empties())
	parts.append(sample.empties([1], "x", PackedInt32Array([1, 2]), {1: 2}))
	parts.append(str(sample.call_it(func(value): return value * 3, 5)))
	parts.append(str(sample.adder().call(20, 22)))
	parts.append(str(sample.tag(&"tagged")))
	parts.append(str(sample.parent(^"a/b")))
	parts.append(str(sample.flip(Vector2(1, 2))))
	parts.append(str(sample.moved(Transform3D.IDENTITY, Vector3(1, 2, 3)).origin))
	parts.append(str(sample.darker(Color(1, 1, 1, 1))))
	parts.append(str(sample.other_name()))
	return " ; ".join(parts)


## Calls by name: Godot passes Variants, and the C# side fills in what was left out.
func dynamic_calls(sample: Object, other: Node) -> String:
	var parts := PackedStringArray()
	parts.append(str(sample.call("add", 2, 3)))
	parts.append(str(sample.call("greet")))
	parts.append(str(sample.call("greet", "x")))
	parts.append(str(sample.callv("stretch", [2.0])))
	parts.append(str(sample.call("mix", 1)))
	parts.append(str(sample.call("echo", other) == other))
	parts.append(str(sample.call("make_counted").get_reference_count()))
	parts.append(str(sample.call("read_data")))
	parts.append(str(sample.call("read_data", sample.call("make_data", 4))))
	parts.append(str(sample.call("type_of")))
	parts.append(str(sample.call("any", [1, 2])))
	parts.append(str(sample.call("doubled", [4, 5])))
	parts.append(str(sample.call("total", [1, 2, 3])))
	parts.append(str(sample.call("empties")))
	parts.append(str(sample.call("secret")))
	parts.append(str(Callable(sample, "add").call(4, 5)))
	parts.append(str(Callable(sample, "add").bind(1).call(1)))
	parts.append(str(ClassDB.class_call_static("MethodsSample", "twice", 4)))
	parts.append(str(sample.has_method("secret")))
	parts.append(str(sample.has_method("not_given")))
	parts.append(str(sample.has_method("NotGiven")))
	return " ; ".join(parts)


## A signal of a node of the engine, connected to methods of the C# object.
func connect_button(button: BaseButton, sample: MethodsSample) -> void:
	button.pressed.connect(sample.on_pressed)
	button.toggled.connect(sample.on_toggled)


func call_later(sample: Object) -> void:
	sample.call_deferred("touch")
	sample.touch.call_deferred()


func call_failing(sample: Object):
	return sample.call("fail")


func rpc_config_of(node: Node) -> Dictionary:
	return node.get_node_rpc_config()


## The properties the class registered itself: "name|type|hint|hint string|usage|class name".
func describe_properties(class_name_: String) -> String:
	var lines := PackedStringArray()
	for property in ClassDB.class_get_property_list(class_name_, true):
		lines.append("%s|%d|%d|%s|%d|%s" % [property.name, property.type, property.hint, property.hint_string, property.usage, property.class_name])
	return "\n".join(lines)
