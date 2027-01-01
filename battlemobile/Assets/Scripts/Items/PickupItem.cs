using System.Collections.Generic;
using UnityEngine;

namespace BR
{
    /// <summary>地面战利品：模型、发光底座、浮动旋转、拾取碰撞体。</summary>
    public class PickupItem : MonoBehaviour
    {
        public ItemDef def;
        public int count = 1;
        float _phase;
        Vector3 _basePos;
        float _baseScale = 1f;

        public static PickupItem Spawn(ItemDef def, int count, Vector3 pos, Transform parent = null)
        {
            var go = new GameObject("Pickup_" + def.id);
            if (parent != null) go.transform.SetParent(parent, false);
            go.transform.position = pos;

            var item = go.AddComponent<PickupItem>();
            item.def = def;
            item.count = count;
            item.BuildVisual();

            var col = go.AddComponent<SphereCollider>();
            col.radius = 0.6f;
            col.isTrigger = true;

            return item;
        }

        void BuildVisual()
        {
            _basePos = transform.position;
            _phase = Random.value * 6.28f;

            switch (def.kind)
            {
                case ItemKind.Weapon:
                {
                    var rig = WeaponModels.Build(def.weapon.type, transform);
                    rig.root.transform.localPosition = new Vector3(0f, 0.22f, 0f);
                    rig.root.transform.localRotation = Quaternion.Euler(0f, 90f, 80f);
                    _baseScale = 1.35f;
                    break;
                }
                case ItemKind.Grenade:
                case ItemKind.Smoke:
                {
                    var g = WeaponModels.BuildGrenade(def.kind == ItemKind.Smoke, transform);
                    g.transform.localPosition = new Vector3(0f, 0.16f, 0f);
                    _baseScale = 1.5f;
                    break;
                }
                case ItemKind.Helmet:
                {
                    Util.Prim(PrimitiveType.Sphere, transform, "Helmet", new Vector3(0f, 0.2f, 0f),
                        new Vector3(0.28f, 0.24f, 0.28f), MatLib.Opaque(def.tint, 0.3f, 0.2f), false);
                    break;
                }
                case ItemKind.Vest:
                {
                    Util.Prim(PrimitiveType.Cube, transform, "Vest", new Vector3(0f, 0.22f, 0f),
                        new Vector3(0.34f, 0.36f, 0.18f), MatLib.Opaque(def.tint, 0.2f, 0.1f), false);
                    break;
                }
                case ItemKind.Backpack:
                {
                    Util.Prim(PrimitiveType.Cube, transform, "Bag", new Vector3(0f, 0.22f, 0f),
                        new Vector3(0.30f, 0.34f, 0.20f), MatLib.Opaque(def.tint, 0.15f), false);
                    break;
                }
                case ItemKind.Ammo:
                {
                    bool usedModel = false;
                    if (def.modelId != null && ModelLibrary.Exists(def.modelId))
                    {
                        var m = ModelLibrary.Spawn(def.modelId, transform, 0.35f, false);
                        if (m != null)
                        {
                            m.transform.localPosition = new Vector3(0f, 0.05f, 0f);
                            usedModel = true;
                        }
                    }
                    if (!usedModel)
                        Util.Prim(PrimitiveType.Cube, transform, "AmmoBox", new Vector3(0f, 0.14f, 0f),
                            new Vector3(0.24f, 0.16f, 0.18f), MatLib.Opaque(def.tint, 0.2f), false);
                    break;
                }
                case ItemKind.Medkit:
                {
                    bool usedModel = false;
                    if (def.modelId != null && ModelLibrary.Exists(def.modelId))
                    {
                        var m = ModelLibrary.Spawn(def.modelId, transform, 0.35f, false);
                        if (m != null)
                        {
                            m.transform.localPosition = new Vector3(0f, 0.05f, 0f);
                            usedModel = true;
                        }
                    }
                    if (!usedModel)
                        Util.Prim(PrimitiveType.Cube, transform, "Medkit", new Vector3(0f, 0.16f, 0f),
                            new Vector3(0.26f, 0.2f, 0.18f), MatLib.Opaque(def.tint, 0.2f), false);
                    break;
                }
                default:
                {
                    Util.Prim(PrimitiveType.Cylinder, transform, "Item", new Vector3(0f, 0.15f, 0f),
                        new Vector3(0.14f, 0.14f, 0.14f), MatLib.Opaque(def.tint, 0.2f), false);
                    break;
                }
            }

            // 地面光柱（便于远处辨识战利品）
            var beam = Util.Prim(PrimitiveType.Cylinder, transform, "Beam", new Vector3(0f, 0.55f, 0f),
                new Vector3(0.10f, 0.55f, 0.10f),
                MatLib.Transparent(new Color(def.tint.r, def.tint.g, def.tint.b, 0.22f)), false, false);
            beam.transform.localScale = new Vector3(0.1f, 0.5f, 0.1f);
        }

        void Update()
        {
            _phase += Time.deltaTime * 2.2f;
            var p = _basePos;
            p.y += Mathf.Sin(_phase) * 0.05f + 0.03f;
            transform.position = p;
            transform.rotation = Quaternion.Euler(0f, _phase * 26f, 0f);
            if (_baseScale != 1f) transform.localScale = Vector3.one * _baseScale;
        }
    }

    /// <summary>战利品刷新：按权重表在建筑内 / 掩体旁刷出武器、弹药、防具、药品、投掷物。</summary>
    public static class LootSpawner
    {
        public static void SpawnAt(Vector3 pos, System.Random rng, Transform parent, float richness = 1f)
        {
            int rolls = 1 + (rng.NextDouble() < 0.55 * richness ? 1 : 0) + (rng.NextDouble() < 0.25 * richness ? 1 : 0);
            for (int i = 0; i < rolls; i++)
            {
                Vector2 off = Random.insideUnitCircle * 0.7f;
                Vector3 p = MapLayout.Ground(pos.x + off.x, pos.z + off.y, 0.02f);
                var def = Roll(rng);
                if (def == null) continue;
                PickupItem.Spawn(def, def.count, p, parent);

                // 武器旁边配一组对应口径的弹药
                if (def.kind == ItemKind.Weapon && def.weapon != null)
                {
                    var ammo = ItemDB.AmmoFor(def.weapon.caliber);
                    if (ammo != null)
                    {
                        Vector2 ao = Random.insideUnitCircle * 0.6f;
                        Vector3 ap = MapLayout.Ground(pos.x + ao.x, pos.z + ao.y, 0.02f);
                        PickupItem.Spawn(ammo, ammo.count, ap, parent);
                    }
                }
            }
        }

        static ItemDef Roll(System.Random rng)
        {
            double r = rng.NextDouble();
            if (r < 0.30)
            {
                // 武器
                double w = rng.NextDouble();
                string id;
                if (w < 0.22) id = "M416";
                else if (w < 0.44) id = "AKM";
                else if (w < 0.62) id = "UMP45";
                else if (w < 0.76) id = "S686";
                else if (w < 0.90) id = "P92";
                else id = "Kar98k";
                return ItemDB.Get(id);
            }
            if (r < 0.55)
            {
                double w = rng.NextDouble();
                string id = w < 0.3 ? "ammo556" : w < 0.55 ? "ammo762" : w < 0.8 ? "ammo9" : "ammo12";
                return ItemDB.Get(id);
            }
            if (r < 0.72)
            {
                double w = rng.NextDouble();
                if (w < 0.4) return ItemDB.Get("helmet" + (rng.NextDouble() < 0.6 ? 1 : 2));
                if (w < 0.8) return ItemDB.Get("vest" + (rng.NextDouble() < 0.6 ? 1 : 2));
                return ItemDB.Get("bag" + (rng.NextDouble() < 0.7 ? 1 : 2));
            }
            if (r < 0.90)
            {
                double w = rng.NextDouble();
                if (w < 0.35) return ItemDB.Get("bandage");
                if (w < 0.55) return ItemDB.Get("medkit");
                if (w < 0.75) return ItemDB.Get("drink");
                return ItemDB.Get(rng.NextDouble() < 0.5 ? "helmet3" : "vest3");
            }
            return ItemDB.Get(rng.NextDouble() < 0.55 ? "frag" : "smoke");
        }
    }
}
