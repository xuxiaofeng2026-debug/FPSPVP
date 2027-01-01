using System.Collections.Generic;
using UnityEngine;

namespace BR
{
    /// <summary>枪械数据定义</summary>
    public class WeaponDef
    {
        public string key, name, model, cls, ammoName, scope;
        public float dmg;            // 单发伤害
        public float rpm;            // 射速
        public float magSize;        // 弹匣容量
        public float reload;         // 换弹时间
        public float spreadHip;      // 腰射散布（度）
        public float spreadAds;      // 开镜散布（度）
        public float recoil;         // 后坐力
        public float range;          // 有效射程
        public float zoom;           // 开镜倍率
        public float headMul;        // 爆头倍率
        public float adsTime;        // 开镜时间
        public float inspectTime;
        public float len;            // 模型归一化长度（米）
        public float sightExtra;     // 瞄具额外高度
        public int pellets;          // 霰弹数
        public int ammoType;         // 0 5.56 / 1 7.62 / 2 9mm
        public int slot;             // 0 主武器 / 1 副武器
        public bool auto;            // 全自动
        public bool bolt;            // 栓动（每发拉栓）
        public float kick;           // 后坐位移幅度
        public float moveMul;        // 持枪移动速度系数
        public float score;          // 机器人评价值（越大越强）
    }

    public static class Weapons
    {
        public static readonly string[] AmmoNames = { "5.56", "7.62", "9mm" };
        public static readonly Color[] AmmoColors = { C.Hex(0xD9C37A), C.Hex(0xC97A4A), C.Hex(0x8FC46B) };
        public static readonly List<WeaponDef> Defs = new List<WeaponDef>();
        static readonly Dictionary<string, WeaponDef> map = new Dictionary<string, WeaponDef>();

        static Weapons()
        {
            Add(new WeaponDef { key = "m416", name = "M416", model = "blaster-p", cls = "突击步枪", ammoName = "5.56", ammoType = 0, dmg = 41f, rpm = 660f, magSize = 30f, reload = 2.1f, spreadHip = 2.4f, spreadAds = 0.45f, recoil = 0.85f, range = 230f, zoom = 1.55f, headMul = 1.9f, adsTime = 0.22f, inspectTime = 1.4f, len = 0.92f, sightExtra = 0.012f, pellets = 1, slot = 0, auto = true, kick = 1f, moveMul = 0.92f, score = 84f });
            Add(new WeaponDef { key = "scar", name = "SCAR-L", model = "blaster-g", cls = "突击步枪", ammoName = "5.56", ammoType = 0, dmg = 43f, rpm = 610f, magSize = 30f, reload = 2.3f, spreadHip = 2.5f, spreadAds = 0.5f, recoil = 0.95f, range = 235f, zoom = 1.55f, headMul = 1.9f, adsTime = 0.23f, inspectTime = 1.4f, len = 0.88f, sightExtra = 0.012f, pellets = 1, slot = 0, auto = true, kick = 1.05f, moveMul = 0.92f, score = 80f });
            Add(new WeaponDef { key = "akm", name = "AKM", model = "blaster-r", cls = "突击步枪", ammoName = "7.62", ammoType = 1, dmg = 49f, rpm = 600f, magSize = 30f, reload = 2.5f, spreadHip = 2.9f, spreadAds = 0.7f, recoil = 1.35f, range = 220f, zoom = 1.55f, headMul = 2.0f, adsTime = 0.24f, inspectTime = 1.5f, len = 0.9f, sightExtra = 0.012f, pellets = 1, slot = 0, auto = true, kick = 1.3f, moveMul = 0.9f, score = 86f });
            Add(new WeaponDef { key = "ump", name = "UMP45", model = "blaster-b", cls = "冲锋枪", ammoName = "9mm", ammoType = 2, dmg = 35f, rpm = 640f, magSize = 25f, reload = 2.1f, spreadHip = 1.9f, spreadAds = 0.55f, recoil = 0.65f, range = 130f, zoom = 1.45f, headMul = 1.6f, adsTime = 0.2f, inspectTime = 1.2f, len = 0.6f, sightExtra = 0.012f, pellets = 1, slot = 0, auto = true, kick = 0.8f, moveMul = 0.96f, score = 60f });
            Add(new WeaponDef { key = "vector", name = "Vector", model = "blaster-i", cls = "冲锋枪", ammoName = "9mm", ammoType = 2, dmg = 31f, rpm = 1050f, magSize = 19f, reload = 1.9f, spreadHip = 1.7f, spreadAds = 0.5f, recoil = 0.5f, range = 110f, zoom = 1.45f, headMul = 1.6f, adsTime = 0.18f, inspectTime = 1.1f, len = 0.56f, sightExtra = 0.012f, pellets = 1, slot = 0, auto = true, kick = 0.65f, moveMul = 0.98f, score = 66f });
            Add(new WeaponDef { key = "s686", name = "S686", model = "blaster-h", cls = "霰弹枪", ammoName = "7.62", ammoType = 1, dmg = 23f, rpm = 190f, magSize = 2f, reload = 2.9f, spreadHip = 4.6f, spreadAds = 3.4f, recoil = 2.2f, range = 48f, zoom = 1.25f, headMul = 1.4f, adsTime = 0.24f, inspectTime = 1.3f, len = 0.74f, sightExtra = 0.01f, pellets = 8, slot = 0, auto = false, kick = 1.8f, moveMul = 0.95f, score = 55f });
            Add(new WeaponDef { key = "m24", name = "M24", model = "blaster-e", cls = "狙击步枪", ammoName = "7.62", ammoType = 1, dmg = 105f, rpm = 44f, magSize = 5f, reload = 3.2f, spreadHip = 4.2f, spreadAds = 0.08f, recoil = 2.4f, range = 460f, zoom = 4.2f, headMul = 2.4f, adsTime = 0.38f, inspectTime = 1.7f, len = 1.18f, sightExtra = 0.045f, pellets = 1, slot = 0, auto = false, bolt = true, kick = 2.0f, moveMul = 0.86f, scope = "scope-large-a", score = 78f });
            Add(new WeaponDef { key = "p92", name = "P92", model = "blaster-k", cls = "手枪", ammoName = "9mm", ammoType = 2, dmg = 35f, rpm = 420f, magSize = 15f, reload = 1.7f, spreadHip = 2.8f, spreadAds = 1.0f, recoil = 0.8f, range = 90f, zoom = 1.3f, headMul = 1.7f, adsTime = 0.18f, inspectTime = 1.0f, len = 0.3f, sightExtra = 0.008f, pellets = 1, slot = 1, auto = false, kick = 0.9f, moveMul = 0.99f, score = 40f });
        }

        static void Add(WeaponDef d)
        {
            Defs.Add(d);
            map[d.key] = d;
        }

        public static WeaponDef Get(string key)
        {
            WeaponDef d;
            return map.TryGetValue(key, out d) ? d : Defs[0];
        }

        public static List<WeaponDef> PrimaryDefs()
        {
            List<WeaponDef> l = new List<WeaponDef>();
            for (int i = 0; i < Defs.Count; i++) if (Defs[i].slot == 0) l.Add(Defs[i]);
            return l;
        }
    }

    /// <summary>枪械视图：拉取的枪械模型 + 可动零件（弹匣/拉机柄）+ 瞄具</summary>
    public class GunView
    {
        public GameObject root;
        public Transform muzzle, magDrop, boltHandle, scopeRoot;
        public float sightY, length, topY;
        public Material partMat;
        bool hasModel;

        public static GunView Build(WeaponDef def)
        {
            GunView g = new GunView();
            g.root = new GameObject("Gun_" + def.key);
            g.length = def.len;

            GameObject raw = Models.Spawn("blaster", def.model);
            if (raw != null)
            {
                g.hasModel = true;
                Models.ApplyMaterials(raw, "blaster");
                Bounds b = Models.BoundsOf(raw);
                // 模型枪口朝 -Z：外层翻转 180°，让枪口指向 +Z（与摄像机/角色前向一致）
                GameObject inner = new GameObject("inner");
                inner.transform.SetParent(g.root.transform, false);
                inner.transform.localRotation = Quaternion.Euler(0f, 180f, 0f);
                float s = def.len / Mathf.Max(b.size.z, 0.0001f);
                inner.transform.localScale = Vector3.one * s;
                raw.transform.SetParent(inner.transform, false);
                raw.transform.localPosition = -b.center;
                g.topY = b.size.y * s * 0.5f;
                g.length = b.size.z * s;
            }
            else
            {
                // 兜底：程序化方块枪
                g.hasModel = false;
                g.topY = 0.09f;
                Material mm = new Material(Mats.Lit);
                mm.mainTexture = Tex.White;
                mm.SetColor("_Color", C.Hex(0x2B3037));
                GameObject body = GameObject.CreatePrimitive(PrimitiveType.Cube);
                Object.Destroy(body.GetComponent<Collider>());
                body.transform.SetParent(g.root.transform, false);
                body.transform.localScale = new Vector3(0.05f, 0.11f, def.len * 0.85f);
                body.transform.localPosition = new Vector3(0f, 0f, def.len * 0.08f);
                body.GetComponent<Renderer>().sharedMaterial = mm;
                GameObject grip = GameObject.CreatePrimitive(PrimitiveType.Cube);
                Object.Destroy(grip.GetComponent<Collider>());
                grip.transform.SetParent(g.root.transform, false);
                grip.transform.localScale = new Vector3(0.045f, 0.14f, 0.06f);
                grip.transform.localPosition = new Vector3(0f, -0.11f, -def.len * 0.1f);
                grip.GetComponent<Renderer>().sharedMaterial = mm;
                g.length = def.len;
            }

            g.muzzle = new GameObject("muzzle").transform;
            g.muzzle.SetParent(g.root.transform, false);
            g.muzzle.localPosition = new Vector3(0f, 0.01f, g.length * 0.5f + 0.02f);

            // 可动零件：弹匣（换弹时下落再推入）
            g.partMat = new Material(Mats.Lit);
            g.partMat.mainTexture = Tex.White;
            g.partMat.SetColor("_Color", C.Hex(0x22262B));
            g.magDrop = MakePart("mag", g.root.transform, new Vector3(0.03f, 0.15f, 0.055f), new Vector3(0f, -0.13f, -0.02f * def.len), g.partMat);
            g.boltHandle = MakePart("bolt", g.root.transform, new Vector3(0.035f, 0.022f, 0.05f), new Vector3(0.042f, g.topY * 0.45f, -0.1f * def.len), g.partMat);

            // 拉取的瞄具模型
            if (!string.IsNullOrEmpty(def.scope))
            {
                GameObject sc = Models.Spawn("blaster", def.scope);
                if (sc != null)
                {
                    Models.ApplyMaterials(sc, "blaster");
                    Bounds sb = Models.BoundsOf(sc);
                    float ss = 0.22f / Mathf.Max(sb.size.z, 0.001f);
                    g.scopeRoot = new GameObject("scope").transform;
                    g.scopeRoot.SetParent(g.root.transform, false);
                    g.scopeRoot.localPosition = new Vector3(0f, g.topY + 0.028f, -0.02f * def.len);
                    sc.transform.SetParent(g.scopeRoot, false);
                    sc.transform.localScale = Vector3.one * ss;
                    sc.transform.localPosition = -sb.center * ss;
                    sc.transform.localRotation = Quaternion.Euler(0f, 180f, 0f);
                    g.sightY = g.topY + 0.028f + 0.03f;
                }
                else g.sightY = g.topY + def.sightExtra;
            }
            else g.sightY = g.topY + def.sightExtra;

            g.magDrop.gameObject.SetActive(false);
            g.boltHandle.gameObject.SetActive(false);
            return g;
        }

        static Transform MakePart(string name, Transform parent, Vector3 size, Vector3 pos, Material mat)
        {
            GameObject go = GameObject.CreatePrimitive(PrimitiveType.Cube);
            go.name = name;
            Object.Destroy(go.GetComponent<Collider>());
            go.transform.SetParent(parent, false);
            go.transform.localScale = size;
            go.transform.localPosition = pos;
            go.GetComponent<Renderer>().sharedMaterial = mat;
            return go.transform;
        }

        public void Destroy()
        {
            if (root != null) Object.Destroy(root);
            if (partMat != null) Object.Destroy(partMat);
        }
    }
}
