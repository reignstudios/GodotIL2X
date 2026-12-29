extends Node
## The Godot side of the callables test: callables made by GDScript, and
## functions that call what C# hands over.

signal custom(value)

var kept = null
var log: Array = []


func add(a, b):
	return a + b


func record(value) -> void:
	log.append(value)


func make_method() -> Callable:
	return add


func make_lambda() -> Callable:
	return func(x): return x * 2


func make_bound() -> Callable:
	return add.bind(10)


func make_null() -> Callable:
	return Callable()


func call0(callable: Callable):
	return callable.call()


func call1(callable: Callable, a):
	return callable.call(a)


func call2(callable: Callable, a, b):
	return callable.call(a, b)


func call_with(callable: Callable, arguments: Array):
	return callable.callv(arguments)


func describe(callable: Callable) -> String:
	return "%s/%s/%s/%d" % [callable.is_valid(), callable.is_custom(), callable.is_standard(), callable.get_argument_count()]


func object_of(callable: Callable) -> Object:
	return callable.get_object()


func keep(callable) -> void:
	kept = callable


func call_kept_none():
	return kept.call()


func call_kept(a):
	return kept.call(a)


func is_kept(callable: Callable) -> bool:
	return kept == callable


func text(value) -> String:
	return str(value)


@rpc("any_peer", "call_local")
func remote(value) -> void:
	log.append("rpc:" + str(value))


## Sets and calls the exported callable of the C# node.
func use_exported(target: Node) -> int:
	target.handler = add
	return target.handler.call(2, 3)
