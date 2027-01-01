using System.Collections.Generic;
using UnityEngine;

namespace BR
{
    /// <summary>
    /// 程序化地图：高度场地形 + 水面 + 9 个建筑群（含带门窗的房屋）+ 植被岩石 +
    /// 外部 CC0 模型道具（缺资源时自动退回程序化基元）+ 战利品刷新点。
    /// </summary>
    public class WorldGenerator : MonoBehaviour
    {
        public Transform worldRoot;
        public Transform lootRoot;
        public readonly List<Vector3> lootPoints = new List<Vector3>();

        System.Random _rng;
        Material _groundMat, _waterMat, _wallMat, _wallDarkMat, _roofMat, _woodMat, _metalMat;
        Material _treeMat, _trunkMat, _rockMat;

        static readonly string[] PropModels =
        {
            "old_military_crate", "wooden_military_crate", "wooden_crate_01", "Barrel_01", "barrel_03",
            "old_tyre", "covered_car", "portable_generator", "street_lamp_01",
            "industrial_pastic_container", "hand_truck"
        };

        public void Generate(int seed)
        {
            _rng = new System.Random(seed);
            lootPoints.Clear();

            worldRoot = new GameObject("World").transform;
            worldRoot.SetParent(transform, false);
            lootRoot = new GameObject("Loot").transform;
            lootRoot.SetParent(transform, false);

            _groundMat = MatLib.Textured(Color.white, TerrainTexture(), 28f, 0.05f);
            _waterMat = MatLib.Transparent(GameConfig.ColorWater, false);
            _wallMat = MatLib.Opaque(GameConfig.ColorWall, 0.1f);
            _wallDarkMat = MatLib.Opaque(GameConfig.ColorWallDark, 0.1f);
            _roofMat = MatLib.Opaque(GameConfig.ColorRoof, 0.1f);
            _woodMat = MatLib.Opaque(GameConfig.ColorWood, 0.1f);
            _metalMat = MatLib.Opaque(GameConfig.ColorMetal, 0.3f, 0.5f);
            _treeMat = MatLib.Opaque(GameConfig.ColorTree, 0.05f);
            _trunkMat = MatLib.Opaque(new Color(0.28f, 0.20f, 0.13f), 0.05f);
            _rockMat = MatLib.Opaque(GameConfig.ColorRock, 0.08f);

            BuildTerrain();
            BuildWater();
            BuildCompounds();
            BuildScatter();

            // 合并静态网格，降低移动端 DrawCall（外部模型网格若不可读会跳过，不影响运行）
            try
            {
                StaticBatchingUtility.Combine(worldRoot.gameObject);
            }
            catch (System.Exception e)
            {
                Debug.LogWarning("[WorldGenerator] 静态合批跳过: " + e.Message);
            }
        }

        // ---------------- 地形 ----------------
        Texture2D TerrainTexture()
        {
            const int size = 128;
            var tex = new Texture2D(size, size, TextureFormat.RGBA32, true);
            tex.wrapMode = TextureWrapMode.Repeat;
            tex.filterMode = FilterMode.Bilinear;
            var px = new Color[size * size];
            Color grass = new Color(0.34f, 0.44f, 0.24f);
            Color grass2 = new Color(0.42f, 0.46f, 0.26f);
            Color dirt = new Color(0.45f, 0.38f, 0.27f);
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float n1 = Mathf.PerlinNoise(x * 0.06f, y * 0.06f);
                    float n2 = Mathf.PerlinNoise(x * 0.21f + 17f, y * 0.21f + 5f);
                    Color c = Color.Lerp(grass, grass2, n1);
                    float d = Mathf.Clamp01((n2 - 0.62f) * 4f);
                    c = Color.Lerp(c, dirt, d * 0.7f);
                    c *= 0.92f + n2 * 0.16f;
                    c.a = 1f;
                    px[y * size + x] = c;
                }
            }
            tex.SetPixels(px);
            tex.Apply();
            return tex;
        }

        void BuildTerrain()
        {
            const int res = 128;
            float size = GameConfig.MapSize;
            float half = size * 0.5f;
            float step = size / res;

            var verts = new Vector3[(res + 1) * (res + 1)];
            var uvs = new Vector2[verts.Length];
            var tris = new int[res * res * 6];

            for (int z = 0; z <= res; z++)
            {
                for (int x = 0; x <= res; x++)
                {
                    float wx = -half + x * step;
                    float wz = -half + z * step;
                    int idx = z * (res + 1) + x;
                    verts[idx] = new Vector3(wx, MapLayout.Height(wx, wz), wz);
                    uvs[idx] = new Vector2(x / (float)res, z / (float)res);
                }
            }

            int ti = 0;
            for (int z = 0; z < res; z++)
            {
                for (int x = 0; x < res; x++)
                {
                    int a = z * (res + 1) + x;
                    int b = a + 1;
                    int c = a + (res + 1);
                    int d = c + 1;
                    tris[ti++] = a; tris[ti++] = c; tris[ti++] = b;
                    tris[ti++] = b; tris[ti++] = c; tris[ti++] = d;
                }
            }

            var mesh = new Mesh();
            mesh.name = "Terrain";
            mesh.indexFormat = UnityEngine.Rendering.IndexFormat.UInt16;
            mesh.vertices = verts;
            mesh.uv = uvs;
            mesh.triangles = tris;
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();

            var go = new GameObject("Terrain");
            go.transform.SetParent(worldRoot, false);
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            var mr = go.AddComponent<MeshRenderer>();
            mr.sharedMaterial = _groundMat;
            mr.receiveShadows = true;
            var mc = go.AddComponent<MeshCollider>();
            mc.sharedMesh = mesh;
        }

        void BuildWater()
        {
            var water = Util.Prim(PrimitiveType.Quad, worldRoot, "Water",
                new Vector3(0f, GameConfig.WaterLevel, 0f),
                new Vector3(GameConfig.MapSize * 1.4f, GameConfig.MapSize * 1.4f, 1f),
                _waterMat, false, false);
            water.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
        }

        // ---------------- 建筑群 ----------------
        void BuildCompounds()
        {
            foreach (var c in MapLayout.Compounds)
            {
                var root = new GameObject("Compound_" + c.name).transform;
                root.SetParent(worldRoot, false);
                root.position = new Vector3(c.center.x, c.height, c.center.y);

                // 房屋围绕中心环形分布
                int houses = c.houses;
                for (int i = 0; i < houses; i++)
                {
                    float ang = (i / (float)houses) * Mathf.PI * 2f + (float)_rng.NextDouble() * 0.5f;
                    float dist = 6f + (float)_rng.NextDouble() * (c.radius * 0.40f);
                    Vector3 p = new Vector3(Mathf.Cos(ang) * dist, 0f, Mathf.Sin(ang) * dist);
                    float yaw = (float)_rng.NextDouble() * 360f;
                    BuildHouse(root, p, yaw);
                }

                // 建筑群中心：箱子 / 掩体 + 战利品
                BuildCrateCluster(root, new Vector3(0f, 0f, 0f));

                // 周围散落道具与战利品点
                int props = 6 + _rng.Next(6);
                for (int i = 0; i < props; i++)
                {
                    Vector3 off = Util.RandomPointInCircle(_rng, Vector3.zero, c.radius * 0.95f);
                    Vector3 lp = new Vector3(off.x, 0f, off.z);
                    float r = (float)_rng.NextDouble();
                    if (r < 0.45)
                    {
                        BuildProp(root, lp, PropModels[_rng.Next(PropModels.Length)]);
                    }
                    else if (r < 0.75)
                    {
                        lootPoints.Add(new Vector3(c.center.x + lp.x, c.height, c.center.y + lp.z));
                    }
                }

                // 建筑群外围的零星战利品点
                for (int i = 0; i < 5; i++)
                {
                    Vector3 off = Util.RandomPointInCircle(_rng, Vector3.zero, c.radius + 20f);
                    lootPoints.Add(new Vector3(c.center.x + off.x, c.height, c.center.y + off.z));
                }
            }
        }

        void BuildHouse(Transform parent, Vector3 localCenter, float yaw)
        {
            var root = new GameObject("House").transform;
            root.SetParent(parent, false);
            root.localPosition = localCenter;
            root.localRotation = Quaternion.Euler(0f, yaw, 0f);

            const float W = 8f, D = 7f, H = 3f, T = 0.25f;
            float hw = W * 0.5f, hd = D * 0.5f;

            // 地板与屋顶
            Util.Prim(PrimitiveType.Cube, root, "Floor", new Vector3(0f, -0.1f, 0f), new Vector3(W, 0.2f, D), _wallDarkMat);
            Util.Prim(PrimitiveType.Cube, root, "Roof", new Vector3(0f, H + 0.12f, 0f), new Vector3(W + 0.7f, 0.24f, D + 0.7f), _roofMat);

            // 前墙（+Z）：门洞 + 窗
            float doorW = 1.4f;
            float sideW = hw - doorW * 0.5f;
            Util.Prim(PrimitiveType.Cube, root, "FrontL", new Vector3(-(doorW * 0.5f + sideW * 0.5f), H * 0.5f, hd - T * 0.5f),
                new Vector3(sideW, H, T), _wallMat);
            Util.Prim(PrimitiveType.Cube, root, "FrontR", new Vector3(doorW * 0.5f + sideW * 0.5f, H * 0.5f, hd - T * 0.5f),
                new Vector3(sideW, H, T), _wallMat);
            Util.Prim(PrimitiveType.Cube, root, "FrontLintel", new Vector3(0f, H - 0.45f, hd - T * 0.5f),
                new Vector3(doorW, 0.9f, T), _wallMat);

            // 后墙（-Z）：窗洞
            float winW = 1.6f;
            float backSide = (W - winW) * 0.5f;
            Util.Prim(PrimitiveType.Cube, root, "BackL", new Vector3(-(winW * 0.5f + backSide * 0.5f), H * 0.5f, -hd + T * 0.5f),
                new Vector3(backSide, H, T), _wallMat);
            Util.Prim(PrimitiveType.Cube, root, "BackR", new Vector3(winW * 0.5f + backSide * 0.5f, H * 0.5f, -hd + T * 0.5f),
                new Vector3(backSide, H, T), _wallMat);
            Util.Prim(PrimitiveType.Cube, root, "BackSill", new Vector3(0f, 0.45f, -hd + T * 0.5f),
                new Vector3(winW, 0.9f, T), _wallMat);
            Util.Prim(PrimitiveType.Cube, root, "BackLintel", new Vector3(0f, H - 0.35f, -hd + T * 0.5f),
                new Vector3(winW, 0.7f, T), _wallMat);

            // 侧墙
            Util.Prim(PrimitiveType.Cube, root, "SideL", new Vector3(-hw + T * 0.5f, H * 0.5f, 0f), new Vector3(T, H, D), _wallMat);
            Util.Prim(PrimitiveType.Cube, root, "SideR", new Vector3(hw - T * 0.5f, H * 0.5f, 0f), new Vector3(T, H, D), _wallMat);

            // 室内隔断（带通道）
            Util.Prim(PrimitiveType.Cube, root, "Partition", new Vector3(-1.2f, H * 0.5f, 0.2f), new Vector3(T, H, D * 0.55f), _wallDarkMat);

            // 室内战利品点
            for (int i = 0; i < 3; i++)
            {
                Vector3 lp = root.TransformPoint(new Vector3(
                    (float)_rng.NextDouble() * (W - 2.4f) - (W * 0.5f - 1.2f),
                    0.05f,
                    (float)_rng.NextDouble() * (D - 2.4f) - (D * 0.5f - 1.2f)));
                lootPoints.Add(lp);
            }
        }

        void BuildCrateCluster(Transform parent, Vector3 localPos)
        {
            var root = new GameObject("Crates").transform;
            root.SetParent(parent, false);
            root.localPosition = localPos;

            for (int i = 0; i < 3; i++)
            {
                Vector3 p = new Vector3((float)_rng.NextDouble() * 5f - 2.5f, 0f, (float)_rng.NextDouble() * 5f - 2.5f);
                string id = _rng.NextDouble() < 0.5 ? "old_military_crate" : "wooden_military_crate";
                BuildProp(root, p, id);
            }
            for (int i = 0; i < 3; i++)
                lootPoints.Add(parent.TransformPoint(localPos + new Vector3((float)_rng.NextDouble() * 6f - 3f, 0f, (float)_rng.NextDouble() * 6f - 3f)));
        }

        void BuildProp(Transform parent, Vector3 localPos, string modelId)
        {
            // 优先用外部 CC0 模型；缺失时用基元兜底
            GameObject go = null;
            float scale = 1f;
            switch (modelId)
            {
                case "old_military_crate":
                case "wooden_military_crate":
                case "wooden_crate_01":
                    scale = 1f; break;
                case "Barrel_01":
                case "barrel_03":
                    scale = 1f; break;
                case "old_tyre":
                    scale = 1f; break;
                case "covered_car":
                    scale = 1f; break;
                case "portable_generator":
                    scale = 1f; break;
                case "street_lamp_01":
                    scale = 1f; break;
                case "industrial_pastic_container":
                    scale = 1f; break;
                case "hand_truck":
                    scale = 1f; break;
            }

            if (ModelLibrary.Exists(modelId))
            {
                go = ModelLibrary.Spawn(modelId, parent, scale, true);
            }

            if (go == null)
            {
                // 程序化兜底
                if (modelId == "Barrel_01" || modelId == "barrel_03")
                {
                    go = Util.Prim(PrimitiveType.Cylinder, parent, "Barrel", Vector3.zero,
                        new Vector3(0.6f, 0.45f, 0.6f), _metalMat);
                }
                else if (modelId == "old_tyre")
                {
                    go = Util.Prim(PrimitiveType.Cylinder, parent, "Tyre", Vector3.zero,
                        new Vector3(0.75f, 0.12f, 0.75f), MatLib.Opaque(new Color(0.12f, 0.12f, 0.12f), 0.1f));
                }
                else if (modelId == "covered_car")
                {
                    var root = new GameObject("Car");
                    root.transform.SetParent(parent, false);
                    Util.Prim(PrimitiveType.Cube, root.transform, "Body", new Vector3(0f, 0.75f, 0f),
                        new Vector3(1.9f, 1.1f, 4.4f), MatLib.Opaque(new Color(0.35f, 0.38f, 0.36f), 0.2f));
                    Util.Prim(PrimitiveType.Cube, root.transform, "Cabin", new Vector3(0f, 1.45f, -0.2f),
                        new Vector3(1.7f, 0.7f, 2.2f), MatLib.Opaque(new Color(0.30f, 0.33f, 0.32f), 0.2f));
                    go = root;
                }
                else if (modelId == "street_lamp_01")
                {
                    var root = new GameObject("Lamp");
                    root.transform.SetParent(parent, false);
                    Util.Prim(PrimitiveType.Cylinder, root.transform, "Pole", new Vector3(0f, 2.6f, 0f),
                        new Vector3(0.14f, 2.6f, 0.14f), _metalMat);
                    Util.Prim(PrimitiveType.Cube, root.transform, "Head", new Vector3(0.35f, 5.15f, 0f),
                        new Vector3(0.9f, 0.14f, 0.28f), MatLib.Emissive(new Color(0.8f, 0.8f, 0.75f), new Color(0.5f, 0.45f, 0.3f)));
                    go = root;
                }
                else if (modelId == "industrial_pastic_container" || modelId == "hand_truck")
                {
                    go = Util.Prim(PrimitiveType.Cube, parent, "Box", Vector3.zero,
                        new Vector3(1.1f, 0.9f, 1.1f), _metalMat);
                }
                else if (modelId == "portable_generator")
                {
                    go = Util.Prim(PrimitiveType.Cube, parent, "Generator", Vector3.zero,
                        new Vector3(1.2f, 0.8f, 0.8f), _metalMat);
                }
                else
                {
                    go = Util.Prim(PrimitiveType.Cube, parent, "Crate", Vector3.zero,
                        new Vector3(1.0f, 0.8f, 1.0f), _woodMat);
                }
            }

            if (go != null)
            {
                go.transform.SetParent(parent, false);
                go.transform.localPosition = MapLayout.Ground(
                    parent.TransformPoint(localPos).x, parent.TransformPoint(localPos).z, 0f) - parent.position;
                go.transform.localRotation = Quaternion.Euler(0f, (float)_rng.NextDouble() * 360f, 0f);
            }
        }

        // ---------------- 植被 / 岩石 ----------------
        void BuildScatter()
        {
            var root = new GameObject("Scatter").transform;
            root.SetParent(worldRoot, false);

            int treeCount = 0, rockCount = 0;
            for (int i = 0; i < 900 && (treeCount < 130 || rockCount < 60); i++)
            {
                Vector3 p = MapLayout.RandomLandPoint(_rng, GameConfig.WaterLevel + 1.5f, 48f, true);
                if (treeCount < 130 && _rng.NextDouble() < 0.72)
                {
                    BuildTree(root, p);
                    treeCount++;
                }
                else if (rockCount < 60)
                {
                    BuildRock(root, p);
                    rockCount++;
                }
            }
        }

        void BuildTree(Transform parent, Vector3 pos)
        {
            var root = new GameObject("Tree").transform;
            root.SetParent(parent, false);
            root.position = pos;
            float scale = 0.8f + (float)_rng.NextDouble() * 0.9f;
            float yaw = (float)_rng.NextDouble() * 360f;

            var trunk = Util.Prim(PrimitiveType.Cylinder, root, "Trunk",
                new Vector3(0f, 1.6f * scale, 0f), new Vector3(0.34f * scale, 1.6f * scale, 0.34f * scale), _trunkMat, false);
            trunk.transform.localRotation = Quaternion.Euler(0f, yaw, 0f);
            var col = root.gameObject.AddComponent<CapsuleCollider>();
            col.center = new Vector3(0f, 1.6f * scale, 0f);
            col.height = 3.2f * scale;
            col.radius = 0.28f * scale;

            Color leaf = Util.Vary(GameConfig.ColorTree, 0.05f, _rng);
            var leafMat = MatLib.Opaque(leaf, 0.05f);
            for (int i = 0; i < 3; i++)
            {
                float y = (2.6f + i * 1.15f) * scale;
                float r = (2.2f - i * 0.45f) * scale;
                var blob = Util.Prim(PrimitiveType.Sphere, root, "Leaf" + i,
                    new Vector3((float)_rng.NextDouble() * 0.3f - 0.15f, y, (float)_rng.NextDouble() * 0.3f - 0.15f),
                    new Vector3(r * 2f, r * 1.5f, r * 2f), leafMat, false);
                blob.transform.localRotation = Quaternion.Euler(0f, yaw + i * 47f, 0f);
            }
        }

        void BuildRock(Transform parent, Vector3 pos)
        {
            var go = Util.Prim(PrimitiveType.Sphere, parent, "Rock", pos,
                new Vector3(1.6f + (float)_rng.NextDouble() * 2.4f, 1.2f + (float)_rng.NextDouble() * 1.4f,
                    1.6f + (float)_rng.NextDouble() * 2.4f), _rockMat, true);
            go.transform.rotation = Quaternion.Euler((float)_rng.NextDouble() * 25f, (float)_rng.NextDouble() * 360f,
                (float)_rng.NextDouble() * 25f);
        }
    }
}
