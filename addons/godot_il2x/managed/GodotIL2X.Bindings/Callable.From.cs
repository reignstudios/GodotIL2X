// The overloads of Callable.From, one for each Action and Func with up to nine arguments.
// Written once by a script; edit all of them alike.

using System;
using System.Diagnostics.CodeAnalysis;

namespace Godot;

public readonly partial struct Callable
{

    /// <summary>A callable that calls a C# method or lambda. Godot converts the arguments it is called with to the types of the parameters.</summary>
    public static Callable From(Action action)
    {
        return new Callable(action, static (target, args) =>
        {
            ((Action)target)();
            return default;
        }, 0);
    }

    public static Callable From<[DynamicallyAccessedMembers(Keep.StaticConstructor)] T0>(Action<T0> action)
    {
        return new Callable(action, static (target, args) =>
        {
            ((Action<T0>)target)(args[0].As<T0>());
            return default;
        }, 1);
    }

    public static Callable From<[DynamicallyAccessedMembers(Keep.StaticConstructor)] T0, [DynamicallyAccessedMembers(Keep.StaticConstructor)] T1>(Action<T0, T1> action)
    {
        return new Callable(action, static (target, args) =>
        {
            ((Action<T0, T1>)target)(args[0].As<T0>(), args[1].As<T1>());
            return default;
        }, 2);
    }

    public static Callable From<[DynamicallyAccessedMembers(Keep.StaticConstructor)] T0, [DynamicallyAccessedMembers(Keep.StaticConstructor)] T1, [DynamicallyAccessedMembers(Keep.StaticConstructor)] T2>(Action<T0, T1, T2> action)
    {
        return new Callable(action, static (target, args) =>
        {
            ((Action<T0, T1, T2>)target)(args[0].As<T0>(), args[1].As<T1>(), args[2].As<T2>());
            return default;
        }, 3);
    }

    public static Callable From<[DynamicallyAccessedMembers(Keep.StaticConstructor)] T0, [DynamicallyAccessedMembers(Keep.StaticConstructor)] T1, [DynamicallyAccessedMembers(Keep.StaticConstructor)] T2, [DynamicallyAccessedMembers(Keep.StaticConstructor)] T3>(Action<T0, T1, T2, T3> action)
    {
        return new Callable(action, static (target, args) =>
        {
            ((Action<T0, T1, T2, T3>)target)(args[0].As<T0>(), args[1].As<T1>(), args[2].As<T2>(), args[3].As<T3>());
            return default;
        }, 4);
    }

    public static Callable From<[DynamicallyAccessedMembers(Keep.StaticConstructor)] T0, [DynamicallyAccessedMembers(Keep.StaticConstructor)] T1, [DynamicallyAccessedMembers(Keep.StaticConstructor)] T2, [DynamicallyAccessedMembers(Keep.StaticConstructor)] T3, [DynamicallyAccessedMembers(Keep.StaticConstructor)] T4>(Action<T0, T1, T2, T3, T4> action)
    {
        return new Callable(action, static (target, args) =>
        {
            ((Action<T0, T1, T2, T3, T4>)target)(args[0].As<T0>(), args[1].As<T1>(), args[2].As<T2>(), args[3].As<T3>(), args[4].As<T4>());
            return default;
        }, 5);
    }

    public static Callable From<[DynamicallyAccessedMembers(Keep.StaticConstructor)] T0, [DynamicallyAccessedMembers(Keep.StaticConstructor)] T1, [DynamicallyAccessedMembers(Keep.StaticConstructor)] T2, [DynamicallyAccessedMembers(Keep.StaticConstructor)] T3, [DynamicallyAccessedMembers(Keep.StaticConstructor)] T4, [DynamicallyAccessedMembers(Keep.StaticConstructor)] T5>(Action<T0, T1, T2, T3, T4, T5> action)
    {
        return new Callable(action, static (target, args) =>
        {
            ((Action<T0, T1, T2, T3, T4, T5>)target)(args[0].As<T0>(), args[1].As<T1>(), args[2].As<T2>(), args[3].As<T3>(), args[4].As<T4>(), args[5].As<T5>());
            return default;
        }, 6);
    }

    public static Callable From<[DynamicallyAccessedMembers(Keep.StaticConstructor)] T0, [DynamicallyAccessedMembers(Keep.StaticConstructor)] T1, [DynamicallyAccessedMembers(Keep.StaticConstructor)] T2, [DynamicallyAccessedMembers(Keep.StaticConstructor)] T3, [DynamicallyAccessedMembers(Keep.StaticConstructor)] T4, [DynamicallyAccessedMembers(Keep.StaticConstructor)] T5, [DynamicallyAccessedMembers(Keep.StaticConstructor)] T6>(Action<T0, T1, T2, T3, T4, T5, T6> action)
    {
        return new Callable(action, static (target, args) =>
        {
            ((Action<T0, T1, T2, T3, T4, T5, T6>)target)(args[0].As<T0>(), args[1].As<T1>(), args[2].As<T2>(), args[3].As<T3>(), args[4].As<T4>(), args[5].As<T5>(), args[6].As<T6>());
            return default;
        }, 7);
    }

    public static Callable From<[DynamicallyAccessedMembers(Keep.StaticConstructor)] T0, [DynamicallyAccessedMembers(Keep.StaticConstructor)] T1, [DynamicallyAccessedMembers(Keep.StaticConstructor)] T2, [DynamicallyAccessedMembers(Keep.StaticConstructor)] T3, [DynamicallyAccessedMembers(Keep.StaticConstructor)] T4, [DynamicallyAccessedMembers(Keep.StaticConstructor)] T5, [DynamicallyAccessedMembers(Keep.StaticConstructor)] T6, [DynamicallyAccessedMembers(Keep.StaticConstructor)] T7>(Action<T0, T1, T2, T3, T4, T5, T6, T7> action)
    {
        return new Callable(action, static (target, args) =>
        {
            ((Action<T0, T1, T2, T3, T4, T5, T6, T7>)target)(args[0].As<T0>(), args[1].As<T1>(), args[2].As<T2>(), args[3].As<T3>(), args[4].As<T4>(), args[5].As<T5>(), args[6].As<T6>(), args[7].As<T7>());
            return default;
        }, 8);
    }

    public static Callable From<[DynamicallyAccessedMembers(Keep.StaticConstructor)] T0, [DynamicallyAccessedMembers(Keep.StaticConstructor)] T1, [DynamicallyAccessedMembers(Keep.StaticConstructor)] T2, [DynamicallyAccessedMembers(Keep.StaticConstructor)] T3, [DynamicallyAccessedMembers(Keep.StaticConstructor)] T4, [DynamicallyAccessedMembers(Keep.StaticConstructor)] T5, [DynamicallyAccessedMembers(Keep.StaticConstructor)] T6, [DynamicallyAccessedMembers(Keep.StaticConstructor)] T7, [DynamicallyAccessedMembers(Keep.StaticConstructor)] T8>(Action<T0, T1, T2, T3, T4, T5, T6, T7, T8> action)
    {
        return new Callable(action, static (target, args) =>
        {
            ((Action<T0, T1, T2, T3, T4, T5, T6, T7, T8>)target)(args[0].As<T0>(), args[1].As<T1>(), args[2].As<T2>(), args[3].As<T3>(), args[4].As<T4>(), args[5].As<T5>(), args[6].As<T6>(), args[7].As<T7>(), args[8].As<T8>());
            return default;
        }, 9);
    }

    /// <summary>A callable that calls a C# method or lambda and gives its result to the caller.</summary>
    public static Callable From<TResult>(Func<TResult> function)
    {
        return new Callable(function, static (target, args) => Variant.From(((Func<TResult>)target)()), 0);
    }

    public static Callable From<[DynamicallyAccessedMembers(Keep.StaticConstructor)] T0, TResult>(Func<T0, TResult> function)
    {
        return new Callable(function, static (target, args) => Variant.From(((Func<T0, TResult>)target)(args[0].As<T0>())), 1);
    }

    public static Callable From<[DynamicallyAccessedMembers(Keep.StaticConstructor)] T0, [DynamicallyAccessedMembers(Keep.StaticConstructor)] T1, TResult>(Func<T0, T1, TResult> function)
    {
        return new Callable(function, static (target, args) => Variant.From(((Func<T0, T1, TResult>)target)(args[0].As<T0>(), args[1].As<T1>())), 2);
    }

    public static Callable From<[DynamicallyAccessedMembers(Keep.StaticConstructor)] T0, [DynamicallyAccessedMembers(Keep.StaticConstructor)] T1, [DynamicallyAccessedMembers(Keep.StaticConstructor)] T2, TResult>(Func<T0, T1, T2, TResult> function)
    {
        return new Callable(function, static (target, args) => Variant.From(((Func<T0, T1, T2, TResult>)target)(args[0].As<T0>(), args[1].As<T1>(), args[2].As<T2>())), 3);
    }

    public static Callable From<[DynamicallyAccessedMembers(Keep.StaticConstructor)] T0, [DynamicallyAccessedMembers(Keep.StaticConstructor)] T1, [DynamicallyAccessedMembers(Keep.StaticConstructor)] T2, [DynamicallyAccessedMembers(Keep.StaticConstructor)] T3, TResult>(Func<T0, T1, T2, T3, TResult> function)
    {
        return new Callable(function, static (target, args) => Variant.From(((Func<T0, T1, T2, T3, TResult>)target)(args[0].As<T0>(), args[1].As<T1>(), args[2].As<T2>(), args[3].As<T3>())), 4);
    }

    public static Callable From<[DynamicallyAccessedMembers(Keep.StaticConstructor)] T0, [DynamicallyAccessedMembers(Keep.StaticConstructor)] T1, [DynamicallyAccessedMembers(Keep.StaticConstructor)] T2, [DynamicallyAccessedMembers(Keep.StaticConstructor)] T3, [DynamicallyAccessedMembers(Keep.StaticConstructor)] T4, TResult>(Func<T0, T1, T2, T3, T4, TResult> function)
    {
        return new Callable(function, static (target, args) => Variant.From(((Func<T0, T1, T2, T3, T4, TResult>)target)(args[0].As<T0>(), args[1].As<T1>(), args[2].As<T2>(), args[3].As<T3>(), args[4].As<T4>())), 5);
    }

    public static Callable From<[DynamicallyAccessedMembers(Keep.StaticConstructor)] T0, [DynamicallyAccessedMembers(Keep.StaticConstructor)] T1, [DynamicallyAccessedMembers(Keep.StaticConstructor)] T2, [DynamicallyAccessedMembers(Keep.StaticConstructor)] T3, [DynamicallyAccessedMembers(Keep.StaticConstructor)] T4, [DynamicallyAccessedMembers(Keep.StaticConstructor)] T5, TResult>(Func<T0, T1, T2, T3, T4, T5, TResult> function)
    {
        return new Callable(function, static (target, args) => Variant.From(((Func<T0, T1, T2, T3, T4, T5, TResult>)target)(args[0].As<T0>(), args[1].As<T1>(), args[2].As<T2>(), args[3].As<T3>(), args[4].As<T4>(), args[5].As<T5>())), 6);
    }

    public static Callable From<[DynamicallyAccessedMembers(Keep.StaticConstructor)] T0, [DynamicallyAccessedMembers(Keep.StaticConstructor)] T1, [DynamicallyAccessedMembers(Keep.StaticConstructor)] T2, [DynamicallyAccessedMembers(Keep.StaticConstructor)] T3, [DynamicallyAccessedMembers(Keep.StaticConstructor)] T4, [DynamicallyAccessedMembers(Keep.StaticConstructor)] T5, [DynamicallyAccessedMembers(Keep.StaticConstructor)] T6, TResult>(Func<T0, T1, T2, T3, T4, T5, T6, TResult> function)
    {
        return new Callable(function, static (target, args) => Variant.From(((Func<T0, T1, T2, T3, T4, T5, T6, TResult>)target)(args[0].As<T0>(), args[1].As<T1>(), args[2].As<T2>(), args[3].As<T3>(), args[4].As<T4>(), args[5].As<T5>(), args[6].As<T6>())), 7);
    }

    public static Callable From<[DynamicallyAccessedMembers(Keep.StaticConstructor)] T0, [DynamicallyAccessedMembers(Keep.StaticConstructor)] T1, [DynamicallyAccessedMembers(Keep.StaticConstructor)] T2, [DynamicallyAccessedMembers(Keep.StaticConstructor)] T3, [DynamicallyAccessedMembers(Keep.StaticConstructor)] T4, [DynamicallyAccessedMembers(Keep.StaticConstructor)] T5, [DynamicallyAccessedMembers(Keep.StaticConstructor)] T6, [DynamicallyAccessedMembers(Keep.StaticConstructor)] T7, TResult>(Func<T0, T1, T2, T3, T4, T5, T6, T7, TResult> function)
    {
        return new Callable(function, static (target, args) => Variant.From(((Func<T0, T1, T2, T3, T4, T5, T6, T7, TResult>)target)(args[0].As<T0>(), args[1].As<T1>(), args[2].As<T2>(), args[3].As<T3>(), args[4].As<T4>(), args[5].As<T5>(), args[6].As<T6>(), args[7].As<T7>())), 8);
    }

    public static Callable From<[DynamicallyAccessedMembers(Keep.StaticConstructor)] T0, [DynamicallyAccessedMembers(Keep.StaticConstructor)] T1, [DynamicallyAccessedMembers(Keep.StaticConstructor)] T2, [DynamicallyAccessedMembers(Keep.StaticConstructor)] T3, [DynamicallyAccessedMembers(Keep.StaticConstructor)] T4, [DynamicallyAccessedMembers(Keep.StaticConstructor)] T5, [DynamicallyAccessedMembers(Keep.StaticConstructor)] T6, [DynamicallyAccessedMembers(Keep.StaticConstructor)] T7, [DynamicallyAccessedMembers(Keep.StaticConstructor)] T8, TResult>(Func<T0, T1, T2, T3, T4, T5, T6, T7, T8, TResult> function)
    {
        return new Callable(function, static (target, args) => Variant.From(((Func<T0, T1, T2, T3, T4, T5, T6, T7, T8, TResult>)target)(args[0].As<T0>(), args[1].As<T1>(), args[2].As<T2>(), args[3].As<T3>(), args[4].As<T4>(), args[5].As<T5>(), args[6].As<T6>(), args[7].As<T7>(), args[8].As<T8>())), 9);
    }
}
