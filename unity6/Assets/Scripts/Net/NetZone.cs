using System.Collections.Generic;
using Unity.Netcode;
using UnityEngine;

namespace COVEPVP.Net
{
    /// <summary>
    /// 联机大逃杀毒圈（蓝圈）。服务器推进阶段与收缩节奏，所有玩家的圈外掉血由服务器结算；
    /// 客户端只根据 NetworkVariable 复制中心/半径/阶段做视觉表现。
    /// </summary>
    public class NetZone : NetworkBehaviour
    {
        public NetworkVariable<Vector2> NetCenter = new NetworkVariable<Vector2>(
            new Vector2(4000f, 4000f), NetworkVariableReadPermission.Everyone, NetworkVariableWritePermission.Server);

        public NetworkVariable<float> NetRadius = new NetworkVariable<float>(
            NetConfig.InitialRadius, NetworkVariableReadPermission.Everyone, NetworkVariableWritePermission.Server);

        public NetworkVariable<int> NetPhase = new NetworkVariable<int>(
            0, NetworkVariableReadPermission.Everyone, NetworkVariableWritePermission.Server);

        public NetworkVariable<float> NetTimeLeft = new NetworkVariable<float>(
            NetConfig.WaitTime, NetworkVariableReadPermission.Everyone, NetworkVariableWritePermission.Server);

        /// <summary>0 等待 / 1 正在收缩。</summary>
        public NetworkVariable<byte> NetShrinking = new NetworkVariable<byte>(
            0, NetworkVariableReadPermission.Everyone, NetworkVariableWritePermission.Server);

        bool shrinking;
        float targetRadius;
        Vector2 targetCenter;
        GameObject zoneWall;

        public override void OnNetworkSpawn()
        {
            base.OnNetworkSpawn();
            BuildZoneVisual();
            if (IsServer)
            {
                NetCenter.Value = new Vector2(4000f, 4000f);
                NetRadius.Value = NetConfig.ZoneRadii[0];
                targetRadius = NetRadius.Value;
                targetCenter = NetCenter.Value;
                NetTimeLeft.Value = NetConfig.WaitTime;
            }
        }

        void Update()
        {
            if (!IsServer) return;
            TickServer();
            UpdateZoneVisual();
        }

        void TickServer()
        {
            NetTimeLeft.Value -= Time.deltaTime;

            if (shrinking)
            {
                float k = Mathf.Clamp01(1f - NetTimeLeft.Value / NetConfig.ShrinkTime);
                NetRadius.Value = Mathf.Lerp(NetRadius.Value, targetRadius, Time.deltaTime * 1.6f);
                NetCenter.Value = Vector2.Lerp(NetCenter.Value, targetCenter, Time.deltaTime * 1.6f);

                if (NetTimeLeft.Value <= 0f)
                {
                    shrinking = false;
                    NetRadius.Value = targetRadius;
                    NetCenter.Value = targetCenter;
                    NetTimeLeft.Value = NetConfig.WaitTime;
                    NetShrinking.Value = 0;
                }
            }
            else if (NetTimeLeft.Value <= 0f)
            {
                int next = NetPhase.Value + 1;
                if (next >= NetConfig.ZoneRadii.Length)
                {
                    NetTimeLeft.Value = 999f;
                    return;
                }

                NetPhase.Value = next;
                targetRadius = NetConfig.ZoneRadii[next];
                float maxOff = Mathf.Max(0f, NetRadius.Value - targetRadius) * 0.6f;
                targetCenter = NetCenter.Value + Random.insideUnitCircle * maxOff;
                shrinking = true;
                NetTimeLeft.Value = NetConfig.ShrinkTime;
                NetShrinking.Value = 1;
            }

            // 圈外掉血（服务器结算）
            float dps = 3f + NetPhase.Value * 2f;
            var players = Object.FindObjectsOfType<NetPlayer>();
            foreach (var p in players)
            {
                if (p == null || p.IsDead) continue;
                Vector2 pos = new Vector2(p.transform.position.x, p.transform.position.z);
                if (Vector2.Distance(pos, NetCenter.Value) > NetRadius.Value)
                {
                    p.ApplyDamageServer(dps * Time.deltaTime, null);
                }
            }
        }

        // ------------------------------------------------ 客户端视觉
        void BuildZoneVisual()
        {
            zoneWall = new GameObject("BlueZone");
            var mf = zoneWall.AddComponent<MeshFilter>();
            var mr = zoneWall.AddComponent<MeshRenderer>();

            Mesh ring = new Mesh();
            const int seg = 96;
            var verts = new Vector3[seg * 4];
            var tris = new int[seg * 6];
            for (int i = 0; i < seg; i++)
            {
                float a0 = i / (float)seg * Mathf.PI * 2f;
                float a1 = (i + 1) / (float)seg * Mathf.PI * 2f;
                Vector3 p0 = new Vector3(Mathf.Cos(a0), 0f, Mathf.Sin(a0));
                Vector3 p1 = new Vector3(Mathf.Cos(a1), 0f, Mathf.Sin(a1));
                verts[i * 4 + 0] = p0;
                verts[i * 4 + 1] = p0 + Vector3.up;
                verts[i * 4 + 2] = p1;
                verts[i * 4 + 3] = p1 + Vector3.up;
                int b = i * 6;
                tris[b + 0] = i * 4 + 0; tris[b + 1] = i * 4 + 1; tris[b + 2] = i * 4 + 2;
                tris[b + 3] = i * 4 + 2; tris[b + 4] = i * 4 + 1; tris[b + 5] = i * 4 + 3;
            }
            ring.vertices = verts;
            ring.triangles = tris;
            ring.RecalculateNormals();
            mf.sharedMesh = ring;

            var tex = MeshUtils.SolidTexture(new Color(0.25f, 0.45f, 1f, 0.28f), 4);
            var mat = MeshUtils.Mat(Color.white, MeshUtils.TransparentShaders);
            if (mat != null) mat.mainTexture = tex;
            mr.sharedMaterial = mat;
            mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            mr.receiveShadows = false;
        }

        void UpdateZoneVisual()
        {
            if (zoneWall == null) return;
            zoneWall.transform.position = new Vector3(NetCenter.Value.x, 0f, NetCenter.Value.y);
            zoneWall.transform.localScale = new Vector3(NetRadius.Value, 320f, NetRadius.Value);
        }

        /// <summary>给 HUD 用的阶段文本。</summary>
        public string PhaseText
        {
            get
            {
                int left = Mathf.Max(0, Mathf.CeilToInt(NetTimeLeft.Value));
                return NetShrinking.Value == 1 ? ("安全区收缩中 " + left + "s") : ("下次缩圈 " + left + "s");
            }
        }
    }
}
