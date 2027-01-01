using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace BR
{
    /// <summary>界面：全部在运行时用 uGUI 生成（开始页 / HUD / 结算页），适配刘海屏</summary>
    public static class BRHud
    {
        class Btn
        {
            public int id;
            public RectTransform rt;
            public Image img;
            public Image icon;
            public Text label;
            public Color baseCol;
            public bool hidden;
        }

        static Canvas canvas;
        static RectTransform canvasRT, safeRoot;
        static Font font;
        static RectTransform menuPanel, hudPanel, resultPanel, pausePanel, helpPanel;
        static readonly List<Btn> btns = new List<Btn>();
        static RectTransform joyBase, joyKnob, joyZone;
        static Image hpFill, hpBack, armorIcon, helmetIcon, hitMark;
        static Text hpText, ammoText, weaponText, aliveText, killText, zoneText, promptText, toastText, feedText, phaseText, stateText, hintText;
        static Text[] slotName = new Text[3], slotAmmo = new Text[3];
        static Image[] slotImg = new Image[3];
        static Text resTitle, resSub, resStats, menuScore;
        static RectTransform crossRoot; static Image[] crossLines;
        static RawImage miniMap; static RenderTexture miniRT; static Camera miniCam; static Image miniArrow, miniRing;
        static RectTransform sniperOverlay;
        static float miniT, fadeHit;

        public static void Build(Transform parent)
        {
            font = LoadFont();
            GameObject go = new GameObject("HUDCanvas");
            go.transform.SetParent(parent, false);
            canvas = go.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 10;
            CanvasScaler cs = go.AddComponent<CanvasScaler>();
            cs.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            cs.referenceResolution = new Vector2(1280f, 720f);
            cs.matchWidthOrHeight = 0.5f;
            canvasRT = go.GetComponent<RectTransform>();

            safeRoot = Node("Safe", canvasRT, 0.5f, 0.5f, 0f, 0f, 1280f, 720f);
            Stretch(safeRoot);

            BuildMenu(safeRoot);
            BuildHud(safeRoot);
            BuildResult(safeRoot);
            BuildPause(safeRoot);
            BuildMinimap();
            ApplySafeArea();
            UpdateRects(true);
        }

        static Font LoadFont()
        {
            Font f = Resources.Load<Font>("Fonts/SourceHanSansSC");
            if (f != null) return f;
            try { f = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf"); } catch { f = null; }
            if (f == null) { try { f = Resources.GetBuiltinResource<Font>("Arial.ttf"); } catch { f = null; } }
            return f;
        }

        // ------------------------------------------------------------ 构建辅助
        static RectTransform Node(string name, Transform parent, float ax, float ay, float x, float y, float w, float h)
        {
            GameObject go = new GameObject(name, typeof(RectTransform));
            RectTransform rt = (RectTransform)go.transform;
            rt.SetParent(parent, false);
            rt.anchorMin = new Vector2(ax, ay);
            rt.anchorMax = new Vector2(ax, ay);
            rt.pivot = new Vector2(0.5f, 0.5f);
            rt.sizeDelta = new Vector2(w, h);
            rt.anchoredPosition = new Vector2(x, y);
            return rt;
        }

        static RectTransform Stretch(RectTransform rt)
        {
            rt.anchorMin = Vector2.zero; rt.anchorMax = Vector2.one;
            rt.pivot = new Vector2(0.5f, 0.5f);
            rt.offsetMin = Vector2.zero; rt.offsetMax = Vector2.zero;
            return rt;
        }

        static Image Img(RectTransform rt, Color c, Sprite sp = null)
        {
            Image im = rt.gameObject.AddComponent<Image>();
            im.color = c;
            if (sp != null) { im.sprite = sp; im.type = Image.Type.Simple; }
            im.raycastTarget = false;
            return im;
        }

        static Text Txt(RectTransform rt, string s, int size, Color c, TextAnchor al = TextAnchor.MiddleCenter, bool bold = false)
        {
            Text t = rt.gameObject.AddComponent<Text>();
            t.font = font;
            t.fontSize = size;
            t.color = c;
            t.alignment = al;
            t.text = s;
            t.fontStyle = bold ? FontStyle.Bold : FontStyle.Normal;
            t.raycastTarget = false;
            t.horizontalOverflow = HorizontalWrapMode.Overflow;
            t.verticalOverflow = VerticalWrapMode.Overflow;
            return t;
        }

        static RectTransform Panel(Transform parent, string name, Color c, Sprite sp = null)
        {
            RectTransform rt = Stretch(Node(name, parent, 0.5f, 0.5f, 0f, 0f, 0f, 0f));
            if (c.a > 0f) Img(rt, c, sp);
            return rt;
        }

        static Btn MakeBtn(Transform parent, int id, string label, float ax, float ay, float x, float y, float size, Color col, float fontSize = 20f, bool round = true)
        {
            RectTransform rt = Node("Btn" + id, parent, ax, ay, x, y, size, size);
            Image img = Img(rt, col, round ? Tex.SDisc : Tex.SRect);
            Text t = Txt(Node("L", rt, 0.5f, 0.5f, 0f, 0f, size, size), label, (int)fontSize, new Color(1f, 1f, 1f, 0.95f), TextAnchor.MiddleCenter, true);
            Btn b = new Btn { id = id, rt = rt, img = img, label = t, baseCol = col };
            // 外圈
            if (round)
            {
                RectTransform ring = Node("Ring", rt, 0.5f, 0.5f, 0f, 0f, size + 6f, size + 6f);
                Image ri = Img(ring, new Color(1f, 1f, 1f, 0.16f), Tex.SRing);
            }
            btns.Add(b);
            Inp.btnOn[id] = true;
            return b;
        }

        // ------------------------------------------------------------ 开始界面
        static void BuildMenu(RectTransform parent)
        {
            menuPanel = Panel(parent, "Menu", new Color(0.02f, 0.04f, 0.07f, 0.55f));
            Img(Node("TopBar", menuPanel, 0.5f, 1f, 0f, -4f, 1280f, 6f), C.A(C.Gold, 0.9f));

            Text title = Txt(Node("Title", menuPanel, 0.5f, 0.5f, 0f, 205f, 900f, 90f), "绝 地 行 动", 78, Color.white, TextAnchor.MiddleCenter, true);
            Txt(Node("Sub", menuPanel, 0.5f, 0.5f, 0f, 148f, 900f, 34f), "100 人空降 · 搜刮物资 · 躲避信号区 · 活到最后", 22, C.A(C.Gold, 0.95f));
            Img(Node("Div", menuPanel, 0.5f, 0.5f, 0f, 118f, 620f, 2f), new Color(1f, 1f, 1f, 0.22f));

            Btn start = MakeBtn(menuPanel, Inp.Start, "开 始 游 戏", 0.5f, 0.5f, 0f, 20f, 190f, C.Hex(0xE0912F, 0.95f), 30f, false);
            start.rt.sizeDelta = new Vector2(330f, 74f);
            start.img.sprite = Tex.SRect;
            start.label.rectTransform.sizeDelta = new Vector2(330f, 74f);
            Btn help = MakeBtn(menuPanel, Inp.Help, "操 作 说 明", 0.5f, 0.5f, 0f, -74f, 60f, C.Hex(0x25303C, 0.92f), 22f, false);
            help.rt.sizeDelta = new Vector2(330f, 54f);
            help.img.sprite = Tex.SRect;
            help.label.rectTransform.sizeDelta = new Vector2(330f, 54f);

            hintText = Txt(Node("Hint", menuPanel, 0.5f, 0f, 0f, 44f, 1100f, 30f),
                "左摇杆移动 · 右侧滑动转视角 · 自动开火键射击 · 可在设置中将画质调低以提升手机帧率", 17, new Color(1f, 1f, 1f, 0.6f));

            menuScore = Txt(Node("Gun", menuPanel, 0.5f, 0f, 0f, 74f, 1100f, 24f), "载入模型：Kenney CC0 素材包 · 引擎：Unity", 15, new Color(1f, 1f, 1f, 0.38f));

            // 操作说明
            helpPanel = Panel(menuPanel, "Help", new Color(0.03f, 0.05f, 0.08f, 0.94f));
            helpPanel.gameObject.SetActive(false);
            Txt(Node("HT", helpPanel, 0.5f, 1f, 0f, -70f, 900f, 50f), "操 作 说 明", 34, C.Gold, TextAnchor.MiddleCenter, true);
            Text body = Txt(Node("HB", helpPanel, 0.5f, 0.5f, 0f, 0f, 1060f, 430f),
                "移动：左下虚拟摇杆（向前推满＝奔跑）\n" +
                "视角：屏幕右侧空白处拖动\n" +
                "开火：右下红色按钮（按住连发）\n" +
                "瞄准：ADS 按钮开镜，狙击枪 4 倍镜\n" +
                "跳跃 / 下蹲 / 换弹 / 检视：右侧按钮\n" +
                "拾取：靠近物资后点「拾取」\n" +
                "投掷：手雷 / 烟雾弹按钮；治疗：绷带 / 急救包\n" +
                "切换武器：武器栏或换枪按钮；视角：第三人称 / 第一人称\n" +
                "跳伞：运输机上点「跳伞」，自由落体时靠近地面会自动开伞\n" +
                "信号区（蓝圈）外会持续掉血，跟着白圈往安全区跑\n" +
                "键鼠调试：WASD 移动，右键拖动转视角，左键开火，空格跳，C 蹲，R 换弹，I 检视，F 拾取，G 手雷，T 烟雾，H 治疗，V 视角，Tab 换枪，Esc 暂停",
                19, new Color(0.92f, 0.94f, 0.96f, 0.95f), TextAnchor.UpperLeft);
            body.lineSpacing = 1.25f;
            Btn back = MakeBtn(helpPanel, Inp.Help, "返 回", 0.5f, 0f, 0f, 70f, 60f, C.Hex(0xE0912F, 0.92f), 24f, false);
            back.rt.sizeDelta = new Vector2(240f, 56f);
            back.img.sprite = Tex.SRect;
            back.label.rectTransform.sizeDelta = new Vector2(240f, 56f);
        }

        // ------------------------------------------------------------ HUD
        static void BuildHud(RectTransform parent)
        {
            hudPanel = Panel(parent, "Hud", new Color(0f, 0f, 0f, 0f));
            hudPanel.gameObject.SetActive(false);

            // 顶部状态条
            RectTransform top = Node("Top", hudPanel, 0.5f, 1f, 0f, -34f, 520f, 44f);
            Img(Node("TopBg", top, 0.5f, 0.5f, 0f, 0f, 520f, 40f), new Color(0.03f, 0.05f, 0.08f, 0.55f), Tex.SRect);
            aliveText = Txt(Node("Alive", top, 0f, 0.5f, 96f, 0f, 150f, 36f), "存活 100", 22, Color.white, TextAnchor.MiddleCenter, true);
            killText = Txt(Node("Kills", top, 0f, 0.5f, 250f, 0f, 160f, 36f), "淘汰 0", 22, C.A(C.Gold, 1f), TextAnchor.MiddleCenter, true);
            zoneText = Txt(Node("Zone", top, 1f, 0.5f, -150f, 0f, 290f, 36f), "信号区 01:00", 21, C.Hex(0x8FD0FF), TextAnchor.MiddleCenter, true);
            phaseText = Txt(Node("Phase", top, 1f, 0.5f, -20f, 0f, 80f, 30f), "P1", 17, new Color(1f, 1f, 1f, 0.7f));

            // 血条
            RectTransform hpRoot = Node("Hp", hudPanel, 0.5f, 0f, 0f, 96f, 460f, 22f);
            hpBack = Img(Node("Back", hpRoot, 0.5f, 0.5f, 0f, 0f, 460f, 18f), new Color(0f, 0f, 0f, 0.55f), Tex.SRect);
            hpFill = Img(Node("Fill", hpRoot, 0.5f, 0.5f, 0f, 0f, 456f, 14f), C.Hex(0xF2F5F7, 0.95f), Tex.SRect);
            hpFill.type = Image.Type.Filled; hpFill.fillMethod = Image.FillMethod.Horizontal; hpFill.fillOrigin = 0; hpFill.fillAmount = 1f;
            hpText = Txt(Node("T", hpRoot, 0.5f, 0.5f, 0f, 1f, 200f, 20f), "100", 15, new Color(0f, 0f, 0f, 0.85f), TextAnchor.MiddleCenter, true);
            stateText = Txt(Node("State", hpRoot, 1f, 0.5f, 200f, 0f, 320f, 24f), "", 16, new Color(1f, 1f, 1f, 0.85f), TextAnchor.MiddleLeft);

            // 武器栏（底部中间）
            for (int i = 0; i < 3; i++)
            {
                int id = Inp.Slot1 + i;
                float x = -196f + i * 112f;
                RectTransform rt = Node("Slot" + i, hudPanel, 0.5f, 0f, x, 22f, 104f, 46f);
                slotImg[i] = Img(rt, new Color(0.05f, 0.07f, 0.1f, 0.7f), Tex.SRect);
                slotName[i] = Txt(Node("N", rt, 0.5f, 0.5f, 0f, 8f, 100f, 22f), "-", 16, new Color(1f, 1f, 1f, 0.92f), TextAnchor.MiddleCenter, true);
                slotAmmo[i] = Txt(Node("A", rt, 0.5f, 0.5f, 0f, -11f, 100f, 20f), "", 14, new Color(1f, 1f, 1f, 0.6f));
                Btn b = new Btn { id = id, rt = rt, img = slotImg[i], baseCol = new Color(0.05f, 0.07f, 0.1f, 0.7f) };
                btns.Add(b);
                Inp.btnOn[id] = true;
            }

            // 弹药文字
            ammoText = Txt(Node("Ammo", hudPanel, 0.5f, 0f, 176f, 46f, 220f, 44f), "", 34, Color.white, TextAnchor.MiddleLeft, true);
            weaponText = Txt(Node("WName", hudPanel, 0.5f, 0f, 176f, 16f, 300f, 24f), "", 17, new Color(1f, 1f, 1f, 0.8f), TextAnchor.MiddleLeft);

            // 拾取提示
            promptText = Txt(Node("Prompt", hudPanel, 0.5f, 0f, 0f, 212f, 620f, 34f), "", 21, C.A(C.Gold, 1f));
            Btn pick = MakeBtn(hudPanel, Inp.Pickup, "拾", 0.5f, 0f, 0f, 164f, 66f, C.Hex(0x2E7D32, 0.92f), 24f);

            // 摇杆
            joyZone = Node("JoyZone", hudPanel, 0f, 0f, 200f, 200f, 420f, 420f);
            joyBase = Node("JoyBase", hudPanel, 0f, 0f, 150f, 150f, 190f, 190f);
            Img(joyBase, new Color(0.04f, 0.06f, 0.09f, 0.38f), Tex.SDisc);
            Img(Node("JR", joyBase, 0.5f, 0.5f, 0f, 0f, 190f, 190f), new Color(1f, 1f, 1f, 0.22f), Tex.SRing);
            joyKnob = Node("Knob", joyBase, 0.5f, 0.5f, 0f, 0f, 76f, 76f);
            Img(joyKnob, new Color(0.92f, 0.95f, 1f, 0.72f), Tex.SDisc);

            // 右侧按钮
            MakeBtn(hudPanel, Inp.Fire, "火", 1f, 0f, -84f, 92f, 132f, C.Hex(0xD8443C, 0.78f), 34f);
            MakeBtn(hudPanel, Inp.Ads, "瞄", 1f, 0f, -96f, 232f, 94f, C.Hex(0x26333F, 0.78f), 24f);
            MakeBtn(hudPanel, Inp.Jump, "跳", 1f, 0f, -216f, 216f, 88f, C.Hex(0x26333F, 0.78f), 24f);
            MakeBtn(hudPanel, Inp.Crouch, "蹲", 1f, 0f, -212f, 96f, 88f, C.Hex(0x26333F, 0.78f), 24f);
            MakeBtn(hudPanel, Inp.Reload, "弹", 1f, 0f, -320f, 156f, 84f, C.Hex(0x26333F, 0.78f), 24f);
            MakeBtn(hudPanel, Inp.Inspect, "看", 1f, 0f, -318f, 62f, 76f, C.Hex(0x26333F, 0.78f), 22f);
            MakeBtn(hudPanel, Inp.Grenade, "雷", 0f, 0f, 330f, 250f, 84f, C.Hex(0x2F3A2B, 0.78f), 24f);
            MakeBtn(hudPanel, Inp.Smoke, "烟", 0f, 0f, 330f, 152f, 84f, C.Hex(0x2F3A2B, 0.78f), 24f);
            MakeBtn(hudPanel, Inp.Heal, "药", 0f, 0f, 108f, 250f, 84f, C.Hex(0x3A2B2B, 0.78f), 24f);
            MakeBtn(hudPanel, Inp.View, "视", 0f, 1f, 122f, -44f, 62f, C.Hex(0x26333F, 0.7f), 20f);
            MakeBtn(hudPanel, Inp.Swap, "枪", 0f, 1f, 192f, -44f, 62f, C.Hex(0x26333F, 0.7f), 20f);
            MakeBtn(hudPanel, Inp.Pause, "暂", 0f, 1f, 50f, -44f, 56f, C.Hex(0x26333F, 0.7f), 20f);

            // 准星
            crossRoot = Node("Cross", hudPanel, 0.5f, 0.5f, 0f, 0f, 10f, 10f);
            crossLines = new Image[5];
            crossLines[0] = Img(Node("U", crossRoot, 0.5f, 0.5f, 0f, 13f, 2.5f, 11f), Color.white);
            crossLines[1] = Img(Node("D", crossRoot, 0.5f, 0.5f, 0f, -13f, 2.5f, 11f), Color.white);
            crossLines[2] = Img(Node("L", crossRoot, 0.5f, 0.5f, -13f, 0f, 11f, 2.5f), Color.white);
            crossLines[3] = Img(Node("R", crossRoot, 0.5f, 0.5f, 13f, 0f, 11f, 2.5f), Color.white);
            crossLines[4] = Img(Node("Dot", crossRoot, 0.5f, 0.5f, 0f, 0f, 2.6f, 2.6f), Color.white);
            RectTransform hm = Node("Hit", crossRoot, 0.5f, 0.5f, 0f, 0f, 30f, 30f);
            hitMark = Img(hm, new Color(1f, 1f, 1f, 0f), Tex.SSoft);

            // 信息流与提示
            feedText = Txt(Node("Feed", hudPanel, 1f, 1f, -60f, -250f, 470f, 130f), "", 16, new Color(1f, 1f, 1f, 0.92f), TextAnchor.UpperRight);
            feedText.lineSpacing = 1.1f;
            toastText = Txt(Node("Toast", hudPanel, 0.5f, 0.5f, 0f, 150f, 700f, 36f), "", 22, C.A(C.Gold, 0f), TextAnchor.MiddleCenter, true);

            // 狙击镜遮罩
            sniperOverlay = Panel(hudPanel, "Sniper", new Color(0f, 0f, 0f, 0f));
            sniperOverlay.gameObject.SetActive(false);
            RectTransform v1 = Node("V1", sniperOverlay, 0.5f, 0.5f, 0f, 0f, 560f, 10f);
            Image vi1 = Img(v1, new Color(0f, 0f, 0f, 0.92f));
            vi1.sprite = Tex.SRect;
            vi1.rectTransform.sizeDelta = new Vector2(560f, 10f);
            // 四点黑边遮罩用四条黑块模拟
            RectTransform m1 = Node("M1", sniperOverlay, 0.5f, 0.5f, 0f, 260f, 2400f, 160f); Img(m1, new Color(0f, 0f, 0f, 0.92f));
            RectTransform m2 = Node("M2", sniperOverlay, 0.5f, 0.5f, 0f, -260f, 2400f, 160f); Img(m2, new Color(0f, 0f, 0f, 0.92f));
            RectTransform m3 = Node("M3", sniperOverlay, 0.5f, 0.5f, -620f, 0f, 380f, 380f); Img(m3, new Color(0f, 0f, 0f, 0.92f));
            RectTransform m4 = Node("M4", sniperOverlay, 0.5f, 0.5f, 620f, 0f, 380f, 380f); Img(m4, new Color(0f, 0f, 0f, 0.92f));

            // 小地图
            RectTransform mm = Node("Mini", hudPanel, 1f, 1f, -104f, -104f, 176f, 176f);
            Img(Node("MMBg", mm, 0.5f, 0.5f, 0f, 0f, 186f, 186f), new Color(0f, 0f, 0f, 0.55f), Tex.SRect);
            RectTransform mmImgRt = Node("MM", mm, 0.5f, 0.5f, 0f, 0f, 172f, 172f);
            miniMap = mmImgRt.gameObject.AddComponent<RawImage>();
            miniMap.raycastTarget = false;
            miniMap.color = Color.white;
            miniRing = Img(Node("Ring", mm, 0.5f, 0.5f, 0f, 0f, 300f, 300f), new Color(1f, 1f, 1f, 0.7f), Tex.SRing);
            RectTransform ar = Node("Arrow", mm, 0.5f, 0.5f, 0f, 0f, 20f, 20f);
            miniArrow = Img(ar, C.A(C.Gold, 1f), MakeArrowSprite());
            Txt(Node("MMT", mm, 0.5f, 0f, 0f, -14f, 176f, 22f), "战术地图", 13, new Color(1f, 1f, 1f, 0.75f));
        }

        static Sprite MakeArrowSprite()
        {
            int n = 32;
            Texture2D t = new Texture2D(n, n, TextureFormat.RGBA32, false);
            Color32[] px = new Color32[n * n];
            for (int y = 0; y < n; y++)
                for (int x = 0; x < n; x++)
                {
                    float fx = (x + 0.5f) / n * 2f - 1f, fy = (y + 0.5f) / n * 2f - 1f;
                    // 上尖下宽的箭头
                    float w = Mathf.Lerp(0.62f, 0.04f, Mathf.InverseLerp(0.7f, -0.6f, fy)) ;
                    bool inside = Mathf.Abs(fx) < w * (fy < 0.7f ? 1f : 0f) && fy > -0.62f && fy < 0.78f;
                    px[y * n + x] = new Color32(255, 255, 255, inside ? (byte)255 : (byte)0);
                }
            t.SetPixels32(px); t.Apply();
            t.wrapMode = TextureWrapMode.Clamp;
            return Sprite.Create(t, new Rect(0, 0, n, n), new Vector2(0.5f, 0.5f), 100f);
        }

        static void BuildMinimap()
        {
            GameObject camGo = new GameObject("MiniCam");
            camGo.transform.SetParent(BRGame.root, false);
            miniCam = camGo.AddComponent<Camera>();
            miniCam.orthographic = true;
            miniCam.orthographicSize = 175f;
            miniCam.nearClipPlane = 1f; miniCam.farClipPlane = 800f;
            miniCam.clearFlags = CameraClearFlags.SolidColor;
            miniCam.backgroundColor = C.Hex(0x1B4A63);
            miniCam.cullingMask = 1 << 0;
            miniCam.depth = -10;
            miniCam.enabled = false;
            miniCam.allowMSAA = false;
            miniRT = new RenderTexture(256, 256, 16);
            miniRT.antiAliasing = 1;
            miniCam.targetTexture = miniRT;
            if (miniMap != null) miniMap.texture = miniRT;
        }

        // ------------------------------------------------------------ 结算界面
        static void BuildResult(RectTransform parent)
        {
            resultPanel = Panel(parent, "Result", new Color(0.02f, 0.03f, 0.05f, 0.66f));
            resultPanel.gameObject.SetActive(false);
            resTitle = Txt(Node("RT", resultPanel, 0.5f, 0.5f, 0f, 148f, 1000f, 80f), "大吉大利，今晚吃鸡！", 62, C.Gold, TextAnchor.MiddleCenter, true);
            resSub = Txt(Node("RS", resultPanel, 0.5f, 0.5f, 0f, 74f, 900f, 40f), "", 26, Color.white);
            Img(Node("RD", resultPanel, 0.5f, 0.5f, 0f, 40f, 560f, 2f), new Color(1f, 1f, 1f, 0.25f));
            resStats = Txt(Node("RSt", resultPanel, 0.5f, 0.5f, 0f, -30f, 900f, 90f), "", 22, new Color(0.92f, 0.94f, 0.96f, 0.92f));
            resStats.lineSpacing = 1.3f;
            Btn again = MakeBtn(resultPanel, Inp.Restart, "再 来 一 局", 0.5f, 0.5f, 0f, -140f, 190f, C.Hex(0xE0912F, 0.95f), 30f, false);
            again.rt.sizeDelta = new Vector2(340f, 72f);
            again.img.sprite = Tex.SRect;
            again.label.rectTransform.sizeDelta = new Vector2(340f, 72f);
        }

        static void BuildPause(RectTransform parent)
        {
            pausePanel = Panel(parent, "Pause", new Color(0.02f, 0.03f, 0.05f, 0.7f));
            pausePanel.gameObject.SetActive(false);
            Txt(Node("PT", pausePanel, 0.5f, 0.5f, 0f, 90f, 600f, 60f), "已 暂 停", 44, Color.white, TextAnchor.MiddleCenter, true);
            Btn resume = MakeBtn(pausePanel, Inp.Pause, "继 续", 0.5f, 0.5f, 0f, 0f, 180f, C.Hex(0xE0912F, 0.95f), 26f, false);
            resume.rt.sizeDelta = new Vector2(280f, 60f);
            resume.img.sprite = Tex.SRect;
            resume.label.rectTransform.sizeDelta = new Vector2(280f, 60f);
            Btn again = MakeBtn(pausePanel, Inp.Restart, "重 新 开 始", 0.5f, 0.5f, 0f, -80f, 180f, C.Hex(0x25303C, 0.95f), 24f, false);
            again.rt.sizeDelta = new Vector2(280f, 56f);
            again.img.sprite = Tex.SRect;
            again.label.rectTransform.sizeDelta = new Vector2(280f, 56f);
        }

        // ------------------------------------------------------------ 适配
        public static void ApplySafeArea()
        {
            if (canvas == null) return;
            Rect sa = Screen.safeArea;
            if (sa.width <= 0f || sa.height <= 0f) return;
            float sw = Screen.width, sh = Screen.height;
            if (sw <= 0f || sh <= 0f) return;
            Vector2 aMin = new Vector2(sa.xMin / sw, sa.yMin / sh);
            Vector2 aMax = new Vector2(sa.xMax / sw, sa.yMax / sh);
            // 屏幕高度不足（高宽比过大）时四周留白，保证按钮不被刘海/圆角遮挡
            safeRoot.anchorMin = aMin; safeRoot.anchorMax = aMax;
            safeRoot.offsetMin = Vector2.zero; safeRoot.offsetMax = Vector2.zero;
        }

        public static void UpdateRects(bool rebuild = false)
        {
            if (canvas == null) return;
            if (rebuild) Canvas.ForceUpdateCanvases();
            // 摇杆触发区（底部左侧）
            if (joyZone != null)
            {
                Vector3[] c = new Vector3[4];
                joyZone.GetWorldCorners(c);
                Inp.joyRect = Rect.MinMaxRect(c[0].x, c[0].y, c[2].x, c[2].y);
                if (Inp.joyRect.width < 10f) Inp.joyRect = new Rect(0f, 0f, 0f, 0f);
            }
            bool[] got = new bool[32];
            for (int i = 0; i < btns.Count; i++)
            {
                Btn b = btns[i];
                if (!b.rt.gameObject.activeInHierarchy)
                {
                    if (!got[b.id]) Inp.btnRect[b.id] = new Rect(0f, 0f, 0f, 0f);
                    continue;
                }
                Vector3[] c = new Vector3[4];
                b.rt.GetWorldCorners(c);
                Rect r = Rect.MinMaxRect(c[0].x, c[0].y, c[2].x, c[2].y);
                // 扩大点击区域
                if (b.img.sprite == Tex.SDisc)
                {
                    float pad = Mathf.Min(r.width, r.height) * 0.08f;
                    r = new Rect(r.x - pad, r.y - pad, r.width + pad * 2f, r.height + pad * 2f);
                }
                Inp.btnRect[b.id] = r;
                got[b.id] = true;
            }
        }

        // ------------------------------------------------------------ 每帧刷新
        public static void Tick(float dt)
        {
            if (canvas == null) return;
            int sw = Screen.width, sh = Screen.height;
            if (sw != _lastW || sh != _lastH) { _lastW = sw; _lastH = sh; ApplySafeArea(); UpdateRects(true); }
            // 每帧重算点击区域：CanvasScaler 的 scaleFactor 首帧后才生效，缓存矩形会与真实显示位置错位导致点击全部落空
            UpdateRects();
            BRGame.Phase ph = BRGame.phase;
            bool menu = ph == BRGame.Phase.Menu;
            bool result = ph == BRGame.Phase.Result;
            bool paused = BRGame.paused;

            if (menuPanel.gameObject.activeSelf != menu) { menuPanel.gameObject.SetActive(menu); UpdateRects(true); }
            if (hudPanel.gameObject.activeSelf != (!menu && !result)) { hudPanel.gameObject.SetActive(!menu && !result); UpdateRects(true); }
            if (resultPanel.gameObject.activeSelf != result) { resultPanel.gameObject.SetActive(result); UpdateRects(true); }
            if (pausePanel.gameObject.activeSelf != paused) { pausePanel.gameObject.SetActive(paused); UpdateRects(true); }

            if (Inp.Pressed(Inp.Help) && helpPanel != null) { helpPanel.gameObject.SetActive(!helpPanel.gameObject.activeSelf); }

            // 按键按下反馈
            for (int i = 0; i < btns.Count; i++)
            {
                Btn b = btns[i];
                if (b.img == null) continue;
                bool on = Inp.held[b.id];
                Color c = b.baseCol;
                if (on) c = new Color(c.r * 1.5f + 0.15f, c.g * 1.5f + 0.15f, c.b * 1.5f + 0.15f, Mathf.Min(1f, c.a + 0.2f));
                b.img.color = c;
            }

            if (menu)
            {
                bool helpOpen = helpPanel != null && helpPanel.gameObject.activeSelf;
                Inp.btnOn[Inp.Start] = !helpOpen;
                if (Inp.Pressed(Inp.Start) && !helpOpen) BRGame.StartMatch();
                // 兜底：即使按钮命中失败，点屏幕空白处也能开始对局 / 关闭说明页
                else if (Inp.tapMiss)
                {
                    if (helpOpen) helpPanel.gameObject.SetActive(false);
                    else BRGame.StartMatch();
                }
                return;
            }
            if (result)
            {
                if (Inp.Pressed(Inp.Restart)) BRGame.RestartAll();
                return;
            }

            // ---------- HUD 数值 ----------
            int alive = BRBots.AliveCount() + (BRPlayer.dead ? 0 : 1);
            aliveText.text = "存活 " + alive;
            killText.text = "淘汰 " + BRPlayer.kills;
            string zstate = Zone.shrinking ? "缩圈中" : "安全";
            zoneText.text = "P" + (Zone.phase + 1) + " " + zstate + " " + Mathf.CeilToInt(Mathf.Max(0f, Zone.timer)) + "s";
            zoneText.color = Zone.Outside(BRPlayer.pos) ? C.Danger : C.Hex(0x8FD0FF);
            phaseText.text = "";

            hpFill.fillAmount = Mathf.Clamp01(BRPlayer.hp / 100f);
            hpFill.color = BRPlayer.hp > 55f ? C.Hex(0xEDF2F5) : (BRPlayer.hp > 25f ? C.Hex(0xF2B01E) : C.Hex(0xE5484D));
            hpText.text = Mathf.CeilToInt(BRPlayer.hp).ToString();
            string st = "";
            if (BRPlayer.armor > 0) st += "甲" + BRPlayer.armor + " ";
            if (BRPlayer.helmet > 0) st += "头" + BRPlayer.helmet + " ";
            st += "绷带" + BRPlayer.bandage + " 急救包" + BRPlayer.medkit + " 雷" + BRPlayer.grenade + " 烟" + BRPlayer.smoke;
            stateText.text = st;

            // 武器栏
            for (int i = 0; i < 3; i++)
            {
                WeaponState ws = BRPlayer.slots[i];
                bool act = BRPlayer.cur == i;
                slotImg[i].color = act ? new Color(0.85f, 0.53f, 0.15f, 0.92f) : new Color(0.05f, 0.07f, 0.1f, 0.62f);
                if (ws != null)
                {
                    slotName[i].text = ws.def.name;
                    slotAmmo[i].text = ws.ammo + " / " + BRPlayer.ammo[ws.def.ammoType];
                }
                else { slotName[i].text = i == 2 ? "副武器" : "空"; slotAmmo[i].text = ""; }
            }
            WeaponState cw = BRPlayer.CurWeapon;
            if (cw != null)
            {
                ammoText.text = cw.ammo + "<size=20><color=#B9C2CA> / " + BRPlayer.ammo[cw.def.ammoType] + "</color></size>";
                weaponText.text = cw.def.name + " · " + cw.def.cls + " · " + cw.def.ammoName;
            }
            else { ammoText.text = ""; weaponText.text = "空手"; }

            // 拾取提示
            LootItem near = (BRLoot.nearIdx >= 0 && BRLoot.nearIdx < BRLoot.items.Count) ? BRLoot.items[BRLoot.nearIdx] : null;
            if (near != null) promptText.text = "拾取 " + BRLoot.Label(near);
            else promptText.text = "";
            Inp.btnOn[Inp.Pickup] = near != null && BRGame.phase == BRGame.Phase.Ground;
            if (!Inp.btnOn[Inp.Pickup] && Inp.held[Inp.Pickup]) Inp.held[Inp.Pickup] = false;

            // 摇杆
            if (joyKnob != null) joyKnob.anchoredPosition = new Vector2(Inp.joyX * 0.85f, Inp.joyY * 0.85f);

            // 准星
            bool showCross = BRGame.phase == BRGame.Phase.Ground && !BRPlayer.dead;
            if (crossRoot != null)
            {
                crossRoot.gameObject.SetActive(showCross);
                if (showCross)
                {
                    float spread = 12f + (cw != null ? Mathf.Lerp(cw.def.spreadHip, cw.def.spreadAds, BRPlayer.adsK) * 4.5f : 6f) + BRPlayer.speedNow * 1.2f;
                    if (BRPlayer.crouch) spread *= 0.8f;
                    float a = Mathf.Lerp(0.95f, 0.35f, BRPlayer.adsK);
                    Color cc = new Color(1f, 1f, 1f, a);
                    for (int i = 0; i < 5; i++) crossLines[i].color = cc;
                    crossLines[0].rectTransform.anchoredPosition = new Vector2(0f, spread);
                    crossLines[1].rectTransform.anchoredPosition = new Vector2(0f, -spread);
                    crossLines[2].rectTransform.anchoredPosition = new Vector2(-spread, 0f);
                    crossLines[3].rectTransform.anchoredPosition = new Vector2(spread, 0f);
                }
            }
            // 命中提示
            if (BRGame.hitMarkT > 0f)
            {
                BRGame.hitMarkT -= dt;
                Color hc = BRGame.hitMarkKill ? C.Danger : (BRGame.hitMarkHead ? C.Hex(0xFFB300) : Color.white);
                hc.a = Mathf.Clamp01(BRGame.hitMarkT / 0.16f);
                hitMark.color = hc;
                hitMark.rectTransform.localScale = Vector3.one * (BRGame.hitMarkKill ? 1.35f : 1f);
            }
            else if (hitMark != null) hitMark.color = new Color(1f, 1f, 1f, 0f);

            // 狙击镜遮罩
            if (sniperOverlay != null)
            {
                bool scoped = BRPlayer.viewMode == 1 && cw != null && cw.def.zoom > 3f && BRPlayer.adsK > 0.6f;
                if (sniperOverlay.gameObject.activeSelf != scoped) sniperOverlay.gameObject.SetActive(scoped);
            }

            // 击杀信息流
            feedText.text = BRGame.FeedText();
            // 提示
            if (BRGame.toastT > 0f)
            {
                BRGame.toastT -= dt;
                toastText.text = BRGame.toastMsg;
                Color tc = C.Gold; tc.a = Mathf.Clamp01(BRGame.toastT / 0.4f);
                toastText.color = tc;
            }
            else if (toastText.color.a > 0f) toastText.color = new Color(1f, 1f, 1f, 0f);

            // 跳伞提示
            if (BRGame.phase == BRGame.Phase.Plane) promptText.text = Air.progress < 0.12f ? "即将飞临岛屿上空，准备跳伞" : "点击「跳」开始跳伞";
            else if (BRGame.phase == BRGame.Phase.Freefall) promptText.text = "拖动调整方向 · 点击「跳」提前开伞";
            else if (BRGame.phase == BRGame.Phase.Chute) promptText.text = "滑翔至安全区域";

            // 小地图
            miniT -= dt;
            if (miniT <= 0f && miniCam != null)
            {
                miniT = 0.16f;
                Vector3 p = BRPlayer.pos;
                float y = Mathf.Max(p.y, 20f) + 320f;
                miniCam.transform.position = new Vector3(p.x, y, p.z);
                miniCam.transform.rotation = Quaternion.Euler(90f, 0f, 0f);
                miniCam.orthographicSize = 175f;
                miniCam.Render();
                if (miniArrow != null) miniArrow.rectTransform.localRotation = Quaternion.Euler(0f, 0f, -BRPlayer.yaw * Mathf.Rad2Deg);
                if (miniRing != null)
                {
                    // 下一个安全区相对玩家的位置
                    float ppm = 172f / (175f * 2f);
                    float dx = (Zone.nx - p.x) * ppm, dy = (Zone.nz - p.z) * ppm;
                    Vector2 c = new Vector2(dx, dy);
                    if (c.magnitude > 70f) c = c.normalized * 70f;
                    float r = Mathf.Min(Zone.nr * ppm, 86f);
                    miniRing.rectTransform.anchoredPosition = c;
                    miniRing.rectTransform.sizeDelta = new Vector2(r * 2f, r * 2f);
                    miniRing.color = new Color(1f, 1f, 1f, 0.85f);
                }
            }
        }
        static int _lastW, _lastH;

        public static void ShowResult(bool won, int placement, int kills, float dmg, float timeSec)
        {
            resTitle.text = won ? "大吉大利，今晚吃鸡！" : "你 已 被 淘 汰";
            resTitle.color = won ? C.Gold : C.Hex(0xD8DEE4);
            resSub.text = won ? "第 1 名 / 100" : "第 " + placement + " 名 / 100";
            int sec = Mathf.RoundToInt(timeSec);
            resStats.text = "淘汰 " + kills + " 人　造成伤害 " + Mathf.RoundToInt(dmg) + "\n存活 " + (sec / 60) + " 分 " + (sec % 60) + " 秒";
            if (Inp.btnOn[Inp.Restart] == false) { }
        }
    }
}
