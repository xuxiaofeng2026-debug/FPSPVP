using System.Collections.Generic;
using Unity.Netcode;
using UnityEngine;

namespace COVEPVP.Net
{
    /// <summary>
    /// 对局编排器（仅服务器驱动）：联机开始后由主机生成毒圈、空投管理器与 Bot。
    /// 世界地形由共享的 ErangelGenerator 生成（在线模式下各端按同一参数本地化生成）。
    /// </summary>
    public class NetMatchDirector : NetworkBehaviour
    {
        public static NetMatchDirector Instance { get; private set; }

        public override void OnNetworkSpawn()
        {
            base.OnNetworkSpawn();
            Instance = this;

            if (!IsServer) return;

            SpawnZone();
            SpawnAirdropManager();
            SpawnBots();
        }

        void SpawnZone()
        {
            var go = new GameObject("NetZone");
            go.AddComponent<NetworkObject>();
            go.AddComponent<NetZone>();
            go.GetComponent<NetworkObject>().Spawn();
        }

        void SpawnAirdropManager()
        {
            var go = new GameObject("NetAirdropManager");
            go.AddComponent<NetworkObject>();
            go.AddComponent<NetAirdropManager>();
            go.GetComponent<NetworkObject>().Spawn();
        }

        void SpawnBots()
        {
            var world = FindObjectOfType<ErangelGenerator>();
            int count = NetConfig.BotCount;
            for (int i = 0; i < count; i++)
            {
                Vector3 pos;
                if (world != null && world.PoiPositions != null && world.PoiPositions.Length > 0)
                {
                    Vector3 poi = world.PoiPositions[Random.Range(0, world.PoiPositions.Length)];
                    Vector2 off = Random.insideUnitCircle * 160f;
                    pos = new Vector3(poi.x + off.x, 0f, poi.z + off.y);
                    pos.y = world.SampleHeight(pos) + 0.2f;
                }
                else
                {
                    pos = new Vector3(Random.Range(500f, ErangelGenerator.MapSize - 500f), 0f,
                                     Random.Range(500f, ErangelGenerator.MapSize - 500f));
                }
                NetBot.Spawn(pos);
            }
        }
    }
}
