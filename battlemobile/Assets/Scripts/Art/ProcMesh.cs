using System.Collections.Generic;
using UnityEngine;

namespace BR
{
    /// <summary>程序化网格生成（只生成基元拼不出来的形状）。</summary>
    public static class ProcMesh
    {
        /// <summary>中空圆柱墙（蓝圈 / 白圈边界可视化）。</summary>
        public static Mesh RingWall(float radius, float height, float thickness, int segments = 72)
        {
            var verts = new List<Vector3>(segments * 8);
            var tris = new List<int>(segments * 12);
            float rOut = radius + thickness * 0.5f;
            float rIn = Mathf.Max(0.1f, radius - thickness * 0.5f);
            Vector3 up = Vector3.up * height;

            for (int i = 0; i < segments; i++)
            {
                float a0 = (float)i / segments * Mathf.PI * 2f;
                float a1 = (float)(i + 1) / segments * Mathf.PI * 2f;
                Vector3 d0 = new Vector3(Mathf.Cos(a0), 0f, Mathf.Sin(a0));
                Vector3 d1 = new Vector3(Mathf.Cos(a1), 0f, Mathf.Sin(a1));

                // 外壁
                AddQuad(verts, tris, d0 * rOut, d0 * rOut + up, d1 * rOut + up, d1 * rOut);
                // 内壁
                AddQuad(verts, tris, d1 * rIn, d1 * rIn + up, d0 * rIn + up, d0 * rIn);
            }

            var mesh = new Mesh();
            mesh.name = "RingWall";
            mesh.indexFormat = UnityEngine.Rendering.IndexFormat.UInt16;
            mesh.SetVertices(verts);
            mesh.SetTriangles(tris, 0);
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
            return mesh;
        }

        /// <summary>水平圆盘（用于地图边界 / 落点标记）。</summary>
        public static Mesh Disc(float radius, int segments = 40)
        {
            var verts = new List<Vector3> { Vector3.zero };
            var tris = new List<int>();
            for (int i = 0; i < segments; i++)
            {
                float a0 = (float)i / segments * Mathf.PI * 2f;
                float a1 = (float)(i + 1) / segments * Mathf.PI * 2f;
                verts.Add(new Vector3(Mathf.Cos(a0) * radius, 0f, Mathf.Sin(a0) * radius));
                verts.Add(new Vector3(Mathf.Cos(a1) * radius, 0f, Mathf.Sin(a1) * radius));
            }
            for (int i = 0; i < segments; i++)
            {
                tris.Add(0);
                tris.Add(1 + i * 2);
                tris.Add(2 + i * 2);
            }
            var mesh = new Mesh();
            mesh.name = "Disc";
            mesh.SetVertices(verts);
            mesh.SetTriangles(tris, 0);
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
            return mesh;
        }

        static void AddQuad(List<Vector3> verts, List<int> tris, Vector3 a, Vector3 b, Vector3 c, Vector3 d)
        {
            int i = verts.Count;
            verts.Add(a); verts.Add(b); verts.Add(c); verts.Add(d);
            tris.Add(i); tris.Add(i + 1); tris.Add(i + 2);
            tris.Add(i); tris.Add(i + 2); tris.Add(i + 3);
        }

        /// <summary>把网格挂成物体。</summary>
        public static GameObject Create(string name, Transform parent, Mesh mesh, Material mat, bool castShadows = false)
        {
            var go = new GameObject(name);
            if (parent != null) go.transform.SetParent(parent, false);
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            var mr = go.AddComponent<MeshRenderer>();
            mr.sharedMaterial = mat;
            mr.shadowCastingMode = castShadows
                ? UnityEngine.Rendering.ShadowCastingMode.On
                : UnityEngine.Rendering.ShadowCastingMode.Off;
            mr.receiveShadows = false;
            return go;
        }
    }
}
