using UnityEngine;

namespace COVEPVP.Net
{
    /// <summary>
    /// 服务器侧战斗数值表：与单机 WeaponSystem 的枪械表保持一致，
    /// 联机命中判定时只取服务器这份数值，客户端不能自报伤害。
    /// </summary>
    public static class CombatAuthoritative
    {
        /// <summary>武器编号 → 单发伤害（与 WeaponSystem.Guns 顺序一致，服务器权威）。</summary>
        public static float DamageForWeapon(int weaponId)
        {
            switch (weaponId)
            {
                case 0: return 26f;   // M4A1
                case 1: return 34f;   // AK47
                case 2: return 25f;   // SCARL
                case 3: return 33f;   // GROZA
                case 4: return 20f;   // M249
                case 5: return 18f;   // MiniUzi
                case 6: return 28f;   // M14
                case 7: return 25f;   // G36
                case 8: return 30f;   // AN94
                case 9: return 100f;  // AWM
                case 10: return 96f;  // KAR98K
                case 11: return 92f;  // M24
                case 12: return 98f;  // M82B
                case 13: return 68f;  // M1014
                case 14: return 55f;  // DesertEagle
                case 15: return 24f;  // M9
                default: return 26f;
            }
        }

        /// <summary>武器编号 → 有效射程（米）；狙击/反器材为长射程。</summary>
        public static float RangeForWeapon(int weaponId)
        {
            return weaponId >= 9 && weaponId <= 12 ? 800f : 400f;
        }
    }
}
