using System.Collections.Generic;
using UnityEngine;

namespace BR
{
    /// <summary>场景生成：地形、水面、天空、建筑群、植被、掩体与碰撞体登记</summary>
    public static class World
    {
        public struct Box
        {
            public Vector3 center;
            public Vector3 half;
            public float Top { get { return center.y + half.y; } }
        }

        public static Transform root;
        public static Transform terrainT, propsT, buildingsT, treesT, lootT;
        public static readonly List<Box> boxes = new List<Box>();
        public static readonly List<Vector3> LootSpots = new List<Vector3>();
        public static readonly List<Vector3> CompoundCenters = new List<Vector3>();
        public static Mesh terrainMesh;
        public static int WorldMask;          // 世界几何所在层（默认层 0）
        public static Material skyMat, waterMat;

        static readonly Dictionary<long, List<int>> grid = new Dictionary<long, List<int>>();
        const float CellSize = 24f;

        // ---------------------------------------------------------------- 构建
        public static void Build(Transform parent)
        {
            root = new GameObject("World").transform;
            root.SetParent(parent, false);
            boxes.Clear(); LootSpots.Clear(); CompoundCenters.Clear(); grid.Clear();
            Terrain.ResetFlats();
            if (terrainMesh != null) Object.Destroy(terrainMesh);   // 重开一局时释放旧地形网格

            WorldMask = 1 << 0;

            BuildEnvironment();
            PlanCompounds();
            BuildTerrain();
            BuildWater();
            BuildCompoundsAndProps();
            BuildVegetation();
        }

        static void BuildEnvironment()
        {
            Shader sky = Resources.Load<Shader>("Shaders/BRSky");
            if (sky == null) sky = Shader.Find("BR/Sky");
            skyMat = new Material(sky);
            skyMat.SetColor("_Top", C.Hex(0x1E5AA8));
            skyMat.SetColor("_Mid", C.Hex(0x8FC0E6));
            skyMat.SetColor("_Bot", C.Hex(0xCDDCE0));
            skyMat.SetColor("_SunCol", C.Hex(0xFFF3D6));
            RenderSettings.skybox = skyMat;
            RenderSettings.fog = true;
            RenderSettings.fogMode = FogMode.Linear;
            RenderSettings.fogColor = C.Hex(0xB6D2E6);
            RenderSettings.fogStartDistance = 240f;
            RenderSettings.fogEndDistance = 880f;
            RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Flat;
            RenderSettings.ambientLight = new Color(0.52f, 0.56f, 0.60f);

            GameObject sunGo = new GameObject("Sun");
            sunGo.transform.SetParent(root, false);
            sunGo.transform.rotation = Quaternion.Euler(52f, -34f, 0f);
            Light sun = sunGo.AddComponent<Light>();
            sun.type = LightType.Directional;
            sun.color = C.Hex(0xFFF0D2);
            sun.intensity = 1.15f;
            sun.shadows = LightShadows.None;
            skyMat.SetVector("_SunDir", -sunGo.transform.forward);
        }

        static void PlanCompounds()
        {
            // 12 个建筑群：沿岛屿外圈分布，中心留给高山
            int n = 12;
            Rng.Seed(4243u);
            for (int i = 0; i < n; i++)
            {
                float ang = (i / (float)n) * Mathf.PI * 2f + Rng.Range(-0.12f, 0.12f);
                float rad = Rng.Range(150f, 305f);
                float x = Mathf.Sin(ang) * rad, z = Mathf.Cos(ang) * rad;
                float h = Terrain.Height(x, z);
                if (h < 2.5f) h = 2.5f;
                Terrain.AddFlat(x, z, Rng.Range(34f, 46f), h);
                CompoundCenters.Add(new Vector3(x, h, z));
            }
            // 中央山顶小哨所
            float ch = Terrain.Height(0f, 0f);
            Terrain.AddFlat(0f, 0f, 30f, ch);
            CompoundCenters.Add(new Vector3(0f, ch, 0f));
        }

        static void BuildTerrain()
        {
            int N = K.GridN;
            int vc = N + 1;
            Vector3[] verts = new Vector3[vc * vc];
            Vector3[] normals = new Vector3[vc * vc];
            Color[] colors = new Color[vc * vc];
            Vector2[] uvs = new Vector2[vc * vc];
            int[] tris = new int[N * N * 6];

            float half = K.World * 0.5f;
            float step = K.World / N;
            for (int j = 0; j < vc; j++)
            {
                float z = -half + j * step;
                for (int i = 0; i < vc; i++)
                {
                    float x = -half + i * step;
                    float h = Terrain.Height(x, z);
                    int idx = j * vc + i;
                    verts[idx] = new Vector3(x, h, z);
                    normals[idx] = Terrain.Normal(x, z);
                    uvs[idx] = new Vector2(i / (float)N, j / (float)N);

                    Color c;
                    if (h < 1.2f) c = Color.Lerp(C.Sand, C.Grass, M.Smooth(0.2f, 1.6f, h));
                    else if (h > 42f) c = Color.Lerp(C.Grass2, C.Rock, M.Smooth(42f, 60f, h));
                    else c = Color.Lerp(C.Grass, C.Grass2, M.Fbm(x * 0.01f, z * 0.01f, 2));
                    if (h > 62f) c = Color.Lerp(c, C.Snow, M.Smooth(62f, 74f, h));
                    float slope = 1f - normals[idx].y;
                    if (slope > 0.35f && h > 4f) c = Color.Lerp(c, C.Rock, M.Smooth(0.35f, 0.6f, slope) * 0.8f);
                    colors[idx] = c;
                }
            }
            int t = 0;
            for (int j = 0; j < N; j++)
            {
                for (int i = 0; i < N; i++)
                {
                    int a = j * vc + i, b = a + 1, c2 = a + vc, d = c2 + 1;
                    tris[t++] = a; tris[t++] = c2; tris[t++] = b;
                    tris[t++] = b; tris[t++] = c2; tris[t++] = d;
                }
            }

            terrainMesh = new Mesh();
            terrainMesh.indexFormat = UnityEngine.Rendering.IndexFormat.UInt32;
            terrainMesh.vertices = verts;
            terrainMesh.normals = normals;
            terrainMesh.colors = colors;
            terrainMesh.uv = uvs;
            terrainMesh.triangles = tris;
            terrainMesh.RecalculateBounds();

            GameObject go = new GameObject("Terrain");
            go.transform.SetParent(root, false);
            terrainT = go.transform;
            MeshFilter mf = go.AddComponent<MeshFilter>();
            mf.sharedMesh = terrainMesh;
            MeshRenderer mr = go.AddComponent<MeshRenderer>();
            Material mat = new Material(Mats.Lit);
            mat.mainTexture = Tex.White;
            mat.SetColor("_Color", Color.white);
            mr.sharedMaterial = mat;
            mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            MeshCollider mc = go.AddComponent<MeshCollider>();
            mc.sharedMesh = terrainMesh;
        }

        static void BuildWater()
        {
            Shader sh = Resources.Load<Shader>("Shaders/BRWater");
            if (sh == null) sh = Shader.Find("BR/Water");
            waterMat = new Material(sh);
            waterMat.SetColor("_Color", C.Hex(0x3C7C9E, 0.80f));
            waterMat.SetColor("_Deep", C.Hex(0x0F3348, 0.95f));
            GameObject go = GameObject.CreatePrimitive(PrimitiveType.Quad);
            go.name = "Water";
            go.transform.SetParent(root, false);
            go.transform.rotation = Quaternion.Euler(90f, 0f, 0f);
            go.transform.position = new Vector3(0f, K.WaterY, 0f);
            go.transform.localScale = new Vector3(K.World * 2.4f, K.World * 2.4f, 1f);
            Object.Destroy(go.GetComponent<Collider>());
            MeshRenderer mr = go.GetComponent<MeshRenderer>();
            mr.sharedMaterial = waterMat;
            mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            mr.receiveShadows = false;
        }

        // ------------------------------------------------------------ 建筑与道具
        /// <summary>放置一个实体模型（可选碰撞盒）</summary>
        public static GameObject Place(string pack, string name, float footprint, Vector3 pos, float yaw, bool solid, Transform parent, bool registerBox = true)
        {
            GameObject raw = Models.Spawn(pack, name);
            if (raw == null) return null;
            float h; Vector3 size;
            GameObject go = Models.FootprintParent(raw, footprint, out h, out size);
            go.transform.SetParent(parent != null ? parent : propsT, false);
            go.transform.position = pos;
            go.transform.rotation = Quaternion.Euler(0f, yaw, 0f);
            if (solid)
            {
                BoxCollider bc = go.AddComponent<BoxCollider>();
                bc.center = new Vector3(0f, h * 0.5f, 0f);
                bc.size = new Vector3(size.x * 0.96f, h * 0.96f, size.z * 0.96f);
                // AI 用的世界 AABB（考虑绕 Y 的旋转）
                float r = yaw * Mathf.Deg2Rad;
                float c = Mathf.Abs(Mathf.Cos(r)), sn = Mathf.Abs(Mathf.Sin(r));
                float ex = (c * size.x + sn * size.z) * 0.48f;
                float ez = (sn * size.x + c * size.z) * 0.48f;
                Box box = new Box
                {
                    center = pos + new Vector3(0f, h * 0.5f, 0f),
                    half = new Vector3(ex, h * 0.48f, ez)
                };
                if (registerBox) AddBox(box);
            }
            return go;
        }

        public static void AddBox(Box b)
        {
            int id = boxes.Count;
            boxes.Add(b);
            int x0 = Mathf.FloorToInt((b.center.x - b.half.x) / CellSize);
            int x1 = Mathf.FloorToInt((b.center.x + b.half.x) / CellSize);
            int z0 = Mathf.FloorToInt((b.center.z - b.half.z) / CellSize);
            int z1 = Mathf.FloorToInt((b.center.z + b.half.z) / CellSize);
            for (int x = x0; x <= x1; x++)
                for (int z = z0; z <= z1; z++)
                {
                    long key = ((long)(x + 500) << 20) | (long)(uint)(z + 500);
                    List<int> list;
                    if (!grid.TryGetValue(key, out list)) { list = new List<int>(); grid[key] = list; }
                    list.Add(id);
                }
        }

        public static void QueryBoxes(Vector3 p, float r, List<int> outList)
        {
            outList.Clear();
            int x0 = Mathf.FloorToInt((p.x - r) / CellSize), x1 = Mathf.FloorToInt((p.x + r) / CellSize);
            int z0 = Mathf.FloorToInt((p.z - r) / CellSize), z1 = Mathf.FloorToInt((p.z + r) / CellSize);
            for (int x = x0; x <= x1; x++)
                for (int z = z0; z <= z1; z++)
                {
                    long key = ((long)(x + 500) << 20) | (long)(uint)(z + 500);
                    List<int> list;
                    if (grid.TryGetValue(key, out list))
                        for (int i = 0; i < list.Count; i++)
                            if (!outList.Contains(list[i])) outList.Add(list[i]);
                }
        }

        static void BuildCompoundsAndProps()
        {
            propsT = new GameObject("Props").transform; propsT.SetParent(root, false);
            buildingsT = new GameObject("Buildings").transform; buildingsT.SetParent(root, false);
            lootT = new GameObject("Loot").transform; lootT.SetParent(root, false);
            Rng.Seed(8817u);

            for (int ci = 0; ci < CompoundCenters.Count; ci++)
            {
                Vector3 c = CompoundCenters[ci];
                bool top = ci == CompoundCenters.Count - 1;
                int sheds = top ? 1 : Rng.Range(2, 4);
                float baseAng = Rng.Range(0f, Mathf.PI * 2f);

                // 可进入的铁皮房（战利品主要来源）
                for (int s = 0; s < sheds; s++)
                {
                    float a = baseAng + s * 2.1f + Rng.Range(-0.3f, 0.3f);
                    float d = Rng.Range(8f, 16f);
                    Vector3 p = new Vector3(c.x + Mathf.Cos(a) * d, 0f, c.z + Mathf.Sin(a) * d);
                    p.y = Terrain.Ground(p.x, p.z);
                    BuildShed(p, Mathf.Round(Rng.Range(0f, 4f)) * (Mathf.PI * 0.5f), Rng.Range(2.8f, 5.4f), Rng.Range(2.8f, 5.4f));
                }

                // 实心楼房（城市天际线 / 掩体）
                int bigs = Rng.Range(3, 6);
                for (int b = 0; b < bigs; b++)
                {
                    float a = Rng.Range(0f, Mathf.PI * 2f), d = Rng.Range(15f, 33f);
                    Vector3 p = new Vector3(c.x + Mathf.Cos(a) * d, 0f, c.z + Mathf.Sin(a) * d);
                    p.y = Terrain.Ground(p.x, p.z);
                    string name = "building-type-" + "abcdefghiknqt"[Rng.Range(0, 12)];
                    float fp = Rng.Range(9f, 14f);
                    Place("suburban", name, fp, p, Mathf.Round(Rng.Range(0f, 4f)) * 90f, true, buildingsT);
                }

                // 小道具
                int props = Rng.Range(6, 11);
                for (int b = 0; b < props; b++)
                {
                    Vector2 off = Rng.Circle(30f);
                    Vector3 p = new Vector3(c.x + off.x, 0f, c.z + off.y);
                    if (Terrain.Height(p.x, p.z) < 1.2f) continue;
                    p.y = Terrain.Ground(p.x, p.z);
                    string[] names = { "box", "box-large", "barrel", "barrel-open", "crate-medium", "crate-small", "tent", "fence" };
                    int pi = Rng.Range(0, names.Length);
                    string nm = names[pi];
                    string pack = (nm == "crate-medium" || nm == "crate-small") ? "blaster" : "survival";
                    float fp = nm == "tent" ? 4.2f : (nm == "fence" ? 3.2f : 1.1f);
                    Place(pack, nm, fp, p, Rng.Range(0f, 360f), true, propsT);
                }

                // 地面战利品点
                for (int l = 0; l < 4; l++)
                {
                    Vector2 off = Rng.Circle(26f);
                    float x = c.x + off.x, z = c.z + off.y;
                    LootSpots.Add(new Vector3(x, Terrain.Ground(x, z), z));
                }
            }

            // 野外零散战利品点
            for (int i = 0; i < 60; i++)
            {
                float a = Rng.Range(0f, Mathf.PI * 2f), r = Rng.Range(40f, 330f);
                float x = Mathf.Cos(a) * r, z = Mathf.Sin(a) * r;
                if (Terrain.Height(x, z) < 1.5f) continue;
                LootSpots.Add(new Vector3(x, Terrain.Ground(x, z), z));
            }

            try { StaticBatchingUtility.Combine(propsT.gameObject); } catch { }
            try { StaticBatchingUtility.Combine(buildingsT.gameObject); } catch { }
        }

        /// <summary>
        /// 用生存套件拼一间可进入的铁皮房（金属板墙 + 金属板地板 + 金属板屋顶 + 拱门门洞）。
        /// 套件里 0.5 单位 = 1 个模块，这里按 3 米/模块摆放。
        /// </summary>
        static void BuildShed(Vector3 center, float yaw, float wMeters, float dMeters)
        {
            GameObject shed = new GameObject("Shed");
            shed.transform.SetParent(buildingsT, false);
            shed.transform.position = center;
            shed.transform.rotation = Quaternion.Euler(0f, yaw * Mathf.Rad2Deg, 0f);

            float m = 3.0f;                                  // 每块模块 3 米
            int nx = Mathf.Max(1, Mathf.RoundToInt(wMeters / m));
            int nz = Mathf.Max(1, Mathf.RoundToInt(dMeters / m));
            float W = nx * m, D = nz * m, H = 3.0f, FT = 0.30f;

            // 门：随机一面墙的中间模块开门洞
            int doorSide = Rng.Range(0, 4);
            int doorCnt = (doorSide == 0 || doorSide == 2) ? nx : nz;
            int doorIdx = Mathf.Clamp(doorCnt / 2, 0, doorCnt - 1);

            // 地板（金属板，顶面高度 FT）
            for (int ix = 0; ix < nx; ix++)
                for (int iz = 0; iz < nz; iz++)
                {
                    Vector3 lp = new Vector3(-W * 0.5f + (ix + 0.5f) * m, FT * 0.5f, -D * 0.5f + (iz + 0.5f) * m);
                    string fm = ((ix + iz) & 1) == 0 ? "floor" : "floor-old";
                    SpawnPiece(shed.transform, fm, lp, m, FT, m, 0f, 0f);
                    AddLocalBox(shed.transform, lp, new Vector3(m, FT, m), true, false);
                }

            // 四面墙
            for (int side = 0; side < 4; side++)
            {
                int cnt = (side == 0 || side == 2) ? nx : nz;
                for (int i = 0; i < cnt; i++)
                {
                    bool door = side == doorSide && i == doorIdx;
                    float cx, cz, rot;
                    if (side == 0) { cx = -W * 0.5f + (i + 0.5f) * m; cz = -D * 0.5f; rot = 0f; }
                    else if (side == 2) { cx = -W * 0.5f + (i + 0.5f) * m; cz = D * 0.5f; rot = 0f; }
                    else if (side == 1) { cx = W * 0.5f; cz = -D * 0.5f + (i + 0.5f) * m; rot = 90f; }
                    else { cx = -W * 0.5f; cz = -D * 0.5f + (i + 0.5f) * m; rot = 90f; }
                    Vector3 lp = new Vector3(cx, H * 0.5f, cz);
                    if (!door)
                    {
                        string wm = Rng.Chance(0.4f) ? "metal-panel-screws" : "metal-panel";
                        SpawnPiece(shed.transform, wm, lp, m, H, 0.34f, rot, 0f);
                        Vector3 lsz = rot == 0f ? new Vector3(m * 0.98f, H, 0.34f) : new Vector3(0.34f, H, m * 0.98f);
                        AddLocalBox(shed.transform, lp, lsz);
                    }
                    else
                    {
                        // 拱门门洞：洞口净宽约 1.57 米，两侧各补一块碰撞墙
                        SpawnPiece(shed.transform, "structure-metal-doorway", new Vector3(cx, 1.6f, cz), m, 3.2f, 0.32f, rot, 0f);
                        float gap = 1.57f;
                        float sideW = (m - gap) * 0.5f;
                        float off = gap * 0.5f + sideW * 0.5f;
                        Vector3 lsz = rot == 0f ? new Vector3(sideW, H, 0.34f) : new Vector3(0.34f, H, sideW);
                        Vector3 offA = rot == 0f ? new Vector3(-off, 0f, 0f) : new Vector3(0f, 0f, -off);
                        Vector3 offB = rot == 0f ? new Vector3(off, 0f, 0f) : new Vector3(0f, 0f, off);
                        Vector3 c3 = new Vector3(cx, H * 0.5f, cz);
                        AddLocalBox(shed.transform, c3 + offA, lsz);
                        AddLocalBox(shed.transform, c3 + offB, lsz);
                    }
                }
            }

            // 屋顶：金属板横放在墙顶（绕 X 轴旋转 90°），从 H 铺到 H+0.3
            for (int ix = 0; ix < nx; ix++)
                for (int iz = 0; iz < nz; iz++)
                {
                    Vector3 lp = new Vector3(-W * 0.5f + (ix + 0.5f) * m, H + 0.15f, -D * 0.5f + (iz + 0.5f) * m);
                    string rm = ((ix + iz) & 1) == 0 ? "metal-panel" : "metal-panel-screws";
                    SpawnPiece(shed.transform, rm, lp, m, m, 0.30f, 0f, 90f);
                }

            // 屋内战利品点（落在地板面上）
            for (int i = 0; i < 3; i++)
            {
                float lx = Rng.Range(-W * 0.5f + 1.0f, W * 0.5f - 1.0f);
                float lz = Rng.Range(-D * 0.5f + 1.0f, D * 0.5f - 1.0f);
                Vector3 wp2 = shed.transform.TransformPoint(new Vector3(lx, 0f, lz));
                wp2.y = Terrain.Ground(wp2.x, wp2.z) + FT + 0.02f;
                LootSpots.Add(wp2);
            }
        }

        /// <summary>
        /// 放置一块结构件：holder 放在 localCenter（可绕 X/Y 旋转），模型按包围盒精确缩放到 width×height×depth，
        /// 且包围盒中心与 holder 原点重合（不依赖模型自身轴心）。
        /// </summary>
        static GameObject SpawnPiece(Transform parent, string name, Vector3 localCenter, float width, float height, float depth, float rotY = 0f, float rotX = 0f)
        {
            GameObject raw = Models.Spawn("survival", name);
            if (raw == null) return null;
            Bounds b = Models.BoundsOf(raw);
            Vector3 sc = new Vector3(
                width / Mathf.Max(b.size.x, 0.0001f),
                height / Mathf.Max(b.size.y, 0.0001f),
                depth / Mathf.Max(b.size.z, 0.0001f));
            GameObject holder = new GameObject(name);
            holder.transform.SetParent(parent, false);
            holder.transform.localPosition = localCenter;
            holder.transform.localRotation = Quaternion.Euler(rotX, rotY, 0f);
            raw.transform.localScale = sc;
            raw.transform.localPosition = Vector3.Scale(-b.center, sc);
            raw.transform.localRotation = Quaternion.identity;
            raw.transform.SetParent(holder.transform, false);
            return holder;
        }

        /// <summary>把 shed 局部空间的矩形转成世界 AABB：同时生成真实碰撞体与 AI 数据</summary>
        static void AddLocalBox(Transform t, Vector3 localCenter, Vector3 localSize, bool physics = true, bool register = true)
        {
            Vector3 wp = t.TransformPoint(localCenter);
            Vector3 ax = t.TransformDirection(Vector3.right);
            Vector3 az = t.TransformDirection(Vector3.forward);
            float hx = t.localScale.x, hy = t.localScale.y, hz = t.localScale.z;
            Vector3 ext = new Vector3(
                (Mathf.Abs(ax.x) * localSize.x + Mathf.Abs(az.x) * localSize.z) * 0.5f * hx,
                localSize.y * 0.5f * hy,
                (Mathf.Abs(ax.z) * localSize.x + Mathf.Abs(az.z) * localSize.z) * 0.5f * hz);
            Box b = new Box { center = wp, half = ext };
            if (register) AddBox(b);
            if (physics)
            {
                GameObject col = new GameObject("col");
                col.transform.SetParent(t, false);
                col.transform.position = wp;
                BoxCollider bc = col.AddComponent<BoxCollider>();
                bc.center = Vector3.zero;
                bc.size = ext * 2f;
            }
        }

        // ------------------------------------------------------------ 植被
        static void BuildVegetation()
        {
            treesT = new GameObject("Vegetation").transform; treesT.SetParent(root, false);
            Rng.Seed(5521u);
            string[] trees = { "tree_pineTallB_detailed", "tree_pineTallA_detailed", "tree_pineRoundA", "tree_default", "tree_oak", "tree_palmDetailedTall", "tree_small" };
            string[] rocks = { "rock_largeA", "rock_largeC", "rock_smallA", "rock_smallD" };
            string[] bushes = { "plant_bushDetailed", "grass_large", "tree_small" };

            int placedTrees = 0;
            for (int i = 0; i < 1400 && placedTrees < 620; i++)
            {
                float a = Rng.Range(0f, Mathf.PI * 2f), r = Mathf.Sqrt(Rng.Value()) * (K.IslandR - 30f);
                float x = Mathf.Cos(a) * r, z = Mathf.Sin(a) * r;
                float h = Terrain.Height(x, z);
                if (h < 2.0f || h > 56f) continue;
                if (NearCompound(x, z, 30f)) continue;
                string nm = trees[Rng.Range(0, trees.Length)];
                GameObject raw = Models.Spawn("nature", nm);
                if (raw == null) continue;
                Bounds b = Models.BoundsOf(raw);
                float targetH = Rng.Range(7f, 13f);
                float s = targetH / Mathf.Max(b.size.y, 0.001f);
                raw.transform.localScale = Vector3.one * s;
                raw.transform.localPosition = new Vector3(-b.center.x * s, -b.min.y * s, -b.center.z * s);
                raw.transform.localRotation = Quaternion.Euler(0f, Rng.Range(0f, 360f), 0f);
                raw.transform.SetParent(treesT, false);
                raw.transform.position = new Vector3(x, h, z);
                placedTrees++;
            }

            int placedRocks = 0;
            for (int i = 0; i < 600 && placedRocks < 220; i++)
            {
                float a = Rng.Range(0f, Mathf.PI * 2f), r = Mathf.Sqrt(Rng.Value()) * (K.IslandR - 20f);
                float x = Mathf.Cos(a) * r, z = Mathf.Sin(a) * r;
                float h = Terrain.Height(x, z);
                if (h < 0.5f) continue;
                if (NearCompound(x, z, 26f)) continue;
                string nm = rocks[Rng.Range(0, rocks.Length)];
                GameObject raw = Models.Spawn("nature", nm);
                if (raw == null) continue;
                Bounds b = Models.BoundsOf(raw);
                float s = Rng.Range(1.6f, 4.2f) / Mathf.Max(Mathf.Max(b.size.x, b.size.z), 0.001f);
                raw.transform.localScale = Vector3.one * s;
                raw.transform.localPosition = new Vector3(-b.center.x * s, -b.min.y * s, -b.center.z * s);
                raw.transform.localRotation = Quaternion.Euler(0f, Rng.Range(0f, 360f), 0f);
                raw.transform.SetParent(treesT, false);
                raw.transform.position = new Vector3(x, h - 0.15f, z);
                placedRocks++;
            }

            int placedBush = 0;
            for (int i = 0; i < 500 && placedBush < 160; i++)
            {
                float a = Rng.Range(0f, Mathf.PI * 2f), r = Mathf.Sqrt(Rng.Value()) * (K.IslandR - 40f);
                float x = Mathf.Cos(a) * r, z = Mathf.Sin(a) * r;
                float h = Terrain.Height(x, z);
                if (h < 1.5f || NearCompound(x, z, 20f)) continue;
                string nm = bushes[Rng.Range(0, bushes.Length)];
                GameObject raw = Models.Spawn("nature", nm);
                if (raw == null) continue;
                Bounds b = Models.BoundsOf(raw);
                float s = Rng.Range(1.4f, 2.6f) / Mathf.Max(Mathf.Max(b.size.x, b.size.z), 0.001f);
                raw.transform.localScale = Vector3.one * s;
                raw.transform.localPosition = new Vector3(-b.center.x * s, -b.min.y * s, -b.center.z * s);
                raw.transform.localRotation = Quaternion.Euler(0f, Rng.Range(0f, 360f), 0f);
                raw.transform.SetParent(treesT, false);
                raw.transform.position = new Vector3(x, h, z);
                placedBush++;
            }

            try { StaticBatchingUtility.Combine(treesT.gameObject); } catch { }
        }

        static bool NearCompound(float x, float z, float r)
        {
            for (int i = 0; i < CompoundCenters.Count; i++)
            {
                Vector3 c = CompoundCenters[i];
                float dx = x - c.x, dz = z - c.z;
                if (dx * dx + dz * dz < r * r) return true;
            }
            return false;
        }

        // ------------------------------------------------------------ 查询
        /// <summary>与世界几何求交（子弹、镜头避障）</summary>
        public static bool Ray(Vector3 from, Vector3 dir, float dist, out RaycastHit hit)
        {
            return Physics.Raycast(from, dir, out hit, dist, WorldMask, QueryTriggerInteraction.Ignore);
        }

        /// <summary>水平移动时的 AABB 阻挡解析（供 AI 使用）</summary>
        public static Vector3 SlideMove(Vector3 pos, Vector3 delta, float radius)
        {
            Vector3 np = pos + delta;
            List<int> list = _queryTmp;
            QueryBoxes(np, radius + 1.2f, list);
            for (int i = 0; i < list.Count; i++)
            {
                Box b = boxes[list[i]];
                if (np.y > b.Top - 0.2f) continue;          // 在屋顶上方
                float dx = np.x - b.center.x, dz = np.z - b.center.z;
                float ox = b.half.x + radius - Mathf.Abs(dx);
                float oz = b.half.z + radius - Mathf.Abs(dz);
                if (ox > 0f && oz > 0f)
                {
                    if (ox < oz) np.x = b.center.x + Mathf.Sign(dx == 0f ? 1f : dx) * (b.half.x + radius);
                    else np.z = b.center.z + Mathf.Sign(dz == 0f ? 1f : dz) * (b.half.z + radius);
                }
            }
            return np;
        }

        static readonly List<int> _queryTmp = new List<int>();
    }
}
