using Godot;

/// <summary>
/// <see cref="Variant"/>: every type in both directions, conversions, equality,
/// text, and the methods of Godot that take or return one (Call, Get, Set, ...).
/// The other side is a node with a GDScript, tests/variant/variant_helper.gd.
/// </summary>
public partial class VariantTest : TestCase
{
    private Node _helper = null!;
    private int _frame;

    protected override string Area => "variant";

    protected override bool FinishesInReady => false;

    protected override void Run()
    {
        _helper = GetNode("Helper");

        Check("default_is_nil", default(Variant).VariantType == Variant.Type.Nil && default(Variant).Obj == null);
        Check("type_numbers", (long)Variant.Type.Int == 2 && (long)Variant.Type.Object == 24 && (long)Variant.Type.Color == 20);

        // Each type: C# to Godot, Godot to C#, and there and back.
        Sample("nil", default, Variant.Type.Nil);
        Sample("bool", true, Variant.Type.Bool);
        Sample("int", -1234567890123L, Variant.Type.Int);
        Sample("float", 0.1, Variant.Type.Float);
        Sample("string", "héllo wörld", Variant.Type.String);
        Sample("empty_string", "", Variant.Type.String);
        Sample("vector2", new Vector2(1.5f, -2f), Variant.Type.Vector2);
        Sample("vector2i", new Vector2I(3, -4), Variant.Type.Vector2I);
        Rect2 rect2 = default;
        rect2.Position = new Vector2(1f, 2f);
        rect2.Size = new Vector2(3f, 4f);
        Sample("rect2", rect2, Variant.Type.Rect2);
        Rect2I rect2I = default;
        rect2I.Position = new Vector2I(1, 2);
        rect2I.Size = new Vector2I(3, 4);
        Sample("rect2i", rect2I, Variant.Type.Rect2I);
        Sample("vector3", new Vector3(1.5f, -2f, 0.25f), Variant.Type.Vector3);
        Sample("vector3i", new Vector3I(1, -2, 3), Variant.Type.Vector3I);
        Transform2D transform2D = default;
        transform2D.X = new Vector2(1f, 2f);
        transform2D.Y = new Vector2(3f, 4f);
        transform2D.Origin = new Vector2(5f, 6f);
        Sample("transform2d", transform2D, Variant.Type.Transform2D);
        Sample("vector4", new Vector4(1f, 2f, 3f, 4f), Variant.Type.Vector4);
        Sample("vector4i", new Vector4I(1, 2, 3, 4), Variant.Type.Vector4I);
        Plane plane = default;
        plane.Normal = new Vector3(0f, 1f, 0f);
        plane.D = 5f;
        Sample("plane", plane, Variant.Type.Plane);
        Sample("quaternion", new Quaternion(0.5f, 0.5f, 0.5f, 0.5f), Variant.Type.Quaternion);
        Aabb aabb = default;
        aabb.Position = new Vector3(1f, 2f, 3f);
        aabb.Size = new Vector3(4f, 5f, 6f);
        Sample("aabb", aabb, Variant.Type.Aabb);
        // GDScript gives the three columns; a Basis is stored as rows.
        Basis basis = default;
        basis.Row0 = new Vector3(1f, 4f, 7f);
        basis.Row1 = new Vector3(2f, 5f, 8f);
        basis.Row2 = new Vector3(3f, 6f, 9f);
        Sample("basis", basis, Variant.Type.Basis);
        Transform3D transform3D = default;
        transform3D.Basis = basis;
        transform3D.Origin = new Vector3(10f, 11f, 12f);
        Sample("transform3d", transform3D, Variant.Type.Transform3D);
        Projection projection = default;
        projection.X = new Vector4(1f, 2f, 3f, 4f);
        projection.Y = new Vector4(5f, 6f, 7f, 8f);
        projection.Z = new Vector4(9f, 10f, 11f, 12f);
        projection.W = new Vector4(13f, 14f, 15f, 16f);
        Sample("projection", projection, Variant.Type.Projection);
        Sample("color", new Color(0.25f, 0.5f, 0.75f, 1f), Variant.Type.Color);
        Sample("string_name", new StringName("a name"), Variant.Type.StringName);
        Sample("node_path", new NodePath("A/B:c"), Variant.Type.NodePath);
        Sample("object", _helper, Variant.Type.Object);

        // A Rid cannot be made in C#: it comes from Godot and goes back.
        Variant rid = _helper.Call("sample", "rid");
        Check("rid.from_godot", rid.VariantType == Variant.Type.Rid && rid.AsRid().Id == 42 && rid.AsRid().IsValid);
        Check("rid.to_godot", _helper.Call("same_as_sample", "rid", rid.AsRid()).AsBool());

        // Types without a C# type yet are carried as Godot's own value.
        Carried("array", Variant.Type.Array, "[1, \"two\", 3.0]");
        Carried("dictionary", Variant.Type.Dictionary, "{ \"a\": 1 }");
        Carried("callable", Variant.Type.Callable, null);
        Carried("packed_int32_array", Variant.Type.PackedInt32Array, "[1, 2, 3]");

        // The same object comes back as the same C# object.
        Check("object.same_wrapper", ReferenceEquals(_helper.Call("echo", _helper).AsGodotObject(), _helper));
        Check("object.as_class", _helper.Call("echo", this).As<VariantTest>() == this && _helper.Call("echo", this).As<Node3D>() == null);
        Check("object.null_is_nil", ((Variant)(GodotObject?)null).VariantType == Variant.Type.Nil && _helper.Call("type_of", (GodotObject?)null).AsInt32() == 0);
        Check("string.null_is_nil", ((Variant)(string?)null).VariantType == Variant.Type.Nil);

        // Conversions to another type than the one held.
        Variant five = 5;
        Variant half = 2.5;
        Check("convert.int_to_float", five.AsDouble() == 5.0 && five.AsSingle() == 5f);
        Check("convert.float_to_int", half.AsInt32() == 2 && half.AsInt64() == 2);
        Check("convert.to_bool", five.AsBool() && half.AsBool() && !((Variant)0).AsBool() && !default(Variant).AsBool());
        Check("convert.bool_to_int", ((Variant)true).AsInt32() == 1);
        Check("convert.small_integers", ((Variant)300).AsByte() == 44 && ((Variant)(-1)).AsUInt32() == uint.MaxValue && ((Variant)ulong.MaxValue).AsUInt64() == ulong.MaxValue);
        Check("convert.nil_to_defaults", default(Variant).AsInt32() == 0 && default(Variant).AsString() == "" && default(Variant).AsVector3() == new Vector3(0f, 0f, 0f) && default(Variant).AsGodotObject() == null && default(Variant).AsStringName() is null);
        Check("convert.string_to_int_by_godot", ((Variant)"42").AsInt32() == 42);
        Check("convert.vector3i_to_vector3_by_godot", ((Variant)new Vector3I(1, 2, 3)).AsVector3() == new Vector3(1f, 2f, 3f));
        Check("convert.string_to_names", ((Variant)"abc").AsStringName() == new StringName("abc") && ((Variant)"A/B").AsNodePath()!.ToString() == "A/B");
        Check("convert.names_to_string", ((Variant)new StringName("abc")).AsString() == "abc" && ((Variant)new NodePath("A/B")).AsString() == "A/B");
        Check("convert.explicit_operators", (int)five == 5 && (double)half == 2.5 && (string)(Variant)"x" == "x" && (Vector2)(Variant)new Vector2(1f, 2f) == new Vector2(1f, 2f) && (bool)(Variant)true);
        Check("convert.as_generic", five.As<int>() == 5 && five.As<long>() == 5L && half.As<float>() == 2.5f && ((Variant)"x").As<string>() == "x" && ((Variant)new Vector3(1f, 2f, 3f)).As<Vector3>() == new Vector3(1f, 2f, 3f) && five.As<Variant>() == five);
        Check("convert.obj", five.Obj is long && (long)five.Obj! == 5 && half.Obj is double && ((Variant)"x").Obj is string && ((Variant)new Vector3(1f, 2f, 3f)).Obj is Vector3 && ((Variant)_helper).Obj == _helper && ((Variant)basis).Obj is Basis);

        // Text is what Godot's str() gives.
        Check("text.same_as_godot_int", five.ToString() == _helper.Call("text_of", five).AsString() && five.ToString() == "5");
        Check("text.same_as_godot_float", half.ToString() == _helper.Call("text_of", half).AsString() && ((Variant)1.0).ToString() == _helper.Call("text_of", 1.0).AsString());
        Check("text.same_as_godot_vector3", ((Variant)new Vector3(1.5f, -2f, 0.25f)).ToString() == _helper.Call("text_of", new Vector3(1.5f, -2f, 0.25f)).AsString());
        Check("text.same_as_godot_transform3d", ((Variant)transform3D).ToString() == _helper.Call("text_of", transform3D).AsString());
        Check("text.bool_and_nil", ((Variant)true).ToString() == "true" && default(Variant).ToString() == "<null>");
        Check("text.string_is_itself", ((Variant)"héllo").ToString() == "héllo" && ((Variant)"héllo").AsString() == "héllo");

        // Equality: the same type and the same value.
        Check("equal.same_values", (Variant)5 == (Variant)5 && (Variant)"a" == (Variant)"a" && (Variant)new Vector3(1f, 2f, 3f) == (Variant)new Vector3(1f, 2f, 3f) && default(Variant) == default(Variant) && (Variant)basis == (Variant)basis);
        Check("equal.different_values", (Variant)5 != (Variant)6 && (Variant)"a" != (Variant)"b" && (Variant)new Vector3(1f, 2f, 3f) != (Variant)new Vector3(1f, 2f, 4f));
        Check("equal.different_types", (Variant)5 != (Variant)5.0 && (Variant)"5" != (Variant)5 && (Variant)0 != default(Variant) && (Variant)new Vector2I(1, 2) != (Variant)new Vector2(1f, 2f));
        Check("equal.objects_and_names", (Variant)_helper == (Variant)_helper && (Variant)_helper != (Variant)this && (Variant)new StringName("n") == (Variant)new StringName("n"));
        Check("equal.hash_codes", ((Variant)5).GetHashCode() == ((Variant)5).GetHashCode() && ((Variant)"a").GetHashCode() == ((Variant)"a").GetHashCode() && ((Variant)transform3D).GetHashCode() == ((Variant)transform3D).GetHashCode());
        Check("equal.boxed", ((object)(Variant)5).Equals((Variant)5) && !((object)(Variant)5).Equals(5));

        // Methods of Godot with Variant arguments and results.
        Check("call.with_two_arguments", _helper.Call("sum", 2, 3).AsInt32() == 5 && _helper.Call("sum", 1.5, 2).AsDouble() == 3.5 && _helper.Call("sum", "a", "b").AsString() == "ab");
        Check("call.without_arguments_and_result", _helper.Call("set_stored", 11).VariantType == Variant.Type.Nil && _helper.Get("stored").AsInt32() == 11);
        Check("call.with_twenty_arguments", _helper.Call("count_arguments", 0, 1, 2, 3, 4, 5, 6, 7, 8, 9, 10, 11, 12, 13, 14, 15, 16, 17, 18, 19).AsInt32() == 190);
        Check("call.engine_method", _helper.Call("get_child_count").AsInt32() == 0 && _helper.Call("is_in_group", "none").VariantType == Variant.Type.Bool);
        _helper.Set("stored", new Vector3(1f, 2f, 3f));
        Check("set_and_get", _helper.Get("stored").AsVector3() == new Vector3(1f, 2f, 3f) && _helper.Get("stored").VariantType == Variant.Type.Vector3);
        Check("get_unknown_is_nil", _helper.Get("no_such_property").VariantType == Variant.Type.Nil);
        _helper.Set("name", "Renamed");
        Check("set_engine_property", (string)_helper.Name == "Renamed" && _helper.Get("name").AsString() == "Renamed");
        _helper.Set("name", "Helper");
        _helper.SetMeta("answer", 42);
        _helper.SetMeta("where", new Vector2(3f, 4f));
        Check("meta", _helper.HasMeta("answer") && _helper.GetMeta("answer").AsInt32() == 42 && _helper.GetMeta("where").AsVector2() == new Vector2(3f, 4f));
        Check("meta_default_argument", _helper.GetMeta("missing", "fallback").AsString() == "fallback");
        Check("set_indexed", SetIndexedWorks());
        Check("has_method_of_script", _helper.HasMethod("sum") && _helper.GetScript().VariantType == Variant.Type.Object);

        // Deferred: nothing happens before the frame ends.
        _helper.Set("stored", 0);
        _helper.CallDeferred("set_stored", 7);
        _helper.SetDeferred("name", "Deferred");
        Check("deferred.not_yet", _helper.Get("stored").AsInt32() == 0 && (string)_helper.Name == "Helper");
    }

    public override void _Process(double delta)
    {
        if (Finished)
        {
            return;
        }
        _frame++;
        if (_frame == 2)
        {
            Guard(() => Check("deferred.done", _helper.Get("stored").AsInt32() == 7 && (string)_helper.Name == "Deferred"));
            Finish();
        }
    }

    private void Sample(string name, Variant value, Variant.Type type)
    {
        Check(name + ".type", value.VariantType == type);
        Check(name + ".to_godot", _helper.Call("same_as_sample", name, value).AsBool());
        Variant sample = _helper.Call("sample", name);
        Check(name + ".from_godot", sample.VariantType == type && sample == value);
        Variant echo = _helper.Call("echo", value);
        Check(name + ".there_and_back", echo.VariantType == type && echo == value && echo.GetHashCode() == value.GetHashCode());
    }

    private void Carried(string name, Variant.Type type, string? text)
    {
        Variant sample = _helper.Call("sample", name);
        Check(name + ".from_godot", sample.VariantType == type);
        Check(name + ".to_godot", _helper.Call("same_as_sample", name, sample).AsBool());
        Check(name + ".equal_to_a_copy", sample == _helper.Call("echo", sample) && sample.GetHashCode() == _helper.Call("echo", sample).GetHashCode());
        if (text != null)
        {
            Check(name + ".text", sample.ToString() == text, sample.ToString());
        }
    }

    private bool SetIndexedWorks()
    {
        _helper.Set("stored", new Vector3(1f, 2f, 3f));
        _helper.SetIndexed("stored:y", 20.0);
        return _helper.Get("stored").AsVector3() == new Vector3(1f, 20f, 3f) && _helper.GetIndexed("stored:z").AsDouble() == 3.0;
    }
}
