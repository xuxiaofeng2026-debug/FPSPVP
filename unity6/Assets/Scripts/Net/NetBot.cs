using Unity.Netcode;
using UnityEngine;

namespace COVEPVP.Net
{
    /// <summary>
    /// 联机 Bot AI：全部模拟在服务器侧跑，位置/血量/状态通过 NetworkVariable 复制给客户端。
    /// 寻路后续可替换为 A* Pathfinding；当前沿地面平面巡逻、逼近最近玩家。
    /// </summary>
    public class NetBot : NetworkBehaviour
    {
        public NetworkVariable<Vector3> NetPosition = new NetworkVariable<Vector3>(
            Vector3.zero, NetworkVariableReadPermission.Everyone, NetworkVariableWritePermission.Server);

        public NetworkVariable<Quaternion> NetRotation = new NetworkVariable<Quaternion>(
            Quaternion.identity, NetworkVariableReadPermission.Everyone, NetworkVariableWritePermission.Server);

        public NetworkVariable<int> NetHealth = new NetworkVariable<int>(
            100, NetworkVariableReadPermission.Everyone, NetworkVariableWritePermission.Server);

        public NetworkVariable<byte> NetState = new NetworkVariable<byte>(
            0, NetworkVariableReadPermission.Everyone, NetworkVariableWritePermission.Server); // 0 存活 1 淘汰

        /// <summary>队伍：0 红 / 1 蓝 / 2 未分配（大逃杀不使用）。</summary>
        public NetworkVariable<byte> NetTeam = new NetworkVariable<byte>(
            2, NetworkVariableReadPermission.Everyone, NetworkVariableWritePermission.Server);

        float speed = 3.4f;
        float thinkTimer;
        float fireTimer;
        Vector3 destination;
        HumanRig rig;
        NetZone zoneCache;

        public override void OnNetworkSpawn()
        {
            base.OnNetworkSpawn();
            Color main, dark;
            if (NetTeam.Value == 0)      // 红队：暗红/棕红
            { main = new Color(0.55f, 0.22f, 0.18f); dark = new Color(0.30f, 0.13f, 0.12f); }
            else if (NetTeam.Value == 1)  // 蓝队：藏蓝
            { main = new Color(0.18f, 0.28f, 0.55f); dark = new Color(0.12f, 0.17f, 0.32f); }
            else                          // 大逃杀：随机绿灰
            { main = new Color(Random.Range(0.26f, 0.42f), Random.Range(0.28f, 0.40f), Random.Range(0.20f, 0.30f));
              dark = new Color(Random.Range(0.18f, 0.26f), Random.Range(0.19f, 0.27f), Random.Range(0.17f, 0.24f)); }
            rig = HumanRig.Build(transform, main, dark, Random.value > 0.35f);
            NetPosition.Value = transform.position;
            PickDestination();
        }

        void Update()
        {
            if (NetState.Value == 1) return;

            if (IsServer) TickServer();
            else ApplyReplicated();
        }

        void TickServer()
        {
            var target = FindNearestPlayer(out float dist);

            // 安全区：已在圈外时优先向圈内跑，不再巡逻/追猎。
            if (zoneCache == null) zoneCache = FindObjectOfType<NetZone>();
            bool outside = false;
            Vector3 zoneCenter = destination;
            if (zoneCache != null)
            {
                Vector2 rel = new Vector2(transform.position.x - zoneCache.NetCenter.Value.x,
                    transform.position.z - zoneCache.NetCenter.Value.y);
                outside = rel.magnitude > zoneCache.NetRadius.Value;
                zoneCenter = new Vector3(zoneCache.NetCenter.Value.x, 0f, zoneCache.NetCenter.Value.y);
            }

            thinkTimer -= Time.deltaTime;
            if (thinkTimer <= 0f)
            {
                thinkTimer = Random.Range(0.6f, 1.4f);
                if (dist > 220f || Random.value < 0.15f) PickDestination();
            }

            Vector3 moveTarget = outside
                ? zoneCenter
                : ((dist < 130f && target != null) ? target.transform.position : destination);
            Vector3 flat = moveTarget - transform.position;
            flat.y = 0f;

            if (flat.magnitude > 2.5f)
            {
                Vector3 dir = flat.normalized;
                Vector3 next = transform.position + dir * speed * Time.deltaTime;
                var world = FindObjectOfType<ErangelGenerator>();
                next.y = world != null ? world.SampleHeight(next) + 0.05f : next.y;
                transform.position = next;
                transform.rotation = Quaternion.Slerp(transform.rotation, Quaternion.LookRotation(dir), Time.deltaTime * 6f);
            }

            if (rig != null) rig.Tick(flat.magnitude > 2.5f ? speed : 0f, false, true, Time.deltaTime);

            if (target != null && dist < 150f)
            {
                fireTimer -= Time.deltaTime;
                if (fireTimer <= 0f)
                {
                    fireTimer = Random.Range(1.0f, 1.8f);
                    float hitChance = Mathf.Clamp01(0.75f - dist / 260f);
                    if (Random.value < hitChance)
                    {
                        target.ApplyDamageServer(Random.Range(7f, 14f), null);
                    }
                }
            }

            NetPosition.Value = transform.position;
            NetRotation.Value = transform.rotation;
        }

        NetPlayer FindNearestPlayer(out float dist)
        {
            dist = float.MaxValue;
            NetPlayer best = null;
            var players = Object.FindObjectsOfType<NetPlayer>();
            foreach (var p in players)
            {
                if (p == null || p.IsDead) continue;
                // 团队死斗：不找同队玩家。
                if (NetConfig.SelectedMode == NetConfig.GameMode.TeamDeathmatch
                    && NetTeam.Value != 2 && p.NetTeam.Value == NetTeam.Value) continue;
                float d = Vector3.Distance(transform.position, p.transform.position);
                if (d < dist) { dist = d; best = p; }
            }
            return best;
        }

        void PickDestination()
        {
            Vector2 off = Random.insideUnitCircle * 120f;
            var world = FindObjectOfType<ErangelGenerator>();
            float x = Mathf.Clamp(transform.position.x + off.x, 400f, ErangelGenerator.MapSize - 400f);
            float z = Mathf.Clamp(transform.position.z + off.y, 400f, ErangelGenerator.MapSize - 400f);
            destination = new Vector3(x, world != null ? world.SampleHeight(new Vector3(x, 0, z)) : 0f, z);
        }

        void ApplyReplicated()
        {
            transform.position = Vector3.Lerp(transform.position, NetPosition.Value, Time.deltaTime * 12f);
            transform.rotation = Quaternion.Slerp(transform.rotation, NetRotation.Value, Time.deltaTime * 12f);
        }

        /// <summary>服务器侧扣血，归零淘汰。</summary>
        public void ApplyDamageServer(float amount, NetPlayer killer)
        {
            if (!IsServer || NetState.Value == 1) return;
            int hp = NetHealth.Value - Mathf.RoundToInt(amount);
            NetHealth.Value = Mathf.Max(0, hp);
            if (hp <= 0)
            {
                NetState.Value = 1;
                if (killer != null) killer.NetKills.Value += 1;
                NetworkObject.Despawn();
            }
        }

        /// <summary>服务器侧在随机据点周围生成 Bot（大逃杀，无队伍）。</summary>
        public static NetBot Spawn(Vector3 pos) => Spawn(pos, 2);

        /// <summary>服务器侧在指定队伍出生点生成 Bot（团队死斗分队）。</summary>
        public static NetBot Spawn(Vector3 pos, byte team)
        {
            var go = new GameObject("NetBot");
            go.transform.position = pos;
            go.AddComponent<NetworkObject>();
            var bot = go.AddComponent<NetBot>();
            bot.NetworkObject.Spawn();
            bot.NetTeam.Value = team;
            return bot;
        }
    }
}
