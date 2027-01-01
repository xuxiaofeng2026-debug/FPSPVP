using UnityEngine;

namespace BR
{
    /// <summary>全局数值配置（大逃杀规则 / 手感 / 节奏）。</summary>
    public static class GameConfig
    {
        // ---------- 对局 ----------
        public const int TotalPlayers = 100;      // 一局 100 人（1 玩家 + 99 AI）
        public const int ActiveBots = 14;         // 附近真实模拟的 AI 数量，其余为虚拟玩家

        // ---------- 地图 ----------
        public const float MapSize = 1000f;
        public const float HalfMap = 500f;
        public const float WaterLevel = 4.0f;

        // ---------- 地面移动 ----------
        public const float WalkSpeed = 4.6f;
        public const float RunSpeed = 6.6f;
        public const float CrouchSpeed = 2.6f;
        public const float ProneSpeed = 1.4f;
        public const float AdsSpeedMul = 0.62f;
        public const float JumpSpeed = 6.4f;
        public const float Gravity = 18f;
        public const float StepHeight = 0.45f;

        // ---------- 跳伞 ----------
        public const float PlaneAltitude = 430f;
        public const float PlaneSpeed = 82f;
        public const float PlaneStartDist = 640f;      // 航线起点距地图中心
        public const float FreefallSpeed = 44f;
        public const float FreefallGlideSpeed = 17f;
        public const float ParachuteDeployHeight = 115f;
        public const float ParachuteFallSpeed = 9.5f;
        public const float ParachuteGlideSpeed = 12.5f;
        public const float AutoEjectDist = 120f;       // 到达航线末端自动跳伞

        // ---------- 相机 ----------
        public const float FovDefault = 72f;
        public const float FovAds = 50f;
        public const float FovScope = 16f;
        public const float MouseSensitivity = 2.2f;
        public const float TouchSensitivity = 0.16f;

        // ---------- 缩圈（8 个阶段）----------
        // 每阶段：等待时间 / 收缩时间 / 收缩后的半径 / 圈外每秒伤害
        public static readonly float[] ZoneWait = { 45f, 35f, 30f, 28f, 25f, 22f, 20f, 18f };
        public static readonly float[] ZoneShrink = { 45f, 40f, 35f, 32f, 28f, 25f, 22f, 20f };
        public static readonly float[] ZoneRadius = { 380f, 250f, 160f, 100f, 62f, 38f, 22f, 8f };
        public static readonly float[] ZoneDps = { 0.5f, 0.8f, 1.3f, 2.2f, 3.5f, 5.5f, 8f, 12f };
        public const float ZoneInitialRadius = 430f;

        // ---------- 角色 ----------
        public const float StandHeight = 1.8f;
        public const float CrouchHeight = 1.15f;
        public const float ProneHeight = 0.6f;
        public const float EyeHeight = 1.62f;

        // ---------- 投掷物 ----------
        public const float FragFuse = 4.2f;
        public const float FragRadius = 9f;
        public const float FragDamage = 110f;
        public const float SmokeFuse = 2.0f;
        public const float SmokeDuration = 14f;
        public const float SmokeRadius = 5.5f;
        public const float ThrowForce = 16f;

        // ---------- 补给 ----------
        public const float MedkitHeal = 75f;
        public const float MedkitTime = 4.5f;
        public const float BandageHeal = 15f;
        public const float BandageTime = 2.2f;
        public const float DrinkBoost = 40f;
        public const float DrinkTime = 3.0f;
        public const float BoostHealPerSec = 1.2f;

        // ---------- 配色 ----------
        public static readonly Color ColorGround = new Color(0.32f, 0.40f, 0.24f);
        public static readonly Color ColorWater = new Color(0.13f, 0.30f, 0.42f, 0.82f);
        public static readonly Color ColorWall = new Color(0.74f, 0.70f, 0.62f);
        public static readonly Color ColorWallDark = new Color(0.55f, 0.52f, 0.47f);
        public static readonly Color ColorRoof = new Color(0.40f, 0.33f, 0.29f);
        public static readonly Color ColorWood = new Color(0.52f, 0.38f, 0.24f);
        public static readonly Color ColorMetal = new Color(0.36f, 0.38f, 0.40f);
        public static readonly Color ColorGunMetal = new Color(0.17f, 0.18f, 0.19f);
        public static readonly Color ColorGunGrip = new Color(0.10f, 0.10f, 0.11f);
        public static readonly Color ColorGunWood = new Color(0.42f, 0.26f, 0.14f);
        public static readonly Color ColorSkin = new Color(0.86f, 0.70f, 0.56f);
        public static readonly Color ColorShirt = new Color(0.24f, 0.27f, 0.20f);
        public static readonly Color ColorPants = new Color(0.22f, 0.21f, 0.19f);
        public static readonly Color ColorEnemyShirt = new Color(0.42f, 0.22f, 0.20f);
        public static readonly Color ColorZone = new Color(0.15f, 0.55f, 0.95f, 0.20f);
        public static readonly Color ColorTree = new Color(0.16f, 0.32f, 0.15f);
        public static readonly Color ColorRock = new Color(0.45f, 0.45f, 0.43f);
    }
}
