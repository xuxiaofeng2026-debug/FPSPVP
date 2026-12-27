using System.Collections.Generic;
using UnityEngine;

/// <summary>投掷物：破片手雷（爆炸伤害 + 冲击光）与烟雾弹（体积烟雾遮挡视线）。</summary>
public class GrenadeSystem : MonoBehaviour
{
    public int Frags = 3;
    public int Smokes = 2;

    PlayerFPS player;
    float cooldown;
    static readonly List<GameObject> live = new List<GameObject>();

    public void Init(PlayerFPS p)
    {
        player = p;
    }

    public void Throw(bool smoke)
    {
        if (Time.time < cooldown || player == null) return;
        if (smoke ? Smokes <= 0 : Frags <= 0) return;
        if (smoke) Smokes--; else Frags--;
        cooldown = Time.time + 0.7f;

        Vector3 origin = player.Cam.transform.position + player.Cam.transform.forward * 0.8f + Vector3.up * 0.1f;
        Vector3 dir = player.Cam.transform.forward + Vector3.up * 0.18f;

        var go = GameObject.CreatePrimitive(PrimitiveType.Sphere);
        go.name = smoke ? "SmokeGrenade" : "FragGrenade";
        go.transform.position = origin;
        go.transform.localScale = Vector3.one * 0.16f;
        var mat = MeshUtils.Mat(smoke ? new Color(0.35f, 0.42f, 0.33f) : new Color(0.22f, 0.26f, 0.18f));
        var mr = go.GetComponent<MeshRenderer>();
        if (mr != null) mr.sharedMaterial = mat;

        var rb = go.AddComponent<Rigidbody>();
        rb.mass = 0.4f;
        rb.collisionDetectionMode = CollisionDetectionMode.Continuous;
        rb.AddForce(dir.normalized * 17f, ForceMode.VelocityChange);
        rb.AddTorque(Random.insideUnitSphere * 6f, ForceMode.VelocityChange);

        var fuse = go.AddComponent<GrenadeFuse>();
        fuse.Smoke = smoke;
        fuse.Owner = this;
        fuse.Fuse = smoke ? 2.2f : 3.2f;
        live.Add(go);
        if (live.Count > 12)
        {
            var old = live[0];
            live.RemoveAt(0);
            if (old != null) Object.Destroy(old);
        }
    }

    public void Explode(Vector3 pos, bool smoke)
    {
        if (smoke)
        {
            var cloud = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            cloud.name = "SmokeCloud";
            Object.Destroy(cloud.GetComponent<Collider>());
            cloud.transform.position = pos;
            cloud.transform.localScale = Vector3.one * 0.5f;
            var cm = MeshUtils.Mat(new Color(0.72f, 0.72f, 0.70f, 0.55f), MeshUtils.TransparentShaders);
            var cmr = cloud.GetComponent<MeshRenderer>();
            if (cmr != null) { cmr.sharedMaterial = cm; cmr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; }
            var sc = cloud.AddComponent<SmokePuff>();
            sc.Grow = 9f;
            sc.Life = 14f;
            return;
        }

        // 爆炸光
        var light = new GameObject("BlastLight");
        light.transform.position = pos + Vector3.up * 0.5f;
        var l = light.AddComponent<Light>();
        l.type = LightType.Point;
        l.range = 22f;
        l.intensity = 6f;
        l.color = new Color(1f, 0.72f, 0.35f);
        Object.Destroy(light, 0.25f);

        // 火球
        var ball = GameObject.CreatePrimitive(PrimitiveType.Sphere);
        Object.Destroy(ball.GetComponent<Collider>());
        ball.transform.position = pos;
        ball.transform.localScale = Vector3.one * 0.6f;
        var bmr = ball.GetComponent<MeshRenderer>();
        var bmat = MeshUtils.Mat(new Color(1f, 0.62f, 0.22f, 0.8f), MeshUtils.TransparentShaders);
        if (bmr != null) { bmr.sharedMaterial = bmat; bmr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; }
        var puff = ball.AddComponent<SmokePuff>();
        puff.Grow = 5f;
        puff.Life = 0.45f;

        // 伤害判定
        float radius = 9f;
        for (int i = BotAI.All.Count - 1; i >= 0; i--)
        {
            var b = BotAI.All[i];
            if (b == null) continue;
            float d = Vector3.Distance(b.transform.position, pos);
            if (d < radius) b.TakeDamage(Mathf.Lerp(130f, 20f, d / radius), pos, Vector3.up);
        }
        if (player != null)
        {
            float dp = Vector3.Distance(player.transform.position, pos);
            if (dp < radius) player.TakeDamage(Mathf.Lerp(90f, 10f, dp / radius));
        }
    }

    public static void ClearAll()
    {
        foreach (var g in live) if (g != null) Object.Destroy(g);
        live.Clear();
    }
}

public class GrenadeFuse : MonoBehaviour
{
    public float Fuse = 3f;
    public bool Smoke;
    public GrenadeSystem Owner;

    void Update()
    {
        Fuse -= Time.deltaTime;
        if (Fuse <= 0f)
        {
            if (Owner != null) Owner.Explode(transform.position, Smoke);
            Destroy(gameObject);
        }
    }
}

/// <summary>会膨胀淡出的烟雾/火球。</summary>
public class SmokePuff : MonoBehaviour
{
    public float Grow = 6f;
    public float Life = 10f;

    float age;
    Renderer rend;

    void Awake()
    {
        rend = GetComponent<Renderer>();
    }

    void Update()
    {
        age += Time.deltaTime;
        float k = Mathf.Clamp01(age / Life);
        transform.localScale = Vector3.one * (0.6f + Grow * Mathf.Sqrt(k) * 0.85f);
        if (rend != null && rend.sharedMaterial != null && rend.sharedMaterial.HasProperty("_Color"))
        {
            Color c = rend.sharedMaterial.color;
            c.a = Mathf.Lerp(0.75f, 0f, k * k);
            rend.sharedMaterial.color = c;
        }
        if (age >= Life) Destroy(gameObject);
    }
}
