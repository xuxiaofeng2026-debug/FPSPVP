using UnityEngine;

// 敌人：追踪 / 绕圈 / 射击 / 受击
public class Enemy : MonoBehaviour
{
    public float hp = 100f;
    public float speed = 2.5f;
    public float attackRange = 34f;
    public float fireInterval = 1.25f;
    public float damage = 8f;
    public Transform target;
    public bool dead;

    Material bodyMat;
    Color baseColor;
    float nextFire;
    float strafeTimer;
    float strafeDir = 1f;
    float hitFlash;
    CapsuleCollider col;
    Transform head;

    public static Enemy Spawn(Vector3 pos, Transform parent, Transform target, Color color)
    {
        var go = new GameObject("Enemy");
        go.transform.SetParent(parent, false);
        go.transform.position = pos;

        var e = go.AddComponent<Enemy>();
        e.target = target;

        var col = go.AddComponent<CapsuleCollider>();
        col.radius = 0.42f;
        col.height = 1.85f;
        col.center = new Vector3(0f, 0.95f, 0f);
        e.col = col;

        e.bodyMat = Kit.Solid(color);
        e.baseColor = color;

        var body = GameObject.CreatePrimitive(PrimitiveType.Capsule);
        body.name = "body";
        body.transform.SetParent(go.transform, false);
        body.transform.localPosition = new Vector3(0f, 0.9f, 0f);
        body.transform.localScale = new Vector3(0.72f, 0.9f, 0.72f);
        var bc = body.GetComponent<Collider>(); if (bc != null) Object.Destroy(bc);
        var br = body.GetComponent<Renderer>(); if (br != null) br.sharedMaterial = e.bodyMat;

        var head = GameObject.CreatePrimitive(PrimitiveType.Sphere);
        head.name = "head";
        head.transform.SetParent(go.transform, false);
        head.transform.localPosition = new Vector3(0f, 1.72f, 0f);
        head.transform.localScale = Vector3.one * 0.42f;
        var hc = head.GetComponent<Collider>(); if (hc != null) Object.Destroy(hc);
        var hr = head.GetComponent<Renderer>(); if (hr != null) hr.sharedMaterial = e.bodyMat;
        e.head = head.transform;

        var gun = GameObject.CreatePrimitive(PrimitiveType.Cube);
        gun.name = "gun";
        gun.transform.SetParent(go.transform, false);
        gun.transform.localPosition = new Vector3(0.3f, 1.12f, 0.42f);
        gun.transform.localScale = new Vector3(0.1f, 0.12f, 0.72f);
        var gc = gun.GetComponent<Collider>(); if (gc != null) Object.Destroy(gc);
        var gr = gun.GetComponent<Renderer>();
        if (gr != null) gr.sharedMaterial = Kit.Solid(new Color(0.18f, 0.19f, 0.2f));

        return e;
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
        if (head != null) head.gameObject.SetActive(false);
        transform.rotation = Quaternion.Euler(80f, transform.eulerAngles.y, 0f);
        if (GameBoot.I != null) GameBoot.I.OnEnemyKilled(this);
        Object.Destroy(gameObject, 1.6f);
    }

    void Update()
    {
        float dt = Time.deltaTime;

        if (hitFlash > 0f)
        {
            hitFlash = Mathf.Max(0f, hitFlash - dt * 5f);
            if (bodyMat != null) bodyMat.color = Color.Lerp(baseColor, Color.red, hitFlash);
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

        Vector3 want = Vector3.zero;
        if (dist > 10f) want = dir * speed;
        else if (dist < 5.5f) want = -dir * speed * 0.8f;
        else want = Vector3.Cross(Vector3.up, dir) * strafeDir * speed * 0.85f;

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
                {
                    want = Vector3.Cross(Vector3.up, dir) * strafeDir * speed;
                }
            }
        }

        Vector3 np = transform.position + want * dt;
        float lim = World.Half - 10f;
        np.x = Mathf.Clamp(np.x, -lim, lim);
        np.z = Mathf.Clamp(np.z, -lim, lim);

        float gh = World.SampleHeight(np.x, np.z);
        if (gh < 0.5f || Mathf.Abs(gh - transform.position.y) > 1.1f)
        {
            // 不下水、不硬爬陡坡
            np.x = transform.position.x;
            np.z = transform.position.z;
            gh = transform.position.y;
        }
        np.y = Mathf.Max(gh, -1f);
        transform.position = np;

        // 射击
        if (dist <= attackRange && Time.time >= nextFire)
        {
            Vector3 eye = transform.position + Vector3.up * 1.55f;
            Vector3 aim = target.position + Vector3.up * 1.1f;
            Vector3 d2 = (aim - eye).normalized;
            RaycastHit hit;
            bool canSee = false;
            if (Physics.Raycast(eye, d2, out hit, attackRange + 6f))
            {
                if (hit.collider.GetComponentInParent<PlayerRig>() != null) canSee = true;
            }
            if (canSee)
            {
                nextFire = Time.time + fireInterval * Random.Range(0.8f, 1.3f);
                Fx.Tracer(eye, aim + Random.insideUnitSphere * 0.25f, new Color(1f, 0.42f, 0.3f));
                float acc = Random.value;
                if (acc < 0.62f)
                {
                    var p = GameBoot.I != null ? GameBoot.I.player : null;
                    if (p != null) p.TakeDamage(damage);
                }
            }
        }
    }
}
