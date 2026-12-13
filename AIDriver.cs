using UnityEngine;

/// <summary>AI lái bám waypoint: nhìn trước, giảm tốc khi vào cua, tránh xe phía trước, nitro, tự thoát kẹt.</summary>
public class AIDriver : MonoBehaviour
{
    public WaypointCircuit circuit;
    [Range(0.6f, 1.05f)] public float skill = 0.9f;
    public float laneOffset = 0f;
    public bool useNitro = true;

    CarController car;
    RacerProgress progress;
    int idx = -1;
    float stuckTimer, reverseTimer;
    int stuckCount;

    void OnEnable() { idx = -1; }

    static float Flat(Vector3 a, Vector3 b) { a.y = 0; b.y = 0; return Vector3.Distance(a, b); }

    int Advance(int from, float dist)
    {
        int t = from; float acc = 0f; int guard = 0;
        while (acc < dist && guard++ < 60)
        {
            int n = circuit.Next(t);
            acc += Vector3.Distance(circuit.Get(t), circuit.Get(n));
            t = n;
        }
        return t;
    }

    void FixedUpdate()
    {
        if (car == null) { car = GetComponent<CarController>(); progress = GetComponent<RacerProgress>(); }
        if (car == null || circuit == null || circuit.Count == 0) return;
        if (!car.canDrive) { car.SetInput(0f, 0f, false, false); return; }

        float dt = Time.fixedDeltaTime;
        Vector3 pos = transform.position;
        if (idx < 0)
        {
            idx = circuit.Nearest(pos);
            if (Vector3.Dot(circuit.Get(idx) - pos, transform.forward) < 0f) idx = circuit.Next(idx);
        }
        int guard = 0;
        while (guard++ < 8)
        {
            Vector3 to = circuit.Get(idx) - pos; to.y = 0f;
            float d = to.magnitude;
            if (d < 9f || (d < 30f && Vector3.Dot(to, transform.forward) < 0f)) idx = circuit.Next(idx); else break;
        }

        float kmh = car.SpeedKmh;
        float look = 12f + kmh * 0.18f;
        int ti = Advance(idx, look);
        int fi = Advance(ti, look * 1.8f + 15f);
        Vector3 target = circuit.Get(ti) + circuit.Right(ti) * laneOffset;
        Vector3 far = circuit.Get(fi);

        Vector3 local = transform.InverseTransformPoint(target);
        float angle = Mathf.Atan2(local.x, local.z) * Mathf.Rad2Deg;
        float steer = Mathf.Clamp(angle / 30f, -1f, 1f);

        Vector3 d1 = target - pos; d1.y = 0f;
        Vector3 d2 = far - target; d2.y = 0f;
        float corner = Mathf.Clamp01(Mathf.Abs(Vector3.SignedAngle(d1, d2, Vector3.up)) / 55f);

        float topSpeed = car.maxSpeedKmh * skill;
        float cornerSpeed = Mathf.Max(55f, 70f * skill);
        float targetSpeed = Mathf.Lerp(topSpeed, cornerSpeed, corner);
        targetSpeed *= 1f - 0.25f * Mathf.Abs(steer);
        float throttle = Mathf.Clamp((targetSpeed - kmh) / 15f, -1f, 1f);

        // Tránh xe phía trước
        RaycastHit hit;
        Vector3 origin = pos + transform.forward * 2.4f + Vector3.up * 0.6f;
        if (Physics.Raycast(origin, transform.forward, out hit, 16f))
        {
            var other = hit.collider.GetComponentInParent<CarController>();
            if (other != null && other != car)
            {
                float side = Vector3.Dot(hit.point - pos, transform.right);
                steer += side > 0f ? -0.45f : 0.45f;
                if (kmh > other.SpeedKmh + 10f && hit.distance < 9f) throttle = Mathf.Min(throttle, -0.2f);
            }
        }

        bool nitro = useNitro && corner < 0.12f && car.Nitro > 50f && kmh < topSpeed * 0.97f;

        // Kẹt -> lùi
        if (kmh < 4f && reverseTimer <= 0f) stuckTimer += dt; else if (kmh > 8f) { stuckTimer = 0f; stuckCount = 0; }
        if (stuckTimer > 2f)
        {
            stuckTimer = 0f; reverseTimer = 1.4f; stuckCount++;
            if (stuckCount >= 3 && progress != null) { progress.Respawn(); stuckCount = 0; idx = -1; }
        }
        if (reverseTimer > 0f) { reverseTimer -= dt; throttle = -1f; steer = -steer; nitro = false; }

        car.SetInput(throttle, Mathf.Clamp(steer, -1f, 1f), false, nitro);
    }
}
