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

/// <summary>降落伞：拱形伞衣（分幅、条纹配色）+ 伞绳 + 背带，随风摆动。</summary>
public class ParachuteRig : MonoBehaviour
{
    Transform canopy;
    LineRenderer[] lines;
    public float Sway;

    public static ParachuteRig Build(Transform parent)
    {
        var root = new GameObject("Parachute");
        root.transform.SetParent(parent, false);
        root.transform.localPosition = new Vector3(0f, 0.9f, 0f);
        var rig = root.AddComponent<ParachuteRig>();

        // 伞衣网格：拱形
        Mesh m = new Mesh();
        m.name = "Canopy";
        int nx = 14, nz = 8;
        float w = 7.2f, d = 4.6f, h = 1.9f;
        Vector3[] verts = new Vector3[(nx + 1) * (nz + 1)];
        Vector2[] uv = new Vector2[verts.Length];
        for (int z = 0; z <= nz; z++)
        {
            for (int x = 0; x <= nx; x++)
            {
                float u = x / (float)nx, v = z / (float)nz;
                float px = (u - 0.5f) * w;
                float pz = (v - 0.5f) * d;
                float arch = Mathf.Sin(u * Mathf.PI) * h * (0.55f + 0.45f * Mathf.Sin(v * Mathf.PI));
                verts[z * (nx + 1) + x] = new Vector3(px, arch, pz);
                uv[z * (nx + 1) + x] = new Vector2(u * 3f, v * 2f);
            }
        }
        int[] tris = new int[nx * nz * 6];
        int ti = 0;
        for (int z = 0; z < nz; z++)
        {
            for (int x = 0; x < nx; x++)
            {
                int i0 = z * (nx + 1) + x, i1 = i0 + 1, i2 = i0 + nx + 1, i3 = i2 + 1;
                tris[ti++] = i0; tris[ti++] = i2; tris[ti++] = i1;
                tris[ti++] = i1; tris[ti++] = i2; tris[ti++] = i3;
            }
        }
        m.vertices = verts; m.uv = uv; m.triangles = tris;
        m.RecalculateNormals();
        m.RecalculateBounds();

        var cgo = new GameObject("CanopyMesh");
        cgo.transform.SetParent(root.transform, false);
        cgo.transform.localPosition = new Vector3(0f, 2.1f, 0f);
        cgo.transform.localRotation = Quaternion.Euler(-6f, 0f, 0f);
        cgo.AddComponent<MeshFilter>().sharedMesh = m;
        var mr = cgo.AddComponent<MeshRenderer>();
        var canopyMat = MeshUtils.Mat(new Color(0.42f, 0.47f, 0.31f), MeshUtils.SolidShaders);
        if (canopyMat != null) canopyMat.mainTexture = Art.CamoTex(new Color(0.42f, 0.47f, 0.31f));
        mr.sharedMaterial = canopyMat;
        mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        mr.receiveShadows = false;
        rig.canopy = cgo.transform;

        // 伞绳
        rig.lines = new LineRenderer[8];
        var lineMat = MeshUtils.Mat(new Color(0.85f, 0.85f, 0.82f), MeshUtils.SpriteShaders);
        for (int i = 0; i < 8; i++)
        {
            var lgo = new GameObject("Line" + i);
            lgo.transform.SetParent(root.transform, false);
            var lr = lgo.AddComponent<LineRenderer>();
            lr.material = lineMat;
            lr.startWidth = 0.02f;
            lr.endWidth = 0.02f;
            lr.startColor = new Color(0.8f, 0.8f, 0.75f, 0.9f);
            lr.endColor = new Color(0.8f, 0.8f, 0.75f, 0.2f);
            lr.positionCount = 2;
            lr.useWorldSpace = false;
            rig.lines[i] = lr;
        }
        rig.UpdateLines();
        return rig;
    }

    void UpdateLines()
    {
        if (lines == null || canopy == null) return;
        for (int i = 0; i < lines.Length; i++)
        {
            float a = (i / (float)lines.Length) * Mathf.PI * 2f;
            Vector3 anchorLocal = canopy.localPosition + new Vector3(Mathf.Cos(a) * 3.2f, 0.4f, Mathf.Sin(a) * 2.0f);
            lines[i].SetPosition(0, new Vector3(0f, 0.4f, 0f));
            lines[i].SetPosition(1, anchorLocal);
        }
    }

    public void Tick(Vector3 velocity, float steerX)
    {
        Sway = Mathf.Lerp(Sway, steerX, Time.deltaTime * 2.5f);
        if (canopy != null)
        {
            canopy.localRotation = Quaternion.Euler(-6f + Mathf.Sin(Time.time * 1.4f) * 2.5f - velocity.y * 0.06f, 0f, Sway * 16f);
            canopy.localPosition = new Vector3(Sway * 0.8f, 2.1f + Mathf.Sin(Time.time * 1.1f) * 0.12f, 0f);
            UpdateLines();
        }
    }
}
