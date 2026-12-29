// Written by hand for now; the source generator takes this over.
using Godot;
using Godot.NativeInterop;

partial class RotatingBox
{
    private static ClassInfo s_godotClassInfo = null!;

    protected override ClassInfo GetGodotClassInfo() => s_godotClassInfo;

    internal static unsafe void GodotRegister()
    {
        s_godotClassInfo = ClassRegistrar.RegisterClass("RotatingBox", "MeshInstance3D", GodotCreate, GodotCallVirtual, GodotCallMethod, false);
        ClassRegistrar.AddVirtual(s_godotClassInfo, "_process", 0);
        // Variant type 3 is float; metadata 9 says the C# type is a 32 bit float.
        ClassRegistrar.AddProperty(s_godotClassInfo, "speed", 3, 9, 0, 1);
    }

    private static GodotObject GodotCreate() => new RotatingBox();

    private static unsafe void GodotCallVirtual(GodotObject instance, int index, void** arguments, void* result)
    {
        switch (index)
        {
            case 0:
                ((Node)instance)._Process(*(double*)arguments[0]);
                break;
        }
    }

    private static unsafe void GodotCallMethod(GodotObject instance, int index, void** arguments, void* result)
    {
        var self = (RotatingBox)instance;
        switch (index)
        {
            case 0:
                *(double*)result = self.Speed;
                break;
            case 1:
                self.Speed = (float)*(double*)arguments[0];
                break;
        }
    }
}
