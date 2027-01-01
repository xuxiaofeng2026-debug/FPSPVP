using UnityEngine;

namespace BR
{
    /// <summary>
    /// 输入聚合层：移动端由虚拟摇杆/按钮/滑动区域写入，编辑器与 PC 用键鼠直读。
    /// 每帧结束清空"按下"类标志，保证边沿触发语义一致。
    /// </summary>
    public class PlayerInput : MonoBehaviour
    {
        public static PlayerInput Instance;

        // 连续量
        public Vector2 move;            // x: 左右, y: 前后（-1..1）
        public float lookYaw;           // 本帧累计水平视角（度）
        public float lookPitch;         // 本帧累计俯仰（度）

        // 按住状态
        public bool fireHeld;
        public bool adsHeld;
        public bool sprintHeld;

        // 本帧按下
        public bool fireDown;
        public bool jumpDown, crouchDown, proneDown, reloadDown, switchDown, healDown;
        public bool throwDown, smokeDown, inspectDown, ejectDown, mapDown;

        // ---- 供 UI 按钮调用 ----
        public void SetMove(Vector2 v) { move = v.sqrMagnitude > 1f ? v.normalized : v; }
        public void AddLook(float yawDeg, float pitchDeg) { lookYaw += yawDeg; lookPitch += pitchDeg; }
        public void PressFire() { fireHeld = true; fireDown = true; }
        public void ReleaseFire() { fireHeld = false; }
        public void PressAds() { adsHeld = true; }
        public void ReleaseAds() { adsHeld = false; }
        public void TapJump() { jumpDown = true; }
        public void TapCrouch() { crouchDown = true; }
        public void TapProne() { proneDown = true; }
        public void TapReload() { reloadDown = true; }
        public void TapSwitch() { switchDown = true; }
        public void TapHeal() { healDown = true; }
        public void TapThrow() { throwDown = true; }
        public void TapSmoke() { smokeDown = true; }
        public void TapInspect() { inspectDown = true; }
        public void TapEject() { ejectDown = true; }
        public void TapMap() { mapDown = true; }

        void Awake()
        {
            Instance = this;
        }

        void Update()
        {
            // ---------- 键鼠（编辑器 / PC 调试）----------
            if (Application.isEditor || Application.platform == RuntimePlatform.WindowsPlayer
                || Application.platform == RuntimePlatform.OSXPlayer || Application.platform == RuntimePlatform.LinuxPlayer)
            {
                Vector2 kb = Vector2.zero;
                if (Input.GetKey(KeyCode.W)) kb.y += 1f;
                if (Input.GetKey(KeyCode.S)) kb.y -= 1f;
                if (Input.GetKey(KeyCode.D)) kb.x += 1f;
                if (Input.GetKey(KeyCode.A)) kb.x -= 1f;
                if (kb.sqrMagnitude > 0.001f) move = kb.sqrMagnitude > 1f ? kb.normalized : kb;

                float mx = Input.GetAxisRaw("Mouse X");
                float my = Input.GetAxisRaw("Mouse Y");
                if (Mathf.Abs(mx) > 0.0001f || Mathf.Abs(my) > 0.0001f)
                    AddLook(mx * GameConfig.MouseSensitivity, my * GameConfig.MouseSensitivity);

                if (Input.GetMouseButtonDown(0)) PressFire();
                if (Input.GetMouseButtonUp(0)) ReleaseFire();
                if (Input.GetMouseButtonDown(1)) PressAds();
                if (Input.GetMouseButtonUp(1)) ReleaseAds();
                if (Input.GetKeyDown(KeyCode.Space)) jumpDown = true;
                if (Input.GetKeyDown(KeyCode.C)) crouchDown = true;
                if (Input.GetKeyDown(KeyCode.Z)) proneDown = true;
                if (Input.GetKeyDown(KeyCode.R)) reloadDown = true;
                if (Input.GetKeyDown(KeyCode.Alpha1) || Input.GetKeyDown(KeyCode.Alpha2) || Input.GetKeyDown(KeyCode.Tab)) switchDown = true;
                if (Input.GetKeyDown(KeyCode.F)) healDown = true;
                if (Input.GetKeyDown(KeyCode.G)) throwDown = true;
                if (Input.GetKeyDown(KeyCode.H)) smokeDown = true;
                if (Input.GetKeyDown(KeyCode.T)) inspectDown = true;
                if (Input.GetKeyDown(KeyCode.Return)) ejectDown = true;
                if (Input.GetKeyDown(KeyCode.M)) mapDown = true;
                sprintHeld = Input.GetKey(KeyCode.LeftShift);
            }
        }

        void LateUpdate()
        {
            // 边沿标志只存活一帧
            fireDown = false;
            jumpDown = crouchDown = proneDown = reloadDown = switchDown = false;
            healDown = throwDown = smokeDown = inspectDown = ejectDown = mapDown = false;
            lookYaw = 0f;
            lookPitch = 0f;
        }

        public void ClearHeld()
        {
            fireHeld = false;
            adsHeld = false;
            move = Vector2.zero;
        }
    }
}
