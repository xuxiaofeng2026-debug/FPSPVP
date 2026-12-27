using System.Collections.Generic;
using UnityEngine;

/// <summary>运输机（C-130 风格）：双翼四发螺旋桨、尾翼、起落架舱、可跳伞的尾门。</summary>
public class TransportPlane : MonoBehaviour
{
    public Transform CabinAnchor;
    public Transform DoorAnchor;
    Transform[] props;
    float propSpin;
    public float Speed = 92f;

    static Mesh cyl, sph;
    static Mesh Cyl { get { if (cyl == null) { var g = GameObject.CreatePrimitive(PrimitiveType.Cylinder); cyl = g.GetComponent<MeshFilter>().sharedMesh; Object.Destroy(g); } return cyl; } }
    static Mesh Sph { get { if (sph == null) { var g = GameObject.CreatePrimitive(PrimitiveType.Sphere); sph = g.GetComponent<MeshFilter>().sharedMesh; Object.Destroy(g); } return sph; } }

    static GameObject Part(Transform parent, Mesh mesh, Material mat, Vector3 pos, Vector3 scale, Vector3 euler, string name)
    {
        var go = new GameObject(name);
        go.transform.SetParent(parent, false);
        go.transform.localPosition = pos;
        go.transform.localRotation = Quaternion.Euler(euler);
        go.transform.localScale = scale;
        go.AddComponent<MeshFilter>().sharedMesh = mesh;
        var mr = go.AddComponent<MeshRenderer>();
        mr.sharedMaterial = mat;
        mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        return go;
    }

    public static TransportPlane Build(Vector3 pos, Quaternion rot)
    {
        var root = new GameObject("TransportPlane");
        root.transform.position = pos;
        root.transform.rotation = rot;
        var tp = root.AddComponent<TransportPlane>();

        var drab = Art.FromTex("m_plane", MeshUtils.NoiseTexture(new Color(0.30f, 0.33f, 0.26f), 0.25f, 128), 4f, 0.25f, 0.2f);
        var dark = Art.FromTex("m_planedark", Art.MetalTex(), 3f, 0.4f, 0.6f);
        var glass = MeshUtils.Mat(new Color(0.18f, 0.24f, 0.28f), MeshUtils.SolidShaders);

        // 机身（八棱柱用缩放圆柱近似）+ 机头 + 尾锥
        Part(root.transform, Cyl, drab, new Vector3(0f, 0f, 0f), new Vector3(2.9f, 11f, 2.9f), new Vector3(90f, 0f, 0f), "Fuselage");
        Part(root.transform, Sph, drab, new Vector3(0f, 0.1f, 11.6f), new Vector3(2.7f, 2.5f, 3.4f), Vector3.zero, "Nose");
        Part(root.transform, Sph, drab, new Vector3(0f, 0.3f, -11.8f), new Vector3(2.2f, 1.8f, 4.2f), Vector3.zero, "TailCone");
        Part(root.transform, Cyl, dark, new Vector3(0f, 0.35f, -12.4f), new Vector3(1.5f, 2.2f, 1.5f), new Vector3(90f, 0f, 0f), "TailBoom");

        // 驾驶舱风挡
        Part(root.transform, MeshUtils.Cube, glass, new Vector3(0f, 0.95f, 11.2f), new Vector3(2.1f, 0.9f, 1.2f), new Vector3(-18f, 0f, 0f), "CockpitGlass");
        Part(root.transform, MeshUtils.Cube, dark, new Vector3(0f, 0.55f, 10.2f), new Vector3(2.4f, 1.2f, 0.4f), Vector3.zero, "CockpitFrame");

        // 主翼
        Part(root.transform, MeshUtils.Cube, drab, new Vector3(0f, 0.15f, 1.2f), new Vector3(38f, 0.55f, 5.2f), Vector3.zero, "Wing");
        Part(root.transform, MeshUtils.Cube, drab, new Vector3(0f, 0.18f, 1.2f), new Vector3(38f, 0.22f, 1.0f), new Vector3(0f, 0f, 0f), "WingSpar");
        // 翼尖小翼
        Part(root.transform, MeshUtils.Cube, drab, new Vector3(-18.6f, 0.9f, 1.2f), new Vector3(0.35f, 1.4f, 3.4f), new Vector3(0f, 0f, 6f), "WingletL");
        Part(root.transform, MeshUtils.Cube, drab, new Vector3(18.6f, 0.9f, 1.2f), new Vector3(0.35f, 1.4f, 3.4f), new Vector3(0f, 0f, -6f), "WingletR");

        // 四台发动机 + 螺旋桨
        var props = new List<Transform>();
        for (int i = 0; i < 4; i++)
        {
            float x = (i < 2 ? -1f : 1f) * (i % 2 == 0 ? 7.5f : 12.5f);
            var nac = Part(root.transform, Cyl, dark, new Vector3(x, -0.35f, 2.6f), new Vector3(1.5f, 2.2f, 1.5f), new Vector3(90f, 0f, 0f), "Engine" + i);
            var propRoot = new GameObject("Prop" + i);
            propRoot.transform.SetParent(root.transform, false);
            propRoot.transform.localPosition = new Vector3(x, -0.35f, 3.9f);
            props.Add(propRoot.transform);
            for (int b = 0; b < 4; b++)
            {
                var blade = Part(propRoot.transform, MeshUtils.Cube, dark,
                    Vector3.zero, new Vector3(0.22f, 2.4f, 0.08f), new Vector3(0f, 0f, b * 45f), "Blade" + i + "_" + b);
                blade.transform.localPosition = Quaternion.Euler(0f, 0f, b * 45f) * new Vector3(0f, 1.2f, 0f);
            }
            Part(propRoot.transform, Cyl, dark, new Vector3(0f, 0f, 0.1f), new Vector3(0.5f, 0.25f, 0.5f), new Vector3(90f, 0f, 0f), "Spinner" + i);
        }

        // 尾翼
        Part(root.transform, MeshUtils.Cube, drab, new Vector3(0f, 4.2f, -12.6f), new Vector3(0.6f, 5.4f, 3.2f), new Vector3(6f, 0f, 0f), "Fin");
        Part(root.transform, MeshUtils.Cube, drab, new Vector3(0f, 1.2f, -11.6f), new Vector3(11f, 0.35f, 2.6f), Vector3.zero, "Stabilizer");

        // 起落架舱 + 尾门
        Part(root.transform, MeshUtils.Cube, dark, new Vector3(-1.6f, -1.6f, 0.5f), new Vector3(0.9f, 0.8f, 5.0f), Vector3.zero, "GearPodL");
        Part(root.transform, MeshUtils.Cube, dark, new Vector3(1.6f, -1.6f, 0.5f), new Vector3(0.9f, 0.8f, 5.0f), Vector3.zero, "GearPodR");
        Part(root.transform, MeshUtils.Cube, dark, new Vector3(0f, -1.3f, -8.4f), new Vector3(2.4f, 0.25f, 3.6f), new Vector3(-12f, 0f, 0f), "Ramp");

        // 侧门（跳伞口）：开口用暗色块表示
        Part(root.transform, MeshUtils.Cube, glass, new Vector3(-1.55f, 0.1f, 1.8f), new Vector3(0.12f, 1.7f, 1.6f), Vector3.zero, "SideDoor");

        var cabin = new GameObject("CabinAnchor");
        cabin.transform.SetParent(root.transform, false);
        cabin.transform.localPosition = new Vector3(-0.9f, 0.2f, 1.9f);
        tp.CabinAnchor = cabin.transform;

        var door = new GameObject("DoorAnchor");
        door.transform.SetParent(root.transform, false);
        door.transform.localPosition = new Vector3(-1.8f, -0.2f, 1.8f);
        tp.DoorAnchor = door.transform;

        tp.props = props.ToArray();
        return tp;
    }

    void Update()
    {
        propSpin += Time.deltaTime * 2400f;
        if (props != null)
            for (int i = 0; i < props.Length; i++)
                if (props[i] != null) props[i].localRotation = Quaternion.Euler(0f, 0f, propSpin * (i % 2 == 0 ? 1f : -1f));
    }
}
