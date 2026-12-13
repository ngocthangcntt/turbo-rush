using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Sinh đường đua khép kín bằng code: mặt đường (vạch kẻ), gờ đỏ-trắng, tường chắn, cỏ, đồi xa,
/// vạch xuất phát + cổng, khán đài, cây cối, waypoint cho AI và checkpoint.
/// 3 đường đua (trackIndex 0..2) có hình dạng khác nhau.
/// </summary>
public class ProceduralTrack : MonoBehaviour
{
    public float width = 16f;
    public float curbWidth = 1.2f;
    public float wallGap = 1.2f;
    public float wallHeight = 1.4f;
    public int sampleCount = 480;
    public int checkpointCount = 14;
    public int waypointStep = 4;
    public int treeCount = 170;

    [HideInInspector] public WaypointCircuit circuit;
    [HideInInspector] public Checkpoint[] checkpoints;
    public float Length { get; private set; }

    Vector3[] centers, tangents, rights;
    float spacing;
    System.Random rnd;
    float WallOffset { get { return width * 0.5f + curbWidth + wallGap; } }
    float R, stretch;

    // ---------------- Mesh helper ----------------
    class MeshData
    {
        public List<Vector3> v = new List<Vector3>();
        public List<Vector3> n = new List<Vector3>();
        public List<Vector2> uv = new List<Vector2>();
        public List<int> t = new List<int>();

        // a,b = đầu đoạn; c,d = cuối đoạn. Tự lật chiều tam giác theo normal mong muốn.
        public void Quad(Vector3 a, Vector3 b, Vector3 c, Vector3 d, Vector2 ua, Vector2 ub, Vector2 uc, Vector2 ud, Vector3 normal)
        {
            int i = v.Count;
            v.Add(a); v.Add(b); v.Add(c); v.Add(d);
            uv.Add(ua); uv.Add(ub); uv.Add(uc); uv.Add(ud);
            for (int k = 0; k < 4; k++) n.Add(normal);
            bool flip = Vector3.Dot(Vector3.Cross(c - a, b - a), normal) < 0f;
            if (!flip) { t.Add(i); t.Add(i + 1); t.Add(i + 2); t.Add(i + 1); t.Add(i + 3); t.Add(i + 2); }
            else { t.Add(i); t.Add(i + 2); t.Add(i + 1); t.Add(i + 1); t.Add(i + 2); t.Add(i + 3); }
        }

        public Mesh ToMesh()
        {
            var m = new Mesh();
            m.indexFormat = UnityEngine.Rendering.IndexFormat.UInt32;
            m.SetVertices(v); m.SetNormals(n); m.SetUVs(0, uv); m.SetTriangles(t, 0);
            m.RecalculateBounds();
            return m;
        }
    }

    // ---------------- Public API ----------------
    public void Build(int trackIndex)
    {
        Generate(trackIndex);
        BuildGround();
        BuildRoad();
        BuildCurbs();
        BuildWalls();
        BuildStartLine();
        BuildWaypoints();
        BuildCheckpoints();
        BuildScenery();
    }

    public void GetGridSlot(int slot, out Vector3 pos, out Quaternion rot)
    {
        int n = centers.Length;
        int row = slot / 2, col = slot % 2;
        int back = Mathf.RoundToInt((7f + row * 9f) / spacing);
        int idx = ((-back) % n + n) % n;
        float side = (col == 0 ? -1f : 1f) * width * 0.22f;
        pos = centers[idx] + rights[idx] * side + Vector3.up * 0.6f;
        rot = Quaternion.LookRotation(tangents[idx], Vector3.up);
    }

    // ---------------- Generation ----------------
    void Generate(int track)
    {
        rnd = new System.Random(1234 + track * 777);
        R = new float[] { 190f, 230f, 275f }[Mathf.Clamp(track, 0, 2)];
        stretch = new float[] { 1.35f, 1.2f, 1.45f }[Mathf.Clamp(track, 0, 2)];
        float k = 0.85f + 0.15f * track;
        float p2 = (float)rnd.NextDouble() * 6.28f, p3 = (float)rnd.NextDouble() * 6.28f, p5 = (float)rnd.NextDouble() * 6.28f;

        int n = sampleCount;
        centers = new Vector3[n]; tangents = new Vector3[n]; rights = new Vector3[n];
        for (int i = 0; i < n; i++)
        {
            float th = 2f * Mathf.PI * i / n;
            float r = R * (1f + 0.20f * k * Mathf.Sin(2f * th + p2) + 0.12f * k * Mathf.Sin(3f * th + p3) + 0.045f * k * Mathf.Sin(5f * th + p5));
            centers[i] = new Vector3(r * Mathf.Cos(th) * stretch, 0f, r * Mathf.Sin(th));
        }
        Length = 0f;
        for (int i = 0; i < n; i++)
        {
            tangents[i] = (centers[(i + 1) % n] - centers[(i - 1 + n) % n]).normalized;
            rights[i] = Vector3.Cross(Vector3.up, tangents[i]).normalized;
            Length += Vector3.Distance(centers[i], centers[(i + 1) % n]);
        }
        spacing = Length / n;
    }

    GameObject MakeMeshObject(string name, Mesh mesh, Material mat, bool collider, bool offRoad, float friction = -1f)
    {
        var go = new GameObject(name);
        go.transform.SetParent(transform, false);
        go.AddComponent<MeshFilter>().sharedMesh = mesh;
        go.AddComponent<MeshRenderer>().sharedMaterial = mat;
        if (collider)
        {
            var mc = go.AddComponent<MeshCollider>();
            mc.sharedMesh = mesh;
            if (friction >= 0f) mc.sharedMaterial = PhysUtil.Make(friction, 0.1f);
            go.AddComponent<Surface>().offRoad = offRoad;
        }
        return go;
    }

    void BuildGround()
    {
        var g = GameObject.CreatePrimitive(PrimitiveType.Cube);
        g.name = "Ground";
        g.transform.SetParent(transform, false);
        g.transform.position = new Vector3(0f, -0.54f, 0f);
        g.transform.localScale = new Vector3(4000f, 1f, 4000f);
        g.GetComponent<Renderer>().sharedMaterial = MaterialUtil.Textured(MaterialUtil.Grass(), new Vector2(500f, 500f), 0f, 0.1f);
        g.AddComponent<Surface>().offRoad = true;
    }

    void BuildRoad()
    {
        var m = new MeshData(); int n = centers.Length; float dist = 0f; float hw = width * 0.5f;
        for (int i = 0; i < n; i++)
        {
            int j = (i + 1) % n;
            float seg = Vector3.Distance(centers[i], centers[j]);
            float v0 = dist / 12f, v1 = (dist + seg) / 12f; dist += seg;
            m.Quad(centers[i] - rights[i] * hw, centers[i] + rights[i] * hw, centers[j] - rights[j] * hw, centers[j] + rights[j] * hw,
                   new Vector2(0, v0), new Vector2(1, v0), new Vector2(0, v1), new Vector2(1, v1), Vector3.up);
        }
        var mat = MaterialUtil.Textured(MaterialUtil.Asphalt(), Vector2.one, 0f, 0.35f);
        MakeMeshObject("Road", m.ToMesh(), mat, true, false);
    }

    void BuildCurbs()
    {
        var m = new MeshData(); int n = centers.Length; float hw = width * 0.5f;
        for (int side = -1; side <= 1; side += 2)
        {
            float dist = 0f;
            for (int i = 0; i < n; i++)
            {
                int j = (i + 1) % n;
                float seg = Vector3.Distance(centers[i], centers[j]);
                float v0 = dist / 3f, v1 = (dist + seg) / 3f; dist += seg;
                Vector3 e0 = centers[i] + rights[i] * side * hw + Vector3.up * 0.03f;
                Vector3 o0 = centers[i] + rights[i] * side * (hw + curbWidth) + Vector3.up * 0.03f;
                Vector3 e1 = centers[j] + rights[j] * side * hw + Vector3.up * 0.03f;
                Vector3 o1 = centers[j] + rights[j] * side * (hw + curbWidth) + Vector3.up * 0.03f;
                m.Quad(e0, o0, e1, o1, new Vector2(0, v0), new Vector2(1, v0), new Vector2(0, v1), new Vector2(1, v1), Vector3.up);
            }
        }
        var mat = MaterialUtil.Textured(MaterialUtil.RedWhite(), Vector2.one, 0f, 0.3f);
        MakeMeshObject("Curbs", m.ToMesh(), mat, true, false);
    }

    void BuildWalls()
    {
        var m = new MeshData(); int n = centers.Length; float o = WallOffset, th = 0.6f, h = wallHeight;
        for (int side = -1; side <= 1; side += 2)
        {
            float dist = 0f;
            for (int i = 0; i < n; i++)
            {
                int j = (i + 1) % n;
                float seg = Vector3.Distance(centers[i], centers[j]);
                float v0 = dist / 3f, v1 = (dist + seg) / 3f; dist += seg;
                Vector3 inI0 = centers[i] + rights[i] * side * o, inI1 = centers[j] + rights[j] * side * o;
                Vector3 outI0 = centers[i] + rights[i] * side * (o + th), outI1 = centers[j] + rights[j] * side * (o + th);
                Vector3 up = Vector3.up * h;
                // mặt trong (hướng vào đường)
                m.Quad(inI0, inI0 + up, inI1, inI1 + up, new Vector2(0, v0), new Vector2(1, v0), new Vector2(0, v1), new Vector2(1, v1), -side * rights[i]);
                // mặt trên
                m.Quad(inI0 + up, outI0 + up, inI1 + up, outI1 + up, new Vector2(0, v0), new Vector2(1, v0), new Vector2(0, v1), new Vector2(1, v1), Vector3.up);
                // mặt ngoài
                m.Quad(outI0, outI0 + up, outI1, outI1 + up, new Vector2(0, v0), new Vector2(1, v0), new Vector2(0, v1), new Vector2(1, v1), side * rights[i]);
            }
        }
        var mat = MaterialUtil.Textured(MaterialUtil.RedWhite(), Vector2.one, 0f, 0.2f);
        MakeMeshObject("Walls", m.ToMesh(), mat, true, false, 0.05f);
    }

    GameObject Prim(PrimitiveType type, string name, Transform parent, Vector3 pos, Vector3 scale, Material mat, bool keepCollider)
    {
        var go = GameObject.CreatePrimitive(type);
        go.name = name;
        go.transform.SetParent(parent, false);
        go.transform.position = pos; go.transform.localScale = scale;
        go.GetComponent<Renderer>().sharedMaterial = mat;
        if (!keepCollider) { var c = go.GetComponent<Collider>(); if (c) Destroy(c); }
        return go;
    }

    static void SetLayer(GameObject go, int layer)
    {
        go.layer = layer;
        foreach (Transform t in go.transform) SetLayer(t.gameObject, layer);
    }

    void BuildStartLine()
    {
        var root = new GameObject("StartLine").transform; root.SetParent(transform, false);
        Vector3 p = centers[0], tan = tangents[0], right = rights[0];
        Quaternion rot = Quaternion.LookRotation(tan, Vector3.up);

        var line = Prim(PrimitiveType.Cube, "Line", root, p + Vector3.up * 0.02f, new Vector3(width, 0.02f, 3f), MaterialUtil.Textured(MaterialUtil.Checker(), new Vector2(2f, 0.5f), 0f, 0.3f), false);
        line.transform.rotation = rot;

        var dark = MaterialUtil.Create(new Color(0.08f, 0.08f, 0.1f), 0.4f, 0.5f);
        var red = MaterialUtil.Create(new Color(0.8f, 0.05f, 0.05f), 0.3f, 0.6f);
        float off = WallOffset + 1.6f;
        var pl = Prim(PrimitiveType.Cube, "PillarL", root, p - right * off + Vector3.up * 5f, new Vector3(1.2f, 10f, 1.2f), red, true); pl.transform.rotation = rot;
        var pr = Prim(PrimitiveType.Cube, "PillarR", root, p + right * off + Vector3.up * 5f, new Vector3(1.2f, 10f, 1.2f), red, true); pr.transform.rotation = rot;
        var beam = Prim(PrimitiveType.Cube, "Beam", root, p + Vector3.up * 10.2f, new Vector3(off * 2f + 1.2f, 1.8f, 1.2f), dark, false); beam.transform.rotation = rot;

        var tmGo = new GameObject("StartText");
        tmGo.transform.SetParent(root, false);
        tmGo.transform.position = p + Vector3.up * 10.2f - tan * 0.65f;
        tmGo.transform.rotation = rot;
        var tm = tmGo.AddComponent<TextMesh>();
        tm.text = "START / FINISH"; tm.font = UIKit.Font; tm.fontSize = 120; tm.characterSize = 0.12f;
        tm.anchor = TextAnchor.MiddleCenter; tm.alignment = TextAlignment.Center; tm.color = Color.white;
        tmGo.GetComponent<MeshRenderer>().sharedMaterial = UIKit.Font.material;

        // Khán đài
        var stand = new GameObject("Grandstand").transform; stand.SetParent(root, false);
        var crowd = MaterialUtil.Textured(MaterialUtil.Crowd(), new Vector2(8f, 8f), 0f, 0.1f);
        Vector3 basePos = p + right * (WallOffset + 16f);
        Quaternion alongTrack = Quaternion.LookRotation(tan, Vector3.up);
        for (int k = 0; k < 5; k++)
        {
            float h = 1.2f * (k + 1);
            Vector3 pos = basePos + right * (k * 2.4f) + Vector3.up * (h * 0.5f);
            var step = Prim(PrimitiveType.Cube, "Step" + k, stand, pos, new Vector3(2.4f, h, 60f), crowd, true);
            step.transform.rotation = alongTrack;
        }
        SetLayer(stand.gameObject, 30);
        SetLayer(root.gameObject, 30);
        line.layer = 0;
    }

    void BuildWaypoints()
    {
        var go = new GameObject("Circuit"); go.transform.SetParent(transform, false);
        circuit = go.AddComponent<WaypointCircuit>();
        circuit.width = width;
        var list = new List<Vector3>();
        for (int i = 0; i < centers.Length; i += waypointStep) list.Add(centers[i]);
        circuit.points = list.ToArray();
    }

    void BuildCheckpoints()
    {
        int n = centers.Length, cc = Mathf.Max(8, checkpointCount);
        checkpoints = new Checkpoint[cc];
        var parent = new GameObject("Checkpoints").transform; parent.SetParent(transform, false);
        for (int k = 0; k < cc; k++)
        {
            int idx = k * n / cc;
            var go = new GameObject("Checkpoint_" + k);
            go.transform.SetParent(parent, false);
            go.transform.position = centers[idx] + Vector3.up * 2f;
            go.transform.rotation = Quaternion.LookRotation(tangents[idx], Vector3.up);
            var bc = go.AddComponent<BoxCollider>();
            bc.isTrigger = true;
            bc.size = new Vector3(WallOffset * 2f + 1f, 6f, 3f);
            var cp = go.AddComponent<Checkpoint>();
            cp.index = k;
            checkpoints[k] = cp;
        }
    }

    void BuildScenery()
    {
        var root = new GameObject("Scenery").transform; root.SetParent(transform, false);

        // Đồi ở chân trời
        var hillMat = MaterialUtil.Create(new Color(0.18f, 0.36f, 0.2f), 0f, 0.05f);
        for (int i = 0; i < 18; i++)
        {
            float a = i / 18f * Mathf.PI * 2f + (float)rnd.NextDouble() * 0.2f;
            float dist = 1500f + (float)rnd.NextDouble() * 350f;
            float sx = 350f + (float)rnd.NextDouble() * 350f, sy = 120f + (float)rnd.NextDouble() * 200f;
            var h = Prim(PrimitiveType.Sphere, "Hill", root, new Vector3(Mathf.Cos(a) * dist, -sy * 0.2f, Mathf.Sin(a) * dist), new Vector3(sx, sy, sx), hillMat, false);
            h.layer = 30;
        }

        // Cây
        var trunkMat = MaterialUtil.Create(new Color(0.30f, 0.20f, 0.12f), 0f, 0.1f);
        var leaf = new[]
        {
            MaterialUtil.Create(new Color(0.12f, 0.40f, 0.14f), 0f, 0.15f),
            MaterialUtil.Create(new Color(0.18f, 0.48f, 0.16f), 0f, 0.15f),
            MaterialUtil.Create(new Color(0.30f, 0.50f, 0.12f), 0f, 0.15f)
        };
        var trees = new GameObject("Trees").transform; trees.SetParent(root, false);
        float rx = R * stretch * 1.5f + 220f, rz = R * 1.5f + 220f;
        int placed = 0, tries = 0;
        while (placed < treeCount && tries++ < 4000)
        {
            Vector3 p = new Vector3(((float)rnd.NextDouble() * 2f - 1f) * rx, 0f, ((float)rnd.NextDouble() * 2f - 1f) * rz);
            bool ok = true;
            for (int i = 0; i < centers.Length; i += 4)
            {
                float dx = centers[i].x - p.x, dz = centers[i].z - p.z;
                if (dx * dx + dz * dz < 28f * 28f) { ok = false; break; }
            }
            if (!ok) continue;
            placed++;
            float s = 0.8f + (float)rnd.NextDouble() * 0.9f;
            var m = leaf[rnd.Next(leaf.Length)];
            Prim(PrimitiveType.Cylinder, "Trunk", trees, p + Vector3.up * 2.2f * s, new Vector3(0.5f * s, 2.2f * s, 0.5f * s), trunkMat, true);
            Prim(PrimitiveType.Sphere, "Leaves", trees, p + Vector3.up * 5.6f * s, new Vector3(4.2f * s, 4.6f * s, 4.2f * s), m, false);
            Prim(PrimitiveType.Sphere, "Leaves2", trees, p + Vector3.up * 7.8f * s, new Vector3(3.0f * s, 3.2f * s, 3.0f * s), m, false);
        }
        SetLayer(trees.gameObject, 30);
        SetLayer(root.gameObject, 30);
        StaticBatchingUtility.Combine(trees.gameObject);
    }
}
