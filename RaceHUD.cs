using System.Text;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.SceneManagement;

/// <summary>HUD đua xe dựng bằng code: tốc độ, số, vòng tua, nitro, vòng/thời gian, hạng, bảng xếp hạng,
/// minimap, đếm ngược, cảnh báo đi ngược chiều, menu tạm dừng và bảng kết quả.</summary>
public class RaceHUD : MonoBehaviour
{
    CarController car; RacerProgress prog; RaceManager rm;
    Text lapText, timeText, bestText, posText, speedText, gearText, countdownText, popupText, wrongText, boardText, hintText, resultText;
    Image rpmFill, nitroFill;
    GameObject pausePanel, resultPanel;
    RenderTexture miniRT; Camera miniCam;
    const float BarW = 420f;
    float popupTimer, boardTimer, resultTimer, hintTimer = 14f;
    bool paused, resultShown;

    public void Init(CarController c, RacerProgress p, RaceManager r)
    {
        car = c; prog = p; rm = r;
        Build();
        rm.LapCompletedEvent += OnLap;
    }

    void Build()
    {
        var canvas = UIKit.CreateCanvas("HUD Canvas", 10);
        var root = canvas.transform;
        Vector2 TL = new Vector2(0, 1), TR = new Vector2(1, 1), TC = new Vector2(0.5f, 1), BR = new Vector2(1, 0),
                BL = new Vector2(0, 0), BC = new Vector2(0.5f, 0), C = new Vector2(0.5f, 0.5f), ML = new Vector2(0, 0.5f);
        Color gold = new Color(1f, 0.85f, 0.15f);

        lapText = UIKit.CreateText(root, "", 52, TL, new Vector2(40, -30), new Vector2(500, 70), TextAnchor.MiddleLeft, Color.white, true);
        timeText = UIKit.CreateText(root, "", 38, TL, new Vector2(40, -100), new Vector2(600, 50), TextAnchor.MiddleLeft);
        bestText = UIKit.CreateText(root, "", 28, TL, new Vector2(40, -150), new Vector2(800, 40), TextAnchor.MiddleLeft, new Color(0.85f, 0.85f, 0.9f));
        posText = UIKit.CreateText(root, "", 80, TR, new Vector2(-40, -25), new Vector2(500, 100), TextAnchor.MiddleRight, gold, true);

        speedText = UIKit.CreateText(root, "0", 130, BR, new Vector2(-190, 80), new Vector2(330, 150), TextAnchor.MiddleRight, Color.white, true);
        UIKit.CreateText(root, "km/h", 38, BR, new Vector2(-60, 100), new Vector2(130, 50), TextAnchor.MiddleLeft, new Color(0.8f, 0.8f, 0.85f));
        gearText = UIKit.CreateText(root, "N", 110, BR, new Vector2(-520, 85), new Vector2(150, 150), TextAnchor.MiddleCenter, gold, true);

        UIKit.CreateImage(root, new Color(0, 0, 0, 0.55f), BR, new Vector2(-480, 50), new Vector2(BarW, 14), new Vector2(0, 0));
        rpmFill = UIKit.CreateImage(root, Color.green, BR, new Vector2(-480, 50), new Vector2(0, 14), new Vector2(0, 0));
        UIKit.CreateImage(root, new Color(0, 0, 0, 0.55f), BR, new Vector2(-480, 24), new Vector2(BarW, 14), new Vector2(0, 0));
        nitroFill = UIKit.CreateImage(root, new Color(0.2f, 0.75f, 1f), BR, new Vector2(-480, 24), new Vector2(BarW, 14), new Vector2(0, 0));
        UIKit.CreateText(root, "RPM", 20, BR, new Vector2(-490, 44), new Vector2(90, 28), TextAnchor.MiddleRight);
        UIKit.CreateText(root, "NITRO", 20, BR, new Vector2(-490, 18), new Vector2(90, 28), TextAnchor.MiddleRight);

        countdownText = UIKit.CreateText(root, "", 220, C, new Vector2(0, 120), new Vector2(900, 300), TextAnchor.MiddleCenter, gold, true);
        popupText = UIKit.CreateText(root, "", 44, TC, new Vector2(0, -40), new Vector2(1200, 70), TextAnchor.MiddleCenter, gold, true);
        wrongText = UIKit.CreateText(root, "", 72, TC, new Vector2(0, -130), new Vector2(900, 90), TextAnchor.MiddleCenter, new Color(1f, 0.2f, 0.2f), true);
        boardText = UIKit.CreateText(root, "", 28, ML, new Vector2(40, 40), new Vector2(420, 330), TextAnchor.MiddleLeft);
        hintText = UIKit.CreateText(root, "W/S or Arrows: drive   A/D: steer   Space: handbrake   Shift: NITRO   C: camera   R: reset car   Esc: pause",
                                    24, BC, new Vector2(0, 14), new Vector2(1500, 36), TextAnchor.MiddleCenter, new Color(1, 1, 1, 0.85f));

        BuildMinimap(root, BL);
        BuildPause(root, C);
        BuildResult(root, C);
    }

    void BuildMinimap(Transform root, Vector2 BL)
    {
        UIKit.CreateImage(root, new Color(0, 0, 0, 0.65f), BL, new Vector2(24, 24), new Vector2(312, 312));
        miniRT = new RenderTexture(512, 512, 16);
        miniRT.Create();
        var go = new GameObject("Minimap Camera");
        miniCam = go.AddComponent<Camera>();
        miniCam.orthographic = true; miniCam.orthographicSize = 110f;
        miniCam.targetTexture = miniRT;
        miniCam.clearFlags = CameraClearFlags.SolidColor;
        miniCam.backgroundColor = new Color(0.07f, 0.17f, 0.07f);
        miniCam.cullingMask = ~(1 << 30);
        miniCam.nearClipPlane = 1f; miniCam.farClipPlane = 400f; miniCam.depth = -10;
        go.transform.rotation = Quaternion.Euler(90f, 0f, 0f);

        var ri = new GameObject("MinimapImage", typeof(RectTransform));
        ri.transform.SetParent(root, false);
        UIKit.Rect(ri, BL, new Vector2(30, 30), new Vector2(300, 300));
        var raw = ri.AddComponent<RawImage>();
        raw.texture = miniRT; raw.raycastTarget = false;
    }

    void BuildPause(Transform root, Vector2 C)
    {
        var p = UIKit.CreatePanel(root, new Color(0, 0, 0, 0.75f));
        pausePanel = p.gameObject;
        UIKit.CreateText(p.transform, "PAUSED", 100, C, new Vector2(0, 230), new Vector2(900, 140), TextAnchor.MiddleCenter, Color.white, true);
        UIKit.CreateButton(p.transform, "RESUME", C, new Vector2(0, 60), new Vector2(520, 100), () => SetPaused(false));
        UIKit.CreateButton(p.transform, "RESTART", C, new Vector2(0, -60), new Vector2(520, 100), Restart);
        UIKit.CreateButton(p.transform, "MAIN MENU", C, new Vector2(0, -180), new Vector2(520, 100), GoMenu);
        pausePanel.SetActive(false);
    }

    void BuildResult(Transform root, Vector2 C)
    {
        var p = UIKit.CreatePanel(root, new Color(0, 0, 0, 0.8f));
        resultPanel = p.gameObject;
        UIKit.CreateText(p.transform, "RACE FINISHED", 100, C, new Vector2(0, 380), new Vector2(1200, 140), TextAnchor.MiddleCenter, new Color(1f, 0.85f, 0.15f), true);
        resultText = UIKit.CreateText(p.transform, "", 40, C, new Vector2(0, 30), new Vector2(1000, 650), TextAnchor.MiddleCenter);
        UIKit.CreateButton(p.transform, "RESTART", C, new Vector2(-300, -400), new Vector2(520, 100), Restart);
        UIKit.CreateButton(p.transform, "MAIN MENU", C, new Vector2(300, -400), new Vector2(520, 100), GoMenu);
        resultPanel.SetActive(false);
    }

    void OnLap(RacerProgress r)
    {
        if (r != prog || r.lapsCompleted >= rm.totalLaps) return;
        bool best = Mathf.Approximately(r.lastLapTime, r.bestLap);
        popupText.text = "LAP " + r.lapsCompleted + " COMPLETE   " + GameSettings.FormatTime(r.lastLapTime) + (best ? "   BEST LAP!" : "");
        popupTimer = 4f;
    }

    void Update()
    {
        if (rm == null || car == null) return;
        if (Input.GetKeyDown(KeyCode.Escape) && !resultShown) SetPaused(!paused);

        lapText.text = "LAP " + Mathf.Min(prog.lapsCompleted + 1, rm.totalLaps) + "/" + rm.totalLaps;
        float t = prog.finished ? prog.finishTime : (rm.State == RaceState.Racing ? rm.RaceTime : 0f);
        timeText.text = "TIME  " + GameSettings.FormatTime(t, false);
        bestText.text = "BEST LAP " + GameSettings.FormatTime(prog.bestLap) + "     RECORD " + GameSettings.FormatTime(GameSettings.GetBestLap(rm.trackIndex));
        posText.text = "POS " + rm.GetPosition(prog) + "/" + rm.racers.Count;

        speedText.text = Mathf.RoundToInt(car.SpeedKmh).ToString();
        gearText.text = car.Gear < 0 ? "R" : (car.Gear == 0 ? "N" : car.Gear.ToString());
        rpmFill.rectTransform.sizeDelta = new Vector2(BarW * car.Rpm01, 14f);
        rpmFill.color = Color.Lerp(Color.green, Color.red, Mathf.InverseLerp(0.6f, 1f, car.Rpm01));
        nitroFill.rectTransform.sizeDelta = new Vector2(BarW * car.Nitro / 100f, 14f);
        nitroFill.color = car.NitroActive ? new Color(0.6f, 0.95f, 1f) : new Color(0.2f, 0.7f, 1f);

        if (rm.State == RaceState.Countdown) countdownText.text = rm.CountdownValue > 3f ? "" : Mathf.CeilToInt(rm.CountdownValue).ToString();
        else countdownText.text = rm.GoTimer > 0f ? "GO!" : "";

        if (popupTimer > 0f) { popupTimer -= Time.unscaledDeltaTime; if (popupTimer <= 0f) popupText.text = ""; }
        wrongText.text = (prog.wrongWay && !prog.finished && ((int)(Time.unscaledTime * 3f) % 2 == 0)) ? "WRONG WAY!" : "";

        boardTimer -= Time.unscaledDeltaTime;
        if (boardTimer <= 0f) { boardTimer = 0.25f; boardText.text = BuildBoard(); }

        if (hintTimer > 0f) { hintTimer -= Time.unscaledDeltaTime; if (hintTimer <= 0f) hintText.text = ""; }

        if (rm.State == RaceState.Finished && !resultShown)
        {
            resultTimer += Time.unscaledDeltaTime;
            if (resultTimer > 2.5f) ShowResult();
        }
    }

    string BuildBoard()
    {
        var sb = new StringBuilder();
        int n = 0;
        foreach (var r in rm.ranking)
        {
            n++;
            string line = n + "  " + r.racerName + (r.finished ? "  [F]" : "");
            sb.AppendLine(r == prog ? "<color=#FFD426><b>" + line + "</b></color>" : line);
        }
        return sb.ToString();
    }

    void ShowResult()
    {
        resultShown = true;
        var sb = new StringBuilder();
        sb.AppendLine("<color=#FFD426><size=60>You finished " + GameSettings.Ordinal(rm.GetPosition(prog)) + "!</size></color>");
        sb.AppendLine("Best lap: " + GameSettings.FormatTime(prog.bestLap) + "     Track record: " + GameSettings.FormatTime(GameSettings.GetBestLap(rm.trackIndex)));
        sb.AppendLine();
        int n = 0;
        foreach (var r in rm.ranking)
        {
            n++;
            string line = n + ".  " + r.racerName + "     " + (r.finished ? GameSettings.FormatTime(r.finishTime) : "racing...");
            sb.AppendLine(r == prog ? "<color=#FFD426><b>" + line + "</b></color>" : line);
        }
        resultText.text = sb.ToString();
        resultPanel.SetActive(true);
    }

    void LateUpdate()
    {
        if (car != null && miniCam != null)
        {
            miniCam.transform.position = car.transform.position + Vector3.up * 150f;
            miniCam.transform.rotation = Quaternion.Euler(90f, car.transform.eulerAngles.y, 0f);
        }
    }

    void SetPaused(bool p)
    {
        paused = p;
        Time.timeScale = p ? 0f : 1f;
        AudioListener.pause = p;
        pausePanel.SetActive(p);
    }

    void Restart()
    {
        Time.timeScale = 1f; AudioListener.pause = false;
        SceneManager.LoadScene(SceneManager.GetActiveScene().name);
    }

    void GoMenu()
    {
        Time.timeScale = 1f; AudioListener.pause = false;
        SceneManager.LoadScene("MainMenu");
    }

    void OnDestroy()
    {
        if (rm != null) rm.LapCompletedEvent -= OnLap;
        if (miniRT != null) miniRT.Release();
        Time.timeScale = 1f;
    }
}
