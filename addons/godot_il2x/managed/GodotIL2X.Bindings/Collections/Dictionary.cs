using System;
using System.Collections;
using System.Collections.Generic;
using Godot.NativeInterop;

namespace Godot.Collections;

/// <summary>
/// Godot's Dictionary: values by keys, both <see cref="Variant"/>s, kept in the order they
/// were added. It lives inside Godot.
///
/// The C# object is a reference to the dictionary, as in GDScript: assigning it, passing
/// it to a method or putting it into a <see cref="Variant"/> never copies the entries.
/// <see cref="Duplicate"/> copies. The C# object holds one reference of Godot's dictionary
/// and gives it back in <see cref="Dispose"/>, or after the collector found the object.
///
/// Keys are compared as Godot compares them: 1 and 1.0 are different keys.
/// </summary>
public sealed unsafe class Dictionary : IDictionary<Variant, Variant>, IReadOnlyDictionary<Variant, Variant>, IDisposable
{
    private const int Type = Marshalling.TypeDictionary;

    private static BuiltinMethod s_size = new BuiltinMethod(Type, "size", BuiltinHash.Dictionary_size);
    private static BuiltinMethod s_clear = new BuiltinMethod(Type, "clear", BuiltinHash.Dictionary_clear);
    private static BuiltinMethod s_merge = new BuiltinMethod(Type, "merge", BuiltinHash.Dictionary_merge);
    private static BuiltinMethod s_has = new BuiltinMethod(Type, "has", BuiltinHash.Dictionary_has);
    private static BuiltinMethod s_erase = new BuiltinMethod(Type, "erase", BuiltinHash.Dictionary_erase);
    private static BuiltinMethod s_keys = new BuiltinMethod(Type, "keys", BuiltinHash.Dictionary_keys);
    private static BuiltinMethod s_values = new BuiltinMethod(Type, "values", BuiltinHash.Dictionary_values);
    private static BuiltinMethod s_duplicate = new BuiltinMethod(Type, "duplicate", BuiltinHash.Dictionary_duplicate);
    private static BuiltinMethod s_get = new BuiltinMethod(Type, "get", BuiltinHash.Dictionary_get);
    private static BuiltinMethod s_set = new BuiltinMethod(Type, "set", BuiltinHash.Dictionary_set);
    private static BuiltinMethod s_sort = new BuiltinMethod(Type, "sort", BuiltinHash.Dictionary_sort);
    private static BuiltinMethod s_isTyped = new BuiltinMethod(Type, "is_typed", BuiltinHash.Dictionary_is_typed);
    private static BuiltinMethod s_getTypedKeyBuiltin = new BuiltinMethod(Type, "get_typed_key_builtin", BuiltinHash.Dictionary_get_typed_key_builtin);
    private static BuiltinMethod s_getTypedValueBuiltin = new BuiltinMethod(Type, "get_typed_value_builtin", BuiltinHash.Dictionary_get_typed_value_builtin);
    private static BuiltinMethod s_makeReadOnly = new BuiltinMethod(Type, "make_read_only", BuiltinHash.Dictionary_make_read_only);
    private static BuiltinMethod s_isReadOnly = new BuiltinMethod(Type, "is_read_only", BuiltinHash.Dictionary_is_read_only);

    // Godot's Dictionary is one pointer to the shared data. Zero after Dispose.
    private nint _native;

    /// <summary>A new, empty dictionary.</summary>
    public Dictionary()
    {
        _native = BuiltinHandles.Add(Type, Marshalling.NewBuiltin(Type));
    }

    /// <summary>Takes over a value Godot returned, with the reference it came with.</summary>
    internal Dictionary(nint native)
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
                throw new ObjectDisposedException(nameof(Dictionary));
            }
            return native;
        }
    }

    /// <summary>A C# object for the dictionary at the given address, which stays as it is: the caller still owns it.</summary>
    internal static Dictionary FromNativeBorrowed(void* source)
    {
        return new Dictionary(Marshalling.CopyBuiltin(Type, source));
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

    ~Dictionary()
    {
        if (_native != 0)
        {
            ReleaseQueue.AddBuiltin(Type, _native);
        }
    }

    // ---- Entries ----

    /// <summary>The number of entries.</summary>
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

    /// <summary>
    /// The value of a key. Reading a key that is not there throws
    /// <see cref="KeyNotFoundException"/>; writing adds the key or replaces its value.
    /// </summary>
    public Variant this[Variant key]
    {
        get
        {
            if (!TryGetValue(key, out Variant value))
            {
                throw new KeyNotFoundException("The dictionary has no key " + key.ToString() + ".");
            }
            return value;
        }
        set
        {
            nint self = NativeValue;
            NativeVariant nativeKey;
            NativeVariant nativeValue;
            key.ToNative(&nativeKey);
            value.ToNative(&nativeValue);
            // Through Godot's method, which refuses a read-only dictionary and a key or value of the wrong type.
            byte done = 0;
            s_set.Call(&self, &done, &nativeKey, &nativeValue);
            Native.VariantDestroy(&nativeKey);
            Native.VariantDestroy(&nativeValue);
            GC.KeepAlive(this);
        }
    }

    /// <summary>Adds an entry. Throws <see cref="ArgumentException"/> when the key is there already.</summary>
    public void Add(Variant key, Variant value)
    {
        if (ContainsKey(key))
        {
            throw new ArgumentException("The dictionary already has the key " + key.ToString() + ".", nameof(key));
        }
        this[key] = value;
    }

    void ICollection<KeyValuePair<Variant, Variant>>.Add(KeyValuePair<Variant, Variant> item) => Add(item.Key, item.Value);

    public void Clear()
    {
        nint self = NativeValue;
        s_clear.Call(&self, null);
        GC.KeepAlive(this);
    }

    public bool ContainsKey(Variant key)
    {
        nint self = NativeValue;
        NativeVariant native;
        key.ToNative(&native);
        byte result = 0;
        s_has.Call(&self, &result, &native);
        Native.VariantDestroy(&native);
        GC.KeepAlive(this);
        return result != 0;
    }

    /// <summary>True when the key is there and its value equals the one given.</summary>
    public bool Contains(KeyValuePair<Variant, Variant> item)
    {
        return TryGetValue(item.Key, out Variant value) && value.Equals(item.Value);
    }

    /// <summary>Removes the entry of a key. False when the key was not there.</summary>
    public bool Remove(Variant key)
    {
        nint self = NativeValue;
        NativeVariant native;
        key.ToNative(&native);
        byte result = 0;
        s_erase.Call(&self, &result, &native);
        Native.VariantDestroy(&native);
        GC.KeepAlive(this);
        return result != 0;
    }

    bool ICollection<KeyValuePair<Variant, Variant>>.Remove(KeyValuePair<Variant, Variant> item)
    {
        return Contains(item) && Remove(item.Key);
    }

    public bool TryGetValue(Variant key, out Variant value)
    {
        if (!ContainsKey(key))
        {
            value = default;
            return false;
        }
        nint self = NativeValue;
        NativeVariant nativeKey;
        key.ToNative(&nativeKey);
        NativeVariant none = default;
        NativeVariant result = default;
        s_get.Call(&self, &result, &nativeKey, &none);
        Native.VariantDestroy(&nativeKey);
        GC.KeepAlive(this);
        value = Variant.TakeNative(&result);
        return true;
    }

    /// <summary>The keys, as a new array, in the order of the dictionary.</summary>
    public Array KeyArray() => CallArray(ref s_keys);

    /// <summary>The values, as a new array, in the order of the dictionary.</summary>
    public Array ValueArray() => CallArray(ref s_values);

    /// <summary>The keys at the moment of the call.</summary>
    public ICollection<Variant> Keys => KeyArray();

    /// <summary>The values at the moment of the call.</summary>
    public ICollection<Variant> Values => ValueArray();

    IEnumerable<Variant> IReadOnlyDictionary<Variant, Variant>.Keys => KeyArray();

    IEnumerable<Variant> IReadOnlyDictionary<Variant, Variant>.Values => ValueArray();

    private Array CallArray(ref BuiltinMethod method)
    {
        nint self = NativeValue;
        nint result = 0;
        method.Call(&self, &result);
        GC.KeepAlive(this);
        return new Array(result);
    }

    public void CopyTo(KeyValuePair<Variant, Variant>[] array, int arrayIndex)
    {
        if (array == null)
        {
            throw new ArgumentNullException(nameof(array));
        }
        using Array keys = KeyArray();
        int count = keys.Count;
        if (arrayIndex < 0 || array.Length - arrayIndex < count)
        {
            throw new ArgumentException("The C# array has no room for the entries.");
        }
        for (int i = 0; i < count; i++)
        {
            Variant key = keys[i];
            TryGetValue(key, out Variant value);
            array[arrayIndex + i] = new KeyValuePair<Variant, Variant>(key, value);
        }
    }

    // ---- What Godot's Dictionary offers beyond a C# dictionary ----

    /// <summary>A new dictionary with the same entries. With <paramref name="deep"/>, arrays and dictionaries inside are copied too.</summary>
    public Dictionary Duplicate(bool deep = false)
    {
        nint self = NativeValue;
        byte isDeep = (byte)(deep ? 1 : 0);
        nint result = 0;
        s_duplicate.Call(&self, &result, &isDeep);
        GC.KeepAlive(this);
        return new Dictionary(result);
    }

    /// <summary>Adds the entries of another dictionary. A key that is there already keeps its value unless <paramref name="overwrite"/> is true.</summary>
    public void Merge(Dictionary dictionary, bool overwrite = false)
    {
        if (dictionary == null)
        {
            throw new ArgumentNullException(nameof(dictionary));
        }
        nint self = NativeValue;
        nint theirs = dictionary.NativeValue;
        byte replace = (byte)(overwrite ? 1 : 0);
        s_merge.Call(&self, null, &theirs, &replace);
        GC.KeepAlive(dictionary);
        GC.KeepAlive(this);
    }

    /// <summary>Puts the entries in the order of their keys.</summary>
    public void Sort()
    {
        nint self = NativeValue;
        s_sort.Call(&self, null);
        GC.KeepAlive(this);
    }

    /// <summary>True when both dictionaries have equal entries, compared in depth.</summary>
    public bool RecursiveEqual(Dictionary other)
    {
        if (other == null)
        {
            return false;
        }
        return ((Variant)this).Equals((Variant)other);
    }

    /// <summary>True when both C# objects stand for the same dictionary of Godot.</summary>
    public bool IsSameInstance(Dictionary other)
    {
        return other != null && NativeValue == other.NativeValue;
    }

    /// <summary>True when the dictionary cannot be changed. See <see cref="MakeReadOnly"/>.</summary>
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

    /// <summary>Makes the dictionary refuse every change from now on.</summary>
    public void MakeReadOnly()
    {
        nint self = NativeValue;
        s_makeReadOnly.Call(&self, null);
        GC.KeepAlive(this);
    }

    /// <summary>True when the dictionary takes keys or values of one type only, as <c>Dictionary[String, int]</c> of GDScript.</summary>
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

    /// <summary>The type of the keys of a typed dictionary; <see cref="Variant.Type.Nil"/> when every type is taken.</summary>
    public Variant.Type TypedKeyBuiltin
    {
        get
        {
            nint self = NativeValue;
            long result = s_getTypedKeyBuiltin.Int(&self);
            GC.KeepAlive(this);
            return (Variant.Type)result;
        }
    }

    /// <summary>The type of the values of a typed dictionary; <see cref="Variant.Type.Nil"/> when every type is taken.</summary>
    public Variant.Type TypedValueBuiltin
    {
        get
        {
            nint self = NativeValue;
            long result = s_getTypedValueBuiltin.Int(&self);
            GC.KeepAlive(this);
            return (Variant.Type)result;
        }
    }

    /// <summary>Makes a new, empty dictionary take keys and values of one type only.</summary>
    internal void SetTyped(Variant.Type keyType, ClassInfo? keyClass, Variant.Type valueType, ClassInfo? valueClass)
    {
        nint self = NativeValue;
        nint keyClassName = keyClass == null ? 0 : keyClass.NativeName;
        nint valueClassName = valueClass == null ? 0 : valueClass.NativeName;
        NativeVariant noScript = default;
        Native.DictionarySetTyped(&self, (int)keyType, &keyClassName, &noScript, (int)valueType, &valueClassName, &noScript);
        GC.KeepAlive(this);
    }

    /// <summary>The dictionary as Godot's <c>str()</c> prints it.</summary>
    public override string ToString() => ((Variant)this).ToString();

    // ---- Enumeration ----

    /// <summary>Walks the entries the dictionary has at the moment of the call.</summary>
    public IEnumerator<KeyValuePair<Variant, Variant>> GetEnumerator()
    {
        return new Enumerator(this);
    }

    IEnumerator IEnumerable.GetEnumerator()
    {
        return new Enumerator(this);
    }

    private sealed class Enumerator : IEnumerator<KeyValuePair<Variant, Variant>>
    {
        private readonly Dictionary _dictionary;
        private readonly Array _keys;
        private int _index = -1;
        private KeyValuePair<Variant, Variant> _current;

        public Enumerator(Dictionary dictionary)
        {
            _dictionary = dictionary;
            _keys = dictionary.KeyArray();
        }

        public KeyValuePair<Variant, Variant> Current => _current;

        object IEnumerator.Current => _current;

        public bool MoveNext()
        {
            // A key that was removed meanwhile is passed over.
            while (_index + 1 < _keys.Count)
            {
                _index++;
                Variant key = _keys[_index];
                if (_dictionary.TryGetValue(key, out Variant value))
                {
                    _current = new KeyValuePair<Variant, Variant>(key, value);
                    return true;
                }
            }
            _current = default;
            return false;
        }

        public void Reset()
        {
            _index = -1;
            _current = default;
        }

        public void Dispose()
        {
            _keys.Dispose();
        }
    }
}
