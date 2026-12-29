using System;

namespace Godot;

public partial class PackedScene
{
    /// <summary>Makes the nodes of the scene and gives the root as a <typeparamref name="T"/>. Throws when the root is of another class.</summary>
    public T Instantiate<T>(GenEditState editState = GenEditState.Disabled) where T : class
    {
        return (T)(object)Instantiate(editState);
    }

    /// <summary>Makes the nodes of the scene. Null when the root is not a <typeparamref name="T"/>: the nodes are freed again.</summary>
    public T? InstantiateOrNull<T>(GenEditState editState = GenEditState.Disabled) where T : class
    {
        Node root = Instantiate(editState);
        if (root is T typed)
        {
            return typed;
        }
        if (root != null)
        {
            root.Free();
        }
        return null;
    }
}

public static partial class ResourceLoader
{
    /// <summary>Loads the resource at <paramref name="path"/> as a <typeparamref name="T"/>. Null when there is none; throws when it is of another class.</summary>
    public static T Load<T>(string path, string? typeHint = null, CacheMode cacheMode = CacheMode.Reuse) where T : class
    {
        return (T)(object)Load(path, typeHint ?? "", cacheMode);
    }
}

public static partial class GD
{
    /// <summary>Loads the resource at <paramref name="path"/>, such as "res://scene.tscn". Null when there is none.</summary>
    public static Resource Load(string path)
    {
        return ResourceLoader.Load(path);
    }

    /// <summary>Loads the resource at <paramref name="path"/> as a <typeparamref name="T"/>. Null when there is none; throws when it is of another class.</summary>
    public static T Load<T>(string path) where T : class
    {
        return ResourceLoader.Load<T>(path);
    }
}
