using UnityEngine;
using UnityEngine.Rendering;

/// <summary>
/// Đặt duy nhất component này vào scene "Race" (scene trống). Nó tự dựng: ánh sáng, bầu trời, đường đua,
/// xe người chơi + AI, camera, âm thanh, HUD, minimap và bắt đầu đếm ngược.
/// </summary>
public class RaceBootstrap : MonoBehaviour
{
    static readonly string[] AiNames = { "Viper", "Falcon", "Blaze", "Nova", "Rogue", "Titan", "Comet" };

    void Awake()
    {
        Application.targetFrameRate = 60;
        Time.timeScale = 1f;
        Time.fixedDeltaTime = 1f / 60f;
        AudioListener.pause = false;

        int trackIdx = GameSettings.Track;
        SetupEnvironment(trackIdx);

        var track = new GameObject("Track").AddComponent<ProceduralTrack>();
        track.Build(trackIdx);

        var rm = new GameObject("RaceManager").AddComponent<RaceManager>();
        rm.totalLaps = GameSettings.Laps;
        rm.trackIndex = trackIdx;
        rm.circuit = track.circuit;
        rm.checkpoints = track.checkpoints;

        // Camera
        var camGo = new GameObject("Main Camera");
        camGo.tag = "MainCamera";
        var cam = camGo.AddComponent<Camera>();
        camGo.AddComponent<AudioListener>();
        cam.nearClipPlane = 0.3f; cam.farClipPlane = 3000f;
        cam.cullingMask = ~(1 << 31);
        cam.clearFlags = RenderSettings.skybox != null ? CameraClearFlags.Skybox : CameraClearFlags.SolidColor;
        cam.backgroundColor = RenderSettings.fogColor;
        var follow = camGo.AddComponent<CameraFollow>();

        // Cars
        int ai = Mathf.Clamp(GameSettings.AiCount, 0, 7);
        int total = ai + 1;
        int playerSlot = Mathf.Min(total - 1, 3);
        float[] baseSkill = { 0.78f, 0.88f, 0.97f };
        float diffSkill = baseSkill[Mathf.Clamp(GameSettings.Difficulty, 0, 2)];

        int colorCursor = 0, aiIdx = 0;
        CarController playerCar = null; RacerProgress playerProg = null;
        for (int slot = 0; slot < total; slot++)
        {
            bool isPlayer = slot == playerSlot;
            Color color; string nm;
            if (isPlayer) { color = GameSettings.PlayerColor; nm = "YOU"; }
            else
            {
                if (colorCursor == GameSettings.CarColor) colorCursor++;
                color = GameSettings.CarColors[colorCursor % GameSettings.CarColors.Length]; colorCursor++;
                nm = AiNames[aiIdx % AiNames.Length]; aiIdx++;
            }
            Vector3 pos; Quaternion rot;
            track.GetGridSlot(slot, out pos, out rot);
            var car = CarBuilder.Build(nm, color, pos, rot, isPlayer);
            var prog = car.gameObject.AddComponent<RacerProgress>();
            prog.Initialize(nm, isPlayer);
            car.gameObject.AddComponent<EngineAudio>();
            car.gameObject.AddComponent<WheelEffects>();
            rm.Register(prog);
            AddMinimapMarker(car.transform, color, isPlayer);

            if (isPlayer) { playerCar = car; playerProg = prog; }
            else
            {
                var drv = car.gameObject.AddComponent<AIDriver>();
                drv.circuit = track.circuit;
                drv.skill = Mathf.Clamp(diffSkill + Random.Range(-0.04f, 0.03f), 0.65f, 1.05f);
                drv.laneOffset = Random.Range(-3.5f, 3.5f);
                drv.useNitro = GameSettings.Difficulty >= 1;
            }
        }

        follow.car = playerCar;
        PostFX.Setup(cam);

        var hud = new GameObject("HUD").AddComponent<RaceHUD>();
        hud.Init(playerCar, playerProg, rm);
        rm.StartRace();
    }

    static void AddMinimapMarker(Transform car, Color color, bool big)
    {
        var m = GameObject.CreatePrimitive(PrimitiveType.Sphere);
        m.name = "MinimapMarker";
        Destroy(m.GetComponent<Collider>());
        m.layer = 31;
        m.transform.SetParent(car, false);
        m.transform.localPosition = new Vector3(0f, 60f, 0f);
        float s = big ? 20f : 12f;
        m.transform.localScale = Vector3.one * s;
        var mat = MaterialUtil.Create(big ? new Color(1f, 0.9f, 0.1f) : color, 0f, 0f);
        MaterialUtil.SetEmission(mat, (big ? new Color(1f, 0.9f, 0.1f) : color) * 1.5f);
        m.GetComponent<Renderer>().sharedMaterial = mat;
        m.GetComponent<Renderer>().shadowCastingMode = ShadowCastingMode.Off;
    }

    static void SetupEnvironment(int track)
    {
        // 0 = ban ngày, 1 = hoàng hôn, 2 = nhiều mây
        Vector3[] sunRot = { new Vector3(48, -35, 0), new Vector3(11, -60, 0), new Vector3(60, 20, 0) };
        Color[] sunCol = { new Color(1f, 0.95f, 0.85f), new Color(1f, 0.62f, 0.32f), new Color(0.85f, 0.88f, 0.95f) };
        float[] sunInt = { 1.25f, 1.15f, 0.95f };
        Color[] fog = { new Color(0.72f, 0.82f, 0.92f), new Color(0.95f, 0.65f, 0.45f), new Color(0.62f, 0.67f, 0.72f) };
        Color[] tint = { new Color(0.45f, 0.62f, 0.90f), new Color(0.90f, 0.50f, 0.35f), new Color(0.50f, 0.55f, 0.62f) };
        int k = Mathf.Clamp(track, 0, 2);

        var sunGo = new GameObject("Sun");
        var l = sunGo.AddComponent<Light>();
        l.type = LightType.Directional; l.color = sunCol[k]; l.intensity = sunInt[k];
        l.shadows = LightShadows.Soft; l.shadowStrength = 0.9f;
        sunGo.transform.rotation = Quaternion.Euler(sunRot[k]);
        RenderSettings.sun = l;

        var sh = Shader.Find("Skybox/Procedural");
        if (sh != null)
        {
            var sky = new Material(sh);
            sky.SetColor("_SkyTint", tint[k]);
            sky.SetFloat("_SunSize", 0.05f);
            sky.SetFloat("_AtmosphereThickness", 1.15f);
            RenderSettings.skybox = sky;
            RenderSettings.ambientMode = AmbientMode.Skybox;
        }
        else
        {
            RenderSettings.ambientMode = AmbientMode.Flat;
            RenderSettings.ambientLight = fog[k] * 0.7f;
        }
        RenderSettings.fog = true;
        RenderSettings.fogMode = FogMode.Exponential;
        RenderSettings.fogDensity = 0.0014f;
        RenderSettings.fogColor = fog[k];
        DynamicGI.UpdateEnvironment();
    }
}
