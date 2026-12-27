using System.Collections.Generic;
using UnityEngine;

/// <summary>程序化美术库：运行时生成写实贴图（草地/沥青/沙/岩/混凝土/金属/木纹/瓦/迷彩/皮肤/布料）并缓存材质。</summary>
public static class Art
{
    static readonly Dictionary<string, Material> mats = new Dictionary<string, Material>();
    static readonly Dictionary<string, Texture2D> texs = new Dictionary<string, Texture2D>();

    // ---------------------------------------------------------------- 噪声工具
    static float Fbm(float x, float y, int oct)
    {
        float v = 0f, a = 0.5f, f = 1f;
        for (int i = 0; i < oct; i++)
        {
            v += a * Mathf.PerlinNoise(x * f, y * f);
            f *= 2.07f; a *= 0.5f;
        }
        return v;
    }

    static Texture2D Make(string key, int size, System.Func<float, float, Color> fn, bool repeat = true)
    {
        Texture2D t;
        if (texs.TryGetValue(key, out t) && t != null) return t;
        t = new Texture2D(size, size, TextureFormat.RGBA32, true);
        Color[] px = new Color[size * size];
        for (int y = 0; y < size; y++)
            for (int x = 0; x < size; x++)
                px[y * size + x] = fn(x / (float)size, y / (float)size);
        t.SetPixels(px);
        t.Apply(true);
        t.wrapMode = repeat ? TextureWrapMode.Repeat : TextureWrapMode.Clamp;
        t.filterMode = FilterMode.Trilinear;
        t.anisoLevel = 4;
        texs[key] = t;
        return t;
    }

    /// <summary>优先加载 Resources/Tex 下的真实 PBR 贴图（CC0 扫描素材），缺失时回退程序化贴图。</summary>
    public static Texture2D Real(string name)
    {
        string key = "real_" + name;
        Texture2D t;
        if (texs.TryGetValue(key, out t) && t != null) return t;
        try { t = AssetPack.Tex(name); } catch { t = null; }                       // 资源包里的高清贴图优先
        if (t == null) { try { t = Resources.Load<Texture2D>("Tex/" + name); } catch { t = null; } }
        if (t != null) texs[key] = t;
        return t;
    }

    static Color Mul(Color c, float f) { return new Color(c.r * f, c.g * f, c.b * f, c.a); }

    // ---------------------------------------------------------------- 各类贴图
    public static Texture2D GrassTex()
    {
        var real = Real("grass");
        if (real != null) return real;
        return Make("grass", 256, (u, v) =>
        {
            float n = Fbm(u * 9f, v * 9f, 4);
            float blot = Fbm(u * 2.3f + 5f, v * 2.3f + 9f, 3);
            Color c = Color.Lerp(new Color(0.20f, 0.28f, 0.11f), new Color(0.42f, 0.50f, 0.22f), n);
            c = Color.Lerp(c, new Color(0.30f, 0.35f, 0.14f), blot * 0.55f);
            // 细碎草叶亮斑
            float sp = Mathf.PerlinNoise(u * 90f, v * 90f);
            if (sp > 0.78f) c = Mul(c, 1.28f);
            return c;
        });
    }

    public static Texture2D AsphaltTex()
    {
        var real = Real("road");
        if (real != null) return real;
        return Make("asphalt", 256, (u, v) =>
        {
            float n = Fbm(u * 14f, v * 14f, 4);
            Color c = Color.Lerp(new Color(0.10f, 0.10f, 0.11f), new Color(0.26f, 0.26f, 0.27f), n);
            float g = Mathf.PerlinNoise(u * 120f + 3f, v * 120f + 7f);
            if (g > 0.72f) c = Color.Lerp(c, new Color(0.42f, 0.41f, 0.40f), 0.5f); // 石子
            // 中线
            float center = 1f - Mathf.Clamp01(Mathf.Abs(u - 0.5f) * 40f);
            if (center > 0.4f && Mathf.Repeat(v * 2.2f, 1f) < 0.55f) c = Color.Lerp(c, new Color(0.72f, 0.70f, 0.52f), 0.55f);
            return c;
        });
    }

    public static Texture2D SandTex()
    {
        var real = Real("sand");
        if (real != null) return real;
        return Make("sand", 256, (u, v) =>
        {
            float n = Fbm(u * 16f, v * 16f, 4);
            Color c = Color.Lerp(new Color(0.62f, 0.55f, 0.41f), new Color(0.84f, 0.78f, 0.61f), n);
            float ripple = Mathf.Sin((u * 40f + v * 8f)) * 0.5f + 0.5f;
            c = Mul(c, 0.94f + ripple * 0.10f);
            return c;
        });
    }

    public static Texture2D RockTex()
    {
        var real = Real("rock");
        if (real != null) return real;
        return Make("rock", 256, (u, v) =>
        {
            float n = Fbm(u * 7f, v * 7f, 5);
            float crack = Mathf.Abs(Fbm(u * 18f + 11f, v * 18f + 3f, 3) - 0.5f);
            Color c = Color.Lerp(new Color(0.28f, 0.28f, 0.27f), new Color(0.56f, 0.55f, 0.52f), n);
            if (crack < 0.04f) c = Mul(c, 0.55f);
            return c;
        });
    }

    public static Texture2D ConcreteTex()
    {
        var real = Real("concrete");
        if (real != null) return real;
        return Make("concrete", 256, (u, v) =>
        {
            float n = Fbm(u * 8f, v * 8f, 4);
            Color c = Color.Lerp(new Color(0.50f, 0.49f, 0.46f), new Color(0.78f, 0.76f, 0.71f), n);
            // 污渍
            float dirt = Fbm(u * 3f + 21f, v * 3f + 8f, 3);
            if (dirt > 0.62f) c = Color.Lerp(c, new Color(0.38f, 0.37f, 0.33f), 0.45f);
            // 板缝
            if (Mathf.Repeat(u * 4f, 1f) < 0.012f || Mathf.Repeat(v * 4f, 1f) < 0.012f) c = Mul(c, 0.78f);
            return c;
        });
    }

    public static Texture2D MetalTex()
    {
        var real = Real("metal");
        if (real != null) return real;
        return Make("metal", 256, (u, v) =>
        {
            float brushed = Fbm(u * 3f, v * 140f, 3);
            Color c = Color.Lerp(new Color(0.24f, 0.25f, 0.26f), new Color(0.53f, 0.55f, 0.57f), brushed);
            float rust = Fbm(u * 4f + 40f, v * 4f + 12f, 4);
            if (rust > 0.66f) c = Color.Lerp(c, new Color(0.40f, 0.24f, 0.13f), 0.55f);
            return c;
        });
    }

    public static Texture2D WoodTex()
    {
        var real = Real("wood");
        if (real != null) return real;
        return Make("wood", 256, (u, v) =>
        {
            float grain = Mathf.Sin((v * 26f + Fbm(u * 5f, v * 5f, 3) * 6f) * Mathf.PI) * 0.5f + 0.5f;
            Color c = Color.Lerp(new Color(0.26f, 0.17f, 0.09f), new Color(0.55f, 0.37f, 0.19f), grain);
            float knot = Fbm(u * 6f + 90f, v * 6f + 11f, 3);
            if (knot > 0.74f) c = Mul(c, 0.72f);
            return c;
        });
    }

    public static Texture2D RoofTex()
    {
        return Make("roof", 256, (u, v) =>
        {
            float tile = Mathf.Repeat(v * 12f, 1f);
            float ridge = Mathf.SmoothStep(0f, 1f, Mathf.Abs(tile - 0.5f) * 2f);
            Color c = Color.Lerp(new Color(0.58f, 0.30f, 0.22f), new Color(0.38f, 0.19f, 0.15f), ridge);
            float n = Fbm(u * 10f, v * 10f, 3);
            c = Mul(c, 0.9f + n * 0.2f);
            return c;
        });
    }

    public static Texture2D CamoTex(Color baseCol)
    {
        string key = "camo" + Mathf.RoundToInt(baseCol.r * 9f) + Mathf.RoundToInt(baseCol.g * 9f) + Mathf.RoundToInt(baseCol.b * 9f);
        return Make(key, 128, (u, v) =>
        {
            float a = Fbm(u * 6f, v * 6f, 3);
            float b = Fbm(u * 11f + 30f, v * 11f + 7f, 3);
            Color c = baseCol;
            if (a > 0.58f) c = Color.Lerp(baseCol, new Color(0.24f, 0.22f, 0.16f), 0.75f);
            if (b > 0.63f) c = Color.Lerp(c, new Color(0.47f, 0.42f, 0.28f), 0.6f);
            if (a < 0.34f) c = Mul(c, 0.72f);
            return c;
        });
    }

    public static Texture2D SkinTex()
    {
        return Make("skin", 64, (u, v) =>
        {
            float n = Fbm(u * 30f, v * 30f, 2);
            return Color.Lerp(new Color(0.55f, 0.41f, 0.32f), new Color(0.72f, 0.56f, 0.44f), n);
        });
    }

    public static Texture2D FabricTex(Color c0)
    {
        string key = "fab" + Mathf.RoundToInt(c0.r * 7f) + Mathf.RoundToInt(c0.g * 7f) + Mathf.RoundToInt(c0.b * 7f);
        return Make(key, 64, (u, v) =>
        {
            float weave = (Mathf.Sin(u * 90f) * Mathf.Sin(v * 90f)) * 0.5f + 0.5f;
            float n = Fbm(u * 8f, v * 8f, 3);
            return Mul(Color.Lerp(c0, Mul(c0, 1.25f), n), 0.88f + weave * 0.22f);
        });
    }

    public static Texture2D WaterTex()
    {
        return Make("water", 256, (u, v) =>
        {
            float w = Mathf.Sin(u * 24f + Fbm(u * 4f, v * 4f, 3) * 12f) * 0.5f + 0.5f;
            float w2 = Mathf.Sin(v * 30f + Fbm(u * 3f + 5f, v * 3f + 2f, 3) * 14f) * 0.5f + 0.5f;
            Color deep = new Color(0.05f, 0.15f, 0.22f);
            Color shallow = new Color(0.12f, 0.30f, 0.38f);
            Color c = Color.Lerp(deep, shallow, (w + w2) * 0.5f);
            if (w > 0.94f || w2 > 0.95f) c = Color.Lerp(c, new Color(0.68f, 0.78f, 0.82f), 0.55f);
            return c;
        });
    }

    // ---------------------------------------------------------------- 材质工厂
    public static Material FromTex(string key, Texture2D t, float tile, float gloss = 0.08f, float metal = 0f, bool transparent = false)
    {
        Material m;
        if (mats.TryGetValue(key, out m) && m != null) return m;
        string[] shaders = transparent
            ? new[] { "Standard", "Legacy Shaders/Transparent/Diffuse", "Unlit/Transparent" }
            : MeshUtils.SolidShaders;
        m = MeshUtils.Mat(Color.white, shaders);
        if (m == null) return null;
        try
        {
            m.mainTexture = t;
            m.mainTextureScale = new Vector2(tile, tile);

            // 法线贴图（资源包提供 <surface>_n 时启用，缺失自动跳过）
            try
            {
                string surf = key.StartsWith("m_") ? key.Substring(2) : key;
                var nrm = AssetPack.Normal(surf);
                if (nrm != null && m.HasProperty("_BumpMap"))
                {
                    m.SetTexture("_BumpMap", nrm);
                    m.SetFloat("_BumpScale", 1f);
                    m.EnableKeyword("_NORMALMAP");
                }
            }
            catch { }
            if (m.HasProperty("_Glossiness")) m.SetFloat("_Glossiness", gloss);
            if (m.HasProperty("_Metallic")) m.SetFloat("_Metallic", metal);
            if (m.HasProperty("_Color")) m.color = Color.white;
            if (m.HasProperty("_Mode") && transparent)
            {
                m.SetFloat("_Mode", 3f);
                m.SetInt("_SrcBlend", (int)UnityEngine.Rendering.BlendMode.SrcAlpha);
                m.SetInt("_DstBlend", (int)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
                m.SetInt("_ZWrite", 0);
                m.DisableKeyword("_ALPHATEST_ON");
                m.EnableKeyword("_ALPHABLEND_ON");
                m.renderQueue = 3000;
            }
        }
        catch { }
        mats[key] = m;
        return m;
    }

    public static Material Grass { get { return FromTex("m_grass", GrassTex(), 60f); } }
    public static Material Road { get { return FromTex("m_road", AsphaltTex(), 3f, 0.06f); } }
    public static Material Sand { get { return FromTex("m_sand", SandTex(), 30f); } }
    public static Material Rock { get { return FromTex("m_rock", RockTex(), 12f); } }
    public static Material Concrete { get { return FromTex("m_concrete", ConcreteTex(), 2.4f, 0.12f); } }
    public static Material Metal { get { return FromTex("m_metal", MetalTex(), 2f, 0.42f, 0.6f); } }
    public static Material Wood { get { return FromTex("m_wood", WoodTex(), 2.2f, 0.18f); } }
    public static Material Roof { get { return FromTex("m_roof", RoofTex(), 3f, 0.22f); } }
    public static Material Water { get { return FromTex("m_water", WaterTex(), 40f, 0.85f, 0.2f); } }
    public static Material Skin { get { return FromTex("m_skin", SkinTex(), 1f, 0.25f); } }
    public static Material ClothColor(Color baseCol)
    {
        string key = "m_fab_" + baseCol.ToString();
        return FromTex(key, CamoTex(baseCol), 1.5f, 0.06f);
    }

    /// <summary>给材质实例单独设置贴图缩放（共用材质时慎用）。</summary>
    public static Material CloneWithTile(Material src, float tile)
    {
        if (src == null) return null;
        Material m = new Material(src);
        m.mainTextureScale = new Vector2(tile, tile);
        return m;
    }
}
