using UnityEngine;

/// <summary>Dựng xe từ primitive (thân, kính, cánh gió, đèn, bánh) + vật lý. Muốn đẹp hơn: dùng prefab xe riêng.</summary>
public static class CarBuilder
{
    const float WheelRadius = 0.34f, WheelWidth = 0.26f;
    // FL, FR, RL, RR
    static readonly Vector3[] WheelPos =
    {
        new Vector3(-0.82f, 0.34f, 1.40f), new Vector3(0.82f, 0.34f, 1.40f),
        new Vector3(-0.82f, 0.34f, -1.35f), new Vector3(0.82f, 0.34f, -1.35f)
    };

    static Transform Part(Transform parent, PrimitiveType type, string name, Vector3 pos, Vector3 scale, Material mat, Vector3? euler = null)
    {
        var go = GameObject.CreatePrimitive(type);
        go.name = name;
        var col = go.GetComponent<Collider>();
        if (col) Object.DestroyImmediate(col);
        go.transform.SetParent(parent, false);
        go.transform.localPosition = pos;
        go.transform.localScale = scale;
        if (euler.HasValue) go.transform.localRotation = Quaternion.Euler(euler.Value);
        go.GetComponent<Renderer>().sharedMaterial = mat;
        return go.transform;
    }

    /// <summary>Chỉ phần hình ảnh (dùng cho menu xoay xe).</summary>
    public static GameObject BuildVisual(Color color, out Transform[] wheels, out Material taillight, string name = "Car")
    {
        var root = new GameObject(name);
        var t = root.transform;
        var paint = MaterialUtil.Create(color, 0.6f, 0.85f);
        var dark = MaterialUtil.Create(new Color(0.03f, 0.03f, 0.035f), 0.1f, 0.3f);
        var glass = MaterialUtil.Create(new Color(0.04f, 0.07f, 0.11f), 0.9f, 0.95f);
        var chrome = MaterialUtil.Create(new Color(0.78f, 0.78f, 0.82f), 1f, 0.9f);
        var head = MaterialUtil.Create(Color.white, 0f, 0.9f);
        MaterialUtil.SetEmission(head, new Color(2.5f, 2.4f, 2f));
        taillight = MaterialUtil.Create(new Color(0.8f, 0f, 0f), 0f, 0.9f);
        MaterialUtil.SetEmission(taillight, new Color(0.5f, 0f, 0f));

        Part(t, PrimitiveType.Cube, "Body", new Vector3(0, 0.62f, 0), new Vector3(1.9f, 0.5f, 4.4f), paint);
        Part(t, PrimitiveType.Cube, "Hood", new Vector3(0, 0.89f, 1.45f), new Vector3(1.82f, 0.07f, 1.3f), paint, new Vector3(-5f, 0, 0));
        Part(t, PrimitiveType.Cube, "Trunk", new Vector3(0, 0.89f, -1.6f), new Vector3(1.82f, 0.07f, 1.0f), paint, new Vector3(4f, 0, 0));
        Part(t, PrimitiveType.Cube, "Cabin", new Vector3(0, 1.1f, -0.15f), new Vector3(1.62f, 0.45f, 2.0f), glass);
        Part(t, PrimitiveType.Cube, "Roof", new Vector3(0, 1.34f, -0.15f), new Vector3(1.5f, 0.06f, 1.5f), paint);
        Part(t, PrimitiveType.Cube, "Stripe", new Vector3(0, 0.935f, 1.45f), new Vector3(0.35f, 0.01f, 1.25f), chrome, new Vector3(-5f, 0, 0));
        Part(t, PrimitiveType.Cube, "Splitter", new Vector3(0, 0.38f, 2.2f), new Vector3(1.9f, 0.08f, 0.35f), dark);
        Part(t, PrimitiveType.Cube, "Diffuser", new Vector3(0, 0.40f, -2.2f), new Vector3(1.8f, 0.12f, 0.3f), dark);
        Part(t, PrimitiveType.Cube, "Wing", new Vector3(0, 1.28f, -2.0f), new Vector3(1.75f, 0.05f, 0.45f), paint, new Vector3(-6f, 0, 0));
        Part(t, PrimitiveType.Cube, "WingL", new Vector3(-0.55f, 1.07f, -2.0f), new Vector3(0.06f, 0.4f, 0.12f), dark);
        Part(t, PrimitiveType.Cube, "WingR", new Vector3(0.55f, 1.07f, -2.0f), new Vector3(0.06f, 0.4f, 0.12f), dark);
        Part(t, PrimitiveType.Cube, "HeadL", new Vector3(-0.6f, 0.68f, 2.21f), new Vector3(0.45f, 0.14f, 0.05f), head);
        Part(t, PrimitiveType.Cube, "HeadR", new Vector3(0.6f, 0.68f, 2.21f), new Vector3(0.45f, 0.14f, 0.05f), head);
        Part(t, PrimitiveType.Cube, "TailL", new Vector3(-0.62f, 0.72f, -2.21f), new Vector3(0.5f, 0.12f, 0.05f), taillight);
        Part(t, PrimitiveType.Cube, "TailR", new Vector3(0.62f, 0.72f, -2.21f), new Vector3(0.5f, 0.12f, 0.05f), taillight);
        Part(t, PrimitiveType.Cube, "MirrorL", new Vector3(-1.0f, 0.98f, 0.55f), new Vector3(0.12f, 0.1f, 0.2f), paint);
        Part(t, PrimitiveType.Cube, "MirrorR", new Vector3(1.0f, 0.98f, 0.55f), new Vector3(0.12f, 0.1f, 0.2f), paint);

        wheels = new Transform[4];
        for (int i = 0; i < 4; i++)
        {
            var pivot = new GameObject("Wheel" + i).transform;
            pivot.SetParent(t, false);
            pivot.localPosition = WheelPos[i];
            float side = WheelPos[i].x < 0 ? -1f : 1f;
            Part(pivot, PrimitiveType.Cylinder, "Tire", Vector3.zero, new Vector3(WheelRadius * 2f, WheelWidth * 0.5f, WheelRadius * 2f), dark, new Vector3(0, 0, 90));
            Part(pivot, PrimitiveType.Cylinder, "Rim", Vector3.zero, new Vector3(WheelRadius * 1.3f, WheelWidth * 0.52f, WheelRadius * 1.3f), chrome, new Vector3(0, 0, 90));
            float sx = side * (WheelWidth * 0.5f + 0.005f);
            Part(pivot, PrimitiveType.Cube, "SpokeA", new Vector3(sx, 0, 0), new Vector3(0.03f, WheelRadius * 1.1f, 0.06f), dark);
            Part(pivot, PrimitiveType.Cube, "SpokeB", new Vector3(sx, 0, 0), new Vector3(0.03f, 0.06f, WheelRadius * 1.1f), dark);
            wheels[i] = pivot;
        }
        return root;
    }

    /// <summary>Xe đầy đủ vật lý + âm thanh + hiệu ứng.</summary>
    public static CarController Build(string name, Color color, Vector3 pos, Quaternion rot, bool isPlayer)
    {
        Transform[] wheels; Material tail;
        var root = BuildVisual(color, out wheels, out tail, name);
        root.transform.SetPositionAndRotation(pos, rot);

        var car = root.AddComponent<CarController>();   // tự thêm Rigidbody
        var box = root.AddComponent<BoxCollider>();
        box.center = new Vector3(0, 0.78f, -0.05f);
        box.size = new Vector3(1.9f, 0.85f, 4.4f);
        box.sharedMaterial = PhysUtil.Make(0.1f, 0.1f);

        var wc = new WheelCollider[4];
        for (int i = 0; i < 4; i++)
        {
            var go = new GameObject("WheelCollider" + i);
            go.transform.SetParent(root.transform, false);
            go.transform.localPosition = WheelPos[i] + Vector3.up * 0.12f;
            var w = go.AddComponent<WheelCollider>();
            w.radius = WheelRadius;
            w.mass = 20f;
            w.suspensionDistance = 0.25f;
            var sp = w.suspensionSpring; sp.spring = 38000f; sp.damper = 4200f; sp.targetPosition = 0.5f;
            w.suspensionSpring = sp;
            wc[i] = w;
        }
        car.frontLeft = wc[0]; car.frontRight = wc[1]; car.rearLeft = wc[2]; car.rearRight = wc[3];
        car.frontLeftMesh = wheels[0]; car.frontRightMesh = wheels[1];
        car.rearLeftMesh = wheels[2]; car.rearRightMesh = wheels[3];
        car.brakeLightMaterial = tail;
        car.isPlayerControlled = isPlayer;
        car.canDrive = false;
        return car;
    }
}
