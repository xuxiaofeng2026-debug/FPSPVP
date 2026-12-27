using System.Collections.Generic;
using UnityEngine;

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
