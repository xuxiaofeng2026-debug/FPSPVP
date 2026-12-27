using Unity.Netcode;
using UnityEngine;

namespace COVEPVP.Net
{
    /// <summary>
    /// 联机地面拾取物。服务器生成、服务器结算拾取；客户端只做碰撞检测并上报拾取请求。
    /// type: 0 弹药 / 1 医疗 / 2 护甲。
    /// </summary>
    public class NetLoot : NetworkBehaviour
    {
        public NetworkVariable<int> LootType = new NetworkVariable<int>(
            0, NetworkVariableReadPermission.Everyone, NetworkVariableWritePermission.Server);

        float pickupCheck;

        public override void OnNetworkSpawn()
        {
            base.OnNetworkSpawn();
            BuildVisual();
        }

        void BuildVisual()
        {
            var col = GetComponent<Collider>();
            if (col == null) col = gameObject.AddComponent<BoxCollider>();
            col.isTrigger = true;

            Color c = LootType.Value == 0 ? new Color(0.9f, 0.8f, 0.25f)
                    : LootType.Value == 1 ? new Color(0.85f, 0.25f, 0.25f)
                    : new Color(0.25f, 0.5f, 0.9f);

            var mr = GetComponent<MeshRenderer>();
            if (mr == null)
            {
                var mf = gameObject.AddComponent<MeshFilter>();
                mf.sharedMesh = MeshUtils.Cube;
                mr = gameObject.AddComponent<MeshRenderer>();
            }
            var mat = MeshUtils.Mat(c);
            if (mat != null) mr.sharedMaterial = mat;
            transform.localScale = Vector3.one * 0.35f;
        }

        void Update()
        {
            if (!IsOwner && !IsClient) return;
            pickupCheck -= Time.deltaTime;
            if (pickupCheck > 0f) return;
            pickupCheck = 0.2f;

            var local = NetPlayer.Local;
            if (local == null || local.IsDead) return;
            if (Vector3.Distance(transform.position, local.transform.position) < 2.2f)
            {
                CmdPickupServerRpc();
            }
        }

        [ServerRpc(RequireOwnership = false)]
        public void CmdPickupServerRpc(ServerRpcParams p = default)
        {
            if (NetworkManager.Singleton != null &&
                NetworkManager.Singleton.ConnectedClients.TryGetValue(p.Receive.SenderConnectionId, out var client) &&
                client.PlayerObject != null)
            {
                var player = client.PlayerObject.GetComponent<NetPlayer>();
                if (player != null)
                {
                    if (LootType.Value == 1) player.ApplyHealArmorServer(30, 0);
                    else if (LootType.Value == 2) player.ApplyHealArmorServer(0, 50);
                    // type 0 弹药：本地手感层补充，服务器只记录拾取事件。
                }
            }
            NetworkObject.Despawn();
        }

        /// <summary>服务器侧生成拾取物（模板需已在 NetworkBootstrap 注册）。</summary>
        public static NetLoot Spawn(Vector3 pos, int type)
        {
            var go = new GameObject("NetLoot");
            go.transform.position = pos;
            go.AddComponent<NetworkObject>();
            var loot = go.AddComponent<NetLoot>();
            loot.LootType.Value = type;
            loot.NetworkObject.Spawn();
            return loot;
        }
    }
}
