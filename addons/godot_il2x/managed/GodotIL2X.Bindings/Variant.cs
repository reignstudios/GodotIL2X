using System;
using System.Diagnostics.CodeAnalysis;
using Godot.NativeInterop;

namespace Godot;

/// <summary>
/// A value of any type Godot knows: what a method takes or returns when the type
/// is open, such as the arguments of <c>Call</c> or the result of <c>Get</c>.
///
/// The value is kept on the C# side: a number or a small struct inside this
/// struct, a string, a name, a path or an object by reference. It becomes a
/// Variant of Godot only for the time of a call, so a C# <c>Variant</c> owns
/// nothing inside Godot and needs no <c>Dispose</c>. An array or a dictionary is
/// held as its C# object, which is a reference to Godot's: nothing is copied.
/// (A packed array is held as a value of Godot, which is released with the C# object.
/// A callable is held as the C# <see cref="Callable"/>, a signal as the C# <see cref="Signal"/>.)
///
/// Conversions to a Variant are implicit, conversions from it explicit:
/// <c>Variant v = 5; int i = (int)v;</c> or <c>v.AsInt32()</c>. A conversion to
/// another type than the one held follows Godot's rules.
/// </summary>
public readonly unsafe partial struct Variant : IEquatable<Variant>
{
    /// <summary>Room for a number or a small value type.</summary>
    private struct Payload
    {
        public long A;
        public long B;
    }

    private readonly Type _type;
    private readonly Payload _payload;
    // A string, StringName, NodePath, GodotObject, Array or Dictionary; a boxed
    // struct that does not fit the payload; or a NativeVariantOwner.
    private readonly object? _object;

    private Variant(Type type, Payload payload, object? obj)
    {
        _type = type;
        _payload = payload;
        _object = obj;
    }

    /// <summary>The type of the value held. <see cref="Type.Nil"/> for no value.</summary>
    public Type VariantType => _type;

    /// <summary>The value as a C# object (boxed), or null for no value.</summary>
    public object? Obj
    {
        get
        {
            switch (_type)
            {
                case Type.Nil: return null;
                case Type.Bool: return _payload.A != 0;
                case Type.Int: return _payload.A;
                case Type.Float: return AsStruct<double>();
                case Type.Vector2: return AsStruct<Vector2>();
                case Type.Vector2I: return AsStruct<Vector2I>();
                case Type.Rect2: return AsStruct<Rect2>();
                case Type.Rect2I: return AsStruct<Rect2I>();
                case Type.Vector3: return AsStruct<Vector3>();
                case Type.Vector3I: return AsStruct<Vector3I>();
                case Type.Transform2D: return AsStruct<Transform2D>();
                case Type.Vector4: return AsStruct<Vector4>();
                case Type.Vector4I: return AsStruct<Vector4I>();
                case Type.Plane: return AsStruct<Plane>();
                case Type.Quaternion: return AsStruct<Quaternion>();
                case Type.Aabb: return AsStruct<Aabb>();
                case Type.Basis: return AsStruct<Basis>();
                case Type.Transform3D: return AsStruct<Transform3D>();
                case Type.Projection: return AsStruct<Projection>();
                case Type.Color: return AsStruct<Color>();
                case Type.Rid: return AsStruct<Rid>();
                default: return _object;
            }
        }
    }

    // ---- The value inside ----

    private static Variant FromLong(Type type, long value)
    {
        Payload payload = default;
        payload.A = value;
        return new Variant(type, payload, null);
    }

    private static Variant FromStruct<T>(Type type, T value) where T : unmanaged
    {
        if (sizeof(T) <= sizeof(Payload))
        {
            Payload payload = default;
            *(T*)&payload = value;
            return new Variant(type, payload, null);
        }
        return new Variant(type, default, value);
    }

    /// <summary>The value, when the type held is the one of <typeparamref name="T"/>.</summary>
    private T AsStruct<T>() where T : unmanaged
    {
        if (sizeof(T) <= sizeof(Payload))
        {
            Payload payload = _payload;
            return *(T*)&payload;
        }
        return (T)_object!;
    }

    private T ToStruct<T>(Type target) where T : unmanaged
    {
        if (_type == target)
        {
            return AsStruct<T>();
        }
        if (_type == Type.Nil)
        {
            return default;
        }
        return ConvertNative<T>(target);
    }

    /// <summary>Lets Godot convert the value to another type. A conversion Godot does not have gives the default value.</summary>
    private T ConvertNative<T>(Type target) where T : unmanaged
    {
        NativeVariant native;
        ToNative(&native);
        ValueSlot slot = default;
        Marshalling.VariantToType((int)target)(&slot, &native);
        Native.VariantDestroy(&native);
        return *(T*)&slot;
    }

    // ---- To and from Godot's Variant ----

    /// <summary>
    /// Writes the value as a Variant of Godot to memory that holds none yet.
    /// The caller destroys it with <see cref="Native.VariantDestroy"/>.
    /// </summary>
    internal void ToNative(void* destination)
    {
        switch (_type)
        {
            case Type.Nil:
                // Godot writes it: the place may be memory of the engine, where a Variant
                // is smaller than NativeVariant, which has room for a double precision one.
                Native.VariantNewNil(destination);
                break;
            case Type.Bool:
            {
                byte value = (byte)(_payload.A != 0 ? 1 : 0);
                Marshalling.VariantFromType((int)Type.Bool)(destination, &value);
                break;
            }
            case Type.Int:
            case Type.Float:
            {
                // An int is a 64 bit integer and a float a double: both are the first 8 bytes.
                Payload payload = _payload;
                Marshalling.VariantFromType((int)_type)(destination, &payload);
                break;
            }
            case Type.String:
            {
                nint text = Marshalling.NewString((string?)_object);
                Marshalling.VariantFromType((int)Type.String)(destination, &text);
                Marshalling.DestroyString(text);
                break;
            }
            case Type.StringName:
            {
                nint name = ((StringName)_object!).NativeValue;
                Marshalling.VariantFromType((int)Type.StringName)(destination, &name);
                GC.KeepAlive(_object);
                break;
            }
            case Type.NodePath:
            {
                nint path = ((NodePath)_object!).NativeValue;
                Marshalling.VariantFromType((int)Type.NodePath)(destination, &path);
                GC.KeepAlive(_object);
                break;
            }
            case Type.Object:
            {
                // An object that was freed meanwhile is passed as no object.
                void* pointer = GodotObject.GetPtrOrNull((GodotObject?)_object);
                Marshalling.VariantFromType((int)Type.Object)(destination, &pointer);
                GC.KeepAlive(_object);
                break;
            }
            case Type.Vector2: StructToNative<Vector2>(destination); break;
            case Type.Vector2I: StructToNative<Vector2I>(destination); break;
            case Type.Rect2: StructToNative<Rect2>(destination); break;
            case Type.Rect2I: StructToNative<Rect2I>(destination); break;
            case Type.Vector3: StructToNative<Vector3>(destination); break;
            case Type.Vector3I: StructToNative<Vector3I>(destination); break;
            case Type.Transform2D: StructToNative<Transform2D>(destination); break;
            case Type.Vector4: StructToNative<Vector4>(destination); break;
            case Type.Vector4I: StructToNative<Vector4I>(destination); break;
            case Type.Plane: StructToNative<Plane>(destination); break;
            case Type.Quaternion: StructToNative<Quaternion>(destination); break;
            case Type.Aabb: StructToNative<Aabb>(destination); break;
            case Type.Basis: StructToNative<Basis>(destination); break;
            case Type.Transform3D: StructToNative<Transform3D>(destination); break;
            case Type.Projection: StructToNative<Projection>(destination); break;
            case Type.Color: StructToNative<Color>(destination); break;
            case Type.Rid: StructToNative<Rid>(destination); break;
            case Type.Array:
            {
                nint array = ((Godot.Collections.Array)_object!).NativeValue;
                Marshalling.VariantFromType((int)Type.Array)(destination, &array);
                GC.KeepAlive(_object);
                break;
            }
            case Type.Dictionary:
            {
                nint dictionary = ((Godot.Collections.Dictionary)_object!).NativeValue;
                Marshalling.VariantFromType((int)Type.Dictionary)(destination, &dictionary);
                GC.KeepAlive(_object);
                break;
            }
            case Type.Callable: CallableToNative(destination); break;
            case Type.Signal: SignalToNative(destination); break;
            default:
                ((NativeVariantOwner)_object!).CopyTo(destination);
                break;
        }
    }

    private void StructToNative<T>(void* destination) where T : unmanaged
    {
        T value = AsStruct<T>();
        Marshalling.VariantFromType((int)_type)(destination, &value);
    }

    /// <summary>Reads a Variant of Godot. It stays as it is: the caller still owns it.</summary>
    internal static Variant FromNative(void* source)
    {
        Type type = (Type)Native.VariantGetType(source);
        switch (type)
        {
            case Type.Nil:
                return default;
            case Type.Bool:
                return FromLong(type, ReadNative<byte>(type, source) != 0 ? 1 : 0);
            case Type.Int:
                return FromLong(type, ReadNative<long>(type, source));
            case Type.Float:
                return FromStruct(type, ReadNative<double>(type, source));
            case Type.String:
            {
                nint text = ReadNative<nint>(type, source);
                string managed = Marshalling.ToManagedString(&text);
                Marshalling.DestroyString(text);
                return new Variant(type, default, managed);
            }
            case Type.StringName:
                // The C# object takes over the reference the conversion made.
                return new Variant(type, default, new StringName(ReadNative<nint>(type, source)));
            case Type.NodePath:
                return new Variant(type, default, new NodePath(ReadNative<nint>(type, source)));
            case Type.Object:
                return new Variant(type, default, GodotObject.FromNativePtr((void*)ReadNative<nint>(type, source)));
            case Type.Vector2: return FromStruct(type, ReadNative<Vector2>(type, source));
            case Type.Vector2I: return FromStruct(type, ReadNative<Vector2I>(type, source));
            case Type.Rect2: return FromStruct(type, ReadNative<Rect2>(type, source));
            case Type.Rect2I: return FromStruct(type, ReadNative<Rect2I>(type, source));
            case Type.Vector3: return FromStruct(type, ReadNative<Vector3>(type, source));
            case Type.Vector3I: return FromStruct(type, ReadNative<Vector3I>(type, source));
            case Type.Transform2D: return FromStruct(type, ReadNative<Transform2D>(type, source));
            case Type.Vector4: return FromStruct(type, ReadNative<Vector4>(type, source));
            case Type.Vector4I: return FromStruct(type, ReadNative<Vector4I>(type, source));
            case Type.Plane: return FromStruct(type, ReadNative<Plane>(type, source));
            case Type.Quaternion: return FromStruct(type, ReadNative<Quaternion>(type, source));
            case Type.Aabb: return FromStruct(type, ReadNative<Aabb>(type, source));
            case Type.Basis: return FromStruct(type, ReadNative<Basis>(type, source));
            case Type.Transform3D: return FromStruct(type, ReadNative<Transform3D>(type, source));
            case Type.Projection: return FromStruct(type, ReadNative<Projection>(type, source));
            case Type.Color: return FromStruct(type, ReadNative<Color>(type, source));
            case Type.Rid: return FromStruct(type, ReadNative<Rid>(type, source));
            case Type.Array:
                // The C# object takes over the reference the conversion made: the same array, not a copy.
                return new Variant(type, default, new Godot.Collections.Array(ReadNative<nint>(type, source)));
            case Type.Dictionary:
                return new Variant(type, default, new Godot.Collections.Dictionary(ReadNative<nint>(type, source)));
            case Type.Callable: return CallableFromNative(source);
            case Type.Signal: return SignalFromNative(source);
            default:
                // A type that is kept as Godot's value.
                return new Variant(type, default, new NativeVariantOwner(source));
        }
    }

    /// <summary>Reads a Variant of Godot that the caller owns, and destroys it.</summary>
    internal static Variant TakeNative(void* source)
    {
        Variant result = FromNative(source);
        Native.VariantDestroy(source);
        return result;
    }

    private static T ReadNative<T>(Type type, void* source) where T : unmanaged
    {
        T value = default;
        Marshalling.VariantToType((int)type)(&value, source);
        return value;
    }

    // ---- To C# types ----

    public bool AsBool()
    {
        switch (_type)
        {
            case Type.Nil: return false;
            case Type.Bool:
            case Type.Int: return _payload.A != 0;
            case Type.Float: return AsStruct<double>() != 0.0;
            default: return ConvertNative<byte>(Type.Bool) != 0;
        }
    }

    public long AsInt64()
    {
        switch (_type)
        {
            case Type.Nil: return 0;
            case Type.Bool:
            case Type.Int: return _payload.A;
            // Godot converts in C++, where a number outside the range has no defined result. Do the same here.
            default: return ConvertNative<long>(Type.Int);
        }
    }

    public double AsDouble()
    {
        switch (_type)
        {
            case Type.Nil: return 0.0;
            case Type.Bool:
            case Type.Int: return _payload.A;
            case Type.Float: return AsStruct<double>();
            default: return ConvertNative<double>(Type.Float);
        }
    }

    public sbyte AsSByte() => (sbyte)AsInt64();

    public short AsInt16() => (short)AsInt64();

    public int AsInt32() => (int)AsInt64();

    public byte AsByte() => (byte)AsInt64();

    public ushort AsUInt16() => (ushort)AsInt64();

    public uint AsUInt32() => (uint)AsInt64();

    public ulong AsUInt64() => (ulong)AsInt64();

    public float AsSingle() => (float)AsDouble();

    /// <summary>The value as text. A string, name or path gives its text, no value gives "", everything else what Godot's <c>str()</c> gives.</summary>
    public string AsString()
    {
        switch (_type)
        {
            case Type.Nil: return "";
            case Type.String: return (string)_object!;
            case Type.StringName:
            case Type.NodePath: return _object!.ToString()!;
            default: return ToString();
        }
    }

    /// <summary>The value as a name. Null for no value.</summary>
    public StringName? AsStringName()
    {
        switch (_type)
        {
            case Type.Nil: return null;
            case Type.StringName: return (StringName)_object!;
            case Type.String: return new StringName((string)_object!);
            default: return new StringName(ConvertNative<nint>(Type.StringName));
        }
    }

    /// <summary>The value as a path. Null for no value.</summary>
    public NodePath? AsNodePath()
    {
        switch (_type)
        {
            case Type.Nil: return null;
            case Type.NodePath: return (NodePath)_object!;
            case Type.String: return new NodePath((string)_object!);
            default: return new NodePath(ConvertNative<nint>(Type.NodePath));
        }
    }

    /// <summary>The object, or null when the value is none.</summary>
    public GodotObject? AsGodotObject() => _type == Type.Object ? (GodotObject?)_object : null;

    public Vector2 AsVector2() => ToStruct<Vector2>(Type.Vector2);

    public Vector2I AsVector2I() => ToStruct<Vector2I>(Type.Vector2I);

    public Rect2 AsRect2() => ToStruct<Rect2>(Type.Rect2);

    public Rect2I AsRect2I() => ToStruct<Rect2I>(Type.Rect2I);

    public Vector3 AsVector3() => ToStruct<Vector3>(Type.Vector3);

    public Vector3I AsVector3I() => ToStruct<Vector3I>(Type.Vector3I);

    public Transform2D AsTransform2D() => ToStruct<Transform2D>(Type.Transform2D);

    public Vector4 AsVector4() => ToStruct<Vector4>(Type.Vector4);

    public Vector4I AsVector4I() => ToStruct<Vector4I>(Type.Vector4I);

    public Plane AsPlane() => ToStruct<Plane>(Type.Plane);

    public Quaternion AsQuaternion() => ToStruct<Quaternion>(Type.Quaternion);

    public Aabb AsAabb() => ToStruct<Aabb>(Type.Aabb);

    public Basis AsBasis() => ToStruct<Basis>(Type.Basis);

    public Transform3D AsTransform3D() => ToStruct<Transform3D>(Type.Transform3D);

    public Projection AsProjection() => ToStruct<Projection>(Type.Projection);

    public Color AsColor() => ToStruct<Color>(Type.Color);

    public Rid AsRid() => ToStruct<Rid>(Type.Rid);

    /// <summary>
    /// The value as <typeparamref name="T"/>: one of the types a Variant converts
    /// to, or a class of Godot (null when the object is of another class).
    /// </summary>
    public T As<[DynamicallyAccessedMembers(Keep.StaticConstructor)] T>()
    {
        if (typeof(T) == typeof(bool)) { return (T)(object)AsBool(); }
        if (typeof(T) == typeof(int)) { return (T)(object)AsInt32(); }
        if (typeof(T) == typeof(long)) { return (T)(object)AsInt64(); }
        if (typeof(T) == typeof(float)) { return (T)(object)AsSingle(); }
        if (typeof(T) == typeof(double)) { return (T)(object)AsDouble(); }
        if (typeof(T) == typeof(string)) { return (T)(object)AsString(); }
        if (typeof(T) == typeof(Vector2)) { return (T)(object)AsVector2(); }
        if (typeof(T) == typeof(Vector3)) { return (T)(object)AsVector3(); }
        if (typeof(T) == typeof(Color)) { return (T)(object)AsColor(); }
        if (typeof(T) == typeof(Variant)) { return (T)(object)this; }
        if (typeof(T) == typeof(sbyte)) { return (T)(object)AsSByte(); }
        if (typeof(T) == typeof(short)) { return (T)(object)AsInt16(); }
        if (typeof(T) == typeof(byte)) { return (T)(object)AsByte(); }
        if (typeof(T) == typeof(ushort)) { return (T)(object)AsUInt16(); }
        if (typeof(T) == typeof(uint)) { return (T)(object)AsUInt32(); }
        if (typeof(T) == typeof(ulong)) { return (T)(object)AsUInt64(); }
        if (typeof(T) == typeof(Vector2I)) { return (T)(object)AsVector2I(); }
        if (typeof(T) == typeof(Rect2)) { return (T)(object)AsRect2(); }
        if (typeof(T) == typeof(Rect2I)) { return (T)(object)AsRect2I(); }
        if (typeof(T) == typeof(Vector3I)) { return (T)(object)AsVector3I(); }
        if (typeof(T) == typeof(Transform2D)) { return (T)(object)AsTransform2D(); }
        if (typeof(T) == typeof(Vector4)) { return (T)(object)AsVector4(); }
        if (typeof(T) == typeof(Vector4I)) { return (T)(object)AsVector4I(); }
        if (typeof(T) == typeof(Plane)) { return (T)(object)AsPlane(); }
        if (typeof(T) == typeof(Quaternion)) { return (T)(object)AsQuaternion(); }
        if (typeof(T) == typeof(Aabb)) { return (T)(object)AsAabb(); }
        if (typeof(T) == typeof(Basis)) { return (T)(object)AsBasis(); }
        if (typeof(T) == typeof(Transform3D)) { return (T)(object)AsTransform3D(); }
        if (typeof(T) == typeof(Projection)) { return (T)(object)AsProjection(); }
        if (typeof(T) == typeof(Rid)) { return (T)(object)AsRid(); }
        if (typeof(T) == typeof(StringName)) { return (T)(object)AsStringName()!; }
        if (typeof(T) == typeof(NodePath)) { return (T)(object)AsNodePath()!; }
        if (TryAsOther(out T other))
        {
            return other;
        }
        if (default(T) != null)
        {
            throw new InvalidOperationException("Variant.As<T>() does not support the type " + typeof(T).Name + ".");
        }
        return default!;
    }

    // ---- From C# types ----

    public static Variant CreateFrom(bool from) => FromLong(Type.Bool, from ? 1 : 0);

    public static Variant CreateFrom(long from) => FromLong(Type.Int, from);

    public static Variant CreateFrom(double from) => FromStruct(Type.Float, from);

    public static Variant CreateFrom(string? from) => from == null ? default : new Variant(Type.String, default, from);

    public static Variant CreateFrom(StringName? from) => from is null ? default : new Variant(Type.StringName, default, from);

    public static Variant CreateFrom(NodePath? from) => from is null ? default : new Variant(Type.NodePath, default, from);

    public static Variant CreateFrom(GodotObject? from) => from == null ? default : new Variant(Type.Object, default, from);

    public static Variant CreateFrom(Vector2 from) => FromStruct(Type.Vector2, from);

    public static Variant CreateFrom(Vector2I from) => FromStruct(Type.Vector2I, from);

    public static Variant CreateFrom(Rect2 from) => FromStruct(Type.Rect2, from);

    public static Variant CreateFrom(Rect2I from) => FromStruct(Type.Rect2I, from);

    public static Variant CreateFrom(Vector3 from) => FromStruct(Type.Vector3, from);

    public static Variant CreateFrom(Vector3I from) => FromStruct(Type.Vector3I, from);

    public static Variant CreateFrom(Transform2D from) => FromStruct(Type.Transform2D, from);

    public static Variant CreateFrom(Vector4 from) => FromStruct(Type.Vector4, from);

    public static Variant CreateFrom(Vector4I from) => FromStruct(Type.Vector4I, from);

    public static Variant CreateFrom(Plane from) => FromStruct(Type.Plane, from);

    public static Variant CreateFrom(Quaternion from) => FromStruct(Type.Quaternion, from);

    public static Variant CreateFrom(Aabb from) => FromStruct(Type.Aabb, from);

    public static Variant CreateFrom(Basis from) => FromStruct(Type.Basis, from);

    public static Variant CreateFrom(Transform3D from) => FromStruct(Type.Transform3D, from);

    public static Variant CreateFrom(Projection from) => FromStruct(Type.Projection, from);

    public static Variant CreateFrom(Color from) => FromStruct(Type.Color, from);

    public static Variant CreateFrom(Rid from) => FromStruct(Type.Rid, from);

    public static implicit operator Variant(bool from) => CreateFrom(from);

    public static implicit operator Variant(sbyte from) => CreateFrom((long)from);

    public static implicit operator Variant(short from) => CreateFrom((long)from);

    public static implicit operator Variant(int from) => CreateFrom((long)from);

    public static implicit operator Variant(long from) => CreateFrom(from);

    public static implicit operator Variant(byte from) => CreateFrom((long)from);

    public static implicit operator Variant(ushort from) => CreateFrom((long)from);

    public static implicit operator Variant(uint from) => CreateFrom((long)from);

    public static implicit operator Variant(ulong from) => CreateFrom((long)from);

    public static implicit operator Variant(float from) => CreateFrom((double)from);

    public static implicit operator Variant(double from) => CreateFrom(from);

    public static implicit operator Variant(string? from) => CreateFrom(from);

    public static implicit operator Variant(StringName? from) => CreateFrom(from);

    public static implicit operator Variant(NodePath? from) => CreateFrom(from);

    public static implicit operator Variant(GodotObject? from) => CreateFrom(from);

    public static implicit operator Variant(Vector2 from) => CreateFrom(from);

    public static implicit operator Variant(Vector2I from) => CreateFrom(from);

    public static implicit operator Variant(Rect2 from) => CreateFrom(from);

    public static implicit operator Variant(Rect2I from) => CreateFrom(from);

    public static implicit operator Variant(Vector3 from) => CreateFrom(from);

    public static implicit operator Variant(Vector3I from) => CreateFrom(from);

    public static implicit operator Variant(Transform2D from) => CreateFrom(from);

    public static implicit operator Variant(Vector4 from) => CreateFrom(from);

    public static implicit operator Variant(Vector4I from) => CreateFrom(from);

    public static implicit operator Variant(Plane from) => CreateFrom(from);

    public static implicit operator Variant(Quaternion from) => CreateFrom(from);

    public static implicit operator Variant(Aabb from) => CreateFrom(from);

    public static implicit operator Variant(Basis from) => CreateFrom(from);

    public static implicit operator Variant(Transform3D from) => CreateFrom(from);

    public static implicit operator Variant(Projection from) => CreateFrom(from);

    public static implicit operator Variant(Color from) => CreateFrom(from);

    public static implicit operator Variant(Rid from) => CreateFrom(from);

    public static explicit operator bool(Variant from) => from.AsBool();

    public static explicit operator sbyte(Variant from) => from.AsSByte();

    public static explicit operator short(Variant from) => from.AsInt16();

    public static explicit operator int(Variant from) => from.AsInt32();

    public static explicit operator long(Variant from) => from.AsInt64();

    public static explicit operator byte(Variant from) => from.AsByte();

    public static explicit operator ushort(Variant from) => from.AsUInt16();

    public static explicit operator uint(Variant from) => from.AsUInt32();

    public static explicit operator ulong(Variant from) => from.AsUInt64();

    public static explicit operator float(Variant from) => from.AsSingle();

    public static explicit operator double(Variant from) => from.AsDouble();

    public static explicit operator string(Variant from) => from.AsString();

    public static explicit operator StringName?(Variant from) => from.AsStringName();

    public static explicit operator NodePath?(Variant from) => from.AsNodePath();

    public static explicit operator GodotObject?(Variant from) => from.AsGodotObject();

    public static explicit operator Vector2(Variant from) => from.AsVector2();

    public static explicit operator Vector2I(Variant from) => from.AsVector2I();

    public static explicit operator Rect2(Variant from) => from.AsRect2();

    public static explicit operator Rect2I(Variant from) => from.AsRect2I();

    public static explicit operator Vector3(Variant from) => from.AsVector3();

    public static explicit operator Vector3I(Variant from) => from.AsVector3I();

    public static explicit operator Transform2D(Variant from) => from.AsTransform2D();

    public static explicit operator Vector4(Variant from) => from.AsVector4();

    public static explicit operator Vector4I(Variant from) => from.AsVector4I();

    public static explicit operator Plane(Variant from) => from.AsPlane();

    public static explicit operator Quaternion(Variant from) => from.AsQuaternion();

    public static explicit operator Aabb(Variant from) => from.AsAabb();

    public static explicit operator Basis(Variant from) => from.AsBasis();

    public static explicit operator Transform3D(Variant from) => from.AsTransform3D();

    public static explicit operator Projection(Variant from) => from.AsProjection();

    public static explicit operator Color(Variant from) => from.AsColor();

    public static explicit operator Rid(Variant from) => from.AsRid();

    // ---- Text and equality ----

    /// <summary>The value as Godot's <c>str()</c> prints it.</summary>
    public override string ToString()
    {
        if (_type == Type.String)
        {
            return (string)_object!;
        }
        NativeVariant native;
        ToNative(&native);
        nint text = 0;
        Native.VariantStringify(&native, &text);
        string result = Marshalling.ToManagedString(&text);
        Marshalling.DestroyString(text);
        Native.VariantDestroy(&native);
        return result;
    }

    /// <summary>
    /// True when both hold the same type and the same value. An int and a float are
    /// never equal here, as for the keys of a Godot dictionary.
    /// </summary>
    public bool Equals(Variant other)
    {
        if (_type != other._type)
        {
            return false;
        }
        switch (_type)
        {
            case Type.Nil: return true;
            case Type.Bool:
            case Type.Int: return _payload.A == other._payload.A;
            case Type.Float: return AsStruct<double>().Equals(other.AsStruct<double>());
            case Type.String: return (string)_object! == (string)other._object!;
            case Type.StringName:
            case Type.NodePath: return _object!.Equals(other._object);
            case Type.Object: return ReferenceEquals(_object, other._object);
            case Type.Vector2: return StructEquals<Vector2>(other);
            case Type.Vector2I: return StructEquals<Vector2I>(other);
            case Type.Rect2: return StructEquals<Rect2>(other);
            case Type.Rect2I: return StructEquals<Rect2I>(other);
            case Type.Vector3: return StructEquals<Vector3>(other);
            case Type.Vector3I: return StructEquals<Vector3I>(other);
            case Type.Transform2D: return StructEquals<Transform2D>(other);
            case Type.Vector4: return StructEquals<Vector4>(other);
            case Type.Vector4I: return StructEquals<Vector4I>(other);
            case Type.Plane: return StructEquals<Plane>(other);
            case Type.Quaternion: return StructEquals<Quaternion>(other);
            case Type.Aabb: return StructEquals<Aabb>(other);
            case Type.Basis: return StructEquals<Basis>(other);
            case Type.Transform3D: return StructEquals<Transform3D>(other);
            case Type.Projection: return StructEquals<Projection>(other);
            case Type.Color: return StructEquals<Color>(other);
            case Type.Rid: return StructEquals<Rid>(other);
            default:
            {
                NativeVariant mine;
                NativeVariant theirs;
                ToNative(&mine);
                other.ToNative(&theirs);
                bool equal = Native.VariantHashCompare(&mine, &theirs) != 0;
                Native.VariantDestroy(&mine);
                Native.VariantDestroy(&theirs);
                return equal;
            }
        }
    }

    private bool StructEquals<T>(Variant other) where T : unmanaged, IEquatable<T>
    {
        return AsStruct<T>().Equals(other.AsStruct<T>());
    }

    public override bool Equals(object? obj) => obj is Variant other && Equals(other);

    public override int GetHashCode()
    {
        switch (_type)
        {
            case Type.Nil: return 0;
            case Type.Bool:
            case Type.Int: return _payload.A.GetHashCode();
            case Type.Float: return AsStruct<double>().GetHashCode();
            case Type.Vector2: return AsStruct<Vector2>().GetHashCode();
            case Type.Vector2I: return AsStruct<Vector2I>().GetHashCode();
            case Type.Rect2: return AsStruct<Rect2>().GetHashCode();
            case Type.Rect2I: return AsStruct<Rect2I>().GetHashCode();
            case Type.Vector3: return AsStruct<Vector3>().GetHashCode();
            case Type.Vector3I: return AsStruct<Vector3I>().GetHashCode();
            case Type.Transform2D: return AsStruct<Transform2D>().GetHashCode();
            case Type.Vector4: return AsStruct<Vector4>().GetHashCode();
            case Type.Vector4I: return AsStruct<Vector4I>().GetHashCode();
            case Type.Plane: return AsStruct<Plane>().GetHashCode();
            case Type.Quaternion: return AsStruct<Quaternion>().GetHashCode();
            case Type.Aabb: return AsStruct<Aabb>().GetHashCode();
            case Type.Basis: return AsStruct<Basis>().GetHashCode();
            case Type.Transform3D: return AsStruct<Transform3D>().GetHashCode();
            case Type.Projection: return AsStruct<Projection>().GetHashCode();
            case Type.Color: return AsStruct<Color>().GetHashCode();
            case Type.Rid: return AsStruct<Rid>().GetHashCode();
            case Type.String:
            case Type.StringName:
            case Type.NodePath:
            case Type.Object: return _object == null ? 0 : _object.GetHashCode();
            default:
            {
                NativeVariant native;
                ToNative(&native);
                long hash = Native.VariantHash(&native);
                Native.VariantDestroy(&native);
                return hash.GetHashCode();
            }
        }
    }

    public static bool operator ==(Variant left, Variant right) => left.Equals(right);

    public static bool operator !=(Variant left, Variant right) => !left.Equals(right);
}
