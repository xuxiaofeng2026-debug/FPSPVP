using System.Collections.Generic;
using UnityEngine;

// 8×8 公里地形：全局高度场 + 分块网格（4×4 块，每块 2 公里），带分块碰撞体。
public static class Terr
{
    public const int N = 384;           // 全局格子数（385×385 采样点，约 20.8 米/格）
    public const int Chunks = 4;        // 4×4 = 16 块
    public static float Half = 4000f;
    public static float[,] H;
    public const float Water = 0f;

    public struct Basin { public float x, z, r, y; public Basin(float x, float z, float r, float y) { this.x = x; this.z = z; this.r = r; this.y = y; } }

    public static float CellSize { get { return Half * 2f / N; } }
    public static float ChunkSize { get { return Half * 2f / Chunks; } }
    public static int CellsPerChunk { get { return N / Chunks; } }

    // ---------- 高度场 ----------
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
        float big = Mathf.PerlinNoise((x + so) * 0.00042f, (z + so) * 0.00042f);
        float mid = Mathf.PerlinNoise((x - so) * 0.0016f, (z - so) * 0.0016f);
        float fine = Mathf.PerlinNoise((x + so) * 0.0075f, (z + so) * 0.0075f);

        float hill;
        if (style == 0)
            hill = Mathf.Pow(Mathf.Clamp01(big * 1.25f), 1.8f) * 120f + mid * 18f + fine * 4f;
        else
            hill = Mathf.Pow(Mathf.Clamp01(big), 1.3f) * 62f + mid * 10f + fine * 3f;

        float h = 9f + hill;

        float r = Mathf.Sqrt(x * x + z * z) / Half;
        float edge = Mathf.Clamp01(1f - Mathf.InverseLerp(0.52f, 0.88f, r));
        h = h * edge - (1f - edge) * 26f;
        return h;
    }

    static void CarveBasin(Basin b)
    {
        int i0 = Mathf.Max(0, Mathf.FloorToInt((b.x - b.r + Half) / CellSize) - 2);
        int i1 = Mathf.Min(N, Mathf.CeilToInt((b.x + b.r + Half) / CellSize) + 2);
        int j0 = Mathf.Max(0, Mathf.FloorToInt((b.z - b.r + Half) / CellSize) - 2);
        int j1 = Mathf.Min(N, Mathf.CeilToInt((b.z + b.r + Half) / CellSize) + 2);
        for (int j = j0; j <= j1; j++)
        {
            for (int i = i0; i <= i1; i++)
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

    // 据点工地压平（只处理该范围内的格子）
    public static void PadFlat(float cx, float cz, float radius)
    {
        float target = HeightAt(cx, cz);
        float rim = Mathf.Max(40f, radius * 0.25f);
        float R = radius + rim;
        int i0 = Mathf.Max(0, Mathf.FloorToInt((cx - R + Half) / CellSize) - 1);
        int i1 = Mathf.Min(N, Mathf.CeilToInt((cx + R + Half) / CellSize) + 1);
        int j0 = Mathf.Max(0, Mathf.FloorToInt((cz - R + Half) / CellSize) - 1);
        int j1 = Mathf.Min(N, Mathf.CeilToInt((cz + R + Half) / CellSize) + 1);
        for (int j = j0; j <= j1; j++)
        {
            for (int i = i0; i <= i1; i++)
            {
                float x = -Half + i * CellSize;
                float z = -Half + j * CellSize;
                float dx = x - cx, dz = z - cz;
                float d = Mathf.Sqrt(dx * dx + dz * dz);
                if (d > R) continue;
                float w = d <= radius ? 1f : 1f - (d - radius) / rim;
                w = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(w));
                H[i, j] = Mathf.Lerp(H[i, j], target, w);
            }
        }
    }

    public static void FlattenRoads(List<Vector3[]> roads, float width)
    {
        if (roads == null) return;
        float half = width * 0.5f;
        float blend = 26f;
        float[,] src = (float[,])H.Clone();
        float[,] best = new float[N + 1, N + 1];
        float[,] bestY = new float[N + 1, N + 1];

        for (int j = 0; j <= N; j++)
            for (int i = 0; i <= N; i++) best[i, j] = 1e9f;

        for (int k = 0; k < roads.Count; k++)
        {
            Vector3[] pts = roads[k];
            if (pts == null || pts.Length < 2) continue;
            for (int s = 0; s < pts.Length - 1; s++)
            {
                float ax = pts[s].x, az = pts[s].z;
                float bx = pts[s + 1].x, bz = pts[s + 1].z;
                float dx = bx - ax, dz = bz - az;
                float len2 = dx * dx + dz * dz;
                if (len2 < 0.01f) continue;
                float R = half + blend;

                int i0 = Mathf.Max(0, Mathf.FloorToInt((Mathf.Min(ax, bx) - R + Half) / CellSize) - 1);
                int i1 = Mathf.Min(N, Mathf.CeilToInt((Mathf.Max(ax, bx) + R + Half) / CellSize) + 1);
                int j0 = Mathf.Max(0, Mathf.FloorToInt((Mathf.Min(az, bz) - R + Half) / CellSize) - 1);
                int j1 = Mathf.Min(N, Mathf.CeilToInt((Mathf.Max(az, bz) + R + Half) / CellSize) + 1);

                for (int j = j0; j <= j1; j++)
                {
                    float z = -Half + j * CellSize;
                    for (int i = i0; i <= i1; i++)
                    {
                        float x = -Half + i * CellSize;
                        float t = Mathf.Clamp01(((x - ax) * dx + (z - az) * dz) / len2);
                        float px = ax + dx * t, pz = az + dz * t;
                        float ddx = x - px, ddz = z - pz;
                        float d = Mathf.Sqrt(ddx * ddx + ddz * ddz);
                        if (d < best[i, j])
                        {
                            best[i, j] = d;
                            bestY[i, j] = GridLerp(src, px, pz);
                        }
                    }
                }
            }
        }

        float lim = half + blend;
        for (int j = 0; j <= N; j++)
        {
            for (int i = 0; i <= N; i++)
            {
                float d = best[i, j];
                if (d > lim) continue;
                float w = d <= half ? 1f : 1f - (d - half) / blend;
                H[i, j] = Mathf.Lerp(H[i, j], bestY[i, j], Mathf.Clamp01(w));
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

    public static float HeightAt(float x, float z)
    {
        if (H == null) return 0f;
        return GridLerp(H, x, z);
    }

    public static bool InBounds(float x, float z, float margin)
    {
        return Mathf.Abs(x) < Half - margin && Mathf.Abs(z) < Half - margin;
    }

    // ---------- 分块网格 ----------
    // 地形材质：四层混合（草/土/岩/沙）
    public static Material GroundMaterial(int style)
    {
        Material m;
        var sh = Kit.TerrainShader;
        if (sh != null) m = new Material(sh);
        else m = new Material(Kit.Lit);
        if (m.HasProperty("_Tex0")) m.SetTexture("_Tex0", Tex.M(Tex.Kind.Grass, Color.white).mainTexture);
        if (m.HasProperty("_Tex1")) m.SetTexture("_Tex1", Tex.M(Tex.Kind.Dirt, Color.white).mainTexture);
        if (m.HasProperty("_Tex2")) m.SetTexture("_Tex2", Tex.M(Tex.Kind.Rock, Color.white).mainTexture);
        if (m.HasProperty("_Tex3")) m.SetTexture("_Tex3", Tex.M(Tex.Kind.Sand, Color.white).mainTexture);
        if (m.HasProperty("_Scale")) m.SetFloat("_Scale", 0.07f);
        if (m.HasProperty("_Glossiness")) m.SetFloat("_Glossiness", 0.06f);
        m.enableInstancing = false;
        return m;
    }

    public static Transform BuildChunks(Transform parent, Material mat)
    {
        var root = new GameObject("terrain").transform;
        root.SetParent(parent, false);
        BuildChunksInto(root, mat, 0, Chunks * Chunks);
        return root;
    }

    // 分批构建（加载界面用）：idx = cz * Chunks + cx
    public static void BuildChunksInto(Transform root, Material mat, int from, int to)
    {
        int cpc = CellsPerChunk;
        for (int idx = from; idx < to; idx++)
        {
            {
                int cx = idx % Chunks, cz = idx / Chunks;
                int vn = cpc + 1;
                var verts = new Vector3[vn * vn];
                var uvs = new Vector2[vn * vn];
                var cols = new Color[vn * vn];
                var tris = new int[cpc * cpc * 6];
                float uvScale = 1f / 40f;
                int i0 = cx * cpc, j0 = cz * cpc;

                for (int j = 0; j < vn; j++)
                {
                    for (int i = 0; i < vn; i++)
                    {
                        float x = -Half + (i0 + i) * CellSize;
                        float z = -Half + (j0 + j) * CellSize;
                        int gi = i0 + i, gj = j0 + j;
                        float h = H[gi, gj];
                        verts[j * vn + i] = new Vector3(x, h, z);
                        uvs[j * vn + i] = new Vector2(x * uvScale, z * uvScale);

                        // 坡度与海拔决定岩/沙权重，噪声决定草/土斑块
                        int ia = Mathf.Max(0, gi - 1), ib = Mathf.Min(N, gi + 1);
                        int ja = Mathf.Max(0, gj - 1), jb = Mathf.Min(N, gj + 1);
                        float dhx = (H[ib, gj] - H[ia, gj]) / Mathf.Max(1f, (ib - ia) * CellSize);
                        float dhz = (H[gi, jb] - H[gi, ja]) / Mathf.Max(1f, (jb - ja) * CellSize);
                        float slope = Mathf.Sqrt(dhx * dhx + dhz * dhz);

                        float sand = Mathf.Clamp01((3.2f - h) / 4.2f);
                        float rock = Mathf.Clamp01((slope - 0.55f) * 1.7f);
                        rock = Mathf.Max(rock, Mathf.Clamp01((h - 92f) / 45f));
                        float ns = Mathf.PerlinNoise(x * 0.0045f, z * 0.0045f);
                        float dirt = Mathf.Clamp01((ns - 0.52f) * 2.4f) * 0.75f;
                        float grass = Mathf.Max(0f, 1f - sand - rock - dirt);
                        cols[j * vn + i] = new Color(grass, dirt, rock, sand);
                    }
                }

                int t = 0;
                for (int j = 0; j < cpc; j++)
                {
                    for (int i = 0; i < cpc; i++)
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
                mesh.name = "terrain_" + cx + "_" + cz;
                mesh.vertices = verts;
                mesh.uv = uvs;
                mesh.colors = cols;
                mesh.triangles = tris;
                mesh.RecalculateNormals();
                mesh.RecalculateBounds();

                var go = new GameObject("chunk_" + cx + "_" + cz);
                go.transform.SetParent(root, false);
                go.AddComponent<MeshFilter>().sharedMesh = mesh;
                var mr = go.AddComponent<MeshRenderer>();
                mr.sharedMaterial = mat;
                var mc = go.AddComponent<MeshCollider>();
                mc.sharedMesh = mesh;
                go.isStatic = true;
            }
        }
    }

    public static Material WaterMaterial(Color c)
    {
        var sh = Kit.WaterShader;
        if (sh == null) return Kit.SolidC(c);
        var m = new Material(sh);
        if (m.HasProperty("_Color")) m.SetColor("_Color", c * 0.55f);
        if (m.HasProperty("_Shallow")) m.SetColor("_Shallow", c * 1.35f);
        if (m.HasProperty("_Wave")) m.SetTexture("_Wave", Tex.Grime);
        if (m.HasProperty("_WaveScale")) m.SetFloat("_WaveScale", 0.035f);
        if (m.HasProperty("_Alpha")) m.SetFloat("_Alpha", 0.88f);
        m.renderQueue = 3000;
        return m;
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
        if (mr != null) mr.sharedMaterial = WaterMaterial(c);
        go.isStatic = true;
        return go.transform;
    }
}
