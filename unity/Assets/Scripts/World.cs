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
    public const float Half = 900f;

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
        new Def("旧港镇", 60f, -60f, 210f, 0),
        new Def("北湾港", -620f, 320f, 200f, 1),
        new Def("铁炉厂区", 600f, 140f, 200f, 2),
        new Def("雷达高地", 300f, 600f, 190f, 3),
        new Def("麦田村", -380f, -560f, 175f, 4),
        new Def("断崖采石场", -660f, -300f, 165f, 5),
        new Def("公路加油站", 140f, 420f, 95f, 6),
        new Def("南哨所", 520f, -520f, 105f, 7)
    };

    static readonly Def[] DesertDefs = new Def[]
    {
        new Def("沙丘镇", 40f, -40f, 200f, 0),
        new Def("旧油井", -520f, 260f, 190f, 8),
        new Def("南矿场", 520f, -180f, 185f, 9),
        new Def("公路检查站", -180f, -560f, 110f, 7),
        new Def("半埋废墟", 300f, 520f, 150f, 10),
        new Def("沙丘加油站", -60f, 420f, 95f, 6)
    };

    static readonly Vector3[][] IslandRoads = new Vector3[][]
    {
        new Vector3[]{ new Vector3(-700,-300,0), new Vector3(-520,-340,0), new Vector3(-380,-420,0),
                       new Vector3(-120,-180,0), new Vector3(60,-60,0), new Vector3(330,40,0), new Vector3(600,140,0) },
        new Vector3[]{ new Vector3(60,-60,0), new Vector3(110,180,0), new Vector3(140,420,0), new Vector3(240,540,0), new Vector3(300,600,0) },
        new Vector3[]{ new Vector3(60,-60,0), new Vector3(-140,160,0), new Vector3(-400,290,0), new Vector3(-620,320,0) },
        new Vector3[]{ new Vector3(300,600,0), new Vector3(470,380,0), new Vector3(600,140,0) },
        new Vector3[]{ new Vector3(-380,-420,0), new Vector3(-380,-560,0) },
        new Vector3[]{ new Vector3(60,-60,0), new Vector3(300,-380,0), new Vector3(520,-520,0) }
    };

    static readonly Vector3[][] DesertRoads = new Vector3[][]
    {
        new Vector3[]{ new Vector3(-700,260,0), new Vector3(-520,260,0), new Vector3(-260,140,0),
                       new Vector3(40,-40,0), new Vector3(320,-120,0), new Vector3(520,-180,0) },
        new Vector3[]{ new Vector3(40,-40,0), new Vector3(120,-300,0), new Vector3(-180,-560,0) },
        new Vector3[]{ new Vector3(40,-40,0), new Vector3(160,220,0), new Vector3(300,520,0) },
        new Vector3[]{ new Vector3(40,-40,0), new Vector3(-60,240,0), new Vector3(-60,420,0) }
    };

    static World()
    {
        var island = new MapSpec
        {
            id = "island", title = "格里恩岛", style = 0, seed = 7,
            tip = "8 个据点：旧港镇巷战、北湾港集装箱、铁炉厂区厂房、雷达高地、麦田村、采石场。可上楼顶、翻窗、翻越矮墙。",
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
            tip = "沙丘镇平顶房、旧油井储罐、南矿场、检查站、半埋废墟。视野开阔，远距离对枪为主。",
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
    public static Transform Build(MapSpec spec, Transform parent)
    {
        var root = new GameObject("World_" + spec.id).transform;
        root.SetParent(parent, false);
        Pois.Clear();

        SetupLight(spec);

        var defs = spec.style == 0 ? IslandDefs : DesertDefs;
        var roads = spec.style == 0 ? IslandRoads : DesertRoads;
        var basins = new List<Terr.Basin>();
        if (spec.style == 0)
        {
            basins.Add(new Terr.Basin(790f, -140f, 300f, -6f));
            basins.Add(new Terr.Basin(-150f, 300f, 150f, -3.5f));
            basins.Add(new Terr.Basin(390f, -170f, 110f, -3f));
        }
        else
        {
            basins.Add(new Terr.Basin(720f, 420f, 260f, -5f));
            basins.Add(new Terr.Basin(-260f, -240f, 120f, -3f));
        }

        Terr.Half = Half;
        Terr.Generate(spec.style, spec.seed, basins);

        for (int i = 0; i < defs.Length; i++)
        {
            Terr.PadFlat(defs[i].x, defs[i].z, defs[i].r * 0.82f);
            var pi = new PoiInfo();
            pi.name = defs[i].name;
            pi.pos = new Vector3(defs[i].x, 0f, defs[i].z);
            pi.r = defs[i].r;
            Pois.Add(pi);
        }
        Terr.FlattenRoads(new List<Vector3[]>(roads), 10f);

        var groundTex = Kit.Grid(spec.ground, spec.groundLine, new Color(0.5f, 0.48f, 0.42f), 128, 32);
        var groundMat = Kit.Textured(groundTex, spec.ground * 1.25f, 1f);
        Terr.BuildMesh(root, groundMat);
        Terr.BuildWater(root, spec.water);

        var roadMat = Kit.Textured(Kit.Grid(spec.road, spec.road * 1.7f, new Color(0.32f, 0.32f, 0.32f), 64, 32), spec.road * 1.5f, 1f);
        for (int i = 0; i < roads.Length; i++) Road(root, roads[i], 10f, roadMat);

        var pal = Pal.Make(spec.mats);
        for (int i = 0; i < defs.Length; i++) BuildPoi(root, spec, pal, defs[i], i);

        Scatter(root, spec);
        Spawns = MakeSpawns(defs);

        StaticBatchingUtility.Combine(root.gameObject);
        return root;
    }

    static void SetupLight(MapSpec spec)
    {
        RenderSettings.fog = true;
        RenderSettings.fogMode = FogMode.Linear;
        RenderSettings.fogColor = spec.fog;
        RenderSettings.fogStartDistance = 110f;
        RenderSettings.fogEndDistance = 300f;
        RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Flat;
        RenderSettings.ambientLight = spec.style == 0 ? new Color(0.56f, 0.60f, 0.58f) : new Color(0.66f, 0.62f, 0.55f);

        var lgo = new GameObject("Sun");
        var sun = lgo.AddComponent<Light>();
        sun.type = LightType.Directional;
        sun.intensity = 1.15f;
        sun.color = spec.style == 0 ? new Color(1f, 0.98f, 0.92f) : new Color(1f, 0.93f, 0.78f);
        sun.shadows = LightShadows.None;
        lgo.transform.rotation = Quaternion.Euler(52f, -36f, 0f);
    }

    // ---------------- 道路 ----------------
    static void Road(Transform parent, Vector3[] pts, float width, Material mat)
    {
        int n = pts.Length;
        if (n < 2) return;
        var verts = new Vector3[n * 2];
        var uvs = new Vector2[n * 2];
        var tris = new int[(n - 1) * 6];
        float hw = width * 0.5f;

        for (int i = 0; i < n; i++)
        {
            Vector3 prev = pts[Mathf.Max(0, i - 1)];
            Vector3 next = pts[Mathf.Min(n - 1, i + 1)];
            Vector3 dir = next - prev;
            dir.y = 0f;
            if (dir.sqrMagnitude < 0.001f) dir = Vector3.forward;
            dir.Normalize();
            Vector3 right = new Vector3(dir.z, 0f, -dir.x);

            Vector3 a = pts[i] - right * hw;
            Vector3 b = pts[i] + right * hw;
            a.y = Terr.HeightAt(a.x, a.z) + 0.09f;
            b.y = Terr.HeightAt(b.x, b.z) + 0.09f;
            verts[i * 2] = a;
            verts[i * 2 + 1] = b;
            uvs[i * 2] = new Vector2(0f, i * 0.1f);
            uvs[i * 2 + 1] = new Vector2(1f, i * 0.1f);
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

        var go = new GameObject("road");
        go.transform.SetParent(parent, false);
        go.AddComponent<MeshFilter>().sharedMesh = mesh;
        var mr = go.AddComponent<MeshRenderer>();
        mr.sharedMaterial = mat;
        go.isStatic = true;
    }

    // ---------------- 据点 ----------------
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

    static void City(Transform root, Pal p, Vector3 c, System.Random rnd)
    {
        float sx = 27f, sz = 25f;
        for (int ix = -1; ix <= 1; ix++)
        {
            for (int iz = -1; iz <= 1; iz++)
            {
                if (ix == 0 && iz == 1) continue;
                float w = 11f + (float)rnd.NextDouble() * 3.5f;
                float d = 9.5f + (float)rnd.NextDouble() * 3f;
                int floors = rnd.Next(2, 4);
                Bld.House(root, G(c.x + ix * sx, c.z + iz * sz), w, d, floors, 3.2f, p, rnd.Next(9999));
            }
        }

        Bld.Container(root, G(c.x + 2f, c.z + 25f), 8f, new Color(0.62f, 0.28f, 0.24f), false);
        Bld.Container(root, G(c.x - 12f, c.z + 26f), 96f, new Color(0.26f, 0.42f, 0.52f), false);
        Bld.Sandbag(root, G(c.x, c.z + 12f), 9f, 0f, new Color(0.55f, 0.50f, 0.38f));
        for (int i = 0; i < 5; i++)
        {
            float px = c.x + Mathf.Lerp(-16f, 16f, (float)rnd.NextDouble());
            float pz = c.z + Mathf.Lerp(6f, 22f, (float)rnd.NextDouble());
            Bld.Crate(root, G(px, pz), 1.1f, p.wood.color, (float)rnd.NextDouble() * 90f);
        }
        Bld.Car(root, G(c.x + 20f, c.z + 30f), 35f, new Color(0.55f, 0.55f, 0.58f));
        Bld.Fence(root, G(c.x - 34f, c.z - 34f), G(c.x + 34f, c.z - 34f), 1.6f, new Color(0.52f, 0.50f, 0.46f));
    }

    static void Harbor(Transform root, Pal p, Vector3 c, System.Random rnd)
    {
        Bld.Warehouse(root, G(c.x - 24f, c.z - 34f), 34f, 18f, 9f, p, rnd.Next(999), true);
        Bld.Warehouse(root, G(c.x + 30f, c.z - 30f), 30f, 16f, 8f, p, rnd.Next(999), true);
        Bld.Warehouse(root, G(c.x + 4f, c.z + 40f), 26f, 14f, 7f, p, rnd.Next(999), false);

        Color[] cs = new Color[]
        {
            new Color(0.62f, 0.28f, 0.22f), new Color(0.24f, 0.40f, 0.52f),
            new Color(0.30f, 0.46f, 0.30f), new Color(0.66f, 0.52f, 0.24f),
            new Color(0.44f, 0.42f, 0.40f)
        };
        for (int i = 0; i < 10; i++)
        {
            float px = c.x - 26f + (i % 5) * 14f;
            float pz = c.z + (i < 5 ? -4f : 10f);
            float yaw = (i % 3 == 0) ? 90f : 0f;
            Bld.Container(root, G(px, pz), yaw, cs[i % cs.Length], i % 4 == 1);
        }
        Bld.Tower(root, G(c.x - 46f, c.z + 20f), 12f, new Color(0.48f, 0.50f, 0.50f), new Color(0.72f, 0.62f, 0.24f));
        Bld.Car(root, G(c.x + 14f, c.z + 26f), 92f, new Color(0.30f, 0.38f, 0.48f));
        Bld.Sandbag(root, G(c.x - 2f, c.z + 20f), 11f, 12f, new Color(0.55f, 0.50f, 0.38f));
    }

    static void Factory(Transform root, Pal p, Vector3 c, System.Random rnd)
    {
        Bld.Warehouse(root, G(c.x - 18f, c.z - 10f), 42f, 24f, 11f, p, rnd.Next(999), true);
        Bld.Warehouse(root, G(c.x + 28f, c.z + 22f), 32f, 20f, 10f, p, rnd.Next(999), true);

        for (int i = 0; i < 3; i++)
            Bld.Tank(root, G(c.x + 20f + i * 9f, c.z - 30f), 3.2f, 8f, new Color(0.66f, 0.66f, 0.64f));

        for (int i = 0; i < 4; i++)
            Bld.Crate(root, G(c.x - 4f + i * 3f, c.z + 18f), 1.4f, new Color(0.52f, 0.48f, 0.42f), i * 15f);

        Bld.Container(root, G(c.x - 46f, c.z + 26f), 0f, new Color(0.30f, 0.46f, 0.30f), true);
        Bld.Container(root, G(c.x - 46f, c.z + 14f), 0f, new Color(0.62f, 0.28f, 0.22f), false);
        Bld.Car(root, G(c.x + 6f, c.z + 34f), 200f, new Color(0.70f, 0.70f, 0.68f));
        Bld.Sandbag(root, G(c.x + 40f, c.z - 2f), 10f, 80f, new Color(0.55f, 0.50f, 0.38f));
    }

    static void Military(Transform root, Pal p, Vector3 c, System.Random rnd)
    {
        Bld.Bunker(root, G(c.x - 14f, c.z - 12f), 11f, 8f, p);
        Bld.Bunker(root, G(c.x + 22f, c.z + 6f), 10f, 8f, p);
        Bld.Warehouse(root, G(c.x + 2f, c.z + 30f), 26f, 12f, 6f, p, rnd.Next(999), true);
        Bld.Tower(root, G(c.x - 28f, c.z + 26f), 16f, new Color(0.44f, 0.46f, 0.44f), new Color(0.60f, 0.34f, 0.28f));

        Color fc = new Color(0.46f, 0.46f, 0.44f);
        Bld.Fence(root, G(c.x - 40f, c.z - 30f), G(c.x - 40f, c.z + 40f), 2.2f, fc);
        Bld.Fence(root, G(c.x - 40f, c.z - 30f), G(c.x + 40f, c.z - 30f), 2.2f, fc);
        Bld.Sandbag(root, G(c.x + 8f, c.z - 24f), 14f, 0f, new Color(0.55f, 0.50f, 0.38f));
        Bld.Sandbag(root, G(c.x - 6f, c.z - 24f), 14f, 0f, new Color(0.55f, 0.50f, 0.38f));
        Bld.Container(root, G(c.x + 34f, c.z - 24f), 0f, new Color(0.42f, 0.44f, 0.36f), false);
        for (int i = 0; i < 4; i++)
            Bld.Crate(root, G(c.x - 30f + i * 2.6f, c.z + 8f), 1.2f, p.wood.color, i * 22f);
    }

    static void Village(Transform root, Pal p, Vector3 c, System.Random rnd)
    {
        Bld.House(root, G(c.x - 26f, c.z - 6f), 12f, 10f, 2, 3.0f, p, rnd.Next(999));
        Bld.House(root, G(c.x + 12f, c.z - 20f), 11f, 9f, 1, 3.0f, p, rnd.Next(999));
        Bld.House(root, G(c.x + 26f, c.z + 16f), 10f, 9f, 2, 3.0f, p, rnd.Next(999));
        Bld.Warehouse(root, G(c.x - 16f, c.z + 34f), 24f, 14f, 7f, p, rnd.Next(999), true);

        Color fc = new Color(0.52f, 0.47f, 0.38f);
        Bld.Fence(root, G(c.x - 40f, c.z + 2f), G(c.x - 6f, c.z + 2f), 1.4f, fc);
        Bld.Fence(root, G(c.x + 2f, c.z + 2f), G(c.x + 40f, c.z + 2f), 1.4f, fc);

        for (int i = 0; i < 4; i++)
        {
            float px = c.x - 30f + (i % 2) * 34f;
            float pz = c.z - 44f - (i / 2) * 22f;
            var go = GameObject.CreatePrimitive(PrimitiveType.Quad);
            go.name = "field";
            go.transform.SetParent(root, false);
            go.transform.rotation = Quaternion.Euler(90f, 0f, 0f);
            go.transform.position = G(px, pz) + Vector3.up * 0.12f;
            go.transform.localScale = new Vector3(30f, 18f, 1f);
            var col = go.GetComponent<Collider>(); if (col != null) Object.Destroy(col);
            var mr = go.GetComponent<Renderer>();
            if (mr != null) mr.sharedMaterial = Kit.SolidC(new Color(0.52f, 0.46f, 0.24f));
        }

        Bld.Car(root, G(c.x + 2f, c.z + 6f), 70f, new Color(0.55f, 0.36f, 0.28f));
        for (int i = 0; i < 3; i++)
            Bld.Crate(root, G(c.x - 8f + i * 2.2f, c.z + 24f), 1.0f, p.wood.color, i * 30f);
    }

    static void Quarry(Transform root, Pal p, Vector3 c, System.Random rnd, MapSpec spec)
    {
        Bld.Warehouse(root, G(c.x + 26f, c.z + 22f), 28f, 16f, 8f, p, rnd.Next(999), true);
        for (int i = 0; i < 8; i++)
        {
            float px = c.x + Mathf.Lerp(-40f, 40f, (float)rnd.NextDouble());
            float pz = c.z + Mathf.Lerp(-40f, 20f, (float)rnd.NextDouble());
            Bld.Rock(root, G(px, pz), 3.5f + (float)rnd.NextDouble() * 5f, spec.rock);
        }
        Bld.Container(root, G(c.x - 30f, c.z - 34f), 20f, new Color(0.62f, 0.28f, 0.22f), false);
        Bld.Container(root, G(c.x - 16f, c.z - 34f), 20f, new Color(0.44f, 0.42f, 0.40f), true);
        Bld.Sandbag(root, G(c.x + 2f, c.z - 10f), 13f, 45f, new Color(0.55f, 0.50f, 0.38f));
        Bld.Car(root, G(c.x + 8f, c.z + 6f), 120f, new Color(0.66f, 0.54f, 0.24f));
    }

    static void GasStation(Transform root, Pal p, Vector3 c, System.Random rnd)
    {
        Bld.House(root, G(c.x - 12f, c.z - 6f), 10f, 8f, 1, 3.2f, p, rnd.Next(999));

        var t = new GameObject("Canopy").transform;
        t.SetParent(root, false);
        t.position = G(c.x + 10f, c.z + 2f);
        Kit.Cube(t, t.TransformPoint(new Vector3(0f, 5.2f, 0f)), new Vector3(16f, 0.5f, 11f), p.trim, "canopyTop", true);
        for (int i = 0; i < 4; i++)
        {
            float px = (i % 2 == 0) ? -6.5f : 6.5f;
            float pz = (i < 2) ? 4.4f : -4.4f;
            Kit.Cube(t, t.TransformPoint(new Vector3(px, 2.6f, pz)), new Vector3(0.5f, 5.2f, 0.5f), p.metal, "pillar", true);
        }
        Kit.Cube(t, t.TransformPoint(new Vector3(-3f, 1.0f, 0f)), new Vector3(1.2f, 1.6f, 0.9f), p.metal, "pump", true);
        Kit.Cube(t, t.TransformPoint(new Vector3(3f, 1.0f, 0f)), new Vector3(1.2f, 1.6f, 0.9f), p.metal, "pump", true);
        t.gameObject.isStatic = true;

        Bld.Car(root, G(c.x + 14f, c.z - 14f), 15f, new Color(0.48f, 0.50f, 0.54f));
        Bld.Crate(root, G(c.x - 20f, c.z + 8f), 1.2f, p.wood.color, 20f);
        Bld.Sandbag(root, G(c.x - 2f, c.z + 14f), 8f, 0f, new Color(0.55f, 0.50f, 0.38f));
    }

    static void Checkpoint(Transform root, Pal p, Vector3 c, System.Random rnd)
    {
        Bld.Bunker(root, G(c.x - 10f, c.z + 4f), 9f, 7f, p);
        Bld.Warehouse(root, G(c.x + 18f, c.z - 12f), 18f, 10f, 5.5f, p, rnd.Next(999), true);
        Bld.Sandbag(root, G(c.x - 4f, c.z - 16f), 12f, 0f, new Color(0.55f, 0.50f, 0.38f));
        Bld.Sandbag(root, G(c.x + 6f, c.z + 16f), 10f, 90f, new Color(0.55f, 0.50f, 0.38f));
        Bld.Car(root, G(c.x + 2f, c.z - 2f), 66f, new Color(0.40f, 0.42f, 0.36f));
        Bld.Fence(root, G(c.x - 24f, c.z - 24f), G(c.x + 24f, c.z - 24f), 1.8f, new Color(0.46f, 0.46f, 0.44f));
    }

    static void OilField(Transform root, Pal p, Vector3 c, System.Random rnd)
    {
        for (int i = 0; i < 4; i++)
        {
            float px = c.x - 30f + (i % 2) * 44f;
            float pz = c.z - 26f + (i / 2) * 40f;
            var t = new GameObject("Pump").transform;
            t.SetParent(root, false);
            t.position = G(px, pz);
            Kit.Cube(t, t.TransformPoint(new Vector3(0f, 1.4f, 0f)), new Vector3(5.5f, 2.8f, 3.2f), p.metal, "frame", true);
            Kit.Cube(t, t.TransformPoint(new Vector3(0f, 3.4f, 0f)), new Vector3(1.2f, 1.4f, 1.2f), p.trim, "head", true);
            t.gameObject.isStatic = true;
        }
        Bld.Tank(root, G(c.x + 18f, c.z + 34f), 4.2f, 8f, new Color(0.70f, 0.68f, 0.62f));
        Bld.Tank(root, G(c.x + 30f, c.z + 34f), 4.2f, 8f, new Color(0.70f, 0.68f, 0.62f));
        Bld.Warehouse(root, G(c.x - 20f, c.z + 34f), 24f, 12f, 6.5f, p, rnd.Next(999), false);
        Bld.Container(root, G(c.x + 4f, c.z - 2f), 0f, new Color(0.66f, 0.52f, 0.24f), false);
        Bld.Car(root, G(c.x + 40f, c.z + 2f), 100f, new Color(0.70f, 0.66f, 0.58f));
    }

    static void Mine(Transform root, Pal p, Vector3 c, System.Random rnd, MapSpec spec)
    {
        Bld.Warehouse(root, G(c.x - 18f, c.z + 10f), 30f, 16f, 8f, p, rnd.Next(999), true);
        Bld.Warehouse(root, G(c.x + 26f, c.z - 26f), 20f, 12f, 6f, p, rnd.Next(999), false);
        for (int i = 0; i < 10; i++)
        {
            float px = c.x + Mathf.Lerp(-44f, 44f, (float)rnd.NextDouble());
            float pz = c.z + Mathf.Lerp(-44f, 20f, (float)rnd.NextDouble());
            Bld.Rock(root, G(px, pz), 2.6f + (float)rnd.NextDouble() * 5.5f, spec.rock);
        }

        var t = new GameObject("Conveyor").transform;
        t.SetParent(root, false);
        t.position = G(c.x + 6f, c.z + 26f);
        t.rotation = Quaternion.Euler(0f, 26f, 0f);
        Kit.Cube(t, t.TransformPoint(new Vector3(0f, 3.2f, 0f)), new Vector3(2.4f, 0.5f, 26f), p.metal, "belt", true);
        for (int i = 0; i < 4; i++)
            Kit.Cube(t, t.TransformPoint(new Vector3(0f, 1.6f, -10f + i * 6.5f)), new Vector3(0.6f, 3.2f, 0.6f), p.trim, "leg", true);
        t.gameObject.isStatic = true;

        Bld.Sandbag(root, G(c.x - 2f, c.z - 30f), 12f, 10f, new Color(0.55f, 0.50f, 0.38f));
        Bld.Car(root, G(c.x + 36f, c.z + 8f), 140f, new Color(0.62f, 0.54f, 0.38f));
    }

    static void Ruins(Transform root, Pal p, Vector3 c, System.Random rnd, MapSpec spec)
    {
        Bld.House(root, G(c.x - 14f, c.z - 8f), 12f, 10f, 2, 3.1f, p, rnd.Next(999));
        for (int i = 0; i < 6; i++)
        {
            float px = c.x + Mathf.Lerp(-38f, 38f, (float)rnd.NextDouble());
            float pz = c.z + Mathf.Lerp(-38f, 34f, (float)rnd.NextDouble());
            float len = 4f + (float)rnd.NextDouble() * 9f;
            var t = new GameObject("BrokenWall").transform;
            t.SetParent(root, false);
            t.position = G(px, pz);
            t.rotation = Quaternion.Euler(0f, (float)rnd.NextDouble() * 180f, 0f);
            Kit.Cube(t, t.TransformPoint(new Vector3(0f, 1.1f, 0f)), new Vector3(len, 2.2f, 0.4f), p.wall, "wall", true);
            t.gameObject.isStatic = true;
        }
        for (int i = 0; i < 5; i++)
            Bld.Rock(root, G(c.x + Mathf.Lerp(-30f, 30f, (float)rnd.NextDouble()), c.z + Mathf.Lerp(-30f, 30f, (float)rnd.NextDouble())), 2.2f + (float)rnd.NextDouble() * 3f, spec.rock);
        Bld.Container(root, G(c.x + 22f, c.z + 22f), 40f, new Color(0.60f, 0.40f, 0.26f), false);
        Bld.Sandbag(root, G(c.x - 4f, c.z + 12f), 9f, 30f, new Color(0.55f, 0.50f, 0.38f));
    }

    // ---------------- 植被与散落物 ----------------
    static void Scatter(Transform root, MapSpec spec)
    {
        var rnd = new System.Random(spec.seed * 71 + 13);
        int trees = spec.style == 0 ? 150 : 45;
        int placed = 0, guard = 0;
        while (placed < trees && guard < trees * 30)
        {
            guard++;
            float x = Mathf.Lerp(-Half + 40f, Half - 40f, (float)rnd.NextDouble());
            float z = Mathf.Lerp(-Half + 40f, Half - 40f, (float)rnd.NextDouble());
            if (Terr.HeightAt(x, z) < 1.2f) continue;
            if (NearPoi(x, z, 12f)) continue;
            float s = 0.85f + (float)rnd.NextDouble() * 0.55f;
            Bld.Tree(root, G(x, z), s, spec.leaf * (0.9f + (float)rnd.NextDouble() * 0.25f), spec.style == 0 && rnd.Next(3) == 0);
            placed++;
        }

        int rocks = spec.style == 0 ? 55 : 90;
        for (int i = 0; i < rocks; i++)
        {
            float x = Mathf.Lerp(-Half + 30f, Half - 30f, (float)rnd.NextDouble());
            float z = Mathf.Lerp(-Half + 30f, Half - 30f, (float)rnd.NextDouble());
            if (Terr.HeightAt(x, z) < 0.8f) continue;
            if (NearPoi(x, z, 8f)) continue;
            Bld.Rock(root, G(x, z), 1.2f + (float)rnd.NextDouble() * 2.4f, spec.rock);
        }

        int cov = spec.style == 0 ? 24 : 14;
        for (int i = 0; i < cov; i++)
        {
            float x = Mathf.Lerp(-Half + 60f, Half - 60f, (float)rnd.NextDouble());
            float z = Mathf.Lerp(-Half + 60f, Half - 60f, (float)rnd.NextDouble());
            if (Terr.HeightAt(x, z) < 1.2f) continue;
            if (NearPoi(x, z, 6f)) continue;
            if (i % 3 == 0) Bld.Sandbag(root, G(x, z), 6f + (float)rnd.NextDouble() * 5f, (float)rnd.NextDouble() * 180f, new Color(0.54f, 0.49f, 0.37f));
            else if (i % 3 == 1) Bld.Crate(root, G(x, z), 1.1f, spec.mats[5], (float)rnd.NextDouble() * 90f);
            else Bld.Car(root, G(x, z), (float)rnd.NextDouble() * 180f, new Color(0.44f, 0.46f, 0.42f));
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
            if (Physics.CheckSphere(new Vector3(x, h + 1.2f, z), 0.85f)) continue;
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
