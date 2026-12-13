using UnityEngine;

/// <summary>Danh sách waypoint khép kín cho AI bám theo.</summary>
public class WaypointCircuit : MonoBehaviour
{
    public Vector3[] points;
    public float width = 16f;

    public int Count { get { return points == null ? 0 : points.Length; } }
    public Vector3 Get(int i) { int n = Count; return points[((i % n) + n) % n]; }
    public int Next(int i) { return (i + 1) % Count; }
    public Vector3 Tangent(int i) { return (Get(i + 1) - Get(i - 1)).normalized; }
    public Vector3 Right(int i) { return Vector3.Cross(Vector3.up, Tangent(i)).normalized; }

    public int Nearest(Vector3 p)
    {
        int best = 0; float bd = float.MaxValue;
        for (int i = 0; i < Count; i++)
        {
            float d = (points[i] - p).sqrMagnitude;
            if (d < bd) { bd = d; best = i; }
        }
        return best;
    }

    void OnDrawGizmos()
    {
        if (points == null) return;
        Gizmos.color = Color.cyan;
        for (int i = 0; i < points.Length; i++)
            Gizmos.DrawLine(points[i] + Vector3.up, points[(i + 1) % points.Length] + Vector3.up);
    }
}
