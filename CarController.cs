using UnityEngine;

/// <summary>
/// Vật lý xe dùng WheelCollider: động cơ, hộp số giả lập, phanh, phanh tay (drift),
/// nitro, downforce, anti-roll, steer helper, mất bám khi ra cỏ.
/// Người chơi: đọc phím. AI / autopilot: gọi SetInput().
/// </summary>
[RequireComponent(typeof(Rigidbody))]
public class CarController : MonoBehaviour
{
    public enum DriveType { RWD, FWD, AWD }

    [Header("Wheel Colliders")]
    public WheelCollider frontLeft, frontRight, rearLeft, rearRight;
    [Header("Wheel Meshes")]
    public Transform frontLeftMesh, frontRightMesh, rearLeftMesh, rearRightMesh;

    [Header("Body")]
    public float mass = 1300f;
    public Vector3 centerOfMass = new Vector3(0f, 0.4f, 0.05f);

    [Header("Engine")]
    public DriveType driveType = DriveType.RWD;
    public float motorTorque = 1500f;
    public float brakeTorque = 3500f;
    public float handbrakeTorque = 9000f;
    public float maxSpeedKmh = 200f;
    public float reverseMaxKmh = 40f;

    [Header("Steering")]
    public float maxSteerAngle = 32f;
    public float highSpeedSteerAngle = 6f;
    public float steerSpeed = 130f;
    [Range(0f, 1f)] public float steerHelper = 0.6f;

    [Header("Grip")]
    public float forwardGrip = 1.6f;
    public float sidewaysGrip = 2.0f;
    public float handbrakeGripFactor = 0.45f;
    public float offRoadGrip = 0.6f;

    [Header("Stability")]
    public float downforce = 60f;
    public float antiRoll = 6000f;

    [Header("Nitro")]
    public float nitroPower = 1.6f;
    public float nitroSpeedBonus = 1.25f;
    public float nitroDrain = 28f;
    public float nitroRegen = 6f;

    [Header("State")]
    public bool isPlayerControlled = true;
    public bool canDrive = true;
    public Material brakeLightMaterial;

    // ---- Public read-only state ----
    public float SpeedKmh { get; private set; }
    public float ForwardSpeed { get; private set; }
    public int Gear { get; private set; }
    public float Rpm01 { get; private set; }
    public float Nitro { get; private set; }
    public bool NitroActive { get; private set; }
    public float SkidAmount { get; private set; }
    public float OffRoadFactor { get; private set; }
    public float Throttle { get { return throttle; } }
    public Vector3 Velocity { get { return Vel; } }

    Rigidbody rb;
    WheelCollider[] wheels;
    float throttle, steerInput, steerAngle;
    bool handbrake, nitroInput;
    int groundedWheels;
    float oldYaw, rearGripCurrent, lastMul = -1f, lastRear = -1f;
    bool lastBrakeOn;

    Vector3 Vel
    {
#if UNITY_6000_0_OR_NEWER
        get { return rb.linearVelocity; }
        set { rb.linearVelocity = value; }
#else
        get { return rb.velocity; }
        set { rb.velocity = value; }
#endif
    }

    void Awake()
    {
        rb = GetComponent<Rigidbody>();
        rb.mass = mass;
        rb.interpolation = RigidbodyInterpolation.Interpolate;
        rb.collisionDetectionMode = CollisionDetectionMode.Continuous;
#if UNITY_6000_0_OR_NEWER
        rb.linearDamping = 0.03f; rb.angularDamping = 0.4f;
#else
        rb.drag = 0.03f; rb.angularDrag = 0.4f;
#endif
        Nitro = 100f;
        rearGripCurrent = sidewaysGrip;
    }

    void Start()
    {
        wheels = new[] { frontLeft, frontRight, rearLeft, rearRight };
        rb.centerOfMass = centerOfMass;
        oldYaw = transform.eulerAngles.y;
        foreach (var w in wheels) if (w != null) { w.ConfigureVehicleSubsteps(5f, 12, 15); }
        ApplyGrip(1f, sidewaysGrip, true);
    }

    public void SetInput(float thr, float steer, bool hand, bool nitro)
    {
        throttle = Mathf.Clamp(thr, -1f, 1f);
        steerInput = Mathf.Clamp(steer, -1f, 1f);
        handbrake = hand;
        nitroInput = nitro;
    }

    void Update()
    {
        if (isPlayerControlled)
        {
            steerInput = Input.GetAxis("Horizontal");
            if (canDrive)
            {
                throttle = Input.GetAxis("Vertical");
                handbrake = Input.GetKey(KeyCode.Space);
                nitroInput = Input.GetKey(KeyCode.LeftShift) || Input.GetKey(KeyCode.RightShift);
            }
            else { throttle = 0f; handbrake = false; nitroInput = false; }
        }
        SyncWheel(frontLeft, frontLeftMesh); SyncWheel(frontRight, frontRightMesh);
        SyncWheel(rearLeft, rearLeftMesh); SyncWheel(rearRight, rearRightMesh);
        UpdateBrakeLight();
    }

    void FixedUpdate()
    {
        if (wheels == null) return;
        float dt = Time.fixedDeltaTime;
        Vector3 v = Vel;
        ForwardSpeed = Vector3.Dot(v, transform.forward);
        SpeedKmh = v.magnitude * 3.6f;
        float kmh = SpeedKmh;

        SampleWheels();

        // ---- Nitro ----
        NitroActive = nitroInput && canDrive && Nitro > 1f && throttle > 0.1f;
        Nitro = NitroActive ? Mathf.Max(0f, Nitro - nitroDrain * dt) : Mathf.Min(100f, Nitro + nitroRegen * dt);
        float topSpeed = maxSpeedKmh * (NitroActive ? nitroSpeedBonus : 1f);

        // ---- Steering ----
        float speedFactor = Mathf.Clamp01(kmh / (maxSpeedKmh * 0.7f));
        float maxAngle = Mathf.Lerp(maxSteerAngle, highSpeedSteerAngle, speedFactor);
        steerAngle = Mathf.MoveTowards(steerAngle, steerInput * maxAngle, steerSpeed * dt);
        frontLeft.steerAngle = steerAngle;
        frontRight.steerAngle = steerAngle;

        // ---- Motor / brake ----
        float motor = 0f, brake = 0f;
        float t = canDrive ? throttle : 0f;
        if (!canDrive) brake = handbrakeTorque;
        else if (t > 0.01f)
        {
            if (ForwardSpeed < -1f) brake = brakeTorque * t;
            else
            {
                float ratio = Mathf.Clamp01(kmh / topSpeed);
                motor = t * motorTorque * (NitroActive ? nitroPower : 1f) * Mathf.Lerp(1f, 0.2f, ratio * ratio);
                if (kmh >= topSpeed) motor = 0f;
            }
        }
        else if (t < -0.01f)
        {
            if (ForwardSpeed > 1f) brake = brakeTorque * (-t);
            else if (kmh < reverseMaxKmh) motor = t * motorTorque * 0.5f;
        }
        else brake = 150f; // engine brake

        motor *= Mathf.Lerp(1f, 0.55f, OffRoadFactor);

        float fShare = driveType == DriveType.RWD ? 0f : (driveType == DriveType.AWD ? 0.5f : 1f);
        float rShare = driveType == DriveType.FWD ? 0f : (driveType == DriveType.AWD ? 0.5f : 1f);
        frontLeft.motorTorque = frontRight.motorTorque = motor * fShare;
        rearLeft.motorTorque = rearRight.motorTorque = motor * rShare;

        float hb = (handbrake && canDrive) ? handbrakeTorque : 0f;
        frontLeft.brakeTorque = frontRight.brakeTorque = brake;
        rearLeft.brakeTorque = rearRight.brakeTorque = brake * 0.8f + hb;

        // ---- Grip (handbrake drift + off-road) ----
        float rearTarget = (handbrake && canDrive) ? sidewaysGrip * handbrakeGripFactor : sidewaysGrip;
        rearGripCurrent = Mathf.MoveTowards(rearGripCurrent, rearTarget, 8f * dt);
        ApplyGrip(Mathf.Lerp(1f, offRoadGrip, OffRoadFactor), rearGripCurrent, false);

        // ---- Stability ----
        rb.AddForce(-transform.up * downforce * v.magnitude);
        if (OffRoadFactor > 0f) rb.AddForce(-v * OffRoadFactor * 0.25f * rb.mass);
        DoAntiRoll(frontLeft, frontRight);
        DoAntiRoll(rearLeft, rearRight);
        SteerHelper();

        UpdateEngineState(kmh, dt);
    }

    void SampleWheels()
    {
        groundedWheels = 0; float off = 0f, slip = 0f;
        for (int i = 0; i < 4; i++)
        {
            var w = wheels[i];
            if (w == null) continue;
            WheelHit hit;
            if (w.GetGroundHit(out hit))
            {
                groundedWheels++;
                Surface s;
                if (hit.collider != null && hit.collider.TryGetComponent(out s) && s.offRoad) off += 1f;
                float sl = Mathf.Abs(hit.sidewaysSlip) + Mathf.Max(0f, Mathf.Abs(hit.forwardSlip) - 0.6f);
                if (sl > slip) slip = sl;
            }
        }
        OffRoadFactor = off / 4f;
        SkidAmount = slip;
    }

    void ApplyGrip(float mul, float rear, bool force)
    {
        if (!force && Mathf.Abs(mul - lastMul) < 0.01f && Mathf.Abs(rear - lastRear) < 0.01f) return;
        lastMul = mul; lastRear = rear;
        SetWheel(frontLeft, forwardGrip * mul, sidewaysGrip * mul);
        SetWheel(frontRight, forwardGrip * mul, sidewaysGrip * mul);
        SetWheel(rearLeft, forwardGrip * mul, rear * mul);
        SetWheel(rearRight, forwardGrip * mul, rear * mul);
    }

    static void SetWheel(WheelCollider w, float f, float s)
    {
        if (w == null) return;
        var ff = w.forwardFriction; ff.stiffness = f; w.forwardFriction = ff;
        var sf = w.sidewaysFriction; sf.stiffness = s; w.sidewaysFriction = sf;
    }

    void DoAntiRoll(WheelCollider l, WheelCollider r)
    {
        float travelL = 1f, travelR = 1f;
        WheelHit hit;
        bool gl = l.GetGroundHit(out hit);
        if (gl) travelL = (-l.transform.InverseTransformPoint(hit.point).y - l.radius) / l.suspensionDistance;
        bool gr = r.GetGroundHit(out hit);
        if (gr) travelR = (-r.transform.InverseTransformPoint(hit.point).y - r.radius) / r.suspensionDistance;
        float force = (travelL - travelR) * antiRoll;
        if (gl) rb.AddForceAtPosition(l.transform.up * -force, l.transform.position);
        if (gr) rb.AddForceAtPosition(r.transform.up * force, r.transform.position);
    }

    void SteerHelper()
    {
        float y = transform.eulerAngles.y;
        if (groundedWheels >= 3 && steerHelper > 0f && Mathf.Abs(oldYaw - y) < 10f)
        {
            float adj = (y - oldYaw) * steerHelper;
            Vel = Quaternion.AngleAxis(adj, Vector3.up) * Vel;
        }
        oldYaw = y;
    }

    void UpdateEngineState(float kmh, float dt)
    {
        const int gears = 6;
        float span = maxSpeedKmh / gears;
        float target;
        if (ForwardSpeed < -1f) { Gear = -1; target = Mathf.Lerp(0.2f, 0.6f, kmh / reverseMaxKmh); }
        else if (kmh < 2f) { Gear = 0; target = 0.15f + Mathf.Abs(throttle) * 0.45f; }
        else
        {
            Gear = Mathf.Clamp(Mathf.FloorToInt(kmh / span) + 1, 1, gears);
            float frac = Mathf.Clamp01((kmh - (Gear - 1) * span) / span);
            target = Mathf.Lerp(0.40f, 1f, frac);
        }
        Rpm01 = Mathf.Lerp(Rpm01, target, 10f * dt);
    }

    static void SyncWheel(WheelCollider c, Transform m)
    {
        if (c == null || m == null) return;
        Vector3 p; Quaternion q;
        c.GetWorldPose(out p, out q);
        m.SetPositionAndRotation(p, q);
    }

    void UpdateBrakeLight()
    {
        if (brakeLightMaterial == null) return;
        bool on = (throttle < -0.01f && ForwardSpeed > 1f) || handbrake || !canDrive;
        if (on == lastBrakeOn) return;
        lastBrakeOn = on;
        MaterialUtil.SetEmission(brakeLightMaterial, on ? new Color(3.5f, 0.05f, 0.05f) : new Color(0.5f, 0f, 0f));
    }

    /// <summary>Đặt lại xe (respawn) tại vị trí/hướng cho trước.</summary>
    public void ResetTo(Vector3 pos, Quaternion rot)
    {
        Vel = Vector3.zero;
        rb.angularVelocity = Vector3.zero;
        transform.SetPositionAndRotation(pos, rot);
        rb.position = pos; rb.rotation = rot;
        steerAngle = 0f;
        oldYaw = transform.eulerAngles.y;
    }
}
