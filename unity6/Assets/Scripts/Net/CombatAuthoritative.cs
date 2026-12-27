using UnityEngine;

namespace COVEPVP.Net
{
    /// <summary>
    /// 服务器侧战斗数值表：与单机 WeaponSystem 的枪械表保持一致，
    /// 联机命中判定时只取服务器这份数值，客户端不能自报伤害。
    /// </summary>
    public static class CombatAuthoritative
    {
        /// <summary>武器编号 → 单发伤害。</summary>
        public static float DamageForWeapon(int weaponId)
        {
            switch (weaponId)
            {
                case 0: return 26f;   // M416
                case 1: return 34f;  // AKM
                case 2: return 22f;   // UMP45
                case 3: return 96f;  // Kar98
                case 4: return 68f;   // S686
                default: return 26f;
            }
        }

        /// <summary>武器编号 → 有效射程（米）。</summary>
        public static float RangeForWeapon(int weaponId)
        {
            return weaponId == 3 ? 800f : 400f;
        }
    }
}
