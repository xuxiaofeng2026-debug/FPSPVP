using System.Collections.Generic;
using UnityEngine;

// 建筑与道具生成器：可进入的楼房、仓库、碉堡，以及集装箱、车辆、树木、围墙等掩体
public class Pal
{
    public Material wall, wall2, floorM, trim, metal, wood, glass, roof, roof2;

    public static Pal Make(Color[] c)
    {
        var p = new Pal();
        p.wall = Tex.M(Tex.Kind.Plaster, c[0] * 1.12f, 0.34f, 0.14f, 0f);
        p.wall2 = Tex.M(Tex.Kind.Brick, c[1] * 1.15f, 0.55f, 0.12f, 0f);
        p.floorM = Tex.M(Tex.Kind.Concrete, c[2] * 1.2f, 0.28f, 0.1f, 0f);
        p.trim = Tex.M(Tex.Kind.Concrete, c[3] * 1.25f, 0.5f, 0.16f, 0f);
        p.metal = Tex.M(Tex.Kind.Metal, c[4] * 1.2f, 0.35f, 0.42f, 0.7f);
        p.wood = Tex.M(Tex.Kind.Wood, c[5] * 1.15f, 0.55f, 0.12f, 0f);
        p.glass = Tex.M(Tex.Kind.Glass, new Color(0.30f, 0.42f, 0.48f), 0.7f, 0.88f, 0.15f);
        p.roof = Tex.M(Tex.Kind.Tile, c[3] * 1.05f, 0.9f, 0.24f, 0f);
        p.roof2 = Tex.M(Tex.Kind.Tile, new Color(0.52f, 0.50f, 0.52f), 0.9f, 0.2f, 0.15f);
        return p;
    }
}

public static class Bld
{
    const float Thk = 0.34f;

    static void Box(Transform t, float lx, float ly, float lz, float sx, float sy, float sz, Material m, string n)
    {
        if (sx <= 0.02f || sy <= 0.02f || sz <= 0.02f) return;
        Kit.Cube(t, t.TransformPoint(new Vector3(lx, ly, lz)), new Vector3(sx, sy, sz), m, n, true);
    }

    static void FlatQuad(Transform t, float lx, float ly, float lz, float sx, float sz, Material m, string n)
    {
        var go = GameObject.CreatePrimitive(PrimitiveType.Quad);
        go.name = n;
        go.transform.SetParent(t, false);
        go.transform.rotation = Quaternion.Euler(90f, 0f, 0f) * t.rotation;
        go.transform.position = t.TransformPoint(new Vector3(lx, ly, lz));
        go.transform.localScale = new Vector3(sx, sz, 1f);
        var col = go.GetComponent<Collider>(); if (col != null) Object.Destroy(col);
        var mr = go.GetComponent<Renderer>(); if (mr != null) mr.sharedMaterial = m;
    }

    // ---------- 墙体（可开门窗） ----------
    // axis: 0 沿 X 延伸，1 沿 Z 延伸；openings: (起点, 终点, 洞底, 洞顶)，沿墙长方向坐标
    static void WallRun(Transform t, Vector3 c, float len, float hgt, float thk, int axis, List<Vector4> ops, Material m, string n)
    {
        float half = len * 0.5f;
        float cursor = -half;
        int k = 0;
        if (ops != null) ops.Sort((a, b) => a.x.CompareTo(b.x));

        if (ops != null)
        {
            for (int i = 0; i < ops.Count; i++)
            {
                var o = ops[i];
                if (o.x > cursor + 0.02f)
                {
                    Segment(t, c, cursor, o.x, 0f, hgt, thk, axis, m, n + "_s" + k); k++;
                }
                if (o.z > 0.02f) Segment(t, c, o.x, o.y, 0f, o.z, thk, axis, m, n + "_b" + k);
                if (o.w < hgt - 0.02f) Segment(t, c, o.x, o.y, o.w, hgt, thk, axis, m, n + "_t" + k);
                cursor = Mathf.Max(cursor, o.y);
            }
        }
        if (cursor < half - 0.02f) Segment(t, c, cursor, half, 0f, hgt, thk, axis, m, n + "_e");
    }

    static void Segment(Transform t, Vector3 c, float a, float b, float y0, float y1, float thk, int axis, Material m, string n)
    {
        float l = b - a;
        if (l <= 0.02f || y1 - y0 <= 0.02f) return;
        float mid = (a + b) * 0.5f;
        float cy = c.y + (y0 + y1) * 0.5f;
        float hy = y1 - y0;
        if (axis == 0)
            Box(t, c.x + mid, cy, c.z, l, hy, thk, m, n);
        else
            Box(t, c.x, cy, c.z + mid, thk, hy, l, m, n);
    }

    // ---------- 楼板（可留楼梯洞） ----------
    static void Slab(Transform t, float y, float w, float d, float hx0, float hx1, float hz0, float hz1, Material m, string n)
    {
        float th = 0.26f;
        float yc = y - th * 0.5f;
        if (hx0 >= hx1 - 0.05f || hz0 >= hz1 - 0.05f)
        {
            Box(t, 0f, yc, 0f, w, th, d, m, n);
            return;
        }
        float leftW = hx0 + w * 0.5f;
        float rightW = w * 0.5f - hx1;
        Box(t, (-w * 0.5f + hx0) * 0.5f, yc, 0f, leftW, th, d, m, n + "_l");
        Box(t, (w * 0.5f + hx1) * 0.5f, yc, 0f, rightW, th, d, m, n + "_r");
        float holeW = hx1 - hx0;
        Box(t, (hx0 + hx1) * 0.5f, yc, (-d * 0.5f + hz0) * 0.5f, holeW, th, hz0 + d * 0.5f, m, n + "_f");
        Box(t, (hx0 + hx1) * 0.5f, yc, (d * 0.5f + hz1) * 0.5f, holeW, th, d * 0.5f - hz1, m, n + "_b");
    }

    // 沿墙均匀排布的窗洞
    static List<Vector4> WinBays(float len, int bays, float ww, float sill, float head)
    {
        var ops = new List<Vector4>();
        for (int i = 0; i < bays; i++)
        {
            float center = -len * 0.5f + len * (i + 0.5f) / bays;
            ops.Add(new Vector4(center - ww * 0.5f, center + ww * 0.5f, sill, head));
        }
        return ops;
    }

    static void Stairs(Transform t, float y0, float y1, float x, float z0, int dir, float width, Material m)
    {
        float h = y1 - y0;
        int n = Mathf.Max(4, Mathf.CeilToInt(h / 0.29f));
        float rise = h / n;
        float run = 0.31f;
        for (int k = 0; k < n; k++)
        {
            float zz = z0 + dir * (k + 0.5f) * run;
            float hh = (k + 1) * rise;
            Box(t, x, y0 + hh * 0.5f, zz, width, hh, run + 0.02f, m, "stair" + k);
        }
    }

    // ---------- 可进入楼房 ----------
    public static Transform House(Transform parent, Vector3 pos, float w, float d, int floors, float fh, Pal p, int seed)
    {
        var t = new GameObject("House").transform;
        t.SetParent(parent, false);
        t.position = pos;

        float thk = Thk;
        Box(t, 0f, 0.06f, 0f, w + 0.5f, 0.32f, d + 0.5f, p.floorM, "base");

        float stairX = -w * 0.5f + 1.3f;
        float stairZ0 = -d * 0.5f + 0.9f;
        int steps = Mathf.Max(4, Mathf.CeilToInt(fh / 0.29f));
        float stairRun = steps * 0.31f;
        float holeX1 = stairX + 1.1f;
        float holeZ1 = stairZ0 + stairRun + 0.4f;

        for (int f = 0; f < floors; f++)
        {
            float y0 = 0.22f + f * fh;
            Material wm = (f % 2 == 0) ? p.wall : p.wall2;

            // 窗洞按墙长自动排布
            int baysF = Mathf.Clamp(Mathf.RoundToInt(w / 6.5f), 2, 7);
            int baysS = Mathf.Clamp(Mathf.RoundToInt(d / 6.5f), 2, 6);

            // 前墙 +z：一层中间开门
            var opsF = WinBays(w, baysF, 1.7f, 1.05f, 2.2f);
            if (f == 0)
            {
                opsF.RemoveAll(o => o.x < 1.35f && o.y > -1.35f);
                opsF.Add(new Vector4(-1.2f, 1.2f, 0f, 2.35f));
            }
            WallRun(t, new Vector3(0f, y0, d * 0.5f - thk * 0.5f), w, fh, thk, 0, opsF, wm, "w_f" + f);
            Glaze(t, opsF, y0, d * 0.5f - thk * 0.5f, 0, p, f == 0, seed + f * 31, w, d);

            // 后墙 -z
            var opsB = WinBays(w, baysF, 1.7f, 1.05f, 2.2f);
            WallRun(t, new Vector3(0f, y0, -d * 0.5f + thk * 0.5f), w, fh, thk, 0, opsB, wm, "w_b" + f);
            Glaze(t, opsB, y0, -d * 0.5f + thk * 0.5f, 0, p, false, seed + f * 31 + 7, w, d);

            // 左墙 -x
            var opsL = WinBays(d, baysS, 1.7f, 1.05f, 2.2f);
            WallRun(t, new Vector3(-w * 0.5f + thk * 0.5f, y0, 0f), d, fh, thk, 1, opsL, wm, "w_l" + f);
            Glaze(t, opsL, y0, -w * 0.5f + thk * 0.5f, 1, p, false, seed + f * 31 + 13, w, d);

            // 右墙 +x
            var opsR = WinBays(d, baysS, 1.7f, 1.05f, 2.2f);
            WallRun(t, new Vector3(w * 0.5f - thk * 0.5f, y0, 0f), d, fh, thk, 1, opsR, wm, "w_r" + f);
            Glaze(t, opsR, y0, w * 0.5f - thk * 0.5f, 1, p, false, seed + f * 31 + 19, w, d);

            // 楼层地面（顶层是屋顶）
            float nextY = y0 + fh;
            bool top = (f == floors - 1);
            // 顶层留一个通往天台的楼梯口
            Slab(t, nextY, w, d, stairX - 0.7f, holeX1, -d * 0.5f, holeZ1, p.floorM, (top ? "roof" : "slab") + f);
            Stairs(t, y0, nextY, stairX, stairZ0, 1, 1.1f, p.floorM);

            if (top)
            {
                bool gable = (Mathf.Abs(seed) % 5) < 3;
                if (gable)
                {
                    GableRoof(t, w, d, nextY, p, seed);
                }
                else
                {
                    // 平顶 + 女儿墙
                    WallRun(t, new Vector3(0f, nextY, d * 0.5f - 0.2f), w, 0.95f, 0.3f, 0, null, p.trim, "par_f");
                    WallRun(t, new Vector3(0f, nextY, -d * 0.5f + 0.2f), w, 0.95f, 0.3f, 0, null, p.trim, "par_b");
                    WallRun(t, new Vector3(-w * 0.5f + 0.2f, nextY, 0f), d, 0.95f, 0.3f, 1, null, p.trim, "par_l");
                    WallRun(t, new Vector3(w * 0.5f - 0.2f, nextY, 0f), d, 0.95f, 0.3f, 1, null, p.trim, "par_r");
                }
            }
        }

        // 室内陈设
        var rnd = new System.Random(seed);
        int props = 3 + rnd.Next(3);
        for (int i = 0; i < props; i++)
        {
            float px = Mathf.Lerp(-w * 0.5f + 1.2f, w * 0.5f - 1.2f, (float)rnd.NextDouble());
            float pz = Mathf.Lerp(-d * 0.5f + 1.4f, d * 0.2f, (float)rnd.NextDouble());
            if (px > stairX - 1.4f && px < holeX1 + 0.6f && pz < holeZ1) continue;
            int kind = rnd.Next(6);
            if (kind == 0) Box(t, px, 0.75f, pz, 1.0f, 1.1f, 0.85f, p.wood, "table");
            else if (kind == 1) Box(t, px, 0.6f, pz, 1.2f, 0.9f, 1.2f, p.wood, "crate");
            else if (kind == 2)
            {
                Box(t, px, 1.0f, pz, 1.6f, 1.9f, 0.7f, p.wall2, "shelf");
                Box(t, px, 2.0f, pz, 1.7f, 0.12f, 0.8f, p.trim, "shelfTop");
            }
            else if (kind == 3)
            {
                // 床
                Box(t, px, 0.28f, pz, 2.0f, 0.55f, 0.95f, p.wood, "bedFrame");
                Box(t, px, 0.62f, pz, 1.9f, 0.18f, 0.88f, Tex.M(Tex.Kind.Cloth, new Color(0.72f, 0.70f, 0.62f)), "mattress");
                Box(t, px, 0.80f, pz + 0.55f, 0.7f, 0.16f, 0.4f, Tex.M(Tex.Kind.Cloth, Color.white), "pillow");
            }
            else if (kind == 4)
            {
                // 衣柜
                Box(t, px, 1.05f, pz, 1.1f, 2.1f, 0.6f, p.wood, "wardrobe");
                Box(t, px + 0.28f, 1.05f, pz + 0.31f, 0.05f, 0.9f, 0.04f, p.metal, "handle");
            }
            else
            {
                // 桌 + 椅
                Box(t, px, 0.74f, pz, 1.2f, 0.10f, 0.8f, p.wood, "deskTop");
                Box(t, px - 0.5f, 0.36f, pz - 0.34f, 0.08f, 0.72f, 0.08f, p.wood, "leg");
                Box(t, px + 0.5f, 0.36f, pz + 0.34f, 0.08f, 0.72f, 0.08f, p.wood, "leg");
                Box(t, px + 1.0f, 0.45f, pz, 0.5f, 0.06f, 0.5f, p.wood, "chair");
            }
        }

        t.gameObject.isStatic = true;
        return t;
    }


    // 窗玻璃、窗台、门扇
    static void Glaze(Transform t, List<Vector4> ops, float y0, float wallCoord, int axis, Pal p, bool groundDoor, int seed, float w, float d)
    {
        if (ops == null) return;
        var rnd = new System.Random(seed);
        for (int i = 0; i < ops.Count; i++)
        {
            var o = ops[i];
            float width = o.y - o.x;
            float sill = o.z;
            float head = o.w;
            float cx = (o.x + o.y) * 0.5f;
            float cy = y0 + (sill + head) * 0.5f;
            float hgt = head - sill;

            // 门洞：装门扇
            if (sill < 0.05f && width < 3.0f)
            {
                if (!groundDoor || width < 1.5f) continue;
                float ang = 24f + (float)rnd.NextDouble() * 10f;
                Quaternion rot = Quaternion.Euler(0f, ang, 0f);
                Vector3 hinge = axis == 0
                    ? new Vector3(cx - width * 0.5f, y0 + 1.15f, wallCoord)
                    : new Vector3(wallCoord, y0 + 1.15f, cx - width * 0.5f);
                Vector3 off = rot * new Vector3(width * 0.47f, 0f, 0f);
                var panel = Kit.Cube(t, t.TransformPoint(hinge + off), new Vector3(width * 0.94f, 2.25f, 0.06f), p.wood, "door", true);
                panel.transform.localRotation = axis == 0 ? rot : rot * Quaternion.Euler(0f, 90f, 0f);
                Box(t, cx + (axis == 0 ? 0f : (wallCoord > 0 ? 0.12f : -0.12f)), y0 + 2.32f, axis == 0 ? wallCoord : cx, axis == 0 ? width + 0.3f : 0.22f, 0.12f, axis == 0 ? 0.22f : width + 0.3f, p.trim, "lintel");
                continue;
            }

            if (width < 0.5f || hgt < 0.4f) continue;

            // 窗台 + 过梁
            if (axis == 0)
            {
                Box(t, cx, y0 + sill - 0.04f, wallCoord, width + 0.28f, 0.09f, 0.28f, p.trim, "sill");
                Box(t, cx, y0 + head + 0.06f, wallCoord, width + 0.34f, 0.12f, 0.3f, p.trim, "lintel");
                if (rnd.NextDouble() < 0.78)
                    Box(t, cx, cy, wallCoord, width - 0.05f, hgt - 0.05f, 0.035f, p.glass, "glass");
            }
            else
            {
                Box(t, wallCoord, y0 + sill - 0.04f, cx, 0.28f, 0.09f, width + 0.28f, p.trim, "sill");
                Box(t, wallCoord, y0 + head + 0.06f, cx, 0.3f, 0.12f, width + 0.34f, p.trim, "lintel");
                if (rnd.NextDouble() < 0.78)
                    Box(t, wallCoord, cy, cx, 0.035f, hgt - 0.05f, width - 0.05f, p.glass, "glass");
            }
        }
    }

    // 坡屋顶：两片斜板 + 山墙补块（不用自定义网格，稳且便宜）
    static void GableRoof(Transform t, float w, float d, float topY, Pal p, int seed)
    {
        bool alongX = w >= d;
        float span = alongX ? d : w;        // 跨度
        float ridge = alongX ? w : d;       // 屋脊长度
        float rise = Mathf.Clamp(span * 0.30f, 1.2f, 3.4f);
        float angle = Mathf.Atan2(rise, span * 0.5f) * Mathf.Rad2Deg;
        float slopeLen = Mathf.Sqrt(rise * rise + span * span * 0.25f) + 0.5f;
        Material rm = (Mathf.Abs(seed) % 3 == 0) ? p.roof2 : p.roof;

        Vector3 eaveOff = alongX ? new Vector3(0f, 0f, span * 0.25f) : new Vector3(span * 0.25f, 0f, 0f);
        Vector3 ridgePos = new Vector3(0f, topY + rise * 0.5f, 0f);

        for (int k = -1; k <= 1; k += 2)
        {
            var go = Kit.Cube(t, t.TransformPoint(ridgePos + eaveOff * k),
                alongX ? new Vector3(ridge + 0.9f, 0.26f, slopeLen) : new Vector3(slopeLen, 0.26f, ridge + 0.9f),
                rm, "roofSlope", true);
            go.transform.localRotation = alongX ? Quaternion.Euler(angle * k, 0f, 0f) : Quaternion.Euler(0f, 0f, -angle * k);
        }

        // 山墙三角（用几层递减的方块近似）
        int layers = 4;
        for (int i = 0; i < layers; i++)
        {
            float f0 = (float)i / layers;
            float f1 = (float)(i + 1) / layers;
            float hgt = rise / layers;
            float wid = span * (1f - f0 * 0.85f);
            float y = topY + (f0 + 0.5f) * hgt;
            if (alongX)
            {
                Box(t, -ridge * 0.5f + 0.12f, y, 0f, 0.24f, hgt + 0.02f, wid, p.wall, "gableL");
                Box(t, ridge * 0.5f - 0.12f, y, 0f, 0.24f, hgt + 0.02f, wid, p.wall, "gableR");
            }
            else
            {
                Box(t, 0f, y, -ridge * 0.5f + 0.12f, wid, hgt + 0.02f, 0.24f, p.wall, "gableL");
                Box(t, 0f, y, ridge * 0.5f - 0.12f, wid, hgt + 0.02f, 0.24f, p.wall, "gableR");
            }
        }
    }

    // 路灯
    public static void Lamp(Transform parent, Vector3 pos, float yaw)
    {
        var t = new GameObject("Lamp").transform;
        t.SetParent(parent, false);
        t.position = pos;
        t.rotation = Quaternion.Euler(0f, yaw, 0f);
        var metal = Tex.M(Tex.Kind.Metal, new Color(0.30f, 0.31f, 0.32f));
        var lampM = Tex.M(Tex.Kind.Glass, new Color(0.95f, 0.92f, 0.78f));
        var pole = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
        pole.name = "pole";
        pole.transform.SetParent(t, false);
        pole.transform.localPosition = new Vector3(0f, 3.2f, 0f);
        pole.transform.localScale = new Vector3(0.16f, 3.2f, 0.16f);
        var pc = pole.GetComponent<Collider>(); if (pc != null) Object.Destroy(pc);
        var pr = pole.GetComponent<Renderer>(); if (pr != null) pr.sharedMaterial = metal;
        Box(t, 0.55f, 6.4f, 0f, 1.3f, 0.12f, 0.12f, metal, "arm");
        Box(t, 1.1f, 6.25f, 0f, 0.55f, 0.22f, 0.4f, lampM, "head");
        t.gameObject.isStatic = true;
    }
    // ---------- 仓库 / 厂房：单层挑高 ----------
    public static Transform Warehouse(Transform parent, Vector3 pos, float w, float d, float h, Pal p, int seed, bool openFront)
    {
        var t = new GameObject("Warehouse").transform;
        t.SetParent(parent, false);
        t.position = pos;

        Box(t, 0f, 0.06f, 0f, w + 0.6f, 0.34f, d + 0.6f, p.floorM, "base");

        var ops = new List<Vector4>();
        if (openFront) ops.Add(new Vector4(-3.2f, 3.2f, 0f, Mathf.Min(5.2f, h - 1.2f)));
        WallRun(t, new Vector3(0f, 0.2f, d * 0.5f - Thk * 0.5f), w, h, Thk, 0, ops, p.wall, "w_f");

        ops = new List<Vector4>();
        ops.Add(new Vector4(-2.2f, -0.4f, 1.6f, 2.9f));
        ops.Add(new Vector4(0.6f, 2.4f, 1.6f, 2.9f));
        WallRun(t, new Vector3(0f, 0.2f, -d * 0.5f + Thk * 0.5f), w, h, Thk, 0, ops, p.wall, "w_b");

        ops = new List<Vector4>();
        ops.Add(new Vector4(-d * 0.18f - 0.8f, -d * 0.18f + 0.8f, 2.0f, 3.2f));
        WallRun(t, new Vector3(-w * 0.5f + Thk * 0.5f, 0.2f, 0f), d, h, Thk, 1, ops, p.wall2, "w_l");

        ops = new List<Vector4>();
        ops.Add(new Vector4(d * 0.15f - 0.8f, d * 0.15f + 0.8f, 2.0f, 3.2f));
        WallRun(t, new Vector3(w * 0.5f - Thk * 0.5f, 0.2f, 0f), d, h, Thk, 1, ops, p.wall2, "w_r");

        Slab(t, 0.2f + h, w, d, 1f, 0f, 1f, 0f, p.trim, "roof");

        // 内部：货架与箱子
        var rnd = new System.Random(seed);
        int rows = Mathf.Max(2, Mathf.RoundToInt(w / 8f));
        for (int i = 0; i < rows; i++)
        {
            float px = Mathf.Lerp(-w * 0.5f + 3f, w * 0.5f - 3f, rows == 1 ? 0.5f : i / (float)(rows - 1));
            Box(t, px, 1.6f, -d * 0.1f, 2.6f, 2.2f, 1.1f, p.metal, "rack");
            Box(t, px, 2.8f, -d * 0.1f, 2.7f, 0.12f, 1.2f, p.wood, "rackTop");
            if (rnd.Next(2) == 0)
                Box(t, px, 0.7f, d * 0.28f, 1.4f, 1.1f, 1.4f, p.wood, "crate");
        }
        t.gameObject.isStatic = true;
        return t;
    }

    // ---------- 碉堡：低矮带射击孔 ----------
    public static Transform Bunker(Transform parent, Vector3 pos, float w, float d, Pal p)
    {
        var t = new GameObject("Bunker").transform;
        t.SetParent(parent, false);
        t.position = pos;

        float h = 3.2f;
        Box(t, 0f, 0.06f, 0f, w + 0.5f, 0.3f, d + 0.5f, p.floorM, "base");

        var ops = new List<Vector4>();
        ops.Add(new Vector4(-1.2f, 1.2f, 0f, 2.2f));
        WallRun(t, new Vector3(0f, 0.2f, d * 0.5f - Thk * 0.5f), w, h, Thk, 0, ops, p.wall, "w_f");

        ops = new List<Vector4>();
        ops.Add(new Vector4(-w * 0.25f - 0.6f, -w * 0.25f + 0.6f, 1.35f, 1.95f));
        ops.Add(new Vector4(w * 0.25f - 0.6f, w * 0.25f + 0.6f, 1.35f, 1.95f));
        WallRun(t, new Vector3(0f, 0.2f, -d * 0.5f + Thk * 0.5f), w, h, Thk, 0, ops, p.wall, "w_b");

        ops = new List<Vector4>();
        ops.Add(new Vector4(-0.8f, 0.8f, 1.35f, 1.95f));
        WallRun(t, new Vector3(-w * 0.5f + Thk * 0.5f, 0.2f, 0f), d, h, Thk, 1, ops, p.wall2, "w_l");

        ops = new List<Vector4>();
        ops.Add(new Vector4(-0.8f, 0.8f, 1.35f, 1.95f));
        WallRun(t, new Vector3(w * 0.5f - Thk * 0.5f, 0.2f, 0f), d, h, Thk, 1, ops, p.wall2, "w_r");

        Slab(t, 0.2f + h, w, d, 1f, 0f, 1f, 0f, p.trim, "roofTop");
        // 屋顶沙袋
        Box(t, 0f, h + 0.55f, -d * 0.5f + 0.9f, w * 0.7f, 0.7f, 0.9f, p.wood, "sandTop");
        t.gameObject.isStatic = true;
        return t;
    }

    // ---------- 道具 ----------
    public static void Container(Transform parent, Vector3 pos, float yaw, Color c, bool stack)
    {
        var t = new GameObject("Container").transform;
        t.SetParent(parent, false);
        t.position = pos;
        t.rotation = Quaternion.Euler(0f, yaw, 0f);
        var m = Tex.M(Tex.Kind.Container, c * 1.15f, 0.16f, 0.3f, 0.55f);
        Box(t, 0f, 1.35f, 0f, 12f, 2.7f, 2.6f, m, "cont");
        Box(t, 0f, 2.72f, 0f, 12.1f, 0.14f, 2.7f, Tex.M(Tex.Kind.Rust, c * 0.9f, 0.4f, 0.2f, 0.4f), "contTop");
        if (stack) Box(t, 0f, 4.1f, 0f, 11.8f, 2.7f, 2.5f, Tex.M(Tex.Kind.Container, c * 1.02f, 0.16f, 0.3f, 0.55f), "cont2");
        t.gameObject.isStatic = true;
    }

    public static void Car(Transform parent, Vector3 pos, float yaw, Color c)
    {
        var t = new GameObject("Car").transform;
        t.SetParent(parent, false);
        t.position = pos;
        t.rotation = Quaternion.Euler(0f, yaw, 0f);
        var body = Tex.M(Tex.Kind.Metal, c, 0.55f, 0.6f, 0.55f);
        var dark = Tex.M(Tex.Kind.Metal, new Color(0.10f, 0.10f, 0.11f), 0.8f, 0.3f, 0.2f);
        Box(t, 0f, 0.72f, 0f, 4.4f, 0.85f, 1.9f, body, "body");
        Box(t, -0.15f, 1.45f, 0f, 2.1f, 0.7f, 1.7f, body, "cabin");
        Box(t, 0f, 1.85f, 0f, 1.9f, 0.12f, 1.6f, Tex.M(Tex.Kind.Glass, new Color(0.28f, 0.38f, 0.44f), 0.7f, 0.9f, 0.1f), "glass");
        for (int i = 0; i < 4; i++)
        {
            float sx = (i < 2) ? 1.45f : -1.45f;
            float sz = (i % 2 == 0) ? 0.92f : -0.92f;
            var w = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            w.name = "wheel";
            w.transform.SetParent(t, false);
            w.transform.rotation = Quaternion.Euler(0f, 0f, 90f) * t.rotation;
            w.transform.position = t.TransformPoint(new Vector3(sx, 0.42f, sz));
            w.transform.localScale = new Vector3(0.86f, 0.16f, 0.86f);
            var wc = w.GetComponent<Collider>(); if (wc != null) Object.Destroy(wc);
            var wr = w.GetComponent<Renderer>(); if (wr != null) wr.sharedMaterial = dark;
        }
        t.gameObject.isStatic = true;
    }

    public static void Tree(Transform parent, Vector3 pos, float scale, Color leaf, bool conifer)
    {
        var t = new GameObject("Tree").transform;
        t.SetParent(parent, false);
        t.position = pos;
        var trunkM = Tex.M(Tex.Kind.Bark, new Color(0.62f, 0.55f, 0.46f), 1.1f, 0.12f, 0f);
        var leafM = Tex.M(Tex.Kind.Grass, leaf * 1.15f, 0.22f, 0.06f, 0f);

        var trunk = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
        trunk.transform.SetParent(t, false);
        trunk.transform.position = pos + Vector3.up * (2.1f * scale);
        trunk.transform.localScale = new Vector3(0.5f * scale, 2.1f * scale, 0.5f * scale);
        var tc = trunk.GetComponent<Collider>(); if (tc != null) Object.Destroy(tc);
        var tr = trunk.GetComponent<Renderer>(); if (tr != null) tr.sharedMaterial = trunkM;

        if (conifer)
        {
            for (int i = 0; i < 3; i++)
            {
                var cone = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
                cone.name = "canopy";
                cone.transform.SetParent(t, false);
                float s = (1.9f - i * 0.45f) * scale;
                cone.transform.position = pos + Vector3.up * ((3.4f + i * 1.5f) * scale);
                cone.transform.localScale = new Vector3(s, 0.95f * scale, s);
                var cc = cone.GetComponent<Collider>();
                if (cc != null) Object.Destroy(cc);
                var cr = cone.GetComponent<Renderer>(); if (cr != null) cr.sharedMaterial = leafM;
            }
        }
        else
        {
            var ball = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            ball.name = "canopy";
            ball.transform.SetParent(t, false);
            ball.transform.position = pos + Vector3.up * (4.3f * scale);
            ball.transform.localScale = new Vector3(3.6f, 2.9f, 3.6f) * scale;
            var bc = ball.GetComponent<Collider>(); if (bc != null) Object.Destroy(bc);
            var br = ball.GetComponent<Renderer>(); if (br != null) br.sharedMaterial = leafM;
        }
        t.gameObject.isStatic = true;
    }

    public static void Rock(Transform parent, Vector3 pos, float s, Color c)
    {
        var go = GameObject.CreatePrimitive(PrimitiveType.Sphere);
        go.name = "rock";
        go.transform.SetParent(parent, false);
        go.transform.position = pos + Vector3.up * (s * 0.32f);
        go.transform.rotation = Quaternion.Euler(Random.Range(0f, 40f), Random.Range(0f, 360f), Random.Range(0f, 40f));
        go.transform.localScale = new Vector3(s, s * 0.62f, s * 0.9f);
        var mr = go.GetComponent<Renderer>(); if (mr != null) mr.sharedMaterial = Tex.M(Tex.Kind.Rock, c * 1.2f, 0.16f, 0.12f, 0f);
        go.isStatic = true;
    }

    public static void Crate(Transform parent, Vector3 pos, float s, Color c, float yaw)
    {
        var t = new GameObject("Crate").transform;
        t.SetParent(parent, false);
        t.position = pos;
        t.rotation = Quaternion.Euler(0f, yaw, 0f);
        Box(t, 0f, s * 0.5f, 0f, s, s, s, Kit.SolidC(c), "crate");
        t.gameObject.isStatic = true;
    }

    public static void Sandbag(Transform parent, Vector3 pos, float len, float yaw, Color c)
    {
        var t = new GameObject("Sandbag").transform;
        t.SetParent(parent, false);
        t.position = pos;
        t.rotation = Quaternion.Euler(0f, yaw, 0f);
        Box(t, 0f, 0.35f, 0f, len, 0.7f, 0.85f, Kit.SolidC(c), "sand");
        Box(t, 0f, 0.95f, 0f, len * 0.96f, 0.55f, 0.8f, Kit.SolidC(c * 0.94f), "sand2");
        t.gameObject.isStatic = true;
    }

    public static void Fence(Transform parent, Vector3 a, Vector3 b, float h, Color c)
    {
        var t = new GameObject("Fence").transform;
        t.SetParent(parent, false);
        Vector3 d = b - a;
        float len = new Vector3(d.x, 0f, d.z).magnitude;
        if (len < 0.5f) return;
        Vector3 mid = (a + b) * 0.5f;
        t.position = new Vector3(mid.x, Mathf.Min(a.y, b.y), mid.z);
        t.rotation = Quaternion.LookRotation(new Vector3(d.x, 0f, d.z).normalized, Vector3.up);
        var m = Kit.SolidC(c);
        Box(t, 0f, h * 0.5f, 0f, 0.14f, h, len, m, "fence");
        int posts = Mathf.Max(2, Mathf.RoundToInt(len / 4f));
        for (int i = 0; i <= posts; i++)
        {
            float z = Mathf.Lerp(-len * 0.5f, len * 0.5f, i / (float)posts);
            Box(t, 0f, h * 0.55f, z, 0.3f, h * 1.1f, 0.3f, m, "post");
        }
        t.gameObject.isStatic = true;
    }

    public static void Tank(Transform parent, Vector3 pos, float r, float h, Color c)
    {
        var go = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
        go.name = "tank";
        go.transform.SetParent(parent, false);
        go.transform.position = pos + Vector3.up * (h * 0.5f);
        go.transform.localScale = new Vector3(r * 2f, h * 0.5f, r * 2f);
        var col = go.GetComponent<Collider>(); if (col != null) Object.Destroy(col);
        var mr = go.GetComponent<Renderer>(); if (mr != null) mr.sharedMaterial = Tex.M(Tex.Kind.Metal, c * 1.1f, 0.3f, 0.45f, 0.6f);
        go.isStatic = true;
    }

    public static void Tower(Transform parent, Vector3 pos, float h, Color c, Color accent)
    {
        var t = new GameObject("Tower").transform;
        t.SetParent(parent, false);
        t.position = pos;
        Box(t, 0f, h * 0.5f, 0f, 2.4f, h, 2.4f, Kit.SolidC(c), "shaft");
        Box(t, 0f, h + 1.2f, 0f, 7f, 2.4f, 7f, Kit.SolidC(accent), "deck");
        Box(t, 0f, h + 3.4f, 0f, 3.2f, 2f, 3.2f, Kit.SolidC(c), "cabin");
        t.gameObject.isStatic = true;
    }
}
