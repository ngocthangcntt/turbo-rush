using UnityEngine;

/// <summary>Cài đặt game lưu bằng PlayerPrefs (menu -> race scene).</summary>
public static class GameSettings
{
    public static readonly Color[] CarColors =
    {
        new Color(0.85f, 0.07f, 0.07f), new Color(0.10f, 0.35f, 0.90f), new Color(0.95f, 0.75f, 0.05f),
        new Color(0.10f, 0.75f, 0.30f), new Color(0.95f, 0.40f, 0.05f), new Color(0.90f, 0.90f, 0.93f),
        new Color(0.10f, 0.10f, 0.12f), new Color(0.60f, 0.10f, 0.80f)
    };
    public static readonly string[] ColorNames = { "Red", "Blue", "Yellow", "Green", "Orange", "White", "Black", "Purple" };
    public static readonly string[] TrackNames = { "Green Valley", "Sunset Ring", "Grand Circuit" };
    public static readonly string[] DifficultyNames = { "Easy", "Normal", "Hard" };
    public static readonly int[] LapOptions = { 1, 3, 5, 10 };

    public static int CarColor { get { return PlayerPrefs.GetInt("rg_color", 0); } set { PlayerPrefs.SetInt("rg_color", value); } }
    public static int Laps { get { return PlayerPrefs.GetInt("rg_laps", 3); } set { PlayerPrefs.SetInt("rg_laps", value); } }
    public static int AiCount { get { return PlayerPrefs.GetInt("rg_ai", 5); } set { PlayerPrefs.SetInt("rg_ai", value); } }
    public static int Difficulty { get { return PlayerPrefs.GetInt("rg_diff", 1); } set { PlayerPrefs.SetInt("rg_diff", value); } }
    public static int Track { get { return PlayerPrefs.GetInt("rg_track", 0); } set { PlayerPrefs.SetInt("rg_track", value); } }

    public static Color PlayerColor { get { return CarColors[Mathf.Clamp(CarColor, 0, CarColors.Length - 1)]; } }

    public static float GetBestLap(int track) { return PlayerPrefs.GetFloat("rg_best_" + track, 0f); }
    public static void SetBestLap(int track, float t) { PlayerPrefs.SetFloat("rg_best_" + track, t); PlayerPrefs.Save(); }

    public static string FormatTime(float t, bool dashIfZero = true)
    {
        if (t <= 0f && dashIfZero) return "--:--.--";
        if (t < 0f) t = 0f;
        int m = (int)(t / 60f);
        float s = t - m * 60f;
        return m.ToString("00") + ":" + s.ToString("00.00", System.Globalization.CultureInfo.InvariantCulture);
    }

    public static string Ordinal(int n)
    {
        if (n == 1) return "1st";
        if (n == 2) return "2nd";
        if (n == 3) return "3rd";
        return n + "th";
    }
}
