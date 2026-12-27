using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace COVEPVP.Net
{
    /// <summary>
    /// 轻量对象池：曳光弹、命中特效、爆炸、掉落物复用对象，避免联机时频繁 Instantiate/Destroy。
    /// 后续可替换为 Object Pooler 插件；接口保持不变。
    /// </summary>
    public static class SimpleObjectPool
    {
        static readonly Dictionary<string, Stack<GameObject>> Pools = new Dictionary<string, Stack<GameObject>>();
        static readonly Dictionary<string, GameObject> Prototypes = new Dictionary<string, GameObject>();
        static Transform root;

        static Transform Root
        {
            get
            {
                if (root == null)
                {
                    var go = new GameObject("NetObjectPool");
                    root = go.transform;
                }
                return root;
            }
        }

        public static GameObject Get(string key)
        {
            if (Pools.TryGetValue(key, out var stack) && stack.Count > 0)
            {
                var go = stack.Pop();
                go.SetActive(true);
                return go;
            }

            var proto = EnsurePrototype(key);
            if (proto == null) return null;
            var clone = Object.Instantiate(proto, Root);
            clone.SetActive(true);
            return clone;
        }

        public static void Release(string key, GameObject go)
        {
            if (go == null) return;
            go.SetActive(false);
            if (!Pools.ContainsKey(key)) Pools[key] = new Stack<GameObject>();
            Pools[key].Push(go);
        }

        static GameObject EnsurePrototype(string key)
        {
            if (Prototypes.TryGetValue(key, out var p)) return p;

            GameObject go = new GameObject("Pool_" + key);
            if (key == "tracer")
            {
                var lr = go.AddComponent<LineRenderer>();
                lr.material = MeshUtils.Mat(new Color(1f, 0.85f, 0.5f), MeshUtils.SpriteShaders);
                lr.startColor = new Color(1f, 0.85f, 0.5f, 0.9f);
                lr.endColor = new Color(1f, 0.85f, 0.5f, 0f);
                lr.startWidth = 0.05f;
                lr.endWidth = 0.015f;
                lr.positionCount = 2;
            }
            else
            {
                var mf = go.AddComponent<MeshFilter>();
                var mr = go.AddComponent<MeshRenderer>();
                mf.sharedMesh = MeshUtils.Cube;
                mr.sharedMaterial = MeshUtils.Mat(Color.white);
            }

            go.SetActive(false);
            Prototypes[key] = go;
            return go;
        }

        /// <summary>显示一条曳光弹轨迹，0.06 秒后回收入池。</summary>
        public static void ShowTracer(Vector3 from, Vector3 to, bool friendly)
        {
            var go = Get("tracer");
            if (go == null) return;
            var lr = go.GetComponent<LineRenderer>();
            if (lr == null) return;

            lr.SetPosition(0, from);
            lr.SetPosition(1, to);
            lr.startColor = friendly ? new Color(1f, 0.85f, 0.5f, 0.9f) : new Color(1f, 0.35f, 0.3f, 0.8f);

            var coroutine = go.GetComponent<TracerLife>() ?? go.AddComponent<TracerLife>();
            coroutine.Run(0.06f, () => Release("tracer", go));
        }

        /// <summary>池对象回收计时器。</summary>
        sealed class TracerLife : MonoBehaviour
        {
            Coroutine coroutine;
            System.Action onDone;

            public void Run(float life, System.Action done)
            {
                onDone = done;
                if (coroutine != null) StopCoroutine(coroutine);
                coroutine = StartCoroutine(LifeRoutine(life));
            }

            IEnumerator LifeRoutine(float life)
            {
                yield return new WaitForSeconds(life);
                onDone?.Invoke();
            }
        }
    }
}
