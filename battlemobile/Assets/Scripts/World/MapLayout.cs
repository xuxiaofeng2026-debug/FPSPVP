using System.Collections.Generic;
using UnityEngine;

namespace BR
{
    public class Compound
    {
        public string name;
        public Vector2 center;
        public float radius;
        public float height;
        public int houses;
    }

    /// <summary>
    /// 地图布局与高度场（解析函数，地形网格、角色落地、AI 寻路共用同一份高度，
    /// 避免射线查询，移动端开销极低）。
    /// </summary>
    public static class MapLayout
    {
        public static int Seed = 20260101;
        public static readonly List<Compound> Compounds = new List<Compound>();

        static readonly string[] CompoundNames =
        {
            "P城", "学校", "机场", "农场", "伐木场", "采石场", "港口", "废墟", "军事基地"
        };

        public static void Build(int seed)
        {
            Seed = seed;
            Compounds.Clear();
            var rng = new System.Random(seed);

            // 3x3 网格 + 抖动，保证建筑群分散又不过于规则
            float step = 310f;
            int idx = 0;
            for (int gx = -1; gx <= 1; gx++)
            {
                for (int gz = -1; gz <= 1; gz++)
                {
                    float jx = ((float)rng.NextDouble() * 2f - 1f) * 55f;
                    float jz = ((float)rng.NextDouble() * 2f - 1f) * 55f;
                    var c = new Compound
                    {
                        name = CompoundNames[idx % CompoundNames.Length],
                        center = new Vector2(gx * step + jx, gz * step + jz),
                        radius = 38f + (float)rng.NextDouble() * 20f,
                        houses = 3 + rng.Next(4)
                    };
                    c.height = Mathf.Max(RawHeight(c.center.x, c.center.y), 7.5f);
                    Compounds.Add(c);
                    idx++;
                }
            }
        }

        public static float RawHeight(float x, float z)
        {
            float h = 2.5f;
            h += Mathf.PerlinNoise(x * 0.0032f + 11.3f, z * 0.0032f + 7.7f) * 27f;
            h += Mathf.PerlinNoise(x * 0.0105f + 53.1f, z * 0.0105f + 29.4f) * 9f;
            h += Mathf.PerlinNoise(x * 0.031f + 5.9f, z * 0.031f + 71.2f) * 2.2f;

            // 边缘山脉：形成天然地图边界
            float edge = Mathf.Max(Mathf.Abs(x), Mathf.Abs(z)) / GameConfig.HalfMap;
            if (edge > 0.78f)
            {
                float t = Mathf.InverseLerp(0.78f, 1.0f, edge);
                h += t * t * 85f;
            }
            return h;
        }

        public static float Height(float x, float z)
        {
            float h = RawHeight(x, z);
            for (int i = 0; i < Compounds.Count; i++)
            {
                var c = Compounds[i];
                float dx = x - c.center.x;
                float dz = z - c.center.y;
                float d = Mathf.Sqrt(dx * dx + dz * dz);
                float outer = c.radius + 34f;
                if (d < outer)
                {
                    float t = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(outer, c.radius * 0.55f, d));
                    h = Mathf.Lerp(h, c.height, t);
                }
            }
            return h;
        }

        public static Vector3 Ground(float x, float z, float offset = 0f)
        {
            return new Vector3(x, Height(x, z) + offset, z);
        }

        public static Compound NearestCompound(float x, float z)
        {
            Compound best = null;
            float bestD = float.MaxValue;
            for (int i = 0; i < Compounds.Count; i++)
            {
                var c = Compounds[i];
                float d = (c.center.x - x) * (c.center.x - x) + (c.center.y - z) * (c.center.y - z);
                if (d < bestD) { bestD = d; best = c; }
            }
            return best;
        }

        public static bool InCompound(float x, float z, float margin = 0f)
        {
            for (int i = 0; i < Compounds.Count; i++)
            {
                var c = Compounds[i];
                float dx = x - c.center.x;
                float dz = z - c.center.y;
                float r = c.radius + margin;
                if (dx * dx + dz * dz < r * r) return true;
            }
            return false;
        }

        /// <summary>在可站立的陆地上随机取一点（避开水域与建筑群内部）。</summary>
        public static Vector3 RandomLandPoint(System.Random rng, float minH = 9f, float maxH = 46f, bool avoidCompounds = true)
        {
            for (int i = 0; i < 200; i++)
            {
                float x = ((float)rng.NextDouble() * 2f - 1f) * (GameConfig.HalfMap - 60f);
                float z = ((float)rng.NextDouble() * 2f - 1f) * (GameConfig.HalfMap - 60f);
                if (avoidCompounds && InCompound(x, z, 10f)) continue;
                float h = Height(x, z);
                if (h < minH || h > maxH) continue;
                return new Vector3(x, h, z);
            }
            return new Vector3(0f, Height(0f, 0f), 0f);
        }
    }
}
