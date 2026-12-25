using System.Collections.Generic;
using UnityEngine;

// 地图定义与程序化生成
public class MapSpec
{
    public string id;
    public string title;
    public string tip;
    public Color sky;
    public Color ground;          // 平行光
        var lgo = new GameObject("Sun");
        lgo.transform.SetParent(root, false);
        var sun = lgo.AddComponent<Light>();
        sun.type = LightType.Directional;
        sun.intensity = 1.1f;
        sun.color = spec.id == "desert" ? new Color(1f, 0.94f, 0.80f) : new Color(1f, 0.98f, 0.92f);
        sun.shadows = LightShadows.None;
        lgo.transform.rotation = Quaternion.Euler(48f, -32f, 0f);

        // 地面底色
    public Color groundLine;
    public Color fog;
    public Color[] mats = new Color[6]; // 0 墙 1 墙2 2 木箱 3 木箱2 4 金属 5 顶棚
    public Color decor;
    public int decorCount;
    public float[][] boxes;
    public Vector3[] spawns;
}

public static class World
{
    public const float Half = 37f;      // 74 x 74 外场
    public const float WallH = 6f;

    public static readonly List<MapSpec> All = new List<MapSpec>();

    static World()
    {
        var island = new MapSpec
        {
            id = "island",
            title = "海岛前哨",
            tip = "74×74 外场，建筑群与金属掩体交错，适合中近距离刚枪。",
            sky = new Color(0.56f, 0.70f, 0.80f),
            ground = new Color(0.42f, 0.47f, 0.38f),
            groundLine = new Color(0.60f, 0.66f, 0.58f),
            fog = new Color(0.56f, 0.70f, 0.80f),
            decor = new Color(0.30f, 0.35f, 0.31f),
            decorCount = 12,
            boxes = new float[][]
            {
                new float[]{-28,2.2f,-18,12,4.4f,8,1}, new float[]{-28,4.6f,-18,12.4f,0.4f,8.4f,5},
                new float[]{22,2.2f,-22,10,4.4f,10,1}, new float[]{22,4.6f,-22,10.4f,0.4f,10.4f,5},
                new float[]{0,1.6f,-38,16,3.2f,6,0},
                new float[]{-6,1.2f,-8,4,2.4f,1.2f,2}, new float[]{7,1.2f,-10,4,2.4f,1.2f,3},
                new float[]{0,1.0f,6,7,2.0f,1.0f,4},
                new float[]{-16,1.3f,10,3,2.6f,3,2}, new float[]{14,1.3f,12,3,2.6f,3,3},
                new float[]{-20,1.0f,36,8,2.0f,1.0f,4}, new float[]{20,1.0f,34,8,2.0f,1.0f,4},
                new float[]{34,1.5f,4,1.2f,3.0f,8,1}, new float[]{-34,1.5f,6,1.2f,3.0f,8,1},
                new float[]{2,1.0f,-22,1.2f,2.0f,8,2}, new float[]{-4,1.0f,22,6,2.0f,1.0f,3},
                new float[]{10,1.0f,24,1.0f,2.0f,6,4}, new float[]{-12,1.0f,-30,1.0f,2.0f,7,2},
                new float[]{28,1.0f,16,1.0f,2.0f,7,3}, new float[]{-30,1.0f,-2,1.0f,2.0f,5,4},
                new float[]{38,2.0f,-8,6,4.0f,6,1}
            },
            spawns = new Vector3[]
            {
                new Vector3(0, 0, 28), new Vector3(-26, 0, 10), new Vector3(24, 0, 12),
                new Vector3(-6, 0, -26), new Vector3(16, 0, -32), new Vector3(-30, 0, -6),
                new Vector3(30, 0, 26), new Vector3(4, 0, 14)
            }
        };
        island.mats[0] = new Color(0.42f, 0.46f, 0.40f);
        island.mats[1] = new Color(0.35f, 0.39f, 0.35f);
        island.mats[2] = new Color(0.54f, 0.41f, 0.24f);
        island.mats[3] = new Color(0.61f, 0.48f, 0.29f);
        island.mats[4] = new Color(0.49f, 0.54f, 0.52f);
        island.mats[5] = new Color(0.54f, 0.58f, 0.53f);

        var desert = new MapSpec
        {
            id = "desert",
            title = "沙漠遗迹",
            tip = "土坯建筑、中央高塔与开阔沙地，视野更远，适合远距离对枪。",
            sky = new Color(0.85f, 0.77f, 0.60f),
            ground = new Color(0.77f, 0.66f, 0.47f),
            groundLine = new Color(0.62f, 0.51f, 0.33f),
            fog = new Color(0.85f, 0.77f, 0.60f),
            decor = new Color(0.54f, 0.44f, 0.28f),
            decorCount = 10,
            boxes = new float[][]
            {
                new float[]{-26,2.2f,-20,12,4.4f,8,1}, new float[]{-26,4.6f,-20,12.4f,0.4f,8.4f,5},
                new float[]{24,2.2f,-24,10,4.4f,10,1}, new float[]{24,4.6f,-24,10.4f,0.4f,10.4f,5},
                new float[]{0,1.6f,-40,18,3.2f,6,0},
                new float[]{0,3.0f,-4,6,6.0f,6,1}, new float[]{0,6.2f,-4,6.6f,0.4f,6.6f,5},
                new float[]{-10,1.2f,-12,4,2.4f,1.2f,2}, new float[]{11,1.2f,-14,4,2.4f,1.2f,3},
                new float[]{0,1.0f,8,7,2.0f,1.0f,4},
                new float[]{-18,1.3f,12,3,2.6f,3,2}, new float[]{16,1.3f,14,3,2.6f,3,3},
                new float[]{-22,1.0f,34,8,2.0f,1.0f,4}, new float[]{22,1.0f,32,8,2.0f,1.0f,4},
                new float[]{34,1.5f,6,1.2f,3.0f,8,1}, new float[]{-34,1.5f,8,1.2f,3.0f,8,1},
                new float[]{2,1.0f,-26,1.2f,2.0f,8,2}, new float[]{-6,1.0f,24,6,2.0f,1.0f,3},
                new float[]{12,1.0f,26,1.0f,2.0f,6,4}, new float[]{-14,1.0f,-30,1.0f,2.0f,7,2},
                new float[]{30,1.0f,18,1.0f,2.0f,7,3}, new float[]{-30,1.0f,0,1.0f,2.0f,5,4},
                new float[]{38,2.0f,-10,6,4.0f,6,1},
                new float[]{-40,1.2f,-26,4,2.4f,4,3}, new float[]{40,1.2f,22,4,2.4f,4,2}
            },
            spawns = new Vector3[]
            {
                new Vector3(0, 0, 30), new Vector3(-24, 0, 14), new Vector3(26, 0, 14),
                new Vector3(-8, 0, -28), new Vector3(18, 0, -34), new Vector3(-32, 0, -4),
                new Vector3(32, 0, 28), new Vector3(6, 0, 16)
            }
        };
        desert.mats[0] = new Color(0.69f, 0.54f, 0.37f);
        desert.mats[1] = new Color(0.60f, 0.45f, 0.30f);
        desert.mats[2] = new Color(0.54f, 0.41f, 0.25f);
        desert.mats[3] = new Color(0.66f, 0.50f, 0.31f);
        desert.mats[4] = new Color(0.54f, 0.51f, 0.47f);
        desert.mats[5] = new Color(0.76f, 0.63f, 0.43f);

        All.Add(island);
        All.Add(desert);
    }

    public static MapSpec Get(string id)
    {
        for (int i = 0; i < All.Count; i++)
            if (All[i].id == id) return All[i];
        return All[0];
    }

    public static Transform Build(MapSpec spec, Transform parent)
    {
        var root = new GameObject("World_" + spec.id).transform;
        root.SetParent(parent, false);

        // 光照与雾
        RenderSettings.fog = true;
        RenderSettings.fogMode = FogMode.Linear;
        RenderSettings.fogColor = spec.fog;
        RenderSettings.fogStartDistance = 60f;
        RenderSettings.fogEndDistance = 190f;
        RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Flat;
        RenderSettings.ambientLight = new Color(0.55f, 0.58f, 0.55f);

        // 地面
        var tex = Kit.Grid(spec.ground, spec.groundLine, Color.white, 128, 32);
        var groundMat = Kit.Textured(tex, spec.ground * 1.15f, 22f);
        Kit.Cube(root, new Vector3(0, -0.5f, 0), new Vector3(Half * 2f, 1f, Half * 2f), groundMat, "ground", true);

        // 外墙
        var m0 = Kit.Solid(spec.mats[0]);
        var m1 = Kit.Solid(spec.mats[1]);
        Kit.Cube(root, new Vector3(0, WallH * 0.5f, -Half), new Vector3(Half * 2f, WallH, 2f), m0, "wall_n", true);
        Kit.Cube(root, new Vector3(0, WallH * 0.5f, Half), new Vector3(Half * 2f, WallH, 2f), m0, "wall_s", true);
        Kit.Cube(root, new Vector3(-Half, WallH * 0.5f, 0), new Vector3(2f, WallH, Half * 2f), m1, "wall_w", true);
        Kit.Cube(root, new Vector3(Half, WallH * 0.5f, 0), new Vector3(2f, WallH, Half * 2f), m1, "wall_e", true);

        // 掩体与建筑
        var mats = new Material[6];
        for (int i = 0; i < 6; i++) mats[i] = Kit.Solid(spec.mats[i]);
        for (int i = 0; i < spec.boxes.Length; i++)
        {
            var b = spec.boxes[i];
            int mi = Mathf.Clamp((int)b[6], 0, 5);
            Kit.Cube(root,
                new Vector3(b[0], b[1], b[2]),
                new Vector3(b[3], b[4], b[5]),
                mats[mi], "cover_" + i, true);
        }

        // 远景装饰（无碰撞）
        var decorMat = Kit.Solid(spec.decor);
        for (int t = 0; t < spec.decorCount; t++)
        {
            float ang = (t / (float)spec.decorCount) * Mathf.PI * 2f;
            float r = 88f + (t % 3) * 6f;
            float h = 10f + (t % 4) * 3f;
            Kit.Cube(root,
                new Vector3(Mathf.Cos(ang) * r, h * 0.5f, Mathf.Sin(ang) * r),
                new Vector3(6f, h, 6f),
                decorMat, "decor_" + t, false);
        }

        return root;
    }
}
