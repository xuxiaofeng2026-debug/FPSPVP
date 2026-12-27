namespace COVEPVP.Net
{
    /// <summary>
    /// COVEPVP 联机对局全局配置。
    /// 所有数值集中在此，方便匹配艾伦格风格节奏。
    /// </summary>
    public static class NetConfig
    {
        /// <summary>单局最大真人玩家数（不含 Bot）。</summary>
        public const int MaxPlayers = 24;

        /// <summary>Bot 数量（仅服务器生成，随真人一起计入对局）。</summary>
        public const int BotCount = 30;

        /// <summary>初始安全半径（米）。</summary>
        public const float InitialRadius = 3200f;

        /// <summary>每阶段缩圈等待时间（秒）。</summary>
        public const float WaitTime = 70f;

        /// <summary>每阶段缩圈时长（秒）。</summary>
        public const float ShrinkTime = 35f;

        /// <summary>跳伞初始高度（米）。</summary>
        public const int JumpAltitude = 1280;

        /// <summary>网络状态同步频率（秒/次）。</summary>
        public const float SyncInterval = 0.05f;

        /// <summary>
        /// 大逃杀毒圈阶段半径序列（与单机版一致，便于两套模式复用数值）。
        /// </summary>
        public static readonly float[] ZoneRadii =
        {
            3200f, 2200f, 1400f, 850f, 450f, 200f, 70f
        };

        /// <summary>网络模式：本地单机练枪 / NGO 联机。</summary>
        public enum MatchMode
        {
            Solo,
            OnlineHost,
            OnlineClient
        }
    }
}
