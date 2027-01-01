using UnityEngine;

namespace BR
{
    public class WeaponRig
    {
        public GameObject root;
        public Transform muzzle;
        public Transform mag;
        public Transform bolt;
        public Transform sight;      // 机瞄/瞄准镜位置
        public Transform body;
    }

    /// <summary>
    /// 程序化枪械模型。每把枪由基元拼装，带独立的弹匣（mag）、枪机（bolt）、
    /// 枪口（muzzle）节点，供 WeaponAnimator 做换弹 / 开火 / 检视动画。
    /// </summary>
    public static class WeaponModels
    {
        static GameObject Box(Transform p, string n, Vector3 pos, Vector3 size, Color c, float smooth = 0.35f)
        {
            return Util.Prim(PrimitiveType.Cube, p, n, pos, size, MatLib.Opaque(c, smooth, 0.5f), false, false);
        }

        static GameObject Cyl(Transform p, string n, Vector3 pos, Vector3 size, Color c, bool alongZ = true, float smooth = 0.35f)
        {
            var go = Util.Prim(PrimitiveType.Cylinder, p, n, pos, size, MatLib.Opaque(c, smooth, 0.6f), false, false);
            if (alongZ) go.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
            return go;
        }

        public static WeaponRig Build(WeaponType type, Transform parent)
        {
            var root = new GameObject("Weapon_" + type);
            root.transform.SetParent(parent, false);
            var rig = new WeaponRig { root = root, body = root.transform };

            Color metal = GameConfig.ColorGunMetal;
            Color grip = GameConfig.ColorGunGrip;
            Color wood = GameConfig.ColorGunWood;

            switch (type)
            {
                case WeaponType.AR:
                    Box(root.transform, "Receiver", new Vector3(0f, 0.02f, 0.04f), new Vector3(0.062f, 0.10f, 0.40f), metal);
                    Box(root.transform, "Handguard", new Vector3(0f, 0.035f, 0.32f), new Vector3(0.058f, 0.072f, 0.28f), grip);
                    Cyl(root.transform, "Barrel", new Vector3(0f, 0.035f, 0.56f), new Vector3(0.024f, 0.14f, 0.024f), metal);
                    Box(root.transform, "Stock", new Vector3(0f, 0.0f, -0.28f), new Vector3(0.05f, 0.105f, 0.26f), grip);
                    Box(root.transform, "StockTube", new Vector3(0f, 0.02f, -0.18f), new Vector3(0.03f, 0.03f, 0.14f), metal);
                    var g1 = Box(root.transform, "Grip", new Vector3(0f, -0.09f, -0.06f), new Vector3(0.045f, 0.13f, 0.055f), grip);
                    g1.transform.localRotation = Quaternion.Euler(16f, 0f, 0f);
                    Box(root.transform, "RearSight", new Vector3(0f, 0.095f, -0.06f), new Vector3(0.03f, 0.03f, 0.04f), grip);
                    Box(root.transform, "FrontSight", new Vector3(0f, 0.095f, 0.40f), new Vector3(0.012f, 0.045f, 0.012f), grip);
                    Box(root.transform, "TriggerGuard", new Vector3(0f, -0.045f, 0.0f), new Vector3(0.03f, 0.012f, 0.07f), metal);
                    break;

                case WeaponType.SMG:
                    Box(root.transform, "Receiver", new Vector3(0f, 0.02f, 0.02f), new Vector3(0.06f, 0.095f, 0.32f), metal);
                    Cyl(root.transform, "Barrel", new Vector3(0f, 0.03f, 0.28f), new Vector3(0.022f, 0.10f, 0.022f), grip);
                    Box(root.transform, "Stock", new Vector3(0f, 0.0f, -0.24f), new Vector3(0.045f, 0.09f, 0.20f), grip);
                    Box(root.transform, "Foregrip", new Vector3(0f, -0.06f, 0.14f), new Vector3(0.04f, 0.10f, 0.045f), grip);
                    var g2 = Box(root.transform, "Grip", new Vector3(0f, -0.085f, -0.06f), new Vector3(0.042f, 0.12f, 0.05f), grip);
                    g2.transform.localRotation = Quaternion.Euler(14f, 0f, 0f);
                    Box(root.transform, "RearSight", new Vector3(0f, 0.088f, -0.04f), new Vector3(0.028f, 0.028f, 0.035f), grip);
                    Box(root.transform, "FrontSight", new Vector3(0f, 0.086f, 0.24f), new Vector3(0.012f, 0.04f, 0.012f), grip);
                    break;

                case WeaponType.Shotgun:
                    Box(root.transform, "Receiver", new Vector3(0f, 0.02f, 0.02f), new Vector3(0.058f, 0.10f, 0.30f), metal);
                    Cyl(root.transform, "Barrel", new Vector3(0f, 0.045f, 0.46f), new Vector3(0.03f, 0.30f, 0.03f), metal);
                    Cyl(root.transform, "Tube", new Vector3(0f, 0.0f, 0.40f), new Vector3(0.026f, 0.26f, 0.026f), grip);
                    Box(root.transform, "Stock", new Vector3(0f, -0.01f, -0.28f), new Vector3(0.048f, 0.13f, 0.28f), wood);
                    var g3 = Box(root.transform, "Grip", new Vector3(0f, -0.07f, -0.04f), new Vector3(0.045f, 0.10f, 0.05f), wood);
                    g3.transform.localRotation = Quaternion.Euler(20f, 0f, 0f);
                    Box(root.transform, "Forend", new Vector3(0f, -0.01f, 0.26f), new Vector3(0.05f, 0.06f, 0.18f), wood);
                    break;

                case WeaponType.Sniper:
                    Box(root.transform, "Receiver", new Vector3(0f, 0.02f, 0.0f), new Vector3(0.058f, 0.095f, 0.42f), metal);
                    Cyl(root.transform, "Barrel", new Vector3(0f, 0.03f, 0.52f), new Vector3(0.022f, 0.36f, 0.022f), metal);
                    Box(root.transform, "Stock", new Vector3(0f, -0.01f, -0.36f), new Vector3(0.05f, 0.15f, 0.36f), wood);
                    var g4 = Box(root.transform, "Grip", new Vector3(0f, -0.09f, -0.08f), new Vector3(0.045f, 0.12f, 0.05f), wood);
                    g4.transform.localRotation = Quaternion.Euler(18f, 0f, 0f);
                    Cyl(root.transform, "Scope", new Vector3(0f, 0.135f, 0.04f), new Vector3(0.05f, 0.20f, 0.05f), grip);
                    Cyl(root.transform, "ScopeFront", new Vector3(0f, 0.135f, 0.20f), new Vector3(0.062f, 0.06f, 0.062f), grip);
                    Box(root.transform, "ScopeMountA", new Vector3(0f, 0.085f, -0.06f), new Vector3(0.02f, 0.06f, 0.02f), metal);
                    Box(root.transform, "ScopeMountB", new Vector3(0f, 0.085f, 0.14f), new Vector3(0.02f, 0.06f, 0.02f), metal);
                    break;

                case WeaponType.Pistol:
                    Box(root.transform, "Slide", new Vector3(0f, 0.055f, 0.06f), new Vector3(0.038f, 0.05f, 0.24f), metal);
                    Box(root.transform, "Frame", new Vector3(0f, 0.015f, 0.04f), new Vector3(0.036f, 0.035f, 0.22f), grip);
                    Cyl(root.transform, "Barrel", new Vector3(0f, 0.055f, 0.18f), new Vector3(0.018f, 0.03f, 0.018f), metal);
                    var g5 = Box(root.transform, "Grip", new Vector3(0f, -0.085f, -0.05f), new Vector3(0.04f, 0.17f, 0.055f), grip);
                    g5.transform.localRotation = Quaternion.Euler(14f, 0f, 0f);
                    Box(root.transform, "TriggerGuard", new Vector3(0f, -0.02f, 0.03f), new Vector3(0.022f, 0.012f, 0.06f), metal);
                    Box(root.transform, "Sight", new Vector3(0f, 0.085f, 0.16f), new Vector3(0.01f, 0.012f, 0.012f), grip);
                    break;
            }

            // 弹匣（独立节点，换弹时位移）
            Transform magParent = root.transform;
            Vector3 magPos;
            switch (type)
            {
                case WeaponType.AR: magPos = new Vector3(0f, -0.115f, 0.06f); break;
                case WeaponType.SMG: magPos = new Vector3(0f, -0.115f, 0.02f); break;
                case WeaponType.Shotgun: magPos = new Vector3(0f, 0.02f, 0.0f); break;
                case WeaponType.Sniper: magPos = new Vector3(0f, -0.02f, 0.02f); break;
                default: magPos = new Vector3(0f, -0.11f, -0.05f); break;
            }
            var mag = new GameObject("Mag");
            mag.transform.SetParent(magParent, false);
            mag.transform.localPosition = magPos;
            if (type == WeaponType.Pistol)
                Box(mag.transform, "MagBody", Vector3.zero, new Vector3(0.03f, 0.14f, 0.045f), grip);
            else if (type == WeaponType.Shotgun)
                Box(mag.transform, "ShellHolder", Vector3.zero, new Vector3(0.03f, 0.02f, 0.05f), metal);
            else
                Box(mag.transform, "MagBody", Vector3.zero, new Vector3(0.04f, 0.19f, 0.07f), grip);

            // 枪机（独立节点，开火后坐 / 拉栓动画）
            var bolt = new GameObject("Bolt");
            bolt.transform.SetParent(root.transform, false);
            if (type == WeaponType.Pistol)
            {
                bolt.transform.localPosition = new Vector3(0f, 0.055f, 0.06f);
                Box(bolt.transform, "SlideBody", Vector3.zero, new Vector3(0.039f, 0.045f, 0.20f), metal);
            }
            else if (type == WeaponType.Sniper)
            {
                bolt.transform.localPosition = new Vector3(0.045f, 0.055f, -0.02f);
                Cyl(bolt.transform, "BoltHandle", Vector3.zero, new Vector3(0.014f, 0.06f, 0.014f), metal, false);
                Box(bolt.transform, "BoltKnob", new Vector3(0.05f, 0f, 0f), new Vector3(0.03f, 0.03f, 0.03f), grip);
            }
            else
            {
                bolt.transform.localPosition = new Vector3(0f, 0.07f, -0.08f);
                Box(bolt.transform, "ChargingHandle", Vector3.zero, new Vector3(0.02f, 0.02f, 0.06f), metal);
            }

            var muzzle = new GameObject("Muzzle");
            muzzle.transform.SetParent(root.transform, false);
            switch (type)
            {
                case WeaponType.AR: muzzle.transform.localPosition = new Vector3(0f, 0.035f, 0.63f); break;
                case WeaponType.SMG: muzzle.transform.localPosition = new Vector3(0f, 0.03f, 0.38f); break;
                case WeaponType.Shotgun: muzzle.transform.localPosition = new Vector3(0f, 0.045f, 0.62f); break;
                case WeaponType.Sniper: muzzle.transform.localPosition = new Vector3(0f, 0.03f, 0.70f); break;
                default: muzzle.transform.localPosition = new Vector3(0f, 0.055f, 0.20f); break;
            }

            var sight = new GameObject("SightPoint");
            sight.transform.SetParent(root.transform, false);
            switch (type)
            {
                case WeaponType.AR: sight.transform.localPosition = new Vector3(0f, 0.105f, 0.10f); break;
                case WeaponType.SMG: sight.transform.localPosition = new Vector3(0f, 0.10f, 0.06f); break;
                case WeaponType.Shotgun: sight.transform.localPosition = new Vector3(0f, 0.085f, 0.30f); break;
                case WeaponType.Sniper: sight.transform.localPosition = new Vector3(0f, 0.15f, 0.10f); break;
                default: sight.transform.localPosition = new Vector3(0f, 0.09f, 0.12f); break;
            }

            rig.mag = mag.transform;
            rig.bolt = bolt.transform;
            rig.muzzle = muzzle.transform;
            rig.sight = sight.transform;
            return rig;
        }

        /// <summary>投掷物模型：手雷 / 烟雾弹。</summary>
        public static GameObject BuildGrenade(bool smoke, Transform parent)
        {
            var root = new GameObject(smoke ? "SmokeGrenade" : "FragGrenade");
            root.transform.SetParent(parent, false);
            Color body = smoke ? new Color(0.32f, 0.36f, 0.32f) : new Color(0.22f, 0.26f, 0.20f);
            Color metal = new Color(0.35f, 0.35f, 0.33f);
            Util.Prim(PrimitiveType.Sphere, root.transform, "Body", Vector3.zero,
                new Vector3(0.075f, 0.095f, 0.075f), MatLib.Opaque(body, 0.3f, 0.4f), false, false);
            Util.Prim(PrimitiveType.Cylinder, root.transform, "Neck", new Vector3(0f, 0.055f, 0f),
                new Vector3(0.032f, 0.022f, 0.032f), MatLib.Opaque(metal, 0.4f, 0.7f), false, false);
            Util.Prim(PrimitiveType.Cube, root.transform, "Lever", new Vector3(0.012f, 0.075f, 0f),
                new Vector3(0.008f, 0.07f, 0.02f), MatLib.Opaque(metal, 0.4f, 0.7f), false, false);
            if (smoke)
                Util.Prim(PrimitiveType.Cylinder, root.transform, "Stripe", new Vector3(0f, 0.01f, 0f),
                    new Vector3(0.078f, 0.012f, 0.078f), MatLib.Opaque(new Color(0.75f, 0.75f, 0.72f), 0.2f), false, false);
            return root;
        }
    }
}
