using System.Collections.Generic;
using UnityEngine;

namespace BR
{
    /// <summary>
    /// 外部 CC0 模型加载器。素材由 tools/fetch_assets.py 抓取到
    /// Assets/Resources/Art/Imported/&lt;id&gt;/&lt;id&gt;.fbx，运行时按 id 取用；
    /// 取不到时返回 null，由调用方退回程序化基元模型，保证工程永不缺资源。
    /// </summary>
    public static class ModelLibrary
    {
        static readonly Dictionary<string, GameObject> Cache = new Dictionary<string, GameObject>();
        static readonly Dictionary<string, bool> Missing = new Dictionary<string, bool>();

        public static GameObject Load(string id)
        {
            if (Cache.TryGetValue(id, out var prefab)) return prefab;
            if (Missing.ContainsKey(id)) return null;
            prefab = Resources.Load<GameObject>("Art/Imported/" + id + "/" + id);
            if (prefab == null)
            {
                Missing[id] = true;
                return null;
            }
            Cache[id] = prefab;
            return prefab;
        }

        public static bool Exists(string id)
        {
            return Load(id) != null;
        }

        /// <summary>
        /// 实例化外部模型并做统一校正：去掉自带碰撞体、按 bounds 重新居中、补一个盒碰撞体。
        /// </summary>
        public static GameObject Spawn(string id, Transform parent, float scale = 1f, bool addCollider = true)
        {
            var prefab = Load(id);
            if (prefab == null) return null;

            var go = Object.Instantiate(prefab, parent);
            go.name = id;
            go.transform.localPosition = Vector3.zero;
            go.transform.localRotation = Quaternion.identity;
            go.transform.localScale = Vector3.one * scale;

            // 清掉模型自带的碰撞体与脚本，避免和程序化物理打架
            foreach (var c in go.GetComponentsInChildren<Collider>(true)) Object.Destroy(c);
            foreach (var mb in go.GetComponentsInChildren<MonoBehaviour>(true)) Object.Destroy(mb);

            var renderers = go.GetComponentsInChildren<Renderer>(true);
            if (renderers.Length > 0)
            {
                Bounds b = renderers[0].bounds;
                for (int i = 1; i < renderers.Length; i++) b.Encapsulate(renderers[i].bounds);

                // 把模型底部中心对齐到父节点原点（只平移根节点的直接子物体）
                Vector3 center = b.center;
                Vector3 localShift = go.transform.InverseTransformPoint(new Vector3(center.x, b.min.y, center.z));
                for (int i = 0; i < go.transform.childCount; i++)
                {
                    var t = go.transform.GetChild(i);
                    t.localPosition -= localShift;
                }
                if (addCollider)
                {
                    var col = go.AddComponent<BoxCollider>();
                    float inv = scale > 0.0001f ? 1f / scale : 1f;
                    col.center = new Vector3(0f, b.size.y * 0.5f * inv, 0f);
                    col.size = b.size * inv;
                }
            }
            return go;
        }
    }
}
