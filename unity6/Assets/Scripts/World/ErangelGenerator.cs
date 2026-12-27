using System.Collections;
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// 艾伦格（Erangel）8×8km 岛图复刻：
/// 主岛 + 南部索斯诺夫卡军事基地岛 + 两座跨海大桥 + 贯穿河流 + 22 个具名据点（街道网格城镇、港区、监狱、军事基地、发电站、学校、采石场…）。
/// 地形、道路、地表分层、树林、建筑全部程序化生成，按 1000m 区块合批。
/// </summary>
public class ErangelGenerator : MonoBehaviour
{
    public const float MapSize = 8000f;
    public const float TerrainHeight = 420f;
    public const float SeaLevel = -1.5f;

    public Terrain Terrain;
    public Transform ChunksRoot;

    public string[] PoiNames;
    public Vector3[] PoiPositions;
    public readonly List<Vector3> LootPoints = new List<Vector3>();

    // 据点：name / x / z / 半径 / 建筑数 / 样式
    struct Site
    {
        public string Name;
        public float X;
        public float Z;
        public float Radius;
        public int Count;
        public int Style;
        public float Base;

        public Site(string n, float x, float z, float r, int c, int s)
        {
            Name = n; X = x; Z = z; Radius = r; Count = c; Style = s; Base = 0f;
        }
    }

    Site[] sites;

    float[,] heightCache;
    float[,] roadMap;
    const int hRes = 513;
    const int aRes = 512;

    readonly List<Vector2[]> roads = new List<Vector2[]>();
    Vector2[] river;

    Material grassMat, roadMat, sandMat, rockMat, concreteMat, metalMat, woodMat, waterMat, roofMat, treeLeafMat;

    readonly Dictionary<Vector2Int, TownBuilder.Batch> batches = new Dictionary<Vector2Int, TownBuilder.Batch>();

    public string LastError { get; private set; }

    // ================================================================ 入口
    public void Generate()
    {
        var stack = new Stack();
        stack.Push(GenerateCo(null));
        while (stack.Count > 0)
        {
            var it = (IEnumerator)stack.Peek();
            bool moved;
            try { moved = it.MoveNext(); }
            catch (System.Exception e) { Debug.LogException(e); break; }
            if (!moved) { stack.Pop(); continue; }
            var inner = it.Current as IEnumerator;
            if (inner != null) stack.Push(inner);
        }
    }

    public IEnumerator GenerateCo(System.Action<float, string> report)
    {
        UnityEngine.Random.InitState(20261227);

        yield return Step(report, 0.02f, "生成地表材质", CreateMaterials);
        yield return Step(report, 0.04f, "布置艾伦格据点与路网", () => { SetupSites(); SetupRoads(); });
        yield return BuildTerrainCo(report);
        yield return Step(report, 0.74f, "注入海水", BuildWater);
        yield return BuildBridges(report);
        yield return PlaceTreesCo(report);
        yield return BuildTownsCo(report);
        yield return Step(report, 0.99f, "合并区块", FlushChunks);

        if (report != null) report(1f, "艾伦格就绪");
        Debug.Log("[COVEPVP] 艾伦格生成完成：据点 " + PoiNames.Length + " 个，战利品点 " + LootPoints.Count);
    }

    IEnumerator Step(System.Action<float, string> report, float p, string label, System.Action action)
    {
        if (report != null) report(p, label);
        yield return null;
        try { action(); }
        catch (System.Exception e)
        {
            LastError = label + " 失败：" + e.Message;
            Debug.LogException(e);
        }
    }

    // ================================================================ 材质
    void CreateMaterials()
    {
        grassMat = MeshUtils.Mat(new Color(0.36f, 0.43f, 0.24f));
        roadMat = MeshUtils.Mat(new Color(0.28f, 0.27f, 0.26f));
        sandMat = MeshUtils.Mat(new Color(0.80f, 0.75f, 0.60f));
        rockMat = MeshUtils.Mat(new Color(0.46f, 0.45f, 0.43f));
        concreteMat = MeshUtils.Mat(new Color(0.70f, 0.69f, 0.66f));
        metalMat = MeshUtils.Mat(new Color(0.36f, 0.38f, 0.40f));
        woodMat = MeshUtils.Mat(new Color(0.46f, 0.34f, 0.22f));
        waterMat = MeshUtils.Mat(new Color(0.09f, 0.24f, 0.33f));
        roofMat = MeshUtils.Mat(new Color(0.55f, 0.35f, 0.30f));
        treeLeafMat = MeshUtils.Mat(new Color(0.18f, 0.32f, 0.16f));
    }

    // ================================================================ 据点表（对照官方艾伦格地图相对位置）
    void SetupSites()
    {
        sites = new[]
        {
            new Site("Pochinki",        4200f, 4150f, 150f, 40, 0),
            new Site("Rozhok",          3900f, 5250f, 120f, 26, 0),
            new Site("Georgopol",       1800f, 5750f, 150f, 30, 1),
            new Site("Georgopol South", 1850f, 4880f, 140f, 26, 1),
            new Site("Yasnaya Polyana", 6380f, 5050f, 150f, 34, 2),
            new Site("Mylta",           5900f, 2900f, 140f, 30, 3),
            new Site("Mylta Power",     6500f, 2250f, 140f, 10, 7),
            new Site("School",          4400f, 4780f, 100f, 10, 8),
            new Site("Prison",          5400f, 6480f, 120f, 12, 5),
            new Site("Sosnovka Base",   4950f,  950f, 320f, 34, 6),
            new Site("Gatka",           2200f, 3900f, 110f, 16, 4),
            new Site("Zharki",          1650f, 7480f, 100f, 14, 4),
            new Site("Primorsk",        1400f, 2620f, 110f, 16, 4),
            new Site("Ferry Pier",      1700f, 1720f,  90f,  6, 9),
            new Site("Quarry",          2600f, 2480f, 170f,  8, 10),
            new Site("Shelter",         5050f, 2400f, 100f,  6, 11),
            new Site("Novorepnoye",     4700f, 1520f, 110f, 14, 4),
            new Site("Stalber",         4580f, 7000f, 140f,  6, 12),
            new Site("Kameshki",        6250f, 7180f, 100f, 12, 4),
            new Site("Lipovka",         6650f, 6250f, 100f, 10, 4),
            new Site("Severny",         3400f, 7420f, 100f, 12, 4),
            new Site("Ruins",           4560f, 5860f, 100f,  8, 13)
        };

        PoiNames = new string[sites.Length];
        PoiPositions = new Vector3[sites.Length];
        for (int i = 0; i < sites.Length; i++)
        {
            PoiNames[i] = sites[i].Name;
            float b = HeightBase(sites[i].X, sites[i].Z);
            sites[i].Base = Mathf.Max(b, 4f);
            PoiPositions[i] = new Vector3(sites[i].X, sites[i].Base, sites[i].Z);
        }
    }

    void SetupRoads()
    {
        roads.Clear();

        // 主干线：Zharki – Severny – Stalber – Ruins – School – Pochinki – Shelter – Mylta
        roads.Add(new[] { V(1650, 7480), V(2500, 7500), V(3400, 7420), V(4100, 7350), V(4580, 7000), V(4600, 6400), V(4560, 5860), V(4460, 5300), V(4400, 4780), V(4260, 4400), V(4200, 4150), V(4600, 3600), V(5100, 3150), V(5900, 2900) });
        // 西线：Zharki – Georgopol – Georgopol South – Gatka – Quarry – Primorsk – Ferry Pier
        roads.Add(new[] { V(1650, 7480), V(1620, 6600), V(1800, 5750), V(1820, 5300), V(1850, 4880), V(2050, 4400), V(2200, 3900), V(2450, 3300), V(2600, 2480), V(1900, 2450), V(1400, 2620), V(1520, 2100), V(1700, 1720) });
        // 北线：Georgopol South – Rozhok – School
        roads.Add(new[] { V(1850, 4880), V(2600, 5050), V(3300, 5180), V(3900, 5250), V(4300, 5000), V(4400, 4780) });
        // 东线：Rozhok – Ruins – Prison – Kameshki
        roads.Add(new[] { V(3900, 5250), V(4300, 5500), V(4560, 5860), V(5000, 6200), V(5400, 6480), V(5900, 6900), V(6250, 7180) });
        roads.Add(new[] { V(6250, 7180), V(6600, 6700), V(6650, 6250), V(6500, 5700), V(6380, 5050) });
        // 南线：Pochinki – Yasnaya；Mylta – Mylta Power
        roads.Add(new[] { V(4200, 4150), V(4900, 4400), V(5600, 4700), V(6380, 5050) });
        roads.Add(new[] { V(5900, 2900), V(6200, 2600), V(6500, 2250) });
        // 东桥：Mylta – 军事基地岛
        roads.Add(new[] { V(5900, 2900), V(5750, 2400), V(5700, 2050), V(5700, 1600), V(5000, 1400), V(4950, 950) });
        // 西桥：Ferry Pier – 军事基地岛
        roads.Add(new[] { V(1700, 1720), V(2500, 1780), V(3400, 1830), V(3450, 1500), V(3900, 1200), V(4300, 1050), V(4950, 950) });
        // 军事基地跑道
        roads.Add(new[] { V(4300, 950), V(5600, 950) });

        // 河流：北部山区 → Georgopol 南北之间 → 西海岸入海
        river = new[]
        {
            V(3500, 7200), V(3150, 6300), V(2750, 5900), V(2150, 5560), V(1700, 5350), V(1300, 5100), V(1100, 4700)
        };
    }

    static Vector2 V(float x, float z) { return new Vector2(x, z); }

    // ================================================================ 地形基函数
    static float Blob(float x, float z, float cx, float cz, float rx, float rz, float p)
    {
        float dx = Mathf.Abs(x - cx) / rx;
        float dz = Mathf.Abs(z - cz) / rz;
        return 1f - Mathf.Pow(Mathf.Pow(dx, p) + Mathf.Pow(dz, p), 1f / p);
    }

    float LandValue(float x, float z)
    {
        float land = Blob(x, z, 4000f, 4450f, 2960f, 2500f, 3.0f);          // 主岛
        land = Mathf.Max(land, Blob(x, z, 1980f, 5580f, 760f, 860f, 2.3f));  // 西岸 Georgopol
        land = Mathf.Max(land, Blob(x, z, 1900f, 7250f, 760f, 700f, 2.3f));  // 西北 Zharki 岬角
        land = Mathf.Max(land, Blob(x, z, 3300f, 7350f, 880f, 500f, 2.3f));  // 北岸 Severny
        land = Mathf.Max(land, Blob(x, z, 4600f, 7100f, 760f, 620f, 2.3f));  // 北部山地 Stalber
        land = Mathf.Max(land, Blob(x, z, 5900f, 6600f, 900f, 720f, 2.3f));  // 东北岸
        land = Mathf.Max(land, Blob(x, z, 6420f, 6950f, 820f, 700f, 2.3f));  // Kameshki 一带
        land = Mathf.Max(land, Blob(x, z, 6650f, 5250f, 840f, 900f, 2.3f));  // 东岸 Yasnaya
        land = Mathf.Max(land, Blob(x, z, 6480f, 2320f, 760f, 700f, 2.3f));  // 东南 Mylta Power
        land = Mathf.Max(land, Blob(x, z, 6100f, 3300f, 880f, 860f, 2.3f));  // 东南 Mylta
        land = Mathf.Max(land, Blob(x, z, 1480f, 2620f, 760f, 820f, 2.3f));  // 西南 Primorsk
        land = Mathf.Max(land, Blob(x, z, 1680f, 1880f, 620f, 560f, 2.3f));  // 西南 Ferry Pier
        land = Mathf.Max(land, Blob(x, z, 4900f, 1000f, 1240f, 720f, 2.2f)); // 南部索斯诺夫卡军事基地岛
        land = Mathf.Min(land * 1.05f, 1f);

        float n = Mathf.PerlinNoise(x * 0.00075f + 13f, z * 0.00075f + 7f);
        land += (n - 0.5f) * 0.14f;
        float n2 = Mathf.PerlinNoise(x * 0.0022f + 41f, z * 0.0022f + 17f);
        land += (n2 - 0.5f) * 0.05f;

        // 两岛之间的海峡
        if (z > 1780f && z < 1960f && x > 3050f && x < 5960f) land = Mathf.Min(land, -0.06f);

        return land;
    }

    float HeightBase(float x, float z)
    {
        float land = LandValue(x, z);
        float inland = Mathf.Clamp01(land / 0.28f);

        float hills = Mathf.PerlinNoise(x * 0.00055f + 11f, z * 0.00055f + 5f);
        float mid = Mathf.PerlinNoise(x * 0.0015f + 3f, z * 0.0015f + 9f);
        float detail = Mathf.PerlinNoise(x * 0.006f + 21f, z * 0.006f + 33f);

        float h = inland * (14f + hills * 42f + mid * 14f + detail * 2.5f);

        // 北部山地（Stalber / Prison 一带）
        float mtn = Mathf.Clamp01(1f - Vector2.Distance(new Vector2(x, z), new Vector2(4580f, 6900f)) / 1200f);
        h += mtn * mtn * (70f + hills * 70f);
        float prisonHill = Mathf.Clamp01(1f - Vector2.Distance(new Vector2(x, z), new Vector2(5400f, 6480f)) / 700f);
        h += prisonHill * prisonHill * 40f;

        // 采石场下切
        float quarry = Mathf.Clamp01(1f - Vector2.Distance(new Vector2(x, z), new Vector2(2600f, 2480f)) / 260f);
        h -= quarry * quarry * 34f * inland;

        if (land < 0f) h = Mathf.Lerp(h, -32f, Mathf.Clamp01(-land / 0.10f));
        else h = Mathf.Lerp(-6f, h, Mathf.Clamp01(land / 0.05f));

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
                float minX = Mathf.Min(line[i].x, line[i + 1].x) - 34f;
                float maxX = Mathf.Max(line[i].x, line[i + 1].x) + 34f;
                float minZ = Mathf.Min(line[i].y, line[i + 1].y) - 34f;
                float maxZ = Mathf.Max(line[i].y, line[i + 1].y) + 34f;
                if (x < minX || x > maxX || z < minZ || z > maxZ) continue;
                float d = DistToSegment(new Vector2(x, z), line[i], line[i + 1]);
                if (d < best) best = d;
            }
        }
        return best;
    }

    // ================================================================ 地形
    IEnumerator BuildTerrainCo(System.Action<float, string> report)
    {
        if (report != null) report(0.06f, "计算艾伦格地形");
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
                float wx = x * step, wz = y * step;
                float h = HeightBase(wx, wz);

                float rd = RiverDepth(wx, wz);
                if (rd < 46f)
                {
                    float k = 1f - Mathf.Clamp01(rd / 46f);
                    h = Mathf.Lerp(h, SeaLevel - 3.5f, k * k);
                }

                for (int s = 0; s < sites.Length; s++)
                {
                    float d = Vector2.Distance(new Vector2(wx, wz), new Vector2(sites[s].X, sites[s].Z));
                    float r = sites[s].Radius + 70f;
                    if (d < r)
                    {
                        float k = 1f - Mathf.Clamp01(d / r);
                        h = Mathf.Lerp(h, sites[s].Base, k * 0.92f);
                    }
                }

                float dist = RoadDistance(wx, wz);
                roadMap[x, y] = dist;
                if (dist < 30f)
                {
                    float k = 1f - Mathf.Clamp01(dist / 30f);
                    h = Mathf.Lerp(h, Mathf.Max(h, SeaLevel + 6f), k * 0.65f);
                }

                heightCache[x, y] = h;
            }
            if ((y & 31) == 0)
            {
                if (report != null) report(0.06f + 0.24f * (y / (float)hRes), "地形高度 " + Mathf.RoundToInt(100f * y / hRes) + "%");
                yield return null;
            }
        }

        for (int pass = 0; pass < 3; pass++)
        {
            for (int y = 1; y < hRes - 1; y++)
            {
                for (int x = 1; x < hRes - 1; x++)
                {
                    if (roadMap[x, y] > 18f) continue;
                    float avg = (heightCache[x - 1, y] + heightCache[x + 1, y] + heightCache[x, y - 1] + heightCache[x, y + 1]) * 0.25f;
                    heightCache[x, y] = Mathf.Lerp(heightCache[x, y], avg, 0.55f);
                }
            }
            yield return null;
        }

        float[,] norm = new float[hRes, hRes];
        for (int y = 0; y < hRes; y++)
            for (int x = 0; x < hRes; x++)
                norm[x, y] = Mathf.Clamp01(heightCache[x, y] / TerrainHeight);

        try { td.SetHeights(0, 0, norm); }
        catch (System.Exception e) { LastError = "写入高度图失败：" + e.Message; Debug.LogException(e); }

        if (report != null) report(0.32f, "铺设草地/公路/沙滩");
        yield return null;

        try
        {
            TerrainLayer[] layers = new TerrainLayer[4];
            layers[0] = MakeLayer(MeshUtils.NoiseTexture(new Color(0.36f, 0.43f, 0.24f), 0.35f), 11f);
            layers[1] = MakeLayer(MeshUtils.NoiseTexture(new Color(0.26f, 0.25f, 0.24f), 0.2f), 9f);
            layers[2] = MakeLayer(MeshUtils.NoiseTexture(new Color(0.80f, 0.75f, 0.60f), 0.18f), 9f);
            layers[3] = MakeLayer(MeshUtils.NoiseTexture(new Color(0.46f, 0.45f, 0.43f), 0.28f), 13f);
            td.terrainLayers = layers;
        }
        catch (System.Exception e) { LastError = "地表材质失败：" + e.Message; Debug.LogException(e); }

        float aStep = MapSize / (aRes - 1);
        float[,,] splat = new float[aRes, aRes, 4];
        for (int y = 0; y < aRes; y++)
        {
            for (int x = 0; x < aRes; x++)
            {
                float wx = x * aStep, wz = y * aStep;
                float h = SampleHeightRaw(wx, wz);
                float slope = SampleSlope(wx, wz);

                float sand = 1f - Mathf.InverseLerp(SeaLevel + 1.2f, SeaLevel + 4.5f, h);
                float rock = Mathf.Max(Mathf.InverseLerp(0.62f, 1.25f, slope), Mathf.InverseLerp(120f, 175f, h));
                float road = 1f - Mathf.InverseLerp(9f, 18f, SampleRoadDist(wx, wz));
                float grass = 1f;

                grass = Mathf.Max(0.03f, grass - sand - rock - road);
                float sum = grass + sand + rock + road + 0.001f;
                splat[y, x, 0] = grass / sum;
                splat[y, x, 1] = road / sum;
                splat[y, x, 2] = sand / sum;
                splat[y, x, 3] = rock / sum;
            }
            if ((y & 63) == 0)
            {
                if (report != null) report(0.32f + 0.34f * (y / (float)aRes), "铺地表 " + Mathf.RoundToInt(100f * y / aRes) + "%");
                yield return null;
            }
        }

        try { td.SetAlphamaps(0, 0, splat); }
        catch (System.Exception e) { LastError = "写入地表分层失败：" + e.Message; Debug.LogException(e); }

        if (report != null) report(0.68f, "创建地形");
        yield return null;

        GameObject go = null;
        try { go = Terrain.CreateTerrainGameObject(td); }
        catch (System.Exception e) { LastError = "创建地形失败：" + e.Message; Debug.LogException(e); }

        if (go != null)
        {
            go.name = "Erangel_Terrain";
            go.transform.position = Vector3.zero;
            Terrain = go.GetComponent<Terrain>();
            if (Terrain != null)
            {
                Terrain.heightmapPixelError = 24f;
                Terrain.drawInstanced = true;
                Terrain.castShadows = false;
                Terrain.drawTreesAndFoliage = false;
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
        l.smoothness = 0.05f;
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

    // ================================================================ 海面
    void BuildWater()
    {
        var plane = GameObject.CreatePrimitive(PrimitiveType.Plane);
        plane.name = "Sea";
        var col = plane.GetComponent<Collider>();
        if (col != null) Destroy(col);
        plane.transform.position = new Vector3(MapSize * 0.5f, SeaLevel, MapSize * 0.5f);
        plane.transform.localScale = new Vector3(MapSize / 10f * 1.3f, 1f, MapSize / 10f * 1.3f);
        var mr = plane.GetComponent<MeshRenderer>();
        if (mr != null && waterMat != null) mr.sharedMaterial = waterMat;
    }

    // ================================================================ 跨海大桥
    IEnumerator BuildBridges(System.Action<float, string> report)
    {
        if (report != null) report(0.76f, "架设跨海大桥");
        yield return null;
        try
        {
            Bridge(5700f, 1600f, 2100f, 14f);   // 东桥：Mylta → 军事基地岛
            Bridge(3400f, 1480f, 1980f, 14f);   // 西桥：Ferry Pier → 军事基地岛
        }
        catch (System.Exception e) { LastError = "大桥失败：" + e.Message; Debug.LogException(e); }
    }

    void Bridge(float x, float z0, float z1, float width)
    {
        var b = GetBatch(x, (z0 + z1) * 0.5f);
        float deckY = SeaLevel + 6.5f;
        float len = Mathf.Abs(z1 - z0);
        float cz = (z0 + z1) * 0.5f;

        b.Add(concreteMat, new Vector3(x, deckY, cz), new Vector3(width, 0.6f, len), Quaternion.identity);
        b.Add(metalMat, new Vector3(x - width * 0.5f, deckY + 0.7f, cz), new Vector3(0.3f, 1.1f, len), Quaternion.identity);
        b.Add(metalMat, new Vector3(x + width * 0.5f, deckY + 0.7f, cz), new Vector3(0.3f, 1.1f, len), Quaternion.identity);

        int piers = Mathf.Max(2, Mathf.RoundToInt(len / 55f));
        for (int i = 0; i <= piers; i++)
        {
            float pz = z0 + (z1 - z0) * (i / (float)piers);
            b.Add(concreteMat, new Vector3(x, deckY * 0.5f - 1f, pz), new Vector3(width * 0.7f, deckY + 2f, 3.2f), Quaternion.identity);
        }
        b.Add(concreteMat, new Vector3(x, deckY - 1.2f, z0 + 14f), new Vector3(width, 0.6f, 32f), Quaternion.Euler(-6f, 0f, 0f));
        b.Add(concreteMat, new Vector3(x, deckY - 1.2f, z1 - 14f), new Vector3(width, 0.6f, 32f), Quaternion.Euler(6f, 0f, 0f));
    }

    // ================================================================ 树林
    IEnumerator PlaceTreesCo(System.Action<float, string> report)
    {
        if (report != null) report(0.78f, "种植树林");
        yield return null;

        Vector2[] forests =
        {
            new Vector2(2600f, 6300f), new Vector2(3500f, 6100f), new Vector2(4300f, 6600f),
            new Vector2(5600f, 6900f), new Vector2(6900f, 4600f), new Vector2(6400f, 6000f),
            new Vector2(2700f, 3300f), new Vector2(4200f, 2700f), new Vector2(5200f, 3400f),
            new Vector2(1500f, 4000f), new Vector2(2100f, 5200f), new Vector2(3600f, 4700f),
            new Vector2(4900f, 5500f), new Vector2(5800f, 4300f)
        };

        var byChunk = new Dictionary<Vector2Int, List<Vector3>>();
        int placed = 0;
        for (int i = 0; i < 26000 && placed < 3000; i++)
        {
            float x, z;
            if (UnityEngine.Random.value < 0.78f)
            {
                Vector2 f = forests[UnityEngine.Random.Range(0, forests.Length)];
                x = f.x + (UnityEngine.Random.value - 0.5f) * 1300f;
                z = f.y + (UnityEngine.Random.value - 0.5f) * 1300f;
            }
            else
            {
                x = UnityEngine.Random.Range(600f, MapSize - 600f);
                z = UnityEngine.Random.Range(600f, MapSize - 600f);
            }
            if (x < 300f || x > MapSize - 300f || z < 300f || z > MapSize - 300f) continue;

            float h = SampleHeightRaw(x, z);
            if (h < SeaLevel + 2.5f || h > 150f) continue;
            if (SampleSlope(x, z) > 0.55f) continue;
            if (RoadDistance(x, z) < 12f) continue;

            bool nearSite = false;
            for (int s = 0; s < sites.Length; s++)
            {
                if (Vector2.Distance(new Vector2(x, z), new Vector2(sites[s].X, sites[s].Z)) < sites[s].Radius + 24f) { nearSite = true; break; }
            }
            if (nearSite) continue;

            var key = new Vector2Int((int)(x / 1000f), (int)(z / 1000f));
            if (!byChunk.ContainsKey(key)) byChunk[key] = new List<Vector3>();
            byChunk[key].Add(new Vector3(x, h, z));
            placed++;

            if ((i & 2047) == 0)
            {
                if (report != null) report(0.78f + 0.05f * (placed / 3000f), "种植树林 " + placed + " 棵");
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
                    float s = UnityEngine.Random.Range(0.9f, 1.7f);
                    parts.Add(MeshUtils.Box(p + new Vector3(0f, 3.2f * s, 0f), new Vector3(0.5f * s, 6.4f * s, 0.5f * s), Quaternion.identity));
                    parts.Add(MeshUtils.Box(p + new Vector3(0f, 8f * s, 0f), new Vector3(5.2f * s, 5.2f * s, 5.2f * s), Quaternion.Euler(0f, 45f * s, 0f)));
                    parts.Add(MeshUtils.Box(p + new Vector3(0f, 11.4f * s, 0f), new Vector3(3.2f * s, 3.4f * s, 3.2f * s), Quaternion.Euler(0f, 45f * s, 0f)));
                }
                if (parts.Count == 0) continue;

                var go = new GameObject("Trees_" + kv.Key.x + "_" + kv.Key.y);
                go.transform.SetParent(ChunksRoot, true);
                var mf = go.AddComponent<MeshFilter>();
                mf.sharedMesh = MeshUtils.Merge(parts, "trees");
                var mr = go.AddComponent<MeshRenderer>();
                if (treeLeafMat != null) mr.sharedMaterial = treeLeafMat;
                mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            }
            catch (System.Exception e) { LastError = "树林合并失败：" + e.Message; Debug.LogException(e); }
            yield return null;
        }
    }

    // ================================================================ 据点建筑
    IEnumerator BuildTownsCo(System.Action<float, string> report)
    {
        TownBuilder.Wall = concreteMat;
        TownBuilder.Roof = roofMat;
        TownBuilder.Metal = metalMat;
        TownBuilder.Wood = woodMat;
        TownBuilder.Ground = SampleHeightRaw;
        TownBuilder.ChunkAt = GetBatch;
        TownBuilder.Loot = LootPoints;

        for (int i = 0; i < sites.Length; i++)
        {
            if (report != null) report(0.85f + 0.13f * (i / (float)sites.Length), "建造 " + sites[i].Name);
            yield return null;
            try
            {
                var s = sites[i];
                if (s.Style <= 4) TownBuilder.Town(s.X, s.Z, s.Radius, s.Count, s.Style);
                else TownBuilder.Compound(s.X, s.Z, s.Radius, s.Style);
            }
            catch (System.Exception e)
            {
                LastError = sites[i].Name + " 建造失败：" + e.Message;
                Debug.LogException(e);
            }
        }
        Debug.Log("[COVEPVP] 据点 " + sites.Length + " 个，战利品点 " + LootPoints.Count + " 个");
    }

    TownBuilder.Batch GetBatch(float x, float z)
    {
        var key = new Vector2Int((int)(x / 1000f), (int)(z / 1000f));
        TownBuilder.Batch b;
        if (!batches.TryGetValue(key, out b))
        {
            b = new TownBuilder.Batch();
            var go = new GameObject("Chunk_" + key.x + "_" + key.y);
            go.transform.SetParent(ChunksRoot, false);
            b.Root = go.transform;
            batches[key] = b;
        }
        return b;
    }

    void FlushChunks()
    {
        foreach (var kv in batches)
        {
            var root = kv.Value.Root;
            if (root == null) continue;
            foreach (var g in kv.Value.Groups)
            {
                if (g.Value == null || g.Value.Count == 0) continue;
                try
                {
                    var child = new GameObject("geo");
                    child.transform.SetParent(root, false);
                    var mf = child.AddComponent<MeshFilter>();
                    var mesh = MeshUtils.Merge(g.Value, "chunk_geo");
                    mf.sharedMesh = mesh;
                    var mr = child.AddComponent<MeshRenderer>();
                    mr.sharedMaterial = g.Key;
                    var mc = child.AddComponent<MeshCollider>();
                    mc.sharedMesh = mesh;
                    mc.convex = false;
                }
                catch (System.Exception e) { LastError = "区块合并失败：" + e.Message; Debug.LogException(e); }
            }
        }
        batches.Clear();
    }
}

/// <summary>按玩家位置按需激活 / 关闭 1000m 区块。</summary>
public class ChunkCuller : MonoBehaviour
{
    public Transform Target;
    public float Radius = 1600f;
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
        timer = 0.7f;

        Vector3 p = Target.position;
        for (int i = 0; i < root.childCount; i++)
        {
            Transform c = root.GetChild(i);
            float cx = 0f, cz = 0f;
            string[] sp = c.name.Split('_');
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
