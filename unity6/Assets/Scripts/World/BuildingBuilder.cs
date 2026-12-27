using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// 可进入建筑生成：分段墙体留出门窗真空隙、楼板留楼梯洞、实心楼梯、平屋顶。
/// 所有墙体合并成一个网格，移动端 draw call 很低。
/// </summary>
public static class BuildingBuilder
{
    const float WallT = 0.25f;
    const float FloorH = 3.2f;

    public static GameObject BuildHouse(Vector3 groundPos, float yaw, int floors,
        float w, float d, Material mat, Transform parent, List<Vector3> lootOut)
    {
        var parts = new List<CombineInstance>();
        Quaternion rot = Quaternion.Euler(0f, yaw, 0f);

        // 地基
        Box(parts, new Vector3(0f, -0.4f, 0f), new Vector3(w + 0.8f, 0.9f, d + 0.8f), Quaternion.identity);
        Box(parts, new Vector3(0f, 0.03f, 0f), new Vector3(w, 0.12f, d), Quaternion.identity);

        for (int f = 0; f < floors; f++)
        {
            float y0 = f * FloorH + 0.1f;
            float y1 = y0 + FloorH;

            // 前墙（-Z）：一层留门，二层留窗
            var front = new List<Rect>();
            if (f == 0) front.Add(new Rect(w * 0.5f - 0.85f, 0f, 1.7f, 2.25f));
            else front.Add(new Rect(w * 0.25f, 1.1f, 1.5f, 1.25f));
            Wall(parts, new Vector3(-w * 0.5f, 0f, -d * 0.5f), new Vector3(w * 0.5f, 0f, -d * 0.5f), y0, y1, front);

            // 后墙（+Z）：两扇窗
            Wall(parts, new Vector3(w * 0.5f, 0f, d * 0.5f), new Vector3(-w * 0.5f, 0f, d * 0.5f), y0, y1,
                new List<Rect> { new Rect(w * 0.20f, 1.15f, 1.5f, 1.2f), new Rect(w * 0.62f, 1.15f, 1.5f, 1.2f) });

            // 左右墙各一窗
            Wall(parts, new Vector3(w * 0.5f, 0f, -d * 0.5f), new Vector3(w * 0.5f, 0f, d * 0.5f), y0, y1,
                new List<Rect> { new Rect(d * 0.35f, 1.15f, 1.5f, 1.2f) });
            Wall(parts, new Vector3(-w * 0.5f, 0f, d * 0.5f), new Vector3(-w * 0.5f, 0f, -d * 0.5f), y0, y1,
                new List<Rect> { new Rect(d * 0.35f, 1.15f, 1.5f, 1.2f) });

            // 上层楼板（留楼梯洞）
            if (f < floors - 1)
            {
                float holeX0 = -w * 0.5f + 0.1f;
                float holeX1 = holeX0 + 2.2f;
                float holeZ0 = -d * 0.5f + 0.1f;
                float holeZ1 = holeZ0 + 3.0f;
                // 洞右侧楼板
                Box(parts, new Vector3((holeX1 + w * 0.5f) * 0.5f, y1, 0f),
                    new Vector3(w * 0.5f - holeX1, 0.16f, d), Quaternion.identity);
                // 洞前方楼板（-Z 侧剩余部分这里留空作为过道）
                Box(parts, new Vector3((holeX0 + holeX1) * 0.5f, y1, (holeZ1 + d * 0.5f) * 0.5f),
                    new Vector3(2.2f, 0.16f, d * 0.5f - holeZ1), Quaternion.identity);
                // 洞后方楼板
                Box(parts, new Vector3((holeX0 + holeX1) * 0.5f, y1, (holeZ0 - d * 0.5f) * 0.5f),
                    new Vector3(2.2f, 0.16f, d * 0.5f + holeZ0), Quaternion.identity);
                // 楼梯（实心台阶）
                Stairs(parts, new Vector3(holeX0 + 1.1f, y0, holeZ0 + 0.2f), FloorH);
            }

            // 战利品点
            lootOut.Add(World(groundPos, rot, new Vector3(Random.Range(-w * 0.32f, w * 0.32f), y0 + 0.3f, Random.Range(-d * 0.32f, d * 0.32f))));
        }

        float top = floors * FloorH + 0.1f;
        Box(parts, new Vector3(0f, top, 0f), new Vector3(w + 0.6f, 0.3f, d + 0.6f), Quaternion.identity);
        // 屋顶女儿墙
        Box(parts, new Vector3(0f, top + 0.55f, d * 0.5f + 0.2f), new Vector3(w + 0.4f, 0.9f, 0.3f), Quaternion.identity);
        Box(parts, new Vector3(0f, top + 0.55f, -d * 0.5f - 0.2f), new Vector3(w + 0.4f, 0.9f, 0.3f), Quaternion.identity);
        Box(parts, new Vector3(w * 0.5f + 0.2f, top + 0.55f, 0f), new Vector3(0.3f, 0.9f, d + 0.4f), Quaternion.identity);
        Box(parts, new Vector3(-w * 0.5f - 0.2f, top + 0.55f, 0f), new Vector3(0.3f, 0.9f, d + 0.4f), Quaternion.identity);

        // 建筑坐标 → 世界坐标
        Matrix4x4 m = Matrix4x4.TRS(groundPos, rot, Vector3.one);
        for (int i = 0; i < parts.Count; i++)
        {
            CombineInstance ci = parts[i];
            ci.transform = m * ci.transform;
            parts[i] = ci;
        }

        GameObject go = new GameObject("House");
        go.transform.SetParent(parent, false);
        go.transform.position = Vector3.zero; // 网格顶点已是世界坐标
        var mf = go.AddComponent<MeshFilter>();
        mf.sharedMesh = MeshUtils.Merge(parts, "house");
        var mr = go.AddComponent<MeshRenderer>();
        mr.sharedMaterial = mat;
        var mc = go.AddComponent<MeshCollider>();
        mc.sharedMesh = mf.sharedMesh;
        mc.convex = false;
        return go;
    }

    static Vector3 World(Vector3 origin, Quaternion rot, Vector3 local)
    {
        return origin + rot * local;
    }

    static void Box(List<CombineInstance> parts, Vector3 center, Vector3 size, Quaternion rot)
    {
        parts.Add(MeshUtils.Box(center, size, rot));
    }

    static void Wall(List<CombineInstance> parts, Vector3 a, Vector3 b, float y0, float y1, List<Rect> holes)
    {
        Vector3 delta = b - a;
        float len = delta.magnitude;
        if (len < 0.01f) return;
        Vector3 dir = delta / len;
        float h = y1 - y0;

        holes.Sort((p, q) => p.x.CompareTo(q.x));
        float cursor = 0f;
        foreach (var o in holes)
        {
            float ox = Mathf.Clamp(o.x, 0f, len);
            float ow = Mathf.Clamp(o.width, 0f, len - ox);
            float oy = Mathf.Clamp(o.y, 0f, h);
            float oh = Mathf.Clamp(o.height, 0f, h - oy);

            if (ox - cursor > 0.02f) Strip(parts, a, dir, cursor, ox, y0, y1);
            if (oy > 0.02f) Strip(parts, a, dir, ox, ox + ow, y0, y0 + oy);
            if (oy + oh < h - 0.02f) Strip(parts, a, dir, ox, ox + ow, y0 + oy + oh, y1);
            cursor = ox + ow;
        }
        if (len - cursor > 0.02f) Strip(parts, a, dir, cursor, len, y0, y1);
    }

    static void Strip(List<CombineInstance> parts, Vector3 a, Vector3 dir, float u0, float u1, float v0, float v1)
    {
        if (u1 - u0 < 0.02f || v1 - v0 < 0.02f) return;
        Vector3 center = a + dir * ((u0 + u1) * 0.5f) + Vector3.up * ((v0 + v1) * 0.5f);
        Quaternion rot = Quaternion.LookRotation(dir, Vector3.up);
        parts.Add(MeshUtils.Box(center, new Vector3(WallT, v1 - v0, u1 - u0), rot));
    }

    static void Stairs(List<CombineInstance> parts, Vector3 start, float height)
    {
        int steps = 8;
        float stepH = height / steps;
        float stepD = 0.36f;
        for (int i = 0; i < steps; i++)
        {
            float top = stepH * (i + 1);
            Vector3 c = start + new Vector3(0f, top * 0.5f, stepD * i + stepD * 0.5f);
            parts.Add(MeshUtils.Box(c, new Vector3(1.3f, top, stepD), Quaternion.identity));
        }
    }
}
