using System;
using UnityEngine;

namespace BR
{
    /// <summary>
    /// 枪械射击逻辑：射速、单发/全自动、弹丸、散布成长与回复、后坐力、
    /// 换弹（从背包扣弹）、距离衰减、爆头倍率、命中判定与特效。
    /// </summary>
    public class WeaponSystem : MonoBehaviour
    {
        public WeaponDef def;
        public int ammoInMag;
        public bool reloading;
        public float reloadTimer;
        public float spread;              // 当前散布（度）
        public Inventory ownerInventory;  // null = 无限备弹（AI）

        public float nextFireTime;
        float _lastShotTime = -10f;

        public event Action OnAmmoChanged;

        public void Setup(WeaponDef d, int magAmmo)
        {
            def = d;
            ammoInMag = magAmmo;
            reloading = false;
            reloadTimer = 0f;
            nextFireTime = 0f;
            spread = d != null ? d.spreadHip : 0f;
            OnAmmoChanged?.Invoke();
        }

        public int ReserveAmmo
        {
            get
            {
                if (ownerInventory == null) return 999;
                return ownerInventory.GetAmmo(def.caliber);
            }
        }

        public float CurrentSpread(bool ads)
        {
            return spread;
        }

        public void Tick(float dt, bool ads, bool crouching, float planarSpeed)
        {
            if (def == null) return;

            float baseSpread = Mathf.Lerp(def.spreadHip, def.spreadAds, ads ? 1f : 0f);
            float moveK = Mathf.Clamp01(planarSpeed / GameConfig.RunSpeed);
            float moveMul = 1f + moveK * (ads ? 0.9f : def.moveSpreadMul);
            float target = baseSpread * moveMul * (crouching ? 0.85f : 1f);
            spread = Mathf.MoveTowards(spread, target, def.spreadRecover * dt);

            if (reloading)
            {
                reloadTimer -= dt;
                if (reloadTimer <= 0f) FinishReload();
            }
        }

        public bool CanReload()
        {
            if (def == null || reloading) return false;
            if (ammoInMag >= def.magSize) return false;
            return ReserveAmmo > 0;
        }

        public bool StartReload(WeaponAnimator anim)
        {
            if (!CanReload()) return false;
            reloading = true;
            reloadTimer = def.reloadTime;
            if (anim != null) anim.PlayReload(def.reloadTime);
            AudioManager.Play3D("reload", transform.position, 0.7f);
            OnAmmoChanged?.Invoke();
            return true;
        }

        public void CancelReload()
        {
            reloading = false;
            reloadTimer = 0f;
        }

        void FinishReload()
        {
            reloading = false;
            int need = def.magSize - ammoInMag;
            int take;
            if (ownerInventory != null) take = ownerInventory.TakeAmmo(def.caliber, need);
            else take = need;
            ammoInMag += Mathf.Max(0, take);
            AudioManager.Play3D("reload_done", transform.position, 0.6f);
            OnAmmoChanged?.Invoke();
        }

        /// <summary>
        /// 尝试开火。triggerHeld=按住，triggerDown=本帧刚按下（半自动需要）。
        /// </summary>
        public bool TryFire(bool triggerHeld, bool triggerDown, bool ads, bool crouching, float planarSpeed,
            Vector3 aimOrigin, Vector3 aimDir, Damageable owner, WeaponAnimator anim, CameraRig cam,
            Transform muzzle, bool isPlayer)
        {
            if (def == null) return false;
            if (reloading) return false;
            if (Time.time < nextFireTime) return false;

            if (def.mode == FireMode.Single)
            {
                if (!triggerDown) return false;
            }
            else if (!triggerHeld && !triggerDown) return false;

            if (ammoInMag <= 0)
            {
                if (triggerDown)
                {
                    if (!StartReload(anim)) AudioManager.Play2D("empty", 0.5f);
                }
                return false;
            }

            nextFireTime = Time.time + 60f / Mathf.Max(1f, def.rpm);
            _lastShotTime = Time.time;
            ammoInMag--;

            Vector3 muzzlePos = muzzle != null ? muzzle.position : aimOrigin + aimDir * 0.4f;

            for (int p = 0; p < Mathf.Max(1, def.pellets); p++)
            {
                Vector3 dir = SpreadDirection(aimDir, spread);
                FireOne(aimOrigin, dir, muzzlePos, owner, isPlayer, cam);
            }

            // 后坐力 & 散布成长
            float recoilScale = ads ? 0.78f : 1f;
            if (crouching) recoilScale *= 0.85f;
            if (cam != null && isPlayer)
            {
                cam.AddRecoil(def.recoilPitch * recoilScale, UnityEngine.Random.Range(-def.recoilYaw, def.recoilYaw) * recoilScale);
            }
            if (anim != null) anim.Kick(Mathf.Clamp01(def.recoilPitch / 2.2f) + 0.25f);
            spread += def.spreadPerShot * (ads ? 0.8f : 1f);

            BulletFx.MuzzleFlash(muzzlePos, aimDir);
            AudioManager.Play3D("shot_" + def.type.ToString().ToLowerInvariant(), muzzlePos, 1f);
            OnAmmoChanged?.Invoke();
            return true;
        }

        public static Vector3 SpreadDirection(Vector3 dir, float degrees)
        {
            if (degrees <= 0.001f) return dir;
            float a = UnityEngine.Random.Range(0f, Mathf.PI * 2f);
            float r = Mathf.Sqrt(UnityEngine.Random.value) * Mathf.Tan(degrees * Mathf.Deg2Rad);
            Vector3 right = Vector3.Cross(Vector3.up, dir);
            if (right.sqrMagnitude < 0.001f) right = Vector3.right;
            right.Normalize();
            Vector3 up = Vector3.Cross(dir, right);
            return (dir + right * (Mathf.Cos(a) * r) + up * (Mathf.Sin(a) * r)).normalized;
        }

        void FireOne(Vector3 origin, Vector3 dir, Vector3 muzzlePos, Damageable owner, bool isPlayer, CameraRig cam)
        {
            float maxDist = def.range;
            Ray ray = new Ray(origin, dir);

            RaycastHit hit;
            bool worldHit = CombatMath.RaycastWorld(origin, dir, maxDist, owner, out hit);
            float worldDist = worldHit ? hit.distance : maxDist;

            Damageable target;
            bool head;
            float charDist;
            Vector3 point;
            bool charHit = CombatMath.RaycastCharacters(ray, maxDist, owner, out target, out head, out charDist, out point);

            Vector3 endPoint;
            if (charHit && charDist < worldDist)
            {
                endPoint = point;
                float dmg = def.damage * DistanceMul(charDist) * (head ? def.headMul : 1f);
                bool killed = target.hp - dmg <= 0f;
                target.TakeDamage(dmg, head, owner, point, def.name);
                BulletFx.Impact(point, -dir, true);
                AudioManager.Play3D("hit", point, 0.8f);
                if (isPlayer)
                {
                    if (HudController.Instance != null) HudController.Instance.ShowHitMarker(head, killed);
                    AudioManager.Play2D(head ? "hit_head" : "hit_body", 0.7f);
                }
            }
            else if (worldHit)
            {
                endPoint = hit.point;
                BulletFx.Impact(hit.point, hit.normal, false);
            }
            else
            {
                endPoint = origin + dir * maxDist;
            }

            BulletFx.Tracer(muzzlePos, endPoint);
        }

        public float DistanceMul(float dist)
        {
            if (dist <= def.falloffStart) return 1f;
            if (dist >= def.falloffEnd) return def.minDamageMul;
            float t = Mathf.InverseLerp(def.falloffStart, def.falloffEnd, dist);
            return Mathf.Lerp(1f, def.minDamageMul, t);
        }

        public float TimeSinceLastShot { get { return Time.time - _lastShotTime; } }
    }
}
