using System.Collections.Generic;
using UnityEngine;

namespace BR
{
    /// <summary>运输机航线</summary>
    public static class Air
    {
        public static GameObject planeGo;
        public static Vector3 start, end;
        public static Vector3 pos;
        public static float progress;        // 0..1 沿航线进度
        public static float totalLen;
        public static float yaw;
        public static float speed = K.PlaneSpeed;
        public static bool Active { get { return planeGo != null && planeGo.activeSelf; } }

        public static void Build(Transform parent)
        {
            GameObject raw = Models.Spawn("space", "craft_cargoA");
            planeGo = new GameObject("TransportPlane");
            planeGo.transform.SetParent(parent, false);
            if (raw != null)
            {
                Bounds b = Models.BoundsOf(raw);
                float s = 36f / Mathf.Max(b.size.z, 0.001f);
                raw.transform.SetParent(planeGo.transform, false);
                raw.transform.localScale = Vector3.one * s;
                raw.transform.localPosition = -b.center * s;
                raw.transform.localRotation = Quaternion.Euler(0f, 180f, 0f);   // 机头朝 +Z
            }
            else
            {
                Material m = new Material(Mats.Lit);
                m.mainTexture = Tex.White;
                m.SetColor("_Color", C.Hex(0x8E96A0));
                GameObject body = GameObject.CreatePrimitive(PrimitiveType.Cube);
                Object.Destroy(body.GetComponent<Collider>());
                body.transform.SetParent(planeGo.transform, false);
                body.transform.localScale = new Vector3(4.2f, 4.2f, 30f);
                body.GetComponent<Renderer>().sharedMaterial = m;
                GameObject wing = GameObject.CreatePrimitive(PrimitiveType.Cube);
                Object.Destroy(wing.GetComponent<Collider>());
                wing.transform.SetParent(planeGo.transform, false);
                wing.transform.localScale = new Vector3(32f, 0.5f, 7f);
                wing.GetComponent<Renderer>().sharedMaterial = m;
            }
            planeGo.SetActive(false);
        }

        public static void PlanRoute()
        {
            Rng.Seed((uint)(9001 + BRGame.matchSeed % 1000));
            float ang = Rng.Range(0f, Mathf.PI * 2f);
            Vector3 dir = new Vector3(Mathf.Sin(ang), 0f, Mathf.Cos(ang));
            float side = Rng.Range(-140f, 140f);
            Vector3 perp = new Vector3(dir.z, 0f, -dir.x);
            float half = 520f;
            start = dir * -half + perp * side + Vector3.up * K.PlaneY;
            end = dir * half + perp * side + Vector3.up * K.PlaneY;
            totalLen = Vector3.Distance(start, end);
            yaw = M.YawOf(dir);
            progress = 0f;
            pos = start;
        }

        public static void Show(bool show)
        {
            if (planeGo != null)
            {
                planeGo.SetActive(show);
                if (show)
                {
                    planeGo.transform.position = pos;
                    planeGo.transform.rotation = Quaternion.Euler(0f, yaw * Mathf.Rad2Deg, 0f);
                }
            }
        }

        public static void UpdatePlane(float dt)
        {
            if (planeGo == null || !planeGo.activeSelf) return;
            progress += dt * speed / totalLen;
            pos = Vector3.Lerp(start, end, Mathf.Clamp01(progress));
            planeGo.transform.position = pos;
            // 轻微滚转
            planeGo.transform.rotation = Quaternion.Euler(Mathf.Sin(BRGame.time * 0.6f) * 1.2f, yaw, Mathf.Sin(BRGame.time * 0.4f) * 2f);
        }
    }

    /// <summary>信号区（毒圈）：8 个阶段循环收缩</summary>
    public static class Zone
    {
        public const int Phases = 8;
        static readonly float[] waitT = { 40f, 34f, 30f, 26f, 22f, 18f, 15f, 12f };
        static readonly float[] shrinkT = { 50f, 45f, 40f, 34f, 30f, 26f, 22f, 16f };
        static readonly float[] targetR = { 300f, 210f, 145f, 98f, 64f, 40f, 22f, 8f };
        static readonly float[] dpsTab = { 0.4f, 0.8f, 1.5f, 3f, 5f, 8f, 12f, 18f };

        public static int phase;                 // 当前阶段 0..7
        public static bool shrinking;
        public static float timer;               // 当前状态剩余秒
        public static float stateDur;
        public static float cx, cz, r;           // 当前圈
        public static float nx, nz, nr;          // 目标圈
        static float fx, fz, fr;                 // 收缩起始
        public static bool done;

        public static GameObject wallGo;
        static Material wallMat;
        static Texture2D wallTex;

        public static void Reset()
        {
            phase = 0;
            shrinking = false;
            done = false;
            cx = 0f; cz = 0f; r = 470f;
            timer = waitT[0];
            stateDur = waitT[0];
            PlanNext();
            UpdateWall();
        }

        static void PlanNext()
        {
            nr = targetR[Mathf.Clamp(phase, 0, Phases - 1)];
            Rng.Seed((uint)(777 + phase * 131 + BRGame.matchSeed));
            float maxOff = Mathf.Max(0f, r - nr) * 0.82f;
            Vector2 off = Rng.Circle(maxOff);
            nx = cx + off.x; nz = cz + off.y;
            fx = cx; fz = cz; fr = r;
        }

        public static float Dps { get { return dpsTab[Mathf.Clamp(phase, 0, Phases - 1)] + (shrinking ? 0.3f : 0f); } }
        public static bool Outside(Vector3 p) { return Dist(p) > r; }
        public static float Dist(Vector3 p) { return Mathf.Sqrt((p.x - cx) * (p.x - cx) + (p.z - cz) * (p.z - cz)); }
        public static float DistNext(Vector3 p) { return Mathf.Sqrt((p.x - nx) * (p.x - nx) + (p.z - nz) * (p.z - nz)); }

        public static void Update(float dt)
        {
            if (done) return;
            timer -= dt;
            if (shrinking)
            {
                float k = 1f - Mathf.Clamp01(timer / Mathf.Max(stateDur, 0.01f));
                cx = Mathf.Lerp(fx, nx, k);
                cz = Mathf.Lerp(fz, nz, k);
                r = Mathf.Lerp(fr, nr, k);
                if (timer <= 0f)
                {
                    shrinking = false;
                    cx = nx; cz = nz; r = nr;
                    phase++;
                    if (phase >= Phases)
                    {
                        done = true; phase = Phases - 1; timer = 0f;
                    }
                    else
                    {
                        timer = waitT[phase]; stateDur = waitT[phase];
                        PlanNext();
                    }
                }
            }
            else
            {
                if (timer <= 0f)
                {
                    shrinking = true;
                    timer = shrinkT[Mathf.Clamp(phase, 0, Phases - 1)];
                    stateDur = timer;
                    fx = cx; fz = cz; fr = r;
                }
            }
            UpdateWall();
        }

        public static bool BuildWall(Transform parent)
        {
            wallTex = MakeWallTex();
            Shader sh = Mats.Unlit;
            wallMat = new Material(sh);
            wallMat.mainTexture = wallTex;
            wallMat.SetColor("_Color", new Color(0.30f, 0.62f, 1f, 0.62f));
            wallGo = new GameObject("ZoneWall");
            wallGo.transform.SetParent(parent, false);
            MeshFilter mf = wallGo.AddComponent<MeshFilter>();
            mf.sharedMesh = MeshUtil.Cylinder(64);
            MeshRenderer mr = wallGo.AddComponent<MeshRenderer>();
            mr.sharedMaterial = wallMat;
            mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            mr.receiveShadows = false;
            wallGo.SetActive(false);
            return true;
        }

        static Texture2D MakeWallTex()
        {
            int w = 128, h = 64;
            Texture2D t = new Texture2D(w, h, TextureFormat.RGBA32, false);
            Color32[] px = new Color32[w * h];
            for (int y = 0; y < h; y++)
            {
                float v = (y + 0.5f) / h;                // 0 底 1 顶
                float fade = Mathf.Pow(1f - v, 1.6f) * 0.85f + 0.15f;
                for (int x = 0; x < w; x++)
                {
                    float u = (x + 0.5f) / w;
                    float line = 0.55f + 0.45f * Mathf.Abs(Mathf.Sin(u * Mathf.PI * 24f));
                    float a = Mathf.Clamp01(fade * 0.75f * line);
                    px[y * w + x] = new Color32(255, 255, 255, (byte)(a * 255f));
                }
            }
            t.SetPixels32(px); t.Apply();
            t.wrapMode = TextureWrapMode.Repeat;
            return t;
        }

        public static void UpdateWall()
        {
            if (wallGo == null) return;
            wallGo.transform.position = new Vector3(cx, -20f, cz);
            wallGo.transform.localScale = new Vector3(r, 150f, r);
            // 贴图随半径拉伸，保持网格密度稳定
            if (wallMat != null) wallMat.mainTextureScale = new Vector2(Mathf.Max(1f, r / 60f), 1f);
        }
    }
}
