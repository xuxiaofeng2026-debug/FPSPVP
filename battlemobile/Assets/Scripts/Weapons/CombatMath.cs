using UnityEngine;

namespace BR
{
    /// <summary>弹道数学：射线-球/胶囊求交，以及对角色做解析命中判定（头/身体）。</summary>
    public static class CombatMath
    {
        public static bool RaySphere(Vector3 origin, Vector3 dir, Vector3 center, float radius, out float t)
        {
            Vector3 m = origin - center;
            float b = Vector3.Dot(m, dir);
            float c = Vector3.Dot(m, m) - radius * radius;
            if (c > 0f && b > 0f) { t = 0f; return false; }
            float disc = b * b - c;
            if (disc < 0f) { t = 0f; return false; }
            t = -b - Mathf.Sqrt(disc);
            if (t < 0f) t = 0f;
            return true;
        }

        /// <summary>
        /// 对所有存活角色做解析命中测试。返回最近命中的角色。
        /// 用球链逼近胶囊，避免依赖物理碰撞体与 Layer，移动端零 GC。
        /// </summary>
        public static bool RaycastCharacters(Ray ray, float maxDist, Damageable shooter,
            out Damageable target, out bool head, out float dist, out Vector3 point)
        {
            target = null;
            head = false;
            dist = maxDist;
            point = ray.origin + ray.direction * maxDist;

            var gm = GameManager.Instance;
            if (gm == null) return false;

            var list = gm.Characters;
            for (int i = 0; i < list.Count; i++)
            {
                var ch = list[i];
                if (ch == null || ch == shooter || ch.IsDead) continue;

                var rig = ch.Rig;
                if (rig == null) continue;

                // 头部球
                float tHead;
                if (RaySphere(ray.origin, ray.direction, rig.HeadCenter, 0.155f, out tHead)
                    && tHead > 0f && tHead < dist && tHead <= maxDist)
                {
                    dist = tHead;
                    target = ch;
                    head = true;
                    point = ray.origin + ray.direction * tHead;
                }

                // 躯干球链
                float scale = ch.HeightScale;
                rig.BodyCapsule(scale, out Vector3 a, out Vector3 b, out float r);
                const int samples = 5;
                for (int s = 0; s < samples; s++)
                {
                    Vector3 c = Vector3.Lerp(a, b, s / (float)(samples - 1));
                    float t;
                    if (RaySphere(ray.origin, ray.direction, c, r, out t)
                        && t > 0f && t < dist && t <= maxDist)
                    {
                        dist = t;
                        target = ch;
                        head = false;
                        point = ray.origin + ray.direction * t;
                    }
                }
            }
            return target != null;
        }

        /// <summary>世界射线检测（过滤掉角色自身与触发器）。</summary>
        public static bool RaycastWorld(Vector3 origin, Vector3 dir, float maxDist, Damageable shooter, out RaycastHit hit)
        {
            hit = default(RaycastHit);
            var hits = Physics.RaycastAll(origin, dir, maxDist, ~0, QueryTriggerInteraction.Ignore);
            float best = maxDist;
            bool found = false;
            for (int i = 0; i < hits.Length; i++)
            {
                var h = hits[i];
                if (h.distance >= best) continue;
                if (shooter != null)
                {
                    var d = h.collider.GetComponentInParent<Damageable>();
                    if (d != null) continue;                 // 角色交给解析命中
                    if (h.collider is CharacterController) continue;
                }
                else if (h.collider is CharacterController) continue;

                best = h.distance;
                hit = h;
                found = true;
            }
            return found;
        }
    }
}
