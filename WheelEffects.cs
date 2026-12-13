using UnityEngine;

/// <summary>Vệt phanh (skid marks), khói drift, bụi khi ra cỏ, lửa nitro.</summary>
public class WheelEffects : MonoBehaviour
{
    public float slipThreshold = 0.5f;

    CarController car;
    WheelCollider[] wheels;
    TrailRenderer[] trails = new TrailRenderer[4];
    ParticleSystem[] smokes = new ParticleSystem[4];
    ParticleSystem[] flames = new ParticleSystem[2];
    Transform holder;
    Material particleMat;
    static readonly Color smokeCol = new Color(0.85f, 0.85f, 0.85f, 0.5f);
    static readonly Color dustCol = new Color(0.55f, 0.42f, 0.25f, 0.5f);

    void Start()
    {
        car = GetComponent<CarController>();
        wheels = new[] { car.frontLeft, car.frontRight, car.rearLeft, car.rearRight };
        holder = new GameObject(name + "_FX").transform;

        var skidMat = new Material(Shader.Find("Sprites/Default"));
        particleMat = new Material(Shader.Find("Sprites/Default"));
        particleMat.mainTexture = MaterialUtil.SoftCircle();

        for (int i = 0; i < 4; i++)
        {
            var go = new GameObject("Skid" + i);
            go.transform.SetParent(holder, false);
            var tr = go.AddComponent<TrailRenderer>();
            tr.time = 12f; tr.startWidth = 0.25f; tr.endWidth = 0.25f;
            tr.minVertexDistance = 0.25f;
            tr.alignment = LineAlignment.TransformZ;
            tr.material = skidMat;
            tr.startColor = new Color(0.04f, 0.04f, 0.04f, 0.8f);
            tr.endColor = new Color(0.04f, 0.04f, 0.04f, 0f);
            tr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            tr.receiveShadows = false;
            tr.emitting = false;
            trails[i] = tr;

            smokes[i] = MakeSystem(holder, smokeCol, 1.3f, 0.6f, new Vector2(0.8f, 1.6f), -0.03f, 80, false, true);
        }

        // Nitro flames at the exhaust
        for (int i = 0; i < 2; i++)
        {
            var f = MakeSystem(transform, new Color(1f, 0.55f, 0.1f, 0.9f), 0.25f, 7f, new Vector2(0.25f, 0.5f), 0f, 60, true, false);
            f.transform.localPosition = new Vector3(i == 0 ? -0.5f : 0.5f, 0.45f, -2.3f);
            f.transform.localRotation = Quaternion.Euler(0, 180, 0);
            flames[i] = f;
        }
    }

    ParticleSystem MakeSystem(Transform parent, Color color, float life, float speed, Vector2 size, float gravity, int max, bool cone, bool fade)
    {
        var go = new GameObject("PS");
        go.transform.SetParent(parent, false);
        var ps = go.AddComponent<ParticleSystem>();
        var main = ps.main;
        main.loop = true; main.startLifetime = life; main.startSpeed = speed;
        main.startSize = new ParticleSystem.MinMaxCurve(size.x, size.y);
        main.startColor = color; main.gravityModifier = gravity; main.maxParticles = max;
        main.simulationSpace = ParticleSystemSimulationSpace.World;
        var em = ps.emission; em.rateOverTime = 0f;
        var sh = ps.shape;
        if (cone) { sh.shapeType = ParticleSystemShapeType.Cone; sh.angle = 5f; sh.radius = 0.05f; }
        else { sh.shapeType = ParticleSystemShapeType.Sphere; sh.radius = 0.15f; }
        var col = ps.colorOverLifetime; col.enabled = true;
        var g = new Gradient();
        g.SetKeys(new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(cone ? new Color(1f, 0.3f, 0.05f) : Color.white, 1f) },
                  new[] { new GradientAlphaKey(0f, 0f), new GradientAlphaKey(fade ? 0.55f : 1f, 0.15f), new GradientAlphaKey(0f, 1f) });
        col.color = g;
        var sol = ps.sizeOverLifetime; sol.enabled = true;
        sol.size = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.Linear(0f, fade ? 0.5f : 1f, 1f, fade ? 1.8f : 0.2f));
        go.GetComponent<ParticleSystemRenderer>().sharedMaterial = particleMat;
        return ps;
    }

    void LateUpdate()
    {
        if (car == null) return;
        for (int i = 0; i < 4; i++)
        {
            var w = wheels[i];
            WheelHit hit;
            bool g = w.GetGroundHit(out hit);
            Vector3 p = g ? hit.point + Vector3.up * 0.02f : w.transform.position - Vector3.up * w.radius;
            trails[i].transform.SetPositionAndRotation(p, Quaternion.Euler(90f, 0f, 0f));
            smokes[i].transform.position = p;

            float slip = g ? Mathf.Abs(hit.sidewaysSlip) + Mathf.Max(0f, Mathf.Abs(hit.forwardSlip) - 0.6f) : 0f;
            Surface s = null;
            bool off = g && hit.collider != null && hit.collider.TryGetComponent(out s) && s.offRoad;
            bool skid = g && !off && slip > slipThreshold && car.SpeedKmh > 8f;
            trails[i].emitting = skid;

            float rate = 0f;
            if (skid) rate = 28f;
            else if (off && car.SpeedKmh > 25f) rate = Mathf.Clamp(car.SpeedKmh * 0.25f, 0f, 28f);
            var em = smokes[i].emission; em.rateOverTime = rate;
            var main = smokes[i].main; main.startColor = off ? dustCol : smokeCol;
        }
        for (int i = 0; i < 2; i++)
        {
            var em = flames[i].emission; em.rateOverTime = car.NitroActive ? 120f : 0f;
        }
    }

    void OnDestroy() { if (holder != null) Destroy(holder.gameObject); }
}
