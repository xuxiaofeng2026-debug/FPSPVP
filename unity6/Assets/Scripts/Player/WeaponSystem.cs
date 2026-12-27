using System.Collections;
using UnityEngine;

/// <summary>枪械系统：射线命中判定、后坐力、开火特效、弹道拖尾、换弹、切换武器。</summary>
public class WeaponSystem : MonoBehaviour
{
    public class Gun
    {
        public string Name;
        public float Damage;
        public float RPM;
        public int Mag;
        public int ReserveMax;
        public float Spread;
        public bool Auto;
        public float Recoil;
    }

    public Gun[] Guns;
    public int Current = 0;
    public int InMag;
    public int Reserve;

    PlayerFPS player;
    float nextFireTime;
    bool reloading;
    float reloadEnd;
    Light muzzleLight;
    Transform muzzle;
    LineRenderer tracer;
    float tracerHideAt;

    public float ReloadTime { get { return 2.2f; } }
    public bool IsReloading { get { return reloading; } }
    public Gun CurrentGun { get { return Guns[Current]; } }

    public void Init(PlayerFPS p)
    {
        player = p;
        Guns = new[]
        {
            new Gun { Name = "M416", Damage = 26f, RPM = 690f, Mag = 30, ReserveMax = 150, Spread = 0.7f, Auto = true, Recoil = 1.1f },
            new Gun { Name = "Kar98K", Damage = 92f, RPM = 45f, Mag = 5, ReserveMax = 60, Spread = 0.12f, Auto = false, Recoil = 4.2f }
        };
        InMag = Guns[0].Mag;
        Reserve = Guns[0].ReserveMax;

        // 枪口灯（开火闪光）
        var lgo = new GameObject("MuzzleLight");
        lgo.transform.SetParent(p.Cam.transform, false);
        lgo.transform.localPosition = new Vector3(0.25f, -0.18f, 0.7f);
        muzzleLight = lgo.AddComponent<Light>();
        muzzleLight.type = LightType.Point;
        muzzleLight.range = 12f;
        muzzleLight.intensity = 0f;
        muzzleLight.color = new Color(1f, 0.85f, 0.55f);
        muzzleLight.shadows = LightShadows.None;

        // 准星参考点
        muzzle = lgo.transform;

        // 弹道
        var tgo = new GameObject("Tracer");
        tgo.transform.SetParent(null);
        tracer = tgo.AddComponent<LineRenderer>();
        tracer.material = MeshUtils.Mat(Color.white, MeshUtils.SpriteShaders);
        tracer.startColor = new Color(1f, 0.9f, 0.6f, 0.85f);
        tracer.endColor = new Color(1f, 0.9f, 0.6f, 0f);
        tracer.startWidth = 0.06f;
        tracer.endWidth = 0.02f;
        tracer.positionCount = 2;
        tracer.enabled = false;
    }

    public void Tick(bool fireHeld, bool reloadRequested, bool swapRequested)
    {
        if (reloading && Time.time >= reloadEnd) FinishReload();
        if (swapRequested) Switch();

        if (reloadRequested) StartReload();

        if (fireHeld && Time.time >= nextFireTime && !reloading) Fire();

        if (tracer != null && tracer.enabled && Time.time > tracerHideAt) tracer.enabled = false;
        if (muzzleLight != null && muzzleLight.intensity > 0f)
            muzzleLight.intensity = Mathf.Max(0f, muzzleLight.intensity - Time.deltaTime * 90f);
    }

    void Fire()
    {
        Gun g = CurrentGun;
        if (InMag <= 0)
        {
            StartReload();
            return;
        }

        nextFireTime = Time.time + 60f / Mathf.Max(1f, g.RPM);
        InMag--;

        // 后坐力 + 散布
        player.ApplyRecoil(g.Recoil * Random.Range(0.75f, 1.25f));
        Vector3 dir = player.Cam.transform.forward;
        float spread = g.Spread * 0.012f;
        dir += new Vector3(Random.Range(-spread, spread), Random.Range(-spread, spread), Random.Range(-spread, spread));
        dir.Normalize();

        Vector3 origin = player.Cam.transform.position;
        RaycastHit hit;
        Vector3 endPoint = origin + dir * 600f;
        if (Physics.Raycast(origin, dir, out hit, 600f, ~0, QueryTriggerInteraction.Ignore))
        {
            endPoint = hit.point;
            var bot = hit.collider.GetComponentInParent<BotAI>();
            if (bot != null)
            {
                bot.TakeDamage(g.Damage, hit.point, hit.normal);
                if (HudUI.Instance != null) HudUI.Instance.FlashHitMarker();
            }
            else
            {
                SpawnImpact(hit.point, hit.normal);
            }
        }

        // 弹道拖尾
        if (tracer != null)
        {
            tracer.enabled = true;
            tracer.SetPosition(0, origin + dir * 0.6f + player.Cam.transform.right * 0.15f);
            tracer.SetPosition(1, endPoint);
            tracerHideAt = Time.time + 0.05f;
        }

        if (muzzleLight != null) muzzleLight.intensity = 6f;
        if (HudUI.Instance != null) HudUI.Instance.SyncWeapon(this);
    }

    static void SpawnImpact(Vector3 point, Vector3 normal)
    {
        GameObject go = GameObject.CreatePrimitive(PrimitiveType.Sphere);
        go.name = "Impact";
        Object.Destroy(go.GetComponent<Collider>());
        go.transform.position = point + normal * 0.05f;
        go.transform.localScale = Vector3.one * 0.12f;
        var mr = go.GetComponent<MeshRenderer>();
        var impactMat = MeshUtils.Mat(new Color(0.9f, 0.85f, 0.6f));
        if (impactMat != null) mr.material = impactMat;
        Object.Destroy(go, 1.2f);
    }

    void StartReload()
    {
        Gun g = CurrentGun;
        if (reloading || InMag >= g.Mag || Reserve <= 0) return;
        reloading = true;
        reloadEnd = Time.time + ReloadTime;
        if (HudUI.Instance != null) HudUI.Instance.Toast("换弹中…");
    }

    void FinishReload()
    {
        Gun g = CurrentGun;
        int need = g.Mag - InMag;
        int take = Mathf.Min(need, Reserve);
        InMag += take;
        Reserve -= take;
        reloading = false;
        if (HudUI.Instance != null) HudUI.Instance.SyncWeapon(this);
    }

    void Switch()
    {
        Current = (Current + 1) % Guns.Length;
        InMag = CurrentGun.Mag;
        Reserve = Mathf.Min(Reserve, CurrentGun.ReserveMax);
        if (Reserve <= 0) Reserve = CurrentGun.ReserveMax / 2;
        reloading = false;
        nextFireTime = Time.time + 0.4f;
        if (HudUI.Instance != null) HudUI.Instance.SyncWeapon(this);
    }

    public void AddAmmo(int amount)
    {
        Reserve = Mathf.Min(CurrentGun.ReserveMax, Reserve + amount);
        if (HudUI.Instance != null) HudUI.Instance.SyncWeapon(this);
    }
}
