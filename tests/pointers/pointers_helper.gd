extends Node
## The Godot side of the pointers test: a script uses the C# objects through the methods
## of their classes of the engine, and the engine calls the C# methods that get pointers.


func mix(stream: AudioStream, frames: int) -> PackedVector2Array:
	var playback := stream.instantiate_playback()
	playback.start(10.0)
	return playback.mix_audio(1.0, frames)


func stream_round_trip(peer: StreamPeer) -> Array:
	peer.put_32(-7)
	peer.put_utf8_string("héllo")
	peer.put_double(2.5)
	var available := peer.get_available_bytes()
	return [available, peer.get_32(), peer.get_utf8_string(), peer.get_double(), peer.get_available_bytes()]


func packet_round_trip(peer: PacketPeer, value: Variant) -> Variant:
	peer.put_var(value)
	return peer.get_var()


func ray(space: PhysicsDirectSpaceState3D, from: Vector3, to: Vector3) -> Dictionary:
	var query := PhysicsRayQueryParameters3D.create(from, to, 5)
	return space.intersect_ray(query)
