using System;

namespace Godot.NativeInterop;

/// <summary>
/// One method of a built-in type of Godot (Array.size, Dictionary.erase, Callable.bind),
/// looked up at its first call. The arguments and the result are in Godot's pointer-call
/// form: one address per value.
/// </summary>
internal unsafe struct BuiltinMethod
{
    private readonly int _type;
    private readonly string _name;
    private readonly long _hash;
    private delegate* unmanaged[Cdecl]<void*, void**, void*, int, void> _function;

    /// <param name="type">The Variant type the method belongs to.</param>
    /// <param name="name">The method's name in Godot.</param>
    /// <param name="hash">Its hash in extension_api.json (see BuiltinHash, which the generator writes).</param>
    public BuiltinMethod(int type, string name, long hash)
    {
        _type = type;
        _name = name;
        _hash = hash;
        _function = null;
    }

    public void Call(void* self, void* result, void** arguments, int count)
    {
        if (_function == null)
        {
            nint nativeName = Marshalling.NewStringName(_name);
            void* function = Native.VariantGetPtrBuiltinMethod(_type, &nativeName, _hash);
            Marshalling.DestroyStringName(nativeName);
            if (function == null)
            {
                throw new InvalidOperationException("This Godot does not have the method " + _name + " of the built-in type " + _type.ToString() + " that the bindings were written for.");
            }
            _function = (delegate* unmanaged[Cdecl]<void*, void**, void*, int, void>)function;
        }
        _function(self, arguments, result, count);
    }

    public void Call(void* self, void* result)
    {
        Call(self, result, null, 0);
    }

    public void Call(void* self, void* result, void* argument0)
    {
        void** arguments = stackalloc void*[1];
        arguments[0] = argument0;
        Call(self, result, arguments, 1);
    }

    public void Call(void* self, void* result, void* argument0, void* argument1)
    {
        void** arguments = stackalloc void*[2];
        arguments[0] = argument0;
        arguments[1] = argument1;
        Call(self, result, arguments, 2);
    }

    public void Call(void* self, void* result, void* argument0, void* argument1, void* argument2, void* argument3)
    {
        void** arguments = stackalloc void*[4];
        arguments[0] = argument0;
        arguments[1] = argument1;
        arguments[2] = argument2;
        arguments[3] = argument3;
        Call(self, result, arguments, 4);
    }

    /// <summary>A method without arguments that gives an int.</summary>
    public long Int(void* self)
    {
        long result = 0;
        Call(self, &result, null, 0);
        return result;
    }

    /// <summary>A method without arguments that gives a bool.</summary>
    public bool Bool(void* self)
    {
        byte result = 0;
        Call(self, &result, null, 0);
        return result != 0;
    }
}
