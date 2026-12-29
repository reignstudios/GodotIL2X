using System;
using Godot;
using Array = Godot.Collections.Array;

/// <summary>
/// Godot's packed arrays, which are C# arrays here: every type in both directions,
/// empty and large ones, the rule that an array is always copied on the way, and
/// methods of the engine that take or return them.
/// The other side is a node with a GDScript, tests/packed/packed_helper.gd.
/// </summary>
public partial class PackedTest : TestCase
{
    private Node _helper = null!;

    protected override string Area => "packed";

    /// <summary>Set and read by GDScript.</summary>
    [Export]
    public int[] Numbers { get; set; } = System.Array.Empty<int>();

    [Export]
    public string[] Names { get; set; } = System.Array.Empty<string>();

    [Export]
    public Vector2[] Points { get; set; } = System.Array.Empty<Vector2>();

    protected override void Run()
    {
        _helper = GetNode("Helper");
        Guard(EveryType);
        Guard(CopyRules);
        Guard(Large);
        Guard(Conversions);
        Guard(EngineMethods);
        Guard(Exported);
    }

    // ---- Every type, both ways ----

    private void EveryType()
    {
        Sample("byte", Variant.Type.PackedByteArray, new byte[] { 0, 1, 127, 128, 255 }, static v => v.AsByteArray(), static a => a);
        Sample("int32", Variant.Type.PackedInt32Array, new[] { int.MinValue, -1, 0, 1, int.MaxValue }, static v => v.AsInt32Array(), static a => a);
        Sample("int64", Variant.Type.PackedInt64Array, new[] { -9223372036854775807L, -1L, 0L, 1L, long.MaxValue }, static v => v.AsInt64Array(), static a => a);
        Sample("float32", Variant.Type.PackedFloat32Array, new[] { 0.5f, -1.25f, 3f }, static v => v.AsFloat32Array(), static a => a);
        Sample("float64", Variant.Type.PackedFloat64Array, new[] { 0.1, -1e300, 3.0 }, static v => v.AsFloat64Array(), static a => a);
        Sample("string", Variant.Type.PackedStringArray, new[] { "", "héllo", "wörld 😀" }, static v => v.AsStringArray(), static a => a);
        Sample("vector2", Variant.Type.PackedVector2Array, new[] { new Vector2(1f, 2f), new Vector2(-3.5f, 4f) }, static v => v.AsVector2Array(), static a => a);
        Sample("vector3", Variant.Type.PackedVector3Array, new[] { new Vector3(1f, 2f, 3f), new Vector3(-4f, 5.5f, 6f) }, static v => v.AsVector3Array(), static a => a);
        Sample("color", Variant.Type.PackedColorArray, new[] { new Color(0.25f, 0.5f, 0.75f, 1f), new Color(1f, 0f, 0f, 0.5f) }, static v => v.AsColorArray(), static a => a);
        Sample("vector4", Variant.Type.PackedVector4Array, new[] { new Vector4(1f, 2f, 3f, 4f), new Vector4(-5f, 6f, 7.5f, 8f) }, static v => v.AsVector4Array(), static a => a);

        // A null string in an array is an empty string in Godot.
        string[] withNull = _helper.Call("echo", new string?[] { "a", null, "c" }!).AsStringArray();
        Check("string.null_is_empty", withNull.Length == 3 && withNull[0] == "a" && withNull[1] == "" && withNull[2] == "c");
    }

    private void Sample<T>(string kind, Variant.Type type, T[] expected, Func<Variant, T[]> read, Func<T[], Variant> write) where T : IEquatable<T>
    {
        Variant made = _helper.Call("make", kind);
        Check(kind + ".from_gdscript", made.VariantType == type && Same(read(made), expected));
        Variant written = write(expected);
        Check(kind + ".to_gdscript", written.VariantType == type && _helper.Call("same_as_made", kind, written).AsBool());
        Check(kind + ".there_and_back", Same(read(_helper.Call("echo", written)), expected));

        Variant empty = _helper.Call("make_empty", kind);
        Check(kind + ".empty_from_gdscript", empty.VariantType == type && read(empty).Length == 0);
        Variant writtenEmpty = write(new T[0]);
        Check(kind + ".empty_to_gdscript", _helper.Call("kind_of", writtenEmpty).AsInt32() == (int)type && _helper.Call("size_of", writtenEmpty).AsInt32() == 0);
        Variant writtenNull = write(null!);
        Check(kind + ".null_is_empty", writtenNull.VariantType == type && _helper.Call("size_of", writtenNull).AsInt32() == 0);
    }

    private static bool Same<T>(T[] left, T[] right) where T : IEquatable<T>
    {
        if (left == null || right == null || left.Length != right.Length)
        {
            return false;
        }
        for (int i = 0; i < left.Length; i++)
        {
            if (!left[i].Equals(right[i]))
            {
                return false;
            }
        }
        return true;
    }

    // ---- An array is always copied ----

    private void CopyRules()
    {
        // To Godot: Godot gets its own packed array.
        byte[] mine = { 1, 2, 3 };
        _helper.Call("keep", mine);
        mine[0] = 9;
        Check("copy.to_godot_is_a_copy", _helper.Call("text", _helper.Get("kept")).AsString() == "[1, 2, 3]");

        // From Godot: every read is a new C# array.
        byte[] first = _helper.Get("kept").AsByteArray();
        byte[] second = _helper.Get("kept").AsByteArray();
        first[1] = 9;
        Check("copy.from_godot_is_a_copy", !ReferenceEquals(first, second) && second[1] == 2 && _helper.Call("text", _helper.Get("kept")).AsString() == "[1, 2, 3]");

        // What Godot does to its array afterwards does not reach the C# arrays.
        _helper.Call("change_kept");
        Check("copy.change_in_godot_is_not_seen", first.Length == 3 && second.Length == 3 && _helper.Get("kept").AsByteArray().Length == 4);

        // A Variant takes its copy when it is made.
        int[] numbers = { 1, 2 };
        Variant snapshot = numbers;
        numbers[0] = 5;
        int[] read = snapshot.AsInt32Array();
        read[1] = 7;
        Check("copy.variant_is_a_snapshot", read[0] == 1 && snapshot.AsInt32Array()[1] == 2);

        // The same holds for strings and for the vector types.
        string[] names = { "a", "b" };
        _helper.Call("keep", names);
        names[0] = "z";
        string[] namesBack = _helper.Get("kept").AsStringArray();
        namesBack[1] = "y";
        Check("copy.strings", _helper.Call("text", _helper.Get("kept")).AsString() == _helper.Call("text", new[] { "a", "b" }).AsString());
        Vector3[] points = { new Vector3(1f, 2f, 3f) };
        _helper.Call("keep", points);
        points[0] = Vector3.Zero;
        Check("copy.vectors", _helper.Get("kept").AsVector3Array()[0] == new Vector3(1f, 2f, 3f));
        _helper.Call("keep", default(Variant));

        // A part of an array, and memory of the stack, as a span.
        int[] whole = { 10, 20, 30, 40 };
        Variant part = Variant.CreateFrom(new ReadOnlySpan<int>(whole, 1, 2));
        Check("copy.span_of_a_part", Same(part.AsInt32Array(), new[] { 20, 30 }));
        Span<byte> onStack = stackalloc byte[3];
        onStack[0] = 1;
        onStack[1] = 2;
        onStack[2] = 3;
        Check("copy.span_of_the_stack", Marshalls.RawToBase64(onStack) == "AQID");
    }

    // ---- Large arrays ----

    private void Large()
    {
        const int byteCount = 1000000;
        var bytes = new byte[byteCount];
        for (int i = 0; i < byteCount; i++)
        {
            bytes[i] = (byte)(i % 251);
        }
        Check("large.bytes_to_gdscript", _helper.Call("size_of", bytes).AsInt32() == byteCount
            && _helper.Call("count_bytes", bytes, 250).AsInt32() == byteCount / 251
            && _helper.Call("count_bytes", bytes, 0).AsInt32() == byteCount / 251 + 1);
        byte[] back = _helper.Call("echo", bytes).AsByteArray();
        Check("large.bytes_there_and_back", Same(back, bytes));

        byte[] made = _helper.Call("make_large_bytes", byteCount).AsByteArray();
        long sum = 0;
        for (int i = 0; i < made.Length; i++)
        {
            sum += made[i];
        }
        Check("large.bytes_from_gdscript", made.Length == byteCount && made[0] == 7 && made[byteCount - 1] == 9 && sum == 7L * (byteCount - 1) + 9);

        const int pointCount = 200000;
        var points = new Vector3[pointCount];
        for (int i = 0; i < pointCount; i++)
        {
            points[i] = new Vector3(i, i * 0.5f, -i);
        }
        Check("large.vectors_there_and_back", Same(_helper.Call("echo", points).AsVector3Array(), points));

        const int nameCount = 20000;
        var names = new string[nameCount];
        for (int i = 0; i < nameCount; i++)
        {
            names[i] = "name " + i.ToString();
        }
        string[] namesBack = _helper.Call("echo", names).AsStringArray();
        Check("large.strings_there_and_back", Same(namesBack, names));

        var doubles = new double[100000];
        for (int i = 0; i < doubles.Length; i++)
        {
            doubles[i] = i / 3.0;
        }
        Check("large.doubles_there_and_back", Same(_helper.Call("echo", doubles).AsFloat64Array(), doubles));
    }

    // ---- With Variant and the collections ----

    private void Conversions()
    {
        Variant packed = new[] { 1, 2, 3 };
        Check("convert.variant_as", Same(packed.As<int[]>(), new[] { 1, 2, 3 }) && Same((int[])packed, new[] { 1, 2, 3 }));
        Check("convert.variant_from", Variant.From(new[] { "a" }).VariantType == Variant.Type.PackedStringArray
            && Variant.From(new[] { Colors.Red }).VariantType == Variant.Type.PackedColorArray);
        Check("convert.nil_is_empty", default(Variant).AsByteArray().Length == 0 && default(Variant).AsStringArray().Length == 0);

        // Godot converts between an Array and a packed array.
        Check("convert.array_to_packed", Same(((Variant)new Array(new Variant[] { 1, 2, 3 })).AsInt32Array(), new[] { 1, 2, 3 }));
        Array asArray = packed.AsGodotArray()!;
        Check("convert.packed_to_array", asArray.Count == 3 && asArray[2].AsInt32() == 3);
        Check("convert.equal_by_value", packed.Equals((Variant)new[] { 1, 2, 3 }) && !packed.Equals((Variant)new[] { 1, 2 }));
        Check("convert.to_string", packed.ToString() == "[1, 2, 3]");

        // Packed arrays as elements of the typed collections.
        var lists = new Godot.Collections.Array<byte[]> { new byte[] { 1 }, new byte[] { 2, 3 } };
        Check("convert.array_of_packed", lists.Count == 2 && Same(lists[1], new byte[] { 2, 3 }) && _helper.Call("array_type", lists).AsString() == "true/29");
        var table = new Godot.Collections.Dictionary<string, float[]> { { "half", new[] { 0.5f } } };
        Check("convert.dictionary_of_packed", Same(table["half"], new[] { 0.5f }));
        // An element is a copy too: changing it does not change the array.
        lists[0][0] = 9;
        Check("convert.element_is_a_copy", lists[0][0] == 1);

        Check("convert.typed_parameters", _helper.Call("typed_parameters", new byte[] { 1, 2 }, new[] { "a", "b" }, new[] { new Vector3(1f, 2f, 3f) }).AsString()
            == "2 a,b " + _helper.Call("text", new Vector3(1f, 2f, 3f)).AsString());
    }

    // ---- Methods of the engine ----

    private void EngineMethods()
    {
        byte[] raw = { 1, 2, 3 };
        Check("engine.bytes_argument", Marshalls.RawToBase64(raw) == "AQID");
        Check("engine.bytes_result", Same(Marshalls.Base64ToRaw("AQID"), raw));
        Check("engine.global_functions", GD.BytesToVar(GD.VarToBytes(42)).AsInt32() == 42 && GD.VarToBytes("text").Length > 4);

        byte[] pixels = { 255, 0, 0, 255, 0, 0, 255, 128 };
        Image image = Image.CreateFromData(2, 1, false, Image.Format.Rgba8, pixels);
        Check("engine.image_from_bytes", image.GetWidth() == 2 && image.GetPixel(0, 0) == new Color(1f, 0f, 0f, 1f) && Same(image.GetData(), pixels));

        var gradient = new Gradient();
        gradient.Colors = new[] { Colors.Black, Colors.Red, Colors.White };
        gradient.Offsets = new[] { 0f, 0.25f, 1f };
        Check("engine.properties", gradient.Colors.Length == 3 && gradient.Colors[1] == Colors.Red && Same(gradient.Offsets, new[] { 0f, 0.25f, 1f }) && gradient.GetPointCount() == 3);
        // Reading a property gives a copy: writing to it changes nothing.
        gradient.Colors[1] = Colors.Blue;
        Check("engine.property_is_a_copy", gradient.Colors[1] == Colors.Red);

        Vector2[] square = { new Vector2(0f, 0f), new Vector2(2f, 0f), new Vector2(2f, 2f), new Vector2(0f, 2f) };
        Check("engine.vectors_to_ints", Geometry2D.TriangulatePolygon(square).Length == 6);
        Vector2[] hull = Geometry2D.ConvexHull(new[] { new Vector2(0f, 0f), new Vector2(2f, 0f), new Vector2(1f, 0.5f), new Vector2(2f, 2f), new Vector2(0f, 2f) });
        Check("engine.vectors_to_vectors", hull.Length == 5 && hull[0] == hull[4]);
        Vector2[] shifted = { new Vector2(1f, 1f), new Vector2(3f, 1f), new Vector2(3f, 3f), new Vector2(1f, 3f) };
        Godot.Collections.Array<Vector2[]> clipped = Geometry2D.ClipPolygons(square, shifted);
        Check("engine.array_of_packed_result", clipped.Count == 1 && clipped[0].Length == 6);

        string[] classes = ClassDB.GetClassList();
        Check("engine.strings_result", classes.Length > 500 && System.Array.IndexOf(classes, "Node") >= 0 && System.Array.IndexOf(classes, "PackedTest") >= 0);

        var expression = new Expression();
        Check("engine.strings_argument", expression.Parse("a * b + 1", new[] { "a", "b" }) == Error.Ok
            && expression.Execute(new Array(new Variant[] { 3, 4 })).AsInt32() == 13);
        var constant = new Expression();
        Check("engine.optional_strings_argument", constant.Parse("2 + 3") == Error.Ok && constant.Execute().AsInt32() == 5);

        var star = new AStar3D();
        star.AddPoint(1, Vector3.Zero);
        star.AddPoint(5, Vector3.Up);
        star.AddPoint(3, Vector3.Right);
        star.ConnectPoints(1, 5);
        star.ConnectPoints(5, 3);
        long[] ids = star.GetPointIds();
        System.Array.Sort(ids);
        Check("engine.longs_result", Same(ids, new long[] { 1, 3, 5 }) && Same(star.GetIdPath(1, 3), new long[] { 1, 5, 3 }));
        Check("engine.vectors3_result", Same(star.GetPointPath(1, 3), new[] { Vector3.Zero, Vector3.Up, Vector3.Right }));

        var shape = new ConvexPolygonShape3D();
        Vector3[] corners = { Vector3.Zero, Vector3.Up, Vector3.Right, Vector3.Back };
        shape.Points = corners;
        Check("engine.vectors3_property", Same(shape.Points, corners));
    }

    private void Exported()
    {
        string seen = _helper.Call("use_exported", this).AsString();
        Check("exported.set_by_gdscript", Same(Numbers, new[] { 1, 2, 3 }) && Same(Names, new[] { "a", "b" }) && Same(Points, new[] { new Vector2(1f, 2f) }));
        Check("exported.read_by_gdscript", seen == _helper.Call("text", Numbers).AsString() + _helper.Call("text", Names).AsString() + _helper.Call("text", Points).AsString());
    }
}
