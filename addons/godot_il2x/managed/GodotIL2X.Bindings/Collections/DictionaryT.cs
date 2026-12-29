using System;
using System.Diagnostics.CodeAnalysis;
using System.Collections;
using System.Collections.Generic;
using Godot.NativeInterop;

namespace Godot.Collections;

/// <summary>
/// A Godot dictionary seen with keys of <typeparamref name="TKey"/> and values of
/// <typeparamref name="TValue"/>: the same dictionary of Godot as the
/// <see cref="Dictionary"/> it wraps, with keys and values converted on the way in and out.
///
/// A dictionary made here is typed inside Godot too (<c>Dictionary[String, int]</c> of
/// GDScript), for each of the two that is not <see cref="Variant"/>. Like
/// <see cref="Dictionary"/> it is a reference: nothing is copied by assigning or passing it.
/// </summary>
public sealed class Dictionary<[DynamicallyAccessedMembers(Keep.StaticConstructor)] TKey, [DynamicallyAccessedMembers(Keep.StaticConstructor)] TValue> : IDictionary<TKey, TValue>, IReadOnlyDictionary<TKey, TValue>, IVariantSource, IDisposable
{
    private readonly Dictionary _dictionary;

    static Dictionary()
    {
        // What Variant.As<Dictionary<TKey, TValue>>() and collections of dictionaries convert with.
        GenericConversion<Dictionary<TKey, TValue>>.FromVariant = static variant => variant.AsGodotDictionary<TKey, TValue>()!;
        GenericConversion<Dictionary<TKey, TValue>>.VariantType = Variant.Type.Dictionary;
    }

    /// <summary>A new, empty dictionary, typed for its keys and values.</summary>
    public Dictionary()
    {
        _dictionary = new Dictionary();
        Variant.Type keyType = Variant.TypeOf<TKey>(out ClassInfo? keyClass);
        Variant.Type valueType = Variant.TypeOf<TValue>(out ClassInfo? valueClass);
        if (keyType != Variant.Type.Nil || valueType != Variant.Type.Nil)
        {
            _dictionary.SetTyped(keyType, keyClass, valueType, valueClass);
        }
    }

    /// <summary>A new typed dictionary with the entries of a C# dictionary.</summary>
    public Dictionary(IDictionary<TKey, TValue> dictionary)
        : this()
    {
        if (dictionary == null)
        {
            throw new ArgumentNullException(nameof(dictionary));
        }
        foreach (KeyValuePair<TKey, TValue> entry in dictionary)
        {
            this[entry.Key] = entry.Value;
        }
    }

    /// <summary>The same dictionary of Godot as <paramref name="dictionary"/>, seen with typed keys and values. Nothing is copied.</summary>
    public Dictionary(Dictionary dictionary)
    {
        _dictionary = dictionary ?? throw new ArgumentNullException(nameof(dictionary));
    }

    /// <summary>The dictionary without the conversion of its entries: the same dictionary of Godot.</summary>
    public static explicit operator Dictionary?(Dictionary<TKey, TValue>? from) => from?._dictionary;

    public static implicit operator Variant(Dictionary<TKey, TValue>? from) => Variant.CreateFrom(from?._dictionary);

    Variant IVariantSource.ToVariant() => Variant.CreateFrom(_dictionary);

    internal Dictionary Untyped => _dictionary;

    public void Dispose() => _dictionary.Dispose();

    // ---- Entries ----

    public int Count => _dictionary.Count;

    public TValue this[TKey key]
    {
        get => _dictionary[Variant.From(key)].As<TValue>();
        set => _dictionary[Variant.From(key)] = Variant.From(value);
    }

    public void Add(TKey key, TValue value) => _dictionary.Add(Variant.From(key), Variant.From(value));

    void ICollection<KeyValuePair<TKey, TValue>>.Add(KeyValuePair<TKey, TValue> item) => Add(item.Key, item.Value);

    public void Clear() => _dictionary.Clear();

    public bool ContainsKey(TKey key) => _dictionary.ContainsKey(Variant.From(key));

    public bool Contains(KeyValuePair<TKey, TValue> item)
    {
        return _dictionary.Contains(new KeyValuePair<Variant, Variant>(Variant.From(item.Key), Variant.From(item.Value)));
    }

    public bool Remove(TKey key) => _dictionary.Remove(Variant.From(key));

    bool ICollection<KeyValuePair<TKey, TValue>>.Remove(KeyValuePair<TKey, TValue> item)
    {
        return Contains(item) && Remove(item.Key);
    }

    public bool TryGetValue(TKey key, out TValue value)
    {
        if (_dictionary.TryGetValue(Variant.From(key), out Variant found))
        {
            value = found.As<TValue>();
            return true;
        }
        value = default!;
        return false;
    }

    /// <summary>The keys at the moment of the call, as a new array.</summary>
    public ICollection<TKey> Keys => new Array<TKey>(_dictionary.KeyArray());

    /// <summary>The values at the moment of the call, as a new array.</summary>
    public ICollection<TValue> Values => new Array<TValue>(_dictionary.ValueArray());

    IEnumerable<TKey> IReadOnlyDictionary<TKey, TValue>.Keys => Keys;

    IEnumerable<TValue> IReadOnlyDictionary<TKey, TValue>.Values => Values;

    public void CopyTo(KeyValuePair<TKey, TValue>[] array, int arrayIndex)
    {
        if (array == null)
        {
            throw new ArgumentNullException(nameof(array));
        }
        if (arrayIndex < 0 || array.Length - arrayIndex < Count)
        {
            throw new ArgumentException("The C# array has no room for the entries.");
        }
        foreach (KeyValuePair<TKey, TValue> entry in this)
        {
            array[arrayIndex] = entry;
            arrayIndex++;
        }
    }

    // ---- What Godot's Dictionary offers beyond a C# dictionary ----

    public Dictionary<TKey, TValue> Duplicate(bool deep = false) => new Dictionary<TKey, TValue>(_dictionary.Duplicate(deep));

    public void Merge(Dictionary<TKey, TValue> dictionary, bool overwrite = false)
    {
        if (dictionary == null)
        {
            throw new ArgumentNullException(nameof(dictionary));
        }
        _dictionary.Merge(dictionary._dictionary, overwrite);
    }

    public void Sort() => _dictionary.Sort();

    public bool RecursiveEqual(Dictionary<TKey, TValue> other) => other != null && _dictionary.RecursiveEqual(other._dictionary);

    public bool IsSameInstance(Dictionary<TKey, TValue> other) => other != null && _dictionary.IsSameInstance(other._dictionary);

    public bool IsReadOnly => _dictionary.IsReadOnly;

    public void MakeReadOnly() => _dictionary.MakeReadOnly();

    public override string ToString() => _dictionary.ToString();

    // ---- Enumeration ----

    public IEnumerator<KeyValuePair<TKey, TValue>> GetEnumerator() => new Enumerator(_dictionary.GetEnumerator());

    IEnumerator IEnumerable.GetEnumerator() => new Enumerator(_dictionary.GetEnumerator());

    private sealed class Enumerator : IEnumerator<KeyValuePair<TKey, TValue>>
    {
        private readonly IEnumerator<KeyValuePair<Variant, Variant>> _entries;

        public Enumerator(IEnumerator<KeyValuePair<Variant, Variant>> entries)
        {
            _entries = entries;
        }

        public KeyValuePair<TKey, TValue> Current
        {
            get
            {
                KeyValuePair<Variant, Variant> entry = _entries.Current;
                return new KeyValuePair<TKey, TValue>(entry.Key.As<TKey>(), entry.Value.As<TValue>());
            }
        }

        object IEnumerator.Current => Current;

        public bool MoveNext() => _entries.MoveNext();

        public void Reset() => _entries.Reset();

        public void Dispose() => _entries.Dispose();
    }
}
