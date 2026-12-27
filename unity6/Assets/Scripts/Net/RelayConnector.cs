using System;
using System.Threading.Tasks;
using Unity.Netcode.Transports.UTP;
using Unity.Services.Authentication;
using Unity.Services.Core;
using Unity.Services.Relay;
using Unity.Services.Relay.Models;
using UnityEngine;

namespace COVEPVP.Net
{
    /// <summary>
    /// Relay 接入：主机创建分配并生成房间号，客户端凭房间号加入。
    /// Matchmaker 排队在后续阶段接入；当前由大厅直接发起 Relay 房间。
    /// 所有 Unity Services 调用都带兜底，初始化失败不会拖垮单机模式。
    ///
    /// 说明：这里直接用 UnityTransport 的字节数组重载（SetHostRelayData /
    /// SetClientRelayData）把分配参数交给传输层，避免依赖 NGO/UTP 组合里
    /// 版本不一致的 RelayServerData 包装类型。
    /// </summary>
    public static class RelayConnector
    {
        public static string JoinCode { get; private set; } = "";
        public static string LastError { get; private set; } = "";

        static bool servicesReady;

        static async Task<bool> EnsureServicesAsync()
        {
            if (servicesReady) return true;
            try
            {
                if (UnityServices.State != ServicesInitializationState.Initialized)
                    await UnityServices.InitializeAsync();

                if (!AuthenticationService.Instance.IsSignedIn)
                    await AuthenticationService.Instance.SignInAnonymouslyAsync();

                servicesReady = true;
                return true;
            }
            catch (Exception e)
            {
                LastError = e.Message;
                servicesReady = false;
                return false;
            }
        }

        /// <summary>主机：创建 Relay 分配，生成房间号，并把连接参数交给 Transport。</summary>
        public static async Task<bool> CreateHostAsync(int maxPlayers)
        {
            LastError = "";
            if (!await EnsureServicesAsync()) return false;

            try
            {
                Allocation allocation = await RelayService.Instance.CreateAllocationAsync(maxPlayers);
                JoinCode = await RelayService.Instance.GetJoinCodeAsync(allocation.AllocationId);

                string host = allocation.RelayServer.IpV4;
                ushort port = (ushort)allocation.RelayServer.Port;

                NetworkBootstrap.Instance.Transport.SetHostRelayData(
                    host, port,
                    allocation.AllocationIdBytes, allocation.Key, allocation.ConnectionData,
                    isSecure: true);
                return true;
            }
            catch (Exception e)
            {
                LastError = e.Message;
                return false;
            }
        }

        /// <summary>客户端：凭房间号加入分配，把连接参数交给 Transport。</summary>
        public static async Task<bool> JoinClientAsync(string joinCode)
        {
            LastError = "";
            if (!await EnsureServicesAsync()) return false;

            try
            {
                JoinAllocation allocation = await RelayService.Instance.JoinAllocationAsync(joinCode);

                string host = allocation.RelayServer.IpV4;
                ushort port = (ushort)allocation.RelayServer.Port;

                NetworkBootstrap.Instance.Transport.SetClientRelayData(
                    host, port,
                    allocation.AllocationIdBytes, allocation.Key, allocation.ConnectionData,
                    allocation.HostConnectionData,
                    isSecure: true);
                JoinCode = joinCode;
                return true;
            }
            catch (Exception e)
            {
                LastError = e.Message;
                return false;
            }
        }
    }
}
