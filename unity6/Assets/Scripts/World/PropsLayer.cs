using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// 真实道具层：用资源包里的 CC0 扫描模型（军用木箱、旧军用箱、混凝土路障、油桶、塑料箱、岩石）
/// 在艾伦格地图上散布成掩体/物资点；资源包缺失时自动什么都不做。
/// </summary>
public class PropsLayer : MonoBehaviour
{
    static readonly string[] Names =
    {
        "wooden_military_crate",
        "old_military_crate",
        "concrete_road_barrier",
        "barrel_03",
        "plastic_crate_01",
        "rock_07"
    };

    static readonly int[] Counts = { 46, 30, 34, 40, 24, 40 };

    public int Spawned;

    public void Scatter(ErangelGenerator world)
    {
        if (world == null) return;

        int total = 0;
        for (int n = 0; n < Names.Length; n++)
        {
            GameObject prefab = null;
            try { prefab = AssetPack.Model(Names[n]); } catch { prefab = null; }
            if (prefab == null) continue;

            int count = Counts[Mathf.Min(n, Counts.Length - 1)];
            for (int i = 0; i < count; i++)
            {
                float x = Random.Range(700f, ErangelGenerator.MapSize - 700f);
                float z = Random.Range(700f, ErangelGenerator.MapSize - 700f);

                float y;
                try { y = world.SampleHeight(new Vector3(x, 500f, z)); }
                catch { continue; }

                if (y < 3f) continue;          // 水面上不摆
                if (y > 220f) continue;        // 山尖不摆

                GameObject go = null;
                try
                {
                    go = Instantiate(prefab, new Vector3(x, y, z),
                        Quaternion.Euler(0f, Random.Range(0f, 360f), 0f), transform);
                    go.name = Names[n];
                    go.transform.localScale = Vector3.one;
                }
                catch { continue; }
                if (go == null) continue;

                NormalizeScale(go, 2.6f);
                AddCollider(go);
                TotalOptimize(go);
                total++;
            }
        }

        Spawned = total;
        Debug.Log("[COVEPVP] 真实道具实例数=" + total);
    }

    /// <summary>外部模型单位可能不是米：按包围盒把过大的模型收到合理尺寸。</summary>
    static void NormalizeScale(GameObject go, float maxHeight)
    {
        try
        {
            var rends = go.GetComponentsInChildren<Renderer>();
            if (rends == null || rends.Length == 0) return;
            Bounds b = rends[0].bounds;
            for (int i = 1; i < rends.Length; i++) b.Encapsulate(rends[i].bounds);
            float h = Mathf.Max(b.size.x, Mathf.Max(b.size.y, b.size.z));
            if (h > maxHeight && h > 0.001f)
            {
                float k = maxHeight / h;
                go.transform.localScale = go.transform.localScale * k;
            }
            else if (h < 0.05f && h > 0.0001f)
            {
                float k = 0.5f / h;
                go.transform.localScale = go.transform.localScale * k;
            }
        }
        catch { }
    }

    static void AddCollider(GameObject go)
    {
        try
        {
            var rends = go.GetComponentsInChildren<Renderer>();
            if (rends == null || rends.Length == 0) return;
            Bounds b = rends[0].bounds;
            for (int i = 1; i < rends.Length; i++) b.Encapsulate(rends[i].bounds);

            var col = go.AddComponent<BoxCollider>();
            col.center = go.transform.InverseTransformPoint(b.center);
            Vector3 s = go.transform.lossyScale;
            col.size = new Vector3(b.size.x / Mathf.Max(0.01f, s.x),
                                   b.size.y / Mathf.Max(0.01f, s.y),
                                   b.size.z / Mathf.Max(0.01f, s.z));
        }
        catch { }
    }

    static void TotalOptimize(GameObject go)
    {
        try
        {
            foreach (var r in go.GetComponentsInChildren<Renderer>())
            {
                r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.On;
                r.receiveShadows = true;
                r.lightProbeUsage = UnityEngine.Rendering.LightProbeUsage.Off;
            }
        }
        catch { }
    }
}
