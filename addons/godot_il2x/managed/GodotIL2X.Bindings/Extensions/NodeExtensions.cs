using System;

namespace Godot;

public partial class Node
{
    /// <summary>The node at <paramref name="path"/> as a <typeparamref name="T"/>. Throws when there is none or it is of another class.</summary>
    public T GetNode<T>(NodePath path) where T : class
    {
        return (T)(object)GetNode(path);
    }

    /// <summary>The node at <paramref name="path"/>, or null when there is none or it is not a <typeparamref name="T"/>.</summary>
    public T? GetNodeOrNull<T>(NodePath path) where T : class
    {
        return GetNodeOrNull(path) as T;
    }

    /// <summary>The child at <paramref name="idx"/> as a <typeparamref name="T"/>.</summary>
    public T GetChild<T>(int idx, bool includeInternal = false) where T : class
    {
        return (T)(object)GetChild(idx, includeInternal);
    }

    /// <summary>The child at <paramref name="idx"/>, or null when it is not a <typeparamref name="T"/>.</summary>
    public T? GetChildOrNull<T>(int idx, bool includeInternal = false) where T : class
    {
        int count = GetChildCount(includeInternal);
        return idx >= -count && idx < count ? GetChild(idx, includeInternal) as T : null;
    }

    /// <summary>The parent as a <typeparamref name="T"/>.</summary>
    public T GetParent<T>() where T : class
    {
        return (T)(object)GetParent();
    }

    /// <summary>The parent, or null when there is none or it is not a <typeparamref name="T"/>.</summary>
    public T? GetParentOrNull<T>() where T : class
    {
        return GetParent() as T;
    }

    /// <summary>The owner as a <typeparamref name="T"/>.</summary>
    public T GetOwner<T>() where T : class
    {
        return (T)(object)GetOwner();
    }

    /// <summary>The owner, or null when there is none or it is not a <typeparamref name="T"/>.</summary>
    public T? GetOwnerOrNull<T>() where T : class
    {
        return GetOwner() as T;
    }
}
