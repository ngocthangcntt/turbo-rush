using UnityEngine;
using UnityEngine.Rendering;
#if UNITY_6000_0_OR_NEWER
using PhysMat = UnityEngine.PhysicsMaterial;
#else
using PhysMat = UnityEngine.PhysicMaterial;
#endif

/// <summary>Tạo material tự động tương thích Built-in / URP và texture procedural (không cần asset).</summary>
public static class MaterialUtil
{
    static Shader litShader;

    static Shader GetLit()
    {
        if (litShader != null) return litShader;
        var rp = GraphicsSettings.currentRenderPipeline;
        if (rp != null && rp.defaultMaterial != null) litShader = rp.defaultMaterial.shader;
        if (litShader == null) litShader = Shader.Find("Standard");
        if (litShader == null) litShader = Shader.Find("Universal Render Pipeline/Lit");
        return litShader;
    }

    public static Material Create(Color c, float metallic = 0f, float smoothness = 0.4f)
    {
        var m = new Material(GetLit());
        SetColor(m, c);
        if (m.HasProperty("_Metallic")) m.SetFloat("_Metallic", metallic);
        if (m.HasProperty("_Smoothness")) m.SetFloat("_Smoothness", smoothness);
        if (m.HasProperty("_Glossiness")) m.SetFloat("_Glossiness", smoothness);
        return m;
    }

    public static Material Textured(Texture tex, Vector2 tiling, float metallic = 0f, float smoothness = 0.3f)
    {
        var m = Create(Color.white, metallic, smoothness);
        SetTexture(m, tex, tiling);
        return m;
    }

    public static void SetColor(Material m, Color c)
    {
        if (m.HasProperty("_BaseColor")) m.SetColor("_BaseColor", c);
        if (m.HasProperty("_Color")) m.SetColor("_Color", c);
    }

    public static void SetTexture(Material m, Texture tex, Vector2 tiling)
    {
        if (m.HasProperty("_BaseMap")) { m.SetTexture("_BaseMap", tex); m.SetTextureScale("_BaseMap", tiling); }
        if (m.HasProperty("_MainTex")) { m.SetTexture("_MainTex", tex); m.SetTextureScale("_MainTex", tiling); }
    }

    public static void SetEmission(Material m, Color c)
    {
        m.EnableKeyword("_EMISSION");
        m.globalIlluminationFlags = MaterialGlobalIlluminationFlags.RealtimeEmissive;
        if (m.HasProperty("_EmissionColor")) m.SetColor("_EmissionColor", c);
    }

    // ---------------- Procedural textures ----------------
    static Texture2D Finish(Texture2D t, TextureWrapMode wrap, FilterMode f, int aniso = 4)
    {
        t.wrapMode = wrap; t.filterMode = f; t.anisoLevel = aniso; t.Apply(true);
        return t;
    }

    public static Texture2D Asphalt()
    {
        const int W = 128, H = 256;
        var t = new Texture2D(W, H, TextureFormat.RGBA32, true);
        var px = new Color[W * H];
        for (int y = 0; y < H; y++)
            for (int x = 0; x < W; x++)
            {
                float u = (x + 0.5f) / W, v = (y + 0.5f) / H;
                float n = Mathf.PerlinNoise(x * 0.12f, y * 0.12f) * 0.05f + Random.value * 0.03f;
                float lane = Mathf.Exp(-Mathf.Pow((u - 0.30f) / 0.07f, 2f)) + Mathf.Exp(-Mathf.Pow((u - 0.70f) / 0.07f, 2f));
                float g = 0.19f + n - lane * 0.03f;
                var c = new Color(g, g, g * 1.04f, 1f);
                if (u < 0.035f || u > 0.965f) c = Color.Lerp(c, new Color(0.93f, 0.93f, 0.93f), 0.92f);
                else if (u > 0.488f && u < 0.512f && v < 0.5f) c = Color.Lerp(c, new Color(0.96f, 0.80f, 0.10f), 0.92f);
                px[y * W + x] = c;
            }
        t.SetPixels(px);
        return Finish(t, TextureWrapMode.Repeat, FilterMode.Trilinear, 8);
    }

    public static Texture2D Grass()
    {
        const int S = 64;
        var t = new Texture2D(S, S, TextureFormat.RGBA32, true);
        var px = new Color[S * S];
        for (int i = 0; i < px.Length; i++)
        {
            float k = Random.value;
            px[i] = Color.Lerp(new Color(0.15f, 0.34f, 0.09f), new Color(0.27f, 0.52f, 0.16f), k) * (0.9f + Random.value * 0.2f);
            px[i].a = 1f;
        }
        t.SetPixels(px);
        return Finish(t, TextureWrapMode.Repeat, FilterMode.Bilinear);
    }

    public static Texture2D RedWhite()
    {
        var t = new Texture2D(2, 16, TextureFormat.RGBA32, true);
        var px = new Color[32];
        for (int y = 0; y < 16; y++)
            for (int x = 0; x < 2; x++)
                px[y * 2 + x] = y < 8 ? new Color(0.95f, 0.95f, 0.95f) : new Color(0.85f, 0.08f, 0.08f);
        t.SetPixels(px);
        return Finish(t, TextureWrapMode.Repeat, FilterMode.Bilinear);
    }

    public static Texture2D Checker()
    {
        var t = new Texture2D(8, 8, TextureFormat.RGBA32, false);
        var px = new Color[64];
        for (int y = 0; y < 8; y++)
            for (int x = 0; x < 8; x++)
                px[y * 8 + x] = ((x + y) % 2 == 0) ? Color.white : new Color(0.05f, 0.05f, 0.05f);
        t.SetPixels(px);
        return Finish(t, TextureWrapMode.Repeat, FilterMode.Point);
    }

    public static Texture2D Crowd()
    {
        var t = new Texture2D(64, 16, TextureFormat.RGBA32, true);
        var px = new Color[64 * 16];
        for (int i = 0; i < px.Length; i++)
            px[i] = Random.value < 0.25f ? new Color(0.12f, 0.12f, 0.14f) : Color.HSVToRGB(Random.value, 0.65f, 0.9f);
        t.SetPixels(px);
        return Finish(t, TextureWrapMode.Repeat, FilterMode.Bilinear);
    }

    public static Texture2D SoftCircle()
    {
        const int S = 64;
        var t = new Texture2D(S, S, TextureFormat.RGBA32, false);
        var px = new Color[S * S];
        for (int y = 0; y < S; y++)
            for (int x = 0; x < S; x++)
            {
                float dx = (x - S * 0.5f) / (S * 0.5f), dy = (y - S * 0.5f) / (S * 0.5f);
                float a = Mathf.Clamp01(1f - Mathf.Sqrt(dx * dx + dy * dy));
                px[y * S + x] = new Color(1f, 1f, 1f, a * a);
            }
        t.SetPixels(px);
        return Finish(t, TextureWrapMode.Clamp, FilterMode.Bilinear, 1);
    }
}

public static class PhysUtil
{
    public static PhysMat Make(float friction, float bounce = 0f)
    {
        var m = new PhysMat();
        m.dynamicFriction = friction; m.staticFriction = friction; m.bounciness = bounce;
#if UNITY_6000_0_OR_NEWER
        m.frictionCombine = PhysicsMaterialCombine.Minimum; m.bounceCombine = PhysicsMaterialCombine.Minimum;
#else
        m.frictionCombine = PhysicMaterialCombine.Minimum; m.bounceCombine = PhysicMaterialCombine.Minimum;
#endif
        return m;
    }
}
