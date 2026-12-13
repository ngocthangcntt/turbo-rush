#if UNITY_EDITOR
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

/// <summary>Menu Racing/... : tự tạo 2 scene, thêm vào Build Settings, và bật Input Manager.</summary>
public static class RacingSetupMenu
{
    [MenuItem("Racing/1. Create Scenes + Build Settings")]
    public static void CreateScenes()
    {
        Directory.CreateDirectory("Assets/Scenes");
        CreateScene("Assets/Scenes/MainMenu.unity", "MainMenu", typeof(MainMenu));
        CreateScene("Assets/Scenes/Race.unity", "RaceBootstrap", typeof(RaceBootstrap));
        EditorBuildSettings.scenes = new[]
        {
            new EditorBuildSettingsScene("Assets/Scenes/MainMenu.unity", true),
            new EditorBuildSettingsScene("Assets/Scenes/Race.unity", true)
        };
        AssetDatabase.Refresh();
        EditorSceneManager.OpenScene("Assets/Scenes/MainMenu.unity");
        EditorUtility.DisplayDialog("Racing", "Da tao scene MainMenu + Race.\nBam Play de chay thu (neu bao loi Input, chay menu Racing/2).", "OK");
    }

    static void CreateScene(string path, string goName, System.Type comp)
    {
        var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
        var go = new GameObject(goName);
        go.AddComponent(comp);
        EditorSceneManager.SaveScene(scene, path);
    }

    [MenuItem("Racing/2. Fix Input (use Input Manager - Both)")]
    public static void FixInput()
    {
        var assets = AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/ProjectSettings.asset");
        if (assets == null || assets.Length == 0) return;
        var so = new SerializedObject(assets[0]);
        var p = so.FindProperty("activeInputHandler");
        if (p == null) { EditorUtility.DisplayDialog("Racing", "Khong tim thay activeInputHandler. Hay doi thu cong: Project Settings > Player > Active Input Handling = Both.", "OK"); return; }
        p.intValue = 2; // 0 = Old, 1 = New, 2 = Both
        so.ApplyModifiedProperties();
        AssetDatabase.SaveAssets();
        EditorUtility.DisplayDialog("Racing", "Da dat Active Input Handling = Both.\nHay RESTART Unity Editor de ap dung.", "OK");
    }
}
#endif
