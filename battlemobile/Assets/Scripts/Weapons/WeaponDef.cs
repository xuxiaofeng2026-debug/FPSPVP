using System.Collections.Generic;
using UnityEngine;

namespace BR
{
    public enum WeaponType { AR, SMG, Shotgun, Sniper, Pistol }
    public enum FireMode { Single, Auto }
    public enum Caliber { Ammo556, Ammo762, Ammo9, Ammo12 }

    public class WeaponDef
    {
        public string id;
        public string name;
        public WeaponType type;
        public FireMode mode;
        public Caliber caliber;

        public float damage;          // 单发（单颗弹丸）伤害
        public float headMul = 2f;    // 爆头倍率
        public float rpm;             // 射速
        public int magSize;
        public float reloadTime;
        public int pellets = 1;       // 霰弹枪多弹丸

        public float spreadHip;       // 腰射基础散布（度）
        public float spreadAds;       // 开镜基础散布（度）
        public float spreadPerShot;   // 每发累积散布
        public float spreadRecover;   // 每秒回复散布
        public float recoilPitch;     // 每发上跳（度）
        public float recoilYaw;       // 每发水平抖动（度）

        public float range = 400f;    // 最大射程
        public float falloffStart = 60f;
        public float falloffEnd = 250f;
        public float minDamageMul = 0.5f;

        public float adsFov = GameConfig.FovAds;
        public bool scope;            // 是否狙击镜黑边
        public float moveSpreadMul = 1f;
        public float equipTime = 0.45f;
    }

    public static class WeaponDB
    {
        public static readonly List<WeaponDef> All = new List<WeaponDef>();
        static readonly Dictionary<string, WeaponDef> ById = new Dictionary<string, WeaponDef>();

        static WeaponDB()
        {
            Add(new WeaponDef
            {
                id = "M416", name = "M416", type = WeaponType.AR, mode = FireMode.Auto, caliber = Caliber.Ammo556,
                damage = 41f, headMul = 2.1f, rpm = 700f, magSize = 30, reloadTime = 2.2f,
                spreadHip = 1.9f, spreadAds = 0.35f, spreadPerShot = 0.22f, spreadRecover = 4.5f,
                recoilPitch = 0.82f, recoilYaw = 0.34f,
                range = 320f, falloffStart = 90f, falloffEnd = 280f, minDamageMul = 0.55f,
                adsFov = 50f, moveSpreadMul = 1.6f
            });
            Add(new WeaponDef
            {
                id = "AKM", name = "AKM", type = WeaponType.AR, mode = FireMode.Auto, caliber = Caliber.Ammo762,
                damage = 47f, headMul = 2.1f, rpm = 600f, magSize = 30, reloadTime = 2.6f,
                spreadHip = 2.2f, spreadAds = 0.42f, spreadPerShot = 0.30f, spreadRecover = 4.0f,
                recoilPitch = 1.12f, recoilYaw = 0.50f,
                range = 320f, falloffStart = 90f, falloffEnd = 280f, minDamageMul = 0.55f,
                adsFov = 50f, moveSpreadMul = 1.7f
            });
            Add(new WeaponDef
            {
                id = "UMP45", name = "UMP45", type = WeaponType.SMG, mode = FireMode.Auto, caliber = Caliber.Ammo9,
                damage = 35f, headMul = 1.8f, rpm = 650f, magSize = 25, reloadTime = 2.0f,
                spreadHip = 1.3f, spreadAds = 0.50f, spreadPerShot = 0.15f, spreadRecover = 5.5f,
                recoilPitch = 0.58f, recoilYaw = 0.26f,
                range = 200f, falloffStart = 45f, falloffEnd = 150f, minDamageMul = 0.5f,
                adsFov = 52f, moveSpreadMul = 1.2f
            });
            Add(new WeaponDef
            {
                id = "S686", name = "S686", type = WeaponType.Shotgun, mode = FireMode.Single, caliber = Caliber.Ammo12,
                damage = 23f, headMul = 1.5f, rpm = 170f, magSize = 2, reloadTime = 3.0f, pellets = 9,
                spreadHip = 4.6f, spreadAds = 3.2f, spreadPerShot = 0f, spreadRecover = 6f,
                recoilPitch = 2.4f, recoilYaw = 0.7f,
                range = 70f, falloffStart = 12f, falloffEnd = 45f, minDamageMul = 0.25f,
                adsFov = 58f, moveSpreadMul = 1.3f
            });
            Add(new WeaponDef
            {
                id = "Kar98k", name = "Kar98k", type = WeaponType.Sniper, mode = FireMode.Single, caliber = Caliber.Ammo762,
                damage = 79f, headMul = 2.5f, rpm = 42f, magSize = 5, reloadTime = 3.4f,
                spreadHip = 4.2f, spreadAds = 0.02f, spreadPerShot = 0f, spreadRecover = 2f,
                recoilPitch = 3.1f, recoilYaw = 0.5f,
                range = 800f, falloffStart = 300f, falloffEnd = 700f, minDamageMul = 0.8f,
                adsFov = GameConfig.FovScope, scope = true, moveSpreadMul = 2.2f
            });
            Add(new WeaponDef
            {
                id = "P92", name = "P92", type = WeaponType.Pistol, mode = FireMode.Single, caliber = Caliber.Ammo9,
                damage = 35f, headMul = 1.9f, rpm = 380f, magSize = 15, reloadTime = 1.8f,
                spreadHip = 1.7f, spreadAds = 0.60f, spreadPerShot = 0.30f, spreadRecover = 5f,
                recoilPitch = 1.0f, recoilYaw = 0.4f,
                range = 130f, falloffStart = 30f, falloffEnd = 90f, minDamageMul = 0.4f,
                adsFov = 58f, moveSpreadMul = 1.1f
            });
        }

        static void Add(WeaponDef d)
        {
            All.Add(d);
            ById[d.id] = d;
        }

        public static WeaponDef Get(string id)
        {
            return ById.TryGetValue(id, out var d) ? d : null;
        }
    }
}
