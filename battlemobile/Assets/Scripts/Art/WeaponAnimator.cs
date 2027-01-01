using UnityEngine;

namespace BR
{
    /// <summary>
    /// 武器程序化动画：腰射/开镜姿态过渡、后坐力回弹、换弹（倾斜-拔匣-插匣-拉栓）、
    /// 检视（翻枪旋转）、切枪抬枪、移动摆动。
    /// </summary>
    public class WeaponAnimator : MonoBehaviour
    {
        public WeaponRig rig;

        public float ads;              // 0 腰射 1 开镜
        public float adsTarget;
        float _recoil;                 // 0..1 后坐力冲量
        float _reloadT = -1f;
        float _reloadDuration = 2f;
        float _inspectT = -1f;
        float _equipT = 1f;
        float _equipDuration = 0.45f;
        float _swayTime;
        Vector3 _magBasePos;
        Vector3 _boltBasePos;
        bool _cached;

        static readonly Vector3 AdsOffset = new Vector3(-0.115f, 0.035f, 0.03f);

        public bool IsInspecting { get { return _inspectT >= 0f; } }
        public bool IsReloadingAnim { get { return _reloadT >= 0f; } }

        void Cache()
        {
            if (_cached || rig == null) return;
            _cached = true;
            if (rig.mag != null) _magBasePos = rig.mag.localPosition;
            if (rig.bolt != null) _boltBasePos = rig.bolt.localPosition;
        }

        public void Kick(float strength = 1f)
        {
            _recoil = Mathf.Min(1.6f, _recoil + strength);
        }

        public void PlayReload(float duration)
        {
            _reloadDuration = Mathf.Max(0.2f, duration);
            _reloadT = 0f;
            _inspectT = -1f;
        }

        public void PlayInspect(float duration = 2.4f)
        {
            _inspectT = 0f;
            _reloadT = -1f;
            _inspectDuration = duration;
        }

        float _inspectDuration = 2.4f;

        public void PlayEquip(float duration)
        {
            _equipDuration = Mathf.Max(0.1f, duration);
            _equipT = 0f;
            _reloadT = -1f;
            _inspectT = -1f;
            _recoil = 0f;
        }

        public void CancelAll()
        {
            _reloadT = -1f;
            _inspectT = -1f;
        }

        public void Tick(float dt, bool aiming, float planarSpeed, float pitch)
        {
            Cache();
            if (rig == null || rig.root == null) return;

            adsTarget = aiming ? 1f : 0f;
            ads = Mathf.Lerp(ads, adsTarget, 1f - Mathf.Exp(-14f * dt));
            _recoil = Mathf.Lerp(_recoil, 0f, 1f - Mathf.Exp(-9f * dt));
            _swayTime += dt * (0.8f + planarSpeed * 0.25f);

            // ---------- 基础姿态 ----------
            Vector3 pos = Vector3.Lerp(Vector3.zero, AdsOffset, ads);
            Vector3 rot = new Vector3(Mathf.Lerp(0f, 0f, ads), Mathf.Lerp(0f, 0f, ads), 0f);

            // 移动摆动（开镜时减弱）
            float moveK = Mathf.Clamp01(planarSpeed / GameConfig.RunSpeed) * (1f - ads * 0.75f);
            pos += new Vector3(Mathf.Sin(_swayTime * 2.1f) * 0.012f, Mathf.Abs(Mathf.Sin(_swayTime * 2.1f)) * 0.010f, 0f) * moveK;
            rot += new Vector3(0f, Mathf.Sin(_swayTime * 1.7f) * 1.5f, Mathf.Sin(_swayTime * 2.1f) * 2.5f) * moveK;

            // 呼吸摆动
            pos.y += Mathf.Sin(_swayTime * 0.9f) * 0.003f * (1f - ads * 0.5f);
            rot.x += Mathf.Sin(_swayTime * 0.9f) * 0.6f * (1f - ads * 0.5f);
            // 跟随俯仰
            rot.x -= Mathf.Clamp(pitch, -30f, 30f) * 0.06f * (1f - ads * 0.6f);

            // ---------- 后坐力 ----------
            float r = _recoil;
            pos.z -= r * 0.055f;
            rot.x -= r * 5.5f;
            rot.y += Mathf.Sin(Time.time * 47f) * r * 1.2f;

            // ---------- 换弹 ----------
            float magDrop = 0f;
            float boltCycle = 0f;
            if (_reloadT >= 0f)
            {
                _reloadT += dt / _reloadDuration;
                float t = _reloadT;
                float tilt = Mathf.Sin(Mathf.Clamp01(t * 1.15f) * Mathf.PI);
                rot.z += tilt * 28f;
                rot.x += tilt * 16f;
                pos.y -= tilt * 0.05f;

                if (t > 0.10f && t < 0.48f)
                    magDrop = Mathf.InverseLerp(0.10f, 0.30f, t);
                else if (t >= 0.48f && t < 0.72f)
                    magDrop = 1f - Mathf.InverseLerp(0.52f, 0.72f, t);
                if (t > 0.78f && t < 0.96f)
                    boltCycle = Mathf.Sin(Mathf.InverseLerp(0.78f, 0.96f, t) * Mathf.PI);

                if (_reloadT >= 1f)
                {
                    _reloadT = -1f;
                    magDrop = 0f;
                    boltCycle = 0f;
                }
            }
            if (rig.mag != null)
                rig.mag.localPosition = _magBasePos + new Vector3(0f, -magDrop * 0.32f, -magDrop * 0.05f);
            if (rig.bolt != null)
                rig.bolt.localPosition = _boltBasePos + new Vector3(0f, 0f, -boltCycle * 0.075f);

            // ---------- 检视 ----------
            if (_inspectT >= 0f)
            {
                _inspectT += dt / _inspectDuration;
                float t = Mathf.Clamp01(_inspectT);
                float e = Mathf.SmoothStep(0f, 1f, t);
                rot.y += Mathf.Sin(e * Mathf.PI) * 22f;
                rot.z += Mathf.Sin(e * Mathf.PI * 2f) * 35f;
                rot.x += Mathf.Sin(e * Mathf.PI) * 18f;
                pos.x -= Mathf.Sin(e * Mathf.PI) * 0.12f;
                pos.y += Mathf.Sin(e * Mathf.PI) * 0.05f;
                if (_inspectT >= 1f) _inspectT = -1f;
            }

            // ---------- 切枪抬枪 ----------
            if (_equipT < 1f)
            {
                _equipT = Mathf.Min(1f, _equipT + dt / _equipDuration);
                float e = 1f - Mathf.SmoothStep(0f, 1f, _equipT);
                pos.y -= e * 0.28f;
                rot.x += e * 42f;
                rot.z += e * 18f;
            }

            rig.root.transform.localPosition = pos;
            rig.root.transform.localRotation = Quaternion.Euler(rot);
        }
    }
}
