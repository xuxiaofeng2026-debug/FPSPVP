using System.Collections.Generic;
using UnityEngine;

namespace BR
{
    /// <summary>程序化贴图与精灵：粒子软圆、烟雾、UI 圆形/圆环/方形、小地图底图。</summary>
    public static class TexLib
    {
        static readonly Dictionary<string, Texture2D> TexCache = new Dictionary<string, Texture2D>();
        static readonly Dictionary<string, Sprite> SpriteCache = new Dictionary<string, Sprite>();
        static Shader _particleShader;
        static Shader _uiShader;

        static Shader ParticleShader
        {
            get
            {
                if (_particleShader == null)
                {
                    _particleShader = Shader.Find("Sprites/Default");
                    if (_particleShader == null) _particleShader = Shader.Find("Legacy Shaders/Particles/Alpha Blended");
                    if (_particleShader == null) _particleShader = Shader.Find("Unlit/Transparent");
                    if (_particleShader == null) _particleShader = Shader.Find("Standard");
                }
                return _particleShader;
            }
        }

        static Shader UiShader
        {
            get
            {
                if (_uiShader == null)
                {
                    _uiShader = Shader.Find("UI/Default");
                    if (_uiShader == null) _uiShader = Shader.Find("Sprites/Default");
                }
                return _uiShader;
            }
        }

        public static Texture2D SoftCircle(int size = 64)
        {
            string key = "circle" + size;
            if (TexCache.TryGetValue(key, out var t) && t != null) return t;
            t = new Texture2D(size, size, TextureFormat.RGBA32, false);
            t.wrapMode = TextureWrapMode.Clamp;
            t.filterMode = FilterMode.Bilinear;
            float half = (size - 1) * 0.5f;
            var px = new Color[size * size];
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float dx = (x - half) / half;
                    float dy = (y - half) / half;
                    float d = Mathf.Sqrt(dx * dx + dy * dy);
                    float a = Mathf.Clamp01(1f - d);
                    a = a * a * (3f - 2f * a);
                    px[y * size + x] = new Color(1f, 1f, 1f, a);
                }
            }
            t.SetPixels(px);
            t.Apply();
            TexCache[key] = t;
            return t;
        }

        public static Texture2D SmokeTex(int size = 64)
        {
            string key = "smoke" + size;
            if (TexCache.TryGetValue(key, out var t) && t != null) return t;
            t = new Texture2D(size, size, TextureFormat.RGBA32, false);
            t.wrapMode = TextureWrapMode.Clamp;
            float half = (size - 1) * 0.5f;
            var px = new Color[size * size];
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float dx = (x - half) / half;
                    float dy = (y - half) / half;
                    float d = Mathf.Sqrt(dx * dx + dy * dy);
                    float n = Mathf.PerlinNoise(x * 0.09f + 3.1f, y * 0.09f + 8.7f);
                    float a = Mathf.Clamp01(1f - d) * (0.55f + n * 0.65f);
                    a = Mathf.Clamp01(a * a);
                    px[y * size + x] = new Color(1f, 1f, 1f, a);
                }
            }
            t.SetPixels(px);
            t.Apply();
            TexCache[key] = t;
            return t;
        }

        public static Texture2D SolidSquare(int size = 8)
        {
            string key = "sq" + size;
            if (TexCache.TryGetValue(key, out var t) && t != null) return t;
            t = new Texture2D(size, size, TextureFormat.RGBA32, false);
            var px = new Color[size * size];
            for (int i = 0; i < px.Length; i++) px[i] = Color.white;
            t.SetPixels(px);
            t.Apply();
            TexCache[key] = t;
            return t;
        }

        public static Sprite CircleSprite()
        {
            const string key = "circleSprite";
            if (SpriteCache.TryGetValue(key, out var s) && s != null) return s;
            var tex = SoftCircle(64);
            s = Sprite.Create(tex, new Rect(0, 0, tex.width, tex.height), new Vector2(0.5f, 0.5f), 64f);
            SpriteCache[key] = s;
            return s;
        }

        public static Sprite RingSprite(float thickness = 0.14f, int size = 128)
        {
            string key = "ringSprite" + thickness;
            if (SpriteCache.TryGetValue(key, out var s) && s != null) return s;
            var t = new Texture2D(size, size, TextureFormat.RGBA32, false);
            t.wrapMode = TextureWrapMode.Clamp;
            float half = (size - 1) * 0.5f;
            var px = new Color[size * size];
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float dx = (x - half) / half;
                    float dy = (y - half) / half;
                    float d = Mathf.Sqrt(dx * dx + dy * dy);
                    float a = Mathf.Clamp01((1f - Mathf.Abs(d - (1f - thickness)) / thickness) * 1.4f);
                    px[y * size + x] = new Color(1f, 1f, 1f, a);
                }
            }
            t.SetPixels(px);
            t.Apply();
            s = Sprite.Create(t, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), size);
            SpriteCache[key] = s;
            return s;
        }

        public static Sprite SquareSprite()
        {
            const string key = "squareSprite";
            if (SpriteCache.TryGetValue(key, out var s) && s != null) return s;
            var tex = SolidSquare(8);
            s = Sprite.Create(tex, new Rect(0, 0, tex.width, tex.height), new Vector2(0.5f, 0.5f), 8f);
            SpriteCache[key] = s;
            return s;
        }

        public static Material ParticleMaterial(Color c, Texture2D tex)
        {
            var m = new Material(ParticleShader);
            m.name = "ParticleMat";
            if (m.HasProperty("_Color")) m.SetColor("_Color", c);
            m.mainTexture = tex;
            if (m.HasProperty("_Mode")) m.SetFloat("_Mode", 3f);
            m.renderQueue = 3000;
            return m;
        }
    }
}
