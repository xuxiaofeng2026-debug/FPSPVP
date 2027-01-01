using System.Collections.Generic;
using UnityEngine;

namespace BR
{
    public enum ItemKind { Weapon, Ammo, Helmet, Vest, Backpack, Medkit, Bandage, Drink, Grenade, Smoke }

    public class ItemDef
    {
        public string id;
        public string name;
        public ItemKind kind;
        public WeaponDef weapon;     // kind == Weapon
        public Caliber caliber;      // kind == Ammo
        public int count = 1;        // 单次拾取数量
        public int level = 1;        // 头盔/背心/背包等级 1-3
        public Color tint = Color.gray;
        public string modelId;       // 可选的 CC0 外部模型 id
    }

    public static class ItemDB
    {
        public static readonly List<ItemDef> All = new List<ItemDef>();
        static readonly Dictionary<string, ItemDef> ById = new Dictionary<string, ItemDef>();

        static ItemDB()
        {
            // ---- 枪械 ----
            foreach (var w in WeaponDB.All)
            {
                Add(new ItemDef
                {
                    id = w.id, name = w.name, kind = ItemKind.Weapon, weapon = w, count = 1,
                    tint = new Color(0.75f, 0.72f, 0.66f)
                });
            }

            // ---- 弹药 ----
            Add(new ItemDef { id = "ammo556", name = "5.56mm 子弹", kind = ItemKind.Ammo, caliber = Caliber.Ammo556, count = 30, tint = new Color(0.80f, 0.65f, 0.30f), modelId = "ammo_box" });
            Add(new ItemDef { id = "ammo762", name = "7.62mm 子弹", kind = ItemKind.Ammo, caliber = Caliber.Ammo762, count = 30, tint = new Color(0.70f, 0.55f, 0.25f), modelId = "ammo_box" });
            Add(new ItemDef { id = "ammo9", name = "9mm 子弹", kind = ItemKind.Ammo, caliber = Caliber.Ammo9, count = 30, tint = new Color(0.75f, 0.75f, 0.55f), modelId = "ammo_box" });
            Add(new ItemDef { id = "ammo12", name = "12 号霰弹", kind = ItemKind.Ammo, caliber = Caliber.Ammo12, count = 10, tint = new Color(0.80f, 0.35f, 0.25f), modelId = "ammo_box" });

            // ---- 防具 ----
            Add(new ItemDef { id = "helmet1", name = "一级头盔", kind = ItemKind.Helmet, level = 1, tint = new Color(0.45f, 0.48f, 0.40f) });
            Add(new ItemDef { id = "helmet2", name = "二级头盔", kind = ItemKind.Helmet, level = 2, tint = new Color(0.35f, 0.40f, 0.42f) });
            Add(new ItemDef { id = "helmet3", name = "三级头盔", kind = ItemKind.Helmet, level = 3, tint = new Color(0.22f, 0.25f, 0.28f) });
            Add(new ItemDef { id = "vest1", name = "一级防弹衣", kind = ItemKind.Vest, level = 1, tint = new Color(0.45f, 0.48f, 0.40f) });
            Add(new ItemDef { id = "vest2", name = "二级防弹衣", kind = ItemKind.Vest, level = 2, tint = new Color(0.35f, 0.40f, 0.42f) });
            Add(new ItemDef { id = "vest3", name = "三级防弹衣", kind = ItemKind.Vest, level = 3, tint = new Color(0.22f, 0.25f, 0.28f) });
            Add(new ItemDef { id = "bag1", name = "一级背包", kind = ItemKind.Backpack, level = 1, tint = new Color(0.50f, 0.42f, 0.28f) });
            Add(new ItemDef { id = "bag2", name = "二级背包", kind = ItemKind.Backpack, level = 2, tint = new Color(0.40f, 0.34f, 0.24f) });
            Add(new ItemDef { id = "bag3", name = "三级背包", kind = ItemKind.Backpack, level = 3, tint = new Color(0.30f, 0.26f, 0.20f) });

            // ---- 药品 ----
            Add(new ItemDef { id = "medkit", name = "急救包", kind = ItemKind.Medkit, count = 1, tint = new Color(0.85f, 0.25f, 0.25f), modelId = "medical_box" });
            Add(new ItemDef { id = "bandage", name = "绷带", kind = ItemKind.Bandage, count = 1, tint = new Color(0.88f, 0.88f, 0.84f) });
            Add(new ItemDef { id = "drink", name = "能量饮料", kind = ItemKind.Drink, count = 1, tint = new Color(0.30f, 0.55f, 0.85f) });

            // ---- 投掷物 ----
            Add(new ItemDef { id = "frag", name = "破片手雷", kind = ItemKind.Grenade, count = 1, tint = new Color(0.30f, 0.35f, 0.25f), modelId = "stick_grenade" });
            Add(new ItemDef { id = "smoke", name = "烟雾弹", kind = ItemKind.Smoke, count = 1, tint = new Color(0.65f, 0.68f, 0.65f), modelId = "stick_grenade" });
        }

        static void Add(ItemDef d)
        {
            All.Add(d);
            ById[d.id] = d;
        }

        public static ItemDef Get(string id)
        {
            return ById.TryGetValue(id, out var d) ? d : null;
        }

        public static ItemDef AmmoFor(Caliber c)
        {
            switch (c)
            {
                case Caliber.Ammo556: return Get("ammo556");
                case Caliber.Ammo762: return Get("ammo762");
                case Caliber.Ammo9: return Get("ammo9");
                default: return Get("ammo12");
            }
        }
    }
}
