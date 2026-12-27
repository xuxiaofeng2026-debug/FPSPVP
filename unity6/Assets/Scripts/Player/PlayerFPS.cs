using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>
/// PUBG 风格玩家：运输机内 → 跳伞 → 自由落体 → 开伞滑翔 → 落地作战。
/// 支持第一/第三人称切换、开镜、奔跑、蹲伏、跳跃、受击与死亡重开。
/// 人物为程序化骨骼模型，带完整的行走/奔跑/瞄准/蹲伏/腾空/跳伞动作。
/// </summary>
[RequireComponent(typeof(CharacterController))]
public class PlayerFPS : MonoBehaviour
{
    public enum State { Plane, Freefall, Chute, Ground, Dead }

    public ErangelGenerator World;
    public Camera Cam;
    public WeaponSystem Weapon;
    public GrenadeSystem Grenade;
    public HumanRig Body;
    public TransportPlane Plane;
    public ParachuteRig Chute;

    public float MaxHealth = 100f;
    public float Health = 100f;
    public float Armor = 0f;
    public int Kills = 0;

    public State Mode = State.Plane;
    public bool Dead;
    public bool Landed;
    public bool ChuteOpen;
    public float Altitude;
    public bool InPlane { get { return Mode == State.Plane; } }

    public Vector2 MoveInput;
    public Vector2 LookInput;
    public bool FireHeld;
    public bool AimHeld;
    public bool JumpQueued;
    public bool ReloadRequested;
    public bool SwapRequested;
    public bool IsRemote; // 由联机层设置；单机恒为 false
    public bool ThrowFragQueued;
    public bool ThrowSmokeQueued;
    public bool SprintHeld;
    public float Sensitivity = 0.12f;

    public bool ThirdPerson;
    public bool IsMobile
    {
        get
        {
            return Application.platform == RuntimePlatform.Android ||
                   Application.platform == RuntimePlatform.IPhonePlayer;
        }
    }

    CharacterController cc;
    Transform camPivot;
    float yaw, pitch;
    float vy;
    Vector3 airVel;
    float lastHurt = -10f;
    float bob;
    float landTimer;
    float jumpLock;
    Vector3 planeDir;

    public float LastHurtAgo { get { return Time.time - lastHurt; } }
    public float Yaw { get { return yaw; } }
    public string StateName
    {
        get
        {
            switch (Mode)
            {
                case State.Plane: return "运输机内 · 点击跳伞";
                case State.Freefall: return "自由落体 · 点击开伞";
                case State.Chute: return "伞降中 · 摇杆控向";
                default: return "地面作战";
            }
        }
    }

    float GroundY(Vector3 p)
    {
        if (World == null) return 0f;
        return World.SampleHeight(p);
    }

    public void Init(ErangelGenerator world)
    {
        World = world;
        cc = GetComponent<CharacterController>();
        cc.height = 1.8f;
        cc.radius = 0.32f;
        cc.center = new Vector3(0f, 0.9f, 0f);
        cc.slopeLimit = 55f;
        cc.stepOffset = 0.45f;
        cc.enableOverlapRecovery = true;
        cc.enabled = false;

        Health = MaxHealth;
        Armor = 0f;

        // 骨骼人物
        Body = HumanRig.Build(transform, new Color(0.36f, 0.38f, 0.30f), new Color(0.24f, 0.26f, 0.22f), true);

        // 相机支架
        var pivot = new GameObject("CamPivot");
        pivot.transform.SetParent(transform, false);
        pivot.transform.localPosition = new Vector3(0f, 1.60f, 0f);
        camPivot = pivot.transform;

        var camGO = new GameObject("PlayerCamera");
        camGO.transform.SetParent(camPivot, false);
        Cam = camGO.AddComponent<Camera>();
        Cam.fieldOfView = 78f;
        Cam.nearClipPlane = 0.04f;
        Cam.farClipPlane = 9000f;
        Cam.allowHDR = false;
        Cam.allowMSAA = false;
        camGO.AddComponent<AudioListener>();

        if (!IsMobile)
        {
            Cursor.lockState = CursorLockMode.Locked;
            Cursor.visible = false;
        }

        // 运输机航线：从西南海岸外飞向东北
        Vector3 start = new Vector3(-900f, 1280f, 7600f);
        Vector3 end = new Vector3(8600f, 1280f, 1500f);
        planeDir = (end - start).normalized;
        Plane = TransportPlane.Build(start, Quaternion.LookRotation(planeDir, Vector3.up));

        yaw = Quaternion.LookRotation(planeDir, Vector3.up).eulerAngles.y;
        pitch = 8f;
        transform.rotation = Quaternion.Euler(0f, yaw, 0f);
        transform.position = Plane.CabinAnchor.position;

        Weapon = gameObject.AddComponent<WeaponSystem>();
        Weapon.Init(this);
        Grenade = gameObject.AddComponent<GrenadeSystem>();
        Grenade.Init(this);

        Mode = State.Plane;
        Landed = false;
    }

    void Update()
    {
        // 联机远端玩家：跳过本地输入与自主移动，姿态由 NetPlayer 复制驱动。
        if (IsRemote) return;
        // 联机网络预制体在未完成 Init 前，World/Cam/Body 都还没装配，直接跳过避免空引用。
        if (World == null && Cam == null && Body == null) return;

        float dt = Time.deltaTime;
        if (dt <= 0f) return;

        if (Mode == State.Dead)
        {
            if (!IsMobile && Input.GetKeyDown(KeyCode.Return)) Restart();
            return;
        }

        if (!IsMobile) ReadDesktopInput();

        // 视角
        yaw += LookInput.x * Sensitivity;
        pitch = Mathf.Clamp(pitch - LookInput.y * Sensitivity, -82f, 82f);
        LookInput = Vector2.zero;
        transform.rotation = Quaternion.Euler(0f, yaw, 0f);

        switch (Mode)
        {
            case State.Plane: UpdatePlane(dt); break;
            case State.Freefall: UpdateFreefall(dt); break;
            case State.Chute: UpdateChute(dt); break;
            default: UpdateGround(dt); break;
        }

        UpdateCamera(dt);
    }

    void ReadDesktopInput()
    {
        Vector2 mouse = new Vector2(Input.GetAxis("Mouse X"), Input.GetAxis("Mouse Y"));
        LookInput += mouse * 6f;

        float h = Input.GetAxisRaw("Horizontal");
        float v = Input.GetAxisRaw("Vertical");
        MoveInput = new Vector2(h, v);
        if (MoveInput.sqrMagnitude > 1f) MoveInput.Normalize();

        FireHeld = Input.GetMouseButton(0);
        AimHeld = Input.GetMouseButton(1);
        SprintHeld = Input.GetKey(KeyCode.LeftShift);
        if (Input.GetKeyDown(KeyCode.Space)) JumpQueued = true;
        if (Input.GetKeyDown(KeyCode.R)) ReloadRequested = true;
        if (Input.GetKeyDown(KeyCode.Alpha1) || Input.GetKeyDown(KeyCode.Alpha2)) SwapRequested = true;
        if (Input.GetKeyDown(KeyCode.V)) ToggleView();
        if (Input.GetKeyDown(KeyCode.F)) RequestJump();
        if (Input.GetKeyDown(KeyCode.G)) ThrowFragQueued = true;
        if (Input.GetKeyDown(KeyCode.T)) ThrowSmokeQueued = true;
        if (Input.GetKeyDown(KeyCode.Return)) Restart();
    }

    // ---------------------------------------------------------------- 运输机
    void UpdatePlane(float dt)
    {
        if (Plane == null) return;
        Plane.transform.position += planeDir * Plane.Speed * dt;

        Vector3 cabin = Plane.CabinAnchor.position;
        // 站在侧门边，略微向门外偏
        transform.position = cabin + Plane.transform.right * -0.9f;
        transform.rotation = Quaternion.Euler(0f, yaw, 0f);

        Altitude = transform.position.y - Mathf.Max(GroundY(transform.position), ErangelGenerator.SeaLevel);
        ChuteOpen = false;
        Landed = false;
        Body.Tick(0f, false, true, dt);
        Body.SetVisible(false);

        // 飞过地图边界强制跳伞
        Vector3 p = transform.position;
        if (p.z < 900f || p.x > 8200f || p.z > 7900f) RequestJump();
    }

    public void RequestJump()
    {
        if (Mode == State.Plane)
        {
            Mode = State.Freefall;
            airVel = planeDir * 26f + Vector3.down * 6f;
            ThirdPerson = true;
            if (HudUI.Instance != null) HudUI.Instance.Toast("跳伞！点击屏幕开伞");
        }
        else if (Mode == State.Freefall)
        {
            OpenChute();
        }
    }

    // ---------------------------------------------------------------- 自由落体
    void UpdateFreefall(float dt)
    {
        float ground = GroundY(transform.position);
        Altitude = transform.position.y - ground;

        airVel.y = Mathf.MoveTowards(airVel.y, -58f, 26f * dt);
        Vector3 steer = transform.forward * MoveInput.y + transform.right * MoveInput.x;
        airVel += steer * 14f * dt;
        airVel.x = Mathf.Clamp(airVel.x, -32f, 32f);
        airVel.z = Mathf.Clamp(airVel.z, -32f, 32f);

        transform.position += airVel * dt;
        // 身体随下落方向前倾
        Quaternion tilt = Quaternion.Euler(60f, yaw, 0f);
        transform.rotation = Quaternion.Slerp(transform.rotation, tilt, dt * 2.5f);

        Body.Tick(0f, false, false, dt, true, false);
        Body.SetVisible(true);

        if (Altitude < 235f) OpenChute();
        if (Altitude <= 1.2f) TouchDown();
        if (HudUI.Instance != null) HudUI.Instance.SetChuteHint(true, false, Altitude);
    }

    void OpenChute()
    {
        if (Mode != State.Freefall) return;
        Mode = State.Chute;
        ChuteOpen = true;
        ThirdPerson = true;
        if (Chute == null) Chute = ParachuteRig.Build(transform);
        airVel = new Vector3(airVel.x * 0.25f, -9f, airVel.z * 0.25f);
        if (HudUI.Instance != null) HudUI.Instance.Toast("伞已打开");
    }

    // ---------------------------------------------------------------- 伞降
    void UpdateChute(float dt)
    {
        float ground = GroundY(transform.position);
        Altitude = transform.position.y - ground;

        Vector3 steer = transform.forward * Mathf.Clamp(MoveInput.y, -0.5f, 1f) + transform.right * MoveInput.x;
        Vector3 target = steer * 15f + Vector3.up * -7.5f;
        airVel = Vector3.Lerp(airVel, target, dt * 1.8f);
        transform.position += airVel * dt;
        transform.rotation = Quaternion.Slerp(transform.rotation, Quaternion.Euler(10f, yaw, 0f), dt * 2f);

        Body.Tick(0f, false, false, dt, false, true);
        Body.SetVisible(true);
        if (Chute != null) Chute.Tick(airVel, MoveInput.x);

        if (Altitude <= 1.3f) TouchDown();
        if (HudUI.Instance != null) HudUI.Instance.SetChuteHint(true, true, Altitude);
    }

    void TouchDown()
    {
        Mode = State.Ground;
        Landed = true;
        ChuteOpen = false;
        Vector3 p = transform.position;
        p.y = GroundY(p) + 0.2f;
        transform.position = p;
        transform.rotation = Quaternion.Euler(0f, yaw, 0f);
        cc.enabled = true;
        vy = -2f;
        jumpLock = 0.2f;
        if (Chute != null)
        {
            Destroy(Chute.gameObject);
            Chute = null;
        }
        if (HudUI.Instance != null)
        {
            HudUI.Instance.SetChuteHint(false, false, 0f);
            HudUI.Instance.Toast("落地 · 开始搜集装备");
        }
    }

    // ---------------------------------------------------------------- 地面
    void UpdateGround(float dt)
    {
        Landed = true;
        ChuteOpen = false;
        Altitude = 0f;

        Vector3 dir = transform.forward * MoveInput.y + transform.right * MoveInput.x;
        if (dir.sqrMagnitude > 1f) dir.Normalize();

        bool sprint = SprintHeld || MoveInput.magnitude > 0.92f;
        bool crouch = false;
        float speed = (sprint ? 7.4f : 4.6f) * (AimHeld ? 0.62f : 1f);

        if (cc.isGrounded && vy < 0f) vy = -3f;
        vy -= 22f * dt;
        if (jumpLock > 0f) jumpLock -= dt;
        if (JumpQueued && cc.isGrounded && jumpLock <= 0f)
        {
            vy = 6.6f;
            jumpLock = 0.25f;
        }
        JumpQueued = false;

        cc.Move((dir * speed + Vector3.up * vy) * dt);

        // 落到海里：拉回最近陆地高度
        float gh = GroundY(transform.position);
        if (transform.position.y < gh - 1.5f)
        {
            Vector3 p = transform.position;
            p.y = gh + 0.4f;
            transform.position = p;
        }

        float planar = (dir * speed).magnitude;
        Body.Aiming = AimHeld;
        Body.Crouching = crouch;
        Body.Tick(planar, sprint, cc.isGrounded, dt);
        Body.HideHead(!ThirdPerson);
        Body.SetVisible(ThirdPerson);

        if (Weapon != null) Weapon.Tick(FireHeld, AimHeld, ReloadRequested, SwapRequested, dt);
        if (Grenade != null)
        {
            if (ThrowFragQueued) Grenade.Throw(false);
            if (ThrowSmokeQueued) Grenade.Throw(true);
            ThrowFragQueued = false;
            ThrowSmokeQueued = false;
        }
        ReloadRequested = false;
        SwapRequested = false;
        bob += dt * planar * 1.6f;
    }

    // ---------------------------------------------------------------- 相机
    void UpdateCamera(float dt)
    {
        if (Cam == null) return;
        Vector3 want;
        float fov = 78f;
        bool viewmodel = false;

        switch (Mode)
        {
            case State.Plane:
                want = new Vector3(0f, 0.05f, 0f);
                fov = 80f;
                break;
            case State.Freefall:
                want = new Vector3(0.3f, 1.6f, -4.2f);
                fov = 88f;
                break;
            case State.Chute:
                want = new Vector3(0.3f, 2.6f, -4.8f);
                fov = 80f;
                break;
            default:
                if (ThirdPerson)
                {
                    want = new Vector3(0.55f, 0.15f, -3.1f);
                    fov = AimHeld ? 58f : 74f;
                }
                else
                {
                    want = new Vector3(0f, 0f, 0f);
                    fov = AimHeld ? 52f : 76f;
                    viewmodel = true;
                }
                break;
        }

        if (Mode == State.Ground && ThirdPerson)
        {
            // 防止相机穿墙
            RaycastHit hit;
            Vector3 origin = camPivot.position + camPivot.rotation * new Vector3(0.55f, 0f, 0f);
            if (Physics.Raycast(origin, -camPivot.forward, out hit, 3.2f, ~0, QueryTriggerInteraction.Ignore))
                want = new Vector3(0.4f, 0.1f, -Mathf.Max(0.6f, hit.distance - 0.25f));
        }

        camPivot.localRotation = Quaternion.Euler(pitch, 0f, 0f);
        Cam.transform.localPosition = Vector3.Lerp(Cam.transform.localPosition, want, dt * 12f);
        Cam.fieldOfView = Mathf.Lerp(Cam.fieldOfView, fov, dt * 9f);

        if (viewmodel)
        {
            float bx = Mathf.Sin(bob) * 0.012f, by = Mathf.Abs(Mathf.Cos(bob)) * 0.014f;
            Cam.transform.localPosition += new Vector3(bx, by, 0f);
        }

        if (Weapon != null)
        {
            Weapon.ThirdPerson = ThirdPerson;
            Weapon.ForceView(viewmodel);
        }
    }

    public void ToggleView()
    {
        if (Mode == State.Plane || Mode == State.Freefall || Mode == State.Chute) return;
        ThirdPerson = !ThirdPerson;
        if (HudUI.Instance != null) HudUI.Instance.Toast(ThirdPerson ? "第三人称" : "第一人称");
    }

    public void ApplyRecoil(float amount)
    {
        pitch = Mathf.Clamp(pitch - amount, -82f, 82f);
    }

    public void TakeDamage(float amount)
    {
        if (Dead) return;
        lastHurt = Time.time;
        if (Armor > 0f)
        {
            float absorb = Mathf.Min(Armor, amount * 0.6f);
            Armor -= absorb;
            amount -= absorb;
        }
        Health -= amount;
        if (HudUI.Instance != null) HudUI.Instance.FlashHurt();
        if (Health <= 0f)
        {
            Health = 0f;
            Dead = true;
            Mode = State.Dead;
            Body.Tick(0f, false, true, 0.016f);
            if (HudUI.Instance != null) HudUI.Instance.ShowEnd(false);
        }
    }

    public void Heal(float amount)
    {
        Health = Mathf.Min(MaxHealth, Health + amount);
    }

    public void Restart()
    {
        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;
        Time.timeScale = 1f;
        SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);
    }

    /// <summary>TDM 就地重生：重置血甲/状态/位置，不重载场景。由服务器重生 RPC 触发。</summary>
    public void RespawnInPlace(Vector3 spawn)
    {
        Health = MaxHealth;
        Armor = 0f;
        Dead = false;
        Mode = State.Ground;
        Landed = true;
        ChuteOpen = false;
        Altitude = 0f;
        vy = 0f;
        transform.position = spawn;
        transform.rotation = Quaternion.Euler(0f, yaw, 0f);
        if (cc != null) cc.enabled = true;
        if (Body != null) Body.SetVisible(true);
        if (Weapon != null) Weapon.ResetAmmo();
    }
}
