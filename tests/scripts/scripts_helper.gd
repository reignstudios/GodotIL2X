extends Node
## The Godot side of the scripts test: what GDScript sees of a node that has a C# script,
## and the things a script does with it.

var hits: Array = []


func attach(target: Object, path: String) -> void:
	target.set_script(load(path))


func detach(target: Object) -> void:
	target.set_script(null)


func script_path(target: Object) -> String:
	var script: Script = target.get_script()
	return "" if script == null else script.resource_path


## "is" asks for the class of the object, which a script does not change.
func is_enemy_class(target: Object) -> bool:
	return target is ScriptEnemy


## The properties the script gives the object: "name:type:hint:hint string:usage", in order.
func describe(target: Object) -> String:
	var lines := PackedStringArray()
	for property in target.get_property_list():
		if property.usage & PROPERTY_USAGE_SCRIPT_VARIABLE or property.name == "Loot" or str(property.name).begins_with("dyn_"):
			lines.append("%s:%d:%d:%s:%d" % [property.name, property.type, property.hint, property.hint_string, property.usage])
	return "\n".join(lines)


func hit(target: Object, amount: int) -> int:
	return target.take_hit(amount)


func hit_default(target: Object) -> int:
	return target.call("take_hit")


func listen(target: Object) -> void:
	target.hit.connect(_on_hit)


func _on_hit(left: int, title: String) -> void:
	hits.append("%s %d" % [title, left])


func heard() -> String:
	return ", ".join(hits)


func read(target: Object) -> String:
	return "%d %s %.1f %s" % [target.health, target.title, target.speed, target.coins]


func write(target: Object) -> void:
	target.health = 55
	target.title = "written"
	target.speed = 7.5
	target.coins = [1, 2, 3]


func text_of(target: Object) -> String:
	return str(target)


func send(target: Object, what: int) -> void:
	target.notification(what)


func has(target: Object, method: String) -> bool:
	return target.has_method(method)


func rpc_names(target: Object) -> String:
	var config: Variant = target.get_script().get_rpc_config()
	var names: Array = config.keys()
	names.sort()
	return "%s channel=%d local=%s" % [names, config[&"shout"].channel, config[&"shout"].call_local]


func script_facts(path: String) -> String:
	var script: Script = load(path)
	var base: Script = script.get_base_script()
	return "%s base=%s type=%s tool=%s can=%s signal=%s default=%s" % [script.get_class(), "" if base == null else base.resource_path,
		script.get_instance_base_type(), script.is_tool(), script.can_instantiate(), script.has_script_signal(&"hit"),
		script.get_property_default_value(&"health")]


func dynamic(target: Object) -> String:
	target.dyn_b = 9
	return "%s %s %s %s %s" % [target.dyn_a, target.dyn_b, target.fixed, target.property_can_revert(&"dyn_a"), target.property_get_revert(&"dyn_a")]


func counts(target: Object) -> String:
	return target.counts()
