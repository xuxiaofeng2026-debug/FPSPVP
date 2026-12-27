using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// 枪械系统：拆件枪模（第一人称手部视角模型 + 第三人称手持模型）、开镜、后坐力回弹、
/// 换弹动作、枪口火焰、弹壳、曳光弹、命中弹孔、程序化枪声。
/// </summary>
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
        public float Range = 400f;
        public Color Tint = new Color(0.3f, 0.3f, 0.32f);
    }

    public Gun[] Guns;
    public int Current = 0;
    public int InMag;
    public int Reserve;

    public bool ViewmodelVisible;
    public float AimBlend;
    public bool ThirdPerson;

    PlayerFPS player;
    float nextFireTime;
    bool reloading;
    float reloadEnd;
    float kick;
    float kickRot;
    float reloadAnim;
    Transform viewRoot;
    GameObject[] viewModels;
    GameObject[] worldModels;
    Transform[] muzzleNodes;
    Transform muzzleLightT;
    Light muzzleLight;
    GameObject flash;
    LineRenderer tracer;
    float tracerHideAt;
    AudioSource audioSrc;
    AudioClip shotClip, boltClip;
    float fovKick;
    float switchAnim;

    public float ReloadTime { get { return 2.1f; } }
    public bool IsReloading { get { return reloading; } }
    public Gun CurrentGun { get { return Guns[Current]; } }

    public void Init(PlayerFPS p)
    {
        player = p;
        Guns = new[]
        {
            new Gun { Name = "M4A1", Damage = 26f, RPM = 700f, Mag = 30, ReserveMax = 150, Spread = 0.62f, Auto = true, Recoil = 1.05f },
            new Gun { Name = "AK47", Damage = 34f, RPM = 600f, Mag = 30, ReserveMax = 120, Spread = 0.85f, Auto = true, Recoil = 1.55f },
            new Gun { Name = "SCARL", Damage = 25f, RPM = 680f, Mag = 30, ReserveMax = 150, Spread = 0.60f, Auto = true, Recoil = 1.0f },
            new Gun { Name = "GROZA", Damage = 33f, RPM = 640f, Mag = 30, ReserveMax = 120, Spread = 0.80f, Auto = true, Recoil = 1.5f },
            new Gun { Name = "M249", Damage = 20f, RPM = 850f, Mag = 100, ReserveMax = 200, Spread = 0.75f, Auto = true, Recoil = 1.3f },
            new Gun { Name = "MiniUzi", Damage = 18f, RPM = 900f, Mag = 32, ReserveMax = 120, Spread = 0.55f, Auto = true, Recoil = 0.65f },
            new Gun { Name = "M14", Damage = 28f, RPM = 520f, Mag = 20, ReserveMax = 100, Spread = 0.45f, Auto = true, Recoil = 1.35f },
            new Gun { Name = "G36", Damage = 25f, RPM = 720f, Mag = 30, ReserveMax = 150, Spread = 0.58f, Auto = true, Recoil = 0.95f },
            new Gun { Name = "AN94", Damage = 30f, RPM = 660f, Mag = 30, ReserveMax = 120, Spread = 0.70f, Auto = true, Recoil = 1.25f },
            new Gun { Name = "AWM", Damage = 100f, RPM = 40f, Mag = 5, ReserveMax = 40, Spread = 0.08f, Auto = false, Recoil = 4.6f, Range = 800f },
            new Gun { Name = "KAR98K", Damage = 96f, RPM = 42f, Mag = 5, ReserveMax = 40, Spread = 0.1f, Auto = false, Recoil = 4.4f, Range = 800f },
            new Gun { Name = "M24", Damage = 92f, RPM = 44f, Mag = 5, ReserveMax = 40, Spread = 0.1f, Auto = false, Recoil = 4.2f, Range = 800f },
            new Gun { Name = "M82B", Damage = 98f, RPM = 35f, Mag = 5, ReserveMax = 30, Spread = 0.12f, Auto = false, Recoil = 5.0f, Range = 900f },
            new Gun { Name = "M1014", Damage = 68f, RPM = 180f, Mag = 6, ReserveMax = 24, Spread = 2.2f, Auto = false, Recoil = 3.6f },
            new Gun { Name = "DesertEagle", Damage = 55f, RPM = 160f, Mag = 7, ReserveMax = 35, Spread = 0.35f, Auto = false, Recoil = 2.4f },
            new Gun { Name = "M9", Damage = 24f, RPM = 220f, Mag = 12, ReserveMax = 48, Spread = 0.30f, Auto = false, Recoil = 1.1f }
        };
        InMag = Guns[0].Mag;
        Reserve = Guns[0].ReserveMax;

        BuildViewmodels();
        BuildAudio();

        // 枪口灯
        var lgo = new GameObject("MuzzleLight");
        lgo.transform.SetParent(p.Cam.transform, false);
        lgo.transform.localPosition = new Vector3(0.2f, -0.12f, 0.85f);
        muzzleLight = lgo.AddComponent<Light>();
        muzzleLight.type = LightType.Point;
        muzzleLight.range = 16f;
        muzzleLight.intensity = 0f;
        muzzleLight.color = new Color(1f, 0.82f, 0.5f);
        muzzleLight.shadows = LightShadows.None;
        muzzleLightT = lgo.transform;

        // 枪口火焰（十字面片 + 亮色）
        flash = new GameObject("MuzzleFlash");
        flash.transform.SetParent(p.Cam.transform, false);
        flash.transform.localPosition = new Vector3(0.2f, -0.12f, 0.9f);
        var mf = flash.AddComponent<MeshFilter>();
        var mr = flash.AddComponent<MeshRenderer>();
        Mesh m = new Mesh();
        Vector3[] v = { new Vector3(-0.14f,0f,0f), new Vector3(0.14f,0f,0f), new Vector3(0f,0.14f,0f), new Vector3(0f,-0.14f,0f), new Vector3(0f,0f,0.3f) };
        int[] t = { 0,1,4, 2,3,4, 0,3,4, 1,2,4 };
        m.vertices = v; m.triangles = t; m.RecalculateNormals();
        mf.sharedMesh = m;
        var fmat = MeshUtils.Mat(new Color(1f, 0.85f, 0.45f), MeshUtils.TransparentShaders);
        mr.sharedMaterial = fmat;
        mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        flash.SetActive(false);

        // 曳光弹
        var tgo = new GameObject("Tracer");
        tracer = tgo.AddComponent<LineRenderer>();
        tracer.material = MeshUtils.Mat(new Color(1f, 0.85f, 0.5f), MeshUtils.SpriteShaders);
        tracer.startColor = new Color(1f, 0.85f, 0.5f, 0.9f);
        tracer.endColor = new Color(1f, 0.85f, 0.5f, 0f);
        tracer.startWidth = 0.05f;
        tracer.endWidth = 0.015f;
        tracer.positionCount = 2;
        tracer.enabled = false;
    }

    void BuildViewmodels()
    {
        viewRoot = new GameObject("Viewmodel").transform;
        viewRoot.SetParent(player.Cam.transform, false);
        viewRoot.localPosition = new Vector3(0.23f, -0.19f, 0.40f);

        viewModels = new GameObject[Guns.Length];
        worldModels = new GameObject[Guns.Length];
        muzzleNodes = new Transform[Guns.Length];

        for (int i = 0; i < Guns.Length; i++)
        {
            Transform mz, sg;
            var go = WeaponModels.Build(Guns[i].Name, out mz, out sg);
            go.transform.SetParent(viewRoot, false);
            go.transform.localPosition = Vector3.zero;
            go.transform.localRotation = Quaternion.identity;
            AddHands(go.transform);
            go.SetActive(i == Current);
            viewModels[i] = go;
            muzzleNodes[i] = mz;

            Transform mz2, sg2;
            var wgo = WeaponModels.Build(Guns[i].Name, out mz2, out sg2);
            wgo.transform.localScale = Vector3.one * 1.0f;
            wgo.SetActive(false);
            worldModels[i] = wgo;
        }

        AttachWorldGun();
    }

    void AddHands(Transform gunRoot)
    {
        var sleeve = Art.ClothColor(new Color(0.34f, 0.36f, 0.28f));
        var glove = Art.ClothColor(new Color(0.20f, 0.21f, 0.18f));
        // 右手握把
        var r = GameObject.CreatePrimitive(PrimitiveType.Cube);
        Object.Destroy(r.GetComponent<Collider>());
        r.name = "HandR";
        r.transform.SetParent(gunRoot, false);
        r.transform.localPosition = new Vector3(0.01f, -0.12f, -0.10f);
        r.transform.localRotation = Quaternion.Euler(10f, 0f, 0f);
        r.transform.localScale = new Vector3(0.075f, 0.10f, 0.09f);
        r.GetComponent<MeshRenderer>().sharedMaterial = glove;
        var ra = GameObject.CreatePrimitive(PrimitiveType.Capsule);
        Object.Destroy(ra.GetComponent<Collider>());
        ra.name = "ForearmR";
        ra.transform.SetParent(gunRoot, false);
        ra.transform.localPosition = new Vector3(0.06f, -0.26f, -0.22f);
        ra.transform.localRotation = Quaternion.Euler(62f, -14f, 0f);
        ra.transform.localScale = new Vector3(0.10f, 0.18f, 0.10f);
        ra.GetComponent<MeshRenderer>().sharedMaterial = sleeve;

        // 左手护木
        var l = GameObject.CreatePrimitive(PrimitiveType.Cube);
        Object.Destroy(l.GetComponent<Collider>());
        l.name = "HandL";
        l.transform.SetParent(gunRoot, false);
        l.transform.localPosition = new Vector3(-0.02f, -0.06f, 0.30f);
        l.transform.localRotation = Quaternion.Euler(-18f, 0f, 0f);
        l.transform.localScale = new Vector3(0.08f, 0.09f, 0.11f);
        l.GetComponent<MeshRenderer>().sharedMaterial = glove;
        var la = GameObject.CreatePrimitive(PrimitiveType.Capsule);
        Object.Destroy(la.GetComponent<Collider>());
        la.name = "ForearmL";
        la.transform.SetParent(gunRoot, false);
        la.transform.localPosition = new Vector3(-0.10f, -0.22f, 0.18f);
        la.transform.localRotation = Quaternion.Euler(58f, 24f, 0f);
        la.transform.localScale = new Vector3(0.10f, 0.19f, 0.10f);
        la.GetComponent<MeshRenderer>().sharedMaterial = sleeve;
    }

    void AttachWorldGun()
    {
        for (int i = 0; i < worldModels.Length; i++)
        {
            if (worldModels[i] == null) continue;
            if (player.Body != null && player.Body.GunSocket != null)
            {
                worldModels[i].transform.SetParent(player.Body.GunSocket, false);
                worldModels[i].transform.localPosition = new Vector3(0f, -0.05f, 0.04f);
                worldModels[i].transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
            }
            worldModels[i].SetActive(i == Current);
        }
    }

    void BuildAudio()
    {
        audioSrc = gameObject.AddComponent<AudioSource>();
        audioSrc.spatialBlend = 0f;
        audioSrc.volume = 0.5f;
        shotClip = MakeShotClip();
        boltClip = MakeBoltClip();
    }

    static AudioClip MakeShotClip()
    {
        int sr = 22050, len = 4410;
        float[] data = new float[len];
        var rnd = new System.Random(7);
        for (int i = 0; i < len; i++)
        {
            float t = i / (float)sr;
            float env = Mathf.Exp(-t * 30f);
            float noise = (float)(rnd.NextDouble() * 2.0 - 1.0);
            float body = Mathf.Sin(t * 140f) * 0.5f + Mathf.Sin(t * 62f) * 0.4f;
            data[i] = (noise * 0.7f + body * 0.5f) * env;
        }
        var clip = AudioClip.Create("shot", len, 1, sr, false);
        clip.SetData(data, 0);
        return clip;
    }

    static AudioClip MakeBoltClip()
    {
        int sr = 22050, len = 3000;
        float[] data = new float[len];
        var rnd = new System.Random(11);
        for (int i = 0; i < len; i++)
        {
            float t = i / (float)sr;
            float click = (i == 300 || i == 1200 || i == 1900) ? 1f : 0f;
            float env = Mathf.Exp(-t * 24f);
            data[i] = ((float)rnd.NextDouble() * 0.3f + click) * env * 0.6f;
        }
        var clip = AudioClip.Create("bolt", len, 1, sr, false);
        clip.SetData(data, 0);
        return clip;
    }

    public void Tick(bool fireHeld, bool aimHeld, bool reloadRequested, bool swapRequested, float dt)
    {
        if (reloading && Time.time >= reloadEnd) FinishReload();
        if (swapRequested && !reloading) Switch();
        if (reloadRequested) StartReload();

        if (fireHeld && Time.time >= nextFireTime && !reloading)
        {
            if (CurrentGun.Auto) Fire();
            else if (!fireLatch) { Fire(); fireLatch = true; }
        }
        if (!fireHeld) fireLatch = false;

        if (tracer != null && tracer.enabled && Time.time > tracerHideAt) tracer.enabled = false;
        if (muzzleLight != null && muzzleLight.intensity > 0f)
            muzzleLight.intensity = Mathf.Max(0f, muzzleLight.intensity - dt * 120f);
        if (flash != null && flash.activeSelf && Time.time > tracerHideAt) flash.SetActive(false);

        // 后坐力回弹
        kick = Mathf.Lerp(kick, 0f, dt * 10f);
        kickRot = Mathf.Lerp(kickRot, 0f, dt * 9f);
        fovKick = Mathf.Lerp(fovKick, 0f, dt * 8f);
        switchAnim = Mathf.Lerp(switchAnim, 0f, dt * 8f);

        // 换弹动作进度
        if (reloading)
        {
            float t = 1f - Mathf.Clamp01((reloadEnd - Time.time) / ReloadTime);
            reloadAnim = Mathf.Sin(t * Mathf.PI);
        }
        else reloadAnim = Mathf.Lerp(reloadAnim, 0f, dt * 10f);

        AnimateViewmodel(aimHeld, dt);
    }

    bool fireLatch;

    public void ForceView(bool visible)
    {
        ViewmodelVisible = visible;
        if (viewRoot == null) return;
        for (int i = 0; i < viewModels.Length; i++)
        {
            if (viewModels[i] == null) continue;
            bool on = visible && !ThirdPerson && i == Current;
            if (viewModels[i].activeSelf != on) viewModels[i].SetActive(on);
        }
        for (int i = 0; i < worldModels.Length; i++)
        {
            if (worldModels[i] == null) continue;
            bool on = ThirdPerson && i == Current;
            if (worldModels[i].activeSelf != on) worldModels[i].SetActive(on);
        }
    }

    void AnimateViewmodel(bool aimHeld, float dt)
    {
        if (viewRoot == null) return;
        AimBlend = Mathf.MoveTowards(AimBlend, aimHeld ? 1f : 0f, dt * 7f);

        Vector3 hip = new Vector3(0.23f, -0.19f, 0.40f);
        Vector3 ads = new Vector3(0.0f, -0.115f, 0.30f);
        Vector3 pos = Vector3.Lerp(hip, ads, AimBlend);
        pos += new Vector3(0f, -0.12f * reloadAnim, -0.06f * reloadAnim);
        pos += new Vector3(0f, 0.02f * Mathf.Sin(Time.time * 2f), -kick * 0.09f);
        pos += new Vector3(0f, -0.30f * switchAnim, 0f);

        Quaternion rot = Quaternion.Euler(
            -kickRot * 3.2f + 26f * reloadAnim + 40f * switchAnim,
            2.2f * (1f - AimBlend) + 14f * reloadAnim,
            -1.6f * (1f - AimBlend));

        viewRoot.localPosition = Vector3.Lerp(viewRoot.localPosition, pos, dt * 18f);
        viewRoot.localRotation = Quaternion.Slerp(viewRoot.localRotation, rot, dt * 16f);

        bool show = ViewmodelVisible && !ThirdPerson;
        for (int i = 0; i < viewModels.Length; i++)
        {
            if (viewModels[i] == null) continue;
            bool on = show && i == Current;
            if (viewModels[i].activeSelf != on) viewModels[i].SetActive(on);
        }
        for (int i = 0; i < worldModels.Length; i++)
        {
            if (worldModels[i] == null) continue;
            bool on = ThirdPerson && i == Current;
            if (worldModels[i].activeSelf != on) worldModels[i].SetActive(on);
        }
    }

    void Fire()
    {
        Gun g = CurrentGun;
        if (InMag <= 0)
        {
            StartReload();
            NextFire();
            return;
        }

        InMag--;
        NextFire();
        kick = 1f;
        kickRot = g.Recoil * Random.Range(0.85f, 1.2f);
        fovKick = 2.5f;

        player.ApplyRecoil(g.Recoil * Random.Range(0.8f, 1.15f));

        Vector3 dir = player.Cam.transform.forward;
        float spread = g.Spread * 0.010f * (1f - AimBlend * 0.55f);
        dir += player.Cam.transform.right * Random.Range(-spread, spread)
             + player.Cam.transform.up * Random.Range(-spread, spread);
        dir.Normalize();

        Vector3 origin = player.Cam.transform.position;

        // 联机模式：命中判定交给 NGO 服务器，本地只做枪口/曳光手感表现。
        if (COVEPVP.Net.NetworkBootstrap.IsOnline && COVEPVP.Net.NetPlayer.Local != null)
        {
            COVEPVP.Net.NetPlayer.Local.RequestFire(origin, dir, Current);
            ShowMuzzleTracer(origin, origin + dir * g.Range);
            if (audioSrc != null && shotClip != null) audioSrc.PlayOneShot(shotClip, 0.85f);
            if (HudUI.Instance != null) HudUI.Instance.SyncWeapon(this);
            return;
        }

        Vector3 end = origin + dir * g.Range;
        RaycastHit hit;
        if (Physics.Raycast(origin, dir, out hit, g.Range, ~0, QueryTriggerInteraction.Ignore))
        {
            end = hit.point;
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

        ShowMuzzleTracer(origin, end);
        if (audioSrc != null && shotClip != null) audioSrc.PlayOneShot(shotClip, 0.85f);

        if (HudUI.Instance != null) HudUI.Instance.SyncWeapon(this);
    }

    /// <summary>本地枪口闪光、点光与曳光拖尾（联机/单机共用，纯表现层）。</summary>
    void ShowMuzzleTracer(Vector3 origin, Vector3 end)
    {
        if (flash != null)
        {
            flash.SetActive(true);
            flash.transform.localRotation = Quaternion.Euler(0f, 0f, Random.Range(0f, 360f));
        }
        if (muzzleLight != null) muzzleLight.intensity = 2.4f;

        if (tracer != null)
        {
            tracer.enabled = true;
            Vector3 from = origin + player.Cam.transform.forward * 0.6f
                         + player.Cam.transform.right * 0.18f - player.Cam.transform.up * 0.12f;
            tracer.SetPosition(0, from);
            tracer.SetPosition(1, end);
            tracerHideAt = Time.time + 0.05f;
        }
    }

    void NextFire()
    {
        nextFireTime = Time.time + 60f / Mathf.Max(1f, CurrentGun.RPM);
    }

    static List<GameObject> decals = new List<GameObject>();

    void SpawnImpact(Vector3 point, Vector3 normal)
    {
        var go = GameObject.CreatePrimitive(PrimitiveType.Quad);
        Object.Destroy(go.GetComponent<Collider>());
        go.name = "Impact";
        go.transform.position = point + normal * 0.01f;
        go.transform.rotation = Quaternion.LookRotation(-normal);
        go.transform.localScale = Vector3.one * 0.16f;
        var mr = go.GetComponent<MeshRenderer>();
        var m = MeshUtils.Mat(new Color(0.08f, 0.07f, 0.06f, 0.9f), MeshUtils.SpriteShaders);
        if (m != null) { m.mainTexture = MeshUtils.CircleSprite().texture; mr.sharedMaterial = m; }
        decals.Add(go);
        if (decals.Count > 40)
        {
            Destroy(decals[0]);
            decals.RemoveAt(0);
        }
    }

    public void AddAmmo(int amount)
    {
        if (amount <= 0) return;
        Reserve = Mathf.Min(CurrentGun.ReserveMax, Reserve + amount);
        if (HudUI.Instance != null) HudUI.Instance.SyncWeapon(this);
    }

    /// <summary>重生时回满当前弹匣与备弹，切回主武器。</summary>
    public void ResetAmmo()
    {
        Current = 0;
        InMag = CurrentGun.Mag;
        Reserve = CurrentGun.ReserveMax;
        if (HudUI.Instance != null) HudUI.Instance.SyncWeapon(this);
    }

    public void StartReload()
    {
        if (reloading) return;
        if (InMag >= CurrentGun.Mag || Reserve <= 0) return;
        reloading = true;
        reloadEnd = Time.time + ReloadTime;
        if (audioSrc != null && boltClip != null) audioSrc.PlayOneShot(boltClip, 0.7f);
    }

    void FinishReload()
    {
        reloading = false;
        int need = CurrentGun.Mag - InMag;
        int take = Mathf.Min(need, Reserve);
        InMag += take;
        Reserve -= take;
        if (HudUI.Instance != null) HudUI.Instance.SyncWeapon(this);
    }

    void Switch()
    {
        viewModels[Current].SetActive(false);
        if (worldModels[Current] != null) worldModels[Current].SetActive(false);
        Current = (Current + 1) % Guns.Length;
        InMag = Guns[Current].Mag;
        Reserve = Mathf.Max(Reserve, Guns[Current].Mag * 2);
        switchAnim = 1f;
        reloading = false;
        if (HudUI.Instance != null) HudUI.Instance.SyncWeapon(this);
    }
}
