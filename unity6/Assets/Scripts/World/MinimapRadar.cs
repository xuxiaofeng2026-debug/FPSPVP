using UnityEngine;
using COVEPVP.Net;

/// <summary>
/// 俯视小地图（雷达）：显示本地玩家箭头、队友/敌方位置、安全区边界圈、空投位置。
/// 纯表现层，只读网络实体的复制位置；不做任何上报或状态修改。
/// 大逃杀 / 团队死斗共用。
/// </summary>
public class MinimapRadar : MonoBehaviour
{
    Rect box;
    Texture2D dot;
    Transform localTransform;

    const float MapSize = ErangelGenerator.MapSize;

    /// <summary>由启动引导装配：传入本机玩家变换。</summary>
    public void Init(Transform local)
    {
        localTransform = local;
        float size = 256f;
        box = new Rect(24f, 96f, size, size);

        dot = new Texture2D(8, 8, TextureFormat.RGBA32, false);
        Color32 white = new Color32(255, 255, 255, 255);
        for (int y = 0; y < 8; y++)
            for (int x = 0; x < 8; x++)
                dot.SetPixel(x, y, white);
        dot.filterMode = FilterMode.Point;
        dot.Apply();
    }

    void OnGUI()
    {
        if (dot == null) return;

        // 背景板
        GUI.color = new Color(0f, 0f, 0f, 0.42f);
        GUI.DrawTexture(box, dot);
        GUI.color = Color.white;

        var zone = Object.FindObjectOfType<NetZone>();
        if (zone != null) DrawZone(zone);

        var crates = Object.FindObjectsOfType<NetAirdropCrate>();
        for (int i = 0; i < crates.Length; i++) DrawDot(crates[i].transform.position, Color.yellow, 10f);

        var players = Object.FindObjectsOfType<NetPlayer>();
        byte localTeam = NetPlayer.Local != null ? NetPlayer.Local.NetTeam.Value : (byte)2;
        for (int i = 0; i < players.Length; i++)
        {
            var p = players[i];
            if (p == NetPlayer.Local) continue;
            if (p.IsDead) continue;
            bool friendly = localTeam != 2 && p.NetTeam.Value == localTeam;
            Color c = friendly ? Color.green : Color.red;
            DrawDot(p.transform.position, c, friendly ? 12f : 10f);
        }

        // 本地玩家箭头
        if (localTransform != null) DrawLocalArrow();

        // 标题
        GUI.color = new Color(1f, 1f, 1f, 0.7f);
        GUI.Label(new Rect(box.x, box.y - 22f, 200f, 20f), "小地图");
        GUI.color = Color.white;
    }

    void DrawZone(NetZone zone)
    {
        Vector2 c = zone.NetCenter.Value;
        float r = zone.NetRadius.Value;
        float rPx = r / MapSize * box.width;
        var center = WorldToRadar(new Vector3(c.x, 0f, c.y));
        var ring = new Rect(center.x - rPx, center.y - rPx, rPx * 2f, rPx * 2f);
        GUI.color = new Color(0.25f, 0.75f, 1f, 0.18f);
        GUI.DrawTexture(ring, dot);
        GUI.color = new Color(0.3f, 0.85f, 1f, 0.8f);
        DrawRing(ring, 3f);
        GUI.color = Color.white;
    }

    void DrawRing(Rect r, float thickness)
    {
        GUI.DrawTexture(new Rect(r.x, r.y, r.width, thickness), dot);
        GUI.DrawTexture(new Rect(r.x, r.yMax - thickness, r.width, thickness), dot);
        GUI.DrawTexture(new Rect(r.x, r.y, thickness, r.height), dot);
        GUI.DrawTexture(new Rect(r.xMax - thickness, r.y, thickness, r.height), dot);
    }

    void DrawDot(Vector3 world, Color color, float size)
    {
        Vector2 p = WorldToRadar(world);
        GUI.color = color;
        GUI.DrawTexture(new Rect(p.x - size * 0.5f, p.y - size * 0.5f, size, size), dot);
        GUI.color = Color.white;
    }

    void DrawLocalArrow()
    {
        Vector2 p = WorldToRadar(localTransform.position);
        float yaw = localTransform.eulerAngles.y;
        Matrix4x4 restore = GUI.matrix;
        GUIUtility.RotateAroundPivot(-yaw, p);
        var arrow = new Rect(p.x - 8f, p.y - 8f, 16f, 16f);
        GUI.color = Color.white;
        GUI.DrawTexture(arrow, dot);
        GUI.matrix = restore;
    }

    Vector2 WorldToRadar(Vector3 w)
    {
        float half = MapSize * 0.5f;
        float dx = w.x - half;
        float dz = w.z - half;
        return new Vector2(
            box.x + box.width * 0.5f + dx / MapSize * box.width,
            box.y + box.height * 0.5f - dz / MapSize * box.width);
    }
}
