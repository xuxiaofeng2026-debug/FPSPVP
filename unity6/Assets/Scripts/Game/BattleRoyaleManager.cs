using System.Collections.Generic;
using UnityEngine;

/// <summary>大逃杀对局管理：毒圈缩圈、圈外掉血、战利品投放、存活人数、胜负判定。</summary>
public class BattleRoyaleManager : MonoBehaviour
{
    public ErangelGenerator World;
    public PlayerFPS Player;

    public int AliveBots = 0;
    public float CircleRadius = 3200f;
    public Vector2 CircleCenter = new Vector2(4000f, 4000f);
    public float PhaseTimeLeft = 75f;
    public int Phase = 0;
    public bool GameOver = false;
    public string PhaseText = "";

    float[] radii = { 3200f, 2200f, 1400f, 850f, 450f, 200f, 70f };
    float waitTime = 70f;
    float shrinkTime = 35f;
    bool shrinking = false;
    float targetRadius;
    Vector2 targetCenter;

    GameObject zoneWall;
    Transform lootRoot;
    readonly List<Loot> loots = new List<Loot>();
    float lootCheck;

    class Loot
    {
        public GameObject go;
        public int type; // 0 子弹 1 医疗 2 护甲
        public bool taken;
    }

    public void Init(ErangelGenerator world, PlayerFPS player)
    {
        World = world;
        Player = player;
        CircleCenter = new Vector2(4000f, 4000f);
        CircleRadius = radii[0];
        targetRadius = radii[0];
        targetCenter = CircleCenter;

        SpawnBots();
        SpawnLoot();
        BuildZoneWall();
        UpdatePhaseText();
    }

    void SpawnBots()
    {
        int count = 34;
        var root = new GameObject("Bots").transform;
        for (int i = 0; i < count; i++)
        {
            Vector3 poi = World.PoiPositions[Random.Range(0, World.PoiPositions.Length)];
            Vector2 off = Random.insideUnitCircle * 160f;
            Vector3 pos = new Vector3(poi.x + off.x, 0f, poi.z + off.y);
            pos.y = World.SampleHeight(pos) + 0.2f;
            BotAI.Spawn(pos, Player, this, root);
        }
        AliveBots = BotAI.All.Count;
    }

    void SpawnLoot()
    {
        lootRoot = new GameObject("Loot").transform;
        int count = Mathf.Min(140, World.LootPoints.Count);
        for (int i = 0; i < count; i++)
        {
            Vector3 p = World.LootPoints[Random.Range(0, World.LootPoints.Count)];
            int type = Random.value < 0.5f ? 0 : (Random.value < 0.5f ? 1 : 2);
            CreateLoot(p, type);
        }
    }

    void CreateLoot(Vector3 p, int type)
    {
        GameObject go = GameObject.CreatePrimitive(PrimitiveType.Cube);
        go.name = "Loot";
        go.transform.SetParent(lootRoot, false);
        go.transform.position = p;
        go.transform.localScale = Vector3.one * 0.35f;
        var col = go.GetComponent<Collider>();
        col.isTrigger = true;

        var mat = MeshUtils.Mat(Color.white);
        Color lootColor = type == 0 ? new Color(0.9f, 0.8f, 0.25f)
                  : type == 1 ? new Color(0.85f, 0.25f, 0.25f)
                  : new Color(0.25f, 0.5f, 0.9f);
        if (mat != null)
        {
            if (mat.HasProperty("_Color")) mat.color = lootColor;
            if (mat.HasProperty("_EmissionColor"))
            {
                mat.EnableKeyword("_EMISSION");
                mat.SetColor("_EmissionColor", lootColor * 0.4f);
            }
        }
        go.GetComponent<MeshRenderer>().sharedMaterial = mat;

        loots.Add(new Loot { go = go, type = type });
    }

    void BuildZoneWall()
    {
        zoneWall = new GameObject("BlueZone");
        var mf = zoneWall.AddComponent<MeshFilter>();
        var mr = zoneWall.AddComponent<MeshRenderer>();

        Mesh ring = new Mesh();
        int seg = 96;
        Vector3[] verts = new Vector3[seg * 4];
        int[] tris = new int[seg * 6];
        for (int i = 0; i < seg; i++)
        {
            float a0 = i / (float)seg * Mathf.PI * 2f;
            float a1 = (i + 1) / (float)seg * Mathf.PI * 2f;
            Vector3 p0 = new Vector3(Mathf.Cos(a0), 0f, Mathf.Sin(a0));
            Vector3 p1 = new Vector3(Mathf.Cos(a1), 0f, Mathf.Sin(a1));
            verts[i * 4 + 0] = p0;
            verts[i * 4 + 1] = p0 + Vector3.up;
            verts[i * 4 + 2] = p1;
            verts[i * 4 + 3] = p1 + Vector3.up;
            int b = i * 6;
            tris[b + 0] = i * 4 + 0; tris[b + 1] = i * 4 + 1; tris[b + 2] = i * 4 + 2;
            tris[b + 3] = i * 4 + 2; tris[b + 4] = i * 4 + 1; tris[b + 5] = i * 4 + 3;
        }
        ring.vertices = verts;
        ring.triangles = tris;
        ring.RecalculateNormals();
        mf.sharedMesh = ring;

        var tex = MeshUtils.SolidTexture(new Color(0.25f, 0.45f, 1f, 0.28f), 4);
        var mat = MeshUtils.Mat(Color.white, MeshUtils.TransparentShaders);
        if (mat != null) mat.mainTexture = tex;
        mr.sharedMaterial = mat;
        mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        mr.receiveShadows = false;

        UpdateZoneVisual();
    }

    void UpdateZoneVisual()
    {
        if (zoneWall == null) return;
        zoneWall.transform.position = new Vector3(CircleCenter.x, 0f, CircleCenter.y);
        zoneWall.transform.localScale = new Vector3(CircleRadius, 320f, CircleRadius);
    }

    void Update()
    {
        if (GameOver) return;

        // 收缩 / 等待阶段
        PhaseTimeLeft -= Time.deltaTime;
        if (shrinking)
        {
            float k = Mathf.Clamp01(1f - PhaseTimeLeft / shrinkTime);
            CircleRadius = Mathf.Lerp(CircleRadius, targetRadius, Time.deltaTime * 1.6f);
            CircleCenter = Vector2.Lerp(CircleCenter, targetCenter, Time.deltaTime * 1.6f);
            if (PhaseTimeLeft <= 0f)
            {
                shrinking = false;
                CircleRadius = targetRadius;
                CircleCenter = targetCenter;
                PhaseTimeLeft = waitTime;
            }
        }
        else if (PhaseTimeLeft <= 0f)
        {
            Phase++;
            if (Phase >= radii.Length)
            {
                Phase = radii.Length - 1;
                PhaseTimeLeft = 999f;
            }
            else
            {
                targetRadius = radii[Phase];
                float maxOff = Mathf.Max(0f, CircleRadius - targetRadius) * 0.6f;
                targetCenter = CircleCenter + Random.insideUnitCircle * maxOff;
                shrinking = true;
                PhaseTimeLeft = shrinkTime;
            }
        }

        UpdateZoneVisual();
        UpdatePhaseText();

        // 圈外掉血
        float dist = Vector2.Distance(new Vector2(Player.transform.position.x, Player.transform.position.z), CircleCenter);
        if (dist > CircleRadius && !Player.Dead)
            Player.TakeDamage((3f + Phase * 2f) * Time.deltaTime);

        foreach (var b in BotAI.All)
        {
            if (b == null) continue;
            float bd = Vector2.Distance(new Vector2(b.transform.position.x, b.transform.position.z), CircleCenter);
            if (bd > CircleRadius) b.ZoneDamage((4f + Phase * 2f) * Time.deltaTime);
        }

        // 拾取
        lootCheck -= Time.deltaTime;
        if (lootCheck <= 0f)
        {
            lootCheck = 0.25f;
            CheckLoot();
        }
    }

    void CheckLoot()
    {
        Vector3 p = Player.transform.position;
        for (int i = 0; i < loots.Count; i++)
        {
            var l = loots[i];
            if (l.taken || l.go == null) continue;
            if (Vector3.Distance(p, l.go.transform.position) < 2.2f)
            {
                l.taken = true;
                if (l.type == 0)
                {
                    Player.Weapon.AddAmmo(35);
                    if (HudUI.Instance != null) HudUI.Instance.Toast("+35 子弹");
                }
                else if (l.type == 1)
                {
                    Player.Heal(30f);
                    if (HudUI.Instance != null) HudUI.Instance.Toast("+30 生命");
                }
                else
                {
                    Player.Armor = Mathf.Min(100f, Player.Armor + 50f);
                    if (HudUI.Instance != null) HudUI.Instance.Toast("+50 护甲");
                }
                Object.Destroy(l.go);
            }
        }
    }

    void UpdatePhaseText()
    {
        int left = Mathf.Max(0, Mathf.CeilToInt(PhaseTimeLeft));
        PhaseText = shrinking ? ("安全区收缩中 " + left + "s") : ("下次缩圈 " + left + "s");
    }

    public void OnBotKilled(PlayerFPS killer)
    {
        if (GameOver) return;
        AliveBots = Mathf.Max(0, AliveBots - 1);
        if (killer != null)
        {
            killer.Kills++;
            if (HudUI.Instance != null) HudUI.Instance.Toast("淘汰一人 · 击杀 " + killer.Kills);
        }
        if (AliveBots <= 0 && !Player.Dead)
        {
            GameOver = true;
            if (HudUI.Instance != null) HudUI.Instance.ShowEnd(true);
        }
    }
}
