using System;
using System.ComponentModel;
using Godot.NativeInterop;

namespace Godot;

/// <summary>
/// What <see cref="Callable.From(Action)"/> and its overloads make for a delegate: it
/// reads the arguments, calls the delegate with them, and gives the result back.
/// The generated code of signals makes its own for the delegate types it declares.
/// </summary>
public delegate Variant CallableTrampoline(Delegate target, CallableArgs args);

/// <summary>The arguments of one call of a callable, converted one by one as they are read.</summary>
public readonly unsafe ref struct CallableArgs
{
    // Either Godot's Variants, by their addresses, or C# ones.
    private readonly void** _native;
    private readonly ReadOnlySpan<Variant> _managed;

    internal CallableArgs(void** native, int count)
    {
        _native = native;
        _managed = default;
        Count = count;
    }

    internal CallableArgs(ReadOnlySpan<Variant> managed)
    {
        _native = null;
        _managed = managed;
        Count = managed.Length;
    }

    public int Count { get; }

    public Variant this[int index]
    {
        get
        {
            if (index < 0 || index >= Count)
            {
                throw new ArgumentOutOfRangeException(nameof(index));
            }
            return _native == null ? _managed[index] : Variant.FromNative(_native[index]);
        }
    }
}

/// <summary>
/// Godot's Callable: something that can be called. It is a method of a Godot object
/// (<see cref="Target"/> and <see cref="Method"/>), a C# method or lambda
/// (<see cref="Delegate"/>, made with <see cref="From(Action)"/>), or a callable only
/// Godot can take apart, such as a lambda of GDScript or a callable with bound arguments.
///
/// A C# delegate reaches Godot as a custom callable. Godot tells when the last copy of it
/// is gone, and the delegate is let go then; until then the delegate, and what it holds,
/// stays alive. When the delegate's target is a Godot object, Godot knows the callable
/// belongs to that object: it is invalid once the object is freed, and signals it was
/// connected to drop it.
/// </summary>
public readonly unsafe partial struct Callable : IEquatable<Callable>
{
    private const int Type = Marshalling.TypeCallable;

    private static BuiltinMethod s_isNull = new BuiltinMethod(Type, "is_null", BuiltinHash.Callable_is_null);
    private static BuiltinMethod s_isCustom = new BuiltinMethod(Type, "is_custom", BuiltinHash.Callable_is_custom);
    private static BuiltinMethod s_isStandard = new BuiltinMethod(Type, "is_standard", BuiltinHash.Callable_is_standard);
    private static BuiltinMethod s_isValid = new BuiltinMethod(Type, "is_valid", BuiltinHash.Callable_is_valid);
    private static BuiltinMethod s_getObject = new BuiltinMethod(Type, "get_object", BuiltinHash.Callable_get_object);
    private static BuiltinMethod s_getObjectId = new BuiltinMethod(Type, "get_object_id", BuiltinHash.Callable_get_object_id);
    private static BuiltinMethod s_getMethod = new BuiltinMethod(Type, "get_method", BuiltinHash.Callable_get_method);
    private static BuiltinMethod s_getArgumentCount = new BuiltinMethod(Type, "get_argument_count", BuiltinHash.Callable_get_argument_count);
    private static BuiltinMethod s_getBoundArgumentsCount = new BuiltinMethod(Type, "get_bound_arguments_count", BuiltinHash.Callable_get_bound_arguments_count);
    private static BuiltinMethod s_getBoundArguments = new BuiltinMethod(Type, "get_bound_arguments", BuiltinHash.Callable_get_bound_arguments);
    private static BuiltinMethod s_callv = new BuiltinMethod(Type, "callv", BuiltinHash.Callable_callv);
    private static BuiltinMethod s_bindv = new BuiltinMethod(Type, "bindv", BuiltinHash.Callable_bindv);
    private static BuiltinMethod s_unbind = new BuiltinMethod(Type, "unbind", BuiltinHash.Callable_unbind);
    private static StringName? s_call;
    private static StringName? s_callDeferred;
    private static delegate* unmanaged[Cdecl]<void*, void**, void> s_fromObjectAndMethod;

    private readonly GodotObject? _target;
    private readonly StringName? _method;
    private readonly Delegate? _delegate;
    private readonly CallableTrampoline? _trampoline;
    // Of a delegate: how many arguments it takes, or -1 when the trampoline checks that itself.
    private readonly int _argumentCount;
    // Of a delegate: the Godot object the callable belongs to, when that is not the delegate's own target.
    private readonly GodotObject? _owner;
    // A callable only Godot can take apart, kept as Godot's value.
    private readonly NativeVariantOwner? _native;

    /// <summary>The method named <paramref name="method"/> of a Godot object.</summary>
    public Callable(GodotObject target, StringName method)
    {
        _target = target;
        _method = method;
        _delegate = null;
        _trampoline = null;
        _argumentCount = -1;
        _owner = null;
        _native = null;
    }

    private Callable(Delegate target, CallableTrampoline trampoline, int argumentCount, GodotObject? owner = null)
    {
        _target = null;
        _method = null;
        _delegate = target ?? throw new ArgumentNullException(nameof(target));
        _trampoline = trampoline ?? throw new ArgumentNullException(nameof(trampoline));
        _argumentCount = argumentCount;
        _owner = owner;
        _native = null;
    }

    private Callable(NativeVariantOwner native)
    {
        _target = null;
        _method = null;
        _delegate = null;
        _trampoline = null;
        _argumentCount = -1;
        _owner = null;
        _native = native;
    }

    /// <summary>
    /// A callable for a delegate of any type, with the code that calls it. Two callables
    /// are equal when their delegates are, whatever the trampoline. For generated code;
    /// <see cref="From(Action)"/> and its overloads are the way to make a callable by hand.
    /// </summary>
    /// <param name="argumentCount">How many arguments the delegate takes: a call with another number is refused. -1 when the trampoline checks that itself.</param>
    [EditorBrowsable(EditorBrowsableState.Never)]
    public static Callable CreateWithTrampoline(Delegate target, CallableTrampoline trampoline, int argumentCount)
    {
        return new Callable(target, trampoline, argumentCount);
    }

    /// <summary>
    /// As <see cref="CreateWithTrampoline(Delegate, CallableTrampoline, int)"/>, for a delegate that
    /// belongs to a Godot object other than its own target: once <paramref name="owner"/> is freed
    /// the callable is not called any more, and signals drop their connections to it.
    /// </summary>
    [EditorBrowsable(EditorBrowsableState.Never)]
    public static Callable CreateWithTrampoline(Delegate target, CallableTrampoline trampoline, int argumentCount, GodotObject? owner)
    {
        return new Callable(target, trampoline, argumentCount, owner);
    }

    /// <summary>The object whose method this is. Null for a C# delegate and for a callable only Godot can take apart.</summary>
    public GodotObject? Target => _target;

    /// <summary>The name of the method of <see cref="Target"/>.</summary>
    public StringName? Method => _method;

    /// <summary>The C# delegate this callable calls, or null.</summary>
    public Delegate? Delegate => _delegate;

    /// <summary>
    /// How many C# delegates Godot holds as callables at this moment: connected to signals,
    /// kept in variables of scripts, waiting in a deferred call. For hunting leaks.
    /// </summary>
    public static int DelegatesHeldByGodot => CustomCallables.LiveCount;

    // ---- To and from Godot ----

    /// <summary>Writes the callable to memory that holds none yet. The caller destroys it.</summary>
    internal void ToNative(NativeCallable* destination)
    {
        *destination = default;
        if (_delegate != null)
        {
            CustomCallables.Create(destination, _delegate, _trampoline!, _argumentCount, _owner);
        }
        else if (_native != null)
        {
            NativeVariant variant;
            _native.CopyTo(&variant);
            Marshalling.VariantToType(Type)(destination, &variant);
            Native.VariantDestroy(&variant);
        }
        else if (_target != null)
        {
            if (s_fromObjectAndMethod == null)
            {
                // Constructor 2 of Callable: (Object, StringName).
                s_fromObjectAndMethod = (delegate* unmanaged[Cdecl]<void*, void**, void>)Native.VariantGetPtrConstructor(Type, 2);
            }
            void* target = GodotObject.GetPtrOrNull(_target);
            nint method = _method is null ? 0 : _method.NativeValue;
            void** arguments = stackalloc void*[2];
            arguments[0] = &target;
            arguments[1] = &method;
            s_fromObjectAndMethod(destination, arguments);
            GC.KeepAlive(_target);
            GC.KeepAlive(_method);
        }
    }

    /// <summary>The callable at the given address, which stays as it is.</summary>
    internal static Callable FromNative(NativeCallable* source)
    {
        // One of ours: the delegate itself comes back.
        CustomCallable? custom = CustomCallables.Find(source);
        if (custom != null)
        {
            return new Callable(custom.Target, custom.Trampoline, custom.ArgumentCount, custom.Owner);
        }
        if (s_isNull.Bool(source))
        {
            return default;
        }
        if (s_isStandard.Bool(source))
        {
            void* target = null;
            s_getObject.Call(source, &target);
            GodotObject? owner = GodotObject.FromNativePtr(target);
            if (owner != null)
            {
                nint method = 0;
                s_getMethod.Call(source, &method);
                return new Callable(owner, new StringName(method));
            }
        }
        // A lambda of GDScript, a callable with bound arguments, the method of an object that is gone.
        NativeVariant variant;
        Marshalling.VariantFromType(Type)(&variant, source);
        var kept = new Callable(new NativeVariantOwner(&variant));
        Native.VariantDestroy(&variant);
        return kept;
    }

    /// <summary>As <see cref="FromNative"/>, for a callable the caller owns: it is destroyed.</summary>
    internal static Callable TakeNative(NativeCallable* source)
    {
        Callable result = FromNative(source);
        Marshalling.Destroy(Type, source);
        *source = default;
        return result;
    }

    // ---- Calling ----

    /// <summary>
    /// Calls it and gives the result. A C# delegate is called directly: a wrong number of
    /// arguments, or an exception inside it, throws here. A failed call of anything else
    /// is reported in Godot's error output and gives no value.
    /// </summary>
    public Variant Call(params Variant[] args) => Call(new ReadOnlySpan<Variant>(args));

    /// <summary>The same; arguments given one by one are not put into an array.</summary>
    public Variant Call(params ReadOnlySpan<Variant> args)
    {
        if (_delegate != null)
        {
            int count = args.Length;
            if (_argumentCount >= 0 && count != _argumentCount)
            {
                throw new ArgumentException("The callable takes " + _argumentCount.ToString() + " arguments and was called with " + count.ToString() + ".");
            }
            return _trampoline!(_delegate, new CallableArgs(args));
        }
        if (_target != null)
        {
            return _target.Call(_method!, args);
        }
        if (_native == null)
        {
            return default;
        }
        return CallNative(s_call ??= new StringName("call"), args);
    }

    /// <summary>Calls it when Godot is idle, at the end of the frame. An exception inside a C# delegate is reported in Godot's error output.</summary>
    public void CallDeferred(params Variant[] args) => CallDeferred(new ReadOnlySpan<Variant>(args));

    /// <summary>The same; arguments given one by one are not put into an array.</summary>
    public void CallDeferred(params ReadOnlySpan<Variant> args)
    {
        CallNative(s_callDeferred ??= new StringName("call_deferred"), args);
    }

    /// <summary>Calls it with the elements of an array as the arguments.</summary>
    public Variant Callv(Godot.Collections.Array arguments)
    {
        NativeCallable self;
        ToNative(&self);
        nint array = arguments == null ? Marshalling.NewBuiltin(Marshalling.TypeArray) : arguments.NativeValue;
        NativeVariant result = default;
        s_callv.Call(&self, &result, &array);
        if (arguments == null)
        {
            Marshalling.Destroy(Marshalling.TypeArray, &array);
        }
        GC.KeepAlive(arguments);
        Marshalling.Destroy(Type, &self);
        return Variant.TakeNative(&result);
    }

    private Variant CallNative(StringName method, ReadOnlySpan<Variant> args)
    {
        NativeCallable self;
        ToNative(&self);
        NativeVariant variant;
        Marshalling.VariantFromType(Type)(&variant, &self);
        Marshalling.Destroy(Type, &self);
        Variant result = Marshalling.CallVariant(&variant, method, args, "a Callable");
        Native.VariantDestroy(&variant);
        return result;
    }

    // ---- What Godot's Callable offers ----

    /// <summary>
    /// A callable that calls this one with the given values after the arguments of the
    /// call, as <c>bind</c> of GDScript does.
    /// </summary>
    public Callable Bind(params Variant[] args)
    {
        using var array = new Godot.Collections.Array(args ?? System.Array.Empty<Variant>());
        NativeCallable self;
        ToNative(&self);
        nint values = array.NativeValue;
        NativeCallable result = default;
        s_bindv.Call(&self, &result, &values);
        Marshalling.Destroy(Type, &self);
        return TakeNative(&result);
    }

    /// <summary>A callable that calls this one without the last <paramref name="argumentCount"/> arguments of the call.</summary>
    public Callable Unbind(int argumentCount)
    {
        NativeCallable self;
        ToNative(&self);
        long count = argumentCount;
        NativeCallable result = default;
        s_unbind.Call(&self, &result, &count);
        Marshalling.Destroy(Type, &self);
        return TakeNative(&result);
    }

    /// <summary>True for a callable that calls nothing: the default value.</summary>
    public bool IsNull => _delegate == null && _target == null && (_native == null || NativeBool(ref s_isNull));

    /// <summary>True for a C# delegate, a lambda of GDScript and a callable with bound arguments; false for a method of an object.</summary>
    public bool IsCustom => _delegate != null || (_native != null && NativeBool(ref s_isCustom));

    /// <summary>True for a method of an object, given by name.</summary>
    public bool IsStandard => !IsCustom && !IsNull;

    /// <summary>True when a call can work: the object is alive and has the method.</summary>
    public bool IsValid() => NativeBool(ref s_isValid);

    /// <summary>The id of the object the callable belongs to, or 0.</summary>
    public ulong GetObjectId()
    {
        NativeCallable self;
        ToNative(&self);
        long id = s_getObjectId.Int(&self);
        Marshalling.Destroy(Type, &self);
        return (ulong)id;
    }

    /// <summary>How many arguments a call has to give, or -1 when that cannot be told.</summary>
    public int GetArgumentCount()
    {
        if (_delegate != null)
        {
            return _argumentCount;
        }
        NativeCallable self;
        ToNative(&self);
        long count = s_getArgumentCount.Int(&self);
        Marshalling.Destroy(Type, &self);
        return (int)count;
    }

    /// <summary>How many values <see cref="Bind"/> added.</summary>
    public int GetBoundArgumentsCount()
    {
        if (_native == null)
        {
            return 0;
        }
        NativeCallable self;
        ToNative(&self);
        long count = s_getBoundArgumentsCount.Int(&self);
        Marshalling.Destroy(Type, &self);
        return (int)count;
    }

    /// <summary>The values <see cref="Bind"/> added.</summary>
    public Godot.Collections.Array GetBoundArguments()
    {
        NativeCallable self;
        ToNative(&self);
        nint result = 0;
        s_getBoundArguments.Call(&self, &result);
        Marshalling.Destroy(Type, &self);
        return new Godot.Collections.Array(result);
    }

    private bool NativeBool(ref BuiltinMethod method)
    {
        NativeCallable self;
        ToNative(&self);
        bool result = method.Bool(&self);
        Marshalling.Destroy(Type, &self);
        return result;
    }

    // ---- Equality ----

    /// <summary>
    /// Two callables are equal when they call the same thing: the same method of the same
    /// object, or equal delegates (the same method on the same target), as Godot compares them.
    /// </summary>
    public bool Equals(Callable other)
    {
        if (_delegate != null || other._delegate != null)
        {
            return _delegate != null && other._delegate != null && _delegate.Equals(other._delegate);
        }
        if (_native != null || other._native != null)
        {
            return Variant.CreateFrom(this).Equals(Variant.CreateFrom(other));
        }
        return ReferenceEquals(_target, other._target) && _method == other._method;
    }

    public override bool Equals(object? obj) => obj is Callable other && Equals(other);

    public override int GetHashCode()
    {
        if (_delegate != null)
        {
            return _delegate.GetHashCode();
        }
        if (_native != null)
        {
            return Variant.CreateFrom(this).GetHashCode();
        }
        return (_target == null ? 0 : _target.GetHashCode()) ^ (_method is null ? 0 : _method.GetHashCode());
    }

    public static bool operator ==(Callable left, Callable right) => left.Equals(right);

    public static bool operator !=(Callable left, Callable right) => !left.Equals(right);

    /// <summary>The callable as Godot's <c>str()</c> prints it.</summary>
    public override string ToString() => Variant.CreateFrom(this).ToString();
}
