using UnityEngine;
using UnityEngine.UI;
using UnityEngine.SceneManagement;

/// <summary>Menu chính dựng bằng code: xe xoay 3D, chọn màu xe / đường đua / số vòng / số đối thủ / độ khó.</summary>
public class MainMenu : MonoBehaviour
{
    GameObject carRoot;
    Button trackBtn, colorBtn, lapsBtn, aiBtn, diffBtn;
    Text bestText;

    void Start()
    {
        Time.timeScale = 1f; AudioListener.pause = false;
        BuildScene();
        BuildUI();
        Refresh();
    }

    void BuildScene()
    {
        var camGo = new GameObject("Menu Camera");
        camGo.tag = "MainCamera";
        var cam = camGo.AddComponent<Camera>();
        camGo.AddComponent<AudioListener>();
        cam.clearFlags = CameraClearFlags.SolidColor;
        cam.backgroundColor = new Color(0.03f, 0.04f, 0.08f);
        cam.fieldOfView = 38f;
        camGo.transform.position = new Vector3(3.4f, 1.5f, -6.4f);
        camGo.transform.LookAt(new Vector3(0.6f, 0.7f, 0f));
        PostFX.Setup(cam);

        RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Flat;
        RenderSettings.ambientLight = new Color(0.25f, 0.27f, 0.35f);

        var sun = new GameObject("Light").AddComponent<Light>();
        sun.type = LightType.Directional; sun.intensity = 1.1f; sun.shadows = LightShadows.Soft;
        sun.transform.rotation = Quaternion.Euler(35, -40, 0);
        MakePoint(new Vector3(-4f, 3f, 2f), new Color(1f, 0.25f, 0.2f));
        MakePoint(new Vector3(4f, 3f, 3f), new Color(0.2f, 0.5f, 1f));

        var floor = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
        floor.transform.position = new Vector3(0, -0.05f, 0);
        floor.transform.localScale = new Vector3(9f, 0.05f, 9f);
        Destroy(floor.GetComponent<Collider>());
        floor.GetComponent<Renderer>().sharedMaterial = MaterialUtil.Create(new Color(0.05f, 0.05f, 0.07f), 0.8f, 0.9f);

        RebuildCar();
    }

    static void MakePoint(Vector3 pos, Color c)
    {
        var l = new GameObject("Point").AddComponent<Light>();
        l.type = LightType.Point; l.color = c; l.range = 18f; l.intensity = 2.5f;
        l.transform.position = pos;
    }

    void RebuildCar()
    {
        Quaternion rot = Quaternion.Euler(0, -30, 0);
        if (carRoot != null) { rot = carRoot.transform.rotation; Destroy(carRoot); }
        Transform[] w; Material tail;
        carRoot = CarBuilder.BuildVisual(GameSettings.PlayerColor, out w, out tail, "MenuCar");
        carRoot.transform.rotation = rot;
    }

    void Update()
    {
        if (carRoot != null) carRoot.transform.Rotate(0f, 25f * Time.deltaTime, 0f);
    }

    void BuildUI()
    {
        var root = UIKit.CreateCanvas("Menu Canvas", 5).transform;
        Vector2 TL = new Vector2(0, 1), TR = new Vector2(1, 1), BL = new Vector2(0, 0);
        UIKit.CreateText(root, "TURBO RUSH", 130, TL, new Vector2(80, -50), new Vector2(1000, 160), TextAnchor.MiddleLeft, new Color(1f, 0.85f, 0.15f), true);
        UIKit.CreateText(root, "Unity Racing Game", 40, TL, new Vector2(88, -200), new Vector2(800, 60), TextAnchor.MiddleLeft, new Color(0.8f, 0.85f, 0.95f));

        Vector2 size = new Vector2(620, 92);
        float y = -300f, step = 108f;
        var start = UIKit.CreateButton(root, "START RACE", TL, new Vector2(80, y), size, () => SceneManager.LoadScene("Race"), 46);
        start.GetComponent<Image>().color = new Color(1f, 0.55f, 0.45f);
        trackBtn = UIKit.CreateButton(root, "", TL, new Vector2(80, y - step), size, () => { GameSettings.Track = (GameSettings.Track + 1) % 3; Refresh(); }, 34);
        colorBtn = UIKit.CreateButton(root, "", TL, new Vector2(80, y - step * 2), size, () => { GameSettings.CarColor = (GameSettings.CarColor + 1) % GameSettings.CarColors.Length; RebuildCar(); Refresh(); }, 34);
        lapsBtn = UIKit.CreateButton(root, "", TL, new Vector2(80, y - step * 3), size, () => { CycleLaps(); Refresh(); }, 34);
        aiBtn = UIKit.CreateButton(root, "", TL, new Vector2(80, y - step * 4), size, () => { GameSettings.AiCount = (GameSettings.AiCount + 1) % 8; Refresh(); }, 34);
        diffBtn = UIKit.CreateButton(root, "", TL, new Vector2(80, y - step * 5), size, () => { GameSettings.Difficulty = (GameSettings.Difficulty + 1) % 3; Refresh(); }, 34);
        UIKit.CreateButton(root, "QUIT", TL, new Vector2(80, y - step * 6), size, Quit, 34);

        UIKit.CreateText(root,
            "CONTROLS\n\nW / Up : accelerate\nS / Down : brake / reverse\nA D / Left Right : steer\nSpace : handbrake (drift)\nShift : NITRO\nC : change camera\nR : reset car on track\nEsc : pause",
            34, TR, new Vector2(-80, -80), new Vector2(620, 500), TextAnchor.UpperLeft, new Color(0.9f, 0.92f, 1f));
        bestText = UIKit.CreateText(root, "", 36, BL, new Vector2(80, 40), new Vector2(900, 60), TextAnchor.MiddleLeft, new Color(1f, 0.85f, 0.15f), true);
    }

    static void CycleLaps()
    {
        int idx = System.Array.IndexOf(GameSettings.LapOptions, GameSettings.Laps);
        GameSettings.Laps = GameSettings.LapOptions[(idx + 1) % GameSettings.LapOptions.Length];
    }

    void Refresh()
    {
        SetLabel(trackBtn, "TRACK:  " + GameSettings.TrackNames[GameSettings.Track]);
        SetLabel(colorBtn, "CAR COLOR:  " + GameSettings.ColorNames[GameSettings.CarColor]);
        SetLabel(lapsBtn, "LAPS:  " + GameSettings.Laps);
        SetLabel(aiBtn, "OPPONENTS:  " + GameSettings.AiCount);
        SetLabel(diffBtn, "DIFFICULTY:  " + GameSettings.DifficultyNames[GameSettings.Difficulty]);
        bestText.text = "Track record: " + GameSettings.FormatTime(GameSettings.GetBestLap(GameSettings.Track));
    }

    static void SetLabel(Button b, string s) { b.GetComponentInChildren<Text>().text = s; }

    void Quit()
    {
#if UNITY_EDITOR
        UnityEditor.EditorApplication.isPlaying = false;
#else
        Application.Quit();
#endif
    }
}
