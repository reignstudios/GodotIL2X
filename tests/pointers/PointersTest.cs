using System;
using Godot;
using Godot.Collections;

/// <summary>
/// What the generator left out until step 7: virtual methods of the engine that get a
/// pointer to memory of the engine (an audio stream that makes samples, a stream of bytes,
/// packets, a ray of a physics space, each written in C# and called by the engine), the
/// structs of the engine those pointers refer to, properties whose getter the engine keeps
/// to itself, GLTFAccessor.get_type and the global function typeof.
/// The other side is a node with a GDScript, tests/pointers/pointers_helper.gd.
/// </summary>
public partial class PointersTest : TestCase
{
    private Node _helper = null!;

    protected override string Area => "pointers";

    protected override void Run()
    {
        _helper = GetNode("Helper");
        Guard(Audio);
        Guard(Stream);
        Guard(Packets);
        Guard(Ray);
        Guard(Structs);
        Guard(PropertiesByName);
        Guard(Names);
    }

    private void Audio()
    {
        var stream = new RampStream();
        Check("audio.stream_virtuals", stream.GetLength() == 0.0 && stream.InstantiatePlayback() is RampPlayback);
        var playback = (RampPlayback)stream.InstantiatePlayback();
        playback.Start(3.0);
        Vector2[] frames = playback.MixAudio(1f, 4);
        Check("audio.csharp_fills_the_engines_buffer", playback.MixCalls == 1 && frames.Length == 4 && frames[0] == new Vector2(0.03f, -0.03f) && frames[3] == new Vector2(0.06f, -0.06f), frames.Length.ToString());
        Vector2[] more = playback.MixAudio(1f, 2);
        Check("audio.goes_on_where_it_was", more.Length == 2 && more[0] == new Vector2(0.07f, -0.07f) && playback.IsPlaying());
        Vector2[] fromScript = _helper.Call("mix", stream, 3).AsVector2Array();
        Check("audio.from_a_script", fromScript.Length == 3 && fromScript[0] == new Vector2(0.1f, -0.1f) && fromScript[2] == new Vector2(0.12f, -0.12f));
    }

    private void Stream()
    {
        var peer = new MemoryPeer();
        peer.Put16(513);
        peer.PutUtf8String("grün");
        peer.PutData(new byte[] { 1, 2, 3, 4, 5 });
        Check("stream.put", peer.PutCalls >= 3 && peer.GetAvailableBytes() == 2 + 4 + 5 + 5, peer.GetAvailableBytes().ToString());
        Check("stream.get", peer.Get16() == 513 && peer.GetUtf8String() == "grün");
        Godot.Collections.Array data = peer.GetData(5);
        byte[] bytes = data[1].AsByteArray();
        Check("stream.get_data", data[0].AsInt32() == (int)Error.Ok && bytes.Length == 5 && bytes[0] == 1 && bytes[4] == 5 && peer.GetAvailableBytes() == 0 && peer.GetCalls >= 3);
        Godot.Collections.Array past = peer.GetData(2);
        Check("stream.error_from_csharp", past[0].AsInt32() == (int)Error.FileEof);
        // Enough to make the C# buffer grow, in one piece.
        var large = new byte[1000];
        for (int i = 0; i < large.Length; i++)
        {
            large[i] = (byte)(i % 251);
        }
        peer.PutData(large);
        byte[] back = peer.GetData(1000)[1].AsByteArray();
        bool same = back.Length == 1000;
        for (int i = 0; same && i < back.Length; i++)
        {
            same = back[i] == large[i];
        }
        Check("stream.large_block", same);
        Godot.Collections.Array fromScript = _helper.Call("stream_round_trip", peer).AsGodotArray()!;
        Check("stream.from_a_script", fromScript[0].AsInt32() == 4 + 4 + 6 + 8 && fromScript[1].AsInt32() == -7 && fromScript[2].AsString() == "héllo" && fromScript[3].AsDouble() == 2.5 && fromScript[4].AsInt32() == 0);
    }

    private void Packets()
    {
        var peer = new MemoryPackets();
        Check("packets.none_yet", peer.GetAvailablePacketCount() == 0);
        Error put = peer.PutPacket(new byte[] { 9, 8, 7 });
        Check("packets.put", put == Error.Ok && peer.PutCalls == 1 && peer.GetAvailablePacketCount() == 1);
        byte[] packet = peer.GetPacket();
        Check("packets.engine_reads_csharp_memory", packet.Length == 3 && packet[0] == 9 && packet[2] == 7 && peer.GetCalls == 1 && peer.GetPacketError() == Error.Ok);
        var value = new Dictionary { { "name", "box" }, { "at", new Vector3(1f, 2f, 3f) } };
        peer.PutVar(value);
        Dictionary? read = peer.GetVar().AsGodotDictionary();
        Check("packets.variant", read != null && read["name"].AsString() == "box" && read["at"].AsVector3() == new Vector3(1f, 2f, 3f));
        Variant fromScript = _helper.Call("packet_round_trip", peer, new Variant[] { 1, "two", 3.5 }.Length);
        Check("packets.from_a_script", fromScript.AsInt32() == 3);
    }

    private void Ray()
    {
        var space = new FlatSpace();
        space.Ground = this;
        space.Body = PhysicsServer3D.BodyCreate();
        var query = PhysicsRayQueryParameters3D.Create(new Vector3(1f, 4f, 2f), new Vector3(1f, -4f, 6f), 9);
        Dictionary hit = space.IntersectRay(query);
        Check("ray.struct_filled_by_csharp", hit["position"].AsVector3() == new Vector3(1f, 0f, 4f) && hit["normal"].AsVector3() == Vector3.Up && hit["shape"].AsInt32() == 9 &&
            hit["face_index"].AsInt32() == 12 && hit["rid"].AsRid() == space.Body && space.Body.IsValid);
        Check("ray.object_in_the_struct", hit["collider_id"].AsUInt64() == GetInstanceId() && ReferenceEquals(hit["collider"].AsGodotObject(), this));
        Dictionary miss = space.IntersectRay(PhysicsRayQueryParameters3D.Create(new Vector3(0f, 1f, 0f), new Vector3(0f, 2f, 0f)));
        Check("ray.miss", miss.Count == 0);
        Dictionary fromScript = _helper.Call("ray", space, new Vector3(0f, 2f, 0f), new Vector3(0f, -2f, 0f)).AsGodotDictionary()!;
        Check("ray.from_a_script", fromScript["position"].AsVector3() == Vector3.Zero && fromScript["shape"].AsInt32() == 5);
        PhysicsServer3D.FreeRid(space.Body);
        space.Free();
    }

    /// <summary>The structs have the size they have in C, on every runtime.</summary>
    private unsafe void Structs()
    {
        Check("structs.sizes", sizeof(AudioFrame) == 8 && sizeof(ObjectID) == 8 && sizeof(Glyph) == 48 && sizeof(CaretInfo) == 40 && sizeof(PhysicsServer3DExtensionRayResult) == 56 &&
            sizeof(PhysicsServer2DExtensionRayResult) == 48 && sizeof(PhysicsServer3DExtensionShapeResult) == 32 && sizeof(PhysicsServer3DExtensionShapeRestInfo) == 56 &&
            sizeof(PhysicsServer2DExtensionMotionResult) == 80 && sizeof(ScriptLanguageExtensionProfilingInfo) == 32,
            sizeof(Glyph) + " " + sizeof(CaretInfo) + " " + sizeof(PhysicsServer3DExtensionRayResult) + " " + sizeof(PhysicsServer2DExtensionRayResult) + " " + sizeof(PhysicsServer3DExtensionShapeRestInfo) + " " + sizeof(PhysicsServer2DExtensionMotionResult));
        Check("structs.array_inside", sizeof(PhysicsServer3DExtensionMotionCollision) == 80 && sizeof(PhysicsServer3DExtensionMotionResult) == 40 + 32 * 80 + 8,
            sizeof(PhysicsServer3DExtensionMotionCollision) + " " + sizeof(PhysicsServer3DExtensionMotionResult));
        var result = new PhysicsServer3DExtensionMotionResult();
        var collision = new PhysicsServer3DExtensionMotionCollision();
        collision.Depth = 0.5f;
        collision.LocalShape = 3;
        result.Collisions[31] = collision;
        result.CollisionCount = 1;
        bool refused = false;
        try
        {
            result.Collisions[32] = collision;
        }
        catch (IndexOutOfRangeException)
        {
            refused = true;
        }
        Check("structs.array_by_index", result.Collisions[31].Depth == 0.5f && result.Collisions[31].LocalShape == 3 && result.Collisions[0].LocalShape == 0 && result.CollisionCount == 1 && refused);
        var caret = new CaretInfo();
        caret.TrailingDirection = TextServer.Direction.Rtl;
        Check("structs.enum_field", caret.TrailingDirection == TextServer.Direction.Rtl && caret.LeadingDirection == TextServer.Direction.Auto);
    }

    /// <summary>Properties the engine reads and writes with methods it keeps to itself: C# uses the name, as a script does.</summary>
    private void PropertiesByName()
    {
        Image image = Image.CreateEmpty(2, 3, false, Image.Format.Rgba8);
        image.Fill(Colors.Red);
        Dictionary data = image.Data;
        Check("properties.image_data", data["width"].AsInt32() == 2 && data["height"].AsInt32() == 3 && data["format"].AsString() == "RGBA8" && data["data"].AsByteArray().Length == 24);
        var copy = new Image();
        copy.Data = data;
        Check("properties.image_data_set", copy.GetWidth() == 2 && copy.GetHeight() == 3 && copy.GetPixel(1, 2) == Colors.Red);

        var frames = new SpriteFrames();
        frames.AddAnimation("walk");
        Godot.Collections.Array animations = frames.Animations;
        Check("properties.sprite_frames_animations", animations.Count == 2 && animations[1].AsGodotDictionary()!["name"].AsString() == "walk");

        var polygon = new NavigationPolygon();
        polygon.AddOutline(new[] { new Vector2(0f, 0f), new Vector2(4f, 0f), new Vector2(0f, 4f) });
        Godot.Collections.Array outlines = polygon.Outlines;
        var second = new NavigationPolygon();
        second.Outlines = outlines;
        Check("properties.array_of_packed_arrays", outlines.Count == 1 && outlines[0].AsVector2Array().Length == 3 && second.GetOutlineCount() == 1 && second.GetOutline(0)[1] == new Vector2(4f, 0f));

        var constant = new VisualShaderNodeVec4Constant();
        constant.ConstantV4 = new Vector4(1f, 2f, 3f, 4f);
        Check("properties.struct", constant.ConstantV4 == new Vector4(1f, 2f, 3f, 4f) && constant.Constant == new Quaternion(1f, 2f, 3f, 4f));

        var control = new Control();
        control.LayoutMode = 1;
        control.AnchorsPreset = (long)Control.LayoutPreset.FullRect;
        Check("properties.number", control.AnchorsPreset == 15 && control.AnchorRight == 1f && control.AnchorBottom == 1f, control.AnchorsPreset + " " + control.LayoutMode + " " + control.AnchorRight);
        control.Free();

        var translation = new Translation();
        translation.AddMessage("hello", "hallo");
        Check("properties.dictionary", translation.Messages.Count == 1);
    }

    private void Names()
    {
        var accessor = new GltfAccessor();
        accessor.Type = 3;
        Check("names.get_type_keeps_csharps_own", accessor.GetType_() == 3 && accessor.Type == 3 && accessor.GetType() == typeof(GltfAccessor));
        Check("names.typeof", GD.Typeof(5) == (long)Variant.Type.Int && GD.Typeof("text") == (long)Variant.Type.String && GD.Typeof(new Variant()) == 0);
    }
}
