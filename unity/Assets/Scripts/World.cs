using System.Collections.Generic;
using UnityEngine;

// 地图定义：PUBG 风格的大岛战场与沙漠战场。地形、道路、据点、建筑全部程序化生成。
public class MapSpec
{
    public string id;
    public string title;
    public string tip;
    public Color sky;
    public Color ground;
    public Color groundLine;
    public Color fog;
    public Color road;
    public Color water;
    public Color leaf;
    public Color rock;
    public Color[] mats = new Color[6];   // 0 墙 1 墙2 2 地面 3 边条 4 金属 5 木
    public int style;                     // 0 海岛 1 沙漠
    public int seed;
}

public struct PoiInfo
{
    public string name;
    public Vector3 pos;
    public float r;
}

public static class World
{
    public const float Half = 4000f;

    public static readonly List<MapSpec> All = new List<MapSpec>();
    public static readonly List<PoiInfo> Pois = new List<PoiInfo>();
    public static Vector3[] Spawns = new Vector3[0];

    struct Def
    {
        public string name;
        public float x, z, r;
        public int kind;
        public Def(string n, float x, float z, float r, int k) { name = n; this.x = x; this.z = z; this.r = r; kind = k; }
    }

    static readonly Def[] IslandDefs = new Def[]
    {
        new Def("旧城主城", 0f, 0f, 700f, 0),
        new Def("北湾港", -2750f, 1650f, 560f, 1),
        new Def("铁炉工业区", 2400f, 1250f, 580f, 2),
        new Def("雷达山", 2550f, 2950f, 500f, 3),
        new Def("麦田村", -2050f, -2500f, 480f, 4),
        new Def("断崖采石场", -2900f, -850f, 470f, 5),
        new Def("湖畔渔村", -1600f, 200f, 380f, 4),
        new Def("公路加油站", 1050f, 2150f, 240f, 6),
        new Def("南哨所", 2050f, -2150f, 300f, 7),
        new Def("水电站", 1450f, -650f, 420f, 2),
        new Def("西岭农场", -350f, -1450f, 340f, 4)
    };

    static readonly Def[] DesertDefs = new Def[]
    {
        new Def("沙丘镇", 0f, 0f, 640f, 0),
        new Def("旧油井", -2400f, 1300f, 520f, 8),
        new Def("南矿场", 2300f, -900f, 520f, 9),
        new Def("公路检查站", -700f, -2300f, 300f, 7),
        new Def("半埋废墟", 1400f, 2300f, 420f, 10),
        new Def("沙丘加油站", 900f, 600f, 240f, 6)
    };

    static readonly Vector3[][] IslandRoads = new Vector3[][]
    {
        new Vector3[]{ new Vector3(0,0,0), new Vector3(-500,300,0), new Vector3(-1200,600,0),
                       new Vector3(-2000,1100,0), new Vector3(-2750,1650,0) },
        new Vector3[]{ new Vector3(0,0,0), new Vector3(700,300,0), new Vector3(1500,800,0), new Vector3(2400,1250,0) },
        new Vector3[]{ new Vector3(2400,1250,0), new Vector3(2500,2100,0), new Vector3(2550,2950,0) },
        new Vector3[]{ new Vector3(0,0,0), new Vector3(-600,-800,0), new Vector3(-1300,-1700,0), new Vector3(-2050,-2500,0) },
        new Vector3[]{ new Vector3(0,0,0), new Vector3(-900,-300,0), new Vector3(-2000,-600,0), new Vector3(-2900,-850,0) },
        new Vector3[]{ new Vector3(0,0,0), new Vector3(700,-350,0), new Vector3(1450,-650,0),
                       new Vector3(1800,-1400,0), new Vector3(2050,-2150,0) },
        new Vector3[]{ new Vector3(0,0,0), new Vector3(400,900,0), new Vector3(1050,2150,0) },
        new Vector3[]{ new Vector3(-2900,-850,0), new Vector3(-2600,-1600,0), new Vector3(-2050,-2500,0) },
        new Vector3[]{ new Vector3(-2750,1650,0), new Vector3(-1200,2600,0), new Vector3(600,2900,0), new Vector3(2550,2950,0) }
    };

    static readonly Vector3[][] DesertRoads = new Vector3[][]
    {
        new Vector3[]{ new Vector3(-2400,1300,0), new Vector3(-1600,700,0), new Vector3(-800,300,0), new Vector3(0,0,0) },
        new Vector3[]{ new Vector3(0,0,0), new Vector3(600,300,0), new Vector3(900,600,0) },
        new Vector3[]{ new Vector3(0,0,0), new Vector3(700,-300,0), new Vector3(1500,-600,0), new Vector3(2300,-900,0) },
        new Vector3[]{ new Vector3(0,0,0), new Vector3(-300,-900,0), new Vector3(-700,-2300,0) },
        new Vector3[]{ new Vector3(0,0,0), new Vector3(600,1000,0), new Vector3(1400,2300,0) }
    };

    static World()
    {
        var island = new MapSpec
        {
            id = "island", title = "格里恩岛", style = 0, seed = 7,
            tip = "8×8 公里海岛 · 11 个据点：旧城主城巷战、北湾港集装箱、铁炉工业区、雷达山、麦田村、断崖采石场、湖畔渔村、加油站、南哨所、水电站、西岭农场。可上楼顶、翻窗、翻墙。",
            sky = new Color(0.55f, 0.69f, 0.80f), ground = new Color(0.40f, 0.46f, 0.36f),
            groundLine = new Color(0.52f, 0.58f, 0.47f), fog = new Color(0.62f, 0.73f, 0.80f),
            road = new Color(0.20f, 0.20f, 0.21f), water = new Color(0.13f, 0.32f, 0.42f),
            leaf = new Color(0.22f, 0.36f, 0.22f), rock = new Color(0.44f, 0.44f, 0.42f)
        };
        island.mats[0] = new Color(0.72f, 0.69f, 0.62f);
        island.mats[1] = new Color(0.60f, 0.57f, 0.52f);
        island.mats[2] = new Color(0.47f, 0.46f, 0.43f);
        island.mats[3] = new Color(0.34f, 0.34f, 0.33f);
        island.mats[4] = new Color(0.42f, 0.46f, 0.48f);
        island.mats[5] = new Color(0.48f, 0.37f, 0.24f);

        var desert = new MapSpec
        {
            id = "desert", title = "米拉玛沙漠", style = 1, seed = 21,
            tip = "8×8 公里沙漠 · 6 个据点：沙丘镇平顶房、旧油井储罐、南矿场、公路检查站、半埋废墟、沙丘加油站。视野开阔，远距离对枪为主。",
            sky = new Color(0.84f, 0.78f, 0.64f), ground = new Color(0.78f, 0.68f, 0.48f),
            groundLine = new Color(0.66f, 0.56f, 0.38f), fog = new Color(0.86f, 0.79f, 0.64f),
            road = new Color(0.30f, 0.27f, 0.23f), water = new Color(0.20f, 0.34f, 0.36f),
            leaf = new Color(0.45f, 0.46f, 0.30f), rock = new Color(0.58f, 0.50f, 0.38f)
        };
        desert.mats[0] = new Color(0.82f, 0.74f, 0.58f);
        desert.mats[1] = new Color(0.70f, 0.62f, 0.48f);
        desert.mats[2] = new Color(0.62f, 0.55f, 0.43f);
        desert.mats[3] = new Color(0.46f, 0.41f, 0.34f);
        desert.mats[4] = new Color(0.55f, 0.53f, 0.50f);
        desert.mats[5] = new Color(0.52f, 0.40f, 0.26f);

        All.Add(island);
        All.Add(desert);
    }

    public static MapSpec Get(string id)
    {
        for (int i = 0; i < All.Count; i++) if (All[i].id == id) return All[i];
        return All[0];
    }

    public static float SampleHeight(float x, float z) { return Terr.HeightAt(x, z); }

    public static string PoiAt(Vector3 p)
    {
        for (int i = 0; i < Pois.Count; i++)
        {
            float d = Vector2.Distance(new Vector2(p.x, p.z), new Vector2(Pois[i].pos.x, Pois[i].pos.z));
            if (d < Pois[i].r) return Pois[i].name;
        }
        return "野外";
    }

    static Vector3 G(float x, float z) { return new Vector3(x, Terr.HeightAt(x, z), z); }

    // ---------------- 主入口 ----------------
    // ---- 分阶段构建（给加载界面用）----
    static Transform sRoot;
    static Material sGround, sRoad;
    static Pal sPal;
    static Transform sTerrain;

    public static Transform TerrainRoot { get { return sTerrain; } }
    public static Material GroundMat { get { return sGround; } }

    static void Basins(MapSpec spec)
    {
        var basins = new List<Terr.Basin>();
        if (spec.style == 0)
        {
            basins.Add(new Terr.Basin(3350f, -500f, 900f, -10f));
            basins.Add(new Terr.Basin(-1000f, 1050f, 400f, -12f));
            basins.Add(new Terr.Basin(900f, -1700f, 360f, -11f));
            basins.Add(new Terr.Basin(-2300f, 2200f, 320f, -10f));
        }
        else
        {
            basins.Add(new Terr.Basin(3200f, 2400f, 800f, -9f));
            basins.Add(new Terr.Basin(-1200f, -900f, 380f, -12f));
        }
        Terr.Half = Half;
        Terr.Generate(spec.style, spec.seed, basins);
    }

    // 阶段 1：建根节点 + 打光 + 生成高度场 + 压平据点/道路
    public static Transform BeginBuild(MapSpec spec, Transform parent)
    {
        var root = new GameObject("World_" + spec.id).transform;
        root.SetParent(parent, false);
        sRoot = root;
        Pois.Clear();

        SetupLight(spec);

        var defs = spec.style == 0 ? IslandDefs : DesertDefs;
        var roads = spec.style == 0 ? IslandRoads : DesertRoads;

        Basins(spec);

        for (int i = 0; i < defs.Length; i++)
        {
            Terr.PadFlat(defs[i].x, defs[i].z, defs[i].r * 0.82f);
            var pi = new PoiInfo();
            pi.name = defs[i].name;
            pi.pos = new Vector3(defs[i].x, 0f, defs[i].z);
            pi.r = defs[i].r;
            Pois.Add(pi);
        }
        Terr.FlattenRoads(new List<Vector3[]>(roads), 15f);

        sGround = Terr.GroundMaterial(spec.style);
        sRoad = Tex.M(Tex.Kind.Asphalt, spec.road * 2.2f, 0.22f, 0.1f, 0f);

        sTerrain = new GameObject("terrain").transform;
        sTerrain.SetParent(root, false);
        return root;
    }

    // 阶段 2：分批出地形网格
    public static void BuildChunks(int from, int to)
    {
        Terr.BuildChunksInto(sTerrain, sGround, from, to);
    }

    // 阶段 3：水面 + 道路
    public static void BuildWaterRoads(Transform root, MapSpec spec)
    {
        Terr.BuildWater(root, spec.water);
        var roads = spec.style == 0 ? IslandRoads : DesertRoads;
        for (int i = 0; i < roads.Length; i++) Road(root, roads[i], 15f, sRoad);
    }

    // 阶段 4：据点建筑 + 植被/杂物
    public static void BuildProps(Transform root, MapSpec spec)
    {
        var defs = spec.style == 0 ? IslandDefs : DesertDefs;
        sPal = Pal.Make(spec.mats);
        for (int i = 0; i < defs.Length; i++) BuildPoi(root, spec, sPal, defs[i], i);
    }

    public static void BuildScatter(Transform root, MapSpec spec)
    {
        Scatter(root, spec);
        Dress(root, spec);
    }

    // 阶段 5：出生点 + 静态合批
    public static void FinishBuild(Transform root, MapSpec spec)
    {
        var defs = spec.style == 0 ? IslandDefs : DesertDefs;
        Spawns = MakeSpawns(defs);
        StaticBatchingUtility.Combine(root.gameObject);
    }

    public static Transform Build(MapSpec spec, Transform parent)
    {
        var root = BeginBuild(spec, parent);
        BuildChunks(0, Terr.Chunks * Terr.Chunks);
        BuildWaterRoads(root, spec);
        BuildProps(root, spec);
        BuildScatter(root, spec);
        FinishBuild(root, spec);
        return root;
    }

    static void SetupLight(MapSpec spec)
    {
        RenderSettings.fog = true;
        RenderSettings.fogMode = FogMode.Linear;
        RenderSettings.fogColor = spec.fog;
        RenderSettings.fogStartDistance = 180f;
        RenderSettings.fogEndDistance = 620f;
        RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Trilight;
        if (spec.style == 0)
        {
            RenderSettings.ambientSkyColor = new Color(0.58f, 0.66f, 0.74f);
            RenderSettings.ambientEquatorColor = new Color(0.44f, 0.47f, 0.44f);
            RenderSettings.ambientGroundColor = new Color(0.22f, 0.22f, 0.18f);
        }
        else
        {
            RenderSettings.ambientSkyColor = new Color(0.74f, 0.72f, 0.64f);
            RenderSettings.ambientEquatorColor = new Color(0.58f, 0.52f, 0.42f);
            RenderSettings.ambientGroundColor = new Color(0.34f, 0.29f, 0.22f);
        }
        RenderSettings.ambientIntensity = 1.05f;

        // 程序化天空盒 + 太阳
        Sky.Setup(spec);

        var lgo = new GameObject("Sun");
        var sun = lgo.AddComponent<Light>();
        sun.type = LightType.Directional;
        sun.intensity = 1.35f;
        sun.color = spec.style == 0 ? new Color(1f, 0.97f, 0.90f) : new Color(1f, 0.92f, 0.76f);
        sun.shadows = LightShadows.None;
        lgo.transform.rotation = Quaternion.Euler(48f, -38f, 0f);
    }

    // ---------------- 道路 ----------------
    // 道路：每 20 米重采样，贴合地形；中间加虚线
    static void Road(Transform parent, Vector3[] pts, float width, Material mat)
    {
        var line = new List<Vector3>();
        for (int i = 0; i < pts.Length - 1; i++)
        {
            Vector3 p0 = pts[i], p1 = pts[i + 1];
            float len = Vector3.Distance(p0, p1);
            int steps = Mathf.Max(2, Mathf.CeilToInt(len / 20f));
            for (int k = 0; k < steps; k++) line.Add(Vector3.Lerp(p0, p1, (float)k / steps));
        }
        line.Add(pts[pts.Length - 1]);
        if (line.Count < 2) return;

        int n = line.Count;
        var verts = new Vector3[n * 2];
        var uvs = new Vector2[n * 2];
        var tris = new int[(n - 1) * 6];
        float hw = width * 0.5f;
        float dist = 0f;

        for (int i = 0; i < n; i++)
        {
            Vector3 prev = line[Mathf.Max(0, i - 1)];
            Vector3 next = line[Mathf.Min(n - 1, i + 1)];
            Vector3 dir = next - prev;
            dir.y = 0f;
            if (dir.sqrMagnitude < 0.001f) dir = Vector3.forward;
            dir.Normalize();
            Vector3 right = new Vector3(dir.z, 0f, -dir.x);
            if (i > 0) dist += Vector3.Distance(line[i - 1], line[i]);

            Vector3 a = line[i] - right * hw;
            Vector3 b = line[i] + right * hw;
            a.y = Terr.HeightAt(a.x, a.z) + 0.10f;
            b.y = Terr.HeightAt(b.x, b.z) + 0.10f;
            verts[i * 2] = a;
            verts[i * 2 + 1] = b;
            uvs[i * 2] = new Vector2(0f, dist * 0.1f);
            uvs[i * 2 + 1] = new Vector2(1f, dist * 0.1f);
        }

        int t = 0;
        for (int i = 0; i < n - 1; i++)
        {
            int a = i * 2, b = i * 2 + 1, c = (i + 1) * 2, d = (i + 1) * 2 + 1;
            tris[t++] = a; tris[t++] = c; tris[t++] = b;
            tris[t++] = b; tris[t++] = c; tris[t++] = d;
        }

        var mesh = new Mesh();
        mesh.name = "road";
        mesh.vertices = verts;
        mesh.uv = uvs;
        mesh.triangles = tris;
        mesh.RecalculateNormals();
        mesh.RecalculateBounds();
        var go = new GameObject("Road");
        go.transform.SetParent(parent, false);
        go.AddComponent<MeshFilter>().sharedMesh = mesh;
        var mr = go.AddComponent<MeshRenderer>();
        mr.sharedMaterial = mat;
        go.isStatic = true;

        RoadMarks(parent, line, hw);
    }

    // 道路中心虚线
    static void RoadMarks(Transform parent, List<Vector3> line, float hw)
    {
        var v = new List<Vector3>();
        var tri = new List<int>();
        float acc = 0f;
        for (int i = 0; i < line.Count - 1; i++)
        {
            Vector3 p0 = line[i], p1 = line[i + 1];
            float seg = Vector3.Distance(p0, p1);
            if (seg < 0.01f) continue;
            Vector3 dir = (p1 - p0) / seg;
            dir.y = 0f;
            dir.Normalize();
            Vector3 right = new Vector3(dir.z, 0f, -dir.x) * 0.14f;
            bool dash = Mathf.Repeat(acc, 9f) < 3.2f;
            if (dash)
            {
                Vector3 a0 = p0 - right, a1 = p0 + right;
                Vector3 b0 = p1 - right, b1 = p1 + right;
                a0.y = Terr.HeightAt(a0.x, a0.z) + 0.14f;
                a1.y = Terr.HeightAt(a1.x, a1.z) + 0.14f;
                b0.y = Terr.HeightAt(b0.x, b0.z) + 0.14f;
                b1.y = Terr.HeightAt(b1.x, b1.z) + 0.14f;
                int k = v.Count;
                v.Add(a0); v.Add(a1); v.Add(b0); v.Add(b1);
                tri.Add(k); tri.Add(k + 2); tri.Add(k + 1);
                tri.Add(k + 1); tri.Add(k + 2); tri.Add(k + 3);
            }
            acc += seg;
        }
        if (v.Count == 0) return;
        var mesh = new Mesh();
        mesh.name = "roadMarks";
        mesh.SetVertices(v);
        mesh.SetTriangles(tri, 0);
        mesh.RecalculateNormals();
        mesh.RecalculateBounds();
        var go = new GameObject("RoadMarks");
        go.transform.SetParent(parent, false);
        go.AddComponent<MeshFilter>().sharedMesh = mesh;
        var mr = go.AddComponent<MeshRenderer>();
        mr.sharedMaterial = Kit.SolidC(new Color(0.80f, 0.78f, 0.70f));
        go.isStatic = true;
    }

    static void BuildPoi(Transform root, MapSpec spec, Pal pal, Def d, int idx)
    {
        Vector3 c = G(d.x, d.z);
        var rnd = new System.Random(spec.seed * 31 + idx * 977);

        switch (d.kind)
        {
            case 0: City(root, pal, c, rnd); break;
            case 1: Harbor(root, pal, c, rnd); break;
            case 2: Factory(root, pal, c, rnd); break;
            case 3: Military(root, pal, c, rnd); break;
            case 4: Village(root, pal, c, rnd); break;
            case 5: Quarry(root, pal, c, rnd, spec); break;
            case 6: GasStation(root, pal, c, rnd); break;
            case 7: Checkpoint(root, pal, c, rnd); break;
            case 8: OilField(root, pal, c, rnd); break;
            case 9: Mine(root, pal, c, rnd, spec); break;
            case 10: Ruins(root, pal, c, rnd, spec); break;
        }
    }

    // 主城：3×3 街区、每街区两栋楼，中央广场，适合前期刚枪
    static void City(Transform root, Pal p, Vector3 c, System.Random rnd)
    {
        float sx = 170f, sz = 145f;
        for (int ix = -1; ix <= 1; ix++)
        {
            for (int iz = -1; iz <= 1; iz++)
            {
                for (int k = 0; k < 2; k++)
                {
                    if (ix == 0 && iz == 0 && k == 0) continue;
                    float w = 30f + (float)rnd.NextDouble() * 9f;
                    float d = 22f + (float)rnd.NextDouble() * 7f;
                    int floors = k == 0 ? rnd.Next(2, 5) : rnd.Next(1, 3);
                    float ox = (k == 0 ? -38f : 42f);
                    float oz = (k == 0 ? -6f : 10f);
                    Bld.House(root, G(c.x + ix * sx + ox, c.z + iz * sz + oz), w, d, floors, 4.0f, p, rnd.Next(99999));
                }
            }
        }

        // 中央广场：集装箱、木箱、沙袋、车辆
        Bld.Container(root, G(c.x - 6f, c.z + 30f), 0f, new Color(0.62f, 0.28f, 0.24f), false);
        Bld.Container(root, G(c.x - 22f, c.z + 30f), 0f, new Color(0.26f, 0.42f, 0.52f), true);
        Bld.Container(root, G(c.x + 14f, c.z - 34f), 90f, new Color(0.30f, 0.46f, 0.30f), false);
        Bld.Sandbag(root, G(c.x, c.z + 8f), 14f, 0f, new Color(0.55f, 0.50f, 0.38f));
        Bld.Sandbag(root, G(c.x + 26f, c.z - 4f), 12f, 90f, new Color(0.55f, 0.50f, 0.38f));
        for (int i = 0; i < 8; i++)
        {
            float px = c.x + Mathf.Lerp(-46f, 46f, (float)rnd.NextDouble());
            float pz = c.z + Mathf.Lerp(-40f, 40f, (float)rnd.NextDouble());
            Bld.Crate(root, G(px, pz), 1.2f + (float)rnd.NextDouble() * 0.5f, p.wood.color, (float)rnd.NextDouble() * 90f);
        }
        for (int i = 0; i < 3; i++)
            Bld.Car(root, G(c.x - 40f + i * 30f, c.z + 52f), (float)rnd.NextDouble() * 180f, new Color(0.52f, 0.53f, 0.56f));
        Bld.Lamp(root, G(c.x - 44f, c.z + 44f), 0f);
        Bld.Lamp(root, G(c.x + 44f, c.z + 44f), 90f);
        Bld.Lamp(root, G(c.x - 44f, c.z - 44f), 180f);
        Bld.Lamp(root, G(c.x + 44f, c.z - 44f), 270f);
        Bld.Fence(root, G(c.x - 120f, c.z - 120f), G(c.x + 120f, c.z - 120f), 2.0f, new Color(0.5f, 0.5f, 0.47f));
        Bld.Fence(root, G(c.x - 120f, c.z - 120f), G(c.x - 120f, c.z + 130f), 2.0f, new Color(0.5f, 0.5f, 0.47f));
    }

    // 港口：码头、仓库、集装箱矩阵、塔吊
    static void Harbor(Transform root, Pal p, Vector3 c, System.Random rnd)
    {
        Bld.Warehouse(root, G(c.x - 90f, c.z - 120f), 72f, 40f, 16f, p, rnd.Next(9999), true);
        Bld.Warehouse(root, G(c.x + 80f, c.z - 100f), 64f, 36f, 14f, p, rnd.Next(9999), true);
        Bld.Warehouse(root, G(c.x - 10f, c.z + 140f), 52f, 30f, 12f, p, rnd.Next(9999), false);

        Color[] cs = new Color[]
        {
            new Color(0.62f, 0.28f, 0.22f), new Color(0.24f, 0.40f, 0.52f),
            new Color(0.30f, 0.46f, 0.30f), new Color(0.66f, 0.52f, 0.24f),
            new Color(0.44f, 0.42f, 0.40f)
        };
        for (int i = 0; i < 18; i++)
        {
            float px = c.x - 80f + (i % 6) * 15.5f;
            float pz = c.z - 40f + (i / 6) * 16f;
            float yaw = (i % 5 == 0) ? 90f : 0f;
            Bld.Container(root, G(px, pz), yaw, cs[i % cs.Length], i % 4 == 1);
        }
        Bld.Tower(root, G(c.x - 150f, c.z + 10f), 34f, new Color(0.48f, 0.50f, 0.50f), new Color(0.72f, 0.62f, 0.24f));
        Bld.Tower(root, G(c.x - 150f, c.z - 90f), 34f, new Color(0.48f, 0.50f, 0.50f), new Color(0.72f, 0.62f, 0.24f));
        Bld.Car(root, G(c.x + 30f, c.z + 60f), 92f, new Color(0.30f, 0.38f, 0.48f));
        Bld.Car(root, G(c.x + 46f, c.z + 74f), 96f, new Color(0.44f, 0.44f, 0.40f));
        Bld.Sandbag(root, G(c.x - 4f, c.z + 60f), 20f, 12f, new Color(0.55f, 0.50f, 0.38f));
    }

    // 工业区：大厂房、储罐、管廊、货场
    static void Factory(Transform root, Pal p, Vector3 c, System.Random rnd)
    {
        Bld.Warehouse(root, G(c.x - 70f, c.z - 30f), 96f, 52f, 20f, p, rnd.Next(9999), true);
        Bld.Warehouse(root, G(c.x + 100f, c.z + 70f), 74f, 44f, 18f, p, rnd.Next(9999), true);

        for (int i = 0; i < 4; i++)
            Bld.Tank(root, G(c.x + 60f + i * 22f, c.z - 80f), 8.5f, 20f, new Color(0.66f, 0.66f, 0.64f));

        // 架空管廊
        var t = new GameObject("Pipes").transform;
        t.SetParent(root, false);
        t.position = G(c.x, c.z + 20f);
        for (int i = 0; i < 6; i++)
            Kit.Cube(t, t.TransformPoint(new Vector3(-60f + i * 24f, 7f, 0f)), new Vector3(2.2f, 2.2f, 110f), p.metal, "pipe", true);
        t.gameObject.isStatic = true;

        for (int i = 0; i < 6; i++)
            Bld.Crate(root, G(c.x - 20f + i * 6f, c.z + 60f), 1.6f, new Color(0.52f, 0.48f, 0.42f), i * 15f);

        Bld.Container(root, G(c.x - 140f, c.z + 80f), 0f, new Color(0.30f, 0.46f, 0.30f), true);
        Bld.Container(root, G(c.x - 140f, c.z + 60f), 0f, new Color(0.62f, 0.28f, 0.22f), false);
        Bld.Car(root, G(c.x + 10f, c.z + 100f), 200f, new Color(0.70f, 0.70f, 0.68f));
        Bld.Sandbag(root, G(c.x + 150f, c.z - 10f), 22f, 80f, new Color(0.55f, 0.50f, 0.38f));
    }

    // 军事高地：碉堡、营房、瞭望塔、围栏
    static void Military(Transform root, Pal p, Vector3 c, System.Random rnd)
    {
        Bld.Bunker(root, G(c.x - 50f, c.z - 40f), 24f, 18f, p);
        Bld.Bunker(root, G(c.x + 70f, c.z + 20f), 22f, 16f, p);
        Bld.Warehouse(root, G(c.x, c.z + 100f), 56f, 28f, 9f, p, rnd.Next(9999), true);
        Bld.Warehouse(root, G(c.x - 90f, c.z + 120f), 40f, 22f, 8f, p, rnd.Next(9999), true);
        Bld.Tower(root, G(c.x - 110f, c.z + 20f), 30f, new Color(0.44f, 0.46f, 0.44f), new Color(0.60f, 0.34f, 0.28f));

        Color fc = new Color(0.46f, 0.46f, 0.44f);
        Bld.Fence(root, G(c.x - 160f, c.z - 120f), G(c.x - 160f, c.z + 170f), 2.6f, fc);
        Bld.Fence(root, G(c.x - 160f, c.z - 120f), G(c.x + 170f, c.z - 120f), 2.6f, fc);
        Bld.Fence(root, G(c.x + 170f, c.z - 120f), G(c.x + 170f, c.z + 170f), 2.6f, fc);
        Bld.Sandbag(root, G(c.x + 20f, c.z - 80f), 30f, 0f, new Color(0.55f, 0.50f, 0.38f));
        Bld.Sandbag(root, G(c.x - 20f, c.z - 80f), 30f, 0f, new Color(0.55f, 0.50f, 0.38f));
        Bld.Container(root, G(c.x + 110f, c.z - 80f), 0f, new Color(0.42f, 0.44f, 0.36f), false);
        for (int i = 0; i < 6; i++)
            Bld.Crate(root, G(c.x - 80f + i * 4f, c.z + 30f), 1.4f, p.wood.color, i * 22f);
    }

    // 村庄/农场：农舍、谷仓、篱笆、田块
    static void Village(Transform root, Pal p, Vector3 c, System.Random rnd)
    {
        Bld.House(root, G(c.x - 70f, c.z - 20f), 26f, 18f, 2, 3.6f, p, rnd.Next(9999));
        Bld.House(root, G(c.x + 40f, c.z - 60f), 20f, 16f, 1, 3.6f, p, rnd.Next(9999));
        Bld.House(root, G(c.x + 70f, c.z + 50f), 22f, 18f, 2, 3.6f, p, rnd.Next(9999));
        Bld.Warehouse(root, G(c.x - 40f, c.z + 100f), 46f, 26f, 10f, p, rnd.Next(9999), true);

        Color fc = new Color(0.52f, 0.47f, 0.38f);
        Bld.Fence(root, G(c.x - 110f, c.z + 8f), G(c.x - 16f, c.z + 8f), 1.7f, fc);
        Bld.Fence(root, G(c.x + 8f, c.z + 8f), G(c.x + 110f, c.z + 8f), 1.7f, fc);

        for (int i = 0; i < 4; i++)
        {
            float px = c.x - 80f + (i % 2) * 170f;
            float pz = c.z - 130f - (i / 2) * 80f;
            var go = GameObject.CreatePrimitive(PrimitiveType.Quad);
            go.name = "field";
            go.transform.SetParent(root, false);
            go.transform.rotation = Quaternion.Euler(90f, 0f, 0f);
            go.transform.position = G(px, pz) + Vector3.up * 0.15f;
            go.transform.localScale = new Vector3(150f, 70f, 1f);
            var col = go.GetComponent<Collider>(); if (col != null) Object.Destroy(col);
            var mr = go.GetComponent<Renderer>();
            if (mr != null) mr.sharedMaterial = Kit.SolidC(new Color(0.52f, 0.46f, 0.24f));
        }

        Bld.Lamp(root, G(c.x - 12f, c.z + 40f), 0f);
        Bld.Lamp(root, G(c.x + 30f, c.z - 30f), 180f);
        Bld.Car(root, G(c.x + 6f, c.z + 20f), 70f, new Color(0.55f, 0.36f, 0.28f));
        for (int i = 0; i < 4; i++)
            Bld.Crate(root, G(c.x - 20f + i * 3f, c.z + 78f), 1.2f, p.wood.color, i * 30f);
    }

    // 采石场：石料堆、坑体、货柜、机械
    static void Quarry(Transform root, Pal p, Vector3 c, System.Random rnd, MapSpec spec)
    {
        Bld.Warehouse(root, G(c.x + 90f, c.z + 80f), 58f, 32f, 14f, p, rnd.Next(9999), true);
        for (int i = 0; i < 12; i++)
        {
            float px = c.x + Mathf.Lerp(-140f, 140f, (float)rnd.NextDouble());
            float pz = c.z + Mathf.Lerp(-140f, 60f, (float)rnd.NextDouble());
            Bld.Rock(root, G(px, pz), 8f + (float)rnd.NextDouble() * 14f, spec.rock);
        }
        Bld.Container(root, G(c.x - 100f, c.z - 110f), 20f, new Color(0.62f, 0.28f, 0.22f), false);
        Bld.Container(root, G(c.x - 84f, c.z - 110f), 20f, new Color(0.44f, 0.42f, 0.40f), true);
        Bld.Sandbag(root, G(c.x + 6f, c.z - 30f), 24f, 45f, new Color(0.55f, 0.50f, 0.38f));
        Bld.Car(root, G(c.x + 30f, c.z + 20f), 120f, new Color(0.66f, 0.54f, 0.24f));
    }

    // 加油站：小店、雨棚、油泵、车辆
    static void GasStation(Transform root, Pal p, Vector3 c, System.Random rnd)
    {
        Bld.House(root, G(c.x - 32f, c.z - 16f), 22f, 16f, 1, 3.8f, p, rnd.Next(9999));

        var t = new GameObject("Canopy").transform;
        t.SetParent(root, false);
        t.position = G(c.x + 24f, c.z + 4f);
        Kit.Cube(t, t.TransformPoint(new Vector3(0f, 6.4f, 0f)), new Vector3(34f, 0.7f, 20f), p.trim, "canopyTop", true);
        for (int i = 0; i < 4; i++)
        {
            float px = (i % 2 == 0) ? -14f : 14f;
            float pz = (i < 2) ? 8.5f : -8.5f;
            Kit.Cube(t, t.TransformPoint(new Vector3(px, 3.2f, pz)), new Vector3(0.7f, 6.4f, 0.7f), p.metal, "pillar", true);
        }
        Kit.Cube(t, t.TransformPoint(new Vector3(-5f, 1.2f, 0f)), new Vector3(1.6f, 2.0f, 1.2f), p.metal, "pump", true);
        Kit.Cube(t, t.TransformPoint(new Vector3(5f, 1.2f, 0f)), new Vector3(1.6f, 2.0f, 1.2f), p.metal, "pump", true);
        t.gameObject.isStatic = true;

        Bld.Car(root, G(c.x + 30f, c.z - 26f), 15f, new Color(0.48f, 0.50f, 0.54f));
        Bld.Crate(root, G(c.x - 46f, c.z + 16f), 1.4f, p.wood.color, 20f);
        Bld.Sandbag(root, G(c.x - 4f, c.z + 34f), 14f, 0f, new Color(0.55f, 0.50f, 0.38f));
    }

    // 哨所：碉堡、沙袋、路障、车辆
    static void Checkpoint(Transform root, Pal p, Vector3 c, System.Random rnd)
    {
        Bld.Bunker(root, G(c.x - 24f, c.z + 10f), 18f, 14f, p);
        Bld.Warehouse(root, G(c.x + 44f, c.z - 28f), 34f, 18f, 8f, p, rnd.Next(9999), true);
        Bld.Sandbag(root, G(c.x - 8f, c.z - 40f), 22f, 0f, new Color(0.55f, 0.50f, 0.38f));
        Bld.Sandbag(root, G(c.x + 14f, c.z + 40f), 20f, 90f, new Color(0.55f, 0.50f, 0.38f));
        Bld.Car(root, G(c.x + 2f, c.z - 6f), 66f, new Color(0.40f, 0.42f, 0.36f));
        Bld.Fence(root, G(c.x - 60f, c.z - 60f), G(c.x + 60f, c.z - 60f), 2.2f, new Color(0.46f, 0.46f, 0.44f));
    }

    // 油井：抽油机、储罐
    static void OilField(Transform root, Pal p, Vector3 c, System.Random rnd)
    {
        for (int i = 0; i < 6; i++)
        {
            float px = c.x - 90f + (i % 3) * 90f;
            float pz = c.z - 70f + (i / 3) * 120f;
            var t = new GameObject("Pump").transform;
            t.SetParent(root, false);
            t.position = G(px, pz);
            Kit.Cube(t, t.TransformPoint(new Vector3(0f, 2.2f, 0f)), new Vector3(11f, 4.4f, 6f), p.metal, "frame", true);
            Kit.Cube(t, t.TransformPoint(new Vector3(0f, 5.4f, 0f)), new Vector3(2.4f, 2.2f, 2.4f), p.trim, "head", true);
            t.gameObject.isStatic = true;
        }
        Bld.Tank(root, G(c.x + 40f, c.z + 100f), 9f, 18f, new Color(0.70f, 0.68f, 0.62f));
        Bld.Tank(root, G(c.x + 66f, c.z + 100f), 9f, 18f, new Color(0.70f, 0.68f, 0.62f));
        Bld.Warehouse(root, G(c.x - 60f, c.z + 100f), 50f, 26f, 9f, p, rnd.Next(9999), false);
        Bld.Container(root, G(c.x + 10f, c.z - 20f), 0f, new Color(0.66f, 0.52f, 0.24f), false);
        Bld.Car(root, G(c.x + 90f, c.z + 10f), 100f, new Color(0.70f, 0.66f, 0.58f));
    }

    // 矿场：棚屋、石堆、传送带
    static void Mine(Transform root, Pal p, Vector3 c, System.Random rnd, MapSpec spec)
    {
        Bld.Warehouse(root, G(c.x - 50f, c.z + 30f), 64f, 34f, 14f, p, rnd.Next(9999), true);
        Bld.Warehouse(root, G(c.x + 80f, c.z - 70f), 44f, 24f, 9f, p, rnd.Next(9999), false);
        for (int i = 0; i < 14; i++)
        {
            float px = c.x + Mathf.Lerp(-130f, 130f, (float)rnd.NextDouble());
            float pz = c.z + Mathf.Lerp(-130f, 60f, (float)rnd.NextDouble());
            Bld.Rock(root, G(px, pz), 6f + (float)rnd.NextDouble() * 13f, spec.rock);
        }
        var t = new GameObject("Conveyor").transform;
        t.SetParent(root, false);
        t.position = G(c.x + 16f, c.z + 70f);
        t.rotation = Quaternion.Euler(0f, 26f, 0f);
        Kit.Cube(t, t.TransformPoint(new Vector3(0f, 6.4f, 0f)), new Vector3(4.2f, 0.8f, 60f), p.metal, "belt", true);
        for (int i = 0; i < 5; i++)
            Kit.Cube(t, t.TransformPoint(new Vector3(0f, 3.2f, -24f + i * 12f)), new Vector3(1.0f, 6.4f, 1.0f), p.trim, "leg", true);
        t.gameObject.isStatic = true;

        Bld.Sandbag(root, G(c.x - 4f, c.z - 80f), 24f, 10f, new Color(0.55f, 0.50f, 0.38f));
        Bld.Car(root, G(c.x + 100f, c.z + 20f), 140f, new Color(0.62f, 0.54f, 0.38f));
    }

    // 废墟：断墙、残楼、石块
    static void Ruins(Transform root, Pal p, Vector3 c, System.Random rnd, MapSpec spec)
    {
        Bld.House(root, G(c.x - 40f, c.z - 24f), 28f, 20f, 2, 3.8f, p, rnd.Next(9999));
        Bld.House(root, G(c.x + 60f, c.z + 40f), 22f, 18f, 1, 3.8f, p, rnd.Next(9999));
        for (int i = 0; i < 10; i++)
        {
            float px = c.x + Mathf.Lerp(-110f, 110f, (float)rnd.NextDouble());
            float pz = c.z + Mathf.Lerp(-110f, 90f, (float)rnd.NextDouble());
            float len = 8f + (float)rnd.NextDouble() * 20f;
            var t = new GameObject("BrokenWall").transform;
            t.SetParent(root, false);
            t.position = G(px, pz);
            t.rotation = Quaternion.Euler(0f, (float)rnd.NextDouble() * 180f, 0f);
            Kit.Cube(t, t.TransformPoint(new Vector3(0f, 1.6f, 0f)), new Vector3(len, 3.2f, 0.6f), p.wall, "wall", true);
            t.gameObject.isStatic = true;
        }
        for (int i = 0; i < 8; i++)
            Bld.Rock(root, G(c.x + Mathf.Lerp(-100f, 100f, (float)rnd.NextDouble()), c.z + Mathf.Lerp(-100f, 100f, (float)rnd.NextDouble())), 4f + (float)rnd.NextDouble() * 8f, spec.rock);
        Bld.Container(root, G(c.x + 70f, c.z + 70f), 40f, new Color(0.60f, 0.40f, 0.26f), false);
        Bld.Sandbag(root, G(c.x - 10f, c.z + 30f), 18f, 30f, new Color(0.55f, 0.50f, 0.38f));
    }

    // ---------------- 植被与散落物 ----------------
    static void Scatter(Transform root, MapSpec spec)
    {
        var rnd = new System.Random(spec.seed * 71 + 13);
        int trees = spec.style == 0 ? 520 : 140;
        int placed = 0, guard = 0;
        while (placed < trees && guard < trees * 30)
        {
            guard++;
            float x = Mathf.Lerp(-Half + 40f, Half - 40f, (float)rnd.NextDouble());
            float z = Mathf.Lerp(-Half + 40f, Half - 40f, (float)rnd.NextDouble());
            if (Terr.HeightAt(x, z) < 1.2f) continue;
            if (NearPoi(x, z, 30f)) continue;
            float s = 0.85f + (float)rnd.NextDouble() * 0.55f;
            Bld.Tree(root, G(x, z), s, spec.leaf * (0.9f + (float)rnd.NextDouble() * 0.25f), spec.style == 0 && rnd.Next(3) == 0);
            placed++;
        }

        int rocks = spec.style == 0 ? 260 : 380;
        for (int i = 0; i < rocks; i++)
        {
            float x = Mathf.Lerp(-Half + 30f, Half - 30f, (float)rnd.NextDouble());
            float z = Mathf.Lerp(-Half + 30f, Half - 30f, (float)rnd.NextDouble());
            if (Terr.HeightAt(x, z) < 0.8f) continue;
            if (NearPoi(x, z, 20f)) continue;
            Bld.Rock(root, G(x, z), 1.2f + (float)rnd.NextDouble() * 2.4f, spec.rock);
        }

        int cov = spec.style == 0 ? 70 : 45;
        for (int i = 0; i < cov; i++)
        {
            float x = Mathf.Lerp(-Half + 60f, Half - 60f, (float)rnd.NextDouble());
            float z = Mathf.Lerp(-Half + 60f, Half - 60f, (float)rnd.NextDouble());
            if (Terr.HeightAt(x, z) < 1.2f) continue;
            if (NearPoi(x, z, 14f)) continue;
            if (i % 3 == 0) Bld.Sandbag(root, G(x, z), 6f + (float)rnd.NextDouble() * 5f, (float)rnd.NextDouble() * 180f, new Color(0.54f, 0.49f, 0.37f));
            else if (i % 3 == 1) Bld.Crate(root, G(x, z), 1.1f, spec.mats[5], (float)rnd.NextDouble() * 90f);
            else Bld.Car(root, G(x, z), (float)rnd.NextDouble() * 180f, new Color(0.44f, 0.46f, 0.42f));
        }
    }

    // 海岸线礁石 + 漂木、农田垄沟、田地干草堆：让地面不再"光板"
    static void Dress(Transform root, MapSpec spec)
    {
        var rnd = new System.Random(spec.seed * 97 + 5);
        var ridgeMat = Tex.M(Tex.Kind.Dirt, new Color(0.40f, 0.33f, 0.23f), 1f, 0.1f, 0f);

        // 1. 海岸礁石（沿岛边 0.4~2.5 m 高度带）
        int shore = 0, guard = 0;
        while (shore < 220 && guard < 9000)
        {
            guard++;
            float a = (float)rnd.NextDouble() * Mathf.PI * 2f;
            float r = Mathf.Lerp(Half * 0.62f, Half * 0.99f, (float)rnd.NextDouble());
            float x = Mathf.Cos(a) * r, z = Mathf.Sin(a) * r;
            float h = Terr.HeightAt(x, z);
            if (h < 0.4f || h > 3.2f) continue;
            Bld.Rock(root, new Vector3(x, h - 0.3f, z), 0.9f + (float)rnd.NextDouble() * 2.2f, spec.rock);
            shore++;
        }

        // 2. 海滩漂木/杂物
        for (int i = 0; i < 90; i++)
        {
            float a = (float)rnd.NextDouble() * Mathf.PI * 2f;
            float r = Mathf.Lerp(Half * 0.66f, Half * 0.97f, (float)rnd.NextDouble());
            float x = Mathf.Cos(a) * r, z = Mathf.Sin(a) * r;
            float h = Terr.HeightAt(x, z);
            if (h < 1.0f || h > 2.6f) continue;
            Bld.Crate(root, new Vector3(x, h, z), 0.45f + (float)rnd.NextDouble() * 0.5f, spec.mats[5], (float)rnd.NextDouble() * 90f);
        }

        // 3. 定居点周围：田垄 + 干草堆 + 篱笆
        for (int i = 0; i < Pois.Count; i++)
        {
            var p = Pois[i];
            if (p.r < 40f) continue;
            float bx = p.pos.x + p.r + 24f;
            float bz = p.pos.z - p.r * 0.6f;
            if (Mathf.Abs(bx) > Half - 30f || Mathf.Abs(bz) > Half - 30f) continue;

            // 垄沟：12 条 40 m 长的矮条，间隔 4 m
            for (int k = 0; k < 12; k++)
            {
                float z = bz + k * 4.2f;
                var g = G(bx, z);
                if (g.y < 2.2f) continue;
                Kit.Cube(root, g + Vector3.up * 0.18f, new Vector3(40f, 0.35f, 1.6f), ridgeMat, "Ridge", false);
            }
            // 干草堆：圆桶横躺感，用矮圆柱
            for (int k = 0; k < 6; k++)
            {
                float x = bx - 18f + (float)rnd.NextDouble() * 36f;
                float z = bz - 6f + (float)rnd.NextDouble() * 60f;
                var g = G(x, z);
                if (g.y < 2.2f) continue;
                Bld.Tank(root, g, 1.25f, 1.1f, new Color(0.72f, 0.62f, 0.30f));
            }
        }
    }

    static bool NearPoi(float x, float z, float extra)
    {
        for (int i = 0; i < Pois.Count; i++)
        {
            float d = Vector2.Distance(new Vector2(x, z), new Vector2(Pois[i].pos.x, Pois[i].pos.z));
            if (d < Pois[i].r + extra) return true;
        }
        return false;
    }

    // 找一个不卡在建筑里、不落水的位置
    static Vector3 SafeSpot(float cx, float cz, float r, float startAng)
    {
        for (int k = 0; k < 10; k++)
        {
            float a = startAng + k * 0.73f;
            float rr = r * (0.85f + 0.12f * (k % 3));
            float x = cx + Mathf.Cos(a) * rr;
            float z = cz + Mathf.Sin(a) * rr;
            float h = Terr.HeightAt(x, z);
            if (h < 1f) continue;
            if (Physics.CheckSphere(new Vector3(x, h + 1.2f, z), 1.2f)) continue;
            return new Vector3(x, h + 0.35f, z);
        }
        float hx = Terr.HeightAt(cx, cz);
        return new Vector3(cx, hx + 0.35f, cz);
    }

    static Vector3[] MakeSpawns(Def[] defs)
    {
        var list = new List<Vector3>();
        var p0 = defs[0];
        list.Add(SafeSpot(p0.x, p0.z, p0.r, 4.9f));
        for (int i = 1; i < defs.Length; i++)
            list.Add(SafeSpot(defs[i].x, defs[i].z, defs[i].r * 0.6f, i * 2.399f));
        return list.ToArray();
    }
}
