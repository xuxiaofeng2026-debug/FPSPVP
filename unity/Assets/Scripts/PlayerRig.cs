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
        pitch -= dy * sensitivity;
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

        Vector3 from = t.position + t.forward * 0.35f;
        RaycastHit hit;
        if (Physics.Raycast(from, dir, out hit, range))
        {
            var e = hit.collider.GetComponentInParent<Enemy>();
            if (e != null)
            {
                float headY = e.transform.position.y + 1.45f;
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
}
