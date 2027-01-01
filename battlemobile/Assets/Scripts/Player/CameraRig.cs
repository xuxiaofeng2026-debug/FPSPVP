using UnityEngine;

namespace BR
{
    /// <summary>
    /// 第三人称越肩相机：腰射/开镜过渡、FOV 变化、后坐力偏移与回正、镜头碰撞、
    /// 跳伞与开伞视角、震屏。
    /// </summary>
    public class CameraRig : MonoBehaviour
    {
        public Camera cam;
        public Transform target;

        public float yaw;
        public float pitch;          // 正数 = 向下看
        public float ads;            // 0..1
        public bool aiming;
        public bool scope;
        public float targetFov = GameConfig.FovDefault;
        public bool dropMode;
        public bool followDead;

        float _recoilPitch;
        float _recoilYaw;
        float _shake;
        float _dist = 3.3f;

        const float HipDist = 3.3f;
        const float AdsDist = 1.35f;
        const float HipShoulder = 0.62f;
        const float AdsShoulder = 0.46f;

        public Vector3 AimOrigin
        {
            get { return cam.transform.position; }
        }

        public Vector3 AimDir
        {
            get { return cam.transform.forward; }
        }

        public Ray AimRay
        {
            get { return new Ray(cam.transform.position, cam.transform.forward); }
        }

        public void Init(Camera c, Transform t)
        {
            cam = c;
            target = t;
        }

        public void AddRecoil(float pitchKick, float yawKick)
        {
            _recoilPitch += pitchKick;
            _recoilYaw += yawKick;
        }

        public void AddShake(float amount)
        {
            _shake = Mathf.Min(1.5f, _shake + amount);
        }

        public void SetAim(bool value, WeaponDef def)
        {
            aiming = value;
            scope = value && def != null && def.scope;
            if (def != null)
                targetFov = value ? def.adsFov : GameConfig.FovDefault;
        }

        public void SnapBehind(float newYaw)
        {
            yaw = newYaw;
            pitch = 6f;
            _recoilPitch = 0f;
            _recoilYaw = 0f;
        }

        void LateUpdate()
        {
            if (cam == null || target == null) return;
            float dt = Time.deltaTime;

            var input = PlayerInput.Instance;
            if (input != null && !followDead)
            {
                yaw += input.lookYaw;
                pitch = Mathf.Clamp(pitch - input.lookPitch, -82f, 82f);
            }

            // 后坐力回正
            _recoilPitch = Mathf.Lerp(_recoilPitch, 0f, 1f - Mathf.Exp(-7f * dt));
            _recoilYaw = Mathf.Lerp(_recoilYaw, 0f, 1f - Mathf.Exp(-7f * dt));
            _shake = Mathf.Lerp(_shake, 0f, 1f - Mathf.Exp(-10f * dt));

            ads = Mathf.Lerp(ads, aiming ? 1f : 0f, 1f - Mathf.Exp(-13f * dt));

            Quaternion rot = Quaternion.Euler(pitch - _recoilPitch, yaw + _recoilYaw, 0f);

            float eye = GameConfig.EyeHeight;
            float dist = Mathf.Lerp(HipDist, AdsDist, ads);
            float shoulder = Mathf.Lerp(HipShoulder, AdsShoulder, ads);
            if (dropMode)
            {
                eye = 2.2f;
                dist = 5.5f;
                shoulder = 0f;
            }
            if (followDead)
            {
                eye = 1.2f;
                dist = 4.5f;
                shoulder = 0f;
            }

            Vector3 pivot = target.position + Vector3.up * eye;
            Vector3 back = rot * Vector3.back;
            Vector3 right = rot * Vector3.right;
            Vector3 desired = pivot + back * dist + right * shoulder;

            // 镜头防穿墙：从 pivot 向 desired 做球扫
            float maxDist = Vector3.Distance(pivot, desired);
            Vector3 dir = maxDist > 0.001f ? (desired - pivot) / maxDist : Vector3.back;
            float allowed = maxDist;
            var hits = Physics.SphereCastAll(pivot, 0.22f, dir, maxDist, ~0, QueryTriggerInteraction.Ignore);
            for (int i = 0; i < hits.Length; i++)
            {
                var h = hits[i];
                if (h.distance < 0.01f) continue;
                if (h.collider is CharacterController) continue;
                if (h.collider.GetComponentInParent<Damageable>() != null) continue;
                if (h.distance < allowed) allowed = h.distance;
            }
            allowed = Mathf.Max(0.4f, allowed - 0.05f);
            Vector3 pos = pivot + dir * allowed;

            if (_shake > 0.001f)
            {
                pos += new Vector3(
                    (Mathf.PerlinNoise(Time.time * 37f, 0f) - 0.5f),
                    (Mathf.PerlinNoise(0f, Time.time * 41f) - 0.5f),
                    0f) * _shake * 0.35f;
            }

            cam.transform.position = pos;
            cam.transform.rotation = rot;

            float fovTarget = targetFov;
            if (dropMode) fovTarget = 82f;
            cam.fieldOfView = Mathf.Lerp(cam.fieldOfView, fovTarget, 1f - Mathf.Exp(-11f * dt));

            _dist = allowed;
        }
    }
}
