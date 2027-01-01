using UnityEngine;

namespace BR
{
    /// <summary>通用小工具：基元生成、阻尼插值、名字与随机数。</summary>
    public static class Util
    {
        /// <summary>生成一个带材质的基元物体。</summary>
        public static GameObject Prim(PrimitiveType type, Transform parent, string name,
            Vector3 localPos, Vector3 localScale, Material mat, bool collider = true, bool castShadows = true)
        {
            var go = GameObject.CreatePrimitive(type);
            go.name = name;
            if (parent != null) go.transform.SetParent(parent, false);
            go.transform.localPosition = localPos;
            go.transform.localScale = localScale;
            if (!collider)
            {
                var col = go.GetComponent<Collider>();
                if (col != null) Object.Destroy(col);
            }
            var mr = go.GetComponent<MeshRenderer>();
            if (mr != null)
            {
                mr.sharedMaterial = mat;
                mr.shadowCastingMode = castShadows
                    ? UnityEngine.Rendering.ShadowCastingMode.On
                    : UnityEngine.Rendering.ShadowCastingMode.Off;
                mr.receiveShadows = true;
            }
            return go;
        }

        public static T GetOrAdd<T>(GameObject go) where T : Component
        {
            var c = go.GetComponent<T>();
            return c != null ? c : go.AddComponent<T>();
        }

        public static float Damp(float current, float target, float lambda, float dt)
        {
            return Mathf.Lerp(current, target, 1f - Mathf.Exp(-lambda * dt));
        }

        public static Vector3 Damp(Vector3 current, Vector3 target, float lambda, float dt)
        {
            return Vector3.Lerp(current, target, 1f - Mathf.Exp(-lambda * dt));
        }

        public static Quaternion Damp(Quaternion current, Quaternion target, float lambda, float dt)
        {
            return Quaternion.Slerp(current, target, 1f - Mathf.Exp(-lambda * dt));
        }

        public static Vector3 Flat(Vector3 v)
        {
            return new Vector3(v.x, 0f, v.z);
        }

        public static Vector3 OnGround(Vector3 p, float offset = 0f)
        {
            return new Vector3(p.x, MapLayout.Height(p.x, p.z) + offset, p.z);
        }

        public static Vector3 ClampToMap(Vector3 p, float margin = 12f)
        {
            float lim = GameConfig.HalfMap - margin;
            return new Vector3(Mathf.Clamp(p.x, -lim, lim), p.y, Mathf.Clamp(p.z, -lim, lim));
        }

        public static float AngleY(Vector3 dir)
        {
            return Mathf.Atan2(dir.x, dir.z) * Mathf.Rad2Deg;
        }

        public static Vector3 RandomDirXZ(System.Random rng)
        {
            float a = (float)rng.NextDouble() * Mathf.PI * 2f;
            return new Vector3(Mathf.Sin(a), 0f, Mathf.Cos(a));
        }

        public static Vector3 RandomPointInCircle(System.Random rng, Vector3 center, float radius)
        {
            float a = (float)rng.NextDouble() * Mathf.PI * 2f;
            float r = Mathf.Sqrt((float)rng.NextDouble()) * radius;
            return new Vector3(center.x + Mathf.Sin(a) * r, center.y, center.z + Mathf.Cos(a) * r);
        }

        static readonly string[] NamePrefix =
        {
            "Shadow", "Ghost", "Wolf", "Eagle", "Snake", "Tiger", "Falcon", "Viper", "Raven", "Storm",
            "Blaze", "Frost", "Knight", "Hunter", "Ranger", "Toxic", "Lucky", "Silent", "Mad", "Iron",
            "Red", "Blue", "Dark", "Wild", "Lone", "Crazy", "Swift", "Bold", "Sneaky", "Royal"
        };

        static readonly string[] NameSuffix =
        {
            "Fox", "Bear", "Lion", "Hawk", "Dragon", "Shark", "Panda", "Owl", "Cobra", "Puma",
            "Jack", "Leo", "Max", "Kai", "Zed", "Ace", "Boss", "King", "Pro", "One"
        };

        public static string RandomPlayerName(System.Random rng)
        {
            if (rng.NextDouble() < 0.35)
                return NamePrefix[rng.Next(NamePrefix.Length)] + "_" + rng.Next(10, 999);
            return NamePrefix[rng.Next(NamePrefix.Length)] + NameSuffix[rng.Next(NameSuffix.Length)];
        }

        public static Color Vary(Color c, float amount, System.Random rng)
        {
            float d = ((float)rng.NextDouble() * 2f - 1f) * amount;
            return new Color(
                Mathf.Clamp01(c.r + d),
                Mathf.Clamp01(c.g + d),
                Mathf.Clamp01(c.b + d),
                c.a);
        }
    }
}
