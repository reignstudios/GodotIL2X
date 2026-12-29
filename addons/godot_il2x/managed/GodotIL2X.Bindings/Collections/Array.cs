using System;
using System.Collections;
using System.Collections.Generic;
using Godot.NativeInterop;

namespace Godot.Collections;

/// <summary>
/// Godot's Array: a list of <see cref="Variant"/> values that lives inside Godot.
///
/// The C# object is a reference to the array, as in GDScript: assigning it, passing it to
/// a method or putting it into a <see cref="Variant"/> never copies the elements, and a
/// change made through one reference is seen through all. <see cref="Duplicate"/> copies.
/// The C# object holds one reference of Godot's array and gives it back in
/// <see cref="Dispose"/>, or after the collector found the object.
/// </summary>
public sealed unsafe class Array : IList<Variant>, IReadOnlyList<Variant>, ICollection, IDisposable
{
    private const int Type = Marshalling.TypeArray;

    private static BuiltinMethod s_size = new BuiltinMethod(Type, "size", BuiltinHash.Array_size);
    private static BuiltinMethod s_clear = new BuiltinMethod(Type, "clear", BuiltinHash.Array_clear);
    private static BuiltinMethod s_set = new BuiltinMethod(Type, "set", BuiltinHash.Array_set);
    private static BuiltinMethod s_append = new BuiltinMethod(Type, "append", BuiltinHash.Array_append);
    private static BuiltinMethod s_appendArray = new BuiltinMethod(Type, "append_array", BuiltinHash.Array_append_array);
    private static BuiltinMethod s_resize = new BuiltinMethod(Type, "resize", BuiltinHash.Array_resize);
    private static BuiltinMethod s_insert = new BuiltinMethod(Type, "insert", BuiltinHash.Array_insert);
    private static BuiltinMethod s_removeAt = new BuiltinMethod(Type, "remove_at", BuiltinHash.Array_remove_at);
    private static BuiltinMethod s_fill = new BuiltinMethod(Type, "fill", BuiltinHash.Array_fill);
    private static BuiltinMethod s_pickRandom = new BuiltinMethod(Type, "pick_random", BuiltinHash.Array_pick_random);
    private static BuiltinMethod s_find = new BuiltinMethod(Type, "find", BuiltinHash.Array_find);
    private static BuiltinMethod s_rfind = new BuiltinMethod(Type, "rfind", BuiltinHash.Array_rfind);
    private static BuiltinMethod s_has = new BuiltinMethod(Type, "has", BuiltinHash.Array_has);
    private static BuiltinMethod s_sort = new BuiltinMethod(Type, "sort", BuiltinHash.Array_sort);
    private static BuiltinMethod s_shuffle = new BuiltinMethod(Type, "shuffle", BuiltinHash.Array_shuffle);
    private static BuiltinMethod s_bsearch = new BuiltinMethod(Type, "bsearch", BuiltinHash.Array_bsearch);
    private static BuiltinMethod s_reverse = new BuiltinMethod(Type, "reverse", BuiltinHash.Array_reverse);
    private static BuiltinMethod s_duplicate = new BuiltinMethod(Type, "duplicate", BuiltinHash.Array_duplicate);
    private static BuiltinMethod s_slice = new BuiltinMethod(Type, "slice", BuiltinHash.Array_slice);
    private static BuiltinMethod s_max = new BuiltinMethod(Type, "max", BuiltinHash.Array_max);
    private static BuiltinMethod s_min = new BuiltinMethod(Type, "min", BuiltinHash.Array_min);
    private static BuiltinMethod s_isTyped = new BuiltinMethod(Type, "is_typed", BuiltinHash.Array_is_typed);
    private static BuiltinMethod s_isSameTyped = new BuiltinMethod(Type, "is_same_typed", BuiltinHash.Array_is_same_typed);
    private static BuiltinMethod s_getTypedBuiltin = new BuiltinMethod(Type, "get_typed_builtin", BuiltinHash.Array_get_typed_builtin);
    private static BuiltinMethod s_getTypedClassName = new BuiltinMethod(Type, "get_typed_class_name", BuiltinHash.Array_get_typed_class_name);
    private static BuiltinMethod s_makeReadOnly = new BuiltinMethod(Type, "make_read_only", BuiltinHash.Array_make_read_only);
    private static BuiltinMethod s_isReadOnly = new BuiltinMethod(Type, "is_read_only", BuiltinHash.Array_is_read_only);

    // Godot's Array is one pointer to the shared data. Zero after Dispose.
    private nint _native;

    /// <summary>A new, empty array.</summary>
    public Array()
    {
        _native = BuiltinHandles.Add(Type, Marshalling.NewBuiltin(Type));
    }

    /// <summary>A new array with the elements of a collection.</summary>
    public Array(IEnumerable<Variant> collection)
        : this()
    {
        if (collection == null)
        {
            throw new ArgumentNullException(nameof(collection));
        }
        foreach (Variant element in collection)
        {
            Add(element);
        }
    }

    /// <summary>A new array with the elements of a C# array.</summary>
    public Array(Variant[] array)
        : this()
    {
        if (array == null)
        {
            throw new ArgumentNullException(nameof(array));
        }
        Resize(array.Length);
        for (int i = 0; i < array.Length; i++)
        {
            this[i] = array[i];
        }
    }

    /// <summary>Takes over a value Godot returned, with the reference it came with.</summary>
    internal Array(nint native)
    {
        _native = BuiltinHandles.Add(Type, native);
    }

    /// <summary>The value to hand to Godot. Keep this object alive (GC.KeepAlive) until the call returned.</summary>
    internal nint NativeValue
    {
        get
        {
            nint native = _native;
            if (native == 0)
            {
                throw new ObjectDisposedException(nameof(Array));
            }
            return native;
        }
    }

    /// <summary>A C# object for the array at the given address, which stays as it is: the caller still owns it.</summary>
    internal static Array FromNativeBorrowed(void* source)
    {
        return new Array(Marshalling.CopyBuiltin(Type, source));
    }

    public void Dispose()
    {
        nint native = _native;
        _native = 0;
        GC.SuppressFinalize(this);
        if (native != 0)
        {
            if (ExtensionMain.IsMainThread)
            {
                BuiltinHandles.Release(Type, native);
            }
            else
            {
                ReleaseQueue.AddBuiltin(Type, native);
            }
        }
    }

    ~Array()
    {
        if (_native != 0)
        {
            ReleaseQueue.AddBuiltin(Type, _native);
        }
    }

    // ---- Elements ----

    /// <summary>The number of elements.</summary>
    public int Count
    {
        get
        {
            nint self = NativeValue;
            int count = (int)s_size.Int(&self);
            GC.KeepAlive(this);
            return count;
        }
    }

    public Variant this[int index]
    {
        get
        {
            nint self = NativeValue;
            CheckIndex(&self, index);
            Variant value = Variant.FromNative(Native.ArrayOperatorIndexConst(&self, index));
            GC.KeepAlive(this);
            return value;
        }
        set
        {
            nint self = NativeValue;
            CheckIndex(&self, index);
            long position = index;
            NativeVariant native;
            value.ToNative(&native);
            // Through Godot's method, which refuses a read-only array and a value of the wrong type.
            s_set.Call(&self, null, &position, &native);
            Native.VariantDestroy(&native);
            GC.KeepAlive(this);
        }
    }

    private static void CheckIndex(nint* self, int index)
    {
        if (index < 0 || index >= s_size.Int(self))
        {
            throw new ArgumentOutOfRangeException(nameof(index));
        }
    }

    /// <summary>Adds an element at the end.</summary>
    public void Add(Variant item)
    {
        nint self = NativeValue;
        NativeVariant native;
        item.ToNative(&native);
        s_append.Call(&self, null, &native);
        Native.VariantDestroy(&native);
        GC.KeepAlive(this);
    }

    /// <summary>Adds the elements of a collection at the end.</summary>
    public void AddRange(IEnumerable<Variant> collection)
    {
        if (collection == null)
        {
            throw new ArgumentNullException(nameof(collection));
        }
        if (collection is Array other)
        {
            nint self = NativeValue;
            nint theirs = other.NativeValue;
            s_appendArray.Call(&self, null, &theirs);
            GC.KeepAlive(other);
            GC.KeepAlive(this);
            return;
        }
        foreach (Variant element in collection)
        {
            Add(element);
        }
    }

    public void Clear()
    {
        nint self = NativeValue;
        s_clear.Call(&self, null);
        GC.KeepAlive(this);
    }

    public bool Contains(Variant item)
    {
        nint self = NativeValue;
        NativeVariant native;
        item.ToNative(&native);
        byte result = 0;
        s_has.Call(&self, &result, &native);
        Native.VariantDestroy(&native);
        GC.KeepAlive(this);
        return result != 0;
    }

    /// <summary>The position of the first element equal to <paramref name="item"/>, or -1.</summary>
    public int IndexOf(Variant item) => IndexOf(item, 0);

    /// <summary>As <see cref="IndexOf(Variant)"/>, starting the search at <paramref name="index"/>.</summary>
    public int IndexOf(Variant item, int index)
    {
        return Find(ref s_find, item, index);
    }

    /// <summary>The position of the last element equal to <paramref name="item"/>, or -1.</summary>
    public int LastIndexOf(Variant item) => LastIndexOf(item, -1);

    /// <summary>As <see cref="LastIndexOf(Variant)"/>, searching back from <paramref name="index"/> (-1 is the last element).</summary>
    public int LastIndexOf(Variant item, int index)
    {
        return Find(ref s_rfind, item, index);
    }

    private int Find(ref BuiltinMethod method, Variant item, int index)
    {
        nint self = NativeValue;
        NativeVariant native;
        item.ToNative(&native);
        long from = index;
        long result = -1;
        method.Call(&self, &result, &native, &from);
        Native.VariantDestroy(&native);
        GC.KeepAlive(this);
        return (int)result;
    }

    /// <summary>Puts an element at a position; the elements from there on move one up.</summary>
    public void Insert(int index, Variant item)
    {
        nint self = NativeValue;
        if (index < 0 || index > s_size.Int(&self))
        {
            throw new ArgumentOutOfRangeException(nameof(index));
        }
        long position = index;
        NativeVariant native;
        item.ToNative(&native);
        long error = 0;
        s_insert.Call(&self, &error, &position, &native);
        Native.VariantDestroy(&native);
        GC.KeepAlive(this);
    }

    /// <summary>Removes the first element equal to <paramref name="item"/>. False when there is none.</summary>
    public bool Remove(Variant item)
    {
        int index = IndexOf(item);
        if (index < 0)
        {
            return false;
        }
        RemoveAt(index);
        return true;
    }

    public void RemoveAt(int index)
    {
        nint self = NativeValue;
        CheckIndex(&self, index);
        long position = index;
        s_removeAt.Call(&self, null, &position);
        GC.KeepAlive(this);
    }

    /// <summary>Copies the elements into a C# array, starting there at <paramref name="arrayIndex"/>.</summary>
    public void CopyTo(Variant[] array, int arrayIndex)
    {
        if (array == null)
        {
            throw new ArgumentNullException(nameof(array));
        }
        int count = Count;
        if (arrayIndex < 0 || array.Length - arrayIndex < count)
        {
            throw new ArgumentException("The C# array has no room for the elements.");
        }
        for (int i = 0; i < count; i++)
        {
            array[arrayIndex + i] = this[i];
        }
    }

    void ICollection.CopyTo(System.Array array, int index)
    {
        if (array == null)
        {
            throw new ArgumentNullException(nameof(array));
        }
        int count = Count;
        if (index < 0 || array.Length - index < count)
        {
            throw new ArgumentException("The C# array has no room for the elements.");
        }
        for (int i = 0; i < count; i++)
        {
            array.SetValue(this[i], index + i);
        }
    }

    bool ICollection.IsSynchronized => false;

    object ICollection.SyncRoot => this;

    // ---- What Godot's Array offers beyond a C# list ----

    /// <summary>A new array with the same elements. With <paramref name="deep"/>, arrays and dictionaries inside are copied too.</summary>
    public Array Duplicate(bool deep = false)
    {
        nint self = NativeValue;
        byte isDeep = (byte)(deep ? 1 : 0);
        nint result = 0;
        s_duplicate.Call(&self, &result, &isDeep);
        GC.KeepAlive(this);
        return new Array(result);
    }

    /// <summary>Sets the number of elements: new ones hold no value, those beyond are dropped.</summary>
    public Error Resize(int newSize)
    {
        if (newSize < 0)
        {
            throw new ArgumentOutOfRangeException(nameof(newSize));
        }
        nint self = NativeValue;
        long size = newSize;
        long error = 0;
        s_resize.Call(&self, &error, &size);
        GC.KeepAlive(this);
        return (Error)error;
    }

    /// <summary>Gives every element the same value.</summary>
    public void Fill(Variant value)
    {
        nint self = NativeValue;
        NativeVariant native;
        value.ToNative(&native);
        s_fill.Call(&self, null, &native);
        Native.VariantDestroy(&native);
        GC.KeepAlive(this);
    }

    public void Reverse() => CallVoid(ref s_reverse);

    public void Shuffle() => CallVoid(ref s_shuffle);

    /// <summary>Sorts the elements in Godot's order of values.</summary>
    public void Sort() => CallVoid(ref s_sort);

    /// <summary>The largest element in Godot's order of values; no value for an empty array.</summary>
    public Variant Max() => CallVariant(ref s_max);

    /// <summary>The smallest element in Godot's order of values; no value for an empty array.</summary>
    public Variant Min() => CallVariant(ref s_min);

    /// <summary>A random element; no value for an empty array.</summary>
    public Variant PickRandom() => CallVariant(ref s_pickRandom);

    /// <summary>The position of <paramref name="item"/> in a sorted array, or where it would be inserted.</summary>
    public int BinarySearch(Variant item)
    {
        nint self = NativeValue;
        NativeVariant native;
        item.ToNative(&native);
        byte before = 1;
        long result = 0;
        s_bsearch.Call(&self, &result, &native, &before);
        Native.VariantDestroy(&native);
        GC.KeepAlive(this);
        return (int)result;
    }

    /// <summary>A new array with the elements from <paramref name="start"/> to the end.</summary>
    public Array Slice(int start) => GetSliceRange(start, int.MaxValue, 1, false);

    /// <summary>A new array with <paramref name="length"/> elements from <paramref name="start"/> on.</summary>
    public Array Slice(int start, int length) => GetSliceRange(start, start + length, 1, false);

    /// <summary>
    /// A new array with the elements from <paramref name="start"/> up to, not including,
    /// <paramref name="end"/>, taking every <paramref name="step"/>-th. Negative positions count from the end.
    /// </summary>
    public Array GetSliceRange(int start, int end, int step = 1, bool deep = false)
    {
        nint self = NativeValue;
        long from = start;
        long to = end;
        long by = step;
        byte isDeep = (byte)(deep ? 1 : 0);
        nint result = 0;
        s_slice.Call(&self, &result, &from, &to, &by, &isDeep);
        GC.KeepAlive(this);
        return new Array(result);
    }

    /// <summary>True when both arrays have equal elements, compared in depth.</summary>
    public bool RecursiveEqual(Array other)
    {
        if (other == null)
        {
            return false;
        }
        return ((Variant)this).Equals((Variant)other);
    }

    /// <summary>True when both C# objects stand for the same array of Godot.</summary>
    public bool IsSameInstance(Array other)
    {
        return other != null && NativeValue == other.NativeValue;
    }

    /// <summary>True when the array cannot be changed. See <see cref="MakeReadOnly"/>.</summary>
    public bool IsReadOnly
    {
        get
        {
            nint self = NativeValue;
            bool result = s_isReadOnly.Bool(&self);
            GC.KeepAlive(this);
            return result;
        }
    }

    /// <summary>Makes the array refuse every change from now on. The elements themselves can still change.</summary>
    public void MakeReadOnly() => CallVoid(ref s_makeReadOnly);

    /// <summary>True when the array takes elements of one type only, as <c>Array[int]</c> of GDScript.</summary>
    public bool IsTyped
    {
        get
        {
            nint self = NativeValue;
            bool result = s_isTyped.Bool(&self);
            GC.KeepAlive(this);
            return result;
        }
    }

    /// <summary>The type of the elements of a typed array; <see cref="Variant.Type.Nil"/> for an array that takes every type.</summary>
    public Variant.Type TypedBuiltin
    {
        get
        {
            nint self = NativeValue;
            long result = s_getTypedBuiltin.Int(&self);
            GC.KeepAlive(this);
            return (Variant.Type)result;
        }
    }

    /// <summary>The class of the elements of an array typed for objects, or the empty name.</summary>
    public StringName TypedClassName
    {
        get
        {
            nint self = NativeValue;
            nint result = 0;
            s_getTypedClassName.Call(&self, &result);
            GC.KeepAlive(this);
            return new StringName(result);
        }
    }

    /// <summary>True when both arrays take the same type of element.</summary>
    public bool IsSameTyped(Array other)
    {
        if (other == null)
        {
            throw new ArgumentNullException(nameof(other));
        }
        nint self = NativeValue;
        nint theirs = other.NativeValue;
        byte result = 0;
        s_isSameTyped.Call(&self, &result, &theirs);
        GC.KeepAlive(other);
        GC.KeepAlive(this);
        return result != 0;
    }

    /// <summary>Makes a new, empty array take elements of one type only.</summary>
    internal void SetTyped(Variant.Type type, ClassInfo? classInfo)
    {
        nint self = NativeValue;
        nint className = classInfo == null ? 0 : classInfo.NativeName;
        NativeVariant noScript = default;
        Native.ArraySetTyped(&self, (int)type, &className, &noScript);
        GC.KeepAlive(this);
    }

    /// <summary>A new array with the elements of both.</summary>
    public static Array operator +(Array left, Array right)
    {
        if (left == null)
        {
            return right == null ? new Array() : right.Duplicate();
        }
        Array result = left.Duplicate();
        if (right != null)
        {
            result.AddRange(right);
        }
        return result;
    }

    private void CallVoid(ref BuiltinMethod method)
    {
        nint self = NativeValue;
        method.Call(&self, null);
        GC.KeepAlive(this);
    }

    private Variant CallVariant(ref BuiltinMethod method)
    {
        nint self = NativeValue;
        NativeVariant result = default;
        method.Call(&self, &result);
        GC.KeepAlive(this);
        return Variant.TakeNative(&result);
    }

    /// <summary>The array as Godot's <c>str()</c> prints it.</summary>
    public override string ToString() => ((Variant)this).ToString();

    // ---- Enumeration ----

    public IEnumerator<Variant> GetEnumerator()
    {
        return new Enumerator(this);
    }

    IEnumerator IEnumerable.GetEnumerator()
    {
        return new Enumerator(this);
    }

    private sealed class Enumerator : IEnumerator<Variant>
    {
        private readonly Array _array;
        private int _index = -1;
        private Variant _current;

        public Enumerator(Array array)
        {
            _array = array;
        }

        public Variant Current => _current;

        object IEnumerator.Current => _current;

        public bool MoveNext()
        {
            // The array may shrink while it is walked: the count is asked each time.
            if (_index + 1 >= _array.Count)
            {
                _current = default;
                return false;
            }
            _index++;
            _current = _array[_index];
            return true;
        }

        public void Reset()
        {
            _index = -1;
            _current = default;
        }

        public void Dispose()
        {
        }
    }
}
