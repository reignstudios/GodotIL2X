using Godot;

/// <summary>
/// A walk through classes of different corners of the API, now that all of it is
/// written: 2D, 3D, the user interface, resources, static methods, optional
/// arguments, enums. Each check uses the value types in calls to the engine.
/// </summary>
public partial class ApiTest : TestCase
{
    protected override string Area => "api";

    protected override void Run()
    {
        // 2D.
        var node2D = new Node2D();
        node2D.Name = "Two";
        AddChild(node2D);
        node2D.Position = new Vector2(3f, 4f);
        node2D.Rotation = Mathf.Pi / 2f;
        node2D.Scale = new Vector2(2f, 2f);
        Check("node2d.transform", node2D.GlobalPosition == new Vector2(3f, 4f) && node2D.Transform.Origin == new Vector2(3f, 4f) && node2D.Transform.BasisXform(new Vector2(1f, 0f)).IsEqualApprox(new Vector2(0f, 2f)));
        Check("node2d.to_local", node2D.ToLocal(new Vector2(3f, 6f)).IsEqualApprox(new Vector2(1f, 0f)));
        Check("object.to_string", node2D.ToString().StartsWith("Two:<Node2D#") && ToString().StartsWith("ApiTest:<ApiTest#"));

        // 3D: value types into the engine and back.
        var node3D = new Node3D();
        AddChild(node3D);
        Basis turned = Basis.Identity.Rotated(Vector3.Up, 1f);
        node3D.Transform = new Transform3D(turned, new Vector3(1f, 2f, 3f));
        Check("node3d.transform", node3D.Position == new Vector3(1f, 2f, 3f) && node3D.Basis.IsEqualApprox(turned) && node3D.Quaternion.IsEqualApprox(new Quaternion(Vector3.Up, 1f)) && Mathf.IsEqualApprox(node3D.Rotation.Y, 1f));
        node3D.Position = Vector3.Zero;
        node3D.LookAt(new Vector3(10f, 0f, 0f));
        Check("node3d.look_at_with_default_up", (-node3D.GlobalTransform.Basis.Z).IsEqualApprox(Vector3.Right) && node3D.GlobalTransform.Basis.Y.IsEqualApprox(Vector3.Up));
        node3D.Translate(new Vector3(0f, 0f, -2f));
        Check("node3d.translate_local", node3D.Position.IsEqualApprox(new Vector3(2f, 0f, 0f)) && node3D.ToGlobal(new Vector3(0f, 1f, 0f)).IsEqualApprox(new Vector3(2f, 1f, 0f)));
        node3D.ProcessMode = Node.ProcessModeEnum.Always;
        Check("node.enum_property", node3D.ProcessMode == Node.ProcessModeEnum.Always && node3D.Get("process_mode").AsInt32() == 3);

        // The user interface.
        var label = new Label();
        AddChild(label);
        label.Text = "héllo";
        label.HorizontalAlignment = HorizontalAlignment.Center;
        label.Position = new Vector2(10f, 20f);
        label.Size = new Vector2(200f, 50f);
        label.Modulate = Colors.Red;
        Check("label", label.Text == "héllo" && label.HorizontalAlignment == HorizontalAlignment.Center && label.GetRect() == new Rect2(10f, 20f, 200f, 50f) && label.Modulate == new Color(1f, 0f, 0f, 1f) && label.GetLineCount() == 1);
        label.SetAnchorsPreset(Control.LayoutPreset.FullRect);
        Check("control.anchors", label.AnchorRight == 1f && label.AnchorBottom == 1f && label.AnchorLeft == 0f);

        // Resources and static methods.
        Image image = Image.CreateEmpty(4, 2, false, Image.Format.Rgba8);
        image.SetPixel(1, 1, new Color(1f, 0f, 0f, 1f));
        Check("image.static_create", image.GetReferenceCount() == 1 && image.GetWidth() == 4 && image.GetHeight() == 2 && image.GetSize() == new Vector2I(4, 2) && image.GetPixel(1, 1) == new Color(1f, 0f, 0f, 1f) && image.GetPixel(0, 0) == new Color(0f, 0f, 0f, 0f));
        ImageTexture texture = ImageTexture.CreateFromImage(image);
        Check("texture.from_image", texture.GetSize() == new Vector2(4f, 2f) && texture.GetWidth() == 4 && texture.GetImage().GetPixel(1, 1) == new Color(1f, 0f, 0f, 1f));
        var box = new BoxMesh();
        box.Size = new Vector3(2f, 4f, 6f);
        Check("mesh.aabb", box.GetAabb().IsEqualApprox(new Aabb(new Vector3(-1f, -2f, -3f), new Vector3(2f, 4f, 6f))));
        var gradient = new Gradient();
        gradient.SetColor(0, new Color(0f, 0f, 0f, 1f));
        gradient.SetColor(1, new Color(1f, 1f, 1f, 1f));
        Check("gradient.sample", gradient.Sample(0.5f).IsEqualApprox(new Color(0.5f, 0.5f, 0.5f, 1f)));
        var curve = new Curve3D();
        curve.AddPoint(new Vector3(0f, 0f, 0f));
        curve.AddPoint(new Vector3(0f, 0f, 10f));
        Check("curve3d", curve.PointCount == 2 && Mathf.IsEqualApprox(curve.GetBakedLength(), 10f) && curve.SampleBaked(5f).IsEqualApprox(new Vector3(0f, 0f, 5f)));

        // Reference counted helpers.
        var random = new RandomNumberGenerator();
        random.Seed = 42;
        uint first = random.Randi();
        random.Seed = 42;
        Check("random_number_generator", random.Randi() == first && random.RandfRange(2f, 3f) >= 2f && random.RandiRange(5, 5) == 5);
        Check("json.static", Json.Stringify(5) == "5" && Json.Stringify("a") == "\"a\"" && Json.ParseString("[1, 2]").VariantType == Variant.Type.Array && Json.ParseString("2.5").AsDouble() == 2.5);

        // The scene tree.
        SceneTree tree = GetTree();
        SceneTreeTimer timer = tree.CreateTimer(0.5);
        Check("scene_tree", tree.GetFrame() > 0 && ReferenceEquals(tree.Root, GetViewport()) && timer.TimeLeft > 0.4 && tree.GetNodeCount() > 3 && !tree.Paused);
        var ticker = new Timer();
        ticker.WaitTime = 0.25;
        ticker.OneShot = true;
        AddChild(ticker);
        ticker.Start();
        Check("timer_node", !ticker.IsStopped() && ticker.TimeLeft > 0.2 && ticker.OneShot);
        ticker.Stop();

        // An optional argument that is a transform.
        Rid body = PhysicsServer3D.BodyCreate();
        Rid shape = PhysicsServer3D.BoxShapeCreate();
        PhysicsServer3D.BodyAddShape(body, shape);
        Check("optional_transform_argument", PhysicsServer3D.BodyGetShapeCount(body) == 1 && PhysicsServer3D.BodyGetShapeTransform(body, 0).IsEqualApprox(Transform3D.Identity));
        PhysicsServer3D.BodySetShapeTransform(body, 0, new Transform3D(Basis.Identity, new Vector3(1f, 2f, 3f)));
        Check("transform_through_a_server", PhysicsServer3D.BodyGetShapeTransform(body, 0).Origin == new Vector3(1f, 2f, 3f));
        PhysicsServer3D.FreeRid(body);
        PhysicsServer3D.FreeRid(shape);

        // An enum of a value type in a method of the engine.
        var sprite = new Sprite3D();
        sprite.Axis = Vector3.Axis.Y;
        Check("enum_of_a_value_type", sprite.Axis == Vector3.Axis.Y);
        sprite.Free();
    }
}
