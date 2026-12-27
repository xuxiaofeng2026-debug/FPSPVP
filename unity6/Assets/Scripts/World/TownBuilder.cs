using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// 据点建造器：城镇街道网格、港区、公寓城、仓库区、村落，以及监狱 / 军事基地 / 发电站 / 学校 / 码头 / 采石场 / 地堡 / 铁塔 / 废墟。
/// 所有几何体按 1000m 区块累加，最后每个区块只产生少量合并 Mesh（含碰撞），手机上 draw call 很低。
/// </summary>
public static class TownBuilder
{
    public static Material Wall;
    public static Material Roof;
    public static Material Metal;
    public static Material Wood;

    /// <summary>(x,z) → 地形高度</summary>
    public static System.Func<float, float, float> Ground;
    /// <summary>(x,z) → 该点所属区块的合批容器</summary>
    public static System.Func<float, float, Batch> ChunkAt;
    /// <summary>战利品点位收集</summary>
    public static List<Vector3> Loot;

    // ================================================================ 合批
    public class Batch
    {
        public Transform Root;
        public Dictionary<Material, List<CombineInstance>> Groups = new Dictionary<Material, List<CombineInstance>>();

        public void Add(Material m, Vector3 center, Vector3 size, Quaternion rot)
        {
            Material mat = m != null ? m : Wall;
            if (mat == null) return;
            List<CombineInstance> list;
            if (!Groups.TryGetValue(mat, out list))
            {
                list = new List<CombineInstance>();
                Groups[mat] = list;
            }
            list.Add(MeshUtils.Box(center, size, rot));
        }
    }

    static Vector3 P(Vector3 o, Quaternion q, Vector3 l)
    {
        return o + q * l;
    }

    // ================================================================ 城镇（街道网格）
    public static void Town(float cx, float cz, float radius, int count, int style)
    {
        float street = style == 2 ? 36f : 30f;
        if (style == 4) street = 42f;
        int cells = Mathf.CeilToInt(radius / street);
        int made = 0;

        float occupancy = 0.72f;
        if (style == 1) occupancy = 0.55f;
        if (style == 2) occupancy = 0.68f;
        if (style == 3) occupancy = 0.5f;
        if (style == 4) occupancy = 0.45f;

        for (int gx = -cells; gx <= cells && made < count; gx++)
        {
            for (int gz = -cells; gz <= cells && made < count; gz++)
            {
                float x = cx + gx * street + (UnityEngine.Random.value - 0.5f) * 5f;
                float z = cz + gz * street + (UnityEngine.Random.value - 0.5f) * 5f;

                float dist = Mathf.Sqrt((x - cx) * (x - cx) + (z - cz) * (z - cz));
                if (dist > radius) continue;

                float h = Ground(x, z);
                if (h < 2.5f) continue;
                if (UnityEngine.Random.value > occupancy) continue;

                float yaw = UnityEngine.Random.value < 0.5f ? 0f : 90f;

                switch (style)
                {
                    case 1:
                        if (UnityEngine.Random.value < 0.55f)
                            Warehouse(x, z, yaw, UnityEngine.Random.Range(20f, 30f), UnityEngine.Random.Range(11f, 15f));
                        else
                            House(x, z, yaw, UnityEngine.Random.Range(1, 3), UnityEngine.Random.Range(8f, 11f), UnityEngine.Random.Range(9f, 12f));
                        if (UnityEngine.Random.value < 0.45f) ContainerStack(x + 12f, z + 9f, yaw);
                        if (UnityEngine.Random.value < 0.06f) Crane(x - 16f, z + 4f, yaw);
                        break;

                    case 2:
                        if (UnityEngine.Random.value < 0.6f)
                            Apartment(x, z, yaw, UnityEngine.Random.Range(13f, 16f), UnityEngine.Random.Range(10f, 12f));
                        else
                            House(x, z, yaw, 1, UnityEngine.Random.Range(9f, 12f), UnityEngine.Random.Range(9f, 12f));
                        break;

                    case 3:
                        if (UnityEngine.Random.value < 0.75f)
                            Warehouse(x, z, yaw, UnityEngine.Random.Range(22f, 32f), UnityEngine.Random.Range(12f, 16f));
                        else
                            House(x, z, yaw, 1, UnityEngine.Random.Range(8f, 10f), UnityEngine.Random.Range(9f, 11f));
                        if (UnityEngine.Random.value < 0.35f) ContainerStack(x + 13f, z - 8f, yaw);
                        break;

                    case 4:
                        House(x, z, yaw, 1, UnityEngine.Random.Range(8f, 10f), UnityEngine.Random.Range(8f, 11f));
                        break;

                    default:
                        if (UnityEngine.Random.value < 0.16f)
                            Apartment(x, z, yaw, UnityEngine.Random.Range(12f, 14f), UnityEngine.Random.Range(10f, 12f));
                        else
                            House(x, z, yaw, UnityEngine.Random.Range(1, 3), UnityEngine.Random.Range(8f, 11f), UnityEngine.Random.Range(9f, 12f));
                        break;
                }
                made++;
            }
        }
    }

    // ================================================================ 特殊据点
    public static void Compound(float cx, float cz, float radius, int style)
    {
        switch (style)
        {
            case 5: Prison(cx, cz); break;
            case 6: MilitaryBase(cx, cz); break;
            case 7: PowerPlant(cx, cz); break;
            case 8: SchoolSite(cx, cz); break;
            case 9: Pier(cx, cz); break;
            case 10: QuarrySite(cx, cz); break;
            case 11: Bunker(cx, cz); break;
            case 12: RadioTower(cx, cz); break;
            case 13: RuinsSite(cx, cz); break;
            default: Town(cx, cz, radius, 8, 4); break;
        }
    }

    // 监狱：围墙 + 岗楼 + 三个监区
    static void Prison(float cx, float cz)
    {
        float half = 78f;
        Fence(cx - half, cz - half, cx + half, cz - half, 5f);
        Fence(cx + half, cz - half, cx + half, cz + half, 5f);
        // 前墙留大门（分两段）
        Fence(cx - half, cz + half, cx - 10f, cz + half, 5f);
        Fence(cx + 10f, cz + half, cx + half, cz + half, 5f);

        for (int i = 0; i < 3; i++)
            BarracksHouse(cx - 40f + i * 40f, cz - 30f, 0f, 26f, 12f, 2, 5.5f);

        BarracksHouse(cx - 20f, cz + 45f, 0f, 34f, 12f, 1, 6f);
        Tower(cx - half + 2f, cz - half + 2f, 5f, 9f);
        Tower(cx + half - 2f, cz - half + 2f, 5f, 9f);
        Tower(cx - half + 2f, cz + half - 2f, 5f, 9f);
        Tower(cx + half - 2f, cz + half - 2f, 5f, 9f);
        AddLoot(cx, cz);
    }

    // 军事基地：跑道 + 营房 + 机库 + 塔台 + 油罐 + 围栏
    static void MilitaryBase(float cx, float cz)
    {
        // 跑道
        Slab(cx, cz, 90f, 520f, 0.3f);
        // 滑行道
        Slab(cx - 130f, cz + 40f, 60f, 240f, 0.3f);

        for (int i = 0; i < 5; i++)
            BarracksHouse(cx - 210f, cz - 150f + i * 62f, 90f, 46f, 13f, 1, 4.5f);

        for (int i = 0; i < 2; i++)
            Hangar(cx + 190f, cz - 120f + i * 130f, 0f);

        Tower(cx + 130f, cz + 200f, 8f, 22f);
        Tank(cx + 260f, cz + 40f, 9f);
        Tank(cx + 260f, cz + 70f, 9f);

        Fence(cx - 340f, cz - 280f, cx + 340f, cz - 280f, 3.5f);
        Fence(cx - 340f, cz + 280f, cx - 60f, cz + 280f, 3.5f);
        Fence(cx + 60f, cz + 280f, cx + 340f, cz + 280f, 3.5f);
        Fence(cx - 340f, cz - 280f, cx - 340f, cz + 280f, 3.5f);
        Fence(cx + 340f, cz - 280f, cx + 340f, cz + 280f, 3.5f);

        AddLoot(cx, cz);
    }

    // 发电站：厂房 + 两座冷却塔 + 办公楼
    static void PowerPlant(float cx, float cz)
    {
        Warehouse(cx, cz, 0f, 46f, 22f);
        CoolingTower(cx - 52f, cz + 46f);
        CoolingTower(cx + 52f, cz + 46f);
        BarracksHouse(cx, cz - 40f, 0f, 30f, 14f, 2, 4.2f);
        Fence(cx - 90f, cz - 70f, cx + 90f, cz - 70f, 3f);
        Fence(cx - 90f, cz - 70f, cx - 90f, cz + 90f, 3f);
        Fence(cx + 90f, cz - 70f, cx + 90f, cz + 90f, 3f);
        AddLoot(cx, cz);
    }

    // 学校：主教学楼 + 体育馆 + 停车场
    static void SchoolSite(float cx, float cz)
    {
        BarracksHouse(cx, cz, 0f, 40f, 18f, 2, 4.4f);
        Warehouse(cx + 50f, cz - 6f, 0f, 30f, 18f);
        Slab(cx + 20f, cz - 42f, 46f, 26f, 0.25f);
        AddLoot(cx, cz);
    }

    // 码头：伸入海里的栈桥 + 仓库
    static void Pier(float cx, float cz)
    {
        Slab(cx, cz + 20f, 12f, 90f, 1.2f);
        Warehouse(cx + 18f, cz - 10f, 0f, 26f, 14f);
        ContainerStack(cx - 16f, cz - 4f, 90f);
        AddLoot(cx, cz);
    }

    // 采石场：坑边工棚 + 传送带 + 料堆
    static void QuarrySite(float cx, float cz)
    {
        Warehouse(cx - 40f, cz + 20f, 0f, 22f, 12f);
        Warehouse(cx - 40f, cz - 16f, 0f, 18f, 10f);
        // 传送带（斜坡箱体）
        for (int i = 0; i < 6; i++)
        {
            float t = i / 5f;
            Batch b = ChunkAt(cx - 10f + t * 40f, cz + 4f);
            b.Add(Metal, new Vector3(cx - 10f + t * 40f, Ground(cx, cz) + 2f + t * 10f, cz + 4f), new Vector3(3f, 0.6f, 12f), Quaternion.Euler(0f, 25f, 0f));
        }
        AddLoot(cx, cz);
    }

    // 地堡：混凝土入口 + 掩体
    static void Bunker(float cx, float cz)
    {
        Batch b = ChunkAt(cx, cz);
        float gy = Ground(cx, cz);
        b.Add(Wall, new Vector3(cx, gy + 1.6f, cz), new Vector3(16f, 3.2f, 12f), Quaternion.identity);
        b.Add(Metal, new Vector3(cx, gy + 3.4f, cz), new Vector3(18f, 0.6f, 14f), Quaternion.identity);
        b.Add(Wall, new Vector3(cx + 10f, gy + 1.2f, cz), new Vector3(8f, 2.4f, 4f), Quaternion.identity);
        // 沙袋掩体
        for (int i = 0; i < 8; i++)
        {
            float a = i / 8f * Mathf.PI * 2f;
            b.Add(Wall, new Vector3(cx + Mathf.Cos(a) * 18f, gy + 0.6f, cz + Mathf.Sin(a) * 18f), new Vector3(3.4f, 1.2f, 1.2f), Quaternion.Euler(0f, -a * Mathf.Rad2Deg, 0f));
        }
        AddLoot(cx, cz);
    }

    // 山顶铁塔
    static void RadioTower(float cx, float cz)
    {
        Batch b = ChunkAt(cx, cz);
        float gy = Ground(cx, cz);
        for (int i = 0; i < 8; i++)
        {
            float y = gy + i * 5f + 2.5f;
            float w = Mathf.Lerp(9f, 2.4f, i / 7f);
            b.Add(Metal, new Vector3(cx, y, cz), new Vector3(w, 0.5f, 0.5f), Quaternion.Euler(0f, i * 12f, 0f));
            b.Add(Metal, new Vector3(cx, y, cz), new Vector3(0.5f, 0.5f, w), Quaternion.Euler(0f, i * 12f, 0f));
        }
        b.Add(Wall, new Vector3(cx, gy + 0.4f, cz), new Vector3(14f, 0.8f, 14f), Quaternion.identity);
        b.Add(Metal, new Vector3(cx, gy + 41f, cz), new Vector3(3.2f, 1.4f, 3.2f), Quaternion.identity);
        AddLoot(cx, cz);
    }

    // 废墟：残墙
    static void RuinsSite(float cx, float cz)
    {
        Batch b = ChunkAt(cx, cz);
        float gy = Ground(cx, cz);
        for (int i = 0; i < 4; i++)
        {
            float ox = (i % 2) * 26f - 13f;
            float oz = (i / 2) * 22f - 11f;
            b.Add(Wall, new Vector3(cx + ox, gy + 1.6f, cz + oz - 5f), new Vector3(16f, 3.2f, 0.3f), Quaternion.identity);
            b.Add(Wall, new Vector3(cx + ox + 8f, gy + 1.1f, cz + oz + 3f), new Vector3(0.3f, 2.2f, 14f), Quaternion.identity);
            b.Add(Roof, new Vector3(cx + ox, gy + 0.35f, cz + oz + 3f), new Vector3(14f, 0.6f, 12f), Quaternion.identity);
        }
        AddLoot(cx, cz);
    }

    // ================================================================ 建筑单体
    public static void House(float x, float z, float yaw, int floors, float w, float d)
    {
        Batch b = ChunkAt(x, z);
        float gy = Ground(x, z);
        Vector3 o = new Vector3(x, gy, z);
        Quaternion rot = Quaternion.Euler(0f, yaw, 0f);
        float fh = 3.1f, t = 0.26f;
        if (floors < 1) floors = 1;

        b.Add(Wall, P(o, rot, new Vector3(0f, -0.35f, 0f)), new Vector3(w + 0.6f, 0.7f, d + 0.6f), rot);
        b.Add(Roof, P(o, rot, new Vector3(0f, 0.06f, 0f)), new Vector3(w, 0.12f, d), rot);

        for (int f = 0; f < floors; f++)
        {
            float fy = 0.1f + f * fh;
            float cy = fy + fh * 0.5f;

            if (f == 0)
            {
                float door = 1.8f;
                float side = (w - door) * 0.5f;
                b.Add(Wall, P(o, rot, new Vector3(-w * 0.5f + side * 0.5f, cy, -d * 0.5f)), new Vector3(side, fh, t), rot);
                b.Add(Wall, P(o, rot, new Vector3(w * 0.5f - side * 0.5f, cy, -d * 0.5f)), new Vector3(side, fh, t), rot);
                b.Add(Wall, P(o, rot, new Vector3(0f, fy + fh - 0.35f, -d * 0.5f)), new Vector3(door, 0.7f, t), rot);
            }
            else
            {
                b.Add(Wall, P(o, rot, new Vector3(0f, cy, -d * 0.5f)), new Vector3(w, fh, t), rot);
            }

            b.Add(Wall, P(o, rot, new Vector3(0f, cy, d * 0.5f)), new Vector3(w, fh, t), rot);
            b.Add(Wall, P(o, rot, new Vector3(w * 0.5f, cy, 0f)), new Vector3(t, fh, d), rot);
            b.Add(Wall, P(o, rot, new Vector3(-w * 0.5f, cy, 0f)), new Vector3(t, fh, d), rot);

            b.Add(Metal, P(o, rot, new Vector3(0f, fy + 1.85f, -d * 0.5f - 0.08f)), new Vector3(w * 0.62f, 1.1f, 0.06f), rot);
            b.Add(Metal, P(o, rot, new Vector3(0f, fy + 1.85f, d * 0.5f + 0.08f)), new Vector3(w * 0.62f, 1.1f, 0.06f), rot);

            if (f < floors - 1)
            {
                b.Add(Roof, P(o, rot, new Vector3(0f, fy + fh, 0f)), new Vector3(w, 0.16f, d), rot);
                for (int s = 0; s < 6; s++)
                {
                    float hstep = (s + 1) * 0.52f;
                    b.Add(Wood, P(o, rot, new Vector3(-w * 0.5f + 1.3f, fy + hstep * 0.5f, -d * 0.5f + 1.4f + s * 0.5f)), new Vector3(1.5f, hstep, 0.5f), rot);
                }
            }

            if (Loot != null)
                Loot.Add(P(o, rot, new Vector3(UnityEngine.Random.Range(-w * 0.3f, w * 0.3f), fy + 0.6f, UnityEngine.Random.Range(-d * 0.3f, d * 0.3f))));
        }

        float topY = 0.1f + floors * fh;
        b.Add(Roof, P(o, rot, new Vector3(0f, topY, 0f)), new Vector3(w + 0.5f, 0.28f, d + 0.5f), rot);
        b.Add(Roof, P(o, rot, new Vector3(0f, topY + 0.55f, d * 0.5f)), new Vector3(w + 0.6f, 0.9f, 0.28f), rot);
        b.Add(Roof, P(o, rot, new Vector3(0f, topY + 0.55f, -d * 0.5f)), new Vector3(w + 0.6f, 0.9f, 0.28f), rot);
        b.Add(Roof, P(o, rot, new Vector3(w * 0.5f, topY + 0.55f, 0f)), new Vector3(0.28f, 0.9f, d + 0.6f), rot);
        b.Add(Roof, P(o, rot, new Vector3(-w * 0.5f, topY + 0.55f, 0f)), new Vector3(0.28f, 0.9f, d + 0.6f), rot);
    }

    public static void Apartment(float x, float z, float yaw, float w, float d)
    {
        House(x, z, yaw, 4, w, d);
    }

    public static void BarracksHouse(float x, float z, float yaw, float w, float d, int floors, float floorH)
    {
        House(x, z, yaw, Mathf.Max(1, floors), w, d);
    }

    public static void Warehouse(float x, float z, float yaw, float w, float d)
    {
        Batch b = ChunkAt(x, z);
        float gy = Ground(x, z);
        Vector3 o = new Vector3(x, gy, z);
        Quaternion rot = Quaternion.Euler(0f, yaw, 0f);
        float hgt = 7f, t = 0.32f;

        b.Add(Wall, P(o, rot, new Vector3(0f, -0.3f, 0f)), new Vector3(w + 0.6f, 0.6f, d + 0.6f), rot);
        b.Add(Wall, P(o, rot, new Vector3(0f, 0.05f, 0f)), new Vector3(w, 0.1f, d), rot);

        float door = Mathf.Min(5.5f, w * 0.5f);
        float side = (w - door) * 0.5f;
        b.Add(Wall, P(o, rot, new Vector3(-w * 0.5f + side * 0.5f, hgt * 0.5f, -d * 0.5f)), new Vector3(side, hgt, t), rot);
        b.Add(Wall, P(o, rot, new Vector3(w * 0.5f - side * 0.5f, hgt * 0.5f, -d * 0.5f)), new Vector3(side, hgt, t), rot);
        b.Add(Wall, P(o, rot, new Vector3(0f, hgt - 0.6f, -d * 0.5f)), new Vector3(door, 1.2f, t), rot);
        b.Add(Wall, P(o, rot, new Vector3(0f, hgt * 0.5f, d * 0.5f)), new Vector3(w, hgt, t), rot);
        b.Add(Wall, P(o, rot, new Vector3(w * 0.5f, hgt * 0.5f, 0f)), new Vector3(t, hgt, d), rot);
        b.Add(Wall, P(o, rot, new Vector3(-w * 0.5f, hgt * 0.5f, 0f)), new Vector3(t, hgt, d), rot);

        b.Add(Metal, P(o, rot, new Vector3(0f, hgt + 0.2f, 0f)), new Vector3(w + 0.8f, 0.3f, d + 0.8f), rot);
        // 屋顶脊线
        b.Add(Metal, P(o, rot, new Vector3(0f, hgt + 0.7f, 0f)), new Vector3(w * 0.9f, 0.5f, 1.2f), rot);

        if (Loot != null)
        {
            Loot.Add(P(o, rot, new Vector3(-w * 0.25f, 0.8f, 0f)));
            Loot.Add(P(o, rot, new Vector3(w * 0.25f, 0.8f, d * 0.2f)));
        }
    }

    public static void Hangar(float x, float z, float yaw)
    {
        Batch b = ChunkAt(x, z);
        float gy = Ground(x, z);
        Vector3 o = new Vector3(x, gy, z);
        Quaternion rot = Quaternion.Euler(0f, yaw, 0f);
        float w = 42f, d = 34f, hgt = 12f;

        b.Add(Wall, P(o, rot, new Vector3(0f, 0.05f, 0f)), new Vector3(w, 0.1f, d), rot);
        b.Add(Wall, P(o, rot, new Vector3(0f, hgt * 0.5f, d * 0.5f)), new Vector3(w, hgt, 0.35f), rot);
        b.Add(Wall, P(o, rot, new Vector3(w * 0.5f, hgt * 0.5f, 0f)), new Vector3(0.35f, hgt, d), rot);
        b.Add(Wall, P(o, rot, new Vector3(-w * 0.5f, hgt * 0.5f, 0f)), new Vector3(0.35f, hgt, d), rot);
        // 前门巨大开口
        b.Add(Wall, P(o, rot, new Vector3(-w * 0.5f + 2f, hgt * 0.5f, -d * 0.5f)), new Vector3(4f, hgt, 0.35f), rot);
        b.Add(Wall, P(o, rot, new Vector3(w * 0.5f - 2f, hgt * 0.5f, -d * 0.5f)), new Vector3(4f, hgt, 0.35f), rot);
        b.Add(Metal, P(o, rot, new Vector3(0f, hgt, 0f)), new Vector3(w + 1f, 0.5f, d + 1f), rot);

        if (Loot != null) Loot.Add(P(o, rot, new Vector3(0f, 0.8f, d * 0.2f)));
    }

    public static void ContainerStack(float x, float z, float yaw)
    {
        Batch b = ChunkAt(x, z);
        float gy = Ground(x, z);
        Vector3 o = new Vector3(x, gy, z);
        Quaternion rot = Quaternion.Euler(0f, yaw, 0f);
        int layers = UnityEngine.Random.value < 0.5f ? 1 : 2;
        for (int i = 0; i < layers; i++)
        {
            b.Add(Metal, P(o, rot, new Vector3(0f, 1.3f + i * 2.7f, 0f)), new Vector3(6.1f, 2.6f, 2.6f), rot);
        }
    }

    public static void Crane(float x, float z, float yaw)
    {
        Batch b = ChunkAt(x, z);
        float gy = Ground(x, z);
        Vector3 o = new Vector3(x, gy, z);
        Quaternion rot = Quaternion.Euler(0f, yaw, 0f);

        b.Add(Metal, P(o, rot, new Vector3(-3f, 6f, -2f)), new Vector3(0.7f, 12f, 0.7f), rot);
        b.Add(Metal, P(o, rot, new Vector3(3f, 6f, -2f)), new Vector3(0.7f, 12f, 0.7f), rot);
        b.Add(Metal, P(o, rot, new Vector3(-3f, 6f, 2f)), new Vector3(0.7f, 12f, 0.7f), rot);
        b.Add(Metal, P(o, rot, new Vector3(3f, 6f, 2f)), new Vector3(0.7f, 12f, 0.7f), rot);
        b.Add(Metal, P(o, rot, new Vector3(0f, 12.3f, 0f)), new Vector3(9f, 0.8f, 6f), rot);
        b.Add(Metal, P(o, rot, new Vector3(0f, 13.3f, -5f)), new Vector3(0.8f, 0.8f, 16f), rot);
        b.Add(Metal, P(o, rot, new Vector3(0f, 10.5f, -11f)), new Vector3(0.2f, 5f, 0.2f), rot);
    }

    public static void Tower(float x, float z, float w, float h)
    {
        Batch b = ChunkAt(x, z);
        float gy = Ground(x, z);
        b.Add(Wall, new Vector3(x, gy + h * 0.5f, z), new Vector3(w, h, w), Quaternion.identity);
        b.Add(Metal, new Vector3(x, gy + h + 0.8f, z), new Vector3(w * 1.5f, 1.6f, w * 1.5f), Quaternion.identity);
    }

    public static void Tank(float x, float z, float r)
    {
        Batch b = ChunkAt(x, z);
        float gy = Ground(x, z);
        for (int i = 0; i < 5; i++)
        {
            float y = gy + 1f + i * 2.2f;
            float rr = r * (1f - i * 0.12f);
            b.Add(Metal, new Vector3(x, y, z), new Vector3(rr * 2f, 2.2f, rr * 2f), Quaternion.identity);
        }
        b.Add(Metal, new Vector3(x, gy + 12.4f, z), new Vector3(r * 0.9f, 1.2f, r * 0.9f), Quaternion.identity);
    }

    public static void CoolingTower(float x, float z)
    {
        Batch b = ChunkAt(x, z);
        float gy = Ground(x, z);
        for (int i = 0; i < 7; i++)
        {
            float y = gy + 2f + i * 3f;
            float r = Mathf.Lerp(16f, 10f, i / 6f);
            b.Add(Wall, new Vector3(x, y, z), new Vector3(r * 2f, 3.2f, r * 2f), Quaternion.identity);
        }
        b.Add(Metal, new Vector3(x, gy + 23f, z), new Vector3(16f, 1.5f, 16f), Quaternion.identity);
    }

    public static void Fence(float x0, float z0, float x1, float z1, float h)
    {
        float len = Vector2.Distance(new Vector2(x0, z0), new Vector2(x1, z1));
        if (len < 1f) return;
        float mx = (x0 + x1) * 0.5f, mz = (z0 + z1) * 0.5f;
        Batch b = ChunkAt(mx, mz);
        float gy = Ground(mx, mz);
        float yaw = Mathf.Atan2(x1 - x0, z1 - z0) * Mathf.Rad2Deg;
        b.Add(Wall, new Vector3(mx, gy + h * 0.5f, mz), new Vector3(0.5f, h, len), Quaternion.Euler(0f, yaw, 0f));
    }

    public static void Slab(float x, float z, float w, float d, float yOff)
    {
        Batch b = ChunkAt(x, z);
        float gy = Ground(x, z);
        b.Add(Metal, new Vector3(x, gy + yOff, z), new Vector3(w, 0.25f, d), Quaternion.identity);
    }

    static void AddLoot(float x, float z)
    {
        if (Loot == null) return;
        float gy = Ground(x, z);
        Loot.Add(new Vector3(x, gy + 0.5f, z));
    }
}
