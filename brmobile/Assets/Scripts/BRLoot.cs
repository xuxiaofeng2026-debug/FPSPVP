using System.Collections.Generic;
using UnityEngine;

namespace BR
{
    public class LootItem
    {
        public Vector3 pos;
        public int type;          // 0 武器 1 弹药 2 护甲 3 头盔 4 绷带 5 急救包 6 手雷 7 烟雾弹
        public string key;
        public int amount;
        public int level;
        public bool taken;
        public GameObject vis;
        public float yaw;
        public float bobPhase;
    }

    /// <summary>物资：地面掉落物、可视化 LOD、拾取判定</summary>
    public static class BRLoot
    {
        public static readonly List<LootItem> items = new List<LootItem>();
        static Transform root;
        static float visT, nearT;
        public static int nearIdx = -1;
        static readonly List<WeaponDef> pool = new List<WeaponDef>();

        static readonly int[] weaponWeight = { 20, 16, 16, 14, 10, 10, 12, 6 };  // 对应 Weapons.Defs 顺序

        public static void Init(Transform lootRoot)
        {
            root = lootRoot;
            items.Clear(); nearIdx = -1; visT = 0f; nearT = 0f;
            pool.Clear();
            for (int i = 0; i < Weapons.Defs.Count; i++)
            {
                WeaponDef d = Weapons.Defs[i];
                if (d.slot != 0) continue;
                pool.Add(d);
            }
        }

        public static void SpawnAll()
        {
            Rng.Seed((uint)(31337 + BRGame.matchSeed));
            for (int i = 0; i < World.LootSpots.Count; i++)
            {
                Vector3 p = World.LootSpots[i];
                int n = Rng.Range(1, 3);
                for (int k = 0; k < n; k++)
                {
                    Vector2 off = Rng.Circle(1.5f);
                    float qx = p.x + off.x, qz = p.z + off.y;
                    // 屋内物资点的 y 已经包含地板高度，不能被地面高度覆盖
                    float qy = Mathf.Max(Terrain.Ground(qx, qz) + 0.02f, p.y);
                    SpawnRandom(new Vector3(qx, qy, qz));
                }
            }
        }

        static void SpawnRandom(Vector3 p)
        {
            float r = Rng.Value();
            if (r < 0.34f)
            {
                // 武器
                int total = 0;
                for (int i = 0; i < weaponWeight.Length; i++) total += weaponWeight[i];
                int pick = Rng.Range(0, total);
                int acc = 0;
                for (int i = 0; i < weaponWeight.Length && i < pool.Count; i++)
                {
                    acc += weaponWeight[i];
                    if (pick < acc) { SpawnItem(0, pool[i].key, 1, 0, p); return; }
                }
                SpawnItem(0, pool[0].key, 1, 0, p);
            }
            else if (r < 0.56f)
            {
                int[] amt = { 30, 20, 30 };
                int t = Rng.Range(0, 3);
                SpawnItem(1, t.ToString(), amt[t], 0, p);
            }
            else if (r < 0.64f) SpawnItem(2, null, 1, Rng.Range(1, 4), p);
            else if (r < 0.72f) SpawnItem(3, null, 1, Rng.Range(1, 4), p);
            else if (r < 0.84f) SpawnItem(4, null, 1, 0, p);
            else if (r < 0.89f) SpawnItem(5, null, 1, 0, p);
            else if (r < 0.95f) SpawnItem(6, null, 1, 0, p);
            else SpawnItem(7, null, 1, 0, p);
        }

        public static LootItem SpawnItem(int type, string key, int amount, int level, Vector3 pos)
        {
            LootItem it = new LootItem
            {
                type = type, key = key, amount = amount, level = level,
                pos = new Vector3(pos.x, Mathf.Max(Terrain.Ground(pos.x, pos.z) + 0.03f, pos.y), pos.z),
                yaw = Rng.Range(0f, 360f), bobPhase = Rng.Range(0f, 6f)
            };
            items.Add(it);
            return it;
        }

        public static void SpawnAt(string weaponKey, Vector3 pos)
        {
            Vector2 off = Rng.Circle(0.6f);
            Vector3 p = new Vector3(pos.x + off.x, 0f, pos.z + off.y);
            p.y = Terrain.Ground(p.x, p.z);
            SpawnItem(0, weaponKey, 1, 0, p);
        }

        public static void Update(float dt)
        {
            Vector3 pp = BRPlayer.pos;
            nearT -= dt;
            if (nearT <= 0f)
            {
                nearT = 0.12f;
                int best = -1; float bd = 3.2f * 3.2f;
                for (int i = 0; i < items.Count; i++)
                {
                    LootItem it = items[i];
                    if (it.taken) continue;
                    float dx = it.pos.x - pp.x, dz = it.pos.z - pp.z, dy = it.pos.y - pp.y;
                    if (Mathf.Abs(dy) > 2.2f) continue;
                    float d2 = dx * dx + dz * dz;
                    if (d2 < bd) { bd = d2; best = i; }
                }
                nearIdx = (BRGame.phase == BRGame.Phase.Ground && !BRPlayer.dead) ? best : -1;
            }

            visT -= dt;
            if (visT <= 0f)
            {
                visT = 0.3f;
                int budget = 8;
                for (int i = 0; i < items.Count; i++)
                {
                    LootItem it = items[i];
                    if (it.taken) continue;
                    float dx = it.pos.x - pp.x, dz = it.pos.z - pp.z;
                    float d2 = dx * dx + dz * dz;
                    if (it.vis == null && d2 < 75f * 75f && budget > 0)
                    {
                        it.vis = BuildVis(it);
                        budget--;
                    }
                    else if (it.vis != null && d2 > 95f * 95f)
                    {
                        Object.Destroy(it.vis);
                        it.vis = null;
                    }
                }
            }
        }

        static GameObject BuildVis(LootItem it)
        {
            GameObject go = new GameObject("LootVis");
            go.transform.SetParent(root, false);
            go.transform.position = it.pos;
            go.transform.rotation = Quaternion.Euler(0f, it.yaw, 0f);
            if (it.type == 0)
            {
                WeaponDef def = Weapons.Get(it.key);
                GameObject raw = Models.Spawn("blaster", def.model);
                if (raw != null)
                {
                    Bounds b = Models.BoundsOf(raw);
                    float s = 0.9f / Mathf.Max(Mathf.Max(b.size.z, b.size.x), 0.001f);
                    raw.transform.SetParent(go.transform, false);
                    raw.transform.localScale = Vector3.one * s;
                    raw.transform.localPosition = new Vector3(0f, 0.06f, 0f);
                    raw.transform.localRotation = Quaternion.Euler(0f, 0f, 96f);
                }
            }
            else
            {
                Color col = LootColor(it);
                GameObject cube = GameObject.CreatePrimitive(PrimitiveType.Cube);
                Object.Destroy(cube.GetComponent<Collider>());
                float sz = it.type == 1 ? 0.26f : (it.type == 4 || it.type == 5 ? 0.3f : (it.type >= 6 ? 0.2f : 0.34f));
                cube.transform.SetParent(go.transform, false);
                cube.transform.localScale = new Vector3(sz, it.type == 2 || it.type == 3 ? sz * 0.8f : sz * 0.7f, sz);
                cube.transform.localPosition = new Vector3(0f, sz * 0.4f, 0f);
                cube.GetComponent<Renderer>().sharedMaterial = LootMat(col);
                cube.GetComponent<Renderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            }
            return go;
        }

        static readonly Dictionary<string, Material> visMats = new Dictionary<string, Material>();
        static Material LootMat(Color col)
        {
            string key = ColorUtility.ToHtmlStringRGBA(col);
            Material m;
            if (visMats.TryGetValue(key, out m) && m != null) return m;
            m = new Material(Mats.Lit);
            m.mainTexture = Tex.White;
            m.SetColor("_Color", col);
            visMats[key] = m;
            return m;
        }

        static Color LootColor(LootItem it)
        {
            switch (it.type)
            {
                case 1: return Weapons.AmmoColors[Mathf.Clamp(ParseInt(it.key), 0, 2)] * 0.9f;
                case 2: return C.Hex(0x4C5A3C);
                case 3: return C.Hex(0x3F4A32);
                case 4: return C.Hex(0xE8E3D6);
                case 5: return C.Hex(0xC23B32);
                case 6: return C.Hex(0x4A5A3A);
                case 7: return C.Hex(0x9AA1A6);
                default: return Color.gray;
            }
        }

        static int ParseInt(string s)
        {
            int v = 0;
            if (!string.IsNullOrEmpty(s)) int.TryParse(s, out v);
            return v;
        }

        public static string Label(LootItem it)
        {
            if (it == null) return "";
            switch (it.type)
            {
                case 0:
                    WeaponDef d = Weapons.Get(it.key);
                    return d.name + " " + d.cls;
                case 1:
                    int t = Mathf.Clamp(ParseInt(it.key), 0, 2);
                    return Weapons.AmmoNames[t] + " 子弹 x" + it.amount;
                case 2: return "防弹衣 Lv" + it.level;
                case 3: return "头盔 Lv" + it.level;
                case 4: return "绷带 x1";
                case 5: return "急救包 x1";
                case 6: return "破片手雷 x1";
                case 7: return "烟雾弹 x1";
            }
            return "物资";
        }

        public static void TryPickup()
        {
            if (nearIdx < 0 || nearIdx >= items.Count) return;
            LootItem it = items[nearIdx];
            if (it.taken) return;
            string msg = "";
            switch (it.type)
            {
                case 0:
                {
                    WeaponDef def = Weapons.Get(it.key);
                    int idx;
                    if (def.slot == 0) idx = BRPlayer.slots[0] == null ? 0 : (BRPlayer.slots[1] == null ? 1 : -1);
                    else idx = BRPlayer.slots[2] == null ? 2 : -1;
                    if (idx < 0)
                    {
                        // 没有空位：替换当前武器
                        if (BRPlayer.cur < 0) return;
                        if (BRPlayer.slots[BRPlayer.cur] != null && BRPlayer.slots[BRPlayer.cur].def.slot != def.slot) return;
                        WeaponState old = BRPlayer.slots[BRPlayer.cur];
                        BRPlayer.slots[BRPlayer.cur] = new WeaponState { def = def, ammo = Mathf.RoundToInt(def.magSize) };
                        SpawnAt(old.def.key, BRPlayer.pos);
                        BRPlayer.Select(BRPlayer.cur);
                        msg = "换装 " + def.name;
                    }
                    else
                    {
                        BRPlayer.slots[idx] = new WeaponState { def = def, ammo = Mathf.RoundToInt(def.magSize) };
                        if (BRPlayer.cur < 0) BRPlayer.Select(idx);
                        msg = "拾取 " + def.name;
                    }
                    break;
                }
                case 1:
                {
                    int t = Mathf.Clamp(ParseInt(it.key), 0, 2);
                    int before = BRPlayer.ammo[t];
                    BRPlayer.ammo[t] = Mathf.Min(300, before + it.amount);
                    msg = "+" + (BRPlayer.ammo[t] - before) + " " + Weapons.AmmoNames[t] + " 子弹";
                    break;
                }
                case 2:
                    if (it.level > BRPlayer.armor)
                    {
                        BRPlayer.armor = it.level;
                        BRPlayer.armorHp = 60f + it.level * 45f;
                        msg = "装备 防弹衣 Lv" + it.level;
                    }
                    else msg = "已有更好的防弹衣";
                    break;
                case 3:
                    if (it.level > BRPlayer.helmet)
                    {
                        BRPlayer.helmet = it.level;
                        BRPlayer.helmetHp = 55f + it.level * 40f;
                        msg = "装备 头盔 Lv" + it.level;
                    }
                    else msg = "已有更好的头盔";
                    break;
                case 4:
                    BRPlayer.bandage = Mathf.Min(8, BRPlayer.bandage + 1);
                    msg = "绷带 x" + BRPlayer.bandage;
                    break;
                case 5:
                    BRPlayer.medkit = Mathf.Min(4, BRPlayer.medkit + 1);
                    msg = "急救包 x" + BRPlayer.medkit;
                    break;
                case 6:
                    BRPlayer.grenade = Mathf.Min(2, BRPlayer.grenade + 1);
                    msg = "破片手雷 x" + BRPlayer.grenade;
                    break;
                case 7:
                    BRPlayer.smoke = Mathf.Min(2, BRPlayer.smoke + 1);
                    msg = "烟雾弹 x" + BRPlayer.smoke;
                    break;
            }
            it.taken = true;
            nearIdx = -1;
            if (it.vis != null) { Object.Destroy(it.vis); it.vis = null; }
            Sfx.Play(Sfx.pickup, BRPlayer.pos, 0.4f, Rng.Range(0.95f, 1.08f), false);
            if (msg.Length > 0) BRGame.Toast(msg);
        }
    }
}
