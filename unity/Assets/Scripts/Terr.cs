using System.Collections.Generic;
using UnityEngine;

// 程序化地形：高度场 → 网格 → 采样。海平面 0，陆地 3~30 米，内陆湖与海湾为负高度。
public static class Terr
{
    public const int N = 176;              // 每边格子数（177×177 顶点）
    public static float Half = 900f;
    public static float[,] H;
    public const float Water = 0f;

    public struct Basin { public float x, z, r, y; public Basin(float x, float z, float r, float y) { this.x = x; this.z = z; this.r = r; this.y = y; } }

    public static float CellSize { get { return Half * 2f / N; } }

    // ---------- 生成 ----------
    public static void Generate(int style, int seed, List<Basin> basins)
    {
        H = new float[N + 1, N + 1];
        float so = seed * 13.37f;
        for (int j = 0; j <= N; j++)
        {
            for (int i = 0; i <= N; i++)
            {
                float x = -Half + i * CellSize;
                float z = -Half + j * CellSize;
                H[i, j] = Raw(x, z, style, so);
            }
        }
        if (basins != null)
        {
            for (int k = 0; k < basins.Count; k++) CarveBasin(basins[k]);
        }
    }

    static float Raw(float x, float z, int style, float so)
    {
        float hn = Mathf.PerlinNoise((x + so) * 0.0021f, (z + so) * 0.0021f);
        float h2 = Mathf.PerlinNoise((x - so) * 0.0083f, (z - so) * 0.0083f);
        float hill;
        if (style == 0)
            hill = Mathf.Pow(Mathf.Clamp01(hn * 1.18f), 1.75f) * 27f + h2 * 4.5f;
        else
            hill = Mathf.Pow(Mathf.Clamp01(hn), 1.25f) * 15f + h2 * 2.6f;

        float h = 4.2f + hill;
        float r = Mathf.Sqrt(x * x + z * z) / Half;
        float edge = Mathf.Clamp01(1f - Mathf.InverseLerp(0.58f, 0.90f, r));
        h = h * edge - (1f - edge) * 8f;
        return h;
    }

    static void CarveBasin(Basin b)
    {
        for (int j = 0; j <= N; j++)
        {
            for (int i = 0; i <= N; i++)
            {
                float x = -Half + i * CellSize;
                float z = -Half + j * CellSize;
                float dx = x - b.x, dz = z - b.z;
                float d = Mathf.Sqrt(dx * dx + dz * dz);
                float t = 1f - d / Mathf.Max(1f, b.r);
                if (t <= 0f) continue;
                float w = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(t * 1.7f));
                H[i, j] = Mathf.Lerp(H[i, j], b.y, w);
            }
        }
    }

    // 把一块空地压平，作为据点工地
    public static void PadFlat(float cx, float cz, float radius)
    {
        float target = HeightAt(cx, cz);
        float rim = Mathf.Max(18f, radius * 0.22f);
        for (int j = 0; j <= N; j++)
        {
            for (int i = 0; i <= N; i++)
            {
                float x = -Half + i * CellSize;
                float z = -Half + j * CellSize;
                float dx = x - cx, dz = z - cz;
                float d = Mathf.Sqrt(dx * dx + dz * dz);
                if (d > radius + rim) continue;
                float w = d <= radius ? 1f : 1f - (d - radius) / rim;
                w = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(w));
                H[i, j] = Mathf.Lerp(H[i, j], target, w);
            }
        }
    }

    public static void FlattenRoads(List<Vector3[]> roads, float width)
    {
        if (roads == null) return;
        for (int i = 0; i < roads.Count; i++) FlattenRoad(roads[i], width);
    }

    // 道路压平（形成路基），道路穿过水面时自动变成土堤
    static void FlattenRoad(Vector3[] pts, float width)
    {
        if (pts == null || pts.Length < 2) return;
        float half = width * 0.5f;
        float blend = 18f;
        float[,] src = (float[,])H.Clone();

        float minX = 1e9f, maxX = -1e9f, minZ = 1e9f, maxZ = -1e9f;
        for (int s = 0; s < pts.Length; s++)
        {
            minX = Mathf.Min(minX, pts[s].x); maxX = Mathf.Max(maxX, pts[s].x);
            minZ = Mathf.Min(minZ, pts[s].z); maxZ = Mathf.Max(maxZ, pts[s].z);
        }
        minX -= half + blend; maxX += half + blend;
        minZ -= half + blend; maxZ += half + blend;

        for (int j = 0; j <= N; j++)
        {
            float z = -Half + j * CellSize;
            if (z < minZ || z > maxZ) continue;
            for (int i = 0; i <= N; i++)
            {
                float x = -Half + i * CellSize;
                if (x < minX || x > maxX) continue;

                float best = 1e9f, by = 0f;
                for (int s = 0; s < pts.Length - 1; s++)
                {
                    float ax = pts[s].x, az = pts[s].z;
                    float bx = pts[s + 1].x, bz = pts[s + 1].z;
                    float dx = bx - ax, dz = bz - az;
                    float len2 = dx * dx + dz * dz;
                    float t = len2 > 0.001f ? Mathf.Clamp01(((x - ax) * dx + (z - az) * dz) / len2) : 0f;
                    float px = ax + dx * t, pz = az + dz * t;
                    float ddx = x - px, ddz = z - pz;
                    float d = Mathf.Sqrt(ddx * ddx + ddz * ddz);
                    if (d < best)
                    {
                        best = d;
                        by = GridLerp(src, px, pz);
                    }
                }
                if (best < half + blend)
                {
                    float w = best <= half ? 1f : 1f - (best - half) / blend;
                    H[i, j] = Mathf.Lerp(H[i, j], by, Mathf.Clamp01(w));
                }
            }
        }
    }

    static float GridLerp(float[,] g, float x, float z)
    {
        float fx = (x + Half) / CellSize;
        float fz = (z + Half) / CellSize;
        fx = Mathf.Clamp(fx, 0f, N - 0.001f);
        fz = Mathf.Clamp(fz, 0f, N - 0.001f);
        int i = Mathf.FloorToInt(fx), j = Mathf.FloorToInt(fz);
        float tx = fx - i, tz = fz - j;
        float a = Mathf.Lerp(g[i, j], g[i + 1, j], tx);
        float b = Mathf.Lerp(g[i, j + 1], g[i + 1, j + 1], tx);
        return Mathf.Lerp(a, b, tz);
    }

    // ---------- 采样 ----------
    public static float HeightAt(float x, float z)
    {
        if (H == null) return 0f;
        return GridLerp(H, x, z);
    }

    public static bool InBounds(float x, float z, float margin)
    {
        return Mathf.Abs(x) < Half - margin && Mathf.Abs(z) < Half - margin;
    }

    // ---------- 网格 ----------
    public static Transform BuildMesh(Transform parent, Material mat)
    {
        var go = new GameObject("terrain");
        go.transform.SetParent(parent, false);

        int vn = N + 1;
        var verts = new Vector3[vn * vn];
        var uvs = new Vector2[vn * vn];
        var tris = new int[N * N * 6];
        float uvScale = 1f / 26f;

        for (int j = 0; j < vn; j++)
        {
            for (int i = 0; i < vn; i++)
            {
                float x = -Half + i * CellSize;
                float z = -Half + j * CellSize;
                verts[j * vn + i] = new Vector3(x, H[i, j], z);
                uvs[j * vn + i] = new Vector2(x * uvScale, z * uvScale);
            }
        }

        int t = 0;
        for (int j = 0; j < N; j++)
        {
            for (int i = 0; i < N; i++)
            {
                int a = j * vn + i;
                int b = j * vn + i + 1;
                int c = (j + 1) * vn + i;
                int d = (j + 1) * vn + i + 1;
                tris[t++] = a; tris[t++] = c; tris[t++] = b;
                tris[t++] = b; tris[t++] = c; tris[t++] = d;
            }
        }

        var mesh = new Mesh();
        mesh.name = "terrain_mesh";
        mesh.vertices = verts;
        mesh.uv = uvs;
        mesh.triangles = tris;
        mesh.RecalculateNormals();
        mesh.RecalculateBounds();

        var mf = go.AddComponent<MeshFilter>();
        mf.sharedMesh = mesh;
        var mr = go.AddComponent<MeshRenderer>();
        mr.sharedMaterial = mat;
        var mc = go.AddComponent<MeshCollider>();
        mc.sharedMesh = mesh;
        go.isStatic = true;
        return go.transform;
    }

    public static Transform BuildWater(Transform parent, Color c)
    {
        var go = GameObject.CreatePrimitive(PrimitiveType.Quad);
        go.name = "water";
        go.transform.SetParent(parent, false);
        go.transform.rotation = Quaternion.Euler(90f, 0f, 0f);
        go.transform.position = new Vector3(0f, Water, 0f);
        go.transform.localScale = new Vector3(Half * 2.4f, Half * 2.4f, 1f);
        var col = go.GetComponent<Collider>();
        if (col != null) Object.Destroy(col);
        var mr = go.GetComponent<Renderer>();
        if (mr != null) mr.sharedMaterial = Kit.Solid(c);
        go.isStatic = true;
        return go.transform;
    }
}
