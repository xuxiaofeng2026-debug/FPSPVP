using System.Collections.Generic;
using UnityEngine;

namespace BR
{
    public class Bot
    {
        public int id;
        public string name;
        public Vector3 pos, goal;
        public float yaw;
        public float hp = 100f;
        public bool alive = true;
        public int state;            // 0 机上 1 跳伞 2 搜索/跑圈 3 交战 4 死亡
        public float thinkT, stateT, shootCd, lootT, burstT;
        public WeaponDef weapon;
        public int ammo;
        public float skill = 0.7f;   // 枪法 0.45..1.1
        public float jumpAt;         // 起跳时的航线进度
        public float dropT, dropDur;
        public Vector3 dropFrom;
        public float speed;
        public float detectRange = 85f, fireRange = 70f;
        public int kills;
        public int armor, helmet;
        public float lostLosT;
        public GameObject hitGo;
        public CapsuleCollider hitCol;
        public float senseT;
        public bool hasLos;
        public float spreadSeed;
        public float deathT;
    }

    /// <summary>99 名 AI 对手：跳伞、搜物资、跑圈、与玩家交火；远端用抽象交火推进人数</summary>
    public static class BRBots
    {
        public static readonly List<Bot> bots = new List<Bot>();
        static readonly Dictionary<GameObject, Bot> byGo = new Dictionary<GameObject, Bot>();
        static Transform root;
        public const int VisualSlots = 14;
        static CharRig[] slots;
        static Bot[] slotOwner;
        static readonly string[] models = { "character-medium", "character-large", "character-feminine", "character-small" };
        static readonly string[] skins = { "criminal-masculine", "skater-masculine", "skater-feminine", "cyborg-feminine", "adventurer" };
        static readonly string[] nameA = { "孤狼", "夜枭", "铁血", "疾风", "老兵", "黑豹", "红隼", "沙鹰", "幽灵", "猎手", "破晓", "北极星", "雷霆", "荒野", "赤焰", "影刃", "游隼", "磐石", "风暴", "沉舟" };
        static readonly string[] nameB = { "一号", "二号", "三号", "四号", "五号", "六号", "七号", "八号", "九号", "十号" };
        static int frameCounter;
        static float duelT, zoneT, visualT;
        // 各阶段远处交火的淘汰速率（次/秒），让 100 人战局约 8 分钟内自然收束
        static readonly float[] duelRate = { 0.10f, 0.12f, 0.14f, 0.16f, 0.18f, 0.20f, 0.24f, 0.26f };

        public static void Init(Transform parent)
        {
            root = parent;
            slots = new CharRig[VisualSlots];
            slotOwner = new Bot[VisualSlots];
            for (int i = 0; i < VisualSlots; i++)
            {
                slots[i] = CharRig.Create(models[i % models.Length], skins[i % skins.Length], Color.white, parent);
                slots[i].SetVisible(false);
            }
        }

        public static void Reset()
        {
            for (int i = 0; i < bots.Count; i++) if (bots[i].hitGo != null) Object.Destroy(bots[i].hitGo);
            bots.Clear(); byGo.Clear();
            for (int i = 0; i < VisualSlots; i++) slotOwner[i] = null;
            frameCounter = 0; duelT = 0f; zoneT = 0f; visualT = 0f;
        }

        public static void SpawnAll(int count)
        {
            Reset();
            Rng.Seed((uint)(424242 + BRGame.matchSeed));
            string[] prefixes = { "m416", "scar", "akm", "ump", "vector", "s686", "m24", "p92" };
            for (int i = 0; i < count; i++)
            {
                Bot b = new Bot();
                b.id = i;
                b.name = nameA[Rng.Range(0, nameA.Length)] + nameB[Rng.Range(0, nameB.Length)];
                b.jumpAt = Rng.Range(0.16f, 0.68f);
                b.skill = Rng.Range(0.45f, 1.05f);
                b.weapon = Weapons.Get(prefixes[Rng.Range(0, prefixes.Length)]);
                b.ammo = Mathf.RoundToInt(b.weapon.magSize) * 3;
                b.armor = Rng.Range(0, 3);
                b.helmet = Rng.Range(0, 3);
                b.detectRange = Rng.Range(60f, 95f);
                b.fireRange = Rng.Range(45f, 85f);
                b.speed = Rng.Range(3.3f, 4.3f);
                b.pos = Air.start;
                b.goal = new Vector3(Rng.Range(-200f, 200f), 0f, Rng.Range(-200f, 200f));
                b.state = 0;
                b.hitGo = new GameObject("BotHit_" + i);
                b.hitGo.transform.SetParent(root, false);
                b.hitGo.layer = BRPlayer.LayerChar;
                b.hitCol = b.hitGo.AddComponent<CapsuleCollider>();
                b.hitCol.isTrigger = true;
                b.hitCol.radius = 0.38f; b.hitCol.height = 1.72f; b.hitCol.center = new Vector3(0f, 0.86f, 0f);
                b.hitGo.SetActive(false);
                byGo[b.hitGo] = b;
                bots.Add(b);
            }
        }

        public static int AliveCount()
        {
            int n = 0;
            for (int i = 0; i < bots.Count; i++) if (bots[i].alive) n++;
            return n;
        }

        public static Bot FindByCollider(Collider c)
        {
            if (c == null) return null;
            Bot b;
            return byGo.TryGetValue(c.gameObject, out b) ? b : null;
        }

        /// <summary>玩家开枪：附近的 bot 会被枪声吸引</summary>
        public static void OnPlayerShot(Vector3 pos, float radius)
        {
            for (int i = 0; i < bots.Count; i++)
            {
                Bot b = bots[i];
                if (!b.alive || b.state < 2) continue;
                if ((b.pos - pos).sqrMagnitude < radius * radius && b.state != 3)
                {
                    b.senseT = 6f;
                    if (b.state == 2) b.goal = pos + new Vector3(Rng.Range(-14f, 14f), 0f, Rng.Range(-14f, 14f));
                }
            }
        }

        // ------------------------------------------------------------ 主更新
        public static void Update(float dt)
        {
            frameCounter++;
            Vector3 ppos = BRPlayer.pos;
            int n = bots.Count;
            for (int i = 0; i < n; i++)
            {
                if (i % K.BotThink != frameCounter % K.BotThink) continue;
                Bot b = bots[i];
                if (b.hitGo != null && b.state >= 1) b.hitGo.transform.position = b.pos;
                if (!b.alive) { if (b.hitCol != null && b.hitCol.enabled) b.hitCol.enabled = false; continue; }
                Think(b, dt * K.BotThink, ppos);
            }
            UpdateVisuals(dt, ppos);
            UpdateAttrition(dt, ppos);
        }

        static void Think(Bot b, float dt, Vector3 ppos)
        {
            b.stateT += dt;
            if (b.state == 0)
            {
                if (Air.progress >= b.jumpAt)
                {
                        b.state = 1;
                        b.dropFrom = Air.pos + new Vector3(Rng.Range(-40f, 40f), -6f, Rng.Range(-40f, 40f));
                        b.pos = b.dropFrom;
                        // 落点：朝岛内随机点
                        float a = Rng.Range(0f, Mathf.PI * 2f), r = Rng.Range(40f, 300f);
                        float gx = Mathf.Cos(a) * r, gz = Mathf.Sin(a) * r;
                        if (Terrain.Height(gx, gz) < 1.5f) { gx *= 0.6f; gz *= 0.6f; }
                        b.goal = new Vector3(gx, Terrain.Ground(gx, gz), gz);
                        float fall = Mathf.Max(1f, b.dropFrom.y - b.goal.y);
                        b.dropDur = Mathf.Clamp(fall / 46f + 2.2f, 3f, 9f);
                        b.dropT = 0f;
                }
                return;
            }
            if (b.state == 1)
            {
                b.dropT += dt;
                float k = Mathf.Clamp01(b.dropT / b.dropDur);
                Vector3 p = Vector3.Lerp(b.dropFrom, b.goal, Mathf.SmoothStep(0f, 1f, k));
                p.y = Mathf.Lerp(b.dropFrom.y, b.goal.y, k * k);
                b.pos = p;
                b.yaw = M.YawOf(b.goal - b.dropFrom);
                if (k >= 1f)
                {
                    b.state = 2;
                    b.pos = b.goal;
                    b.lootT = Rng.Range(0f, 14f);
                    if (b.hitGo != null) b.hitGo.SetActive(true);
                }
                return;
            }
            if (b.state == 4) return;

            // 跑圈 / 搜索
            b.thinkT -= dt;
            b.shootCd -= dt;
            b.senseT = Mathf.Max(0f, b.senseT - dt);
            float dz = Mathf.Sqrt((b.pos.x - Zone.cx) * (b.pos.x - Zone.cx) + (b.pos.z - Zone.cz) * (b.pos.z - Zone.cz));
            bool outside = dz > Zone.r - 6f;

            // 目标点决策
            if (b.thinkT <= 0f)
            {
                b.thinkT = Rng.Range(2.2f, 4.5f);
                if (outside)
                {
                    Vector2 off = Rng.Circle(Mathf.Max(4f, Zone.nr * 0.55f));
                    b.goal = new Vector3(Zone.nx + off.x, 0f, Zone.nz + off.y);
                }
                else if (b.state == 2)
                {
                    if (b.lootT > 0f && Rng.Chance(0.55f))
                    {
                        // 去最近的物资点
                        Vector3 best = b.goal; float bd = 99999f;
                        for (int i = 0; i < World.LootSpots.Count; i++)
                        {
                            Vector3 s = World.LootSpots[i];
                            float d = (s - b.pos).sqrMagnitude;
                            if (d < bd && d > 9f) { bd = d; best = s; }
                        }
                        b.goal = best;
                        b.lootT -= 5f;
                    }
                    else
                    {
                        Vector2 off = Rng.Circle(Zone.r * 0.7f);
                        b.goal = new Vector3(Zone.cx + off.x, 0f, Zone.cz + off.y);
                    }
                }
                else
                {
                    Vector2 off = Rng.Circle(Zone.r * 0.6f);
                    b.goal = new Vector3(Zone.cx + off.x, 0f, Zone.cz + off.y);
                }
                b.goal.y = Terrain.Ground(b.goal.x, b.goal.z);
            }

            // 交战判定
            bool playerAlive = !BRPlayer.dead && BRGame.phase == BRGame.Phase.Ground;
            float dPlayer = Vector3.Distance(b.pos, ppos);
            bool detect = playerAlive && (dPlayer < b.detectRange || (b.senseT > 0f && dPlayer < 150f));
            if (detect)
            {
                Vector3 eyeB = b.pos + Vector3.up * 1.5f;
                Vector3 eyeP = BRPlayer.eyePos;
                Vector3 d = eyeP - eyeB;
                float len = d.magnitude;
                RaycastHit hit;
                bool blocked = false;
                if (len > 0.1f)
                {
                    blocked = Physics.Raycast(eyeB, d / len, out hit, len - 0.4f, 1 << 0, QueryTriggerInteraction.Ignore);
                    if (!blocked) blocked = FX.BlockedBySmoke(eyeB, eyeP);
                }
                if (!blocked) { b.hasLos = true; b.lostLosT = 0f; }
                else { b.hasLos = false; b.lostLosT += dt; }
            }
            else { b.hasLos = false; b.lostLosT += dt; }

            if (b.hasLos && dPlayer < b.fireRange)
            {
                b.state = 3;
                // 保持 12~35 米距离并横向机动
                if (dPlayer > 34f) b.goal = ppos;
                else if (dPlayer < 11f) b.goal = b.pos + (b.pos - ppos).normalized * 16f + Vector3.Cross(Vector3.up, (ppos - b.pos).normalized) * 8f;
                else b.goal = b.pos + Vector3.Cross(Vector3.up, (ppos - b.pos).normalized) * (b.id % 2 == 0 ? 10f : -10f) + (ppos - b.pos).normalized * 4f;
                b.goal.y = Terrain.Ground(b.goal.x, b.goal.z);
                if (b.shootCd <= 0f) BotShoot(b, dPlayer, ppos);
                b.yaw = M.YawOf(ppos - b.pos);
            }
            else if (b.state == 3 && b.lostLosT > 3f)
            {
                b.state = 2;
                b.thinkT = 0f;
            }

            // 移动
            Vector3 to = b.goal - b.pos; to.y = 0f;
            float dist = to.magnitude;
            if (dist > 1.2f)
            {
                Vector3 dir = to / dist;
                float sp = b.speed * (b.state == 3 ? 0.75f : 1f) * (outside ? 1.25f : 1f);
                Vector3 delta = dir * sp * dt;
                Vector3 np = b.pos + delta;
                np = World.SlideMove(b.pos, delta, 0.4f);
                np.y = Terrain.Ground(np.x, np.z);
                b.pos = np;
                if (b.state != 3) b.yaw = M.AngleDamp(b.yaw, M.YawOf(dir), 6f, dt);
                b.speed = sp;
            }
            else b.speed = 0f;

            // 到点补给
            if (dist <= 1.2f && b.thinkT <= 0.1f && b.lootT > 0f)
            {
                b.lootT = 0f;
                // 有概率换更好的枪
                if (Rng.Chance(0.5f))
                {
                    WeaponDef nd = Weapons.Defs[Rng.Range(0, Weapons.Defs.Count)];
                    if (nd.slot == 0 && nd.score > b.weapon.score) { b.weapon = nd; b.ammo = Mathf.RoundToInt(nd.magSize) * 3; }
                }
                if (Rng.Chance(0.35f)) { b.armor = Mathf.Min(3, b.armor + 1); }
            }
        }

        static void BotShoot(Bot b, float dist, Vector3 ppos)
        {
            b.shootCd = Mathf.Max(0.28f, 60f / b.weapon.rpm) * Rng.Range(1.1f, 2.6f) * (b.weapon.bolt ? 2.4f : 1f);
            Vector3 eyeB = b.pos + Vector3.up * 1.5f;
            Vector3 aim = ppos + Vector3.up * 1.15f;
            Vector3 d = (aim - eyeB).normalized;
            Vector3 muzzle = eyeB + d * 0.6f + Vector3.Cross(Vector3.up, d) * 0.2f;
            // 命中概率：距离越远越低，玩家移动越快越低
            float p = b.skill * Mathf.Clamp01(1.05f - dist / 105f) * 0.55f;
            if (BRPlayer.speedNow > 3.5f) p *= 0.55f;
            bool hit = Rng.Chance(p);
            Vector3 end = hit ? aim : aim + new Vector3(Rng.Range(-1.6f, 1.6f), Rng.Range(-0.8f, 1f), Rng.Range(-1.6f, 1.6f));
            FX.Tracer(muzzle, end, b.weapon.pellets > 1 ? 0.6f : 1f);
            FX.Muzzle(muzzle, d, C.Hex(0xFFC46B));
            Sfx.Play(Sfx.shotRifle, b.pos, 0.32f, Rng.Range(0.9f, 1.1f), true);
            if (hit)
            {
                float dmg = b.weapon.dmg * Rng.Range(0.75f, 1.05f) * (b.weapon.pellets > 1 ? 0.5f : 1f);
                bool head = Rng.Chance(0.12f);
                if (head) dmg *= b.weapon.headMul;
                BRGame.lastAttacker = b.name;
                BRPlayer.Hurt(dmg, b.pos, head);
                if (BRPlayer.dead) b.kills++;
            }
        }

        public static void Hurt(Bot b, float dmg, Vector3 from, bool head, string weaponName, bool byPlayer = true)
        {
            if (!b.alive) return;
            float reduce = b.armor >= 3 ? 0.45f : (b.armor == 2 ? 0.4f : (b.armor == 1 ? 0.3f : 0f));
            if (head) reduce = b.helmet >= 2 ? 0.4f : (b.helmet == 1 ? 0.25f : 0f);
            b.hp -= dmg * (1f - reduce);
            if (byPlayer) BRPlayer.damageDealt += dmg;
            if (b.hp <= 0f)
            {
                b.hp = 0f;
                b.alive = false;
                b.state = 4;
                b.deathT = 0f;
                if (b.hitCol != null) b.hitCol.enabled = false;
                if (byPlayer)
                {
                    BRPlayer.kills++;
                    BRGame.kills++;
                    BRGame.AddFeed("你 使用 " + weaponName + (head ? " 爆头" : "") + " 淘汰了 " + b.name, true);
                }
                else
                {
                    BRGame.AddFeed(b.name + " 被 " + weaponName + " 淘汰", false);
                }
                // 掉落
                if (b.weapon != null) BRLoot.SpawnAt(b.weapon.key, b.pos);
                if (Rng.Chance(0.6f)) BRLoot.SpawnItem(1, null, 1, 0, b.pos + new Vector3(Rng.Range(-0.6f, 0.6f), 0f, Rng.Range(-0.6f, 0.6f)));
            }
        }

        /// <summary>远端 bot 之间的抽象交火 + 圈外伤害</summary>
        static void UpdateAttrition(float dt, Vector3 ppos)
        {
            duelT += dt;
            zoneT += dt;
            if (zoneT >= 1f)
            {
                zoneT -= 1f;
                float dps = Zone.Dps;
                for (int i = 0; i < bots.Count; i++)
                {
                    Bot b = bots[i];
                    if (!b.alive || b.state < 2) continue;
                    if (Zone.Outside(b.pos))
                    {
                        b.hp -= dps * 1.15f;
                        if (b.hp <= 0f)
                        {
                            b.alive = false; b.state = 4;
                            if (b.hitCol != null) b.hitCol.enabled = false;
                            BRGame.AddFeed(b.name + " 被 信号区 淘汰", false);
                        }
                    }
                }
            }
            if (duelT >= 0.55f)
            {
                duelT = 0f;
                int alive = 0;
                for (int i = 0; i < bots.Count; i++) if (bots[i].alive && bots[i].state >= 2) alive++;
                if (alive < 2) return;
                // 每秒期望发生的"远处交火淘汰"次数，随阶段推进加快
                float rate = duelRate[Mathf.Clamp(Zone.phase, 0, duelRate.Length - 1)];
                if (!Rng.Chance(rate * 0.55f)) return;
                float near2 = 170f * 170f, range2 = 75f * 75f;
                for (int t = 0; t < 16; t++)
                {
                    Bot a = bots[Rng.Range(0, bots.Count)];
                    Bot b = bots[Rng.Range(0, bots.Count)];
                    if (a == b || !a.alive || !b.alive || a.state < 2 || b.state < 2) continue;
                    if ((a.pos - b.pos).sqrMagnitude > range2) continue;
                    // 玩家附近的交火交给真实逻辑，远处用抽象结果推进战局
                    if ((a.pos - ppos).sqrMagnitude < near2 || (b.pos - ppos).sqrMagnitude < near2) continue;
                    float sa = a.weapon.score * (0.6f + a.skill) + Rng.Range(0f, 30f);
                    float sb = b.weapon.score * (0.6f + b.skill) + Rng.Range(0f, 30f);
                    Bot lose = sa >= sb ? b : a;
                    Bot win = lose == a ? b : a;
                    lose.alive = false; lose.state = 4; lose.deathT = 0f;
                    if (lose.hitCol != null) lose.hitCol.enabled = false;
                    win.kills++;
                    BRGame.AddFeed(win.name + " 使用 " + win.weapon.name + " 淘汰了 " + lose.name, false);
                    break;
                }
            }
        }

        // ------------------------------------------------------------ 可见的近距离 bot
        static readonly List<Bot> cand = new List<Bot>();
        static readonly List<int> candDist = new List<int>();

        static void UpdateVisuals(float dt, Vector3 ppos)
        {
            visualT -= dt;
            if (visualT <= 0f)
            {
                visualT = 0.22f;
                cand.Clear();
                for (int i = 0; i < bots.Count; i++)
                {
                    Bot b = bots[i];
                    if (!b.alive || b.state < 1) continue;
                    float d2 = (b.pos - ppos).sqrMagnitude;
                    if (d2 > 180f * 180f) continue;
                    b.senseT = Mathf.Max(b.senseT, 0f);
                    // 插入排序保留最近的 VisualSlots 个
                    int di = (int)d2;
                    int at = cand.Count;
                    for (int k = 0; k < cand.Count; k++)
                    {
                        if (di < candDist[k]) { at = k; break; }
                    }
                    if (at < VisualSlots)
                    {
                        cand.Insert(at, b); candDist.Insert(at, di);
                        if (cand.Count > VisualSlots) { cand.RemoveAt(cand.Count - 1); candDist.RemoveAt(cand.Count - 1); }
                    }
                }
                // 回收（阵亡的保留 6 秒尸体）
                for (int s = 0; s < VisualSlots; s++)
                {
                    Bot o = slotOwner[s];
                    if (o == null) continue;
                    if (cand.Contains(o)) continue;
                    if (!o.alive && o.deathT < 6f) continue;
                    slotOwner[s] = null;
                    slots[s].SetVisible(false);
                }
                // 分配
                for (int c = 0; c < cand.Count; c++)
                {
                    Bot b = cand[c];
                    bool has = false;
                    for (int s = 0; s < VisualSlots; s++) if (slotOwner[s] == b) { has = true; break; }
                    if (has) continue;
                    for (int s = 0; s < VisualSlots; s++)
                    {
                        if (slotOwner[s] == null)
                        {
                            slotOwner[s] = b;
                            slots[s].SetVisible(true);
                            break;
                        }
                    }
                }
            }

            for (int s = 0; s < VisualSlots; s++)
            {
                Bot b = slotOwner[s];
                if (b == null) continue;
                CharRig r = slots[s];
                if (!b.alive) b.deathT += dt;
                // AI 逻辑按 5 帧步进，这里对可见模型做位置平滑，避免"跳格"
                Vector3 cur = r.go.transform.position;
                Vector3 tp = b.pos;
                if (b.state == 1 || b.state == 4 || (cur - tp).sqrMagnitude > 36f) cur = tp;
                else cur = Vector3.Lerp(cur, tp, 1f - Mathf.Exp(-16f * dt));
                r.go.transform.position = cur;
                r.go.transform.rotation = Quaternion.Euler(0f, b.yaw * Mathf.Rad2Deg, 0f);
                if (b.state == 1) r.PoseAir(dt, 30f, 1);
                else if (b.state == 4) r.PoseDead();
                else
                {
                    Vector3 gdir = Quaternion.Euler(0f, b.yaw * Mathf.Rad2Deg, 0f) * Vector3.forward;
                    Vector3 gpos = r.ChestPos + gdir * 0.42f + r.go.transform.right * 0.16f;
                    r.PoseGround(dt, b.speed, false, 0f, gpos, gdir, true, false);
                }
            }
        }
    }
}
