extends Node
## The Godot side of the signals test: signals declared in GDScript, handlers
## that record what they get, and what GDScript sees of a C# class's signals.

signal plain
signal one(value)
signal two(a, b)

var received: Array = []


func emit_plain() -> void:
	plain.emit()


func emit_one(value) -> void:
	one.emit(value)


func emit_two(a, b) -> void:
	two.emit(a, b)


## Emits a signal of another object with the given arguments.
func emit_on(target: Object, signal_name: StringName, arguments: Array) -> void:
	target.callv("emit_signal", [signal_name] + arguments)


func on_any(...arguments: Array) -> void:
	received.append(arguments)


func listen(target: Object, signal_name: StringName) -> int:
	return target.connect(signal_name, on_any)


func unlisten(target: Object, signal_name: StringName) -> void:
	target.disconnect(signal_name, on_any)


## Connects and emits the way GDScript writes it: the signal as a member of the object.
func listen_to_member(emitter: Object) -> void:
	emitter.health_changed.connect(on_any)


func emit_member(emitter: Object, a: int, b: int) -> void:
	emitter.health_changed.emit(a, b)


func own_signal() -> Signal:
	return one


func emit_signal_value(value: Signal, argument) -> void:
	value.emit(argument)


func describe_signal(value: Signal) -> String:
	return "%s|%s|%s" % [value.get_object() == self, value.get_name(), value.is_null()]


func text(value) -> String:
	return str(value)


## The arguments of a signal as ClassDB and the editor see them: "name:type:class".
func signal_arguments(target: Object, signal_name: String) -> String:
	for info in target.get_signal_list():
		if info["name"] == signal_name:
			var parts: PackedStringArray = []
			for argument in info["args"]:
				parts.append("%s:%d:%s" % [argument["name"], argument["type"], argument["class_name"]])
			return ",".join(parts)
	return "<no such signal>"
