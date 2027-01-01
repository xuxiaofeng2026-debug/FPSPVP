using UnityEngine;

namespace BR
{
    /// <summary>
    /// 人物角色：加载拉取的 Kenney 骨骼模型 + 程序化骨骼姿态
    /// （行走/奔跑/持枪瞄准/下蹲/跳伞/开伞/倒地，全部实时混合，无需烘焙动画资源）
    /// </summary>
    public class CharRig
    {
        public GameObject go;
        public Transform model;
        public float height = K.CharH;
        public bool ok;                     // 成功加载了模型
        public float phase, gait, crouchBlend;
        public int mode = 0;                // 0 地面 / 1 自由落体 / 2 开伞 / 3 倒地
        public Renderer[] renderers;
        GameObject shadowGo;
        Transform shadowT;
        Material shadowMat;

        Transform hips, spine, chest, neck, head;
        Transform lArm, lFore, lHand, rArm, rFore, rHand;
        Transform lUpLeg, lLeg, lFoot, rUpLeg, rLeg, rFoot, lToe, rToe;
        Transform[] bones;
        Vector3[] restPos;
        Quaternion[] restRot;
        Quaternion baseModelRot = Quaternion.identity;
        Vector3 baseModelPos = Vector3.zero;
        float modelScale = 1f;

        static readonly int MaxBones = 32;

        // ---------------------------------------------------------------- 创建
        public static CharRig Create(string modelName, string skin, Color tint, Transform parent = null)
        {
            CharRig r = new CharRig();
            r.go = new GameObject("Char_" + modelName);
            if (parent != null) r.go.transform.SetParent(parent, false);
            r.Build(modelName, skin, tint);
            return r;
        }

        void Build(string modelName, string skin, Color tint)
        {
            GameObject raw = Models.Spawn("chars", modelName);
            if (raw == null)
            {
                BuildFallback();
                return;
            }
            ok = true;
            model = raw.transform;
            model.SetParent(go.transform, false);

            Texture2D tex = skin != null ? Mats.Skin(skin) : null;
            renderers = model.GetComponentsInChildren<Renderer>(true);
            Material mat = Mats.Get("chars", "character", tex, tint);
            for (int i = 0; i < renderers.Length; i++)
            {
                Renderer rr = renderers[i];
                rr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                rr.receiveShadows = false;
                Material[] ms = rr.sharedMaterials;
                for (int j = 0; j < ms.Length; j++) ms[j] = mat;
                rr.sharedMaterials = ms;
            }

            // 统一到 1.75 米高，脚底对齐 y=0
            Bounds b = Models.BoundsOf(raw);
            modelScale = b.size.y > 0.01f ? height / b.size.y : 0.5f;
            model.localScale = Vector3.one * modelScale;
            model.localPosition = new Vector3(-b.center.x * modelScale, -b.min.y * modelScale, -b.center.z * modelScale);
            model.localRotation = Quaternion.identity;

            CacheBones();

            // 自动判断模型朝向：用脚尖相对脚跟的方向，把"正面"校正到 +Z
            float fix = 180f;
            if (lToe != null && lFoot != null)
            {
                Vector3 d = lToe.position - lFoot.position;
                d.y = 0f;
                if (d.sqrMagnitude > 0.00005f) fix = -Mathf.Atan2(d.x, d.z) * Mathf.Rad2Deg;
            }
            model.localRotation = Quaternion.Euler(0f, fix, 0f);
            baseModelRot = model.localRotation;
            baseModelPos = model.localPosition;

            BuildShadow();
            Reset();
        }

        void BuildShadow()
        {
            shadowGo = new GameObject("Shadow");
            shadowGo.transform.SetParent(go.transform, false);
            shadowT = shadowGo.transform;
            shadowT.localPosition = new Vector3(0f, 0.04f, 0f);
            shadowT.localRotation = Quaternion.Euler(90f, 0f, 0f);
            shadowT.localScale = new Vector3(1.05f, 1.05f, 1f);
            MeshFilter mf = shadowGo.AddComponent<MeshFilter>();
            mf.sharedMesh = MeshUtil.Quad();
            MeshRenderer mr = shadowGo.AddComponent<MeshRenderer>();
            shadowMat = new Material(Mats.Unlit);
            shadowMat.mainTexture = Tex.Blob;
            shadowMat.SetColor("_Color", new Color(0f, 0f, 0f, 0.42f));
            mr.sharedMaterial = shadowMat;
            mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            mr.receiveShadows = false;
        }

        void BuildFallback()
        {
            ok = false;
            model = new GameObject("FallbackBody").transform;
            model.SetParent(go.transform, false);
            Material body = new Material(Mats.Lit);
            body.mainTexture = Tex.White;
            body.SetColor("_Color", C.Hex(0x5B6B4F));
            var torso = GameObject.CreatePrimitive(PrimitiveType.Capsule);
            Object.Destroy(torso.GetComponent<Collider>());
            torso.transform.SetParent(model, false);
            torso.transform.localScale = new Vector3(0.42f, 0.72f, 0.32f);
            torso.transform.localPosition = new Vector3(0f, 0.75f, 0f);
            torso.GetComponent<Renderer>().sharedMaterial = body;
            var hd = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            Object.Destroy(hd.GetComponent<Collider>());
            hd.transform.SetParent(model, false);
            hd.transform.localScale = Vector3.one * 0.26f;
            hd.transform.localPosition = new Vector3(0f, 1.55f, 0f);
            hd.GetComponent<Renderer>().sharedMaterial = body;
            renderers = model.GetComponentsInChildren<Renderer>();
            BuildShadow();
        }

        Transform FindDeep(string name)
        {
            return FindDeep(model, name);
        }

        static Transform FindDeep(Transform t, string name)
        {
            if (t == null) return null;
            if (t.name == name) return t;
            for (int i = 0; i < t.childCount; i++)
            {
                Transform r = FindDeep(t.GetChild(i), name);
                if (r != null) return r;
            }
            return null;
        }

        void CacheBones()
        {
            hips = FindDeep("Hips");
            spine = FindDeep("Spine");
            chest = FindDeep("Chest");
            neck = FindDeep("Neck");
            head = FindDeep("Head");
            lArm = FindDeep("LeftArm"); lFore = FindDeep("LeftForeArm"); lHand = FindDeep("LeftHand");
            rArm = FindDeep("RightArm"); rFore = FindDeep("RightForeArm"); rHand = FindDeep("RightHand");
            lUpLeg = FindDeep("LeftUpLeg"); lLeg = FindDeep("LeftLeg"); lFoot = FindDeep("LeftFoot");
            rUpLeg = FindDeep("RightUpLeg"); rLeg = FindDeep("RightLeg"); rFoot = FindDeep("RightFoot");
            lToe = null; rToe = null;
            Transform[] all = model.GetComponentsInChildren<Transform>(true);
            for (int i = 0; i < all.Length; i++)
            {
                string nm = all[i].name;
                if (nm.Contains("_end") || nm.Contains("IK")) continue;
                if (lToe == null && nm.StartsWith("LeftToe")) lToe = all[i];
                if (rToe == null && nm.StartsWith("RightToe")) rToe = all[i];
            }
            if (hips == null) { bones = new Transform[0]; return; }
            Transform[] list = { hips, spine, chest, neck, head, lArm, lFore, lHand, rArm, rFore, rHand, lUpLeg, lLeg, lFoot, rUpLeg, rLeg, rFoot };
            bones = new Transform[list.Length];
            restPos = new Vector3[list.Length];
            restRot = new Quaternion[list.Length];
            for (int i = 0; i < list.Length; i++)
            {
                bones[i] = list[i];
                if (list[i] != null)
                {
                    restPos[i] = list[i].localPosition;
                    restRot[i] = list[i].localRotation;
                }
            }
        }

        public void Reset()
        {
            if (bones == null) return;
            for (int i = 0; i < bones.Length; i++)
            {
                if (bones[i] == null) continue;
                bones[i].localPosition = restPos[i];
                bones[i].localRotation = restRot[i];
            }
            if (model != null)
            {
                model.localRotation = baseModelRot;
                model.localPosition = baseModelPos;
            }
        }

        public void SetVisible(bool v)
        {
            if (go.activeSelf != v) go.SetActive(v);
        }

        public void Destroy()
        {
            if (go != null) Object.Destroy(go);
            if (shadowMat != null) Object.Destroy(shadowMat);
        }

        // ---------------------------------------------------------------- 姿态
        static void AimBone(Transform bone, Transform child, Vector3 worldDir, float weight)
        {
            if (bone == null || child == null) return;
            Vector3 cur = child.position - bone.position;
            if (cur.sqrMagnitude < 0.0000001f) return;
            Vector3 want = worldDir.normalized;
            if (want.sqrMagnitude < 0.01f) return;
            Quaternion delta = Quaternion.FromToRotation(cur.normalized, want);
            if (weight < 1f) delta = Quaternion.Slerp(Quaternion.identity, delta, weight);
            bone.rotation = delta * bone.rotation;
        }

        static void Lean(Transform bone, Vector3 axis, float deg)
        {
            if (bone == null) return;
            bone.rotation = Quaternion.AngleAxis(deg, axis) * bone.rotation;
        }

        /// <summary>地面姿态。gunPos/gunDir 为世界空间持枪点与枪口朝向（hasGun=false 时忽略）</summary>
        public void PoseGround(float dt, float speed, bool crouchWanted, float aimPitch, Vector3 gunPos, Vector3 gunDir, bool hasGun, bool sprint)
        {
            if (!ok) { PoseFallbackGround(dt, speed, crouchWanted); return; }
            mode = 0;
            crouchBlend = M.Damp(crouchBlend, crouchWanted ? 1f : 0f, 12f, dt);
            gait = M.Damp(gait, Mathf.Clamp01(speed / 4.6f), 9f, dt);
            if (speed > 0.25f) phase += dt * (4.2f + speed * 1.25f);
            Reset();

            Transform rt = go.transform;
            Vector3 up = Vector3.up;
            Vector3 fwd = rt.forward;
            Vector3 right = rt.right;

            float run = Mathf.Clamp01(speed / 6.2f);
            float amp = Mathf.Lerp(0.10f, 0.68f, run) * gait;
            float sw = Mathf.Sin(phase);
            float bob = Mathf.Abs(Mathf.Cos(phase)) * 0.045f * run * gait;

            // 髋部：起伏 + 下蹲
            if (hips != null)
                hips.position += up * (bob - crouchBlend * 0.46f * (height / K.CharH));

            // 躯干前倾：奔跑 + 下蹲
            float lean = run * 0.15f + crouchBlend * 0.20f + (sprint ? 0.06f : 0f);
            Lean(spine, right, lean * Mathf.Rad2Deg);
            Lean(chest, right, lean * 0.5f * Mathf.Rad2Deg);
            // 头部随准星俯仰
            Lean(neck, right, -aimPitch * 28f * Mathf.Rad2Deg);
            Lean(head, right, -aimPitch * 18f * Mathf.Rad2Deg);

            // 腿
            float thighCrouch = crouchBlend * 1.05f;
            float kneeCrouch = crouchBlend * 1.65f;
            Vector3 down = -up;
            // 左腿
            float lFwd = thighCrouch + sw * amp;
            float lKnee = kneeCrouch + Mathf.Max(0f, Mathf.Sin(phase + 0.85f)) * (0.35f + run) * gait * 1.15f;
            AimBone(lUpLeg, lLeg, Quaternion.AngleAxis(-lFwd * Mathf.Rad2Deg, right) * down, 1f);
            AimBone(lLeg, lFoot, Quaternion.AngleAxis((-lFwd + lKnee) * Mathf.Rad2Deg, right) * down, 1f);
            if (lToe != null) AimBone(lFoot, lToe, (fwd * 0.85f - up * 0.25f).normalized, 0.9f);
            // 右腿
            float rFwd = thighCrouch - sw * amp;
            float rKnee = kneeCrouch + Mathf.Max(0f, Mathf.Sin(phase + 0.85f + Mathf.PI)) * (0.35f + run) * gait * 1.15f;
            AimBone(rUpLeg, rLeg, Quaternion.AngleAxis(-rFwd * Mathf.Rad2Deg, right) * down, 1f);
            AimBone(rLeg, rFoot, Quaternion.AngleAxis((-rFwd + rKnee) * Mathf.Rad2Deg, right) * down, 1f);
            if (rToe != null) AimBone(rFoot, rToe, (fwd * 0.85f - up * 0.25f).normalized, 0.9f);

            // 手臂
            if (hasGun)
            {
                Vector3 gripR = gunPos + up * 0.015f;
                Vector3 gripL = gunPos + gunDir * 0.24f - up * 0.02f;
                AimBone(rArm, rFore, gripR - rArm.position, 1f);
                AimBone(rFore, rHand, gunDir + down * 0.18f, 1f);
                AimBone(lArm, lFore, gripL - lArm.position, 1f);
                AimBone(lFore, lHand, gunDir + down * 0.02f, 1f);
            }
            else
            {
                float swingA = sw * (0.25f + run * 0.55f) * gait;
                Vector3 dR = down + right * 0.16f;
                Vector3 dL = down - right * 0.16f;
                AimBone(rArm, rFore, Quaternion.AngleAxis(-swingA * Mathf.Rad2Deg, right) * dR, 1f);
                AimBone(lArm, lFore, Quaternion.AngleAxis(swingA * Mathf.Rad2Deg, right) * dL, 1f);
                AimBone(rFore, rHand, Quaternion.AngleAxis((-swingA * 0.6f + 0.35f) * Mathf.Rad2Deg, right) * down + right * 0.1f, 1f);
                AimBone(lFore, lHand, Quaternion.AngleAxis((swingA * 0.6f + 0.35f) * Mathf.Rad2Deg, right) * down - right * 0.1f, 1f);
            }
            if (shadowGo != null) shadowGo.SetActive(true);
        }

        void PoseFallbackGround(float dt, float speed, bool crouchWanted)
        {
            crouchBlend = M.Damp(crouchBlend, crouchWanted ? 1f : 0f, 12f, dt);
            if (speed > 0.2f) phase += dt * (4.2f + speed * 1.25f);
            float y = 0.75f - crouchBlend * 0.4f + Mathf.Abs(Mathf.Sin(phase)) * 0.035f * Mathf.Clamp01(speed);
            if (model != null) model.localPosition = new Vector3(0f, y - 0.75f, 0f);
            if (shadowGo != null) shadowGo.SetActive(true);
        }

        /// <summary>空中姿态：mode 1=自由落体 2=开伞</summary>
        public void PoseAir(float dt, float speed, int airMode)
        {
            mode = airMode;
            if (ok) { Reset(); }
            if (shadowGo != null) shadowGo.SetActive(false);
            if (!ok) return;

            Transform rt = go.transform;
            Vector3 up = Vector3.up, fwd = rt.forward, right = rt.right, down = Vector3.down;
            float sway = Mathf.Sin(Time.time * 2.2f) * 0.06f;

            if (airMode == 1)
            {
                // 俯冲：身体前倾接近水平，四肢张开
                model.localRotation = baseModelRot * Quaternion.Euler(74f + sway * 60f, 0f, Mathf.Sin(Time.time * 1.3f) * 8f);
                model.localPosition = baseModelPos + Vector3.up * 0.9f;
                AimBone(rArm, rFore, (right * 0.95f + up * 0.55f + fwd * 0.1f).normalized, 1f);
                AimBone(rFore, rHand, (right * 0.9f + up * 0.2f + fwd * 0.25f).normalized, 1f);
                AimBone(lArm, lFore, (-right * 0.95f + up * 0.55f + fwd * 0.1f).normalized, 1f);
                AimBone(lFore, lHand, (-right * 0.9f + up * 0.2f + fwd * 0.25f).normalized, 1f);
                AimBone(rUpLeg, rLeg, (-up * 0.45f - fwd * 0.75f + right * 0.35f).normalized, 1f);
                AimBone(rLeg, rFoot, (-up * 0.75f - fwd * 0.35f + right * 0.3f).normalized, 1f);
                AimBone(lUpLeg, lLeg, (-up * 0.45f - fwd * 0.75f - right * 0.35f).normalized, 1f);
                AimBone(lLeg, lFoot, (-up * 0.75f - fwd * 0.35f - right * 0.3f).normalized, 1f);
            }
            else
            {
                // 开伞：身体近直立，双臂上举抓伞绳，双腿自然下垂
                model.localRotation = baseModelRot * Quaternion.Euler(10f, 0f, Mathf.Sin(Time.time * 1.7f) * 5f);
                model.localPosition = baseModelPos + Vector3.up * 0.1f;
                AimBone(rArm, rFore, (right * 0.5f + up * 0.86f).normalized, 1f);
                AimBone(rFore, rHand, (right * 0.42f + up * 0.9f).normalized, 1f);
                AimBone(lArm, lFore, (-right * 0.5f + up * 0.86f).normalized, 1f);
                AimBone(lFore, lHand, (-right * 0.42f + up * 0.9f).normalized, 1f);
                float kick = Mathf.Sin(Time.time * 1.5f) * 0.18f;
                AimBone(rUpLeg, rLeg, (down + right * 0.16f - fwd * (0.12f + kick)).normalized, 1f);
                AimBone(rLeg, rFoot, (down + right * 0.1f).normalized, 1f);
                AimBone(lUpLeg, lLeg, (down - right * 0.16f + fwd * (0.12f + kick)).normalized, 1f);
                AimBone(lLeg, lFoot, (down - right * 0.1f).normalized, 1f);
            }
        }

        public void PoseDead()
        {
            mode = 3;
            if (!ok) { if (shadowGo != null) shadowGo.SetActive(false); return; }
            Reset();
            if (shadowGo != null) shadowGo.SetActive(false);
            Transform rt = go.transform;
            Vector3 up = Vector3.up, right = rt.right, fwd = rt.forward;
            // 向前扑倒
            model.localRotation = baseModelRot * Quaternion.Euler(86f, 0f, 18f);
            AimBone(rArm, rFore, (right * 0.9f + up * 0.2f - fwd * 0.2f).normalized, 1f);
            AimBone(lArm, lFore, (-right * 0.8f + up * 0.3f - fwd * 0.3f).normalized, 1f);
            AimBone(rUpLeg, rLeg, (-up * 0.9f + right * 0.3f).normalized, 1f);
            AimBone(lUpLeg, lLeg, (-up * 0.9f - right * 0.35f).normalized, 1f);
        }

        /// <summary>头部世界坐标（供镜头/命中判定）</summary>
        public Vector3 HeadPos
        {
            get
            {
                if (head != null) return head.position + Vector3.up * 0.06f;
                return go.transform.position + Vector3.up * (crouchBlend > 0.5f ? 1.15f : 1.62f);
            }
        }

        public Vector3 ChestPos
        {
            get
            {
                if (chest != null) return chest.position;
                return go.transform.position + Vector3.up * (crouchBlend > 0.5f ? 0.85f : 1.25f);
            }
        }
    }

    /// <summary>通用网格工具</summary>
    public static class MeshUtil
    {
        static Mesh _quad;
        /// <summary>XZ 平面朝上的单位四边形（朝 +Y）</summary>
        public static Mesh Quad()
        {
            if (_quad != null) return _quad;
            Mesh m = new Mesh();
            m.vertices = new[]
            {
                new Vector3(-0.5f, 0f, -0.5f), new Vector3(0.5f, 0f, -0.5f),
                new Vector3(0.5f, 0f, 0.5f), new Vector3(-0.5f, 0f, 0.5f)
            };
            m.uv = new[] { new Vector2(0f, 0f), new Vector2(1f, 0f), new Vector2(1f, 1f), new Vector2(0f, 1f) };
            m.colors = new[] { Color.white, Color.white, Color.white, Color.white };
            m.normals = new[] { Vector3.up, Vector3.up, Vector3.up, Vector3.up };
            m.triangles = new[] { 0, 2, 1, 0, 3, 2 };
            m.RecalculateBounds();
            _quad = m;
            return m;
        }

        static Mesh _quadXY;
        /// <summary>XY 平面单位四边形（面向 -Z，用于 UI/广告牌）</summary>
        public static Mesh QuadXY()
        {
            if (_quadXY != null) return _quadXY;
            Mesh m = new Mesh();
            m.vertices = new[]
            {
                new Vector3(-0.5f, -0.5f, 0f), new Vector3(0.5f, -0.5f, 0f),
                new Vector3(0.5f, 0.5f, 0f), new Vector3(-0.5f, 0.5f, 0f)
            };
            m.uv = new[] { new Vector2(0f, 0f), new Vector2(1f, 0f), new Vector2(1f, 1f), new Vector2(0f, 1f) };
            m.colors = new[] { Color.white, Color.white, Color.white, Color.white };
            m.normals = new[] { Vector3.back, Vector3.back, Vector3.back, Vector3.back };
            m.triangles = new[] { 0, 1, 2, 0, 2, 3 };
            m.RecalculateBounds();
            _quadXY = m;
            return m;
        }

        static Mesh _cyl;
        /// <summary>无线条圆柱（侧面），用于信号区光墙/伞绳等</summary>
        public static Mesh Cylinder(int seg = 48)
        {
            if (_cyl != null) return _cyl;
            Mesh m = new Mesh();
            Vector3[] v = new Vector3[(seg + 1) * 2];
            Vector2[] uv = new Vector2[(seg + 1) * 2];
            int[] tris = new int[seg * 6];
            for (int i = 0; i <= seg; i++)
            {
                float a = i / (float)seg * Mathf.PI * 2f;
                float x = Mathf.Sin(a), z = Mathf.Cos(a);
                v[i * 2] = new Vector3(x, 0f, z);
                v[i * 2 + 1] = new Vector3(x, 1f, z);
                uv[i * 2] = new Vector2(i / (float)seg * 6f, 0f);
                uv[i * 2 + 1] = new Vector2(i / (float)seg * 6f, 1f);
                if (i < seg)
                {
                    int t = i * 6;
                    tris[t] = i * 2; tris[t + 1] = i * 2 + 1; tris[t + 2] = i * 2 + 2;
                    tris[t + 3] = i * 2 + 2; tris[t + 4] = i * 2 + 1; tris[t + 5] = i * 2 + 3;
                }
            }
            m.vertices = v;
            m.uv = uv;
            m.colors = new Color[v.Length];
            for (int i = 0; i < m.colors.Length; i++) m.colors[i] = Color.white;
            m.triangles = tris;
            m.RecalculateNormals();
            m.RecalculateBounds();
            _cyl = m;
            return m;
        }
    }
}
