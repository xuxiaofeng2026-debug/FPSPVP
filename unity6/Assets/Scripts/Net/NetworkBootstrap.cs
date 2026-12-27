using System;
using System.Collections.Generic;
using Unity.Netcode;
using Unity.Netcode.Transports.UTP;
using UnityEngine;

namespace COVEPVP.Net
{
    /// <summary>
    /// NGO 网络引导层：负责创建 NetworkManager、UnityTransport、注册玩家预制体，
    /// 并串联 Relay 接入。单机练枪模式不经过这里的联机流程。
    ///
    /// 网络规则（硬性约束）：
    /// · 位置、血量、护甲、击杀、跳伞状态、毒圈、空投、拾取全部由 NGO 服务器权威同步；
    /// · 本项目不引入 Mirror / Photon，也不启用 FPS Engine 自带的 Mirror 多人模块；
    /// · FPS Engine（Cowsins）只作为本地移动/滑铲/瞄准/换弹/后坐力/手感层接入。
    /// </summary>
    [DefaultExecutionOrder(-600)]
    public class NetworkBootstrap : MonoBehaviour
    {
        public static NetworkBootstrap Instance { get; private set; }

        /// <summary>当前是否处于 NGO 联机状态。</summary>
        public static bool IsOnline { get; private set; }

        /// <summary>联机状态文本（供大厅 UI / HUD 显示）。</summary>
        public static string StatusText { get; set; } = "";

        /// <summary>本机玩家成功加入联机后触发。</summary>
        public event Action LocalPlayerJoined;

        public NetworkManager Manager { get; private set; }
        public UnityTransport Transport { get; private set; }

        GameObject playerPrefabTemplate;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Bootstrap()
        {
            if (Instance != null) return;
            var go = new GameObject("COVEPVP_Net");
            go.AddComponent<NetworkBootstrap>();
        }

        void Awake()
        {
            Instance = this;
            DontDestroyOnLoad(gameObject);
            EnsureManager();
        }

        void EnsureManager()
        {
            Manager = NetworkManager.Singleton;
            if (Manager == null)
            {
                var mg = new GameObject("COVEPVP_NetworkManager");
                Manager = mg.AddComponent<NetworkManager>();
            }

            Transport = Manager.GetComponent<UnityTransport>();
            if (Transport == null) Transport = Manager.gameObject.AddComponent<UnityTransport>();

            RegisterPlayerPrefab();

            Manager.OnClientConnectedCallback += OnClientConnected;
            Manager.OnClientDisconnectCallback += OnClientDisconnected;
            Manager.OnServerStarted += OnServerStarted;
        }

        /// <summary>运行时程序化注册玩家网络预制体（避免依赖编辑器拖预制体）。</summary>
        void RegisterPlayerPrefab()
        {
            if (playerPrefabTemplate != null) return;

            playerPrefabTemplate = new GameObject("NetPlayerTemplate");
            playerPrefabTemplate.AddComponent<NetworkObject>();
            playerPrefabTemplate.AddComponent<NetPlayer>();
            playerPrefabTemplate.SetActive(false);

            Manager.AddNetworkPrefab(playerPrefabTemplate);
            Manager.NetworkConfig.PlayerPrefab = playerPrefabTemplate;

            // 其他网络实体模板（毒圈 / 空投 / 拾取 / Bot / 对局编排器）
            RegisterNetworkTemplate<NetZone>("NetZoneTemplate");
            RegisterNetworkTemplate<NetAirdropManager>("NetAirdropTemplate");
            RegisterNetworkTemplate<NetAirdropCrate>("NetAirdropCrateTemplate");
            RegisterNetworkTemplate<NetLoot>("NetLootTemplate");
            RegisterNetworkTemplate<NetBot>("NetBotTemplate");
            RegisterNetworkTemplate<NetMatchDirector>("NetDirectorTemplate");
            RegisterNetworkTemplate<TeamDeathmatchDirector>("TdmDirectorTemplate");
        }

        void RegisterNetworkTemplate<T>(string name) where T : NetworkBehaviour
        {
            var go = new GameObject(name);
            go.AddComponent<NetworkObject>();
            go.AddComponent<T>();
            go.SetActive(false);
            Manager.AddNetworkPrefab(go);
        }

        void OnServerStarted()
        {
            if (!IsOnline) return;
            StatusText = "服务器已启动，等待玩家加入…";
        }

        void OnClientConnected(ulong clientId)
        {
            if (!IsOnline) return;
            StatusText = "已连接到对局（客户端 " + clientId + "）";
            if (Manager != null && clientId == Manager.LocalClientId)
            {
                LocalPlayerJoined?.Invoke();
            }
        }

        void OnClientDisconnected(ulong clientId)
        {
            if (!IsOnline) return;
            StatusText = "已断开连接";
        }

        /// <summary>作为主机创建 Relay 房间并启动 Host。</summary>
        public async void StartHostOnline()
        {
            if (IsOnline) return;
            try
            {
                StatusText = "正在创建 Relay 房间…";
                var ok = await RelayConnector.CreateHostAsync(NetConfig.MaxPlayers);
                if (!ok) { StatusText = "创建房间失败：" + RelayConnector.LastError; return; }

                IsOnline = true;
                Manager.StartHost();
                SpawnDirector();
                StatusText = "房间号：" + RelayConnector.JoinCode;
            }
            catch (Exception e)
            {
                IsOnline = false;
                StatusText = "联机异常：" + e.Message;
            }
        }

        /// <summary>凭房间号作为客户端加入 Relay 房间。</summary>
        public async void StartJoinOnline(string joinCode)
        {
            if (IsOnline) return;
            if (string.IsNullOrWhiteSpace(joinCode)) { StatusText = "请输入房间号"; return; }
            try
            {
                StatusText = "正在加入房间…";
                var ok = await RelayConnector.JoinClientAsync(joinCode.Trim());
                if (!ok) { StatusText = "加入失败：" + RelayConnector.LastError; return; }

                IsOnline = true;
                Manager.StartClient();
                StatusText = "正在进入对局…";
            }
            catch (Exception e)
            {
                IsOnline = false;
                StatusText = "联机异常：" + e.Message;
            }
        }

        /// <summary>主机侧生成对局编排器（毒圈/空投/Bot 由它在服务器上编排）。</summary>
        void SpawnDirector()
        {
            var go = new GameObject("NetMatchDirector");
            go.AddComponent<NetworkObject>();
            go.AddComponent<NetMatchDirector>();
            go.GetComponent<NetworkObject>().Spawn();
        }

        /// <summary>离开联机并回到单机练枪状态。</summary>
        public void LeaveOnline()
        {
            try
            {
                if (Manager != null && (Manager.IsServer || Manager.IsClient))
                {
                    Manager.Shutdown();
                }
            }
            catch (Exception e)
            {
                Debug.LogWarning("[COVEPVP] 断开联机：" + e.Message);
            }
            IsOnline = false;
            StatusText = "";
        }
    }
}
