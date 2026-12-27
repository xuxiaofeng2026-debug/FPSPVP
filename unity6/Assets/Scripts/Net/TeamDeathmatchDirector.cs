using System.Collections.Generic;
using Unity.Netcode;
using UnityEngine;

namespace COVEPVP.Net
{
    /// <summary>
    /// 团队死斗编排器（仅服务器权威）：分队平衡、队伍击杀计分、回合计时、击杀后排队重生、胜负判定。
    /// 位置/血量/队伍/比分全部由服务器写入 NetworkVariable；客户端只通过 RPC 收到重生与结算结果。
    /// 大逃杀模式不使用本导演。
    /// </summary>
    public class TeamDeathmatchDirector : NetworkBehaviour
    {
        public static TeamDeathmatchDirector Instance { get; private set; }

        /// <summary>红队击杀数。</summary>
        public NetworkVariable<int> RedScore = new NetworkVariable<int>(0, NetworkVariableReadPermission.Everyone, NetworkVariableWritePermission.Server);

        /// <summary>蓝队击杀数。</summary>
        public NetworkVariable<int> BlueScore = new NetworkVariable<int>(0, NetworkVariableReadPermission.Everyone, NetworkVariableWritePermission.Server);

        /// <summary>回合剩余时间（秒）。</summary>
        public NetworkVariable<float> TimeLeft = new NetworkVariable<float>(NetConfig.TdmRoundSeconds, NetworkVariableReadPermission.Everyone, NetworkVariableWritePermission.Server);

        /// <summary>结果：0 进行中 / 1 红队胜 / 2 蓝队胜 / 3 平局。</summary>
        public NetworkVariable<byte> Result = new NetworkVariable<byte>(0, NetworkVariableReadPermission.Everyone, NetworkVariableWritePermission.Server);

        readonly List<RespawnEntry> respawnQueue = new List<RespawnEntry>();
        int redCount, blueCount;

        struct RespawnEntry
        {
            public NetPlayer Player;
            public float RespawnAt;
        }

        public override void OnNetworkSpawn()
        {
            base.OnNetworkSpawn();
            Instance = this;

            if (!IsServer) return;

            TimeLeft.Value = NetConfig.TdmRoundSeconds;
            RedScore.Value = 0;
            BlueScore.Value = 0;
            Result.Value = 0;

            // 导演可能晚于本地玩家生成，补齐所有尚未分队的玩家。
            var players = Object.FindObjectsOfType<NetPlayer>();
            foreach (var p in players) AssignPlayer(p);
        }

        public override void OnNetworkDespawn()
        {
            if (Instance == this) Instance = null;
            base.OnNetworkDespawn();
        }

        /// <summary>服务器侧给玩家分队（红/蓝人数平衡），已分队的不重复分配。</summary>
        public void AssignPlayer(NetPlayer p)
        {
            if (!IsServer || p == null || p.IsTeamAssigned) return;
            byte team = redCount <= blueCount ? (byte)0 : (byte)1;
            if (team == 0) redCount++; else blueCount++;
            p.NetTeam.Value = team;
            p.NetState.Value = 3; // 团队死斗直接进入地面作战，不走跳伞流程
            p.transform.position = TeamSpawn(team);
        }

        /// <summary>服务器侧处理一次击杀：计入击杀队伍比分，达到目标结束回合；阵亡者排队重生。</summary>
        public void OnPlayerKilled(NetPlayer victim, NetPlayer killer)
        {
            if (!IsServer || Result.Value != 0) return;

            if (killer != null && killer != victim && !killer.IsDead && !killer.SameTeam(victim))
            {
                if (killer.NetTeam.Value == 0) RedScore.Value++;
                else if (killer.NetTeam.Value == 1) BlueScore.Value++;

                if (RedScore.Value >= NetConfig.TdmScoreTarget) Finish(1);
                else if (BlueScore.Value >= NetConfig.TdmScoreTarget) Finish(2);
            }

            if (victim != null && !victim.NetworkObject.IsSpawned) return;
            respawnQueue.Add(new RespawnEntry { Player = victim, RespawnAt = Time.time + NetConfig.TdmRespawnDelay });
        }

        void Update()
        {
            if (!IsServer || Result.Value != 0) return;

            TimeLeft.Value = Mathf.Max(0f, TimeLeft.Value - Time.deltaTime);
            if (TimeLeft.Value <= 0f)
            {
                if (RedScore.Value > BlueScore.Value) Finish(1);
                else if (BlueScore.Value > RedScore.Value) Finish(2);
                else Finish(3);
                return;
            }

            for (int i = respawnQueue.Count - 1; i >= 0; i--)
            {
                var e = respawnQueue[i];
                if (e.Player == null || !e.Player.NetworkObject.IsSpawned)
                {
                    respawnQueue.RemoveAt(i);
                    continue;
                }
                if (Time.time >= e.RespawnAt)
                {
                    e.Player.ServerRespawn(TeamSpawn(e.Player.NetTeam.Value));
                    respawnQueue.RemoveAt(i);
                }
            }
        }

        void Finish(byte result)
        {
            Result.Value = result;
            respawnQueue.Clear();
        }

        /// <summary>按队伍取一个出生点（带地形高度）。</summary>
        public Vector3 TeamSpawn(byte team)
        {
            var spawns = team == 0 ? NetConfig.TdmRedSpawns : NetConfig.TdmBlueSpawns;
            Vector3 spawn = spawns[Random.Range(0, spawns.Length)];
            var world = Object.FindObjectOfType<ErangelGenerator>();
            float y = world != null ? world.SampleHeight(spawn) : 0f;
            return new Vector3(spawn.x, y + 0.2f, spawn.z);
        }
    }
}
