using UnityEngine;
using UnityEngine.UI;

/// <summary>手机横屏 HUD + 触屏操作层：摇杆、开火（可边开火边滑屏转视角）、跳跃、换弹、切枪、结算。</summary>
public class HudUI : MonoBehaviour
{
    public static HudUI Instance;

    public PlayerFPS Player;
    public BattleRoyaleManager BR;

    Canvas canvas;
    Font font;
    Sprite circleSprite, rectSprite;

    Text ammoText, weaponNameText, aliveText, phaseText, killText, toastText, chuteText, endTitle, endSub, tipText, healthNum, stateText, compassText;
    Image healthFill, armorFill, hurtFlash, hitMarker;
    RectTransform joyBase, joyKnob, fireRect, jumpRect, reloadRect, swapRect, restartRect, endPanel, aimRect, viewRect, fragRect, smokeRect;
    RectTransform gearRect, settingsPanel, qLow, qMid, qHigh, volMinus, volPlus, sensMinus, sensPlus, closeSettingsRect;
    Text settingsTitle, settingsState;
    bool settingsOpen;

    int joyId = -1, fireId = -1, lookId = -1, aimId = -1;
    Vector2 joyOrigin, fireLast, lookLast;
    float toastTimer;

    bool Mobile
    {
        get
        {
            return Application.platform == RuntimePlatform.Android ||
                   Application.platform == RuntimePlatform.IPhonePlayer;
        }
    }

    public void Init(PlayerFPS player, BattleRoyaleManager br)
    {
        Instance = this;
        Player = player;
        BR = br;

        font = LoadFont();
        circleSprite = MeshUtils.CircleSprite();
        rectSprite = MeshUtils.RectSprite();

        BuildCanvas();
        BuildVitals();
        BuildTopBar();
        BuildCrosshair();
        BuildTouchControls();
        BuildSettingsPanel();
        BuildEndPanel();

        SyncWeapon(Player.Weapon);
        Refresh();
    }

    static Font LoadFont()
    {
        Font f = null;
        try { f = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf"); } catch { }
        if (f == null)
        {
            try { f = Resources.GetBuiltinResource<Font>("Arial.ttf"); } catch { }
        }
        return f;
    }

    void BuildCanvas()
    {
        var cgo = new GameObject("HUDCanvas");
        cgo.transform.SetParent(transform, false);
        canvas = cgo.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        var scaler = cgo.AddComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920f, 1080f);
        scaler.matchWidthOrHeight = 0.5f;
        cgo.AddComponent<GraphicRaycaster>();
    }

    // ---------------------------------------------------------------- 组件工厂
    Image Panel(string name, Color color, Vector2 anchor, Vector2 pos, Vector2 size, bool circle = false, Transform parent = null)
    {
        var go = new GameObject(name);
        go.transform.SetParent(parent != null ? parent : canvas.transform, false);
        var img = go.AddComponent<Image>();
        img.color = color;
        img.sprite = circle ? circleSprite : rectSprite;
        img.type = circle ? Image.Type.Simple : Image.Type.Sliced;
        img.raycastTarget = false;
        var rt = img.rectTransform;
        rt.anchorMin = anchor;
        rt.anchorMax = anchor;
        rt.pivot = new Vector2(0.5f, 0.5f);
        rt.sizeDelta = size;
        rt.anchoredPosition = pos;
        return img;
    }

    Text Label(string name, string text, int size, Color color, Vector2 anchor, Vector2 pos, Vector2 box,
        TextAnchor align = TextAnchor.MiddleLeft, Transform parent = null)
    {
        var go = new GameObject(name);
        go.transform.SetParent(parent != null ? parent : canvas.transform, false);
        var t = go.AddComponent<Text>();
        t.font = font;
        t.text = text;
        t.fontSize = size;
        t.color = color;
        t.alignment = align;
        t.raycastTarget = false;
        t.horizontalOverflow = HorizontalWrapMode.Overflow;
        t.verticalOverflow = VerticalWrapMode.Overflow;
        var rt = t.rectTransform;
        rt.anchorMin = anchor;
        rt.anchorMax = anchor;
        rt.pivot = new Vector2(0.5f, 0.5f);
        rt.sizeDelta = box;
        rt.anchoredPosition = pos;
        return t;
    }

    // ---------------------------------------------------------------- 生命 / 弹药
    void BuildVitals()
    {
        Panel("HealthBG", new Color(0f, 0f, 0f, 0.45f), new Vector2(0f, 0f), new Vector2(255f, 145f), new Vector2(430f, 30f));
        healthFill = Panel("HealthFill", new Color(0.85f, 0.85f, 0.85f, 1f), new Vector2(0f, 0f), new Vector2(40f, 145f), new Vector2(422f, 22f));
        healthFill.rectTransform.pivot = new Vector2(0f, 0.5f);
        healthFill.type = Image.Type.Filled;
        healthFill.fillMethod = Image.FillMethod.Horizontal;

        Panel("ArmorBG", new Color(0f, 0f, 0f, 0.45f), new Vector2(0f, 0f), new Vector2(255f, 112f), new Vector2(430f, 22f));
        armorFill = Panel("ArmorFill", new Color(0.35f, 0.6f, 1f), new Vector2(0f, 0f), new Vector2(40f, 112f), new Vector2(422f, 14f));
        armorFill.rectTransform.pivot = new Vector2(0f, 0.5f);
        armorFill.type = Image.Type.Filled;
        armorFill.fillMethod = Image.FillMethod.Horizontal;

        healthNum = Label("HealthNum", "100", 30, Color.white, new Vector2(0f, 0f), new Vector2(40f, 178f), new Vector2(200f, 40f));

        ammoText = Label("Ammo", "30 / 120", 46, Color.white, new Vector2(1f, 0f), new Vector2(-140f, 62f), new Vector2(460f, 70f), TextAnchor.MiddleRight);
        weaponNameText = Label("WeaponName", "M416", 26, new Color(1f, 0.9f, 0.6f), new Vector2(1f, 0f), new Vector2(-140f, 128f), new Vector2(400f, 36f), TextAnchor.MiddleRight);
        tipText = Label("Tips", "", 22, new Color(1f, 1f, 1f, 0.6f), new Vector2(1f, 0f), new Vector2(-260f, 168f), new Vector2(640f, 30f), TextAnchor.MiddleRight);

        hurtFlash = Panel("HurtFlash", new Color(0.8f, 0f, 0f, 0f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(2000f, 1200f));
        hurtFlash.rectTransform.sizeDelta = new Vector2(4000f, 2400f);
        hurtFlash.transform.SetAsFirstSibling();
    }

    void BuildTopBar()
    {
        aliveText = Label("Alive", "存活 35", 34, Color.white, new Vector2(0f, 1f), new Vector2(130f, -40f), new Vector2(320f, 44f));
        phaseText = Label("Phase", "", 32, new Color(1f, 0.95f, 0.7f), new Vector2(0.5f, 1f), new Vector2(0f, -40f), new Vector2(700f, 44f), TextAnchor.MiddleCenter);
        killText = Label("Kills", "击杀 0", 30, Color.white, new Vector2(1f, 1f), new Vector2(-110f, -40f), new Vector2(260f, 42f), TextAnchor.MiddleRight);
        toastText = Label("Toast", "", 34, new Color(1f, 0.85f, 0.4f), new Vector2(0.5f, 0.5f), new Vector2(0f, 260f), new Vector2(900f, 60f), TextAnchor.MiddleCenter);
        chuteText = Label("Chute", "", 36, Color.white, new Vector2(0.5f, 0.5f), new Vector2(0f, 130f), new Vector2(1000f, 60f), TextAnchor.MiddleCenter);
        compassText = Label("Compass", "N 0", 26, new Color(1f, 0.96f, 0.8f, 0.9f), new Vector2(0.5f, 1f), new Vector2(0f, -84f), new Vector2(520f, 32f), TextAnchor.MiddleCenter);
        stateText = Label("State", "", 34, new Color(1f, 0.95f, 0.75f), new Vector2(0.5f, 0f), new Vector2(0f, 74f), new Vector2(1200f, 48f), TextAnchor.MiddleCenter);
    }

    void BuildCrosshair()
    {
        var c = new Color(1f, 1f, 1f, 0.9f);
        Panel("AimDot", c, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(5f, 5f), true);
        Panel("AimH1", c, new Vector2(0.5f, 0.5f), new Vector2(-20f, 0f), new Vector2(14f, 2f));
        Panel("AimH2", c, new Vector2(0.5f, 0.5f), new Vector2(20f, 0f), new Vector2(14f, 2f));
        Panel("AimV1", c, new Vector2(0.5f, 0.5f), new Vector2(0f, 20f), new Vector2(2f, 14f));
        Panel("AimV2", c, new Vector2(0.5f, 0.5f), new Vector2(0f, -20f), new Vector2(2f, 14f));
        hitMarker = Panel("HitMarker", new Color(1f, 0.3f, 0.3f, 0f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(26f, 26f), true);
    }

    // ---------------------------------------------------------------- 触屏按钮
    void BuildTouchControls()
    {
        joyBase = Panel("JoyBase", new Color(1f, 1f, 1f, 0.10f), new Vector2(0f, 0f), new Vector2(300f, 300f), new Vector2(280f, 280f), true).rectTransform;
        joyKnob = Panel("JoyKnob", new Color(1f, 1f, 1f, 0.5f), new Vector2(0f, 0f), new Vector2(300f, 300f), new Vector2(120f, 120f), true).rectTransform;

        fireRect = Panel("FireBtn", new Color(1f, 0.35f, 0.3f, 0.32f), new Vector2(1f, 0f), new Vector2(-250f, 270f), new Vector2(250f, 250f), true).rectTransform;
        Label("FireText", "开火", 40, new Color(1f, 1f, 1f, 0.9f), new Vector2(1f, 0f), new Vector2(-250f, 270f), new Vector2(250f, 60f), TextAnchor.MiddleCenter);

        jumpRect = Panel("JumpBtn", new Color(1f, 1f, 1f, 0.22f), new Vector2(1f, 0f), new Vector2(-540f, 210f), new Vector2(160f, 160f), true).rectTransform;
        Label("JumpText", "跳/伞", 30, Color.white, new Vector2(1f, 0f), new Vector2(-540f, 210f), new Vector2(170f, 50f), TextAnchor.MiddleCenter);

        aimRect = Panel("AimBtn", new Color(0.4f, 0.7f, 1f, 0.22f), new Vector2(1f, 0f), new Vector2(-760f, 270f), new Vector2(170f, 170f), true).rectTransform;
        Label("AimText", "瞄准", 28, Color.white, new Vector2(1f, 0f), new Vector2(-760f, 270f), new Vector2(180f, 46f), TextAnchor.MiddleCenter);

        viewRect = Panel("ViewBtn", new Color(1f, 1f, 1f, 0.18f), new Vector2(1f, 0f), new Vector2(-760f, 460f), new Vector2(130f, 130f), true).rectTransform;
        Label("ViewText", "视角", 24, Color.white, new Vector2(1f, 0f), new Vector2(-760f, 460f), new Vector2(140f, 42f), TextAnchor.MiddleCenter);

        fragRect = Panel("FragBtn", new Color(1f, 0.75f, 0.3f, 0.24f), new Vector2(1f, 0f), new Vector2(-960f, 270f), new Vector2(140f, 140f), true).rectTransform;
        Label("FragText", "手雷", 24, Color.white, new Vector2(1f, 0f), new Vector2(-960f, 270f), new Vector2(150f, 44f), TextAnchor.MiddleCenter);
        smokeRect = Panel("SmokeBtn", new Color(0.75f, 0.78f, 0.72f, 0.24f), new Vector2(1f, 0f), new Vector2(-960f, 440f), new Vector2(140f, 140f), true).rectTransform;
        Label("SmokeText", "烟雾", 24, Color.white, new Vector2(1f, 0f), new Vector2(-960f, 440f), new Vector2(150f, 44f), TextAnchor.MiddleCenter);

        reloadRect = Panel("ReloadBtn", new Color(1f, 1f, 1f, 0.22f), new Vector2(1f, 0f), new Vector2(-250f, 500f), new Vector2(140f, 140f), true).rectTransform;
        Label("ReloadText", "换弹", 28, Color.white, new Vector2(1f, 0f), new Vector2(-250f, 500f), new Vector2(150f, 44f), TextAnchor.MiddleCenter);

        swapRect = Panel("SwapBtn", new Color(1f, 1f, 1f, 0.22f), new Vector2(1f, 0f), new Vector2(-540f, 390f), new Vector2(130f, 130f), true).rectTransform;
        Label("SwapText", "切枪", 26, Color.white, new Vector2(1f, 0f), new Vector2(-540f, 390f), new Vector2(140f, 44f), TextAnchor.MiddleCenter);

        if (!Mobile)
        {
            joyBase.gameObject.SetActive(false);
            joyKnob.gameObject.SetActive(false);
            fireRect.gameObject.SetActive(false);
            jumpRect.gameObject.SetActive(false);
            reloadRect.gameObject.SetActive(false);
            swapRect.gameObject.SetActive(false);
            aimRect.gameObject.SetActive(false);
            viewRect.gameObject.SetActive(false);
            fragRect.gameObject.SetActive(false);
            smokeRect.gameObject.SetActive(false);
            tipText.text = "WASD 移动 · 左键开火 · 右键开镜 · V 视角 · R 换弹 · F 跳伞/开伞";
        }
    }

    void BuildSettingsPanel()
    {
        // 齿轮入口（右上角）
        gearRect = Panel("GearBtn", new Color(1f, 1f, 1f, 0.18f), new Vector2(1f, 1f),
            new Vector2(-250f, -92f), new Vector2(96f, 96f), true).rectTransform;
        Label("GearText", "设", 34, Color.white, new Vector2(1f, 1f),
            new Vector2(-250f, -92f), new Vector2(96f, 44f), TextAnchor.MiddleCenter);

        // 设置主面板
        var panel = Panel("SettingsPanel", new Color(0.08f, 0.08f, 0.10f, 0.92f),
            new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(720f, 560f));
        settingsPanel = panel.rectTransform;

        settingsTitle = Label("SettingsTitle", "设置", 40, Color.white, new Vector2(0.5f, 0.5f),
            new Vector2(0f, 210f), new Vector2(400f, 56f), TextAnchor.MiddleCenter, settingsPanel);

        settingsState = Label("SettingsState", "", 26, new Color(1f, 0.9f, 0.6f), new Vector2(0.5f, 0.5f),
            new Vector2(0f, 150f), new Vector2(600f, 40f), TextAnchor.MiddleCenter, settingsPanel);

        Label("QualityLabel", "画质", 28, Color.white, new Vector2(0.5f, 0.5f),
            new Vector2(0f, 88f), new Vector2(160f, 40f), TextAnchor.MiddleCenter, settingsPanel);
        qLow = Panel("QLow", new Color(0.3f, 0.3f, 0.3f, 0.9f), new Vector2(0.5f, 0.5f),
            new Vector2(-220f, 30f), new Vector2(150f, 64f), false, settingsPanel).rectTransform;
        qMid = Panel("QMid", new Color(0.3f, 0.3f, 0.3f, 0.9f), new Vector2(0.5f, 0.5f),
            new Vector2(0f, 30f), new Vector2(150f, 64f), false, settingsPanel).rectTransform;
        qHigh = Panel("QHigh", new Color(0.3f, 0.3f, 0.3f, 0.9f), new Vector2(0.5f, 0.5f),
            new Vector2(220f, 30f), new Vector2(150f, 64f), false, settingsPanel).rectTransform;
        Label("QLowText", "低", 28, Color.white, new Vector2(0.5f, 0.5f), new Vector2(-220f, 30f), new Vector2(150f, 40f), TextAnchor.MiddleCenter, settingsPanel);
        Label("QMidText", "中", 28, Color.white, new Vector2(0.5f, 0.5f), new Vector2(0f, 30f), new Vector2(150f, 40f), TextAnchor.MiddleCenter, settingsPanel);
        Label("QHighText", "高", 28, Color.white, new Vector2(0.5f, 0.5f), new Vector2(220f, 30f), new Vector2(150f, 40f), TextAnchor.MiddleCenter, settingsPanel);

        volMinus = Panel("VolMinus", new Color(0.3f, 0.3f, 0.3f, 0.9f), new Vector2(0.5f, 0.5f),
            new Vector2(-220f, -70f), new Vector2(90f, 64f), false, settingsPanel).rectTransform;
        volPlus = Panel("VolPlus", new Color(0.3f, 0.3f, 0.3f, 0.9f), new Vector2(0.5f, 0.5f),
            new Vector2(220f, -70f), new Vector2(90f, 64f), false, settingsPanel).rectTransform;
        Label("VolMinusText", "－", 30, Color.white, new Vector2(0.5f, 0.5f), new Vector2(-220f, -70f), new Vector2(90f, 40f), TextAnchor.MiddleCenter, settingsPanel);
        Label("VolPlusText", "＋", 30, Color.white, new Vector2(0.5f, 0.5f), new Vector2(220f, -70f), new Vector2(90f, 40f), TextAnchor.MiddleCenter, settingsPanel);
        Label("VolLabel", "音量", 28, Color.white, new Vector2(0.5f, 0.5f),
            new Vector2(0f, -70f), new Vector2(160f, 40f), TextAnchor.MiddleCenter, settingsPanel);

        sensMinus = Panel("SensMinus", new Color(0.3f, 0.3f, 0.3f, 0.9f), new Vector2(0.5f, 0.5f),
            new Vector2(-220f, -170f), new Vector2(90f, 64f), false, settingsPanel).rectTransform;
        sensPlus = Panel("SensPlus", new Color(0.3f, 0.3f, 0.3f, 0.9f), new Vector2(0.5f, 0.5f),
            new Vector2(220f, -170f), new Vector2(90f, 64f), false, settingsPanel).rectTransform;
        Label("SensMinusText", "－", 30, Color.white, new Vector2(0.5f, 0.5f), new Vector2(-220f, -170f), new Vector2(90f, 40f), TextAnchor.MiddleCenter, settingsPanel);
        Label("SensPlusText", "＋", 30, Color.white, new Vector2(0.5f, 0.5f), new Vector2(220f, -170f), new Vector2(90f, 40f), TextAnchor.MiddleCenter, settingsPanel);
        Label("SensLabel", "灵敏度", 28, Color.white, new Vector2(0.5f, 0.5f),
            new Vector2(0f, -170f), new Vector2(160f, 40f), TextAnchor.MiddleCenter, settingsPanel);

        closeSettingsRect = Panel("SettingsClose", new Color(0.95f, 0.75f, 0.2f, 0.95f), new Vector2(0.5f, 0.5f),
            new Vector2(0f, -250f), new Vector2(280f, 72f), false, settingsPanel).rectTransform;
        Label("SettingsCloseText", "关闭", 30, new Color(0.1f, 0.1f, 0.1f), new Vector2(0.5f, 0.5f),
            new Vector2(0f, -250f), new Vector2(280f, 44f), TextAnchor.MiddleCenter, settingsPanel);
        settingsPanel.gameObject.SetActive(false);
    }

    void BuildEndPanel()
    {
        var p = Panel("EndPanel", new Color(0f, 0f, 0f, 0.72f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(4000f, 2400f));
        var rt = p.rectTransform;
        endPanel = rt;

        endTitle = Label("EndTitle", "", 96, Color.white, new Vector2(0.5f, 0.5f), new Vector2(0f, 110f), new Vector2(1600f, 140f), TextAnchor.MiddleCenter, rt);
        endSub = Label("EndSub", "", 36, new Color(1f, 0.9f, 0.6f), new Vector2(0.5f, 0.5f), new Vector2(0f, 10f), new Vector2(1400f, 60f), TextAnchor.MiddleCenter, rt);

        var btn = Panel("Restart", new Color(0.95f, 0.75f, 0.2f, 0.95f), new Vector2(0.5f, 0.5f), new Vector2(0f, -150f), new Vector2(340f, 96f), false, rt);
        restartRect = btn.rectTransform;
        Label("RestartText", "再来一局", 40, new Color(0.1f, 0.1f, 0.1f), new Vector2(0.5f, 0.5f), new Vector2(0f, -150f), new Vector2(340f, 96f), TextAnchor.MiddleCenter, rt);

        endPanel.gameObject.SetActive(false);
    }

    // ---------------------------------------------------------------- 更新
    void Update()
    {
        if (Player == null) return;

        if (Mobile) HandleTouches();
        else if (!Player.Dead) Player.FireHeld = Input.GetMouseButton(0);

        if (Input.GetKeyDown(KeyCode.Escape)) { settingsOpen = !settingsOpen; RefreshSettings(); }

        Refresh();
        UpdateToasts();
        UpdateHurt();
    }

    void HandleTouches()
    {
        for (int i = 0; i < Input.touchCount; i++)
        {
            Touch t = Input.GetTouch(i);
            Vector2 pos = t.position;

            if (t.phase == TouchPhase.Began)
            {
                if (settingsOpen)
                {
                    if (Hit(closeSettingsRect, pos)) { settingsOpen = false; RefreshSettings(); continue; }
                    if (Hit(qLow, pos)) SettingsStore.SetQuality(0);
                    else if (Hit(qMid, pos)) SettingsStore.SetQuality(1);
                    else if (Hit(qHigh, pos)) SettingsStore.SetQuality(2);
                    else if (Hit(volMinus, pos)) SettingsStore.SetVolume(SettingsStore.Volume - 0.1f);
                    else if (Hit(volPlus, pos)) SettingsStore.SetVolume(SettingsStore.Volume + 0.1f);
                    else if (Hit(sensMinus, pos)) SettingsStore.SetSensitivity(SettingsStore.Sensitivity - 0.02f);
                    else if (Hit(sensPlus, pos)) SettingsStore.SetSensitivity(SettingsStore.Sensitivity + 0.02f);
                    else { settingsOpen = false; RefreshSettings(); continue; }
                    RefreshSettings();
                    continue;
                }
                if (Hit(gearRect, pos)) { settingsOpen = true; RefreshSettings(); continue; }

                if (BR.GameOver)
                {
                    if (Hit(restartRect, pos)) Player.Restart();
                    continue;
                }
                if (Hit(fireRect, pos) && fireId < 0) { fireId = t.fingerId; fireLast = pos; continue; }
                if (Hit(jumpRect, pos))
                {
                    if (Player.InPlane || !Player.Landed) Player.RequestJump();
                    else Player.JumpQueued = true;
                    continue;
                }
                if (Hit(viewRect, pos)) { Player.ToggleView(); continue; }
                if (Hit(fragRect, pos)) { Player.ThrowFragQueued = true; continue; }
                if (Hit(smokeRect, pos)) { Player.ThrowSmokeQueued = true; continue; }
                if (Hit(aimRect, pos) && aimId < 0) { aimId = t.fingerId; Player.AimHeld = true; continue; }
                if (Hit(reloadRect, pos)) { Player.ReloadRequested = true; continue; }
                if (Hit(swapRect, pos)) { Player.SwapRequested = true; continue; }

                if (pos.x < Screen.width * 0.45f && pos.y < Screen.height * 0.62f && joyId < 0)
                {
                    joyId = t.fingerId;
                    joyOrigin = pos;
                    continue;
                }
                if (lookId < 0) { lookId = t.fingerId; lookLast = pos; }
                continue;
            }

            if (t.fingerId == joyId)
            {
                Vector2 d = pos - joyOrigin;
                float max = 110f;
                if (d.magnitude > max) d = d.normalized * max;
                Player.MoveInput = d / max;
                if (joyKnob != null) joyKnob.anchoredPosition = new Vector2(300f, 300f) + d * 0.8f;
                if (t.phase == TouchPhase.Ended || t.phase == TouchPhase.Canceled)
                {
                    joyId = -1;
                    Player.MoveInput = Vector2.zero;
                    if (joyKnob != null) joyKnob.anchoredPosition = new Vector2(300f, 300f);
                }
            }
            else if (t.fingerId == fireId)
            {
                // 开火同时同一根手指滑动转视角
                Player.LookInput += (pos - fireLast) * 0.35f;
                fireLast = pos;
                if (t.phase == TouchPhase.Ended || t.phase == TouchPhase.Canceled) fireId = -1;
            }
            else if (t.fingerId == lookId)
            {
                Player.LookInput += (pos - lookLast) * 0.35f;
                lookLast = pos;
                if (t.phase == TouchPhase.Ended || t.phase == TouchPhase.Canceled) lookId = -1;
            }
            else if (t.fingerId == aimId)
            {
                if (t.phase == TouchPhase.Ended || t.phase == TouchPhase.Canceled) { aimId = -1; Player.AimHeld = false; }
            }
        }
        if (!Player.Dead) Player.FireHeld = fireId >= 0;
    }

    bool Hit(RectTransform rt, Vector2 p)
    {
        return rt != null && rt.gameObject.activeInHierarchy &&
               RectTransformUtility.RectangleContainsScreenPoint(rt, p, null);
    }

    void Refresh()
    {
        if (healthFill != null) healthFill.fillAmount = Mathf.Clamp01(Player.Health / Player.MaxHealth);
        if (armorFill != null) armorFill.fillAmount = Mathf.Clamp01(Player.Armor / 100f);

        var tdm = COVEPVP.Net.NetConfig.SelectedMode == COVEPVP.Net.NetConfig.GameMode.TeamDeathmatch;
        var director = COVEPVP.Net.TeamDeathmatchDirector.Instance;
        if (tdm && director != null)
        {
            if (phaseText != null) phaseText.text = "红 " + director.RedScore.Value + " : " + director.BlueScore.Value + " 蓝 · 剩余 " + Mathf.CeilToInt(director.TimeLeft.Value) + "s";
            if (aliveText != null) aliveText.text = director.Result.Value == 0 ? "团队死斗" : TdmResultText(director.Result.Value);
        }
        else if (BR != null)
        {
            if (aliveText != null) aliveText.text = "存活 " + (BR.AliveBots + 1);
            if (phaseText != null) phaseText.text = BR.PhaseText + " · 圈半径 " + Mathf.RoundToInt(BR.CircleRadius) + "m";
        }

        if (killText != null) killText.text = "击杀 " + Player.Kills;
        if (healthNum != null) healthNum.text = Mathf.RoundToInt(Player.Health).ToString();
        if (stateText != null)
        {
            stateText.text = Player.InPlane ? "运输机已进入艾伦格上空 · 点「跳/伞」跳伞"
                : (!Player.Landed ? Player.StateName : (Player.ThirdPerson ? "第三人称（点「视角」切回第一人称）" : ""));
        }
        if (compassText != null)
        {
            float y = Mathf.Repeat(Player.Yaw, 360f);
            string dir = y < 22.5f || y >= 337.5f ? "N" : y < 67.5f ? "NE" : y < 112.5f ? "E" : y < 157.5f ? "SE"
                : y < 202.5f ? "S" : y < 247.5f ? "SW" : y < 292.5f ? "W" : "NW";
            compassText.text = dir + "  " + Mathf.RoundToInt(y) + "°";
        }
        SyncWeapon(Player.Weapon);
    }

    void RefreshSettings()
    {
        if (settingsPanel != null) settingsPanel.gameObject.SetActive(settingsOpen);
        if (settingsState != null)
            settingsState.text = "画质 " + QualityName(SettingsStore.QualityTier) +
                " · 音量 " + Mathf.RoundToInt(SettingsStore.Volume * 100) +
                " · 灵敏度 " + SettingsStore.Sensitivity.ToString("0.00");
        Highlight(qLow, SettingsStore.QualityTier == 0);
        Highlight(qMid, SettingsStore.QualityTier == 1);
        Highlight(qHigh, SettingsStore.QualityTier == 2);
        SettingsStore.ApplyTo(Player);
    }

    void Highlight(RectTransform rt, bool on)
    {
        if (rt == null) return;
        var img = rt.GetComponent<Image>();
        if (img != null) img.color = on ? new Color(0.25f, 0.55f, 0.95f, 0.95f) : new Color(0.3f, 0.3f, 0.3f, 0.9f);
    }

    static string QualityName(int t) { return t == 0 ? "低" : t == 1 ? "中" : "高"; }

    static string TdmResultText(byte result)
    {
        switch (result)
        {
            case 1: return "红队胜利";
            case 2: return "蓝队胜利";
            case 3: return "平局";
            default: return "团队死斗";
        }
    }

    public void SyncWeapon(WeaponSystem w)
    {
        if (w == null || ammoText == null) return;
        ammoText.text = w.InMag + " / " + w.Reserve;
        if (weaponNameText != null) weaponNameText.text = w.CurrentGun.Name + (w.IsReloading ? "（换弹中）" : "");
    }

    public void SetChuteHint(bool falling, bool chute, float altitude)
    {
        if (chuteText == null) return;
        chuteText.text = falling
            ? (chute ? "已开伞 · 高度 " + Mathf.RoundToInt(altitude) + "m" : "自由下落 · 高度 " + Mathf.RoundToInt(altitude) + "m · 按跳跃开伞")
            : "";
    }

    public void Toast(string msg)
    {
        if (toastText == null) return;
        toastText.text = msg;
        toastTimer = 2.4f;
    }

    public void FlashHurt()
    {
        if (hurtFlash != null) hurtFlash.color = new Color(0.8f, 0f, 0f, 0.34f);
    }

    public void FlashHitMarker()
    {
        if (hitMarker != null) hitMarker.color = new Color(1f, 0.3f, 0.3f, 0.9f);
    }

    void UpdateToasts()
    {
        if (toastTimer > 0f)
        {
            toastTimer -= Time.deltaTime;
            if (toastText != null && toastTimer <= 0f) toastText.text = "";
        }
        if (hitMarker != null && hitMarker.color.a > 0f)
        {
            Color c = hitMarker.color;
            c.a = Mathf.Max(0f, c.a - Time.deltaTime * 3f);
            hitMarker.color = c;
        }
    }

    void UpdateHurt()
    {
        if (hurtFlash == null) return;
        float a = Mathf.Clamp01(1f - Player.LastHurtAgo / 0.6f) * 0.3f;
        Color c = hurtFlash.color;
        if (Mathf.Abs(c.a - a) > 0.01f)
        {
            c.a = a;
            hurtFlash.color = c;
        }
    }

    public void ShowEnd(bool win)
    {
        if (endPanel == null) return;
        endPanel.gameObject.SetActive(true);
        endTitle.text = win ? "大吉大利" : "你被淘汰了";
        endSub.text = win
            ? "今晚吃鸡 · 击杀 " + Player.Kills + " 人"
            : "击杀 " + Player.Kills + " 人 · 场上还剩 " + (BR.AliveBots + 1) + " 人";
        if (!Mobile) endSub.text += "　（回车重开）";
        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;
    }
}
