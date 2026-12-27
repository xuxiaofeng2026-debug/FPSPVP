using Unity.Collections;
using Unity.Netcode;
using UnityEngine;

namespace COVEPVP.Net
{
    /// <summary>
    /// 联机玩家网络实体。
    /// 服务器权威：位置/旋转/血量/护甲/击杀/跳伞状态全部由服务器写入 NetworkVariable；
    /// 客户端只通过 ServerRpc 上报意图（开火、跳伞、开伞、换弹、切枪），不直接改服务器状态。
    ///
    /// 本地手感层（移动、滑铲、瞄准、换弹动画、后坐力、武器手感）由 PlayerFPS / FPS Engine 承担，
    /// NetPlayer 只负责把本地意图送上去、把远端状态拉回来。
    /// </summary>
    public class NetPlayer : NetworkBehaviour
    {
        public static NetPlayer Local { get; private set; }

        // ------------------------------------------------ 状态网络变量
        public NetworkVariable<Vector3> NetPosition = new NetworkVariable<Vector3>(
            Vector3.zero, NetworkVariableReadPermission.Everyone, NetworkVariableWritePermission.Server);

        public NetworkVariable<Quaternion> NetRotation = new NetworkVariable<Quaternion>(
            Quaternion.identity, NetworkVariableReadPermission.Everyone, NetworkVariableWritePermission.Server);

        public NetworkVariable<int> NetHealth = new NetworkVariable<int>(
            100, NetworkVariableReadPermission.Everyone, NetworkVariableWritePermission.Server);

        public NetworkVariable<int> NetArmor = new NetworkVariable<int>(
            0, NetworkVariableReadPermission.Everyone, NetworkVariableWritePermission.Server);

        public NetworkVariable<int> NetKills = new NetworkVariable<int>(
            0, NetworkVariableReadPermission.Everyone, NetworkVariableWritePermission.Server);

        /// <summary>队伍：0 红队 / 1 蓝队 / 2 未分配（大逃杀模式不使用）。</summary>
        public NetworkVariable<byte> NetTeam = new NetworkVariable<byte>(
            2, NetworkVariableReadPermission.Everyone, NetworkVariableWritePermission.Server);

        /// <summary>0 运输机 / 1 自由落体 / 2 伞降 / 3 地面 / 4 倒地淘汰。</summary>
        public NetworkVariable<byte> NetState = new NetworkVariable<byte>(
            0, NetworkVariableReadPermission.Everyone, NetworkVariableWritePermission.Server);

        public NetworkVariable<FixedString64Bytes> NetNick = new NetworkVariable<FixedString64Bytes>(
            "Player", NetworkVariableReadPermission.Everyone, NetworkVariableWritePermission.Server);

        /// <summary>本机挂在同一物体上的本地手感控制器（单机/联机本地玩家复用）。</summary>
        [HideInInspector] public PlayerFPS LocalCtrl;

        float syncTimer;
        float lastFireTime;

        public bool IsDead => NetState.Value == 4;
        public int Health => NetHealth.Value;
        public int Armor => NetArmor.Value;
        public int Kills => NetKills.Value;
        public bool IsTeamAssigned => NetTeam.Value != 2;

        /// <summary>是否与目标同队（未分配队伍时不视为同队）。</summary>
        public bool SameTeam(NetPlayer other)
        {
            if (other == null) return false;
            return NetTeam.Value != 2 && NetTeam.Value == other.NetTeam.Value;
        }

        public override void OnNetworkSpawn()
        {
            base.OnNetworkSpawn();

            LocalCtrl = GetComponent<PlayerFPS>();
            if (LocalCtrl != null) LocalCtrl.IsRemote = !IsOwner;

            if (IsOwner) Local = this;

            if (IsServer && NetConfig.SelectedMode == NetConfig.GameMode.TeamDeathmatch)
                TeamDeathmatchDirector.Instance?.AssignPlayer(this);

            if (IsServer)
            {
                NetHealth.Value = 100;
                NetArmor.Value = 0;
                NetKills.Value = 0;
                NetState.Value = 0;
            }

            ApplyReplicated();
        }

        public override void OnNetworkDespawn()
        {
            base.OnNetworkDespawn();
            if (Local == this) Local = null;
        }

        void Update()
        {
            if (IsOwner)
            {
                // 本地预测先行，按固定间隔把意图/位置上报服务器。
                syncTimer -= Time.deltaTime;
                if (syncTimer <= 0f)
                {
                    syncTimer = NetConfig.SyncInterval;
                    if (IsServer)
                    {
                        WriteOwnStateToServer();
                    }
                    else if (LocalCtrl != null)
                    {
                        ReportTransformServerRpc(LocalCtrl.transform.position, LocalCtrl.transform.rotation);
                    }
                }
            }
            else
            {
                ApplyReplicated();
            }
        }

        // ------------------------------------------------ 状态上报（客户端 → 服务器）
        [ServerRpc]
        void ReportTransformServerRpc(Vector3 pos, Quaternion rot)
        {
            NetPosition.Value = pos;
            NetRotation.Value = rot;
        }

        void WriteOwnStateToServer()
        {
            if (LocalCtrl == null) return;
            NetPosition.Value = LocalCtrl.transform.position;
            NetRotation.Value = LocalCtrl.transform.rotation;
        }

        /// <summary>远端玩家按复制到的网络姿态插值贴地。</summary>
        void ApplyReplicated()
        {
            if (IsOwner) return;
            transform.position = Vector3.Lerp(transform.position, NetPosition.Value, Time.deltaTime * 14f);
            transform.rotation = Quaternion.Slerp(transform.rotation, NetRotation.Value, Time.deltaTime * 14f);
        }

        // ------------------------------------------------ 开火（服务器权威命中判定）
        /// <summary>本机玩家请求开火：上报枪口起点、朝向与武器编号，命中由服务器射线判定。</summary>
        public void RequestFire(Vector3 origin, Vector3 dir, int weaponId)
        {
            if (!IsOwner || IsDead) return;
            FireServerRpc(origin, dir, weaponId);
        }

        [ServerRpc]
        void FireServerRpc(Vector3 origin, Vector3 dir, int weaponId)
        {
            // 基础射速兜底：防止客户端刷请求。
            float now = Time.time;
            if (now - lastFireTime < 60f / 900f) return;
            lastFireTime = now;

            dir.Normalize();
            const float range = 400f;
            RaycastHit hit;
            Vector3 end = origin + dir * range;

            if (Physics.Raycast(origin, dir, out hit, range, ~0, QueryTriggerInteraction.Ignore))
            {
                end = hit.point;
                var target = hit.collider.GetComponentInParent<NetPlayer>();
                if (target != null && !target.IsDead && target != this)
                {
                    // 团队死斗：友方不可伤；大逃杀不做队伍判定。
                    bool friendly = NetConfig.SelectedMode == NetConfig.GameMode.TeamDeathmatch && SameTeam(target);
                    if (!friendly)
                    {
                        float dmg = CombatAuthoritative.DamageForWeapon(weaponId);
                        target.ApplyDamageServer(dmg, this);
                    }
                }
            }

            // 曳光与命中表现同步给其他客户端。
            BroadcastTracerClientRpc(origin, end, NetworkObjectId);
        }

        [ClientRpc]
        void BroadcastTracerClientRpc(Vector3 origin, Vector3 end, ulong shooterId)
        {
            if (IsOwner) return; // 本机开火的曳光由本地手感层自己表现
            SimpleObjectPool.ShowTracer(origin, end, shooterId == NetworkObjectId);
        }

        // ------------------------------------------------ 跳伞状态（服务器权威流转）
        /// <summary>请求跳出运输机。</summary>
        public void RequestJumpOutOfPlane()
        {
            if (IsServer) SetState(1);
            else JumpOutOfPlaneServerRpc();
        }

        [ServerRpc]
        void JumpOutOfPlaneServerRpc()
        {
            SetState(1);
        }

        /// <summary>请求开伞。</summary>
        public void RequestOpenChute()
        {
            OpenChuteServerRpc();
        }

        [ServerRpc]
        void OpenChuteServerRpc()
        {
            if (NetState.Value == 1) SetState(2);
        }

        /// <summary>落地状态由服务器在高度校验后置为地面。</summary>
        public void ReportLandedServer()
        {
            if (!IsServer) return;
            SetState(3);
        }

        void SetState(byte state)
        {
            NetState.Value = state;
        }

        // ------------------------------------------------ 伤害（只允许服务器结算）
        /// <summary>服务器结算伤害：先护甲减伤，再扣血，归零进入淘汰。</summary>
        public void ApplyDamageServer(float amount, NetPlayer killer)
        {
            if (!IsServer || IsDead) return;
            // 团队死斗：防御性同队拦截（命中阶段已过滤，此处兜底）。
            if (NetConfig.SelectedMode == NetConfig.GameMode.TeamDeathmatch && SameTeam(killer)) return;

            float remaining = amount;
            if (NetArmor.Value > 0)
            {
                int absorb = Mathf.Min(NetArmor.Value, Mathf.RoundToInt(remaining * 0.6f));
                NetArmor.Value -= absorb;
                remaining -= absorb;
            }

            int hp = NetHealth.Value - Mathf.RoundToInt(remaining);
            NetHealth.Value = Mathf.Max(0, hp);

            if (hp <= 0)
            {
                SetState(4);
                if (killer != null && killer != this)
                {
                    killer.NetKills.Value += 1;
                    BroadcastKillFeedClientRpc(killer.NetNick.Value, NetNick.Value);
                }
                // 团队死斗：交由导演计分并排队重生。
                if (NetConfig.SelectedMode == NetConfig.GameMode.TeamDeathmatch)
                {
                    TeamDeathmatchDirector.Instance?.OnPlayerKilled(this, killer);
                }
            }
        }

        /// <summary>服务器侧重生（TDM）：重置血甲/状态，传送到指定出生点，并通知本机控制器就地复活。</summary>
        public void ServerRespawn(Vector3 spawn)
        {
            if (!IsServer) return;
            NetHealth.Value = 100;
            NetArmor.Value = 0;
            NetState.Value = 3;
            NetPosition.Value = spawn;
            transform.position = spawn;
            RespawnClientRpc(spawn);
        }

        [ClientRpc]
        void RespawnClientRpc(Vector3 spawn)
        {
            if (LocalCtrl != null) LocalCtrl.RespawnInPlace(spawn);
        }

        /// <summary>服务器侧回复甲/血数值（拾取后调用）。</summary>
        public void ApplyHealArmorServer(int heal, int armor)
        {
            if (!IsServer) return;
            if (heal > 0) NetHealth.Value = Mathf.Min(100, NetHealth.Value + heal);
            if (armor > 0) NetArmor.Value = Mathf.Min(100, NetArmor.Value + armor);
        }

        [ClientRpc]
        void BroadcastKillFeedClientRpc(FixedString64Bytes killer, FixedString64Bytes victim)
        {
            if (HudUI.Instance != null) HudUI.Instance.Toast(killer.ToString() + " 淘汰了 " + victim.ToString());
        }
    }
}
