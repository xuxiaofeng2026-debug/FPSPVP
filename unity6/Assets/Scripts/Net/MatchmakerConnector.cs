using System.Threading.Tasks;

namespace COVEPVP.Net
{
    /// <summary>
    /// Matchmaker 排队占位层。当前版本由大厅直接创建/加入 Relay 房间；
    /// 后续接入 Unity Matchmaker（com.unity.services.matchmaker）做排队、分池与同服分配：
    /// CreateTicketAsync → SubscribeToMatchmakingAsync → 拿到分配的 Relay 房间号 → JoinClientAsync。
    /// </summary>
    public static class MatchmakerConnector
    {
        public static bool IsQueueing { get; private set; }

        public static async void QueueAndMatchAsync()
        {
            if (IsQueueing) return;
            IsQueueing = true;
            try
            {
                await Task.CompletedTask;
                // TODO: Matchmaker 排队流程接入点
            }
            finally
            {
                IsQueueing = false;
            }
        }
    }
}
