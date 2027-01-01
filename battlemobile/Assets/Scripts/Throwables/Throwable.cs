using UnityEngine;

namespace BR
{
    /// <summary>投掷物实体：物理抛物线、引信、破片爆炸 / 烟雾扩散。</summary>
    public class Throwable : MonoBehaviour
    {
        public bool isFrag;
        public float fuse;
        public Damageable owner;
        bool _done;

        public static void Spawn(bool frag, Damageable owner, Vector3 pos, Vector3 velocity)
        {
            var go = new GameObject(frag ? "FragGrenade" : "SmokeGrenade");
            go.transform.position = pos;

            var model = WeaponModels.BuildGrenade(!frag, go.transform);
            model.transform.localScale = Vector3.one * 1.25f;

            var col = go.AddComponent<SphereCollider>();
            col.radius = 0.07f;
            var rb = go.AddComponent<Rigidbody>();
            rb.mass = 0.4f;
            rb.drag = 0.05f;
            rb.angularDrag = 0.4f;
            rb.collisionDetectionMode = CollisionDetectionMode.ContinuousDynamic;
            rb.velocity = velocity;

            var pm = new PhysicMaterial("GrenadeBounce")
            {
                bounciness = 0.35f,
                dynamicFriction = 0.6f,
                staticFriction = 0.6f,
                bounceCombine = PhysicMaterialCombine.Maximum
            };
            col.material = pm;

            var t = go.AddComponent<Throwable>();
            t.isFrag = frag;
            t.fuse = frag ? GameConfig.FragFuse : GameConfig.SmokeFuse;
            t.owner = owner;

            AudioManager.Play3D("throw", pos, 0.6f);
        }

        void Update()
        {
            if (_done) return;
            fuse -= Time.deltaTime;
            if (fuse > 0f) return;
            _done = true;

            Vector3 pos = transform.position;
            if (isFrag)
            {
                ThrowableSystem.Explode(pos, GameConfig.FragRadius, GameConfig.FragDamage, owner, "手雷");
                Destroy(gameObject);
            }
            else
            {
                BulletFx.SmokeCloud(pos, GameConfig.SmokeRadius, GameConfig.SmokeDuration);
                AudioManager.Play3D("smoke", pos, 0.9f);
                Destroy(gameObject, 0.5f);
            }
        }
    }

    public static class ThrowableSystem
    {
        public static void Throw(PlayerController player, bool frag, Vector3 aimDir)
        {
            Vector3 origin = player.transform.position + Vector3.up * 1.65f + aimDir * 0.55f;
            Vector3 velocity = aimDir * GameConfig.ThrowForce + Vector3.up * 3.2f;
            Throwable.Spawn(frag, player.dmg, origin, velocity);
            AudioManager.Play2D("throw_whoosh", 0.5f);
        }

        public static void Explode(Vector3 pos, float radius, float damage, Damageable owner, string weaponName)
        {
            BulletFx.Explosion(pos, radius);
            AudioManager.Play3D("explosion", pos, 1f);

            if (GameManager.Instance == null) return;

            // 震屏
            if (GameManager.Instance.Player != null && GameManager.Instance.Player.camRig != null)
            {
                float d = Vector3.Distance(pos, GameManager.Instance.Player.transform.position);
                if (d < radius * 3f)
                    GameManager.Instance.Player.camRig.AddShake(Mathf.Lerp(1.2f, 0.1f, d / (radius * 3f)));
            }

            var chars = GameManager.Instance.Characters;
            for (int i = chars.Count - 1; i >= 0; i--)
            {
                var ch = chars[i];
                if (ch == null || ch.IsDead) continue;
                Vector3 to = ch.transform.position + Vector3.up * 0.9f - pos;
                float dist = to.magnitude;
                if (dist > radius) continue;
                float mul = Mathf.Clamp01(1f - dist / radius);
                float dmg = damage * Mathf.Lerp(0.25f, 1f, mul);
                ch.TakeDamage(dmg, false, owner, ch.transform.position + Vector3.up, weaponName);
            }
        }
    }
}
