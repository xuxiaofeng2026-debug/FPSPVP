using Unity.Netcode;
using UnityEngine;

namespace COVEPVP.Net
{
    /// <summary>
    /// 空投管理器：服务器按节奏在随机据点上空生成补给箱，箱子落地后可被拾取。
    /// 刷新时机与位置由服务器决定，客户端只表现复制到的空投。
    /// </summary>
    public class NetAirdropManager : NetworkBehaviour
    {
        public NetworkVariable<float> NetNextIn = new NetworkVariable<float>(
            90f, NetworkVariableReadPermission.Everyone, NetworkVariableWritePermission.Server);

        public override void OnNetworkSpawn()
        {
            base.OnNetworkSpawn();
            if (IsServer) NetNextIn.Value = 90f;
        }

        void Update()
        {
            if (!IsServer) return;
            NetNextIn.Value -= Time.deltaTime;
            if (NetNextIn.Value <= 0f)
            {
                DropAirdrop();
                NetNextIn.Value = 120f;
            }
        }

        void DropAirdrop()
        {
            var world = FindObjectOfType<ErangelGenerator>();
            Vector3 pos;
            if (world != null && world.PoiPositions != null && world.PoiPositions.Length > 0)
            {
                pos = world.PoiPositions[Random.Range(0, world.PoiPositions.Length)];
                pos.y = world.SampleHeight(pos) + 120f;
            }
            else
            {
                pos = new Vector3(4000f, 120f, 4000f);
            }
            NetAirdropCrate.Spawn(pos);
        }
    }

    /// <summary>空投补给箱（网络实体）：高空落下，落地后成为高级拾取点。</summary>
    public class NetAirdropCrate : NetworkBehaviour
    {
        public NetworkVariable<Vector3> NetPosition = new NetworkVariable<Vector3>(
            Vector3.zero, NetworkVariableReadPermission.Everyone, NetworkVariableWritePermission.Server);

        /// <summary>0 下落 1 落地。</summary>
        public NetworkVariable<byte> NetState = new NetworkVariable<byte>(
            0, NetworkVariableReadPermission.Everyone, NetworkVariableWritePermission.Server);

        float fallSpeed = 14f;
        bool landed;

        public override void OnNetworkSpawn()
        {
            base.OnNetworkSpawn();
            var mf = gameObject.AddComponent<MeshFilter>();
            var mr = gameObject.AddComponent<MeshRenderer>();
            mf.sharedMesh = MeshUtils.Cube;
            mr.sharedMaterial = MeshUtils.Mat(new Color(0.8f, 0.45f, 0.15f));
            transform.localScale = Vector3.one * 1.2f;
            var col = gameObject.AddComponent<BoxCollider>();
            col.isTrigger = true;
            NetPosition.Value = transform.position;
        }

        void Update()
        {
            if (landed) return;

            var world = FindObjectOfType<ErangelGenerator>();
            float ground = world != null ? world.SampleHeight(transform.position) : 0f;

            if (IsServer)
            {
                Vector3 p = transform.position;
                p.y -= fallSpeed * Time.deltaTime;
                if (p.y <= ground + 0.6f)
                {
                    p.y = ground + 0.6f;
                    landed = true;
                    NetState.Value = 1;
                }
                transform.position = p;
                NetPosition.Value = p;
            }
            else
            {
                if (NetState.Value == 1) landed = true;
                transform.position = Vector3.Lerp(transform.position, NetPosition.Value, Time.deltaTime * 10f);
            }
        }

        /// <summary>服务器侧生成空投箱。</summary>
        public static NetAirdropCrate Spawn(Vector3 pos)
        {
            var go = new GameObject("NetAirdrop");
            go.transform.position = pos;
            go.AddComponent<NetworkObject>();
            var crate = go.AddComponent<NetAirdropCrate>();
            crate.NetworkObject.Spawn();
            return crate;
        }
    }
}
