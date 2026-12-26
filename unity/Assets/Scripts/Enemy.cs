using UnityEngine;

// 敌人：人形模型（头盔/战术背心/四肢/步枪）+ 行走动画 + 追踪 / 绕圈 / 射击 / 受击
public class Enemy : MonoBehaviour
{
    public float hp = 100f;
    public float speed = 2.6f;
    public float attackRange = 34f;
    public float fireInterval = 1.2f;
    public float damage = 9f;
    public Transform target;
    public bool dead;

    Material uniformMat;
    Color baseColor;
    float nextFire;
    float strafeTimer;
    float strafeDir = 1f;
    float hitFlash;
    CapsuleCollider col;
    Transform head;
    Transform bodyRoot;
    Transform[] legs = new Transform[2];
    Transform[] arms = new Transform[2];
    float walkPhase;
    Vector3 lastPos;
    Material skinMat;

    public static Enemy Spawn(Vector3 pos, Transform parent, Transform target, Color color)
    {
        var go = new GameObject("Enemy");
        go.transform.SetParent(parent, false);
        go.transform.position = pos;

        var e = go.AddComponent<Enemy>();
        e.target = target;
        e.baseColor = color;
        e.lastPos = pos;

        var cc = go.AddComponent<CapsuleCollider>();
        cc.radius = 0.40f;
        cc.height = 1.85f;
        cc.center = new Vector3(0f, 0.95f, 0f);
        e.col = cc;

        // 材质：制服、背心、皮肤、枪、头盔
        e.uniformMat = new Material(Tex.M(Tex.Kind.Camo, color * 1.05f));
        e.skinMat = Tex.M(Tex.Kind.Skin, Color.white);
        var vestMat = new Material(Tex.M(Tex.Kind.Camo, color * 0.72f));
        var bootMat = Tex.M(Tex.Kind.Cloth, new Color(0.12f, 0.12f, 0.12f));
        var gunMat = Tex.M(Tex.Kind.Metal, new Color(0.22f, 0.23f, 0.24f));
        var helmMat = new Material(Tex.M(Tex.Kind.Metal, color * 0.9f));

        var b = new GameObject("body").transform;
        b.SetParent(go.transform, false);
        e.bodyRoot = b;

        // 躯干 / 背心 / 腰带 / 弹匣包 / 背包
        P(b, new Vector3(0f, 1.24f, 0f), new Vector3(0.40f, 0.50f, 0.24f), e.uniformMat, "torso");
        P(b, new Vector3(0f, 1.28f, 0.015f), new Vector3(0.44f, 0.32f, 0.28f), vestMat, "vest");
        P(b, new Vector3(0f, 0.98f, 0f), new Vector3(0.36f, 0.16f, 0.24f), bootMat, "belt");
        P(b, new Vector3(-0.12f, 1.22f, 0.155f), new Vector3(0.10f, 0.10f, 0.05f), vestMat, "pouchL");
        P(b, new Vector3(0.06f, 1.20f, 0.155f), new Vector3(0.10f, 0.10f, 0.05f), vestMat, "pouchR");
        P(b, new Vector3(0f, 1.26f, -0.19f), new Vector3(0.30f, 0.34f, 0.16f), vestMat, "pack");

        // 脖子 / 头 / 头盔 / 护目镜
        P(b, new Vector3(0f, 1.50f, 0f), new Vector3(0.12f, 0.10f, 0.12f), e.skinMat, "neck");
        var hd = P(b, new Vector3(0f, 1.60f, 0f), new Vector3(0.23f, 0.25f, 0.23f), e.skinMat, "head");
        e.head = hd.transform;
        P(b, new Vector3(0f, 1.655f, -0.005f), new Vector3(0.30f, 0.26f, 0.31f), helmMat, "helmet");
        P(b, new Vector3(0f, 1.60f, 0.135f), new Vector3(0.22f, 0.07f, 0.05f), bootMat, "goggles");

        // 手臂（肩部枢轴）
        for (int i = 0; i < 2; i++)
        {
            float sx = (i == 0) ? -0.255f : 0.255f;
            var up = new GameObject(i == 0 ? "armL" : "armR").transform;
            up.SetParent(b, false);
            up.localPosition = new Vector3(sx, 1.42f, 0f);
            P(up, new Vector3(0f, -0.16f, 0f), new Vector3(0.11f, 0.32f, 0.12f), e.uniformMat, "upperArm");
            var fo = new GameObject("foreArm").transform;
            fo.SetParent(up, false);
            fo.localPosition = new Vector3(0f, -0.32f, 0f);
            P(fo, new Vector3(0f, -0.15f, 0f), new Vector3(0.10f, 0.30f, 0.105f), e.uniformMat, "foreArm");
            P(fo, new Vector3(0f, -0.31f, 0f), new Vector3(0.09f, 0.10f, 0.09f), e.skinMat, "hand");
            e.arms[i] = up;
        }

        // 步枪（挂在右前臂）
        var gun = new GameObject("rifle").transform;
        gun.SetParent(e.arms[1].GetChild(0), false);
        gun.localPosition = new Vector3(0f, -0.30f, 0.14f);
        P(gun, new Vector3(0f, 0f, 0f), new Vector3(0.05f, 0.08f, 0.42f), gunMat, "body");
        P(gun, new Vector3(0f, 0.06f, 0.05f), new Vector3(0.035f, 0.04f, 0.14f), gunMat, "optic");
        P(gun, new Vector3(0f, -0.10f, -0.02f), new Vector3(0.035f, 0.14f, 0.06f), gunMat, "mag");

        // 腿（髋部枢轴）
        for (int i = 0; i < 2; i++)
        {
            float sx = (i == 0) ? -0.095f : 0.095f;
            var th = new GameObject(i == 0 ? "legL" : "legR").transform;
            th.SetParent(b, false);
            th.localPosition = new Vector3(sx, 0.92f, 0f);
            P(th, new Vector3(0f, -0.22f, 0f), new Vector3(0.15f, 0.44f, 0.16f), e.uniformMat, "thigh");
            var sh = new GameObject("shin").transform;
            sh.SetParent(th, false);
            sh.localPosition = new Vector3(0f, -0.44f, 0f);
            P(sh, new Vector3(0f, -0.21f, 0f), new Vector3(0.13f, 0.42f, 0.13f), e.uniformMat, "shin");
            P(sh, new Vector3(0f, -0.43f, 0.03f), new Vector3(0.14f, 0.10f, 0.26f), bootMat, "boot");
            e.legs[i] = th;
        }

        return e;
    }

    static GameObject P(Transform parent, Vector3 pos, Vector3 size, Material m, string n)
    {
        var go = GameObject.CreatePrimitive(PrimitiveType.Cube);
        go.name = n;
        go.transform.SetParent(parent, false);
        go.transform.localPosition = pos;
        go.transform.localScale = size;
        var c = go.GetComponent<Collider>(); if (c != null) Object.Destroy(c);
        var r = go.GetComponent<Renderer>(); if (r != null) r.sharedMaterial = m;
        return go;
    }

    public void TakeDamage(float dmg)
    {
        if (dead) return;
        hp -= dmg;
        hitFlash = 1f;
        if (hp <= 0f)
        {
            hp = 0f;
            Die();
        }
    }

    void Die()
    {
        dead = true;
        if (col != null) col.enabled = false;
        if (bodyRoot != null)
        {
            bodyRoot.localRotation = Quaternion.Euler(-78f, Random.Range(-18f, 18f), Random.Range(-14f, 14f));
            bodyRoot.localPosition = new Vector3(0f, -0.35f, 0.2f);
            if (head != null) head.localRotation = Quaternion.Euler(20f, 0f, 25f);
        }
        if (GameBoot.I != null) GameBoot.I.OnEnemyKilled(this);
        Object.Destroy(gameObject, 2.4f);
    }

    void Anim(float dt, float moveSpeed, bool aim)
    {
        if (dead) return;
        float amp = Mathf.Clamp01(moveSpeed / Mathf.Max(0.1f, speed));
        walkPhase += moveSpeed * dt * 3.4f;
        float sw = Mathf.Sin(walkPhase);

        if (legs[0] != null) legs[0].localRotation = Quaternion.Euler(sw * 34f * amp, 0f, 0f);
        if (legs[1] != null) legs[1].localRotation = Quaternion.Euler(-sw * 34f * amp, 0f, 0f);

        float lift = aim ? -74f : -22f;
        if (arms[0] != null) arms[0].localRotation = Quaternion.Euler(lift, -14f, -22f + sw * 3f * amp);
        if (arms[1] != null) arms[1].localRotation = Quaternion.Euler(lift + 4f, 14f + sw * 4f * amp, 26f);

        if (bodyRoot != null)
        {
            bodyRoot.localPosition = new Vector3(0f, Mathf.Abs(sw) * 0.035f * amp, 0f);
            bodyRoot.localRotation = Quaternion.Euler(Mathf.Abs(sw) * 2f * amp, 0f, sw * 1.5f * amp);
        }
    }

    void Update()
    {
        float dt = Time.deltaTime;

        if (hitFlash > 0f)
        {
            hitFlash = Mathf.Max(0f, hitFlash - dt * 4f);
            if (uniformMat != null) uniformMat.color = Color.Lerp(baseColor, new Color(1f, 0.25f, 0.2f), hitFlash);
        }

        if (dead || target == null || dt <= 0f) return;

        Vector3 to = target.position - transform.position;
        to.y = 0f;
        float dist = to.magnitude;
        Vector3 dir = dist > 0.05f ? to / dist : Vector3.forward;

        var look = Quaternion.LookRotation(dir);
        transform.rotation = Quaternion.Slerp(transform.rotation, look, dt * 7f);

        strafeTimer -= dt;
        if (strafeTimer <= 0f)
        {
            strafeTimer = Random.Range(1.1f, 2.4f);
            strafeDir = Random.value > 0.5f ? 1f : -1f;
        }

        Vector3 want;
        if (dist > 14f) want = dir * speed;
        else if (dist < 6f) want = -dir * speed * 0.85f;
        else want = Vector3.Cross(Vector3.up, dir) * strafeDir * speed * 0.9f;

        // 简单避障
        if (want.sqrMagnitude > 0.001f)
        {
            Vector3 wd = want.normalized;
            RaycastHit h;
            if (Physics.SphereCast(transform.position + Vector3.up * 0.9f, 0.45f, wd, out h, 1.4f))
            {
                bool blocked = h.collider.GetComponentInParent<Enemy>() == null
                            && h.collider.GetComponentInParent<PlayerRig>() == null;
                if (blocked)
                    want = Vector3.Cross(Vector3.up, dir) * strafeDir * speed;
            }
        }

        Vector3 np = transform.position + want * dt;
        float lim = World.Half - 10f;
        np.x = Mathf.Clamp(np.x, -lim, lim);
        np.z = Mathf.Clamp(np.z, -lim, lim);

        float gh = World.SampleHeight(np.x, np.z);
        if (gh < 0.5f || Mathf.Abs(gh - transform.position.y) > 1.1f)
        {
            np.x = transform.position.x;
            np.z = transform.position.z;
            gh = transform.position.y;
        }
        np.y = Mathf.Max(gh, -1f);
        float moved = (np - transform.position).magnitude / Mathf.Max(dt, 1e-4f);
        transform.position = np;
        lastPos = np;

        // 射击
        bool aiming = dist <= attackRange;
        if (dist <= attackRange && Time.time >= nextFire)
        {
            Vector3 eye = transform.position + Vector3.up * 1.55f;
            Vector3 aim = target.position + Vector3.up * 1.1f;
            Vector3 d2 = (aim - eye).normalized;
            RaycastHit hit;
            if (Physics.Raycast(eye, d2, out hit, attackRange + 6f))
            {
                if (hit.collider.GetComponentInParent<PlayerRig>() != null)
                {
                    aiming = true;
                    nextFire = Time.time + fireInterval * Random.Range(0.8f, 1.3f);
                    Fx.Tracer(eye, aim + Random.insideUnitSphere * 0.25f, new Color(1f, 0.42f, 0.3f));
                    if (Random.value < 0.62f)
                    {
                        var p = GameBoot.I != null ? GameBoot.I.player : null;
                        if (p != null) p.TakeDamage(damage);
                    }
                }
            }
        }

        Anim(dt, moved, aiming);
    }
}
