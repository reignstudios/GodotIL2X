using System;
using System.Collections.Generic;
using System.Runtime.CompilerServices;
using Godot;
using Array = Godot.Collections.Array;
using Dictionary = Godot.Collections.Dictionary;

/// <summary>
/// Godot's Array and Dictionary, and the typed forms Array&lt;T&gt; and
/// Dictionary&lt;TKey, TValue&gt;: the C# collection interfaces, that a C# object is a
/// reference to Godot's collection and not a copy, who owns what, typed arrays in
/// both directions, and methods of the engine that take or return them.
/// The other side is a node with a GDScript, tests/collections/collections_helper.gd.
/// </summary>
public partial class CollectionsTest : TestCase
{
    // Collections dropped without Dispose: the collector finds them, and the main thread gives them back.
    private const int DroppedCount = 60;
    // A collector that reads the stack conservatively may keep the last few alive.
    private const int Slack = 3;

    private Node _helper = null!;
    private RefCounted _counted = null!;
    private int _countedBefore;
    private int _frame;

    protected override string Area => "collections";

    protected override bool FinishesInReady => false;

    /// <summary>Set and read by GDScript.</summary>
    [Export]
    public Array Items { get; set; } = new Array();

    [Export]
    public Dictionary Table { get; set; } = new Dictionary();

    protected override void Run()
    {
        _helper = GetNode("Helper");
        Guard(ArrayAsList);
        Guard(ArrayOfGodot);
        Guard(ArrayIsAReference);
        Guard(ArrayOwnership);
        Guard(TypedArrays);
        Guard(DictionaryAsDictionary);
        Guard(DictionaryOfGodot);
        Guard(TypedDictionaries);
        Guard(Nested);
        Guard(EngineMethods);
        Guard(Exported);

        // For the frames that follow.
        _counted = new RefCounted();
        _countedBefore = _counted.GetReferenceCount();
        Guard(MakeAndDrop);
        Check("collector.dropped_hold_references", _counted.GetReferenceCount() == _countedBefore + DroppedCount * 2);
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private void MakeAndDrop()
    {
        for (int i = 0; i < DroppedCount; i++)
        {
            var array = new Array(new Variant[] { _counted });
            var dictionary = new Godot.Collections.Dictionary<long, RefCounted> { { i, _counted } };
            // Used once, then nobody holds the C# objects.
            if (array.Count != 1 || dictionary.Count != 1)
            {
                throw new InvalidOperationException("A collection lost its element.");
            }
        }
    }

    public override void _Process(double delta)
    {
        if (Finished)
        {
            return;
        }
        _frame++;
        if (_frame < 60)
        {
            GC.Collect();
            GC.WaitForPendingFinalizers();
            return;
        }
        int left = _counted.GetReferenceCount() - _countedBefore;
        Check("collector.dropped_are_released", left >= 0 && left <= Slack, left.ToString() + " of " + (DroppedCount * 2).ToString() + " still held");
        Finish();
    }

    private string Text(Variant value) => _helper.Call("text", value).AsString();

    // ---- Array ----

    private void ArrayAsList()
    {
        var array = new Array();
        Check("array.new_is_empty", array.Count == 0 && !array.IsReadOnly && !array.IsTyped);

        array.Add(1);
        array.Add("two");
        array.Add(3.5);
        Check("array.add", array.Count == 3 && array[0].AsInt32() == 1 && array[1].AsString() == "two" && array[2].AsDouble() == 3.5);
        Check("array.element_types", array[0].VariantType == Variant.Type.Int && array[1].VariantType == Variant.Type.String && array[2].VariantType == Variant.Type.Float);

        array[1] = new Vector2(1f, 2f);
        Check("array.set", array[1].AsVector2() == new Vector2(1f, 2f));

        Check("array.contains", array.Contains(3.5) && !array.Contains("two"));
        Check("array.index_of", array.IndexOf(3.5) == 2 && array.IndexOf("missing") == -1);
        // Whether the number 1.0 finds the element 1 is Godot's to say: C# gives what GDScript gives.
        Check("array.index_of_as_gdscript", array.IndexOf(1.0) == _helper.Call("index_of", array, 1.0).AsInt32()
            && array.IndexOf(1) == _helper.Call("index_of", array, 1).AsInt32());

        array.Insert(0, "first");
        Check("array.insert", array.Count == 4 && array[0].AsString() == "first" && array[1].AsInt32() == 1);
        Check("array.remove", array.Remove("first") && !array.Remove("first") && array.Count == 3);
        array.RemoveAt(0);
        Check("array.remove_at", array.Count == 2 && array[0].VariantType == Variant.Type.Vector2);

        Check("array.index_out_of_range", Throws<ArgumentOutOfRangeException>(() => { Variant unused = array[2]; })
            && Throws<ArgumentOutOfRangeException>(() => { Variant unused = array[-1]; })
            && Throws<ArgumentOutOfRangeException>(() => array[2] = 1)
            && Throws<ArgumentOutOfRangeException>(() => array.RemoveAt(5))
            && Throws<ArgumentOutOfRangeException>(() => array.Insert(3, 1)));

        array.Clear();
        Check("array.clear", array.Count == 0);

        var numbers = new Array(new Variant[] { 3, 1, 2 });
        Check("array.from_csharp_array", numbers.Count == 3 && numbers[0].AsInt32() == 3);

        long sum = 0;
        int steps = 0;
        foreach (Variant number in numbers)
        {
            sum += number.AsInt64();
            steps++;
        }
        Check("array.foreach", sum == 6 && steps == 3);

        var copied = new Variant[5];
        numbers.CopyTo(copied, 1);
        Check("array.copy_to", copied[0].VariantType == Variant.Type.Nil && copied[1].AsInt32() == 3 && copied[3].AsInt32() == 2);

        // The interfaces of C#.
        IList<Variant> list = numbers;
        ICollection<Variant> collection = numbers;
        IReadOnlyList<Variant> readOnly = numbers;
        list.Add(9);
        Check("array.interfaces", collection.Count == 4 && readOnly[3].AsInt32() == 9 && list.IndexOf(9) == 3);
        var fromList = new List<Variant>(numbers);
        Check("array.to_list", fromList.Count == 4 && fromList[2].AsInt32() == 2);
        var fromEnumerable = new Array(fromList);
        Check("array.from_enumerable", fromEnumerable.Count == 4 && fromEnumerable.RecursiveEqual(numbers));
    }

    private void ArrayOfGodot()
    {
        var numbers = new Array(new Variant[] { 3, 1, 2 });
        numbers.Sort();
        Check("array.sort", numbers[0].AsInt32() == 1 && numbers[1].AsInt32() == 2 && numbers[2].AsInt32() == 3);
        Check("array.binary_search", numbers.BinarySearch(2) == 1);
        numbers.Reverse();
        Check("array.reverse", numbers[0].AsInt32() == 3 && numbers[2].AsInt32() == 1);
        Check("array.max_min", numbers.Max().AsInt32() == 3 && numbers.Min().AsInt32() == 1);
        Check("array.max_of_empty", new Array().Max().VariantType == Variant.Type.Nil);
        Check("array.pick_random", numbers.Contains(numbers.PickRandom()));
        numbers.Shuffle();
        Check("array.shuffle", numbers.Count == 3 && numbers.Contains(1) && numbers.Contains(2) && numbers.Contains(3));

        var letters = new Array(new Variant[] { "a", "b", "c", "d", "e" });
        Array slice = letters.Slice(1, 2);
        Check("array.slice", slice.Count == 2 && slice[0].AsString() == "b" && slice[1].AsString() == "c");
        Check("array.slice_to_end", letters.Slice(3).Count == 2);
        Array stepped = letters.GetSliceRange(0, 5, 2);
        Check("array.slice_range", stepped.Count == 3 && stepped[1].AsString() == "c" && stepped[2].AsString() == "e");
        Check("array.last_index_of", new Array(new Variant[] { 1, 2, 1 }).LastIndexOf(1) == 2);

        Check("array.resize", letters.Resize(2) == Error.Ok && letters.Count == 2 && letters.Resize(4) == Error.Ok && letters[3].VariantType == Variant.Type.Nil);
        letters.Fill("x");
        Check("array.fill", letters[0].AsString() == "x" && letters[3].AsString() == "x");

        var left = new Array(new Variant[] { 1, 2 });
        var right = new Array(new Variant[] { 3 });
        Array both = left + right;
        Check("array.plus", both.Count == 3 && both[2].AsInt32() == 3 && left.Count == 2 && right.Count == 1);
        left.AddRange(right);
        Check("array.add_range", left.Count == 3 && left.RecursiveEqual(both));
        left.AddRange(new List<Variant> { 4, 5 });
        Check("array.add_range_enumerable", left.Count == 5 && left[4].AsInt32() == 5);

        Array duplicate = both.Duplicate();
        duplicate.Add(4);
        Check("array.duplicate", both.Count == 3 && duplicate.Count == 4 && !duplicate.IsSameInstance(both) && !duplicate.RecursiveEqual(both));

        var inner = new Array(new Variant[] { 1 });
        var outer = new Array(new Variant[] { inner });
        Array shallow = outer.Duplicate();
        Array deep = outer.Duplicate(true);
        inner.Add(2);
        Check("array.duplicate_shallow_shares_elements", shallow[0].AsGodotArray()!.Count == 2);
        Check("array.duplicate_deep_copies_elements", deep[0].AsGodotArray()!.Count == 1);

        var locked = new Array(new Variant[] { 1 });
        locked.MakeReadOnly();
        Check("array.read_only", locked.IsReadOnly && locked[0].AsInt32() == 1);

        Array made = _helper.Call("make_array").AsGodotArray()!;
        Check("array.from_gdscript", made.Count == 5 && made[0].AsInt32() == 1 && made[1].AsString() == "two" && made[2].AsDouble() == 3.5
            && made[3].AsVector2() == new Vector2(1f, 2f) && made[4].VariantType == Variant.Type.Nil);
        Check("array.to_string", made.ToString() == Text(made) && made.ToString().Length > 10);
        Check("array.to_gdscript", _helper.Call("kind", made).AsInt32() == (int)Variant.Type.Array
            && Text(new Array(new Variant[] { 1, "two" })) == Text(_helper.Call("make_array").AsGodotArray()!.Slice(0, 2)));
    }

    private void ArrayIsAReference()
    {
        var array = new Array(new Variant[] { 1 });
        Variant variant = array;
        Check("array.variant_holds_the_array", variant.VariantType == Variant.Type.Array && ReferenceEquals(variant.AsGodotArray(), array) && ReferenceEquals(variant.Obj, array));
        Check("array.variant_as", ReferenceEquals(variant.As<Array>(), array) && ReferenceEquals((Array?)variant, array));
        Check("array.variant_nil_is_null", default(Variant).AsGodotArray() == null);

        // Godot keeps the same array, and a change on either side is seen on the other.
        _helper.Call("keep", array);
        Check("array.gdscript_has_the_same", _helper.Call("is_kept", array).AsBool());
        _helper.Call("change_kept");
        Check("array.change_in_gdscript_is_seen", array.Count == 2 && array[1].AsString() == "from GDScript");
        array.Add(3);
        Array back = _helper.Get("kept").AsGodotArray()!;
        Check("array.change_in_csharp_is_seen", back.Count == 3 && back.IsSameInstance(array) && back[2].AsInt32() == 3);
        // Another C# object, the same array of Godot.
        back.Add(4);
        Check("array.two_objects_one_array", array.Count == 4);
        _helper.Call("keep", default(Variant));

        // An array inside an array is a reference too.
        var inner = new Array();
        var outer = new Array(new Variant[] { inner });
        outer[0].AsGodotArray()!.Add("x");
        Check("array.element_is_a_reference", inner.Count == 1);

        Check("array.equal_by_value", ((Variant)new Array(new Variant[] { 1, "a" })).Equals((Variant)new Array(new Variant[] { 1, "a" }))
            && !((Variant)new Array(new Variant[] { 1 })).Equals((Variant)new Array(new Variant[] { 2 })));
    }

    private void ArrayOwnership()
    {
        // An array holds a reference to a reference counted object, and gives it back with Dispose.
        var counted = new RefCounted();
        int before = counted.GetReferenceCount();
        var holder = new Array(new Variant[] { counted });
        int inside = counted.GetReferenceCount();
        holder.Dispose();
        Check("array.dispose_releases_elements", inside == before + 1 && counted.GetReferenceCount() == before);
        Check("array.use_after_dispose_throws", Throws<ObjectDisposedException>(() => holder.Add(1)) && Throws<ObjectDisposedException>(() => { int unused = holder.Count; }));
        holder.Dispose();
        Pass("array.dispose_twice");

        // Godot's array lives as long as one side holds it.
        var shared = new Array(new Variant[] { counted });
        _helper.Call("keep", shared);
        shared.Dispose();
        Array again = _helper.Get("kept").AsGodotArray()!;
        Check("array.lives_while_gdscript_holds_it", again.Count == 1 && counted.GetReferenceCount() == before + 1);
        _helper.Call("keep", default(Variant));
        again.Dispose();
        Check("array.released_when_nobody_holds_it", counted.GetReferenceCount() == before);

        // Many arrays, each given back at once.
        long total = 0;
        for (int i = 0; i < 2000; i++)
        {
            using var temporary = new Array(new Variant[] { i, counted });
            total += temporary[0].AsInt64();
        }
        Check("array.many_disposed", total == 1999000 && counted.GetReferenceCount() == before);
        counted.Dispose();
    }

    private void TypedArrays()
    {
        var numbers = new Godot.Collections.Array<long> { 3, 1, 2 };
        Check("typed_array.add", numbers.Count == 3 && numbers[0] == 3 && numbers[2] == 2);
        numbers[0] = 10;
        Check("typed_array.set", numbers[0] == 10 && numbers.Contains(10) && numbers.IndexOf(2) == 2);
        numbers.Sort();
        Check("typed_array.sort", numbers[0] == 1 && numbers[2] == 10 && numbers.Max() == 10 && numbers.Min() == 1);
        long sum = 0;
        foreach (long number in numbers)
        {
            sum += number;
        }
        Check("typed_array.foreach", sum == 13);
        IList<long> list = numbers;
        Check("typed_array.interfaces", list.Count == 3 && new List<long>(numbers)[1] == 2);

        Array untyped = (Array)numbers!;
        Check("typed_array.is_typed_in_godot", untyped.IsTyped && untyped.TypedBuiltin == Variant.Type.Int
            && _helper.Call("array_type", numbers).AsString() == "true/2/");
        Check("typed_array.same_array_as_untyped", untyped.Count == 3 && untyped[2].AsInt64() == 10);
        Check("typed_array.to_gdscript_typed_parameter", _helper.Call("sum", numbers).AsInt64() == 13);
        Check("typed_array.to_string", numbers.ToString() == Text(numbers));

        Check("typed_array.of_int_is_typed", ((Array)new Godot.Collections.Array<int>()!).TypedBuiltin == Variant.Type.Int);
        Check("typed_array.of_string", _helper.Call("array_type", new Godot.Collections.Array<string> { "a" }).AsString() == "true/4/");
        Check("typed_array.of_vector3", _helper.Call("array_type", new Godot.Collections.Array<Vector3> { Vector3.Up }).AsString() == "true/9/");
        Check("typed_array.of_variant_is_untyped", _helper.Call("array_type", new Godot.Collections.Array<Variant> { 1, "a" }).AsString() == "false/0/");
        Check("typed_array.of_node_class", _helper.Call("array_type", new Godot.Collections.Array<Node> { _helper }).AsString() == "true/24/Node");
        Check("typed_array.of_csharp_class", _helper.Call("array_type", new Godot.Collections.Array<CollectionsTest> { this }).AsString() == "true/24/CollectionsTest");
        Check("typed_array.of_enum", new Godot.Collections.Array<Error> { Error.Failed, Error.Ok }[0] == Error.Failed);
        Check("typed_array.of_string_name", new Godot.Collections.Array<StringName> { new StringName("n") }[0] == new StringName("n"));

        Godot.Collections.Array<long> fromGodot = _helper.Call("make_int_array").AsGodotArray<long>()!;
        Check("typed_array.from_gdscript", fromGodot.Count == 3 && fromGodot[0] == 3 && fromGodot[1] == 1 && ((Array)fromGodot!).IsTyped);
        Godot.Collections.Array<int> asInt = _helper.Call("make_int_array").As<Godot.Collections.Array<int>>();
        Check("typed_array.variant_as", asInt.Count == 3 && asInt[2] == 2);
        Godot.Collections.Array<Node> nodes = _helper.Call("make_node_array").AsGodotArray<Node>()!;
        Check("typed_array.of_nodes_from_gdscript", nodes.Count == 2 && nodes[0] == _helper && nodes[1] == this && ((Array)nodes!).TypedClassName == new StringName("Node"));

        // An untyped array seen through a typed view: the same array.
        var loose = new Array(new Variant[] { "a", "b" });
        var strings = new Godot.Collections.Array<string>(loose);
        strings.Add("c");
        Check("typed_array.view_of_untyped", loose.Count == 3 && strings[2] == "c" && !loose.IsTyped);

        Godot.Collections.Array<long> duplicate = numbers.Duplicate();
        duplicate.Add(4);
        Check("typed_array.duplicate", numbers.Count == 3 && duplicate.Count == 4);
        Check("typed_array.plus", (numbers + duplicate).Count == 7);
        Check("typed_array.from_collection", new Godot.Collections.Array<float>(new[] { 1.5f, 2.5f })[1] == 2.5f
            && new Godot.Collections.Array<string>(new List<string> { "x" })[0] == "x");
    }

    // ---- Dictionary ----

    private void DictionaryAsDictionary()
    {
        var dictionary = new Dictionary();
        Check("dictionary.new_is_empty", dictionary.Count == 0 && !dictionary.IsReadOnly && !dictionary.IsTyped);

        dictionary["a"] = 1;
        dictionary[2] = "two";
        dictionary.Add(new Vector2I(1, 2), 3.5);
        Check("dictionary.add", dictionary.Count == 3 && dictionary["a"].AsInt32() == 1 && dictionary[2].AsString() == "two" && dictionary[new Vector2I(1, 2)].AsDouble() == 3.5);
        dictionary["a"] = 10;
        Check("dictionary.replace", dictionary.Count == 3 && dictionary["a"].AsInt32() == 10);
        Check("dictionary.contains_key", dictionary.ContainsKey("a") && dictionary.ContainsKey(2) && !dictionary.ContainsKey("b"));
        // Unlike elements of an array, the keys 2 and 2.0 are different keys.
        Check("dictionary.int_and_float_keys_differ", !dictionary.ContainsKey(2.0));
        Check("dictionary.try_get_value", dictionary.TryGetValue("a", out Variant found) && found.AsInt32() == 10 && !dictionary.TryGetValue("b", out Variant missing) && missing.VariantType == Variant.Type.Nil);
        Check("dictionary.missing_key_throws", Throws<KeyNotFoundException>(() => { Variant unused = dictionary["b"]; }));
        Check("dictionary.add_twice_throws", Throws<ArgumentException>(() => dictionary.Add("a", 1)));
        Check("dictionary.nil_value_is_there", StoresNil());

        // The order is the order of adding.
        var keys = new List<string>();
        foreach (KeyValuePair<Variant, Variant> entry in dictionary)
        {
            keys.Add(entry.Key.VariantType.ToString());
        }
        Check("dictionary.foreach_in_order", keys.Count == 3 && keys[0] == "String" && keys[1] == "Int" && keys[2] == "Vector2I");
        Check("dictionary.keys_values", dictionary.Keys.Count == 3 && dictionary.Values.Count == 3 && dictionary.KeyArray()[0].AsString() == "a" && dictionary.ValueArray()[1].AsString() == "two");

        Check("dictionary.remove", dictionary.Remove(2) && !dictionary.Remove(2) && dictionary.Count == 2);

        IDictionary<Variant, Variant> asInterface = dictionary;
        IReadOnlyDictionary<Variant, Variant> readOnly = dictionary;
        asInterface.Add(new KeyValuePair<Variant, Variant>("z", 26));
        Check("dictionary.interfaces", readOnly.Count == 3 && readOnly["z"].AsInt32() == 26 && asInterface.Contains(new KeyValuePair<Variant, Variant>("z", 26))
            && !asInterface.Contains(new KeyValuePair<Variant, Variant>("z", 27)));
        var entries = new KeyValuePair<Variant, Variant>[4];
        dictionary.CopyTo(entries, 1);
        Check("dictionary.copy_to", entries[1].Key.AsString() == "a" && entries[3].Value.AsInt32() == 26);

        dictionary.Clear();
        Check("dictionary.clear", dictionary.Count == 0);
    }

    private static bool StoresNil()
    {
        var dictionary = new Dictionary();
        dictionary["nothing"] = default;
        return dictionary.ContainsKey("nothing") && dictionary.TryGetValue("nothing", out Variant value) && value.VariantType == Variant.Type.Nil && dictionary.Count == 1;
    }

    private void DictionaryOfGodot()
    {
        var first = new Dictionary { { "a", 1 }, { "b", 2 } };
        var second = new Dictionary { { "b", 20 }, { "c", 30 } };
        Dictionary duplicate = first.Duplicate();
        first.Merge(second);
        Check("dictionary.merge_keeps", first.Count == 3 && first["b"].AsInt32() == 2 && first["c"].AsInt32() == 30);
        first.Merge(second, true);
        Check("dictionary.merge_overwrites", first["b"].AsInt32() == 20);
        Check("dictionary.duplicate", duplicate.Count == 2 && duplicate["b"].AsInt32() == 2 && !duplicate.IsSameInstance(first));
        Check("dictionary.recursive_equal", duplicate.RecursiveEqual(new Dictionary { { "a", 1 }, { "b", 2 } }) && !duplicate.RecursiveEqual(first));

        var unsorted = new Dictionary { { 3, "c" }, { 1, "a" }, { 2, "b" } };
        unsorted.Sort();
        Check("dictionary.sort", unsorted.KeyArray()[0].AsInt32() == 1 && unsorted.KeyArray()[2].AsInt32() == 3);

        var locked = new Dictionary { { "a", 1 } };
        locked.MakeReadOnly();
        Check("dictionary.read_only", locked.IsReadOnly && locked["a"].AsInt32() == 1);

        Dictionary made = _helper.Call("make_dictionary").AsGodotDictionary()!;
        Check("dictionary.from_gdscript", made.Count == 3 && made["a"].AsInt32() == 1 && made[2].AsString() == "two" && made[new Vector2I(1, 2)].AsGodotArray()!.Count == 2);
        Check("dictionary.to_string", made.ToString() == Text(made) && made.ToString().Length > 10);
        Check("dictionary.to_gdscript", _helper.Call("kind", made).AsInt32() == (int)Variant.Type.Dictionary);

        // A reference, as an array is.
        var dictionary = new Dictionary { { "a", 1 } };
        Variant variant = dictionary;
        Check("dictionary.variant_holds_the_dictionary", variant.VariantType == Variant.Type.Dictionary && ReferenceEquals(variant.AsGodotDictionary(), dictionary)
            && ReferenceEquals(variant.As<Dictionary>(), dictionary) && default(Variant).AsGodotDictionary() == null);
        _helper.Call("keep", dictionary);
        Check("dictionary.gdscript_has_the_same", _helper.Call("is_kept", dictionary).AsBool());
        _helper.Call("change_kept");
        Check("dictionary.change_in_gdscript_is_seen", dictionary.Count == 2 && dictionary["from GDScript"].AsBool());
        Dictionary back = _helper.Get("kept").AsGodotDictionary()!;
        back["c"] = 3;
        Check("dictionary.two_objects_one_dictionary", dictionary.Count == 3 && back.IsSameInstance(dictionary));
        _helper.Call("keep", default(Variant));

        var counted = new RefCounted();
        int before = counted.GetReferenceCount();
        var holder = new Dictionary { { "key", counted } };
        int inside = counted.GetReferenceCount();
        holder.Dispose();
        Check("dictionary.dispose_releases_values", inside == before + 1 && counted.GetReferenceCount() == before);
        Check("dictionary.use_after_dispose_throws", Throws<ObjectDisposedException>(() => holder["a"] = 1));
        counted.Dispose();
    }

    private void TypedDictionaries()
    {
        var ages = new Godot.Collections.Dictionary<string, long> { { "ann", 30 }, { "bob", 25 } };
        Check("typed_dictionary.add", ages.Count == 2 && ages["ann"] == 30 && ages.ContainsKey("bob") && !ages.ContainsKey("eve"));
        ages["bob"] = 26;
        Check("typed_dictionary.set", ages["bob"] == 26 && ages.TryGetValue("bob", out long age) && age == 26 && !ages.TryGetValue("eve", out long none) && none == 0);
        long sum = 0;
        string names = "";
        foreach (KeyValuePair<string, long> entry in ages)
        {
            names += entry.Key;
            sum += entry.Value;
        }
        Check("typed_dictionary.foreach", names == "annbob" && sum == 56);
        Check("typed_dictionary.keys_values", new List<string>(ages.Keys)[1] == "bob" && new List<long>(ages.Values)[0] == 30);
        IDictionary<string, long> asInterface = ages;
        Check("typed_dictionary.interfaces", asInterface.Count == 2 && asInterface.Contains(new KeyValuePair<string, long>("ann", 30)));

        Dictionary untyped = (Dictionary)ages!;
        Check("typed_dictionary.is_typed_in_godot", untyped.IsTyped && untyped.TypedKeyBuiltin == Variant.Type.String && untyped.TypedValueBuiltin == Variant.Type.Int
            && _helper.Call("dictionary_type", ages).AsString() == "true/4/2");
        Check("typed_dictionary.to_gdscript_typed_parameter", _helper.Call("total", ages).AsInt64() == 56);
        Check("typed_dictionary.half_typed", _helper.Call("dictionary_type", new Godot.Collections.Dictionary<StringName, Variant>()).AsString() == "true/21/0");
        Check("typed_dictionary.of_variants_is_untyped", _helper.Call("dictionary_type", new Godot.Collections.Dictionary<Variant, Variant>()).AsString() == "false/0/0");

        Godot.Collections.Dictionary<string, long> fromGodot = _helper.Call("make_typed_dictionary").AsGodotDictionary<string, long>()!;
        Check("typed_dictionary.from_gdscript", fromGodot.Count == 2 && fromGodot["two"] == 2 && ((Dictionary)fromGodot!).IsTyped);
        Godot.Collections.Dictionary<string, int> asInt = _helper.Call("make_typed_dictionary").As<Godot.Collections.Dictionary<string, int>>();
        Check("typed_dictionary.variant_as", asInt["one"] == 1);

        Check("typed_dictionary.remove", ages.Remove("ann") && !ages.Remove("ann") && ages.Count == 1);
        var fromCSharp = new Godot.Collections.Dictionary<long, string>(new System.Collections.Generic.Dictionary<long, string> { { 1, "one" } });
        Check("typed_dictionary.from_csharp_dictionary", fromCSharp[1] == "one");
        Check("typed_dictionary.missing_key_throws", Throws<KeyNotFoundException>(() => { long unused = ages["nobody"]; }));
    }

    // ---- Collections in collections ----

    private void Nested()
    {
        Array made = _helper.Call("make_nested").AsGodotArray()!;
        Check("nested.from_gdscript", made.Count == 3 && made[0].AsGodotArray()!.Count == 2 && made[2].AsGodotDictionary()!["k"].AsGodotArray()![1].AsInt32() == 5);

        // A typed view whose elements are collections again.
        var lists = new Godot.Collections.Array<Array>(made.Slice(0, 2));
        Check("nested.array_of_arrays", lists.Count == 2 && lists[1].Count == 1 && lists[0][1].AsInt32() == 2);
        var typedLists = new Godot.Collections.Array<Godot.Collections.Array<long>>(made.Slice(0, 2));
        Check("nested.array_of_typed_arrays", typedLists[0][1] == 2 && typedLists[1][0] == 3);

        var table = new Godot.Collections.Dictionary<string, Godot.Collections.Array<long>>();
        table["odd"] = new Godot.Collections.Array<long> { 1, 3 };
        table["even"] = new Godot.Collections.Array<long> { 2 };
        table["odd"].Add(5);
        Check("nested.dictionary_of_typed_arrays", table["odd"].Count == 3 && table["odd"][2] == 5 && table["even"][0] == 2);
        Check("nested.is_typed_in_godot", _helper.Call("dictionary_type", table).AsString() == "true/4/28");

        var grid = new Godot.Collections.Array<Godot.Collections.Dictionary<string, long>>();
        grid.Add(new Godot.Collections.Dictionary<string, long> { { "x", 1 } });
        Check("nested.array_of_typed_dictionaries", grid[0]["x"] == 1 && _helper.Call("array_type", grid).AsString() == "true/27/");

        var built = new Dictionary { { "list", new Array(new Variant[] { 1, new Dictionary { { "deep", "value" } } }) } };
        Check("nested.to_gdscript", Text(built).Contains("deep") && Text(built) == built.ToString());
    }

    // ---- Methods of the engine ----

    private void EngineMethods()
    {
        // Results.
        Godot.Collections.Array<Node> children = GetChildren();
        Check("engine.array_of_objects_result", children.Count == 1 && children[0] == _helper);
        Dictionary version = Engine.GetVersionInfo();
        Check("engine.dictionary_result", version["major"].AsInt32() == 4 && version.ContainsKey("string"));
        Godot.Collections.Array<Dictionary> methods = _helper.GetMethodList();
        bool hasMakeArray = false;
        foreach (Dictionary method in methods)
        {
            if (method["name"].AsString() == "make_array")
            {
                hasMakeArray = true;
            }
        }
        Check("engine.array_of_dictionaries_result", hasMakeArray);

        // Arguments.
        Check("engine.array_argument", _helper.Callv("text", new Array(new Variant[] { 42 })).AsString() == "42");
        Check("engine.null_is_an_empty_array", _helper.Callv("no_arguments", null!).AsString() == "none");
        Dictionary date = Time.GetDatetimeDictFromUnixTime(86400);
        Check("engine.dictionary_argument", date["year"].AsInt32() == 1970 && date["day"].AsInt32() == 2 && Time.GetUnixTimeFromDatetimeDict(date) == 86400);
        // An optional array.
        _helper.AddUserSignal("made_in_csharp");
        Check("engine.optional_array_argument", _helper.HasUserSignal("made_in_csharp"));

        // Through a Variant and back.
        Variant parsed = Json.ParseString("{\"list\": [1, 2, {\"k\": \"v\"}], \"n\": 1.5}");
        Dictionary root = parsed.AsGodotDictionary()!;
        Check("engine.json_parse", root["list"].AsGodotArray()!.Count == 3 && root["list"].AsGodotArray()![2].AsGodotDictionary()!["k"].AsString() == "v" && root["n"].AsDouble() == 1.5);
        Check("engine.json_stringify", Json.Stringify(new Dictionary { { "a", new Array(new Variant[] { 1, 2 }) } }) == "{\"a\":[1,2]}");

        // A typed array of the engine's: the groups of a node.
        _helper.AddToGroup("collections_group");
        Godot.Collections.Array<StringName> groups = _helper.GetGroups();
        Check("engine.array_of_string_names_result", groups.Contains(new StringName("collections_group")));
        Godot.Collections.Array<Node> inGroup = GetTree().GetNodesInGroup("collections_group");
        Check("engine.nodes_in_group", inGroup.Count == 1 && inGroup[0] == _helper);
    }

    private void Exported()
    {
        string seen = _helper.Call("use_exported", this).AsString();
        Check("exported.set_and_read_by_gdscript", seen == Text(Items) + Text(Table));
        Check("exported.same_array", Items.Count == 3 && Items[2].AsInt32() == 3);
        Check("exported.same_dictionary", Table.Count == 2 && Table["n"].AsInt32() == 5);
    }

    private static bool Throws<T>(Action action) where T : Exception
    {
        try
        {
            action();
        }
        catch (T)
        {
            return true;
        }
        catch (Exception)
        {
            return false;
        }
        return false;
    }
}
