using Godot.NativeInterop;

namespace Godot;

public readonly unsafe partial struct Variant
{
    public static Variant CreateFrom(Callable from) => new Variant(Type.Callable, default, from);

    public static implicit operator Variant(Callable from) => CreateFrom(from);

    public static explicit operator Callable(Variant from) => from.AsCallable();

    /// <summary>The callable. A value that is not one gives a callable that calls nothing.</summary>
    public Callable AsCallable()
    {
        return _type == Type.Callable ? (Callable)_object! : default;
    }

    private void CallableToNative(void* destination)
    {
        NativeCallable callable;
        ((Callable)_object!).ToNative(&callable);
        Marshalling.VariantFromType((int)Type.Callable)(destination, &callable);
        Marshalling.Destroy((int)Type.Callable, &callable);
    }

    private static Variant CallableFromNative(void* source)
    {
        NativeCallable callable = ReadNative<NativeCallable>(Type.Callable, source);
        return new Variant(Type.Callable, default, Callable.TakeNative(&callable));
    }
}
