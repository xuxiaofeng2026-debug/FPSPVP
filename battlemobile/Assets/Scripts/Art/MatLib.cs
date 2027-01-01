using System.Collections.Generic;
using UnityEngine;

namespace BR
{
    /// <summary>
    /// 运行时材质工厂。内置管线优先用 Standard，找不到时逐级降级，保证任何环境下不报错。
    /// 所有材质按 (类型, 颜色, 光滑度, 金属度) 缓存复用，避免移动端材质爆炸。
    /// </summary>
    public static class MatLib
    {
        static Shader _standard;
        static Shader _unlit;
        static bool _searched;

        static readonly Dictionary<string, Material> Cache = new Dictionary<string, Material>();

        static void Search()
        {
            if (_searched) return;
            _searched = true;
            _standard = Shader.Find("Standard");
            if (_standard == null) _standard = Shader.Find("Universal Render Pipeline/Lit");
            if (_standard == null) _standard = Shader.Find("Legacy Shaders/Diffuse");
            if (_standard == null) _standard = Shader.Find("Mobile/Diffuse");
            if (_standard == null) _standard = Shader.Find("Sprites/Default");
            _unlit = Shader.Find("Unlit/Color");
            if (_unlit == null) _unlit = Shader.Find("Sprites/Default");
        }

        static string Key(string kind, Color c, float a, float b)
        {
            return kind + "|" + Mathf.RoundToInt(c.r * 255f) + "|" + Mathf.RoundToInt(c.g * 255f) + "|" +
                   Mathf.RoundToInt(c.b * 255f) + "|" + Mathf.RoundToInt(c.a * 255f) + "|" +
                   Mathf.RoundToInt(a * 100f) + "|" + Mathf.RoundToInt(b * 100f);
        }

        public static Material Opaque(Color c, float smoothness = 0.18f, float metallic = 0f)
        {
            Search();
            string k = Key("o", c, smoothness, metallic);
            if (Cache.TryGetValue(k, out var m) && m != null) return m;
            m = new Material(_standard);
            m.name = "Opaque_" + k;
            m.color = c;
            if (m.HasProperty("_Glossiness")) m.SetFloat("_Glossiness", smoothness);
            if (m.HasProperty("_Metallic")) m.SetFloat("_Metallic", metallic);
            Cache[k] = m;
            return m;
        }

        public static Material Emissive(Color c, Color emission, float smoothness = 0.1f)
        {
            Search();
            string k = Key("e", c, smoothness, 0f) + "|" + emission;
            if (Cache.TryGetValue(k, out var m) && m != null) return m;
            m = new Material(_standard);
            m.name = "Emissive_" + k;
            m.color = c;
            if (m.HasProperty("_Glossiness")) m.SetFloat("_Glossiness", smoothness);
            if (m.HasProperty("_EmissionColor"))
            {
                m.EnableKeyword("_EMISSION");
                m.SetColor("_EmissionColor", emission);
                m.globalIlluminationFlags = MaterialGlobalIlluminationFlags.RealtimeEmissive;
            }
            Cache[k] = m;
            return m;
        }

        public static Material Textured(Color tint, Texture2D tex, float tiling = 1f, float smoothness = 0.1f)
        {
            Search();
            string k = Key("tex", tint, tiling, smoothness);
            if (Cache.TryGetValue(k, out var m) && m != null) return m;
            m = new Material(_standard);
            m.name = "Textured_" + k;
            m.color = tint;
            m.mainTexture = tex;
            m.mainTextureScale = new Vector2(tiling, tiling);
            if (m.HasProperty("_Glossiness")) m.SetFloat("_Glossiness", smoothness);
            Cache[k] = m;
            return m;
        }

        public static Material Unlit(Color c)
        {
            Search();
            string k = Key("u", c, 0f, 0f);
            if (Cache.TryGetValue(k, out var m) && m != null) return m;
            m = new Material(_unlit);
            m.name = "Unlit_" + k;
            if (m.HasProperty("_Color")) m.SetColor("_Color", c);
            if (m.HasProperty("_Tint")) m.SetColor("_Tint", c);
            Cache[k] = m;
            return m;
        }

        public static Material Transparent(Color c, bool doubleSided = false)
        {
            Search();
            string k = Key(doubleSided ? "td" : "t", c, 0f, 0f);
            if (Cache.TryGetValue(k, out var m) && m != null) return m;
            m = new Material(_standard);
            m.name = "Transparent_" + k;
            m.color = c;
            m.SetOverrideTag("RenderType", "Transparent");
            if (m.HasProperty("_Mode")) m.SetFloat("_Mode", 3f);
            if (m.HasProperty("_SrcBlend")) m.SetFloat("_SrcBlend", (float)UnityEngine.Rendering.BlendMode.SrcAlpha);
            if (m.HasProperty("_DstBlend")) m.SetFloat("_DstBlend", (float)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
            if (m.HasProperty("_ZWrite")) m.SetFloat("_ZWrite", 0f);
            if (m.HasProperty("_Glossiness")) m.SetFloat("_Glossiness", 0f);
            if (m.HasProperty("_Metallic")) m.SetFloat("_Metallic", 0f);
            m.DisableKeyword("_ALPHATEST_ON");
            m.EnableKeyword("_ALPHABLEND_ON");
            m.DisableKeyword("_ALPHAPREMULTIPLY_ON");
            if (doubleSided && m.HasProperty("_Cull"))
                m.SetFloat("_Cull", (float)UnityEngine.Rendering.CullMode.Off);
            m.renderQueue = 3000;
            Cache[k] = m;
            return m;
        }
    }
}
