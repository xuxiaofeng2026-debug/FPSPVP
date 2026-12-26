using UnityEngine;

// 程序化天空盒：立方体贴图（天顶渐变 + 云层 + 太阳光晕），海岛与沙漠各一套
public static class Sky
{
    static Cubemap[] _cubes = new Cubemap[2];
    static Material[] _mats = new Material[2];

    public static void Setup(MapSpec spec)
    {
        int style = spec.style;
        if (_cubes[style] == null) _cubes[style] = Build(style, 128);
        var sh = Shader.Find("Skybox/Cubemap");
        if (sh == null || _cubes[style] == null) return;
        if (_mats[style] == null)
        {
            var m = new Material(sh);
            m.SetTexture("_Tex", _cubes[style]);
            if (m.HasProperty("_Tint")) m.SetColor("_Tint", new Color(0.5f, 0.5f, 0.5f, 0.5f));
            if (m.HasProperty("_Exposure")) m.SetFloat("_Exposure", 1.15f);
            if (m.HasProperty("_Rotation")) m.SetFloat("_Rotation", 20f);
            _mats[style] = m;
        }
        RenderSettings.skybox = _mats[style];
    }

    static Cubemap Build(int style, int size)
    {
        var cube = new Cubemap(size, TextureFormat.RGBA32, true);
        Color zenith = style == 0 ? new Color(0.19f, 0.38f, 0.66f) : new Color(0.36f, 0.52f, 0.74f);
        Color horizon = style == 0 ? new Color(0.70f, 0.79f, 0.86f) : new Color(0.88f, 0.82f, 0.70f);
        Color below = style == 0 ? new Color(0.30f, 0.33f, 0.30f) : new Color(0.46f, 0.40f, 0.30f);
        Vector3 sun = new Vector3(0.55f, 0.62f, 0.56f).normalized;

        for (int face = 0; face < 6; face++)
        {
            var px = new Color[size * size];
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float u = (x + 0.5f) / size * 2f - 1f;
                    float v = (y + 0.5f) / size * 2f - 1f;
                    Vector3 d;
                    switch (face)
                    {
                        case 0: d = new Vector3(1f, -v, -u); break;
                        case 1: d = new Vector3(-1f, -v, u); break;
                        case 2: d = new Vector3(u, 1f, v); break;
                        case 3: d = new Vector3(u, -1f, -v); break;
                        case 4: d = new Vector3(u, -v, 1f); break;
                        default: d = new Vector3(-u, -v, -1f); break;
                    }
                    d.Normalize();

                    float e = d.y;
                    Color c;
                    if (e >= 0f)
                    {
                        float t = Mathf.Pow(Mathf.Clamp01(e), 0.55f);
                        c = Color.Lerp(horizon, zenith, t);

                        // 云层：把方向投影到平面上采样噪声，越高越稀
                        if (e > 0.02f)
                        {
                            float k = 1f / (e + 0.28f);
                            float cu = d.x * k * 0.35f + 13.2f;
                            float cv = d.z * k * 0.35f + 7.7f;
                            float n = Tex.Noise(cu, cv, 4, 5, 771);
                            float n2 = Tex.Noise(cu * 2.3f, cv * 2.3f, 4, 4, 993);
                            float cloud = Mathf.Clamp01((n * 0.7f + n2 * 0.3f - 0.52f) * 3.4f);
                            cloud *= Mathf.SmoothStep(0f, 0.35f, e);
                            float lit = Mathf.Clamp01(0.75f + 0.45f * Vector3.Dot(d, sun));
                            Color cl = Color.Lerp(new Color(0.62f, 0.64f, 0.68f), new Color(1f, 0.99f, 0.96f), lit);
                            c = Color.Lerp(c, cl, cloud * 0.85f);
                        }

                        float sd = Mathf.Clamp01(Vector3.Dot(d, sun));
                        c += new Color(1f, 0.92f, 0.72f) * Mathf.Pow(sd, 220f) * 1.6f;
                        c += new Color(1f, 0.88f, 0.66f) * Mathf.Pow(sd, 14f) * 0.18f;
                    }
                    else
                    {
                        float t = Mathf.Clamp01(-e * 2.2f);
                        c = Color.Lerp(horizon * 0.92f, below, t);
                    }
                    c.a = 1f;
                    px[y * size + x] = c;
                }
            }
            cube.SetPixels(px, (CubemapFace)face);
        }
        cube.Apply(true, false);
        cube.filterMode = FilterMode.Trilinear;
        return cube;
    }
}
