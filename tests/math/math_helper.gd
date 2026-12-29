extends Node
## The Godot side of the math test. C# computes a value and sends it here with the
## GDScript expression that has to give the same value from the same inputs
## (named a, b, c and d). This script evaluates the expression and compares.
##
## Numbers are compared with a tolerance: the difference may be 0.0001 of the
## larger value, or 0.0001 for values below one. C# computes in its own code, so
## the last digits can differ from the engine's.

const TOLERANCE := 0.0001

var _scripts := {}


## An empty text when `actual` is what the expression gives, otherwise what differs.
func check(expression: String, actual, a, b, c, d) -> String:
	var script: GDScript = _scripts.get(expression)
	if script == null:
		script = GDScript.new()
		script.source_code = "static func f(a, b, c, d):\n\treturn " + expression + "\n"
		if script.reload() != OK:
			return "GDScript does not accept the expression: " + expression
		_scripts[expression] = script
	var expected = script.call("f", a, b, c, d)
	if _same(expected, actual):
		return ""
	return "%s gives %s (%s), C# gave %s (%s)" % [expression, var_to_str(expected), type_string(typeof(expected)), var_to_str(actual), type_string(typeof(actual))]


func _same(expected, actual) -> bool:
	var expected_numbers = _numbers(expected)
	var actual_numbers = _numbers(actual)
	if expected_numbers == null or actual_numbers == null:
		return typeof(expected) == typeof(actual) and expected == actual
	# A whole number and a fraction may stand for each other (sign(), for one, gives either).
	if typeof(expected) != typeof(actual) and not (_is_number(expected) and _is_number(actual)):
		return false
	if expected_numbers.size() != actual_numbers.size():
		return false
	for index in expected_numbers.size():
		if not _close(expected_numbers[index], actual_numbers[index]):
			return false
	return true


func _is_number(value) -> bool:
	return typeof(value) == TYPE_INT or typeof(value) == TYPE_FLOAT


func _close(expected: float, actual: float) -> bool:
	if is_nan(expected) or is_nan(actual):
		return is_nan(expected) and is_nan(actual)
	if is_inf(expected) or is_inf(actual):
		return expected == actual
	return absf(expected - actual) <= TOLERANCE * maxf(1.0, maxf(absf(expected), absf(actual)))


## The numbers a value is made of, or null for a value that is compared as a whole.
func _numbers(value):
	match typeof(value):
		TYPE_INT, TYPE_FLOAT:
			return [float(value)]
		TYPE_VECTOR2, TYPE_VECTOR2I:
			return [float(value.x), float(value.y)]
		TYPE_VECTOR3, TYPE_VECTOR3I:
			return [float(value.x), float(value.y), float(value.z)]
		TYPE_VECTOR4, TYPE_VECTOR4I, TYPE_QUATERNION:
			return [float(value.x), float(value.y), float(value.z), float(value.w)]
		TYPE_RECT2, TYPE_RECT2I:
			return [float(value.position.x), float(value.position.y), float(value.size.x), float(value.size.y)]
		TYPE_AABB:
			return [value.position.x, value.position.y, value.position.z, value.size.x, value.size.y, value.size.z]
		TYPE_PLANE:
			return [value.normal.x, value.normal.y, value.normal.z, value.d]
		TYPE_COLOR:
			return [value.r, value.g, value.b, value.a]
		TYPE_TRANSFORM2D:
			return [value.x.x, value.x.y, value.y.x, value.y.y, value.origin.x, value.origin.y]
		TYPE_BASIS:
			return [value.x.x, value.x.y, value.x.z, value.y.x, value.y.y, value.y.z, value.z.x, value.z.y, value.z.z]
		TYPE_TRANSFORM3D:
			var b: Basis = value.basis
			return [b.x.x, b.x.y, b.x.z, b.y.x, b.y.y, b.y.z, b.z.x, b.z.y, b.z.z, value.origin.x, value.origin.y, value.origin.z]
		TYPE_PROJECTION:
			return [value.x.x, value.x.y, value.x.z, value.x.w, value.y.x, value.y.y, value.y.z, value.y.w, value.z.x, value.z.y, value.z.z, value.z.w, value.w.x, value.w.y, value.w.z, value.w.w]
	return null
