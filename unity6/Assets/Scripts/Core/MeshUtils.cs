using System.Collections.Generic;
using UnityEngine;

/// <summary>基础网格工具：单位立方体、合并网格、圆形/圆角 UI 贴图。</summary>
public static class MeshUtils
{
    static Mesh cube;

    public static Mesh Cube
    {
        get
        {
            if (cube == null)
            {
                var go = GameObject.CreatePrimitive(PrimitiveType.Cube);
                cube = go.GetComponent<MeshFilter>().sharedMesh;
                Object.Destroy(go);
            }
            return cube;
        }
    }

    public static CombineInstance Box(Vector3 center, Vector3 size, Quaternion rot)
    {
        CombineInstance ci = new CombineInstance();
        ci.mesh = Cube;
        ci.transform = Matrix4x4.TRS(center, rot, size);
        return ci;
    }

    public static Mesh Merge(List<CombineInstance> parts, string name)
    {
        Mesh mesh = new Mesh();
        mesh.name = name;
        mesh.indexFormat = parts.Count * 24 > 65000
            ? UnityEngine.Rendering.IndexFormat.UInt32
            : UnityEngine.Rendering.IndexFormat.UInt16;
        mesh.CombineMeshes(parts.ToArray(), true, true, false);
        mesh.RecalculateBounds();
        return mesh;
    }

    public static Texture2D SolidTexture(Color color, int size = 8)
    {
        Texture2D t = new Texture2D(size, size, TextureFormat.RGBA32, false);
        Color[] px = new Color[size * size];
        for (int i = 0; i < px.Length; i++) px[i] = color;
        t.SetPixels(px);
        t.Apply();
        t.wrapMode = TextureWrapMode.Clamp;
        return t;
    }

    public static Texture2D NoiseTexture(Color color, float amount, int size = 32)
    {
        Texture2D t = new Texture2D(size, size, TextureFormat.RGBA32, false);
        Color[] px = new Color[size * size];
        for (int y = 0; y < size; y++)
        {
            for (int x = 0; x < size; x++)
            {
                float f = 1f + (Mathf.PerlinNoise(x * 0.35f, y * 0.35f) - 0.5f) * amount;
                px[y * size + x] = new Color(color.r * f, color.g * f, color.b * f, color.a);
            }
        }
        t.SetPixels(px);
        t.Apply();
        t.wrapMode = TextureWrapMode.Repeat;
        return t;
    }

    public static Sprite CircleSprite(int size = 128)
    {
        Texture2D t = new Texture2D(size, size, TextureFormat.RGBA32, false);
        Color[] px = new Color[size * size];
        float r = size * 0.5f;
        for (int y = 0; y < size; y++)
        {
            for (int x = 0; x < size; x++)
            {
                float d = Mathf.Sqrt((x - r) * (x - r) + (y - r) * (y - r));
                float a = Mathf.Clamp01(r - d);
                px[y * size + x] = new Color(1f, 1f, 1f, Mathf.Clamp01(a * 1.6f));
            }
        }
        t.SetPixels(px);
        t.Apply();
        t.wrapMode = TextureWrapMode.Clamp;
        return Sprite.Create(t, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f));
    }

    public static Sprite RectSprite(int size = 64, float corner = 10f)
    {
        Texture2D t = new Texture2D(size, size, TextureFormat.RGBA32, false);
        Color[] px = new Color[size * size];
        for (int y = 0; y < size; y++)
        {
            for (int x = 0; x < size; x++)
            {
                float dx = Mathf.Max(0f, Mathf.Abs(x - size * 0.5f) - (size * 0.5f - corner));
                float dy = Mathf.Max(0f, Mathf.Abs(y - size * 0.5f) - (size * 0.5f - corner));
                float d = Mathf.Sqrt(dx * dx + dy * dy);
                float a = Mathf.Clamp01(corner - d);
                px[y * size + x] = new Color(1f, 1f, 1f, Mathf.Clamp01(a * 1.5f));
            }
        }
        t.SetPixels(px);
        t.Apply();
        t.wrapMode = TextureWrapMode.Clamp;
        return Sprite.Create(t, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f));
    }
}
