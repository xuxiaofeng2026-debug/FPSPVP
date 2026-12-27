using UnityEngine;

namespace COVEPVP.Net
{
    /// <summary>
    /// 联机大厅覆盖层（OnGUI 实现，免 TMP/Canvas 预制体，出包后直接可用）。
    /// 提供：创建 Relay 房间、凭房间号加入、回到单机练枪、联机状态显示。
    /// </summary>
    [DefaultExecutionOrder(-400)]
    public class NetLobbyUI : MonoBehaviour
    {
        public static NetLobbyUI Instance { get; private set; }

        bool panelOpen;
        string joinInput = "";
        Vector2 scroll;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Create()
        {
            if (Instance != null) return;
            var go = new GameObject("COVEPVP_NetLobby");
            go.AddComponent<NetLobbyUI>();
        }

        void Awake()
        {
            Instance = this;
        }

        void OnGUI()
        {
            if (NetworkBootstrap.IsOnline)
            {
                DrawOnlineStatus();
                return;
            }

            // 右上角入口
            if (GUI.Button(new Rect(Screen.width - 150, 12, 138, 34), "联机房间"))
                panelOpen = !panelOpen;

            if (panelOpen) DrawPanel();
        }

        void DrawOnlineStatus()
        {
            var status = NetworkBootstrap.StatusText;
            if (!string.IsNullOrEmpty(status))
            {
                GUI.Label(new Rect(Screen.width * 0.25f, 12, Screen.width * 0.5f, 30), status);
            }
            if (GUI.Button(new Rect(Screen.width - 150, 12, 138, 34), "离开联机"))
            {
                NetworkBootstrap.Instance.LeaveOnline();
            }
        }

        void DrawPanel()
        {
            float w = 320f;
            float x = Screen.width - w - 16f;
            var box = new Rect(x, 54f, w, 220f);
            GUI.Box(box, "COVEPVP 联机");

            GUILayout.BeginArea(new Rect(x + 14f, box.y + 30f, w - 28f, box.height - 44f));
            GUILayout.Label("网络栈：" + FpsEngineBridge.NetworkStack);
            GUILayout.Space(8f);

            GUILayout.Label("玩法模式：" + (NetConfig.SelectedMode == NetConfig.GameMode.BattleRoyale ? "大逃杀" : "团队死斗"));
            GUILayout.BeginHorizontal();
            if (GUILayout.Button("大逃杀")) NetConfig.SelectedMode = NetConfig.GameMode.BattleRoyale;
            if (GUILayout.Button("团队死斗")) NetConfig.SelectedMode = NetConfig.GameMode.TeamDeathmatch;
            GUILayout.EndHorizontal();
            GUILayout.Space(8f);

            GUILayout.Label("房间号：");
            joinInput = GUILayout.TextField(joinInput);
            GUILayout.Space(8f);

            GUILayout.BeginHorizontal();
            if (GUILayout.Button("创建房间"))
            {
                NetworkBootstrap.Instance.StartHostOnline();
            }
            if (GUILayout.Button("加入房间"))
            {
                NetworkBootstrap.Instance.StartJoinOnline(joinInput);
            }
            GUILayout.EndHorizontal();

            GUILayout.BeginHorizontal();
            if (GUILayout.Button("单机练枪"))
            {
                panelOpen = false;
            }
            if (GUILayout.Button("关闭"))
            {
                panelOpen = false;
            }
            GUILayout.EndHorizontal();

            var status = NetworkBootstrap.StatusText;
            if (!string.IsNullOrEmpty(status))
            {
                GUILayout.Space(6f);
                GUILayout.Label(status);
            }
            GUILayout.EndArea();
        }
    }
}
