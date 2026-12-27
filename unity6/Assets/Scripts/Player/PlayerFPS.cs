using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>第一人称玩家：跳伞落地、移动、视角、受击、死亡重开。支持键鼠（编辑器）与触屏（手机）。</summary>
[RequireComponent(typeof(CharacterController))]
public class PlayerFPS : MonoBehaviour
{
    public ErangelGenerator World;
    public Camera Cam;
    public WeaponSystem Weapon;

    public float MaxHealth = 100f;
    public float Health = 100f;
    public float Armor = 0f;
    public int Kills = 0;

    public bool Dead = false;
    public bool Landed = false;
    public bool ChuteOpen = false;
    public float Altitude = 0f;

    // 由 HUD / 触屏注入的输入
    public Vector2 MoveInput;
    public Vector2 LookInput;
    public bool FireHeld;
    public bool JumpQueued;
    public bool ReloadRequested;
    public bool SwapRequested;
    public float Sensitivity = 0.12f;

    public bool IsMobile
    {
        get
        {
            return Application.platform == RuntimePlatform.Android ||
                   Application.platform == RuntimePlatform.IPhonePlayer;
        }
    }

    CharacterController cc;
    float yaw;
    float pitch;
    float vy;
    float lastHurt = -10f;

    public float LastHurtAgo { get { return Time.time - lastHurt; } }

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
        cc.radius = 0.35f;
        cc.center = new Vector3(0f, 0.9f, 0f);
        cc.slopeLimit = 52f;
        cc.stepOffset = 0.45f;
        cc.enableOverlapRecovery = true;

        Health = MaxHealth;
        Armor = 0f;

        Vector3 spawn = Vector3.zero;
        for (int i = 0; i < 40; i++)
        {
            spawn = new Vector3(Random.Range(2200f, 6100f), 0f, Random.Range(2400f, 6900f));
            float gh = GroundY(spawn);
            if (gh > 4f) { spawn.y = gh + 420f; break; }
            spawn.y = GroundY(spawn) + 420f;
        }
        transform.position = spawn;
        yaw = Random.value * 360f;
        transform.rotation = Quaternion.Euler(0f, yaw, 0f);
        cc.enabled = false;

        var camGO = new GameObject("PlayerCamera");
        camGO.transform.SetParent(transform, false);
        camGO.transform.localPosition = new Vector3(0f, 1.62f, 0f);
        Cam = camGO.AddComponent<Camera>();
        Cam.fieldOfView = 78f;
        Cam.nearClipPlane = 0.05f;
        Cam.farClipPlane = 7000f;
        Cam.allowHDR = false;
        Cam.allowMSAA = false;
        camGO.AddComponent<AudioListener>();

        if (!IsMobile)
        {
            Cursor.lockState = CursorLockMode.Locked;
            Cursor.visible = false;
        }

        Weapon = gameObject.AddComponent<WeaponSystem>();
        Weapon.Init(this);
    }

    void Update()
    {
        if (Dead)
        {
            if (!IsMobile && Input.GetKeyDown(KeyCode.Return)) Restart();
            return;
        }

        if (!IsMobile) ReadDesktopInput();

        // 视角
        yaw += LookInput.x * Sensitivity;
        pitch -= LookInput.y * Sensitivity;
        pitch = Mathf.Clamp(pitch, -85f, 85f);
        LookInput = Vector2.zero;
        transform.rotation = Quaternion.Euler(0f, yaw, 0f);
        if (Cam != null) Cam.transform.localRotation = Quaternion.Euler(pitch, 0f, 0f);

        if (!Landed)
        {
            UpdateParachute();
            return;
        }

        UpdateGroundMove();
        if (Weapon != null) Weapon.Tick(FireHeld, ReloadRequested, SwapRequested);
        ReloadRequested = false;
        SwapRequested = false;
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
        if (Input.GetKeyDown(KeyCode.Space)) JumpQueued = true;
        if (Input.GetKeyDown(KeyCode.R)) ReloadRequested = true;
        if (Input.GetKeyDown(KeyCode.Alpha1) || Input.GetKeyDown(KeyCode.Alpha2)) SwapRequested = true;
        if (Input.GetKeyDown(KeyCode.Return)) Restart();
    }

    void UpdateParachute()
    {
        Altitude = transform.position.y - GroundY(transform.position);
        if (Altitude < 200f && !ChuteOpen) ChuteOpen = true;
        if (JumpQueued) ChuteOpen = true;
        JumpQueued = false;

        float fall = ChuteOpen ? 9f : 62f;
        Vector3 drift = transform.forward * MoveInput.y + transform.right * MoveInput.x;
        float driftSpeed = ChuteOpen ? 16f : 6f;

        transform.position += (drift.normalized * driftSpeed + Vector3.down * fall) * Time.deltaTime;

        if (Altitude <= 1.4f)
        {
            Vector3 p = transform.position;
            p.y = GroundY(p) + 0.4f;
            transform.position = p;
            Landed = true;
            ChuteOpen = false;
            cc.enabled = true;
            vy = -2f;
            if (HudUI.Instance != null) HudUI.Instance.Toast("落地，开始作战");
        }
        if (HudUI.Instance != null) HudUI.Instance.SetChuteHint(!Landed, ChuteOpen, Altitude);
    }

    void UpdateGroundMove()
    {
        Vector3 dir = transform.forward * MoveInput.y + transform.right * MoveInput.x;
        if (dir.sqrMagnitude > 1f) dir.Normalize();

        float sprint = MoveInput.magnitude > 0.85f ? 1.55f : 1f;
        float speed = 5.2f * sprint;

        if (cc.isGrounded && vy < 0f) vy = -3f;
        vy -= 22f * Time.deltaTime;
        if (JumpQueued && cc.isGrounded) vy = 6.4f;
        JumpQueued = false;

        cc.Move((dir * speed + Vector3.up * vy) * Time.deltaTime);
    }

    public void ApplyRecoil(float amount)
    {
        pitch = Mathf.Clamp(pitch - amount, -85f, 85f);
        if (Cam != null) Cam.transform.localRotation = Quaternion.Euler(pitch, 0f, 0f);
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
        if (Health <= 0f)
        {
            Health = 0f;
            Dead = true;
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
}
