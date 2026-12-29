using System;
using System.Runtime.CompilerServices;

namespace Godot;

/// <summary>What <c>await</c> asks of the object it waits on.</summary>
public interface IAwaiter : INotifyCompletion
{
    bool IsCompleted { get; }

    void GetResult();
}

/// <summary>What <c>await</c> asks of the object it waits on, when waiting gives a value.</summary>
public interface IAwaiter<out TResult> : INotifyCompletion
{
    bool IsCompleted { get; }

    TResult GetResult();
}

/// <summary>Something that can be awaited.</summary>
public interface IAwaitable
{
    IAwaiter GetAwaiter();
}

/// <summary>Something that can be awaited and gives a value.</summary>
public interface IAwaitable<out TResult>
{
    IAwaiter<TResult> GetAwaiter();
}

/// <summary>
/// Waits for one emit of a signal: <c>Variant[] args = await ToSignal(timer, Timer.SignalName.Timeout);</c>.
/// The method that awaits continues inside the emit, on the thread that emits, and gets
/// the arguments of the signal.
///
/// The signal is connected once, when this object is made. When the object that emits
/// is freed first, the method never continues. The same holds when the object that
/// waits (the one <c>ToSignal</c> was called on) is freed first, so no code of a freed
/// node runs.
/// </summary>
public sealed class SignalAwaiter : IAwaiter<Variant[]>, IAwaitable<Variant[]>
{
    private bool _completed;
    private Variant[]? _result;
    private Action? _continuation;

    /// <param name="source">The object that emits.</param>
    /// <param name="signal">The name of its signal.</param>
    /// <param name="target">The object that waits, or null.</param>
    public SignalAwaiter(GodotObject source, StringName signal, GodotObject? target)
    {
        if (source == null)
        {
            throw new ArgumentNullException(nameof(source));
        }
        Action<Variant[]> complete = Complete;
        Callable callable = Callable.CreateWithTrampoline(complete, static (function, args) =>
        {
            var values = new Variant[args.Count];
            for (int i = 0; i < values.Length; i++)
            {
                values[i] = args[i];
            }
            ((Action<Variant[]>)function)(values);
            return default;
        }, -1, target);
        source.Connect(signal, callable, (uint)GodotObject.ConnectFlags.OneShot);
    }

    public bool IsCompleted => _completed;

    public void OnCompleted(Action continuation)
    {
        if (_completed)
        {
            continuation();
        }
        else
        {
            _continuation = continuation;
        }
    }

    /// <summary>The arguments the signal was emitted with.</summary>
    public Variant[] GetResult() => _result ?? System.Array.Empty<Variant>();

    public SignalAwaiter GetAwaiter() => this;

    IAwaiter<Variant[]> IAwaitable<Variant[]>.GetAwaiter() => this;

    private void Complete(Variant[] arguments)
    {
        _completed = true;
        _result = arguments;
        Action? continuation = _continuation;
        _continuation = null;
        continuation?.Invoke();
    }
}
