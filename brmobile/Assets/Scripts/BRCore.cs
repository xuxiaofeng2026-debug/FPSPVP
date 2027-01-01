using System.Collections.Generic;
using UnityEngine;

namespace BR
{
    /// <summary>全局常量与调参表</summary>
    public static class K
    {
        public const float World = 900f;          // 地形边长
        public const float IslandR = 400f;        // 岛屿半径
        public const float WaterY = 0f;
        public const int   GridN = 160;           // 地形网格分辨率

        public const int   PlaneY = 230;          // 运输机巡航高度
        public const float PlaneSpeed = 62f;
        public const float FreefallMax = 58f;     // 自由落体最大下降速度
        public const float ChuteFall = 8.5f;      // 开伞下降速度
        public const float ChuteMove = 11f;       // 开伞水平速度
        public const float ChuteAutoAgl = 110f;   // 自动开伞高度

        public const float EyeH = 1.62f;
        public const float CharH = 1.75f;

        public const int   Bots = 99;             // 除玩家外的参赛人数（共 100 人）
        public const int   BotThink = 5;          // AI 分帧更新步长

        public const int   Total = Bots + 1;
    }

    /// <summary>调色板</summary>
    public static class C
    {
        public static readonly Color Sand    = Hex(0xD3BF8B);
        public static readonly Color Grass   = Hex(0x5C8A45);
        public static readonly Color Grass2  = Hex(0x456B39);
        public static readonly Color Rock    = Hex(0x8B8A84);
        public static readonly Color Snow    = Hex(0xE8EEF2);
        public static readonly Color Dirt    = Hex(0x8A6F4E);
        public static readonly Color Water   = Hex(0x2E6C8E);
        public static readonly Color Zone    = Hex(0x3FA9F5);
        public static readonly Color Danger  = Hex(0xE5484D);
        public static readonly Color Gold    = Hex(0xF2B01E);
        public static readonly Color Ink     = Hex(0x0E1216);
        public static readonly Color Paper   = Hex(0xF2F5F7);
        public static readonly Color Smoke   = Hex(0xB9BFC2);

        public static Color Hex(int rgb, float a = 1f)
        {
            return new Color(((rgb >> 16) & 255) / 255f, ((rgb >> 8) & 255) / 255f, (rgb & 255) / 255f, a);
        }
        public static Color A(Color c, float a) { c.a = a; return c; }
    }

    /// <summary>数学工具</summary>
    public static class M
    {
        public static float Clamp(float v, float a, float b) { return v < a ? a : (v > b ? b : v); }
        public static float Clamp01(float v) { return v < 0 ? 0 : (v > 1 ? 1 : v); }
        public static float Lerp(float a, float b, float t) { return a + (b - a) * Clamp01(t); }
        public static float LerpUnclamped(float a, float b, float t) { return a + (b - a) * t; }
        public static float Smooth(float a, float b, float v)
        {
            float t = Clamp01((v - a) / (b - a));
            return t * t * (3f - 2f * t);
        }
        /// <summary>帧率无关的指数平滑</summary>
        public static float Damp(float cur, float target, float speed, float dt)
        {
            return Mathf.Lerp(cur, target, 1f - Mathf.Exp(-speed * dt));
        }
        public static Vector3 Damp(Vector3 cur, Vector3 target, float speed, float dt)
        {
            return Vector3.Lerp(cur, target, 1f - Mathf.Exp(-speed * dt));
        }
        public static float AngleLerp(float a, float b, float t)
        {
            float d = Mathf.DeltaAngle(a * Mathf.Rad2Deg, b * Mathf.Rad2Deg) * Mathf.Deg2Rad;
            return a + d * Clamp01(t);
        }
        public static float AngleDamp(float cur, float target, float speed, float dt)
        {
            float d = Mathf.DeltaAngle(cur * Mathf.Rad2Deg, target * Mathf.Rad2Deg) * Mathf.Deg2Rad;
            return cur + d * (1f - Mathf.Exp(-speed * dt));
        }
        public static float Fbm(float x, float z, int oct)
        {
            float sum = 0f, amp = 0.5f, f = 1f, norm = 0f;
            for (int i = 0; i < oct; i++)
            {
                sum += Mathf.PerlinNoise(x * f + 13.7f * i, z * f + 71.3f * i) * amp;
                norm += amp; amp *= 0.5f; f *= 2.03f;
            }
            return sum / norm;
        }
        public static float Dist2D(Vector3 a, Vector3 b)
        {
            float dx = a.x - b.x, dz = a.z - b.z;
            return Mathf.Sqrt(dx * dx + dz * dz);
        }
        public static Vector3 Flat(Vector3 v) { return new Vector3(v.x, 0f, v.z); }
        public static Vector3 OnGround(Vector3 v) { v.y = Terrain.Ground(v.x, v.z); return v; }
        public static Vector3 Dir(float yaw, float pitch)
        {
            // yaw: 绕 Y 轴，0 朝 +Z；pitch: 正值向上
            float cp = Mathf.Cos(pitch);
            return new Vector3(Mathf.Sin(yaw) * cp, Mathf.Sin(pitch), Mathf.Cos(yaw) * cp);
        }
        public static float YawOf(Vector3 dir) { return Mathf.Atan2(dir.x, dir.z); }
        public static float PitchOf(Vector3 dir)
        {
            float l = Mathf.Sqrt(dir.x * dir.x + dir.z * dir.z);
            return Mathf.Atan2(dir.y, Mathf.Max(l, 0.0001f));
        }
    }

    /// <summary>确定性随机</summary>
    public static class Rng
    {
        static uint s = 0x9E3779B9u;
        public static void Seed(uint seed) { s = seed == 0 ? 1u : seed; }
        public static float Value()
        {
            s ^= s << 13; s ^= s >> 17; s ^= s << 5;
            return (s & 0xFFFFFF) / 16777216f;
        }
        public static float Range(float a, float b) { return a + (b - a) * Value(); }
        public static int Range(int a, int b) { return a + (int)(Value() * (b - a)); }
        public static bool Chance(float p) { return Value() < p; }
        public static Vector2 Circle(float r)
        {
            float a = Value() * Mathf.PI * 2f, d = Mathf.Sqrt(Value()) * r;
            return new Vector2(Mathf.Cos(a) * d, Mathf.Sin(a) * d);
        }
        public static T Pick<T>(IList<T> list) { return list[Range(0, list.Count)]; }
    }

    /// <summary>世界坐标地面查询（地形高度 + 水面 + 建筑整平）</summary>
    public static class Terrain
    {
        public struct FlatDisc { public float x, z, r, h; }
        public static readonly List<FlatDisc> Flats = new List<FlatDisc>();

        public static void ResetFlats() { Flats.Clear(); }
        public static void AddFlat(float x, float z, float r, float h)
        {
            Flats.Add(new FlatDisc { x = x, z = z, r = r, h = h });
        }

        /// <summary>纯地形高度（可低于水面）</summary>
        public static float Height(float x, float z)
        {
            float r = Mathf.Sqrt(x * x + z * z);
            float n = M.Fbm(x * 0.0030f + 40f, z * 0.0030f + 40f, 4);       // 0..1
            float n2 = M.Fbm(x * 0.011f + 5f, z * 0.011f + 5f, 2);
            float h = (n - 0.40f) * 150f + (n2 - 0.5f) * 12f;
            h += Mathf.Exp(-(r * r) / (2f * 150f * 150f)) * 10f;            // 中央主峰

            // 岛屿边缘下沉入海
            float mask = 1f - M.Smooth(K.IslandR - 150f, K.IslandR - 10f, r);
            h = h * mask - (1f - mask) * 16f;

            // 建筑群整平
            for (int i = 0; i < Flats.Count; i++)
            {
                FlatDisc f = Flats[i];
                float dx = x - f.x, dz = z - f.z;
                float d = Mathf.Sqrt(dx * dx + dz * dz);
                if (d > f.r) continue;
                float w = 1f - M.Smooth(f.r * 0.55f, f.r, d);
                h = h * (1f - w) + f.h * w;
            }
            return h;
        }

        public static float Ground(float x, float z)
        {
            float h = Height(x, z);
            return h < K.WaterY ? K.WaterY : h;
        }

        public static Vector3 Normal(float x, float z)
        {
            float e = 1.5f;
            float hx = Height(x + e, z) - Height(x - e, z);
            float hz = Height(x, z + e) - Height(x, z - e);
            return new Vector3(-hx, 2f * e, -hz).normalized;
        }

        public static Vector3 Snap(Vector3 p)
        {
            p.y = Ground(p.x, p.z);
            return p;
        }

        /// <summary>判断某点是否在水里</summary>
        public static bool InWater(Vector3 p)
        {
            return Height(p.x, p.z) < K.WaterY - 0.15f;
        }
    }
}
