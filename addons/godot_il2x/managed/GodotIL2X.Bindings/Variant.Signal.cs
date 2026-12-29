using Godot.NativeInterop;

namespace Godot;

public readonly unsafe partial struct Variant
{
    public static Variant CreateFrom(Signal from) => new Variant(Type.Signal, default, from);

    public static implicit operator Variant(Signal from) => CreateFrom(from);

    public static explicit operator Signal(Variant from) => from.AsSignal();

    /// <summary>The signal. A value that is not one gives a signal of no object.</summary>
    public Signal AsSignal()
    {
        return _type == Type.Signal ? (Signal)_object! : default;
    }

    private void SignalToNative(void* destination)
    {
        NativeCallable signal;
        ((Signal)_object!).ToNative(&signal);
        Marshalling.VariantFromType((int)Type.Signal)(destination, &signal);
        Marshalling.Destroy((int)Type.Signal, &signal);
    }

    private static Variant SignalFromNative(void* source)
    {
        NativeCallable signal = ReadNative<NativeCallable>(Type.Signal, source);
        return new Variant(Type.Signal, default, Signal.TakeNative(&signal));
    }
}
