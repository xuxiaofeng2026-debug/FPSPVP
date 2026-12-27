using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// 拆件枪模：机匣、枪管、护木、导轨、准星、照门/瞄准镜、弹匣、握把、枪托、枪口装置全部按真实结构分件建模。
/// 返回的 root 本地 +Z 为枪口方向；muzzle 为枪口节点；sight 为照门位置。
/// </summary>
public static class WeaponModels
{
    class Parts
    {
        public List<CombineInstance> metal = new List<CombineInstance>();
        public List<CombineInstance> poly = new List<CombineInstance>();
        public List<CombineInstance> wood = new List<CombineInstance>();
        public List<CombineInstance> glass = new List<CombineInstance>();

        public void Box(List<CombineInstance> l, Vector3 c, Vector3 s, Vector3 e)
        {
            l.Add(MeshUtils.Box(c, s, Quaternion.Euler(e)));
        }

        public void Cyl(List<CombineInstance> l, Vector3 c, float r, float len, Vector3 e)
        {
            CombineInstance ci = new CombineInstance();
            ci.mesh = CylMesh;
            ci.transform = Matrix4x4.TRS(c, Quaternion.Euler(e) * Quaternion.Euler(90f, 0f, 0f), new Vector3(r * 2f, len * 0.5f, r * 2f));
            l.Add(ci);
        }
    }

    static Mesh cylMesh;
    static Mesh CylMesh
    {
        get
        {
            if (cylMesh == null)
            {
                var go = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
                cylMesh = go.GetComponent<MeshFilter>().sharedMesh;
                Object.Destroy(go);
            }
            return cylMesh;
        }
    }

    static Material metalMat, polyMat, woodMat, glassMat;
    static void EnsureMats()
    {
        if (metalMat != null) return;
        metalMat = Art.FromTex("m_gunmetal", Art.MetalTex(), 1.2f, 0.55f, 0.75f);
        polyMat = Art.FromTex("m_gunpoly", Art.MetalTex(), 3f, 0.22f, 0.05f);
        woodMat = Art.Wood;
        glassMat = MeshUtils.Mat(new Color(0.55f, 0.72f, 0.85f), MeshUtils.SolidShaders);
        if (glassMat != null && glassMat.HasProperty("_Glossiness")) glassMat.SetFloat("_Glossiness", 0.95f);
    }

    static GameObject Assemble(Parts p, string name, out Transform muzzle, out Transform sight)
    {
        EnsureMats();
        var root = new GameObject(name);
        AddPart(root.transform, p.metal, metalMat, "Metal");
        AddPart(root.transform, p.poly, polyMat, "Polymer");
        AddPart(root.transform, p.wood, woodMat, "Wood");
        AddPart(root.transform, p.glass, glassMat, "Glass");
        muzzle = new GameObject("Muzzle").transform;
        muzzle.SetParent(root.transform, false);
        sight = new GameObject("Sight").transform;
        sight.SetParent(root.transform, false);
        return root;
    }

    static void AddPart(Transform parent, List<CombineInstance> list, Material mat, string name)
    {
        if (list.Count == 0) return;
        var go = new GameObject(name);
        go.transform.SetParent(parent, false);
        var mf = go.AddComponent<MeshFilter>();
        var mr = go.AddComponent<MeshRenderer>();
        Mesh m = MeshUtils.Merge(list, name);
        mf.sharedMesh = m;
        mr.sharedMaterial = mat;
        mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.On;
    }

    // ---------------------------------------------------------------- M416
    public static GameObject M416(out Transform muzzle, out Transform sight)
    {
        var p = new Parts();
        // 机匣
        p.Box(p.metal, new Vector3(0f, 0f, 0.02f), new Vector3(0.058f, 0.095f, 0.40f), Vector3.zero);
        p.Box(p.poly, new Vector3(0f, -0.058f, 0.05f), new Vector3(0.05f, 0.05f, 0.26f), Vector3.zero);
        // 护木 + 导轨
        p.Box(p.poly, new Vector3(0f, 0.005f, 0.30f), new Vector3(0.062f, 0.072f, 0.30f), Vector3.zero);
        p.Box(p.poly, new Vector3(0f, 0.048f, 0.30f), new Vector3(0.05f, 0.012f, 0.30f), Vector3.zero);
        for (int i = 0; i < 6; i++)
            p.Box(p.poly, new Vector3(0f, 0.058f, 0.17f + i * 0.05f), new Vector3(0.056f, 0.008f, 0.014f), Vector3.zero);
        // 枪管 + 枪口
        p.Cyl(p.metal, new Vector3(0f, 0.014f, 0.52f), 0.0105f, 0.26f, Vector3.zero);
        p.Cyl(p.metal, new Vector3(0f, 0.014f, 0.66f), 0.0155f, 0.06f, Vector3.zero); // 消焰器
        // 弹匣（斜插）
        p.Box(p.poly, new Vector3(0f, -0.13f, 0.03f), new Vector3(0.038f, 0.20f, 0.075f), new Vector3(-8f, 0f, 0f));
        p.Box(p.poly, new Vector3(0f, -0.235f, 0.06f), new Vector3(0.036f, 0.10f, 0.07f), new Vector3(-24f, 0f, 0f));
        // 握把 + 扳机护圈
        p.Box(p.poly, new Vector3(0f, -0.115f, -0.11f), new Vector3(0.036f, 0.16f, 0.05f), new Vector3(14f, 0f, 0f));
        p.Box(p.metal, new Vector3(0f, -0.055f, -0.055f), new Vector3(0.03f, 0.006f, 0.055f), Vector3.zero);
        // 枪托
        p.Box(p.poly, new Vector3(0f, -0.005f, -0.27f), new Vector3(0.045f, 0.06f, 0.20f), Vector3.zero);
        p.Box(p.poly, new Vector3(0f, -0.02f, -0.39f), new Vector3(0.05f, 0.10f, 0.06f), Vector3.zero);
        // 提把 / 机械瞄准
        p.Box(p.metal, new Vector3(0f, 0.075f, 0.29f), new Vector3(0.012f, 0.05f, 0.012f), Vector3.zero);
        p.Box(p.metal, new Vector3(0f, 0.098f, 0.29f), new Vector3(0.030f, 0.008f, 0.012f), Vector3.zero);
        p.Box(p.metal, new Vector3(0f, 0.072f, -0.05f), new Vector3(0.035f, 0.022f, 0.012f), Vector3.zero);
        p.Box(p.metal, new Vector3(0f, 0.086f, -0.05f), new Vector3(0.010f, 0.012f, 0.008f), Vector3.zero);
        // 小握把（前握把）
        p.Box(p.poly, new Vector3(0f, -0.075f, 0.30f), new Vector3(0.032f, 0.09f, 0.04f), new Vector3(-6f, 0f, 0f));
        var go = Assemble(p, "M416", out muzzle, out sight);
        muzzle.localPosition = new Vector3(0f, 0.014f, 0.70f);
        sight.localPosition = new Vector3(0f, 0.09f, -0.05f);
        return go;
    }

    // ---------------------------------------------------------------- AKM
    public static GameObject AKM(out Transform muzzle, out Transform sight)
    {
        var p = new Parts();
        p.Box(p.metal, new Vector3(0f, 0f, 0.04f), new Vector3(0.056f, 0.085f, 0.34f), Vector3.zero);
        // 木质护木
        p.Box(p.wood, new Vector3(0f, 0.004f, 0.30f), new Vector3(0.062f, 0.075f, 0.24f), Vector3.zero);
        p.Box(p.wood, new Vector3(0f, 0.055f, 0.30f), new Vector3(0.05f, 0.04f, 0.14f), Vector3.zero);
        // 枪管 + 导气箍
        p.Cyl(p.metal, new Vector3(0f, 0.014f, 0.50f), 0.0105f, 0.24f, Vector3.zero);
        p.Cyl(p.metal, new Vector3(0f, 0.045f, 0.40f), 0.009f, 0.20f, Vector3.zero);  // 导气管
        p.Box(p.metal, new Vector3(0f, 0.03f, 0.47f), new Vector3(0.045f, 0.06f, 0.03f), Vector3.zero);
        p.Cyl(p.metal, new Vector3(0f, 0.014f, 0.63f), 0.017f, 0.075f, Vector3.zero); // 斜切枪口
        // 弯弹匣
        p.Box(p.metal, new Vector3(0f, -0.12f, 0.03f), new Vector3(0.036f, 0.19f, 0.07f), new Vector3(-10f, 0f, 0f));
        p.Box(p.metal, new Vector3(0f, -0.235f, 0.085f), new Vector3(0.034f, 0.13f, 0.065f), new Vector3(-30f, 0f, 0f));
        // 握把
        p.Box(p.wood, new Vector3(0f, -0.11f, -0.10f), new Vector3(0.036f, 0.15f, 0.05f), new Vector3(16f, 0f, 0f));
        // 木托
        p.Box(p.wood, new Vector3(0f, -0.02f, -0.26f), new Vector3(0.05f, 0.075f, 0.26f), new Vector3(4f, 0f, 0f));
        p.Box(p.wood, new Vector3(0f, -0.05f, -0.40f), new Vector3(0.052f, 0.11f, 0.055f), Vector3.zero);
        // 准星/照门
        p.Box(p.metal, new Vector3(0f, 0.085f, 0.42f), new Vector3(0.014f, 0.06f, 0.014f), Vector3.zero);
        p.Box(p.metal, new Vector3(0f, 0.115f, 0.42f), new Vector3(0.034f, 0.008f, 0.012f), Vector3.zero);
        p.Box(p.metal, new Vector3(0f, 0.07f, 0.19f), new Vector3(0.03f, 0.02f, 0.01f), Vector3.zero);
        var go = Assemble(p, "AKM", out muzzle, out sight);
        muzzle.localPosition = new Vector3(0f, 0.014f, 0.67f);
        sight.localPosition = new Vector3(0f, 0.07f, 0.19f);
        return go;
    }

    // ---------------------------------------------------------------- Kar98K（带瞄准镜）
    public static GameObject Kar98(out Transform muzzle, out Transform sight)
    {
        var p = new Parts();
        // 木质枪身
        p.Box(p.wood, new Vector3(0f, -0.02f, -0.05f), new Vector3(0.055f, 0.10f, 0.80f), Vector3.zero);
        p.Box(p.wood, new Vector3(0f, -0.075f, 0.30f), new Vector3(0.058f, 0.06f, 0.30f), Vector3.zero);
        p.Box(p.wood, new Vector3(0f, -0.01f, -0.52f), new Vector3(0.052f, 0.13f, 0.34f), new Vector3(-3f, 0f, 0f));
        p.Box(p.wood, new Vector3(0f, 0.055f, -0.30f), new Vector3(0.045f, 0.06f, 0.30f), new Vector3(-6f, 0f, 0f)); // 贴腮
        // 机匣 + 枪管
        p.Box(p.metal, new Vector3(0f, 0.035f, 0.02f), new Vector3(0.05f, 0.07f, 0.24f), Vector3.zero);
        p.Cyl(p.metal, new Vector3(0f, 0.03f, 0.50f), 0.0095f, 0.55f, Vector3.zero);
        p.Cyl(p.metal, new Vector3(0f, 0.03f, 0.78f), 0.0125f, 0.06f, Vector3.zero);
        // 枪栓（右侧拉柄）
        p.Cyl(p.metal, new Vector3(0.045f, 0.05f, -0.02f), 0.007f, 0.10f, new Vector3(0f, 0f, 0f));
        p.Cyl(p.metal, new Vector3(0.055f, 0.05f, -0.02f), 0.012f, 0.02f, new Vector3(0f, 90f, 0f));
        p.Box(p.metal, new Vector3(0.05f, 0.02f, -0.02f), new Vector3(0.03f, 0.05f, 0.035f), Vector3.zero);
        // 瞄准镜
        p.Cyl(p.poly, new Vector3(0f, 0.10f, -0.02f), 0.018f, 0.30f, Vector3.zero);
        p.Cyl(p.poly, new Vector3(0f, 0.10f, 0.13f), 0.026f, 0.05f, Vector3.zero);
        p.Cyl(p.glass, new Vector3(0f, 0.10f, 0.155f), 0.023f, 0.008f, Vector3.zero);
        p.Cyl(p.glass, new Vector3(0f, 0.10f, -0.17f), 0.020f, 0.008f, Vector3.zero);
        p.Box(p.metal, new Vector3(0f, 0.065f, -0.12f), new Vector3(0.02f, 0.05f, 0.02f), Vector3.zero);
        p.Box(p.metal, new Vector3(0f, 0.065f, 0.08f), new Vector3(0.02f, 0.05f, 0.02f), Vector3.zero);
        // 扳机
        p.Box(p.metal, new Vector3(0f, -0.03f, -0.08f), new Vector3(0.008f, 0.03f, 0.01f), Vector3.zero);
        var go = Assemble(p, "Kar98", out muzzle, out sight);
        muzzle.localPosition = new Vector3(0f, 0.03f, 0.80f);
        sight.localPosition = new Vector3(0f, 0.10f, 0.10f);
        return go;
    }

    // ---------------------------------------------------------------- UMP45
    public static GameObject UMP(out Transform muzzle, out Transform sight)
    {
        var p = new Parts();
        p.Box(p.poly, new Vector3(0f, 0f, 0.02f), new Vector3(0.06f, 0.09f, 0.28f), Vector3.zero);
        p.Box(p.poly, new Vector3(0f, -0.05f, 0.06f), new Vector3(0.05f, 0.05f, 0.20f), Vector3.zero);
        p.Box(p.poly, new Vector3(0f, 0.05f, 0.06f), new Vector3(0.045f, 0.014f, 0.24f), Vector3.zero);
        p.Cyl(p.metal, new Vector3(0f, 0.008f, 0.26f), 0.012f, 0.12f, Vector3.zero);
        p.Cyl(p.metal, new Vector3(0f, 0.008f, 0.33f), 0.016f, 0.03f, Vector3.zero);
        p.Box(p.poly, new Vector3(0f, -0.12f, 0.01f), new Vector3(0.038f, 0.19f, 0.06f), new Vector3(-6f, 0f, 0f));
        p.Box(p.poly, new Vector3(0f, -0.10f, -0.10f), new Vector3(0.035f, 0.14f, 0.05f), new Vector3(14f, 0f, 0f));
        p.Box(p.poly, new Vector3(0f, -0.01f, -0.20f), new Vector3(0.04f, 0.05f, 0.12f), Vector3.zero);
        p.Box(p.metal, new Vector3(0f, 0.012f, -0.27f), new Vector3(0.02f, 0.05f, 0.03f), Vector3.zero);
        p.Box(p.metal, new Vector3(0f, 0.075f, 0.18f), new Vector3(0.032f, 0.025f, 0.012f), Vector3.zero);
        p.Box(p.metal, new Vector3(0f, 0.075f, -0.06f), new Vector3(0.03f, 0.03f, 0.012f), Vector3.zero);
        var go = Assemble(p, "UMP45", out muzzle, out sight);
        muzzle.localPosition = new Vector3(0f, 0.008f, 0.36f);
        sight.localPosition = new Vector3(0f, 0.09f, -0.06f);
        return go;
    }

    // ---------------------------------------------------------------- S686 双管霰弹
    public static GameObject S686(out Transform muzzle, out Transform sight)
    {
        var p = new Parts();
        p.Cyl(p.metal, new Vector3(-0.015f, 0.012f, 0.42f), 0.014f, 0.70f, Vector3.zero);
        p.Cyl(p.metal, new Vector3(0.015f, 0.012f, 0.42f), 0.014f, 0.70f, Vector3.zero);
        p.Box(p.wood, new Vector3(0f, -0.01f, 0.28f), new Vector3(0.075f, 0.06f, 0.26f), Vector3.zero);
        p.Box(p.metal, new Vector3(0f, 0.01f, 0.02f), new Vector3(0.07f, 0.09f, 0.18f), Vector3.zero);
        p.Box(p.wood, new Vector3(0f, -0.02f, -0.22f), new Vector3(0.055f, 0.09f, 0.32f), new Vector3(6f, 0f, 0f));
        p.Box(p.wood, new Vector3(0f, -0.06f, -0.40f), new Vector3(0.052f, 0.12f, 0.06f), Vector3.zero);
        p.Box(p.wood, new Vector3(0f, -0.08f, -0.05f), new Vector3(0.04f, 0.10f, 0.05f), new Vector3(18f, 0f, 0f));
        p.Box(p.metal, new Vector3(0f, 0.06f, 0.74f), new Vector3(0.05f, 0.012f, 0.012f), Vector3.zero);
        var go = Assemble(p, "S686", out muzzle, out sight);
        muzzle.localPosition = new Vector3(0f, 0.012f, 0.78f);
        sight.localPosition = new Vector3(0f, 0.06f, 0.74f);
        return go;
    }

    public static GameObject Build(string name, out Transform muzzle, out Transform sight)
    {
        string n = (name ?? "").ToLowerInvariant();
        if (n.Contains("ak")) return AKM(out muzzle, out sight);
        if (n.Contains("kar") || n.Contains("awm") || n.Contains("m24") || n.Contains("m82")) return Kar98(out muzzle, out sight);
        if (n.Contains("1014") || n.Contains("s686") || n.Contains("shotgun")) return S686(out muzzle, out sight);
        if (n.Contains("uzi") || n.Contains("deagle") || n.Contains("m9") || n.Contains("pistol")) return UMP(out muzzle, out sight);
        return M416(out muzzle, out sight);
    }
}
