using System.Collections.Generic;
using UnityEngine;

// 程序化 PBR 贴图库：混凝土 / 灰泥 / 砖 / 木 / 金属 / 沥青 / 草地 / 泥土 / 岩石 / 沙 / 屋瓦 / 集装箱铁皮 / 锈 / 玻璃 / 皮肤 / 迷彩
// 贴图全部由可平铺噪声在运行时生成，配合 COVE/WorldUV 三平面着色器，任意物件都有正确比例的纹理。
public static class Tex
{
    public enum Kind
    {
        Concrete, Plaster, Brick, Wood, Metal, Asphalt,
        Grass, Dirt, Rock, Sand, Tile, Container,
        Rust, Glass, Skin, Camo, Bark, Cloth
    }

    static readonly Dictionary<Kind, Texture2D> _alb = new Dictionary<Kind, Texture2D>();
    static readonly Dictionary<int, Material> _mats = new Dictionary<int, Material>();
    static Texture2D _grime;

    // ------------------------- 材质 -------------------------

    public static Material M(Kind k, Color tint, float scale, float gloss, float metal)
    {
        int key = ((int)k << 24) ^ ((int)(tint.r * 63f) << 18) ^ ((int)(tint.g * 63f) << 12) ^ ((int)(tint.b * 63f) << 6) ^ (int)(scale * 100f) & 0xFFFF;
        Material m;
        if (_mats.TryGetValue(key, out m) && m != null) return m;

        var sh = Kit.WorldUVShader;
        m = sh != null ? new Material(sh) : new Material(Kit.Lit);
        m.mainTexture = A(k);
        m.mainTextureScale = Vector2.one;
        if (m.HasProperty("_Color")) m.SetColor("_Color", tint);
        else m.color = tint;
        if (m.HasProperty("_Scale")) m.SetFloat("_Scale", scale);
        if (m.HasProperty("_Glossiness")) m.SetFloat("_Glossiness", gloss);
        if (m.HasProperty("_Metallic")) m.SetFloat("_Metallic", metal);
        if (m.HasProperty("_DirtTex")) m.SetTexture("_DirtTex", Grime);
        m.enableInstancing = true;
        _mats[key] = m;
        return m;
    }

    public static Material M(Kind k, Color tint)
    {
        float g = 0.18f, mt = 0f, sc = 0.3f;
        if (k == Kind.Metal) { g = 0.42f; mt = 0.75f; sc = 0.35f; }
        else if (k == Kind.Container) { g = 0.3f; mt = 0.55f; sc = 0.22f; }
        else if (k == Kind.Glass) { g = 0.85f; mt = 0.1f; sc = 0.6f; }
        else if (k == Kind.Wood) { g = 0.12f; sc = 0.5f; }
        else if (k == Kind.Sand) { g = 0.08f; sc = 0.06f; }
        else if (k == Kind.Rock) { g = 0.1f; sc = 0.12f; }
        else if (k == Kind.Grass) { g = 0.05f; sc = 0.045f; }
        else if (k == Kind.Dirt) { g = 0.06f; sc = 0.07f; }
        else if (k == Kind.Asphalt) { g = 0.12f; sc = 0.12f; }
        else if (k == Kind.Tile) { g = 0.22f; sc = 0.35f; }
        else if (k == Kind.Rust) { g = 0.12f; mt = 0.2f; sc = 0.25f; }
        return M(k, tint, sc, g, mt);
    }

    // 预生成全部贴图（可放在加载过程里，避免首帧卡顿）
    public static void Warm()
    {
        for (int i = 0; i <= (int)Kind.Cloth; i++) A((Kind)i);
        var g = Grime;
        if (g != null) { }
    }

    public static Texture2D Grime
    {
        get
        {
            if (_grime != null) return _grime;
            int size = 128;
            var px = new Color[size * size];
            for (int y = 0; y < size; y++)
                for (int x = 0; x < size; x++)
                {
                    float u = (x + 0.5f) / size, v = (y + 0.5f) / size;
                    float n = Fbm(u, v, 3, 4, 91);
                    float s = Mathf.Clamp01((n - 0.45f) * 2.4f);
                    px[y * size + x] = new Color(s, s, s, 1f);
                }
            var t = new Texture2D(size, size, TextureFormat.RGBA32, true);
            t.SetPixels(px);
            t.Apply(true, false);
            t.wrapMode = TextureWrapMode.Repeat;
            _grime = t;
            return _grime;
        }
    }

    // ------------------------- 噪声 -------------------------

    static float Hash2(int x, int y, int s)
    {
        int h = x * 374761393 + y * 668265263 + s * 1274126177;
        h = (h ^ (h >> 13)) * 1274126177;
        h = h ^ (h >> 16);
        return (h & 0x7fffffff) / 2147483647f;
    }

    static float VNoise(float u, float v, int period, int seed)
    {
        float x = u * period, y = v * period;
        int xi = Mathf.FloorToInt(x), yi = Mathf.FloorToInt(y);
        float fx = x - xi, fy = y - yi;
        fx = fx * fx * (3f - 2f * fx);
        fy = fy * fy * (3f - 2f * fy);
        int x0 = ((xi % period) + period) % period;
        int y0 = ((yi % period) + period) % period;
        int x1 = (x0 + 1) % period, y1 = (y0 + 1) % period;
        float a = Hash2(x0, y0, seed), b = Hash2(x1, y0, seed);
        float c = Hash2(x0, y1, seed), d = Hash2(x1, y1, seed);
        return Mathf.Lerp(Mathf.Lerp(a, b, fx), Mathf.Lerp(c, d, fx), fy);
    }

    // 供天空等外部使用
    public static float Noise(float u, float v, int period, int oct, int seed) { return Fbm(u, v, period, oct, seed); }

    static float Fbm(float u, float v, int period, int oct, int seed)
    {
        float sum = 0f, amp = 0.5f, tot = 0f;
        int p = period;
        for (int i = 0; i < oct; i++)
        {
            sum += VNoise(u, v, p, seed + i * 977) * amp;
            tot += amp;
            amp *= 0.5f;
            p *= 2;
        }
        return sum / tot;
    }

    static float Cell(float u, float v, int period, int seed)
    {
        return Hash2(((Mathf.FloorToInt(u * period) % period) + period) % period,
                     ((Mathf.FloorToInt(v * period) % period) + period) % period, seed);
    }

    // ------------------------- 贴图生成 -------------------------

    static int SizeOf(Kind k)
    {
        switch (k)
        {
            case Kind.Grass: case Kind.Rock: case Kind.Sand: case Kind.Dirt: return 256;
            case Kind.Skin: case Kind.Grime: return 64;
            default: return 128;
        }
    }

    static Texture2D A(Kind k)
    {
        Texture2D t;
        if (_alb.TryGetValue(k, out t) && t != null) return t;
        int size = SizeOf(k);
        var px = new Color[size * size];
        int seed = 17 + (int)k * 733;
        for (int y = 0; y < size; y++)
        {
            float v = (y + 0.5f) / size;
            for (int x = 0; x < size; x++)
            {
                float u = (x + 0.5f) / size;
                px[y * size + x] = Shade(k, u, v, seed);
            }
        }
        t = new Texture2D(size, size, TextureFormat.RGBA32, true);
        t.SetPixels(px);
        t.Apply(true, false);
        t.wrapMode = TextureWrapMode.Repeat;
        t.filterMode = FilterMode.Trilinear;
        t.anisoLevel = 4;
        _alb[k] = t;
        return t;
    }

    static Color Shade(Kind k, float u, float v, int seed)
    {
        float n1 = Fbm(u, v, 3, 5, seed);
        float n2 = Fbm(u, v, 12, 4, seed + 101);
        float n3 = Fbm(u, v, 40, 2, seed + 211);

        switch (k)
        {
            case Kind.Concrete:
            {
                float g = 0.56f + (n1 - 0.5f) * 0.30f + (n2 - 0.5f) * 0.16f + (n3 - 0.5f) * 0.07f;
                // 模板接缝
                float seam = Mathf.Min(Mathf.Abs(Mathf.Repeat(u * 2f, 1f) - 0.5f), Mathf.Abs(Mathf.Repeat(v * 2f, 1f) - 0.5f));
                if (seam > 0.487f) g *= 0.82f;
                // 气孔
                if (Cell(u, v, 90, seed) > 0.86f) g *= 0.78f;
                return new Color(g, g * 0.99f, g * 0.96f);
            }
            case Kind.Plaster:
            {
                float g = 0.80f + (n1 - 0.5f) * 0.16f + (n2 - 0.5f) * 0.08f;
                // 剥落与水渍
                float peel = Mathf.Clamp01((n1 - 0.62f) * 4f);
                g = Mathf.Lerp(g, g * 0.72f, peel);
                float crack = Mathf.Abs(Fbm(u, v, 6, 4, seed + 55) - 0.5f);
                if (crack < 0.012f) g *= 0.62f;
                return new Color(g, g * 0.985f, g * 0.95f);
            }
            case Kind.Brick:
            {
                float rowH = 1f / 8f;
                int row = Mathf.FloorToInt(v / rowH);
                float ru = Mathf.Repeat(u + (row % 2 == 0 ? 0f : 0.5f), 1f);
                float bx = Mathf.Repeat(ru * 4f, 1f) * rowH; // 砖宽比例
                float mortar = Mathf.Min(Mathf.Min(bx, rowH - bx), Mathf.Min((v - row * rowH), (row + 1) * rowH - v));
                float brickHash = Hash2(row, Mathf.FloorToInt(Mathf.Repeat(ru, 1f) * 4f), seed);
                if (mortar < 0.006f)
                {
                    float m = 0.72f + (n2 - 0.5f) * 0.16f;
                    return new Color(m, m * 0.98f, m * 0.94f);
                }
                float baseR = 0.46f + brickHash * 0.16f + (n2 - 0.5f) * 0.1f;
                return new Color(baseR, baseR * (0.62f + brickHash * 0.12f), baseR * (0.5f + brickHash * 0.1f));
            }
            case Kind.Wood:
            {
                // 竖向板材 + 木纹
                float plank = Mathf.Repeat(u * 4f, 1f);
                bool gap = plank < 0.02f || plank > 0.985f;
                float grain = Mathf.Sin((u * 40f + n1 * 22f) * Mathf.PI) * 0.5f + 0.5f;
                float g = 0.44f + (n1 - 0.5f) * 0.2f + grain * 0.12f + (n3 - 0.5f) * 0.08f;
                float r = g * 1.35f, gg = g * 1.02f, b = g * 0.72f;
                if (gap) { r *= 0.55f; gg *= 0.52f; b *= 0.48f; }
                return new Color(r, gg, b);
            }
            case Kind.Metal:
            {
                float brush = Mathf.PerlinNoise(u * 160f, v * 3f);
                float g = 0.48f + (n1 - 0.5f) * 0.18f + (brush - 0.5f) * 0.16f;
                // 铆钉
                float rx = Mathf.Repeat(u * 8f, 1f), ry = Mathf.Repeat(v * 4f, 1f);
                float rd = Mathf.Sqrt((rx - 0.5f) * (rx - 0.5f) + (ry - 0.5f) * (ry - 0.5f));
                if (rd > 0.30f && rd < 0.40f) g *= 1.16f;
                else if (rd < 0.16f) g *= 0.86f;
                // 锈斑
                float rust = Mathf.Clamp01((n2 - 0.68f) * 4f);
                return Color.Lerp(new Color(g, g, g * 1.02f), new Color(0.42f, 0.24f, 0.14f), rust * 0.7f);
            }
            case Kind.Asphalt:
            {
                float g = 0.16f + (n1 - 0.5f) * 0.07f + (n2 - 0.5f) * 0.06f;
                float stone = Cell(u, v, 70, seed);
                if (stone > 0.80f) g += 0.10f;
                else if (stone < 0.10f) g -= 0.05f;
                // 车辙与裂缝
                float crack = Mathf.Abs(Fbm(u, v, 5, 4, seed + 71) - 0.5f);
                if (crack < 0.008f) g *= 0.6f;
                return new Color(g, g * 0.99f, g * 0.97f);
            }
            case Kind.Grass:
            {
                float clump = Fbm(u, v, 6, 4, seed + 7);
                float blade = Mathf.PerlinNoise(u * 220f, v * 220f);
                float dry = Mathf.Clamp01((Fbm(u, v, 3, 3, seed + 13) - 0.55f) * 2.6f);
                Color green = new Color(0.24f + clump * 0.16f, 0.34f + clump * 0.20f, 0.16f + clump * 0.10f);
                Color straw = new Color(0.50f, 0.46f, 0.26f);
                Color c = Color.Lerp(green, straw, dry * 0.75f);
                float b = 0.86f + blade * 0.28f;
                return new Color(c.r * b, c.g * b, c.b * b);
            }
            case Kind.Dirt:
            {
                float g = 0.40f + (n1 - 0.5f) * 0.16f + (n2 - 0.5f) * 0.10f;
                float stone = Cell(u, v, 60, seed);
                if (stone > 0.88f) g += 0.12f;
                return new Color(g * 1.16f, g * 0.94f, g * 0.68f);
            }
            case Kind.Rock:
            {
                float rid = 1f - Mathf.Abs(Fbm(u, v, 4, 5, seed + 3) * 2f - 1f);
                float g = 0.40f + (n1 - 0.5f) * 0.22f + rid * 0.16f + (n3 - 0.5f) * 0.10f;
                if (rid > 0.86f) g *= 0.66f;
                float moss = Mathf.Clamp01((Fbm(u, v, 3, 3, seed + 19) - 0.58f) * 3f);
                Color rock = new Color(g, g * 0.98f, g * 0.94f);
                return Color.Lerp(rock, new Color(0.28f, 0.34f, 0.22f), moss * 0.55f);
            }
            case Kind.Sand:
            {
                float g = 0.74f + (n1 - 0.5f) * 0.10f + (n2 - 0.5f) * 0.06f;
                float ripple = Mathf.Sin((u * 22f + n1 * 6f) * Mathf.PI) * 0.5f + 0.5f;
                g += ripple * 0.03f;
                float grain = Mathf.PerlinNoise(u * 300f, v * 300f) - 0.5f;
                g += grain * 0.05f;
                return new Color(g * 1.02f, g * 0.90f, g * 0.66f);
            }
            case Kind.Tile:
            {
                float rowH = 1f / 7f;
                int row = Mathf.FloorToInt(v / rowH);
                float ru = Mathf.Repeat(u + (row % 2 == 0 ? 0f : 0.5f) * rowH, 1f);
                float tileW = 1f / 10f;
                float tv = (v - row * rowH) / rowH;
                float tu = Mathf.Repeat(ru, tileW) / tileW;
                float shade = 0.86f + Hash2(row, Mathf.FloorToInt(ru / tileW), seed) * 0.28f;
                shade *= 0.82f + tv * 0.3f;
                if (tu < 0.05f || tv < 0.05f) shade *= 0.55f;
                float r = 0.40f * shade, g = 0.24f * shade, b = 0.20f * shade;
                return new Color(r, g, b);
            }
            case Kind.Container:
            {
                // 竖向瓦楞 + 锈流痕
                float rib = Mathf.Abs(Mathf.Sin(u * Mathf.PI * 26f));
                float g = 0.72f + rib * 0.16f + (n2 - 0.5f) * 0.10f;
                float rust = Mathf.Clamp01((n1 - 0.55f) * 2.2f) * (0.35f + v * 0.65f);
                Color basec = new Color(g, g, g);
                return Color.Lerp(basec, new Color(0.46f, 0.26f, 0.15f), Mathf.Clamp01(rust) * 0.55f);
            }
            case Kind.Rust:
            {
                float g = 0.44f + (n1 - 0.5f) * 0.3f + (n2 - 0.5f) * 0.2f;
                return new Color(g * 1.25f, g * 0.66f, g * 0.36f);
            }
            case Kind.Glass:
            {
                float g = 0.86f + (n2 - 0.5f) * 0.06f;
                float streak = Mathf.Abs(Mathf.Sin((u * 12f + v * 3f) * Mathf.PI)) * 0.04f;
                return new Color(g - streak, g - streak * 0.8f, g, 1f);
            }
            case Kind.Skin:
            {
                float g = 0.68f + (n2 - 0.5f) * 0.06f;
                return new Color(g * 1.06f, g * 0.80f, g * 0.68f);
            }
            case Kind.Camo:
            {
                float a = Fbm(u, v, 5, 3, seed);
                float b = Fbm(u, v, 9, 3, seed + 47);
                Color c = new Color(0.26f, 0.30f, 0.20f);
                if (a > 0.55f) c = new Color(0.34f, 0.30f, 0.20f);
                if (b > 0.58f) c = new Color(0.20f, 0.22f, 0.16f);
                if (a < 0.34f) c = new Color(0.42f, 0.38f, 0.26f);
                float shade = 0.9f + (n3 - 0.5f) * 0.15f;
                return new Color(c.r * shade, c.g * shade, c.b * shade);
            }
            case Kind.Bark:
            {
                float g = 0.34f + (n1 - 0.5f) * 0.14f;
                float stri = Mathf.PerlinNoise(u * 40f, v * 6f);
                g += (stri - 0.5f) * 0.16f;
                if (stri > 0.72f) g *= 0.72f;
                return new Color(g * 1.12f, g * 0.92f, g * 0.72f);
            }
            default:
            {
                float g = 0.7f + (n2 - 0.5f) * 0.1f;
                float weave = (Mathf.Repeat(u * 60f, 1f) < 0.5f ? 1.03f : 0.97f) * (Mathf.Repeat(v * 60f, 1f) < 0.5f ? 1.03f : 0.97f);
                return new Color(g * weave, g * weave, g * weave);
            }
        }
    }
}
