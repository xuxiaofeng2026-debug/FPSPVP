using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// 艾伦格风格 8×8km 岛屿大世界程序化生成（分帧版）：
/// 海岸线 / 山地 / 河流 / 公路 / 沙滩 / 草地 / 岩石分层 / 成片树林 / 10 个可进入建筑的据点。
/// 每一步都能在手机上边生成边显示进度，不会黑屏卡死。
/// </summary>
public class ErangelGenerator : MonoBehaviour
{
    public const float MapSize = 8000f;
    public const float TerrainHeight = 550f;

    public Terrain Terrain;
    public Transform PropsRoot;
    public Transform ChunksRoot;

    public string[] PoiNames =
    {
        "Pochinki", "Rozhok", "Georgopol", "Mylta", "Yasnaya Polyana",
        "School", "Prison", "Sosnovka Base", "Gatka", "Zharki"
    };
    public Vector3[] PoiPositions = new Vector3[10];
    public readonly List<Vector3> LootPoints = new List<Vector3>();

    float[,] heightCache;
    float[,] roadMap;
    int hRes = 513;   // 手机端分辨率：1025 太吃内存与首帧时间
    int aRes = 512;

    List<Vector2[]> roads = new List<Vector2[]>();
    Vector2[] river;
    Dictionary<Vector2Int, Transform> chunks = new Dictionary<Vector2Int, Transform>();

    Material grassMat, roadMat, concreteMat, crateMat, treeMat, waterMat;

    const float ChunkSize = 1000f;

    public string LastError { get; private set; }

    // ---------------------------------------------------------------- 入口（编辑器/同步调用）
    public void Generate()
    {
        var stack = new Stack();
        stack.Push(GenerateCo(null));
        while (stack.Count > 0)
        {
            var it = (IEnumerator)stack.Peek();
            bool moved;
            try { moved = it.MoveNext(); }
            catch (Exception e) { Debug.LogException(e); break; }
            if (!moved) { stack.Pop(); continue; }
            var inner = it.Current as IEnumerator;
            if (inner != null) stack.Push(inner);
        }
    }

    // ---------------------------------------------------------------- 入口（分帧）
    public IEnumerator GenerateCo(Action<float, string> report)
    {
        UnityEngine.Random.InitState(20261227);

        yield return Step(report, 0.03f, "生成地表材质", CreateMaterials);
        yield return Step(report, 0.06f, "规划据点与公路", () => { SetupPoi(); SetupRoads(); });
        yield return BuildTerrainCo(report);
        yield return Step(report, 0.82f, "铺设海面", BuildWater);
        yield return PlaceTreesCo(report);
        yield return PlacePoiBuildingsCo(report);

        if (report != null) report(1f, "艾伦格地图完成");
        Debug.Log("[COVEPVP] 艾伦格地图生成完成：" + MapSize + "m × " + MapSize + "m，据点 " + PoiNames.Length + " 个，战利品点 " + LootPoints.Count);
    }

    IEnumerator Step(Action<float, string> report, float p, string label, Action action)
    {
        if (report != null) report(p, label);
        yield return null;
        try { action(); }
        catch (Exception e)
        {
            LastError = label + " 失败：" + e.Message;
            Debug.LogException(e);
        }
    }

    // ---------------------------------------------------------------- 材质
    void CreateMaterials()
    {
        grassMat = MeshUtils.Mat(new Color(0.33f, 0.40f, 0.20f));
        roadMat = MeshUtils.Mat(new Color(0.42f, 0.38f, 0.30f));
        concreteMat = MeshUtils.Mat(new Color(0.72f, 0.70f, 0.66f));
        crateMat = MeshUtils.Mat(new Color(0.52f, 0.38f, 0.22f));
        treeMat = MeshUtils.Mat(new Color(0.20f, 0.34f, 0.18f));
        waterMat = MeshUtils.Mat(new Color(0.10f, 0.26f, 0.36f));
    }

    static Texture2D Tex(Material m, Color fallback)
    {
        Texture2D t = null;
        if (m != null) t = m.mainTexture as Texture2D;
        if (t == null) t = MeshUtils.NoiseTexture(fallback, 0.2f);
        return t;
    }

    // ---------------------------------------------------------------- 据点
    void SetupPoi()
    {
        PoiPositions[0] = new Vector3(4100f, 0f, 4120f); // Pochinki 中心
        PoiPositions[1] = new Vector3(3900f, 0f, 2200f); // Rozhok
        PoiPositions[2] = new Vector3(1800f, 0f, 1500f); // Georgopol（港口）
        PoiPositions[3] = new Vector3(5900f, 0f, 5650f); // Mylta
        PoiPositions[4] = new Vector3(6300f, 0f, 3300f); // Yasnaya
        PoiPositions[5] = new Vector3(4950f, 0f, 4650f); // School
        PoiPositions[6] = new Vector3(2500f, 0f, 5750f); // Prison
        PoiPositions[7] = new Vector3(3800f, 0f, 7100f); // Sosnovka 军事基地
        PoiPositions[8] = new Vector3(2200f, 0f, 3900f); // Gatka
        PoiPositions[9] = new Vector3(2100f, 0f, 900f);  // Zharki
    }

    void SetupRoads()
    {
        roads.Clear();
        roads.Add(new[] { new Vector2(2100, 900), new Vector2(2600, 1800), new Vector2(3900, 2200) });
        roads.Add(new[] { new Vector2(3900, 2200), new Vector2(4100, 4120) });
        roads.Add(new[] { new Vector2(3900, 2200), new Vector2(3000, 2300), new Vector2(1800, 1500) });
        roads.Add(new[] { new Vector2(4100, 4120), new Vector2(2200, 3900) });
        roads.Add(new[] { new Vector2(2200, 3900), new Vector2(1800, 1500) });
        roads.Add(new[] { new Vector2(4100, 4120), new Vector2(4950, 4650), new Vector2(6300, 3300) });
        roads.Add(new[] { new Vector2(4950, 4650), new Vector2(5900, 5650) });
        roads.Add(new[] { new Vector2(4100, 4120), new Vector2(3800, 7100) });
        roads.Add(new[] { new Vector2(3800, 7100), new Vector2(2500, 5750) });
        roads.Add(new[] { new Vector2(2500, 5750), new Vector2(2200, 3900) });
        roads.Add(new[] { new Vector2(5900, 5650), new Vector2(3800, 7100) });

        // 一条贯穿河流，从北方山区流向南海岸
        river = new[]
        {
            new Vector2(3600, 600), new Vector2(3450, 2000), new Vector2(3300, 3200),
            new Vector2(3500, 4300), new Vector2(3400, 5600), new Vector2(3600, 6600),
            new Vector2(3700, 7800)
        };
    }

    // ---------------------------------------------------------------- 地形函数
    float HeightAt(float x, float z)
    {
        float cx = x - MapSize * 0.5f;
        float cz = z - MapSize * 0.5f;
        float rad = Mathf.Sqrt(cx * cx + cz * cz) / (MapSize * 0.5f);

        float ang = Mathf.Atan2(cz, cx);
        float coastNoise = Mathf.PerlinNoise(Mathf.Cos(ang) * 2.3f + 31f, Mathf.Sin(ang) * 2.3f + 17f);
        float islandR = 0.80f + 0.13f * (coastNoise - 0.5f);
        float inland = Mathf.Clamp01((islandR - rad) / 0.34f);

        float hills = Mathf.PerlinNoise(x * 0.00042f + 11f, z * 0.00042f + 5f);
        float detail = Mathf.PerlinNoise(x * 0.0021f + 3f, z * 0.0021f + 9f);

        float h = inland * inland * 26f + inland * hills * 95f + inland * detail * 10f;

        // 北侧山地（Zharki / 北部高地）
        float north = Mathf.Clamp01((2500f - z) / 2200f);
        h += north * inland * Mathf.PerlinNoise(x * 0.0009f + 7f, z * 0.0009f + 2f) * 150f;

        // 军事基地所在的小岛地势平坦
        float military = Mathf.Clamp01(1f - Vector2.Distance(new Vector2(x, z), new Vector2(3800, 7100)) / 700f);
        h = Mathf.Lerp(h, 8f, military * 0.75f);

        if (rad > islandR) h = Mathf.Lerp(h, -30f, Mathf.Clamp01((rad - islandR) / 0.09f));
        return h;
    }

    float RiverDepth(float x, float z)
    {
        float best = float.MaxValue;
        for (int i = 0; i < river.Length - 1; i++)
        {
            float d = DistToSegment(new Vector2(x, z), river[i], river[i + 1]);
            if (d < best) best = d;
        }
        return best;
    }

    static float DistToSegment(Vector2 p, Vector2 a, Vector2 b)
    {
        Vector2 ab = b - a;
        float t = ab.sqrMagnitude < 0.0001f ? 0f : Mathf.Clamp01(Vector2.Dot(p - a, ab) / ab.sqrMagnitude);
        return Vector2.Distance(p, a + ab * t);
    }

    float RoadDistance(float x, float z)
    {
        float best = float.MaxValue;
        for (int r = 0; r < roads.Count; r++)
        {
            var line = roads[r];
            for (int i = 0; i < line.Length - 1; i++)
            {
                float minX = Mathf.Min(line[i].x, line[i + 1].x) - 30f;
                float maxX = Mathf.Max(line[i].x, line[i + 1].x) + 30f;
                float minZ = Mathf.Min(line[i].y, line[i + 1].y) - 30f;
                float maxZ = Mathf.Max(line[i].y, line[i + 1].y) + 30f;
                if (x < minX || x > maxX || z < minZ || z > maxZ) continue;
                float d = DistToSegment(new Vector2(x, z), line[i], line[i + 1]);
                if (d < best) best = d;
            }
        }
        return best;
    }

    // ---------------------------------------------------------------- 地形（分帧）
    IEnumerator BuildTerrainCo(Action<float, string> report)
    {
        if (report != null) report(0.08f, "计算地形高度");
        yield return null;

        TerrainData td = new TerrainData();
        td.heightmapResolution = hRes;
        td.size = new Vector3(MapSize, TerrainHeight, MapSize);
        td.alphamapResolution = aRes;
        td.baseMapResolution = 32;

        heightCache = new float[hRes, hRes];
        roadMap = new float[hRes, hRes];
        float step = MapSize / (hRes - 1);

        for (int y = 0; y < hRes; y++)
        {
            for (int x = 0; x < hRes; x++)
            {
                float wx = x * step;
                float wz = y * step;
                float h = HeightAt(wx, wz);

                float rd = RiverDepth(wx, wz);
                if (rd < 55f)
                {
                    float k = 1f - Mathf.Clamp01(rd / 55f);
                    h = Mathf.Lerp(h, -8f, k * k);
                }

                float dist = RoadDistance(wx, wz);
                roadMap[x, y] = dist;
                if (dist < 26f)
                {
                    float k = 1f - Mathf.Clamp01(dist / 26f);
                    h = Mathf.Lerp(h, Mathf.Min(h, 60f), k * 0.6f);
                }
                heightCache[x, y] = h;
            }
            if ((y & 31) == 0)
            {
                if (report != null) report(0.08f + 0.22f * (y / (float)hRes), "计算地形高度 " + Mathf.RoundToInt(100f * y / hRes) + "%");
                yield return null;
            }
        }

        // 公路二次平滑（沿路不起伏）
        for (int pass = 0; pass < 2; pass++)
        {
            for (int y = 1; y < hRes - 1; y++)
            {
                for (int x = 1; x < hRes - 1; x++)
                {
                    if (roadMap[x, y] > 16f) continue;
                    float avg = (heightCache[x - 1, y] + heightCache[x + 1, y] + heightCache[x, y - 1] + heightCache[x, y + 1]) * 0.25f;
                    heightCache[x, y] = Mathf.Lerp(heightCache[x, y], avg, 0.5f);
                }
            }
            yield return null;
        }

        float[,] norm = new float[hRes, hRes];
        for (int y = 0; y < hRes; y++)
            for (int x = 0; x < hRes; x++)
                norm[x, y] = Mathf.Clamp01(heightCache[x, y] / TerrainHeight);

        try { td.SetHeights(0, 0, norm); }
        catch (Exception e) { LastError = "写入高度图失败：" + e.Message; Debug.LogException(e); }

        if (report != null) report(0.34f, "划分草地/公路/沙滩/岩石");
        yield return null;

        // 地表分层：草地 / 公路土 / 沙滩 / 岩石
        TerrainLayer[] layers = new TerrainLayer[4];
        try
        {
            layers[0] = MakeLayer(Tex(grassMat, new Color(0.33f, 0.40f, 0.20f)), 9f);
            layers[1] = MakeLayer(Tex(roadMat, new Color(0.42f, 0.38f, 0.30f)), 7f);
            layers[2] = MakeLayer(MeshUtils.NoiseTexture(new Color(0.78f, 0.72f, 0.55f), 0.2f), 8f);
            layers[3] = MakeLayer(MeshUtils.NoiseTexture(new Color(0.48f, 0.47f, 0.45f), 0.25f), 12f);
            td.terrainLayers = layers;
        }
        catch (Exception e) { LastError = "地表材质失败：" + e.Message; Debug.LogException(e); }

        float aStep = MapSize / (aRes - 1);
        float[,,] splat = new float[aRes, aRes, 4];
        for (int y = 0; y < aRes; y++)
        {
            for (int x = 0; x < aRes; x++)
            {
                float wx = x * aStep, wz = y * aStep;
                float h = SampleHeightRaw(wx, wz);
                float slope = SampleSlope(wx, wz);

                float sand = 1f - Mathf.InverseLerp(0.5f, 3.2f, h);
                float rock = Mathf.Max(Mathf.InverseLerp(0.55f, 1.2f, slope), Mathf.InverseLerp(110f, 165f, h));
                float road = 1f - Mathf.InverseLerp(7f, 15f, SampleRoadDist(wx, wz));
                float grass = 1f;

                grass = Mathf.Max(0.02f, grass - sand - rock - road);
                float sum = grass + sand + rock + road + 0.001f;
                splat[y, x, 0] = grass / sum;
                splat[y, x, 1] = road / sum;
                splat[y, x, 2] = sand / sum;
                splat[y, x, 3] = rock / sum;
            }
            if ((y & 63) == 0)
            {
                if (report != null) report(0.34f + 0.30f * (y / (float)aRes), "铺地表 " + Mathf.RoundToInt(100f * y / aRes) + "%");
                yield return null;
            }
        }

        try { td.SetAlphamaps(0, 0, splat); }
        catch (Exception e) { LastError = "写入地表分层失败：" + e.Message; Debug.LogException(e); }

        if (report != null) report(0.66f, "创建地形对象");
        yield return null;

        GameObject go = null;
        try { go = Terrain.CreateTerrainGameObject(td); }
        catch (Exception e) { LastError = "创建地形失败：" + e.Message; Debug.LogException(e); }

        if (go != null)
        {
            go.name = "Erangel_Terrain";
            go.transform.position = Vector3.zero;
            Terrain = go.GetComponent<Terrain>();
            if (Terrain != null)
            {
                Terrain.heightmapPixelError = 26f;
                Terrain.drawInstanced = true;
                Terrain.castShadows = false;
                Terrain.drawTreesAndFoliage = false;
                Terrain.treeDistance = 0f;
            }
            var col = go.GetComponent<TerrainCollider>();
            if (col != null) col.enabled = true;
        }

        if (ChunksRoot == null)
        {
            var cr = new GameObject("Chunks");
            ChunksRoot = cr.transform;
        }
        yield return null;
    }

    TerrainLayer MakeLayer(Texture2D tex, float tile)
    {
        TerrainLayer l = new TerrainLayer();
        l.diffuseTexture = tex;
        l.tileSize = new Vector2(tile, tile);
        l.metallic = 0f;
        l.smoothness = 0.08f;
        return l;
    }

    float SampleRoadDist(float x, float z)
    {
        if (roadMap == null) return float.MaxValue;
        float step = MapSize / (hRes - 1);
        int ix = Mathf.Clamp(Mathf.RoundToInt(x / step), 0, hRes - 1);
        int iz = Mathf.Clamp(Mathf.RoundToInt(z / step), 0, hRes - 1);
        return roadMap[ix, iz];
    }

    float SampleHeightRaw(float x, float z)
    {
        if (heightCache == null) return 0f;
        float step = MapSize / (hRes - 1);
        int ix = Mathf.Clamp(Mathf.RoundToInt(x / step), 0, hRes - 1);
        int iz = Mathf.Clamp(Mathf.RoundToInt(z / step), 0, hRes - 1);
        return heightCache[ix, iz];
    }

    float SampleSlope(float x, float z)
    {
        float d = 6f;
        float hx = SampleHeightRaw(x + d, z) - SampleHeightRaw(x - d, z);
        float hz = SampleHeightRaw(x, z + d) - SampleHeightRaw(x, z - d);
        return Mathf.Sqrt(hx * hx + hz * hz) / (2f * d);
    }

    public float SampleHeight(Vector3 world)
    {
        if (Terrain != null) return Terrain.SampleHeight(world);
        return 0f;
    }

    // ---------------------------------------------------------------- 海水
    void BuildWater()
    {
        var plane = GameObject.CreatePrimitive(PrimitiveType.Plane);
        plane.name = "Sea";
        var col = plane.GetComponent<Collider>();
        if (col != null) Destroy(col);
        plane.transform.position = new Vector3(MapSize * 0.5f, -1.5f, MapSize * 0.5f);
        plane.transform.localScale = new Vector3(MapSize / 10f * 1.6f, 1f, MapSize / 10f * 1.6f);
        var mr = plane.GetComponent<MeshRenderer>();
        if (mr != null && waterMat != null) mr.sharedMaterial = waterMat;
    }

    // ---------------------------------------------------------------- 树林（分帧）
    IEnumerator PlaceTreesCo(Action<float, string> report)
    {
        if (report != null) report(0.84f, "撒树林");
        yield return null;

        var byChunk = new Dictionary<Vector2Int, List<Vector3>>();
        int placed = 0;
        for (int i = 0; i < 14000 && placed < 2200; i++)
        {
            float x = UnityEngine.Random.Range(600f, MapSize - 600f);
            float z = UnityEngine.Random.Range(600f, MapSize - 600f);
            float h = SampleHeightRaw(x, z);
            if (h < 4f || h > 125f) continue;
            if (SampleSlope(x, z) > 0.5f) continue;
            if (RoadDistance(x, z) < 9f) continue;

            bool nearPoi = false;
            for (int p = 0; p < PoiPositions.Length; p++)
            {
                if (Vector2.Distance(new Vector2(x, z), new Vector2(PoiPositions[p].x, PoiPositions[p].z)) < 135f)
                {
                    nearPoi = true;
                    break;
                }
            }
            if (nearPoi) continue;

            Vector2Int key = new Vector2Int((int)(x / ChunkSize), (int)(z / ChunkSize));
            if (!byChunk.ContainsKey(key)) byChunk[key] = new List<Vector3>();
            byChunk[key].Add(new Vector3(x, h, z));
            placed++;

            if ((i & 1023) == 0)
            {
                if (report != null) report(0.84f + 0.04f * (i / 14000f), "撒树林 " + placed + " 棵");
                yield return null;
            }
        }

        foreach (var kv in byChunk)
        {
            try
            {
                var parts = new List<CombineInstance>();
                foreach (var p in kv.Value)
                {
                    float s = UnityEngine.Random.Range(0.8f, 1.5f);
                    parts.Add(MeshUtils.Box(p + new Vector3(0, 3.0f * s, 0), new Vector3(0.55f * s, 6f * s, 0.55f * s), Quaternion.identity));
                    parts.Add(MeshUtils.Box(p + new Vector3(0, 7.4f * s, 0), new Vector3(4.6f * s, 4.2f * s, 4.6f * s), Quaternion.Euler(0, 45f * s, 0)));
                    parts.Add(MeshUtils.Box(p + new Vector3(0, 10.6f * s, 0), new Vector3(2.8f * s, 3.2f * s, 2.8f * s), Quaternion.Euler(0, 45f * s, 0)));
                }
                if (parts.Count == 0) continue;

                var go = new GameObject("Trees_" + kv.Key.x + "_" + kv.Key.y);
                go.transform.SetParent(GetChunk(kv.Key), true);
                var mf = go.AddComponent<MeshFilter>();
                mf.sharedMesh = MeshUtils.Merge(parts, "tree_chunk");
                var mr = go.AddComponent<MeshRenderer>();
                if (treeMat != null) mr.sharedMaterial = treeMat;
                mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            }
            catch (Exception e)
            {
                LastError = "树林合并失败：" + e.Message;
                Debug.LogException(e);
            }
            yield return null;
        }
    }

    Transform GetChunk(Vector2Int key)
    {
        if (ChunksRoot == null)
        {
            var cr = new GameObject("Chunks");
            ChunksRoot = cr.transform;
        }
        if (chunks.ContainsKey(key)) return chunks[key];
        var go = new GameObject("Chunk_" + key.x + "_" + key.y);
        go.transform.SetParent(ChunksRoot, false);
        go.transform.position = Vector3.zero;
        chunks[key] = go.transform;
        return go.transform;
    }

    // ---------------------------------------------------------------- 据点建筑（分帧）
    IEnumerator PlacePoiBuildingsCo(Action<float, string> report)
    {
        for (int p = 0; p < PoiPositions.Length; p++)
        {
            if (report != null) report(0.90f + 0.09f * (p / (float)PoiPositions.Length), "建设据点 " + PoiNames[p]);
            yield return null;

            try { BuildPoi(p); }
            catch (Exception e)
            {
                LastError = PoiNames[p] + " 建造失败：" + e.Message;
                Debug.LogException(e);
            }
        }
        Debug.Log("[COVEPVP] 战利品点位 " + LootPoints.Count + " 个");
    }

    void BuildPoi(int p)
    {
        var center = new Vector2(PoiPositions[p].x, PoiPositions[p].z);
        var used = new List<Vector2>();
        int count = p == 7 ? 16 : 12;

        for (int b = 0; b < count * 3 && used.Count < count; b++)
        {
            float ang = UnityEngine.Random.value * Mathf.PI * 2f;
            float rad = UnityEngine.Random.Range(12f, 165f);
            Vector2 pos2 = center + new Vector2(Mathf.Cos(ang), Mathf.Sin(ang)) * rad;

            bool overlap = false;
            foreach (var u in used) if (Vector2.Distance(u, pos2) < 26f) overlap = true;
            if (overlap) continue;

            float h = SampleHeightRaw(pos2.x, pos2.y);
            if (h < 2.5f) continue;

            used.Add(pos2);
            Vector3 pos = new Vector3(pos2.x, h, pos2.y);
            float yaw = Mathf.Round(UnityEngine.Random.Range(0f, 360f) / 90f) * 90f;

            float w = UnityEngine.Random.Range(8f, 12f);
            float d = UnityEngine.Random.Range(8f, 12f);
            int floors = p == 7 ? 1 : (UnityEngine.Random.value < 0.35f ? 2 : 1);

            var key = new Vector2Int((int)(pos.x / ChunkSize), (int)(pos.z / ChunkSize));
            GameObject bgo = BuildingBuilder.BuildHouse(
                pos, yaw, floors, w, d, concreteMat, GetChunk(key), LootPoints);
            if (bgo != null) bgo.name = PoiNames[p] + "_House_" + used.Count;

            // 建筑外掩体：木箱 / 集装箱
            for (int c = 0; c < 4; c++)
            {
                float ca = UnityEngine.Random.value * Mathf.PI * 2f;
                Vector2 cp = pos2 + new Vector2(Mathf.Cos(ca), Mathf.Sin(ca)) * UnityEngine.Random.Range(9f, 18f);
                float ch = SampleHeightRaw(cp.x, cp.y);
                if (ch < 2f) continue;
                var crate = GameObject.CreatePrimitive(PrimitiveType.Cube);
                crate.name = "Crate";
                var size = new Vector3(UnityEngine.Random.Range(1.2f, 2.4f), UnityEngine.Random.Range(1.0f, 1.7f), UnityEngine.Random.Range(1.2f, 2.4f));
                crate.transform.position = new Vector3(cp.x, ch + size.y * 0.5f, cp.y);
                crate.transform.rotation = Quaternion.Euler(0, UnityEngine.Random.Range(0f, 360f), 0);
                crate.transform.localScale = size;
                crate.transform.SetParent(GetChunk(key), true);
                var cmr = crate.GetComponent<MeshRenderer>();
                if (cmr != null && crateMat != null) cmr.sharedMaterial = crateMat;
                LootPoints.Add(new Vector3(cp.x, ch + 1.0f, cp.y));
            }
        }
    }
}

/// <summary>按玩家位置按需激活 / 关闭 1000m 区块，控制 draw call 与内存。</summary>
public class ChunkCuller : MonoBehaviour
{
    public Transform Target;
    public float Radius = 1250f;
    Transform root;
    float timer;

    public void Init(Transform chunksRoot, Transform target)
    {
        root = chunksRoot;
        Target = target;
    }

    void Update()
    {
        if (Target == null || root == null) return;
        timer -= Time.deltaTime;
        if (timer > 0f) return;
        timer = 0.6f;

        Vector3 p = Target.position;
        for (int i = 0; i < root.childCount; i++)
        {
            Transform c = root.GetChild(i);
            float cx = 0f, cz = 0f;
            string n = c.name;
            string[] sp = n.Split('_');
            if (sp.Length >= 3)
            {
                float.TryParse(sp[1], out cx);
                float.TryParse(sp[2], out cz);
                cx = (cx + 0.5f) * 1000f;
                cz = (cz + 0.5f) * 1000f;
            }
            float dist = Mathf.Sqrt((p.x - cx) * (p.x - cx) + (p.z - cz) * (p.z - cz));
            bool want = dist < Radius;
            if (c.gameObject.activeSelf != want) c.gameObject.SetActive(want);
        }
    }
}
