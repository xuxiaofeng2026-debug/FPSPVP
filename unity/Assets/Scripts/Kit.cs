using UnityEngine;

// 基础工具：材质、程序化纹理、图元
public static class Kit
{
    static Texture2D _white;
    static Texture2D _circle;
    static Shader _lit;

    public static Texture2D White
    {
        get
        {
            if (_white == null)
            {
                _white = new Texture2D(1, 1, TextureFormat.RGBA32, false);
                _white.SetPixel(0, 0, Color.white);
                _white.Apply();
            }
            return _white;
        }
    }

    public static Texture2D CircleTex
    {
        get
        {
            if (_circle == null) _circle = MakeCircle(128);
            return _circle;
        }
    }

    public static Shader Lit
    {
        get
        {
            if (_lit == null)
            {
                _lit = Shader.Find("Standard");
                if (_lit == null) _lit = Shader.Find("Legacy Shaders/Diffuse");
                if (_lit == null) _lit = Shader.Find("Unlit/Color");
            }
            return _lit;
        }
    }


    static Shader _wuv, _terr, _water;

    // 通过 Resources 里的材质模板拿到自定义着色器，保证打包时被包含
    static Shader LoadShader(string res, string name)
    {
        var m = Resources.Load<Material>(res);
        if (m != null && m.shader != null && m.shader.name != "Standard") return m.shader;
        var s = Shader.Find(name);
        if (s != null) return s;
        return null;
    }

    public static Shader WorldUVShader
    {
        get
        {
            if (_wuv == null) _wuv = LoadShader("WorldUV", "COVE/WorldUV");
            return _wuv;
        }
    }

    public static Shader TerrainShader
    {
        get
        {
            if (_terr == null) _terr = LoadShader("Terrain4", "COVE/Terrain4");
            return _terr;
        }
    }

    public static Shader WaterShader
    {
        get
        {
            if (_water == null) _water = LoadShader("Water", "COVE/Water");
            return _water;
        }
    }

    public static Material Solid(Color c)
    {
        var m = new Material(Lit);
        m.color = c;
        if (m.HasProperty("_Glossiness")) m.SetFloat("_Glossiness", 0.05f);
        if (m.HasProperty("_Metallic")) m.SetFloat("_Metallic", 0f);
        return m;
    }

    static readonly System.Collections.Generic.Dictionary<int, Material> _cache = new System.Collections.Generic.Dictionary<int, Material>();

    // 按颜色缓存材质，避免同类道具各自新材质导致 draw call 爆炸
    public static Material SolidC(Color c)
    {
        int key = ((int)(c.r * 63f) << 18) | ((int)(c.g * 63f) << 12) | ((int)(c.b * 63f) << 6) | (int)(c.a * 63f);
        Material m;
        if (_cache.TryGetValue(key, out m) && m != null) return m;
        m = Solid(c);
        _cache[key] = m;
        return m;
    }

    public static Material Textured(Texture2D t, Color tint, float tiling)
    {
        var m = new Material(Lit);
        m.color = tint;
        m.mainTexture = t;
        m.mainTextureScale = new Vector2(tiling, tiling);
        if (m.HasProperty("_Glossiness")) m.SetFloat("_Glossiness", 0.03f);
        return m;
    }

    static Texture2D MakeCircle(int size)
    {
        var t = new Texture2D(size, size, TextureFormat.RGBA32, false);
        var px = new Color[size * size];
        float r = size * 0.5f - 2f;
        for (int y = 0; y < size; y++)
        {
            for (int x = 0; x < size; x++)
            {
                float dx = x - size * 0.5f + 0.5f;
                float dy = y - size * 0.5f + 0.5f;
                float d = Mathf.Sqrt(dx * dx + dy * dy);
                float a = Mathf.Clamp01((r - d) / 3f);
                px[y * size + x] = new Color(1f, 1f, 1f, a);
            }
        }
        t.SetPixels(px);
        t.Apply();
        t.wrapMode = TextureWrapMode.Clamp;
        return t;
    }

    // 程序化地砖：底色 + 网格线 + 噪点
    public static Texture2D Grid(Color bg, Color line, Color noise, int size = 128, int cell = 32)
    {
        var t = new Texture2D(size, size, TextureFormat.RGBA32, true);
        var px = new Color[size * size];
        for (int y = 0; y < size; y++)
        {
            for (int x = 0; x < size; x++)
            {
                Color c = bg;
                if (x % cell == 0 || y % cell == 0) c = Color.Lerp(bg, line, 0.7f);
                px[y * size + x] = c;
            }
        }
        int n = size * 4;
        for (int i = 0; i < n; i++)
        {
            int x = Random.Range(0, size);
            int y = Random.Range(0, size);
            px[y * size + x] = Color.Lerp(px[y * size + x], noise, 0.25f);
        }
        t.SetPixels(px);
        t.Apply(true);
        t.wrapMode = TextureWrapMode.Repeat;
        t.filterMode = FilterMode.Point;
        return t;
    }

    public static GameObject Cube(Transform parent, Vector3 pos, Vector3 size, Material mat, string name, bool solid)
    {
        var go = GameObject.CreatePrimitive(PrimitiveType.Cube);
        go.name = name;
        go.transform.SetParent(parent, false);
        go.transform.position = pos;
        go.transform.localScale = size;
        var r = go.GetComponent<Renderer>();
        if (r != null) r.sharedMaterial = mat;
        if (!solid)
        {
            var col = go.GetComponent<Collider>();
            if (col != null) Object.Destroy(col);
        }
        return go;
    }

    public static GameObject Sphere(Transform parent, Vector3 pos, float scale, Material mat)
    {
        var go = GameObject.CreatePrimitive(PrimitiveType.Sphere);
        go.transform.SetParent(parent, false);
        go.transform.position = pos;
        go.transform.localScale = Vector3.one * scale;
        var r = go.GetComponent<Renderer>();
        if (r != null) r.sharedMaterial = mat;
        var col = go.GetComponent<Collider>();
        if (col != null) Object.Destroy(col);
        return go;
    }
}
