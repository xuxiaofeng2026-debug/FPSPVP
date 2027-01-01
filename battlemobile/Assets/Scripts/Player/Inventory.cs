using System;
using System.Collections.Generic;
using UnityEngine;

namespace BR
{
    public class WeaponSlot
    {
        public WeaponDef def;
        public int ammoInMag;
        public bool IsEmpty { get { return def == null; } }
    }

    /// <summary>玩家背包：两把主武器、按口径统计的备弹、药品与投掷物、背包等级。</summary>
    public class Inventory : MonoBehaviour
    {
        public const int MaxBandage = 10;
        public const int MaxMedkit = 5;
        public const int MaxDrink = 5;
        public const int MaxFrag = 5;
        public const int MaxSmoke = 5;

        public readonly WeaponSlot[] slots = { new WeaponSlot(), new WeaponSlot() };
        public int current = -1;
        public int bagLevel = 0;

        readonly Dictionary<Caliber, int> _ammo = new Dictionary<Caliber, int>();
        public int bandage, medkit, drink, frag, smoke;

        public event Action OnChanged;

        public void ResetAll()
        {
            slots[0].def = null; slots[0].ammoInMag = 0;
            slots[1].def = null; slots[1].ammoInMag = 0;
            current = -1;
            bagLevel = 0;
            _ammo.Clear();
            bandage = medkit = drink = frag = smoke = 0;
            OnChanged?.Invoke();
        }

        void Changed()
        {
            OnChanged?.Invoke();
        }

        public int AmmoCapacity
        {
            get { return 120 + bagLevel * 60; }
        }

        public int GetAmmo(Caliber c)
        {
            return _ammo.TryGetValue(c, out var n) ? n : 0;
        }

        public int TakeAmmo(Caliber c, int want)
        {
            int have = GetAmmo(c);
            int take = Mathf.Min(have, want);
            if (take > 0)
            {
                _ammo[c] = have - take;
                Changed();
            }
            return take;
        }

        public int AddAmmo(Caliber c, int amount)
        {
            int have = GetAmmo(c);
            int can = Mathf.Max(0, Mathf.Min(amount, AmmoCapacity - have));
            if (can > 0)
            {
                _ammo[c] = have + can;
                Changed();
            }
            return can;
        }

        public bool HasFreeWeaponSlot
        {
            get { return slots[0].IsEmpty || slots[1].IsEmpty; }
        }

        public int FirstEmptySlot()
        {
            if (slots[0].IsEmpty) return 0;
            if (slots[1].IsEmpty) return 1;
            return -1;
        }

        public void SetWeapon(int slot, WeaponDef def, int magAmmo)
        {
            slots[slot].def = def;
            slots[slot].ammoInMag = magAmmo;
            current = slot;
            Changed();
        }

        /// <summary>拾取物品，返回是否成功（部分物品可堆叠，返回实际拾取数量）。</summary>
        public int TryPickup(ItemDef def, int count)
        {
            if (def == null) return 0;

            switch (def.kind)
            {
                case ItemKind.Weapon:
                {
                    if (!HasFreeWeaponSlot) return 0;
                    int s = FirstEmptySlot();
                    SetWeapon(s, def.weapon, 0);
                    return 1;
                }
                case ItemKind.Ammo:
                    return AddAmmo(def.caliber, count);

                case ItemKind.Helmet:
                {
                    var dmg = GetComponent<Damageable>();
                    if (dmg == null || def.level <= dmg.helmetLevel) return 0;
                    dmg.helmetLevel = def.level;
                    Changed();
                    return 1;
                }
                case ItemKind.Vest:
                {
                    var dmg = GetComponent<Damageable>();
                    if (dmg == null || def.level <= dmg.vestLevel) return 0;
                    dmg.vestLevel = def.level;
                    Changed();
                    return 1;
                }
                case ItemKind.Backpack:
                {
                    if (def.level <= bagLevel) return 0;
                    bagLevel = def.level;
                    Changed();
                    return 1;
                }
                case ItemKind.Bandage:
                {
                    int add = Mathf.Min(count, MaxBandage - bandage);
                    if (add <= 0) return 0;
                    bandage += add;
                    Changed();
                    return add;
                }
                case ItemKind.Medkit:
                {
                    int add = Mathf.Min(count, MaxMedkit - medkit);
                    if (add <= 0) return 0;
                    medkit += add;
                    Changed();
                    return add;
                }
                case ItemKind.Drink:
                {
                    int add = Mathf.Min(count, MaxDrink - drink);
                    if (add <= 0) return 0;
                    drink += add;
                    Changed();
                    return add;
                }
                case ItemKind.Grenade:
                {
                    int add = Mathf.Min(count, MaxFrag - frag);
                    if (add <= 0) return 0;
                    frag += add;
                    Changed();
                    return add;
                }
                case ItemKind.Smoke:
                {
                    int add = Mathf.Min(count, MaxSmoke - smoke);
                    if (add <= 0) return 0;
                    smoke += add;
                    Changed();
                    return add;
                }
            }
            return 0;
        }
    }
}
