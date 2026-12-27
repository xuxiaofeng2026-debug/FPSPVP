using UnityEngine;

/// <summary>
/// 程序化骨骼人物：骨盆/脊柱/胸/颈/头 + 双肩双肘双手 + 双髋双膝双脚，
/// 带战术背心、头盔、背包、军靴、护膝，程序化行走/奔跑/瞄准/蹲伏/腾空/跳伞姿态。
/// </summary>
public class HumanRig : MonoBehaviour
{
    public Transform Pelvis, Spine, Chest, Neck, Head;
    public Transform UpperArmL, ForearmL, HandL, UpperArmR, ForearmR, HandR;
    public Transform ThighL, ShinL, FootL, ThighR, ShinR, FootR;
    public Transform GunSocket;
    public Renderer[] Skinned;
    public bool Aiming;
    public bool Crouching;
    public float AimBlend;

    float phase;
    float crouchBlend;
    float breathe;
    Vector3 pelvisBase;
    Material shirtMat, pantsMat, skinMat, bootMat, gearMat;

    static Transform Pivot(string name, Transform parent, Vector3 pos)
    {
        var go = new GameObject(name);
        go.transform.SetParent(parent, false);
        go.transform.localPosition = pos;
        return go.transform;
    }

    static GameObject Capsule(string name, Transform parent, float radius, float length, Material mat, Vector3 offset)
    {
        var go = GameObject.CreatePrimitive(PrimitiveType.Capsule);
        go.name = name;
        Object.Destroy(go.GetComponent<Collider>());
        go.transform.SetParent(parent, false);
        go.transform.localPosition = offset;
        go.transform.localScale = new Vector3(radius * 2f, length * 0.5f, radius * 2f);
        var r = go.GetComponent<MeshRenderer>();
        if (r != null) r.sharedMaterial = mat;
        return go;
    }

    static GameObject Box(string name, Transform parent, Vector3 size, Material mat, Vector3 offset, Vector3 euler)
    {
        var go = GameObject.CreatePrimitive(PrimitiveType.Cube);
        go.name = name;
        Object.Destroy(go.GetComponent<Collider>());
        go.transform.SetParent(parent, false);
        go.transform.localPosition = offset;
        go.transform.localRotation = Quaternion.Euler(euler);
        go.transform.localScale = size;
        var r = go.GetComponent<MeshRenderer>();
        if (r != null) r.sharedMaterial = mat;
        return go;
    }

    public static HumanRig Build(Transform parent, Color shirt, Color pants, bool helmet)
    {
        var go = new GameObject("HumanRig");
        go.transform.SetParent(parent, false);
        var rig = go.AddComponent<HumanRig>();
        rig.Construct(shirt, pants, helmet);
        return rig;
    }

    void Construct(Color shirt, Color pants, bool helmet)
    {
        shirtMat = Art.ClothColor(shirt);
        pantsMat = Art.ClothColor(Color.Lerp(pants, Color.black, 0.15f));
        skinMat = Art.Skin;
        bootMat = Art.FromTex("m_boot", Art.MetalTex(), 2f, 0.15f);
        gearMat = Art.ClothColor(new Color(0.30f, 0.31f, 0.26f));

        Pelvis = Pivot("Pelvis", transform, new Vector3(0f, 0.86f, 0f));
        pelvisBase = Pelvis.localPosition;
        Spine = Pivot("Spine", Pelvis, new Vector3(0f, 0.08f, 0f));
        Chest = Pivot("Chest", Spine, new Vector3(0f, 0.20f, 0f));
        Neck = Pivot("Neck", Chest, new Vector3(0f, 0.24f, 0f));
        Head = Pivot("Head", Neck, new Vector3(0f, 0.10f, 0f));

        // 躯干：腹部 + 胸部 + 战术背心 + 背包
        Box("Belly", Pelvis, new Vector3(0.34f, 0.26f, 0.20f), shirtMat, new Vector3(0f, 0.10f, 0f), Vector3.zero);
        Box("ChestBox", Chest, new Vector3(0.40f, 0.36f, 0.22f), shirtMat, new Vector3(0f, 0.02f, 0f), Vector3.zero);
        Box("Vest", Chest, new Vector3(0.43f, 0.34f, 0.25f), gearMat, new Vector3(0f, 0.02f, 0f), Vector3.zero);
        Box("PouchL", Chest, new Vector3(0.10f, 0.10f, 0.07f), gearMat, new Vector3(-0.14f, -0.06f, 0.15f), Vector3.zero);
        Box("PouchR", Chest, new Vector3(0.10f, 0.10f, 0.07f), gearMat, new Vector3(0.14f, -0.06f, 0.15f), Vector3.zero);
        Box("Backpack", Chest, new Vector3(0.30f, 0.34f, 0.18f), gearMat, new Vector3(0f, 0.02f, -0.20f), Vector3.zero);
        Box("StrapL", Chest, new Vector3(0.06f, 0.30f, 0.05f), gearMat, new Vector3(-0.13f, 0.10f, 0.13f), new Vector3(12f, 0f, 0f));
        Box("StrapR", Chest, new Vector3(0.06f, 0.30f, 0.05f), gearMat, new Vector3(0.13f, 0.10f, 0.13f), new Vector3(12f, 0f, 0f));

        // 头 + 头盔 + 面部
        var headMesh = GameObject.CreatePrimitive(PrimitiveType.Sphere);
        Object.Destroy(headMesh.GetComponent<Collider>());
        headMesh.name = "HeadMesh";
        headMesh.transform.SetParent(Head, false);
        headMesh.transform.localScale = new Vector3(0.20f, 0.24f, 0.21f);
        headMesh.GetComponent<MeshRenderer>().sharedMaterial = skinMat;
        Box("Jaw", Head, new Vector3(0.16f, 0.10f, 0.16f), skinMat, new Vector3(0f, -0.08f, 0.02f), Vector3.zero);
        if (helmet)
        {
            var hm = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            Object.Destroy(hm.GetComponent<Collider>());
            hm.name = "Helmet";
            hm.transform.SetParent(Head, false);
            hm.transform.localPosition = new Vector3(0f, 0.045f, 0f);
            hm.transform.localScale = new Vector3(0.245f, 0.22f, 0.255f);
            hm.GetComponent<MeshRenderer>().sharedMaterial = Art.ClothColor(new Color(0.29f, 0.31f, 0.23f));
        }
        Box("Goggles", Head, new Vector3(0.19f, 0.05f, 0.03f), Art.FromTex("m_glass", Art.MetalTex(), 2f, 0.9f, 0.9f), new Vector3(0f, 0.01f, 0.11f), Vector3.zero);

        // 手臂
        UpperArmL = Pivot("UpperArmL", Chest, new Vector3(-0.22f, 0.14f, 0f));
        ForearmL = Pivot("ForearmL", UpperArmL, new Vector3(0f, -0.27f, 0f));
        HandL = Pivot("HandL", ForearmL, new Vector3(0f, -0.26f, 0f));
        UpperArmR = Pivot("UpperArmR", Chest, new Vector3(0.22f, 0.14f, 0f));
        ForearmR = Pivot("ForearmR", UpperArmR, new Vector3(0f, -0.27f, 0f));
        HandR = Pivot("HandR", ForearmR, new Vector3(0f, -0.26f, 0f));

        Capsule("UpperArmLm", UpperArmL, 0.055f, 0.28f, shirtMat, new Vector3(0f, -0.14f, 0f));
        Capsule("ForearmLm", ForearmL, 0.048f, 0.26f, shirtMat, new Vector3(0f, -0.13f, 0f));
        Capsule("UpperArmRm", UpperArmR, 0.058f, 0.28f, shirtMat, new Vector3(0f, -0.14f, 0f));
        Capsule("ForearmRm", ForearmR, 0.05f, 0.26f, shirtMat, new Vector3(0f, -0.13f, 0f));
        Box("HandLm", HandL, new Vector3(0.085f, 0.10f, 0.06f), skinMat, Vector3.zero, Vector3.zero);
        Box("HandRm", HandR, new Vector3(0.09f, 0.10f, 0.06f), skinMat, Vector3.zero, Vector3.zero);
        Box("GloveR", HandR, new Vector3(0.095f, 0.06f, 0.065f), gearMat, new Vector3(0f, -0.03f, 0f), Vector3.zero);

        // 腿
        ThighL = Pivot("ThighL", Pelvis, new Vector3(-0.105f, -0.06f, 0f));
        ShinL = Pivot("ShinL", ThighL, new Vector3(0f, -0.40f, 0f));
        FootL = Pivot("FootL", ShinL, new Vector3(0f, -0.40f, 0f));
        ThighR = Pivot("ThighR", Pelvis, new Vector3(0.105f, -0.06f, 0f));
        ShinR = Pivot("ShinR", ThighR, new Vector3(0f, -0.40f, 0f));
        FootR = Pivot("FootR", ShinR, new Vector3(0f, -0.40f, 0f));

        Capsule("ThighLm", ThighL, 0.075f, 0.40f, pantsMat, new Vector3(0f, -0.20f, 0f));
        Capsule("ShinLm", ShinL, 0.062f, 0.40f, pantsMat, new Vector3(0f, -0.20f, 0f));
        Capsule("ThighRm", ThighR, 0.075f, 0.40f, pantsMat, new Vector3(0f, -0.20f, 0f));
        Capsule("ShinRm", ShinR, 0.062f, 0.40f, pantsMat, new Vector3(0f, -0.20f, 0f));
        Box("BootL", FootL, new Vector3(0.12f, 0.09f, 0.24f), bootMat, new Vector3(0f, 0f, 0.05f), Vector3.zero);
        Box("BootR", FootR, new Vector3(0.12f, 0.09f, 0.24f), bootMat, new Vector3(0f, 0f, 0.05f), Vector3.zero);
        Box("KneeL", ShinL, new Vector3(0.13f, 0.10f, 0.06f), gearMat, new Vector3(0f, -0.02f, 0.06f), Vector3.zero);
        Box("KneeR", ShinR, new Vector3(0.13f, 0.10f, 0.06f), gearMat, new Vector3(0f, -0.02f, 0.06f), Vector3.zero);

        GunSocket = HandR;
    }

    /// <summary>挂枪到右手（模型本地 +Z 为枪口朝向）。</summary>
    public void HoldWeapon(GameObject gun)
    {
        if (gun == null) return;
        gun.transform.SetParent(HandR, false);
        gun.transform.localPosition = new Vector3(0f, -0.04f, 0.03f);
        gun.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
    }

    public void Tick(float planarSpeed, bool sprint, bool ground, float dt, bool freefall = false, bool chute = false)
    {
        if (dt <= 0f) dt = 0.016f;
        breathe += dt;
        AimBlend = Mathf.MoveTowards(AimBlend, Aiming ? 1f : 0f, dt * 6f);
        crouchBlend = Mathf.MoveTowards(crouchBlend, Crouching ? 1f : 0f, dt * 6f);

        float speedN = Mathf.Clamp01(planarSpeed / 6.2f);
        phase += dt * (2.2f + planarSpeed * 1.15f);
        float swing = Mathf.Lerp(18f, 52f, speedN) * (sprint ? 1.15f : 1f);

        if (freefall || chute)
        {
            // 自由落体 / 伞降姿态：身体前倾或直立，四肢张开
            float sway = Mathf.Sin(Time.time * (chute ? 1.6f : 3.2f)) * (chute ? 4f : 9f);
            ThighL.localRotation = Quaternion.Euler(-(chute ? 12f : 8f) + sway, 0f, 6f);
            ThighR.localRotation = Quaternion.Euler(-(chute ? 12f : 8f) - sway, 0f, -6f);
            ShinL.localRotation = Quaternion.Euler(chute ? 16f : 24f, 0f, 0f);
            ShinR.localRotation = Quaternion.Euler(chute ? 16f : 24f, 0f, 0f);
            if (chute)
            {
                UpperArmL.localRotation = Quaternion.Euler(-155f + sway, 0f, 18f);
                UpperArmR.localRotation = Quaternion.Euler(-155f - sway, 0f, -18f);
                ForearmL.localRotation = Quaternion.Euler(-35f, 0f, 0f);
                ForearmR.localRotation = Quaternion.Euler(-35f, 0f, 0f);
                Pelvis.localPosition = pelvisBase;
                Chest.localRotation = Quaternion.Euler(6f + sway * 0.3f, 0f, 0f);
            }
            else
            {
                UpperArmL.localRotation = Quaternion.Euler(-108f + sway, 0f, 42f);
                UpperArmR.localRotation = Quaternion.Euler(-108f - sway, 0f, -42f);
                ForearmL.localRotation = Quaternion.Euler(-52f, 0f, 0f);
                ForearmR.localRotation = Quaternion.Euler(-52f, 0f, 0f);
                Pelvis.localPosition = pelvisBase;
                Chest.localRotation = Quaternion.Euler(24f, 0f, sway * 0.4f);
            }
            Head.localRotation = Quaternion.Euler(-32f, sway * 0.6f, 0f);
            return;
        }

        // 蹲伏：下身下沉、屈膝
        Pelvis.localPosition = pelvisBase + new Vector3(0f, -0.30f * crouchBlend, 0.02f * crouchBlend);

        float legSwing = swing * (1f - crouchBlend * 0.35f);
        float sinL = Mathf.Sin(phase), sinR = Mathf.Sin(phase + Mathf.PI);

        ThighL.localRotation = Quaternion.Euler(-sinL * legSwing - crouchBlend * 62f, 0f, 2f);
        ThighR.localRotation = Quaternion.Euler(-sinR * legSwing - crouchBlend * 62f, 0f, -2f);
        ShinL.localRotation = Quaternion.Euler(Mathf.Max(0f, sinL * legSwing * 1.1f) + crouchBlend * 78f, 0f, 0f);
        ShinR.localRotation = Quaternion.Euler(Mathf.Max(0f, sinR * legSwing * 1.1f) + crouchBlend * 78f, 0f, 0f);
        FootL.localRotation = Quaternion.Euler(-6f - sinL * 6f, 0f, 0f);
        FootR.localRotation = Quaternion.Euler(-6f - sinR * 6f, 0f, 0f);

        // 躯干呼吸 + 奔跑前倾
        Chest.localRotation = Quaternion.Euler(2f + Mathf.Sin(breathe * 2f) * 0.8f + speedN * 9f, 0f, 0f);
        Spine.localRotation = Quaternion.Euler(speedN * 4f, 0f, 0f);
        Head.localRotation = Quaternion.Euler(-speedN * 7f, 0f, 0f);

        if (AimBlend > 0.02f)
        {
            Quaternion aimL = Quaternion.Euler(-78f, 0f, 26f);
            Quaternion aimR = Quaternion.Euler(-80f, 0f, -18f);
            UpperArmL.localRotation = Quaternion.Slerp(UpperArmL.localRotation, aimL, AimBlend);
            UpperArmR.localRotation = Quaternion.Slerp(UpperArmR.localRotation, aimR, AimBlend);
            ForearmL.localRotation = Quaternion.Slerp(ForearmL.localRotation, Quaternion.Euler(-46f, 0f, -18f), AimBlend);
            ForearmR.localRotation = Quaternion.Slerp(ForearmR.localRotation, Quaternion.Euler(-8f, 0f, 0f), AimBlend);
            Chest.localRotation = Quaternion.Slerp(Chest.localRotation, Quaternion.Euler(3f, -16f * AimBlend, 0f), AimBlend);
        }
        else
        {
            UpperArmL.localRotation = Quaternion.Euler(sinR * swing * 0.75f, 0f, 6f);
            UpperArmR.localRotation = Quaternion.Euler(sinL * swing * 0.75f, 0f, -6f);
            ForearmL.localRotation = Quaternion.Euler(-18f - Mathf.Abs(sinR) * 22f, 0f, 0f);
            ForearmR.localRotation = Quaternion.Euler(-22f - Mathf.Abs(sinL) * 26f, 0f, 0f);
        }

        if (!ground)
        {
            ThighL.localRotation = Quaternion.Euler(-18f, 0f, 4f);
            ThighR.localRotation = Quaternion.Euler(-26f, 0f, -4f);
            ShinL.localRotation = Quaternion.Euler(34f, 0f, 0f);
            ShinR.localRotation = Quaternion.Euler(20f, 0f, 0f);
            UpperArmL.localRotation = Quaternion.Euler(-35f, 0f, 26f);
            UpperArmR.localRotation = Quaternion.Euler(-28f, 0f, -26f);
        }
    }

    /// <summary>第一人称时只隐藏头部，保留身体。</summary>
    public void HideHead(bool hide)
    {
        if (Head == null) return;
        for (int i = 0; i < Head.childCount; i++)
        {
            var c = Head.GetChild(i).gameObject;
            if (c.name == "Helmet" || c.name == "HeadMesh" || c.name == "Jaw" || c.name == "Goggles") c.SetActive(!hide);
        }
    }

    public void SetVisible(bool v)
    {
        foreach (var r in GetComponentsInChildren<Renderer>(true)) r.enabled = v;
    }
}
