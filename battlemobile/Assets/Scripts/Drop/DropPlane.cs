using UnityEngine;

namespace BR
{
    /// <summary>运输机：沿随机航线横穿地图，玩家可随时跳伞。</summary>
    public class DropPlane : MonoBehaviour
    {
        public Vector3 startPos;
        public Vector3 endPos;
        public Vector3 direction = Vector3.forward;
        public float speed = GameConfig.PlaneSpeed;
        public float progress;
        public float length = 1f;
        public bool Finished;
        public bool Ejected;

        Transform[] _props;
        AudioSource _audio;

        public Vector3 Forward { get { return direction; } }
        public float RemainingDistance { get { return (1f - progress) * length; } }

        public void Init(Vector3 start, Vector3 end)
        {
            startPos = start;
            endPos = end;
            direction = (end - start).normalized;
            length = Vector3.Distance(start, end);
            progress = 0f;
            Finished = false;
            Ejected = false;
            transform.position = start;
            transform.rotation = Quaternion.LookRotation(direction);
            BuildModel();
        }

        void BuildModel()
        {
            var body = new GameObject("PlaneModel");
            body.transform.SetParent(transform, false);
            var hullMat = MatLib.Opaque(new Color(0.45f, 0.47f, 0.45f), 0.25f, 0.4f);
            var darkMat = MatLib.Opaque(new Color(0.22f, 0.23f, 0.24f), 0.3f, 0.5f);
            var glassMat = MatLib.Opaque(new Color(0.15f, 0.22f, 0.28f), 0.8f, 0.2f);

            // 机身（沿 Z 轴）
            var fus = Util.Prim(PrimitiveType.Cylinder, body.transform, "Fuselage",
                Vector3.zero, new Vector3(2.4f, 9f, 2.4f), hullMat, false);
            fus.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
            var nose = Util.Prim(PrimitiveType.Sphere, body.transform, "Nose",
                new Vector3(0f, 0f, 9f), new Vector3(2.4f, 2.4f, 3.2f), hullMat, false);
            var tailCone = Util.Prim(PrimitiveType.Cylinder, body.transform, "TailCone",
                new Vector3(0f, 0.6f, -10.5f), new Vector3(1.1f, 2.2f, 1.1f), hullMat, false);
            tailCone.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);

            // 机翼
            Util.Prim(PrimitiveType.Cube, body.transform, "Wing",
                new Vector3(0f, 1.0f, 1.5f), new Vector3(24f, 0.45f, 4.2f), hullMat, false);
            Util.Prim(PrimitiveType.Cube, body.transform, "TailWing",
                new Vector3(0f, 1.0f, -10f), new Vector3(9f, 0.35f, 2.2f), hullMat, false);
            Util.Prim(PrimitiveType.Cube, body.transform, "TailFin",
                new Vector3(0f, 3.0f, -10.5f), new Vector3(0.4f, 4f, 3f), hullMat, false);

            // 驾驶舱玻璃
            Util.Prim(PrimitiveType.Sphere, body.transform, "Cockpit",
                new Vector3(0f, 0.9f, 7.6f), new Vector3(1.7f, 1.1f, 3.0f), glassMat, false);

            // 发动机 + 螺旋桨
            _props = new Transform[4];
            for (int i = 0; i < 4; i++)
            {
                float x = (i % 2 == 0) ? -1f : 1f;
                float z = (i < 2) ? 4.2f : -1.2f;
                Util.Prim(PrimitiveType.Cylinder, body.transform, "Engine" + i,
                    new Vector3(x * 6.2f, 0.5f, z), new Vector3(1.3f, 2.2f, 1.3f), darkMat, false)
                    .transform.localRotation = Quaternion.Euler(90f, 0f, 0f);

                var propRoot = new GameObject("Prop" + i);
                propRoot.transform.SetParent(body.transform, false);
                propRoot.transform.localPosition = new Vector3(x * 6.2f, 0.5f, z + 2.5f);
                Util.Prim(PrimitiveType.Cube, propRoot.transform, "BladeA", Vector3.zero,
                    new Vector3(4.4f, 0.22f, 0.12f), darkMat, false);
                var b = Util.Prim(PrimitiveType.Cube, propRoot.transform, "BladeB", Vector3.zero,
                    new Vector3(0.22f, 4.4f, 0.12f), darkMat, false);
                b.transform.localRotation = Quaternion.Euler(0f, 0f, 0f);
                _props[i] = propRoot.transform;
            }

            // 引擎声
            _audio = gameObject.AddComponent<AudioSource>();
            _audio.clip = AudioManager.GetClip("plane_loop");
            _audio.loop = true;
            _audio.spatialBlend = 1f;
            _audio.volume = 0.9f;
            _audio.minDistance = 30f;
            _audio.maxDistance = 400f;
            _audio.rolloffMode = AudioRolloffMode.Linear;
            if (_audio.clip != null) _audio.Play();
        }

        public void Tick(float dt)
        {
            if (Finished) return;
            progress += (speed * dt) / Mathf.Max(1f, length);
            if (progress >= 1f)
            {
                progress = 1f;
                Finished = true;
            }
            transform.position = Vector3.Lerp(startPos, endPos, progress);

            if (_props != null)
            {
                for (int i = 0; i < _props.Length; i++)
                    if (_props[i] != null)
                        _props[i].Rotate(Vector3.forward, 1400f * dt, Space.Self);
            }
        }

        void OnDestroy()
        {
            if (_audio != null && _audio.isPlaying) _audio.Stop();
        }
    }
}
