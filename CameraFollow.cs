using UnityEngine;

/// <summary>Camera đuổi theo xe: 3 chế độ (phím C), FOV tăng theo tốc độ, rung nhẹ khi nitro.</summary>
[RequireComponent(typeof(Camera))]
public class CameraFollow : MonoBehaviour
{
    public CarController car;
    public float distance = 6.5f, height = 2.5f, lookHeight = 1.2f;
    public float followSharpness = 6f, rotSharpness = 5f;
    public float baseFov = 62f, maxFov = 84f;

    Camera cam;
    int mode;               // 0 chase, 1 far, 2 hood
    Vector3 smoothDir;

    void Start()
    {
        cam = GetComponent<Camera>();
        if (car != null)
        {
            smoothDir = Flat(car.transform.forward);
            transform.position = car.transform.position - smoothDir * distance + Vector3.up * height;
        }
    }

    static Vector3 Flat(Vector3 v) { v.y = 0f; return v.sqrMagnitude < 0.0001f ? Vector3.forward : v.normalized; }

    void LateUpdate()
    {
        if (car == null) return;
        if (Input.GetKeyDown(KeyCode.C)) mode = (mode + 1) % 3;
        float dt = Time.deltaTime;
        Transform tr = car.transform;
        float s01 = Mathf.Clamp01(car.SpeedKmh / car.maxSpeedKmh);

        Vector3 dir = Flat(tr.forward);
        Vector3 vel = car.Velocity; vel.y = 0f;
        if (vel.magnitude > 6f && car.ForwardSpeed > 0f) dir = Vector3.Slerp(dir, vel.normalized, 0.35f).normalized;
        smoothDir = Vector3.Slerp(smoothDir, dir, 1f - Mathf.Exp(-rotSharpness * dt));

        Vector3 pos, look;
        float kPos = 1f - Mathf.Exp(-followSharpness * dt);
        if (mode == 2)
        {
            pos = tr.TransformPoint(new Vector3(0f, 1.15f, 0.25f));
            transform.position = pos;
            transform.rotation = Quaternion.Slerp(transform.rotation, tr.rotation, 1f - Mathf.Exp(-14f * dt));
        }
        else
        {
            float mul = mode == 1 ? 1.7f : 1f;
            pos = tr.position - smoothDir * ((distance + s01 * 1.5f) * mul) + Vector3.up * (height * mul);
            pos.y = Mathf.Max(pos.y, 0.7f);
            look = tr.position + Vector3.up * lookHeight + smoothDir * 3f;
            transform.position = Vector3.Lerp(transform.position, pos, kPos);
            var want = Quaternion.LookRotation(look - transform.position, Vector3.up);
            transform.rotation = Quaternion.Slerp(transform.rotation, want, 1f - Mathf.Exp(-10f * dt));
            if (car.NitroActive) transform.position += Random.insideUnitSphere * 0.025f;
        }

        float fov = Mathf.Lerp(baseFov, maxFov, s01 * s01) + (car.NitroActive ? 8f : 0f);
        cam.fieldOfView = Mathf.Lerp(cam.fieldOfView, mode == 2 ? fov + 5f : fov, 3f * dt);
    }
}
