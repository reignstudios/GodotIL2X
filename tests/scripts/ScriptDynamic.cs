using Godot;
using Godot.Collections;

/// <summary>
/// A script with properties that are decided while the game runs. It has [Tool]: the editor
/// (and an export, which loads every scene in the editor and saves it again) keeps the value
/// a scene gives such a property only when the script runs there and says that it has it.
/// </summary>
[Tool]
public partial class ScriptDynamic : Node
{
    private readonly System.Collections.Generic.Dictionary<string, Variant> _values = new System.Collections.Generic.Dictionary<string, Variant>();

    [Export]
    public int Fixed { get; set; } = 3;

    public override bool _Set(StringName property, Variant value)
    {
        string name = property.ToString();
        if (name.StartsWith("dyn_"))
        {
            _values[name] = value;
            return true;
        }
        return false;
    }

    public override Variant _Get(StringName property)
    {
        return _values.TryGetValue(property.ToString(), out Variant value) ? value : default;
    }

    public override Array<Dictionary> _GetPropertyList()
    {
        var list = new Array<Dictionary>();
        foreach (string name in new[] { "dyn_a", "dyn_b" })
        {
            var entry = new Dictionary();
            entry["name"] = name;
            entry["type"] = (long)Variant.Type.Int;
            entry["usage"] = (long)PropertyUsageFlags.Default;
            list.Add(entry);
        }
        return list;
    }

    public override bool _PropertyCanRevert(StringName property) => property.ToString() == "dyn_a";

    public override Variant _PropertyGetRevert(StringName property) => 42;

    public override void _ValidateProperty(Dictionary property)
    {
        if (property["name"].AsString() == "fixed")
        {
            property["usage"] = property["usage"].AsInt64() | (long)PropertyUsageFlags.ReadOnly;
        }
    }
}
