using UnityEngine;

namespace BR
{
    /// <summary>
    /// 程序化人形骨架：由基元拼装，节点全部暴露给 CharacterAnimator 做程序化动画，
    /// 同时提供头部/躯干位置供弹道做精确命中判定（解析射线-胶囊/球求交，不依赖碰撞体）。
    /// </summary>
    public class HumanoidRig : MonoBehaviour
    {
        public Transform body, hips, torso, headPivot, head;
        public Transform shoulderL, elbowL, handL;
        public Transform shoulderR, elbowR, handR;
        public Transform legL, kneeL, footL;
        public Transform legR, kneeR, footR;
        public Transform weaponSocket;

        GameObject _vest, _helmet, _bag, _headMesh;
        float _height = 1.82f;

        public static HumanoidRig Create(GameObject root, Color shirt, Color pants, Color skin)
        {
            var rig = root.AddComponent<HumanoidRig>();
            rig.Build(shirt, pants, skin);
            return rig;
        }

        void Build(Color shirt, Color pants, Color skin)
        {
            var shirtMat = MatLib.Opaque(shirt, 0.12f);
            var pantsMat = MatLib.Opaque(pants, 0.12f);
            var skinMat = MatLib.Opaque(skin, 0.2f);
            var bootMat = MatLib.Opaque(new Color(0.12f, 0.11f, 0.10f), 0.2f);

            body = NewNode(transform, "Body", new Vector3(0f, 0.95f, 0f));
            hips = NewNode(body, "Hips", Vector3.zero);
            Util.Prim(PrimitiveType.Cube, hips, "HipsMesh", Vector3.zero, new Vector3(0.34f, 0.22f, 0.22f), pantsMat, false);

            torso = NewNode(body, "Torso", new Vector3(0f, 0.06f, 0f));
            Util.Prim(PrimitiveType.Cube, torso, "Chest", new Vector3(0f, 0.26f, 0f), new Vector3(0.40f, 0.52f, 0.23f), shirtMat, false);

            // 背心 / 背包 / 头盔（按等级显示）
            _vest = Util.Prim(PrimitiveType.Cube, torso, "Vest", new Vector3(0f, 0.27f, 0f), new Vector3(0.44f, 0.40f, 0.27f), MatLib.Opaque(new Color(0.30f, 0.34f, 0.30f), 0.2f), false);
            _bag = Util.Prim(PrimitiveType.Cube, torso, "Bag", new Vector3(0f, 0.27f, -0.19f), new Vector3(0.30f, 0.38f, 0.16f), MatLib.Opaque(new Color(0.42f, 0.34f, 0.22f), 0.1f), false);

            headPivot = NewNode(torso, "HeadPivot", new Vector3(0f, 0.56f, 0f));
            _headMesh = Util.Prim(PrimitiveType.Cube, headPivot, "Head", new Vector3(0f, 0.12f, 0f), new Vector3(0.23f, 0.25f, 0.23f), skinMat, false);
            head = _headMesh.transform;
            _helmet = Util.Prim(PrimitiveType.Cube, headPivot, "Helmet", new Vector3(0f, 0.20f, 0f), new Vector3(0.27f, 0.17f, 0.27f), MatLib.Opaque(new Color(0.26f, 0.30f, 0.28f), 0.3f), false);

            // 手臂
            BuildArm("L", new Vector3(-0.25f, 0.47f, 0f), shirtMat, skinMat, out shoulderL, out elbowL, out handL);
            BuildArm("R", new Vector3(0.25f, 0.47f, 0f), shirtMat, skinMat, out shoulderR, out elbowR, out handR);

            // 腿
            BuildLeg("L", new Vector3(-0.11f, -0.06f, 0f), pantsMat, bootMat, out legL, out kneeL, out footL);
            BuildLeg("R", new Vector3(0.11f, -0.06f, 0f), pantsMat, bootMat, out legR, out kneeR, out footR);

            weaponSocket = NewNode(torso, "WeaponSocket", new Vector3(0.14f, 0.36f, 0.16f));

            SetGear(0, 0, 0);
        }

        void BuildArm(string side, Vector3 pos, Material sleeve, Material skinMat, out Transform shoulder, out Transform elbow, out Transform hand)
        {
            shoulder = NewNode(torso, "Shoulder" + side, pos);
            Util.Prim(PrimitiveType.Cube, shoulder, "UpperArm", new Vector3(0f, -0.15f, 0f), new Vector3(0.11f, 0.30f, 0.11f), sleeve, false);
            elbow = NewNode(shoulder, "Elbow" + side, new Vector3(0f, -0.30f, 0f));
            Util.Prim(PrimitiveType.Cube, elbow, "Forearm", new Vector3(0f, -0.14f, 0f), new Vector3(0.10f, 0.28f, 0.10f), skinMat, false);
            hand = NewNode(elbow, "Hand" + side, new Vector3(0f, -0.28f, 0f));
            Util.Prim(PrimitiveType.Cube, hand, "HandMesh", new Vector3(0f, -0.04f, 0f), new Vector3(0.09f, 0.10f, 0.10f), skinMat, false);
        }

        void BuildLeg(string side, Vector3 pos, Material pants, Material boot, out Transform leg, out Transform knee, out Transform foot)
        {
            leg = NewNode(body, "Leg" + side, pos);
            Util.Prim(PrimitiveType.Cube, leg, "Thigh", new Vector3(0f, -0.22f, 0f), new Vector3(0.16f, 0.44f, 0.17f), pants, false);
            knee = NewNode(leg, "Knee" + side, new Vector3(0f, -0.44f, 0f));
            Util.Prim(PrimitiveType.Cube, knee, "Shin", new Vector3(0f, -0.22f, 0f), new Vector3(0.14f, 0.44f, 0.15f), pants, false);
            foot = NewNode(knee, "Foot" + side, new Vector3(0f, -0.44f, 0f));
            Util.Prim(PrimitiveType.Cube, foot, "FootMesh", new Vector3(0f, 0.03f, 0.05f), new Vector3(0.13f, 0.07f, 0.25f), boot, false);
        }

        static Transform NewNode(Transform parent, string name, Vector3 localPos)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.localPosition = localPos;
            return go.transform;
        }

        public void SetGear(int vestLevel, int helmetLevel, int bagLevel)
        {
            if (_vest != null) _vest.SetActive(vestLevel > 0);
            if (_helmet != null) _helmet.SetActive(helmetLevel > 0);
            if (_bag != null) _bag.SetActive(bagLevel > 0);
        }

        /// <summary>头部世界坐标（爆头判定用）。</summary>
        public Vector3 HeadCenter
        {
            get { return head != null ? head.position : transform.position + Vector3.up * 1.6f; }
        }

        /// <summary>躯干胶囊：返回起点/终点/半径（世界坐标）。</summary>
        public void BodyCapsule(float heightScale, out Vector3 a, out Vector3 b, out float r)
        {
            float h = _height * heightScale;
            Vector3 p = transform.position;
            r = 0.26f * Mathf.Clamp(heightScale, 0.6f, 1f);
            a = p + Vector3.up * (r + 0.1f);
            b = p + Vector3.up * Mathf.Max(r + 0.15f, h - 0.45f);
        }
    }
}
