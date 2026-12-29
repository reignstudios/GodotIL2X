extends Node
## The Godot side of the resources test: it holds, makes and counts objects.

var held = null


func hold(value) -> void:
	held = value


func get_held():
	return held


func drop() -> void:
	held = null


func make_gradient() -> Gradient:
	var gradient := Gradient.new()
	gradient.add_point(0.5, Color.RED)
	return gradient


func give_sphere(to: MeshInstance3D) -> void:
	var sphere := SphereMesh.new()
	sphere.radius = 2.5
	to.mesh = sphere


func make_data(number: int):
	var data = ClassDB.instantiate("TestData")
	data.number = number
	return data


func number_of(data) -> int:
	return data.number


## The children of a node whose material is alive, has the color C# gave it,
## and is referred to by the node alone.
func count_materials(parent: Node, only_referred_by_node: bool) -> int:
	var count := 0
	for index in parent.get_child_count():
		var material = parent.get_child(index).material_override
		if material == null or not is_instance_valid(material):
			continue
		if not is_equal_approx(material.albedo_color.r, index / 100.0):
			continue
		# One reference is the node's, one is the local variable here.
		if only_referred_by_node and material.get_reference_count() != 2:
			continue
		count += 1
	return count
