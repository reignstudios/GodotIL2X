using System;
using System.Diagnostics.CodeAnalysis;
using System.Collections;
using System.Collections.Generic;
using Godot.NativeInterop;

namespace Godot.Collections;

/// <summary>
/// A Godot array seen as a list of <typeparamref name="T"/>: the same array of Godot as
/// the <see cref="Array"/> it wraps, with the elements converted on the way in and out.
/// <typeparamref name="T"/> is any type a <see cref="Variant"/> converts to.
///
/// An array made here is typed inside Godot too (<c>Array[int]</c> of GDScript), unless
/// <typeparamref name="T"/> is <see cref="Variant"/>. Like <see cref="Array"/> it is a
/// reference: nothing is copied by assigning or passing it.
/// </summary>
public sealed class Array<[DynamicallyAccessedMembers(Keep.StaticConstructor)] T> : IList<T>, IReadOnlyList<T>, IVariantSource, IDisposable
{
    private readonly Array _array;

    static Array()
    {
        // What Variant.As<Array<T>>() and collections of arrays convert with.
        GenericConversion<Array<T>>.FromVariant = static variant => variant.AsGodotArray<T>()!;
        GenericConversion<Array<T>>.VariantType = Variant.Type.Array;
    }

    /// <summary>A new, empty array, typed for <typeparamref name="T"/>.</summary>
    public Array()
    {
        _array = new Array();
        Variant.Type type = Variant.TypeOf<T>(out ClassInfo? classInfo);
        if (type != Variant.Type.Nil)
        {
            _array.SetTyped(type, classInfo);
        }
    }

    /// <summary>A new typed array with the elements of a collection.</summary>
    public Array(IEnumerable<T> collection)
        : this()
    {
        if (collection == null)
        {
            throw new ArgumentNullException(nameof(collection));
        }
        foreach (T element in collection)
        {
            Add(element);
        }
    }

    /// <summary>A new typed array with the elements of a C# array.</summary>
    public Array(T[] array)
        : this()
    {
        if (array == null)
        {
            throw new ArgumentNullException(nameof(array));
        }
        for (int i = 0; i < array.Length; i++)
        {
            Add(array[i]);
        }
    }

    /// <summary>The same array of Godot as <paramref name="array"/>, seen as a list of <typeparamref name="T"/>. Nothing is copied.</summary>
    public Array(Array array)
    {
        _array = array ?? throw new ArgumentNullException(nameof(array));
    }

    /// <summary>The array without the conversion of its elements: the same array of Godot.</summary>
    public static explicit operator Array?(Array<T>? from) => from?._array;

    public static implicit operator Variant(Array<T>? from) => Variant.CreateFrom(from?._array);

    Variant IVariantSource.ToVariant() => Variant.CreateFrom(_array);

    internal Array Untyped => _array;

    public void Dispose() => _array.Dispose();

    // ---- Elements ----

    public int Count => _array.Count;

    public T this[int index]
    {
        get => _array[index].As<T>();
        set => _array[index] = Variant.From(value);
    }

    public void Add(T item) => _array.Add(Variant.From(item));

    public void AddRange(IEnumerable<T> collection)
    {
        if (collection == null)
        {
            throw new ArgumentNullException(nameof(collection));
        }
        if (collection is Array<T> other)
        {
            _array.AddRange(other._array);
            return;
        }
        foreach (T element in collection)
        {
            Add(element);
        }
    }

    public void Clear() => _array.Clear();

    public bool Contains(T item) => _array.Contains(Variant.From(item));

    public int IndexOf(T item) => _array.IndexOf(Variant.From(item));

    public int IndexOf(T item, int index) => _array.IndexOf(Variant.From(item), index);

    public int LastIndexOf(T item) => _array.LastIndexOf(Variant.From(item));

    public int LastIndexOf(T item, int index) => _array.LastIndexOf(Variant.From(item), index);

    public void Insert(int index, T item) => _array.Insert(index, Variant.From(item));

    public bool Remove(T item) => _array.Remove(Variant.From(item));

    public void RemoveAt(int index) => _array.RemoveAt(index);

    public void CopyTo(T[] array, int arrayIndex)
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

    // ---- What Godot's Array offers beyond a C# list ----

    public Array<T> Duplicate(bool deep = false) => new Array<T>(_array.Duplicate(deep));

    public Error Resize(int newSize) => _array.Resize(newSize);

    public void Fill(T value) => _array.Fill(Variant.From(value));

    public void Reverse() => _array.Reverse();

    public void Shuffle() => _array.Shuffle();

    public void Sort() => _array.Sort();

    public T Max() => _array.Max().As<T>();

    public T Min() => _array.Min().As<T>();

    public T PickRandom() => _array.PickRandom().As<T>();

    public int BinarySearch(T item) => _array.BinarySearch(Variant.From(item));

    public Array<T> Slice(int start) => new Array<T>(_array.Slice(start));

    public Array<T> Slice(int start, int length) => new Array<T>(_array.Slice(start, length));

    public Array<T> GetSliceRange(int start, int end, int step = 1, bool deep = false) => new Array<T>(_array.GetSliceRange(start, end, step, deep));

    public bool RecursiveEqual(Array<T> other) => other != null && _array.RecursiveEqual(other._array);

    public bool IsSameInstance(Array<T> other) => other != null && _array.IsSameInstance(other._array);

    public bool IsReadOnly => _array.IsReadOnly;

    public void MakeReadOnly() => _array.MakeReadOnly();

    public static Array<T> operator +(Array<T> left, Array<T> right)
    {
        var result = new Array<T>();
        if (left != null)
        {
            result.AddRange(left);
        }
        if (right != null)
        {
            result.AddRange(right);
        }
        return result;
    }

    public override string ToString() => _array.ToString();

    // ---- Enumeration ----

    public IEnumerator<T> GetEnumerator() => new Enumerator(this);

    IEnumerator IEnumerable.GetEnumerator() => new Enumerator(this);

    private sealed class Enumerator : IEnumerator<T>
    {
        private readonly Array<T> _array;
        private int _index = -1;
        private T _current = default!;

        public Enumerator(Array<T> array)
        {
            _array = array;
        }

        public T Current => _current;

        object? IEnumerator.Current => _current;

        public bool MoveNext()
        {
            if (_index + 1 >= _array.Count)
            {
                _current = default!;
                return false;
            }
            _index++;
            _current = _array[_index];
            return true;
        }

        public void Reset()
        {
            _index = -1;
            _current = default!;
        }

        public void Dispose()
        {
        }
    }
}
