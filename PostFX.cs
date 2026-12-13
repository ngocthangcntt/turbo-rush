using UnityEngine;
#if UNITY_PIPELINE_URP
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
#endif

/// <summary>Hậu kỳ (Bloom, Vignette, ACES tonemapping, màu sắc, motion blur) — chỉ hoạt động khi dự án dùng URP.</summary>
public static class PostFX
{
    public static void Setup(Camera cam)
    {
#if UNITY_PIPELINE_URP
        var data = cam.GetUniversalAdditionalCameraData();
        data.renderPostProcessing = true;
        data.antialiasing = AntialiasingMode.SubpixelMorphologicalAntiAliasing;

        var go = new GameObject("Global Post FX");
        var vol = go.AddComponent<Volume>();
        vol.isGlobal = true; vol.priority = 1f;
        var profile = ScriptableObject.CreateInstance<VolumeProfile>();
        vol.sharedProfile = profile;

        var bloom = profile.Add<Bloom>(true);
        bloom.intensity.Override(0.7f); bloom.threshold.Override(1.0f); bloom.scatter.Override(0.6f);
        var vig = profile.Add<Vignette>(true);
        vig.intensity.Override(0.28f); vig.smoothness.Override(0.4f);
        var tm = profile.Add<Tonemapping>(true);
        tm.mode.Override(TonemappingMode.ACES);
        var ca = profile.Add<ColorAdjustments>(true);
        ca.postExposure.Override(0.25f); ca.contrast.Override(14f); ca.saturation.Override(14f);
#if UNITY_2022_2_OR_NEWER
        var mb = profile.Add<MotionBlur>(true);
        mb.intensity.Override(0.2f);
#endif
#endif
    }
}
