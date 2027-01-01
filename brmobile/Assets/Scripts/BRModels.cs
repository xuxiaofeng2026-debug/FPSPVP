using System.Collections.Generic;
using UnityEngine;

namespace BR
{
    /// <summary>程序化贴图与精灵（运行时生成，不依赖外部图片）</summary>
    public static class Tex
    {
        static Texture2D _white, _soft, _disc, _ring, _smoke, _rect, _blob, _streak;
        static Sprite _sWhite, _sDisc, _sRing, _sRect, _sSoft, _sArrow;

        public static Texture2D White { get { if (_white == null) _white = Solid(4, Color.white); return _white; } }
        public static Texture2D Soft { get { if (_soft == null) _soft = MakeRadial(64, 2.2f, 1f); return _soft; } }
        public static Texture2D Disc { get { if (_disc == null) _disc = MakeDisc(96, 1f); return _disc; } }
        public static Texture2D Ring { get { if (_ring == null) _ring = MakeRing(96, 0.86f, 1f); return _ring; } }
        public static Texture2D Smoke { get { if (_smoke == null) _smoke = MakeSmoke(96); return _smoke; } }
        public static Texture2D Rect { get { if (_rect == null) _rect = MakeRounded(64, 14); return _rect; } }
        public static Texture2D Blob { get { if (_blob == null) _blob = MakeRadial(64, 1.6f, 0.75f); return _blob; } }
        public static Texture2D Streak { get { if (_streak == null) _streak = MakeStreak(64, 16); return _streak; } }

        public static Sprite SWhite { get { if (_sWhite == null) _sWhite = ToSprite(White); return _sWhite; } }
        public static Sprite SDisc { get { if (_sDisc == null) _sDisc = ToSprite(Disc); return _sDisc; } }
        public static Sprite SRing { get { if (_sRing == null) _sRing = ToSprite(Ring); return _sRing; } }
        public static Sprite SRect { get { if (_sRect == null) _sRect = ToSprite(Rect); return _sRect; } }
        public static Sprite SSoft { get { if (_sSoft == null) _sSoft = ToSprite(Soft); return _sSoft; } }

        public static Sprite ToSprite(Texture2D t)
        {
            return Sprite.Create(t, new Rect(0, 0, t.width, t.height), new Vector2(0.5f, 0.5f), 100f);
        }

        static Texture2D Solid(int n, Color c)
        {
            var t = new Texture2D(n, n, TextureFormat.RGBA32, false);
            var px = new Color32[n * n];
            Color32 cc = c;
            for (int i = 0; i < px.Length; i++) px[i] = cc;
            t.SetPixels32(px); t.Apply();
            t.wrapMode = TextureWrapMode.Clamp;
            return t;
        }

        // 径向渐变（中心亮，边缘透明）
        static Texture2D MakeRadial(int n, float pow, float alphaMax)
        {
            var t = new Texture2D(n, n, TextureFormat.RGBA32, false);
            var px = new Color32[n * n];
            float h = (n - 1) * 0.5f;
            for (int y = 0; y < n; y++)
                for (int x = 0; x < n; x++)
                {
                    float dx = (x - h) / h, dy = (y - h) / h;
                    float r = Mathf.Sqrt(dx * dx + dy * dy);
                    float a = r >= 1f ? 0f : Mathf.Pow(1f - r, pow) * alphaMax;
                    px[y * n + x] = new Color32(255, 255, 255, (byte)(Mathf.Clamp01(a) * 255f));
                }
            t.SetPixels32(px); t.Apply();
            t.wrapMode = TextureWrapMode.Clamp;
            return t;
        }

        static Texture2D MakeDisc(int n, float fill)
        {
            var t = new Texture2D(n, n, TextureFormat.RGBA32, false);
            var px = new Color32[n * n];
            float h = (n - 1) * 0.5f;
            for (int y = 0; y < n; y++)
                for (int x = 0; x < n; x++)
                {
                    float dx = (x - h) / h, dy = (y - h) / h;
                    float r = Mathf.Sqrt(dx * dx + dy * dy);
                    float a = Mathf.Clamp01((fill - r) * 24f);
                    px[y * n + x] = new Color32(255, 255, 255, (byte)(a * 255f));
                }
            t.SetPixels32(px); t.Apply();
            t.wrapMode = TextureWrapMode.Clamp;
            return t;
        }

        static Texture2D MakeRing(int n, float inner, float outer)
        {
            var t = new Texture2D(n, n, TextureFormat.RGBA32, false);
            var px = new Color32[n * n];
            float h = (n - 1) * 0.5f;
            for (int y = 0; y < n; y++)
                for (int x = 0; x < n; x++)
                {
                    float dx = (x - h) / h, dy = (y - h) / h;
                    float r = Mathf.Sqrt(dx * dx + dy * dy);
                    float a = Mathf.Clamp01((outer - r) * 18f) * Mathf.Clamp01((r - inner) * 18f);
                    px[y * n + x] = new Color32(255, 255, 255, (byte)(a * 255f));
                }
            t.SetPixels32(px); t.Apply();
            t.wrapMode = TextureWrapMode.Clamp;
            return t;
        }

        static Texture2D MakeRounded(int n, int radius)
        {
            var t = new Texture2D(n, n, TextureFormat.RGBA32, false);
            var px = new Color32[n * n];
            for (int y = 0; y < n; y++)
                for (int x = 0; x < n; x++)
                {
                    float fx = Mathf.Min(x, n - 1 - x), fy = Mathf.Min(y, n - 1 - y);
                    float a = 1f;
                    if (fx < radius && fy < radius)
                    {
                        float dx = radius - fx, dy = radius - fy;
                        float d = Mathf.Sqrt(dx * dx + dy * dy);
                        a = Mathf.Clamp01(radius - d + 0.5f);
                    }
                    px[y * n + x] = new Color32(255, 255, 255, (byte)(a * 255f));
                }
            t.SetPixels32(px); t.Apply();
            t.wrapMode = TextureWrapMode.Clamp;
            return t;
        }

        static Texture2D MakeSmoke(int n)
        {
            var t = new Texture2D(n, n, TextureFormat.RGBA32, false);
            var px = new Color32[n * n];
            float h = (n - 1) * 0.5f;
            for (int y = 0; y < n; y++)
                for (int x = 0; x < n; x++)
                {
                    float dx = (x - h) / h, dy = (y - h) / h;
                    float r = Mathf.Sqrt(dx * dx + dy * dy);
                    float n1 = Mathf.PerlinNoise(x * 0.11f + 3f, y * 0.11f + 7f);
                    float n2 = Mathf.PerlinNoise(x * 0.26f + 11f, y * 0.26f + 5f);
                    float puff = Mathf.Clamp01((1f - r) * 1.5f) * (0.55f + 0.45f * (n1 * 0.7f + n2 * 0.3f));
                    float a = Mathf.Clamp01(puff * 1.35f - 0.12f);
                    px[y * n + x] = new Color32(255, 255, 255, (byte)(a * 255f));
                }
            t.SetPixels32(px); t.Apply();
            t.wrapMode = TextureWrapMode.Clamp;
            return t;
        }

        static Texture2D MakeStreak(int w, int h)
        {
            var t = new Texture2D(w, h, TextureFormat.RGBA32, false);
            var px = new Color32[w * h];
            for (int y = 0; y < h; y++)
                for (int x = 0; x < w; x++)
                {
                    float fx = Mathf.Abs((x + 0.5f) / w - 0.5f) * 2f;   // 沿长度方向渐隐
                    float fy = Mathf.Abs((y + 0.5f) / h - 0.5f) * 2f;
                    float a = Mathf.Clamp01(1f - fy) * Mathf.Pow(Mathf.Clamp01(1f - fx), 0.6f);
                    px[y * w + x] = new Color32(255, 255, 255, (byte)(a * 255f));
                }
            t.SetPixels32(px); t.Apply();
            t.wrapMode = TextureWrapMode.Clamp;
            return t;
        }
    }

    /// <summary>材质仓库：模型贴图 / 调色板 / 角色皮肤</summary>
    public static class Mats
    {
        static readonly Dictionary<string, Material> cache = new Dictionary<string, Material>();
        static readonly Dictionary<string, Color> palette = new Dictionary<string, Color>();
        static bool paletteLoaded;
        static Shader _lit, _unlit, _add;

        public static Shader Lit
        {
            get
            {
                if (_lit == null) _lit = Resources.Load<Shader>("Shaders/BRLit");
                if (_lit == null) _lit = Shader.Find("BR/Lit");
                return _lit;
            }
        }
        public static Shader Unlit
        {
            get
            {
                if (_unlit == null) _unlit = Resources.Load<Shader>("Shaders/BRUnlit");
                if (_unlit == null) _unlit = Shader.Find("BR/Unlit");
                return _unlit;
            }
        }
        public static Shader Add
        {
            get
            {
                if (_add == null) _add = Resources.Load<Shader>("Shaders/BRAdd");
                if (_add == null) _add = Shader.Find("BR/Add");
                return _add;
            }
        }

        static void LoadPalette()
        {
            paletteLoaded = true;
            TextAsset ta = Resources.Load<TextAsset>("Models/palette");
            if (ta == null) return;
            string[] lines = ta.text.Split('\n');
            for (int i = 0; i < lines.Length; i++)
            {
                string l = lines[i].Trim();
                if (l.Length == 0) continue;
                string[] p = l.Split('|');
                if (p.Length < 3) continue;
                int rgb = 0;
                try { rgb = System.Convert.ToInt32(p[2], 16); } catch { continue; }
                palette[p[0] + "|" + p[1]] = C.Hex(rgb);
            }
        }

        public static Color PaletteColor(string pack, string matName)
        {
            if (!paletteLoaded) LoadPalette();
            Color c;
            if (palette.TryGetValue(pack + "|" + matName, out c)) return c;
            // 名称关键字兜底
            string n = matName.ToLowerInvariant();
            if (n.Contains("leaf")) return C.Hex(0x4F8F3A);
            if (n.Contains("wood") || n.Contains("bark")) return C.Hex(0x6B4A2F);
            if (n.Contains("rock") || n.Contains("stone")) return C.Hex(0x8B8A84);
            if (n.Contains("metal") || n.Contains("steel")) return C.Hex(0xB8BDC4);
            if (n.Contains("dark")) return C.Hex(0x4A4F57);
            if (n.Contains("red")) return C.Hex(0xC8553A);
            return C.Hex(0xC9C9C9);
        }

        public static Texture2D PackAtlas(string pack)
        {
            if (pack == "survival" || pack == "suburban" || pack == "blaster")
            {
                Texture2D t = Resources.Load<Texture2D>("Models/" + pack + "/colormap");
                if (t != null)
                {
                    t.wrapMode = TextureWrapMode.Clamp;
                    t.filterMode = FilterMode.Point;
                }
                return t;
            }
            return null;
        }

        public static Texture2D Skin(string skinName)
        {
            Texture2D t = Resources.Load<Texture2D>("Models/chars/" + skinName);
            if (t != null)
            {
                t.wrapMode = TextureWrapMode.Clamp;
                t.filterMode = FilterMode.Bilinear;
            }
            return t;
        }

        /// <summary>按包名+材质名取（并缓存）材质</summary>
        public static Material Get(string pack, string matName, Texture2D texOverride, Color tint)
        {
            string key = pack + "|" + matName + "|" + (texOverride ? texOverride.name : "-") + "|" + ColorUtility.ToHtmlStringRGB(tint);
            Material m;
            if (cache.TryGetValue(key, out m) && m != null) return m;

            m = new Material(Lit);
            Texture2D tex = texOverride != null ? texOverride : PackAtlas(pack);
            if (tex != null && (pack == "survival" || pack == "suburban" || pack == "blaster"))
            {
                m.mainTexture = tex;
                m.SetColor("_Color", tint);
            }
            else if (texOverride != null)
            {
                m.mainTexture = tex;
                m.SetColor("_Color", tint);
            }
            else
            {
                m.mainTexture = Tex.White;
                m.SetColor("_Color", PaletteColor(pack, matName) * tint);
            }
            cache[key] = m;
            return m;
        }
    }

    /// <summary>模型库：从 Resources 读取拉取的 FBX，并统一替换材质</summary>
    public static class Models
    {
        static readonly Dictionary<string, GameObject> prefabCache = new Dictionary<string, GameObject>();

        public static GameObject Prefab(string pack, string name)
        {
            string key = pack + "/" + name;
            GameObject p;
            if (prefabCache.TryGetValue(key, out p)) return p;
            p = Resources.Load<GameObject>("Models/" + key);
            prefabCache[key] = p;
            return p;
        }

        /// <summary>实例化模型并修正材质。找不到资源时返回 null。</summary>
        public static GameObject Spawn(string pack, string name)
        {
            GameObject prefab = Prefab(pack, name);
            if (prefab == null) return null;
            GameObject go = Object.Instantiate(prefab);
            go.name = name;
            ApplyMaterials(go, pack);
            return go;
        }

        public static void ApplyMaterials(GameObject go, string pack, Texture2D texOverride = null, Color? tint = null)
        {
            Color t = tint.HasValue ? tint.Value : Color.white;
            Renderer[] rs = go.GetComponentsInChildren<Renderer>(true);
            for (int i = 0; i < rs.Length; i++)
            {
                Renderer r = rs[i];
                r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                r.receiveShadows = false;
                Material[] src = r.sharedMaterials;
                if (src == null || src.Length == 0)
                {
                    r.sharedMaterial = Mats.Get(pack, "default", texOverride, t);
                    continue;
                }
                Material[] dst = new Material[src.Length];
                for (int j = 0; j < src.Length; j++)
                {
                    string mn = src[j] != null ? src[j].name : "default";
                    mn = CleanName(mn);
                    dst[j] = Mats.Get(pack, mn, texOverride, t);
                }
                r.sharedMaterials = dst;
            }
        }

        static string CleanName(string n)
        {
            n = n.Replace(" (Instance)", "");
            if (n.Length > 0) n = char.ToLowerInvariant(n[0]) + n.Substring(1);
            return n;
        }

        public static Bounds BoundsOf(GameObject go)
        {
            Renderer[] rs = go.GetComponentsInChildren<Renderer>();
            if (rs.Length == 0) return new Bounds(Vector3.zero, Vector3.zero);
            Bounds b = rs[0].bounds;
            for (int i = 1; i < rs.Length; i++) b.Encapsulate(rs[i].bounds);
            return b;
        }

        /// <summary>统一缩放到指定高度，脚底落在 y=0，水平居中</summary>
        public static GameObject FitParent(GameObject go, float targetHeight)
        {
            Bounds b = BoundsOf(go);
            float s = b.size.y > 0.0001f ? targetHeight / b.size.y : 1f;
            GameObject parent = new GameObject(go.name);
            go.transform.localScale = Vector3.one * s;
            go.transform.localPosition = new Vector3(-b.center.x * s, -b.min.y * s, -b.center.z * s);
            go.transform.SetParent(parent.transform, false);
            return parent;
        }

        /// <summary>按最大水平边长归一化，底面贴 y=0，水平居中。返回父物体，高度与水平尺寸通过 out 参数输出。</summary>
        public static GameObject FootprintParent(GameObject go, float footprint, out float height)
        {
            Vector3 size;
            return FootprintParent(go, footprint, out height, out size);
        }

        public static GameObject FootprintParent(GameObject go, float footprint, out float height, out Vector3 size)
        {
            Bounds b = BoundsOf(go);
            float maxSide = Mathf.Max(b.size.x, b.size.z, 0.0001f);
            float s = footprint / maxSide;
            GameObject parent = new GameObject(go.name);
            go.transform.localScale = Vector3.one * s;
            go.transform.localPosition = new Vector3(-b.center.x * s, -b.min.y * s, -b.center.z * s);
            go.transform.SetParent(parent.transform, false);
            height = b.size.y * s;
            size = b.size * s;
            return parent;
        }
    }
}
