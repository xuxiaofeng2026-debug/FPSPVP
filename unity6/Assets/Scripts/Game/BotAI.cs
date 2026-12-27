using System.Collections.Generic;
using UnityEngine;

/// <summary>AI 敌人：巡逻、发现玩家、开火、受击死亡。用于单机练枪与大逃杀对局。</summary>
public class BotAI : MonoBehaviour
{
    public static readonly List<BotAI> All = new List<BotAI>();

    public float Health = 100f;
    public PlayerFPS Player;
    public BattleRoyaleManager BR;

    float fireTimer;
    float thinkTimer;
    Vector3 destination;
    float speed = 3.4f;
    bool dead;
    Transform body;
    LineRenderer tracer;
    float tracerHideAt;
    float losTimer;

    public static BotAI Spawn(Vector3 pos, PlayerFPS player, BattleRoyaleManager br, Transform parent)
    {
        var go = new GameObject("Bot");
        go.transform.SetParent(parent, false);
        go.transform.position = pos;

        var col = go.AddComponent<CapsuleCollider>();
        col.height = 1.8f;
        col.radius = 0.4f;
        col.center = new Vector3(0f, 0.9f, 0f);

        var bot = go.AddComponent<BotAI>();
        bot.Player = player;
        bot.BR = br;
        bot.Build();
        return bot;
    }

    void Build()
    {
        var mat = MeshUtils.Mat(new Color(0.35f, 0.30f, 0.26f));
        if (mat != null) mat.color = new Color(0.35f, 0.30f, 0.26f);

        GameObject torso = GameObject.CreatePrimitive(PrimitiveType.Capsule);
        torso.transform.SetParent(transform, false);
        torso.transform.localPosition = new Vector3(0f, 0.95f, 0f);
        torso.transform.localScale = new Vector3(0.8f, 0.9f, 0.8f);
        Object.Destroy(torso.GetComponent<Collider>());
        torso.GetComponent<MeshRenderer>().sharedMaterial = mat;

        GameObject head = GameObject.CreatePrimitive(PrimitiveType.Sphere);
        head.transform.SetParent(transform, false);
        head.transform.localPosition = new Vector3(0f, 1.72f, 0f);
        head.transform.localScale = Vector3.one * 0.42f;
        Object.Destroy(head.GetComponent<Collider>());
        var hm = MeshUtils.Mat(new Color(0.62f, 0.48f, 0.38f));
        if (hm != null) hm.color = new Color(0.62f, 0.48f, 0.38f);
        head.GetComponent<MeshRenderer>().sharedMaterial = hm;

        body = torso.transform;

        var tgo = new GameObject("BotTracer");
        tracer = tgo.AddComponent<LineRenderer>();
        tracer.material = MeshUtils.Mat(Color.white, MeshUtils.SpriteShaders);
        tracer.startColor = new Color(1f, 0.35f, 0.3f, 0.8f);
        tracer.endColor = new Color(1f, 0.35f, 0.3f, 0f);
        tracer.startWidth = 0.05f;
        tracer.endWidth = 0.02f;
        tracer.positionCount = 2;
        tracer.enabled = false;

        All.Add(this);
        PickDestination();
    }

    void PickDestination()
    {
        Vector3 p = transform.position;
        Vector2 off = Random.insideUnitCircle * 120f;
        Vector3 target = new Vector3(
            Mathf.Clamp(p.x + off.x, 400f, ErangelGenerator.MapSize - 400f),
            0f,
            Mathf.Clamp(p.z + off.y, 400f, ErangelGenerator.MapSize - 400f));
        target.y = BR != null && BR.World != null ? BR.World.SampleHeight(target) : 0f;
        destination = target;
    }

    void Update()
    {
        if (dead || Player == null) return;

        if (tracer != null && tracer.enabled && Time.time > tracerHideAt) tracer.enabled = false;

        float dist = Vector3.Distance(transform.position, Player.transform.position);

        thinkTimer -= Time.deltaTime;
        if (thinkTimer <= 0f)
        {
            thinkTimer = Random.Range(0.6f, 1.4f);
            if (dist > 220f || Random.value < 0.15f) PickDestination();
        }

        Vector3 moveTarget = (dist < 130f && !Player.Dead) ? Player.transform.position : destination;
        Vector3 flat = moveTarget - transform.position;
        flat.y = 0f;
        if (flat.magnitude > 2.5f)
        {
            Vector3 dir = flat.normalized;
            Vector3 step = dir * speed * Time.deltaTime;
            Vector3 next = transform.position + step;
            next.y = BR != null && BR.World != null ? BR.World.SampleHeight(next) + 0.05f : next.y;
            transform.position = next;
            transform.rotation = Quaternion.Slerp(transform.rotation, Quaternion.LookRotation(dir), Time.deltaTime * 6f);
        }
        else if (dist < 130f) PickDestination();

        if (dist < 150f && !Player.Dead)
        {
            fireTimer -= Time.deltaTime;
            losTimer -= Time.deltaTime;
            if (fireTimer <= 0f && HasLineOfSight())
            {
                fireTimer = Random.Range(1.0f, 1.8f);
                Shoot(dist);
            }
        }
    }

    bool HasLineOfSight()
    {
        Vector3 eye = transform.position + Vector3.up * 1.6f;
        Vector3 target = Player.Cam.transform.position;
        Vector3 dir = target - eye;
        RaycastHit hit;
        if (Physics.Raycast(eye, dir.normalized, out hit, dir.magnitude - 0.4f, ~0, QueryTriggerInteraction.Ignore))
        {
            return hit.collider.GetComponentInParent<PlayerFPS>() != null;
        }
        return false;
    }

    void Shoot(float dist)
    {
        Vector3 eye = transform.position + Vector3.up * 1.55f;
        Vector3 target = Player.Cam.transform.position + new Vector3(Random.Range(-0.6f, 0.6f), Random.Range(-0.5f, 0.5f), Random.Range(-0.6f, 0.6f));
        if (tracer != null)
        {
            tracer.enabled = true;
            tracer.SetPosition(0, eye);
            tracer.SetPosition(1, target);
            tracerHideAt = Time.time + 0.06f;
        }

        float hitChance = Mathf.Clamp01(0.75f - dist / 260f);
        if (Random.value < hitChance) Player.TakeDamage(Random.Range(7f, 14f));
    }

    public void TakeDamage(float amount, Vector3 point, Vector3 normal)
    {
        if (dead) return;
        Health -= amount;
        if (Health <= 0f) Die(true);
    }

    public void ZoneDamage(float amount)
    {
        if (dead) return;
        Health -= amount;
        if (Health <= 0f) Die(false);
    }

    void Die(bool byPlayer)
    {
        dead = true;
        All.Remove(this);
        if (BR != null) BR.OnBotKilled(byPlayer ? Player : null);
        if (tracer != null) Object.Destroy(tracer.gameObject);
        Object.Destroy(gameObject);
    }

    public static void ClearAll()
    {
        foreach (var b in All.ToArray()) if (b != null) Object.Destroy(b.gameObject);
        All.Clear();
    }
}
