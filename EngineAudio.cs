using UnityEngine;

/// <summary>Âm thanh động cơ / trượt bánh / nitro / va chạm — tạo hoàn toàn bằng code, không cần file âm thanh.</summary>
public class EngineAudio : MonoBehaviour
{
    CarController car;
    AudioSource engine, skid, boost;
    static AudioClip engineClip, noiseClip, hitClip;

    void Start()
    {
        car = GetComponent<CarController>();
        if (engineClip == null) { engineClip = MakeEngine(); noiseClip = MakeNoise(); hitClip = MakeHit(); }
        bool is2D = car.isPlayerControlled;
        engine = Make(engineClip, 0.4f, is2D);
        skid = Make(noiseClip, 0f, is2D); skid.pitch = 1.3f;
        boost = Make(noiseClip, 0f, is2D); boost.pitch = 0.5f;
    }

    AudioSource Make(AudioClip c, float vol, bool is2D)
    {
        var s = gameObject.AddComponent<AudioSource>();
        s.clip = c; s.loop = true; s.volume = vol; s.playOnAwake = false;
        s.spatialBlend = is2D ? 0f : 1f;
        s.rolloffMode = AudioRolloffMode.Linear;
        s.minDistance = 6f; s.maxDistance = 120f; s.dopplerLevel = 0.3f;
        s.Play();
        return s;
    }

    void Update()
    {
        if (car == null) return;
        engine.pitch = Mathf.Lerp(0.55f, 2.6f, car.Rpm01);
        engine.volume = Mathf.Lerp(0.22f, 0.55f, Mathf.Abs(car.Throttle)) * (car.canDrive ? 1f : 0.8f);
        float sk = car.SpeedKmh > 8f ? Mathf.Clamp01((car.SkidAmount - 0.45f) * 1.6f) : 0f;
        skid.volume = Mathf.Lerp(skid.volume, sk * 0.45f, 12f * Time.deltaTime);
        boost.volume = Mathf.Lerp(boost.volume, car.NitroActive ? 0.35f : 0f, 8f * Time.deltaTime);
    }

    void OnCollisionEnter(Collision c)
    {
        float m = c.relativeVelocity.magnitude;
        if (m > 3f && engine != null) engine.PlayOneShot(hitClip, Mathf.Clamp01(m / 15f));
    }

    static AudioClip MakeEngine()
    {
        const int sr = 44100;
        var d = new float[sr];
        for (int i = 0; i < sr; i++)
        {
            float t = i / (float)sr, s = 0f;
            for (int k = 1; k <= 10; k++) s += Mathf.Sin(2f * Mathf.PI * 80f * k * t + k * 0.7f) / (k * 0.9f);
            s += (Random.value - 0.5f) * 0.25f;
            s = (float)System.Math.Tanh(s * 0.9f) * 0.45f;
            s *= 0.75f + 0.25f * Mathf.Sin(2f * Mathf.PI * 20f * t);
            d[i] = s;
        }
        var c = AudioClip.Create("engine", sr, 1, sr, false); c.SetData(d, 0); return c;
    }

    static AudioClip MakeNoise()
    {
        const int sr = 44100;
        var d = new float[sr]; float y = 0f;
        for (int i = 0; i < sr; i++) { y += 0.3f * ((Random.value * 2f - 1f) - y); d[i] = y * 0.9f; }
        var c = AudioClip.Create("noise", sr, 1, sr, false); c.SetData(d, 0); return c;
    }

    static AudioClip MakeHit()
    {
        const int sr = 44100; int n = (int)(sr * 0.4f);
        var d = new float[n];
        for (int i = 0; i < n; i++)
        {
            float t = i / (float)sr;
            d[i] = ((Random.value * 2f - 1f) * 0.6f + Mathf.Sin(2f * Mathf.PI * 90f * t) * 0.8f) * Mathf.Exp(-t * 9f);
        }
        var c = AudioClip.Create("hit", n, 1, sr, false); c.SetData(d, 0); return c;
    }
}
