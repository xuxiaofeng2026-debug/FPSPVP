using UnityEngine;

// 玩家：移动 / 视角 / 射击 / 血量
public class PlayerRig : MonoBehaviour
{
    public CharacterController cc;
    public Camera cam;

    public float walkSpeed = 4.6f;
    public float runSpeed = 7.0f;
    public float jumpSpeed = 5.6f;
    public float gravity = 20.0f;

    public float hp = 100f;
    public float hpMax = 100f;
    public float armor = 100f;
    public float armorMax = 100f;

    public int magSize = 30;
    public int mag = 30;
    public int reserve = 240;

    public float fireInterval = 0.105f;
    public float damage = 24f;
    public float range = 140f;

    public float yaw;
    public float pitch;
    public float sensitivity = 0.115f;

    public int kills;
    public int hits;
    public int shots;
    public bool alive = true;

    // 由 GameBoot 每帧写入
    public Vector2 moveInput;
    public bool sprint;
    public bool crouch;

    float vy;
    float nextFire;
    float reloadAt = -1f;
    float recoil;
    float curEye;
    float eyeStand = 1.62f;
    float eyeCrouch = 1.10f;

    public bool Reloading { get { return reloadAt > 0f; } }
    public float ReloadLeft { get { return reloadAt > 0f ? Mathf.Max(0f, reloadAt - Time.time) : 0f; } }

    void Awake()
    {
        curEye = eyeStand;
    }

    public void AddLook(float dx, float dy)
    {
        if (!alive) return;
        yaw += dx * sensitivity;
        // dy 为屏幕向下为正（与 GUI 坐标一致）：向下拖 = 低头
        pitch += dy * sensitivity;
        pitch = Mathf.Clamp(pitch, -85f, 85f);
    }

    public void Jump()
    {
        if (!alive) return;
        if (cc == null) return;
        // 先尝试翻越（矮墙 / 箱子 / 窗台 / 集装箱）
        if (TryMantle()) return;
        if (cc.isGrounded) vy = jumpSpeed;
    }

    // 翻越：正前方 1.1 米内有可站立平面、高度 0.5~2.4 米，且头顶有空间，则直接翻上去
    bool TryMantle()
    {
        if (cam == null) return false;
        Vector3 fwd = cam.transform.forward;
        fwd.y = 0f;
        if (fwd.sqrMagnitude < 0.01f) return false;
        fwd.Normalize();

        Vector3 origin = transform.position + Vector3.up * 0.95f;
        RaycastHit wall;
        if (!Physics.Raycast(origin, fwd, out wall, 1.15f)) return false;
        if (wall.collider != null && wall.collider.GetComponentInParent<PlayerRig>() != null) return false;

        Vector3 probe = wall.point + fwd * 0.42f + Vector3.up * 2.7f;
        RaycastHit land;
        if (!Physics.Raycast(probe, Vector3.down, out land, 3.1f)) return false;

        float rise = land.point.y - transform.position.y;
        if (rise < 0.55f || rise > 2.45f) return false;

        float halfH = cc.height * 0.5f;
        float r = cc.radius * 0.92f;
        Vector3 center = land.point + fwd * 0.25f;
        center.y = land.point.y + halfH + 0.06f;
        if (Physics.CheckCapsule(center + Vector3.up * (halfH - r), center - Vector3.up * (halfH - r), r))
            return false;

        bool wasEnabled = cc.enabled;
        cc.enabled = false;
        transform.position = center;
        cc.enabled = wasEnabled;
        vy = 0f;
        if (GameBoot.I != null) GameBoot.I.OnMantle();
        return true;
    }

    public void Reload()
    {
        if (!alive || Reloading) return;
        if (mag >= magSize || reserve <= 0) return;
        reloadAt = Time.time + 1.85f;
        if (GameBoot.I != null) GameBoot.I.OnReloadStart();
    }

    public void TryFire()
    {
        if (!alive) return;
        if (Reloading) return;
        if (Time.time < nextFire) return;
        if (mag <= 0) { Reload(); return; }

        mag--;
        shots++;
        nextFire = Time.time + fireInterval;

        var t = cam.transform;
        Vector3 dir = t.forward;
        float spread = 0.004f + recoil * 0.0025f;
        dir += t.right * Random.Range(-spread, spread) + t.up * Random.Range(-spread, spread);
        dir.Normalize();

        Vector3 from = muzzle != null ? muzzle.position : t.position + t.forward * 0.35f;
        vmKick = Mathf.Min(vmKick + 0.032f, 0.085f);
        OnFireFx();
        RaycastHit hit;
        if (Physics.Raycast(from, dir, out hit, range))
        {
            var e = hit.collider.GetComponentInParent<Enemy>();
            if (e != null)
            {
                float headY = e.transform.position.y + 1.55f;
                float dmg = hit.point.y >= headY ? damage * 2f : damage;
                e.TakeDamage(dmg);
                hits++;
                if (GameBoot.I != null) GameBoot.I.OnHitMarker();
            }
            Fx.Impact(hit.point, hit.normal);
            Fx.Tracer(from, hit.point, new Color(1f, 0.92f, 0.55f));
        }
        else
        {
            Fx.Tracer(from, from + dir * range, new Color(1f, 0.92f, 0.55f));
        }

        recoil = Mathf.Min(recoil + 0.85f, 5f);
        pitch -= 0.22f + recoil * 0.05f;

        if (GameBoot.I != null) GameBoot.I.OnPlayerShot();
    }

    public void TakeDamage(float dmg)
    {
        if (!alive) return;
        if (armor > 0f)
        {
            float a = Mathf.Min(armor, dmg * 0.6f);
            armor -= a;
            hp -= dmg - a;
        }
        else
        {
            hp -= dmg;
        }
        if (hp <= 0f)
        {
            hp = 0f;
            alive = false;
            if (GameBoot.I != null) GameBoot.I.OnPlayerDead();
        }
        if (GameBoot.I != null) GameBoot.I.OnPlayerHurt(dmg);
    }

    void Update()
    {
        float dt = Time.deltaTime;
        if (dt <= 0f) return;
        AnimVM(dt);

        // 换弹完成
        if (reloadAt > 0f && Time.time >= reloadAt)
        {
            int need = magSize - mag;
            int take = Mathf.Min(need, reserve);
            mag += take;
            reserve -= take;
            reloadAt = -1f;
        }

        recoil = Mathf.Lerp(recoil, 0f, dt * 5f);

        // 视角
        if (cam != null)
        {
            cam.transform.rotation = Quaternion.Euler(pitch, yaw, 0f);
        }

        if (!alive || cc == null) return;

        // 重力
        if (cc.isGrounded && vy < 0f) vy = -2f;
        vy -= gravity * dt;

        Vector3 wish = new Vector3(moveInput.x, 0f, moveInput.y);
        if (wish.sqrMagnitude > 1f) wish.Normalize();
        float spd = sprint ? runSpeed : walkSpeed;
        if (crouch) spd *= 0.55f;

        Vector3 worldMove = Quaternion.Euler(0f, yaw, 0f) * wish * spd;
        cc.Move((worldMove + Vector3.up * vy) * dt);

        // 眼高
        float target = crouch ? eyeCrouch : eyeStand;
        curEye = Mathf.Lerp(curEye, target, dt * 10f);
        if (cam != null)
        {
            Vector3 p = transform.position;
            p.y += curEye;
            cam.transform.position = p;
        }

        // 掉出地图
        if (transform.position.y < -4f)
        {
            if (GameBoot.I != null) GameBoot.I.RespawnPlayer();
        }
    }

    /* ---------------- 第一人称武器模型（枪 + 双手 + 前臂） ---------------- */
    Transform vmRoot;
    Transform muzzle;
    Transform magTrans;
    GameObject _flash;
    bool vmBuilt;
    float vmKick;
    float lastYaw, lastPitch;

    public Transform Muzzle { get { return muzzle; } }

    void BuildVM()
    {
        if (vmBuilt || cam == null) return;
        vmBuilt = true;

        var g = new GameObject("ViewModel");
        vmRoot = g.transform;
        vmRoot.SetParent(cam.transform, false);
        vmRoot.localPosition = new Vector3(0.19f, -0.185f, 0.30f);
        vmRoot.localRotation = Quaternion.Euler(0f, -2.5f, 0f);

        var metal = Tex.M(Tex.Kind.Metal, new Color(0.20f, 0.21f, 0.22f));
        var poly = Tex.M(Tex.Kind.Cloth, new Color(0.13f, 0.14f, 0.14f));
        var poly2 = Tex.M(Tex.Kind.Camo, new Color(0.9f, 0.9f, 0.9f));
        var skin = Tex.M(Tex.Kind.Skin, Color.white);
        var glass = Tex.M(Tex.Kind.Glass, new Color(0.20f, 0.40f, 0.48f));

        Part(vmRoot, new Vector3(0f, 0f, 0.10f), new Vector3(0.052f, 0.086f, 0.30f), metal, "receiver");
        Part(vmRoot, new Vector3(0f, 0.004f, 0.36f), new Vector3(0.048f, 0.062f, 0.26f), poly, "handguard");
        Part(vmRoot, new Vector3(0f, 0.008f, 0.52f), new Vector3(0.024f, 0.024f, 0.09f), metal, "gasblock");
        Cyl(vmRoot, new Vector3(0f, 0.008f, 0.63f), 0.011f, 0.16f, metal, "barrel");
        Cyl(vmRoot, new Vector3(0f, 0.008f, 0.735f), 0.019f, 0.07f, metal, "brake");

        var mag = Part(vmRoot, new Vector3(0f, -0.105f, 0.10f), new Vector3(0.038f, 0.17f, 0.075f), poly2, "mag");
        mag.transform.localRotation = Quaternion.Euler(12f, 0f, 0f);
        magTrans = mag.transform;

        var grip = Part(vmRoot, new Vector3(0f, -0.095f, -0.02f), new Vector3(0.036f, 0.12f, 0.05f), poly, "grip");
        grip.transform.localRotation = Quaternion.Euler(-16f, 0f, 0f);
        Part(vmRoot, new Vector3(0f, -0.004f, -0.16f), new Vector3(0.042f, 0.075f, 0.22f), poly, "stock");
        Part(vmRoot, new Vector3(0f, -0.045f, -0.26f), new Vector3(0.05f, 0.03f, 0.04f), metal, "buttpad");
        Cyl(vmRoot, new Vector3(0f, 0.072f, 0.10f), 0.030f, 0.13f, metal, "optic");
        Cyl(vmRoot, new Vector3(0f, 0.072f, 0.168f), 0.030f, 0.012f, glass, "lens");
        Part(vmRoot, new Vector3(0f, 0.055f, 0.44f), new Vector3(0.012f, 0.05f, 0.012f), metal, "fsight");
        Part(vmRoot, new Vector3(0f, 0.048f, -0.02f), new Vector3(0.016f, 0.028f, 0.03f), metal, "rail");

        var rh = Part(vmRoot, new Vector3(0.005f, -0.055f, -0.03f), new Vector3(0.075f, 0.055f, 0.10f), skin, "rhand");
        rh.transform.localRotation = Quaternion.Euler(-12f, 8f, 0f);
        var ra = Part(vmRoot, new Vector3(0.02f, -0.13f, -0.10f), new Vector3(0.085f, 0.085f, 0.24f), poly2, "rarm");
        ra.transform.localRotation = Quaternion.Euler(-28f, 6f, 0f);
        var lh = Part(vmRoot, new Vector3(-0.012f, -0.035f, 0.34f), new Vector3(0.085f, 0.06f, 0.12f), skin, "lhand");
        lh.transform.localRotation = Quaternion.Euler(6f, -14f, 10f);
        var la = Part(vmRoot, new Vector3(-0.09f, -0.095f, 0.24f), new Vector3(0.09f, 0.09f, 0.26f), poly2, "larm");
        la.transform.localRotation = Quaternion.Euler(8f, 32f, -6f);

        var mz = new GameObject("muzzle").transform;
        mz.SetParent(vmRoot, false);
        mz.localPosition = new Vector3(0f, 0.008f, 0.78f);
        muzzle = mz;

        var flash = GameObject.CreatePrimitive(PrimitiveType.Sphere);
        flash.name = "flash";
        flash.transform.SetParent(mz, false);
        flash.transform.localScale = new Vector3(0.07f, 0.07f, 0.17f);
        var fc = flash.GetComponent<Collider>(); if (fc != null) Object.Destroy(fc);
        var fr = flash.GetComponent<Renderer>();
        var em = new Material(Kit.Lit);
        em.color = new Color(1f, 0.86f, 0.5f);
        if (em.HasProperty("_EmissionColor")) { em.EnableKeyword("_EMISSION"); em.SetColor("_EmissionColor", new Color(3.2f, 2.4f, 1f)); }
        if (fr != null) { fr.sharedMaterial = em; fr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; }
        flash.SetActive(false);
        _flash = flash;
    }

    static GameObject Part(Transform parent, Vector3 pos, Vector3 size, Material m, string n)
    {
        var go = GameObject.CreatePrimitive(PrimitiveType.Cube);
        go.name = n;
        go.transform.SetParent(parent, false);
        go.transform.localPosition = pos;
        go.transform.localScale = size;
        var c = go.GetComponent<Collider>(); if (c != null) Object.Destroy(c);
        var r = go.GetComponent<Renderer>(); if (r != null) { r.sharedMaterial = m; r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; r.receiveShadows = false; }
        return go;
    }

    static GameObject Cyl(Transform parent, Vector3 pos, float radius, float len, Material m, string n)
    {
        var go = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
        go.name = n;
        go.transform.SetParent(parent, false);
        go.transform.localPosition = pos;
        go.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
        go.transform.localScale = new Vector3(radius * 2f, len * 0.5f, radius * 2f);
        var c = go.GetComponent<Collider>(); if (c != null) Object.Destroy(c);
        var rd = go.GetComponent<Renderer>(); if (rd != null) { rd.sharedMaterial = m; rd.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; }
        return go;
    }

    public void OnFireFx()
    {
        if (_flash == null) return;
        _flash.SetActive(true);
        _flash.transform.localRotation = Quaternion.Euler(0f, 0f, Random.Range(0f, 360f));
        CancelInvoke("HideFlash");
        Invoke("HideFlash", 0.045f);
    }

    void HideFlash() { if (_flash != null) _flash.SetActive(false); }

    void AnimVM(float dt)
    {
        if (!vmBuilt) { BuildVM(); if (vmBuilt) { lastYaw = yaw; lastPitch = pitch; } return; }
        if (vmRoot == null) return;

        vmKick = Mathf.Lerp(vmKick, 0f, dt * 9f);

        float bob = Mathf.Sin(Time.time * 9.5f) * 0.006f;
        float bob2 = Mathf.Cos(Time.time * 19f) * 0.004f;
        float spd = moveInput.sqrMagnitude > 0.01f ? (sprint ? 1.6f : 1f) : 0.22f;
        if (crouch) spd *= 0.6f;

        float dy = Mathf.DeltaAngle(lastYaw, yaw);
        float dp = pitch - lastPitch;
        lastYaw = yaw; lastPitch = pitch;

        Vector3 basePos = new Vector3(0.19f, -0.185f, 0.30f);
        basePos.y += bob * spd;
        basePos.x += bob2 * spd;
        basePos.z -= vmKick;
        basePos.y += vmKick * 0.25f;
        vmRoot.localPosition = Vector3.Lerp(vmRoot.localPosition, basePos, dt * 16f);

        Quaternion baseRot = Quaternion.Euler(0f, -2.5f, 0f);
        var sway = Quaternion.Euler(dp * 1.6f, -dy * 1.1f, dy * 0.8f);
        var kick = Quaternion.Euler(-vmKick * 220f, 0f, 0f);
        float reload = 0f;
        if (Reloading)
        {
            float t = 1f - Mathf.Clamp01(ReloadLeft / 1.85f);
            reload = Mathf.Sin(t * Mathf.PI);
        }
        var rl = Quaternion.Euler(reload * 32f, reload * 12f, reload * 18f);
        vmRoot.localRotation = Quaternion.Slerp(vmRoot.localRotation, baseRot * sway * kick * rl, dt * 14f);

        if (magTrans != null)
        {
            float drop = Reloading ? reload * 0.16f : 0f;
            magTrans.localPosition = new Vector3(0f, -0.105f - drop, 0.10f);
        }
    }
}
