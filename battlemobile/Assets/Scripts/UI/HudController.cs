using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace BR
{
    /// <summary>整套移动端 HUD：摇杆、开火/开镜/换弹/跳/蹲/趴/切枪/检视/投掷/用药按钮、
    /// 血条、弹药、存活人数、毒圈计时、击杀播报、小地图、准星、狙击镜、跳伞提示、结算面板。</summary>
    public class HudController : MonoBehaviour
    {
        public static HudController Instance;

        Canvas _canvas;
        RectTransform _root;

        // 信息
        Text _aliveText, _killText, _zoneText, _ammoText, _weaponText, _altText, _toastText, _hintText;
        Text _healthNum, _armorText, _healText;
        Image _healthFill, _boostFill, _healFill;
        // 准星 / 受击
        RectTransform[] _crossLines;
        Image _crossDot, _hitMarker, _damageVignette;
        // 狙击镜
        RectTransform _scopeRoot;
        // 小地图
        RawImage _minimap;
        RectTransform _mapRoot, _playerMarker, _zoneRing, _nextRing;
        // 跳伞
        RectTransform _dropRoot;
        Text _dropBtnLabel;
        UiButton _dropBtn;
        // 面板
        RectTransform _startPanel, _resultPanel;
        Text _resultTitle, _resultStats;
        // 击杀播报
        readonly List<Text> _feed = new List<Text>();
        readonly List<float> _feedLife = new List<float>();
        RectTransform _feedRoot;

        float _toastTimer;
        float _hitTimer;
        float _damageAlpha;
        float _hintTimer;
        float _minimapSize = 200f;
        Texture2D _mapTex;

        public void Build()
        {
            Instance = this;
            _canvas = UIFactory.CreateCanvas("HUDCanvas", transform, 10);
            _root = (RectTransform)_canvas.transform;

            BuildInputLayer();
            BuildInfo();
            BuildMinimap();
            BuildCenter();
            BuildBars();
            BuildButtons();
            BuildDropUi();
            BuildStartPanel();
            BuildResultPanel();

            if (GameManager.Instance != null)
            {
                GameManager.Instance.OnKillFeed += AddKillFeed;
                GameManager.Instance.OnStateChanged += OnStateChanged;
            }
        }

        void OnDestroy()
        {
            if (GameManager.Instance != null)
            {
                GameManager.Instance.OnKillFeed -= AddKillFeed;
                GameManager.Instance.OnStateChanged -= OnStateChanged;
            }
            if (Instance == this) Instance = null;
        }

        // ---------------- 输入层 ----------------
        void BuildInputLayer()
        {
            // 全屏视角滑动区（放在最底层，按钮在其上方）
            var lookRt = UIFactory.Stretch("LookPad", _root);
            var lookImg = lookRt.gameObject.AddComponent<Image>();
            lookImg.color = new Color(0f, 0f, 0f, 0.001f);
            lookImg.sprite = TexLib.SquareSprite();
            lookImg.raycastTarget = true;
            lookRt.gameObject.AddComponent<LookPad>();

            // 摇杆
            var baseImg = UIFactory.Panel(_root, "Joystick", new Color(1f, 1f, 1f, 0.16f),
                new Vector2(0f, 0f), new Vector2(0.5f, 0.5f), new Vector2(230f, 230f), new Vector2(280f, 280f),
                TexLib.CircleSprite());
            baseImg.raycastTarget = true;
            var joy = baseImg.gameObject.AddComponent<VirtualJoystick>();
            var knob = UIFactory.Panel(baseImg.transform, "Knob", new Color(1f, 1f, 1f, 0.55f),
                new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(120f, 120f),
                TexLib.CircleSprite());
            joy.knob = knob.rectTransform;
            joy.radius = 95f;
        }

        // ---------------- 顶部信息 ----------------
        void BuildInfo()
        {
            _aliveText = UIFactory.Label(_root, "AliveText", "剩余 100", 30, Color.white,
                new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(32f, -28f), new Vector2(360f, 40f), TextAnchor.UpperLeft);
            _killText = UIFactory.Label(_root, "KillText", "击杀 0", 24, new Color(1f, 0.85f, 0.45f),
                new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(32f, -70f), new Vector2(360f, 34f), TextAnchor.UpperLeft);

            _zoneText = UIFactory.Label(_root, "ZoneText", "", 26, new Color(0.85f, 0.93f, 1f),
                new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -26f), new Vector2(900f, 40f));

            _hintText = UIFactory.Label(_root, "HintText", "", 24, new Color(1f, 0.92f, 0.6f),
                new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -72f), new Vector2(1100f, 34f));

            _toastText = UIFactory.Label(_root, "ToastText", "", 26, Color.white,
                new Vector2(0.5f, 0.32f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(900f, 40f));
            _toastText.color = new Color(1f, 1f, 1f, 0f);

            _feedRoot = UIFactory.Rect("KillFeed", _root, new Vector2(1f, 1f), new Vector2(1f, 1f),
                new Vector2(-28f, -250f), new Vector2(520f, 240f));
        }

        // ---------------- 小地图 ----------------
        void BuildMinimap()
        {
            _mapRoot = UIFactory.Rect("Minimap", _root, new Vector2(1f, 1f), new Vector2(1f, 1f),
                new Vector2(-28f, -28f), new Vector2(_minimapSize, _minimapSize));
            var bg = _mapRoot.gameObject.AddComponent<Image>();
            bg.sprite = TexLib.SquareSprite();
            bg.color = new Color(0.1f, 0.12f, 0.14f, 0.85f);
            bg.raycastTarget = false;

            _mapTex = BuildMapTexture(256);
            var mapGo = UIFactory.Stretch("MapImage", _mapRoot, 4f, 4f, 4f, 4f);
            _minimap = mapGo.gameObject.AddComponent<RawImage>();
            _minimap.texture = _mapTex;
            _minimap.raycastTarget = false;

            _zoneRing = UIFactory.Panel(_mapRoot, "ZoneRing", new Color(0.3f, 0.7f, 1f, 0.9f),
                new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(10f, 10f), TexLib.RingSprite(0.05f)).rectTransform;
            _nextRing = UIFactory.Panel(_mapRoot, "NextRing", new Color(1f, 1f, 1f, 0.9f),
                new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(10f, 10f), TexLib.RingSprite(0.05f)).rectTransform;

            _playerMarker = UIFactory.Panel(_mapRoot, "PlayerMarker", new Color(0.4f, 1f, 0.4f, 1f),
                new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(16f, 16f), TexLib.CircleSprite()).rectTransform;
        }

        Texture2D BuildMapTexture(int size)
        {
            var tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
            tex.wrapMode = TextureWrapMode.Clamp;
            tex.filterMode = FilterMode.Bilinear;
            var px = new Color[size * size];
            float half = GameConfig.HalfMap;
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float wx = -half + (x / (float)(size - 1)) * GameConfig.MapSize;
                    float wz = -half + (y / (float)(size - 1)) * GameConfig.MapSize;
                    float h = MapLayout.Height(wx, wz);
                    Color c;
                    if (h < GameConfig.WaterLevel)
                    {
                        c = new Color(0.16f, 0.34f, 0.48f);
                    }
                    else if (MapLayout.InCompound(wx, wz, 2f))
                    {
                        c = new Color(0.55f, 0.53f, 0.48f);
                    }
                    else
                    {
                        float t = Mathf.InverseLerp(GameConfig.WaterLevel, 50f, h);
                        c = Color.Lerp(new Color(0.28f, 0.42f, 0.22f), new Color(0.52f, 0.46f, 0.34f), t);
                        if (h > 62f) c = Color.Lerp(c, new Color(0.62f, 0.62f, 0.60f), Mathf.InverseLerp(62f, 90f, h));
                    }
                    c.a = 1f;
                    px[y * size + x] = c;
                }
            }
            tex.SetPixels(px);
            tex.Apply();
            return tex;
        }

        // ---------------- 准星 / 受击 / 狙击镜 ----------------
        void BuildCenter()
        {
            _damageVignette = UIFactory.FullPanel(_root, "DamageVignette", new Color(0.75f, 0.05f, 0.05f, 0f));

            var cross = UIFactory.Rect("Crosshair", _root, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(10f, 10f));
            _crossLines = new RectTransform[4];
            for (int i = 0; i < 4; i++)
            {
                var line = UIFactory.Panel(cross, "Line" + i, new Color(1f, 1f, 1f, 0.9f),
                    new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero,
                    (i < 2) ? new Vector2(2f, 12f) : new Vector2(12f, 2f));
                _crossLines[i] = line.rectTransform;
            }
            _crossDot = UIFactory.Panel(cross, "Dot", new Color(1f, 1f, 1f, 0.95f),
                new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(4f, 4f), TexLib.CircleSprite());

            _hitMarker = UIFactory.Panel(_root, "HitMarker", new Color(1f, 1f, 1f, 0f),
                new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(46f, 46f), TexLib.RingSprite(0.28f));

            // 狙击镜
            _scopeRoot = UIFactory.Stretch("ScopeOverlay", _root);
            var top = UIFactory.Panel(_scopeRoot, "Top", Color.black, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), Vector2.zero, new Vector2(2400f, 240f));
            var bottom = UIFactory.Panel(_scopeRoot, "Bottom", Color.black, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), Vector2.zero, new Vector2(2400f, 240f));
            var left = UIFactory.Panel(_scopeRoot, "Left", Color.black, new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), Vector2.zero, new Vector2(660f, 1080f));
            var right = UIFactory.Panel(_scopeRoot, "Right", Color.black, new Vector2(1f, 0.5f), new Vector2(1f, 0.5f), Vector2.zero, new Vector2(660f, 1080f));
            var scopeRing = UIFactory.Panel(_scopeRoot, "Ring", new Color(0f, 0f, 0f, 1f),
                new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(620f, 620f), TexLib.RingSprite(0.10f));
            var hLine = UIFactory.Panel(_scopeRoot, "HLine", new Color(0f, 0f, 0f, 0.9f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(600f, 1.5f));
            var vLine = UIFactory.Panel(_scopeRoot, "VLine", new Color(0f, 0f, 0f, 0.9f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(1.5f, 600f));
            _scopeRoot.gameObject.SetActive(false);
        }

        // ---------------- 血条 / 弹药 ----------------
        void BuildBars()
        {
            Image hFill;
            UIFactory.Bar(_root, "HealthBar", new Color(0f, 0f, 0f, 0.55f), new Color(0.92f, 0.92f, 0.92f, 0.95f),
                new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, 44f), new Vector2(600f, 22f), out hFill);
            _healthFill = hFill;

            Image bFill;
            UIFactory.Bar(_root, "BoostBar", new Color(0f, 0f, 0f, 0.45f), new Color(0.35f, 0.72f, 1f, 0.95f),
                new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, 70f), new Vector2(600f, 8f), out bFill);
            _boostFill = bFill;

            _healthNum = UIFactory.Label(_root, "HealthNum", "100", 20, Color.white,
                new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, 44f), new Vector2(600f, 22f));

            _armorText = UIFactory.Label(_root, "ArmorText", "", 20, new Color(0.85f, 0.9f, 1f),
                new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, 86f), new Vector2(600f, 26f));

            Image healFill;
            UIFactory.Bar(_root, "HealBar", new Color(0f, 0f, 0f, 0.5f), new Color(0.4f, 0.9f, 0.5f, 0.95f),
                new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, 120f), new Vector2(300f, 12f), out healFill);
            _healFill = healFill;
            _healText = UIFactory.Label(_root, "HealText", "", 20, Color.white,
                new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, 138f), new Vector2(400f, 24f));

            _ammoText = UIFactory.Label(_root, "AmmoText", "", 44, Color.white,
                new Vector2(1f, 0f), new Vector2(1f, 0f), new Vector2(-34f, 26f), new Vector2(360f, 56f), TextAnchor.LowerRight);
            _weaponText = UIFactory.Label(_root, "WeaponText", "", 22, new Color(1f, 0.92f, 0.7f),
                new Vector2(1f, 0f), new Vector2(1f, 0f), new Vector2(-34f, 88f), new Vector2(360f, 30f), TextAnchor.LowerRight);
        }

        // ---------------- 按钮 ----------------
        void BuildButtons()
        {
            Vector2 br = new Vector2(1f, 0f);

            UiButton b;
            // 开火（按住连发）
            UIFactory.Button(_root, "FireBtn", "开火", new Color(0.85f, 0.25f, 0.2f, 0.75f), Color.white,
                br, new Vector2(0.5f, 0.5f), new Vector2(-215f, 235f), new Vector2(185f, 185f), 34, out b);
            UIFactory.SetButtonHeld(b, () => { if (PlayerInput.Instance != null) PlayerInput.Instance.PressFire(); },
                () => { if (PlayerInput.Instance != null) PlayerInput.Instance.ReleaseFire(); });

            // 开镜（按住）
            UIFactory.Button(_root, "AdsBtn", "开镜", new Color(0.25f, 0.45f, 0.7f, 0.7f), Color.white,
                br, new Vector2(0.5f, 0.5f), new Vector2(-400f, 170f), new Vector2(125f, 125f), 26, out b);
            UIFactory.SetButtonHeld(b, () => { if (PlayerInput.Instance != null) PlayerInput.Instance.PressAds(); },
                () => { if (PlayerInput.Instance != null) PlayerInput.Instance.ReleaseAds(); });

            MakeTapButton("ReloadBtn", "换弹", new Vector2(-400f, 300f), 115, new Color(0.3f, 0.3f, 0.32f, 0.7f),
                () => { if (PlayerInput.Instance != null) PlayerInput.Instance.TapReload(); });
            MakeTapButton("JumpBtn", "跳跃", new Vector2(-400f, 430f), 115, new Color(0.3f, 0.32f, 0.3f, 0.7f),
                () => { if (PlayerInput.Instance != null) PlayerInput.Instance.TapJump(); });
            MakeTapButton("FragBtn", "手雷", new Vector2(-400f, 560f), 110, new Color(0.35f, 0.38f, 0.28f, 0.7f),
                () => { if (PlayerInput.Instance != null) PlayerInput.Instance.TapThrow(); });
            MakeTapButton("SmokeBtn", "烟雾", new Vector2(-400f, 685f), 110, new Color(0.45f, 0.47f, 0.47f, 0.7f),
                () => { if (PlayerInput.Instance != null) PlayerInput.Instance.TapSmoke(); });

            MakeTapButton("SwitchBtn", "切枪", new Vector2(-85f, 330f), 100, new Color(0.3f, 0.3f, 0.32f, 0.7f),
                () => { if (PlayerInput.Instance != null) PlayerInput.Instance.TapSwitch(); });
            MakeTapButton("CrouchBtn", "蹲", new Vector2(-85f, 450f), 100, new Color(0.3f, 0.32f, 0.3f, 0.7f),
                () => { if (PlayerInput.Instance != null) PlayerInput.Instance.TapCrouch(); });
            MakeTapButton("ProneBtn", "趴", new Vector2(-85f, 570f), 100, new Color(0.3f, 0.32f, 0.3f, 0.7f),
                () => { if (PlayerInput.Instance != null) PlayerInput.Instance.TapProne(); });
            MakeTapButton("HealBtn", "用药", new Vector2(-85f, 690f), 100, new Color(0.3f, 0.5f, 0.35f, 0.7f),
                () => { if (PlayerInput.Instance != null) PlayerInput.Instance.TapHeal(); });
            MakeTapButton("InspectBtn", "检视", new Vector2(-85f, 810f), 90, new Color(0.3f, 0.3f, 0.32f, 0.6f),
                () => { if (PlayerInput.Instance != null) PlayerInput.Instance.TapInspect(); });
        }

        void MakeTapButton(string name, string label, Vector2 pos, float size, Color bg, System.Action onClick)
        {
            UiButton b;
            UIFactory.Button(_root, name, label, bg, Color.white, new Vector2(1f, 0f), new Vector2(0.5f, 0.5f),
                pos, new Vector2(size, size), Mathf.RoundToInt(size * 0.26f), out b);
            b.onClick = onClick;
        }

        // ---------------- 跳伞 UI ----------------
        void BuildDropUi()
        {
            _dropRoot = UIFactory.Rect("DropUI", _root, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, 220f), new Vector2(420f, 200f));
            _altText = UIFactory.Label(_dropRoot, "AltText", "", 30, Color.white,
                new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, 0f), new Vector2(420f, 40f));

            UiButton b;
            UIFactory.Button(_dropRoot, "DropBtn", "跳伞", new Color(0.95f, 0.55f, 0.15f, 0.9f), Color.white,
                new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, 10f), new Vector2(170f, 170f), 32, out b);
            _dropBtn = b;
            _dropBtnLabel = b.GetComponentInChildren<Text>();
            b.onClick = () =>
            {
                if (PlayerInput.Instance == null) return;
                var gm = GameManager.Instance;
                if (gm != null && gm.Player != null && gm.Player.state == PlayerState.Plane)
                    PlayerInput.Instance.TapEject();
                else
                    PlayerInput.Instance.TapJump();
            };
            _dropRoot.gameObject.SetActive(false);
        }

        // ---------------- 开始面板 ----------------
        void BuildStartPanel()
        {
            _startPanel = UIFactory.Stretch("StartPanel", _root);
            var bg = _startPanel.gameObject.AddComponent<Image>();
            bg.sprite = TexLib.SquareSprite();
            bg.color = new Color(0.05f, 0.07f, 0.09f, 0.92f);
            bg.raycastTarget = true;

            UIFactory.Label(_startPanel, "Title", "大逃杀 · 手机版", 76, Color.white,
                new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, 220f), new Vector2(1200f, 110f));
            UIFactory.Label(_startPanel, "SubTitle", "100 人跳伞 · 搜刮装备 · 毒圈收缩 · 活到最后", 30, new Color(0.8f, 0.86f, 0.92f),
                new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, 120f), new Vector2(1200f, 50f));
            UIFactory.Label(_startPanel, "Tips",
                "移动端：左下摇杆移动，右侧滑动转视角，开火/开镜按住生效\n" +
                "PC 调试：WASD 移动 · 鼠标转视角 · 左键开火 · 右键开镜 · R 换弹 · 空格跳 · C 蹲 · Z 趴 · G 手雷 · H 烟雾 · F 用药 · T 检视 · 1 切枪 · 回车跳伞",
                24, new Color(0.65f, 0.72f, 0.78f),
                new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, -60f), new Vector2(1500f, 100f));

            UiButton b;
            UIFactory.Button(_startPanel, "StartBtn", "开始游戏", new Color(0.95f, 0.6f, 0.15f, 0.95f), Color.white,
                new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, -230f), new Vector2(360f, 110f), 40, out b);
            b.onClick = () =>
            {
                AudioManager.Play2D("click", 0.8f);
                if (GameManager.Instance != null) GameManager.Instance.StartMatch();
            };
        }

        // ---------------- 结算面板 ----------------
        void BuildResultPanel()
        {
            _resultPanel = UIFactory.Stretch("ResultPanel", _root);
            var bg = _resultPanel.gameObject.AddComponent<Image>();
            bg.sprite = TexLib.SquareSprite();
            bg.color = new Color(0.03f, 0.05f, 0.07f, 0.9f);
            bg.raycastTarget = true;

            _resultTitle = UIFactory.Label(_resultPanel, "ResultTitle", "", 86, new Color(1f, 0.85f, 0.35f),
                new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, 190f), new Vector2(1400f, 120f));
            _resultStats = UIFactory.Label(_resultPanel, "ResultStats", "", 34, Color.white,
                new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, 20f), new Vector2(1200f, 180f));

            UiButton b;
            UIFactory.Button(_resultPanel, "RestartBtn", "再来一局", new Color(0.95f, 0.6f, 0.15f, 0.95f), Color.white,
                new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, -220f), new Vector2(360f, 110f), 40, out b);
            b.onClick = () =>
            {
                AudioManager.Play2D("click", 0.8f);
                if (GameManager.Instance != null) GameManager.Instance.Restart();
            };
            _resultPanel.gameObject.SetActive(false);
        }

        // ---------------- 对外接口 ----------------
        public void ShowStartPanel()
        {
            if (_startPanel != null) _startPanel.gameObject.SetActive(true);
            if (_resultPanel != null) _resultPanel.gameObject.SetActive(false);
            if (_dropRoot != null) _dropRoot.gameObject.SetActive(false);
        }

        public void ShowHud(bool show)
        {
            if (_startPanel != null) _startPanel.gameObject.SetActive(false);
            if (_resultPanel != null) _resultPanel.gameObject.SetActive(false);
        }

        public void ShowResult(bool won, int placement, int kills, float time)
        {
            if (_resultPanel == null) return;
            _resultPanel.gameObject.SetActive(true);
            _resultTitle.text = won ? "胜利！活到了最后" : "第 " + Mathf.Max(1, placement) + " 名";
            _resultTitle.color = won ? new Color(1f, 0.85f, 0.35f) : new Color(0.9f, 0.9f, 0.9f);
            int sec = Mathf.FloorToInt(time);
            _resultStats.text = string.Format("击杀 {0}    存活 {1:00}:{2:00}\n本局共 {3} 名玩家", kills, sec / 60, sec % 60, GameConfig.TotalPlayers);
        }

        public void ShowHitMarker(bool head, bool kill)
        {
            _hitTimer = 0.18f;
            _hitMarker.color = kill ? new Color(1f, 0.25f, 0.2f, 1f) : (head ? new Color(1f, 0.85f, 0.3f, 1f) : Color.white);
        }

        public void FlashDamage(float amount)
        {
            _damageAlpha = Mathf.Clamp01(_damageAlpha + amount * 0.7f + 0.15f);
        }

        public void Toast(string message)
        {
            if (_toastText == null) return;
            _toastText.text = message;
            _toastTimer = 2f;
        }

        void AddKillFeed(string killer, string victim, string weapon)
        {
            string msg = string.Format("<color=#ffd27a>{0}</color> [{1}] <color=#ff8a8a>{2}</color>", killer, weapon, victim);
            var t = UIFactory.Label(_feedRoot, "Feed", msg, 24, Color.white,
                new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(0f, -_feed.Count * 30f), new Vector2(520f, 28f), TextAnchor.MiddleRight);
            _feed.Add(t);
            _feedLife.Add(6f);
            while (_feed.Count > 6)
            {
                Destroy(_feed[0].gameObject);
                _feed.RemoveAt(0);
                _feedLife.RemoveAt(0);
            }
        }

        void OnStateChanged(MatchState s)
        {
            if (s == MatchState.Lobby)
            {
                for (int i = 0; i < _feed.Count; i++) if (_feed[i] != null) Destroy(_feed[i].gameObject);
                _feed.Clear();
                _feedLife.Clear();
            }
        }

        // ---------------- 每帧刷新 ----------------
        void Update()
        {
            var gm = GameManager.Instance;
            if (gm == null || gm.Player == null) return;
            var p = gm.Player;
            float dt = Time.deltaTime;

            // 信息
            int aliveShow = gm.state == MatchState.Lobby ? GameConfig.TotalPlayers : gm.AliveCountDisplay;
            _aliveText.text = "剩余 " + aliveShow + " 人";
            _killText.text = "击杀 " + gm.kills;
            if (gm.zone != null) _zoneText.text = gm.zone.StatusText;

            // 血条
            _healthFill.fillAmount = Mathf.Clamp01(p.dmg.hp / p.dmg.maxHp);
            _healthFill.color = p.dmg.hp > 60f ? new Color(0.92f, 0.92f, 0.92f) : (p.dmg.hp > 30f ? new Color(1f, 0.75f, 0.3f) : new Color(1f, 0.35f, 0.3f));
            _healthNum.text = Mathf.CeilToInt(p.dmg.hp).ToString();
            _boostFill.fillAmount = Mathf.Clamp01(p.dmg.boost / 100f);
            _armorText.text = (p.dmg.helmetLevel > 0 ? "头盔 Lv" + p.dmg.helmetLevel + "  " : "无头盔  ") +
                              (p.dmg.vestLevel > 0 ? "防弹衣 Lv" + p.dmg.vestLevel : "无防弹衣");

            // 治疗进度
            if (p.healing)
            {
                _healFill.transform.parent.gameObject.SetActive(true);
                _healFill.fillAmount = 1f - Mathf.Clamp01(p.healTimer / Mathf.Max(0.01f, p.healDuration));
                _healText.text = "使用 " + p.healName + "…";
            }
            else
            {
                _healFill.transform.parent.gameObject.SetActive(false);
                _healText.text = "";
            }

            // 武器
            if (p.weapon != null && p.weapon.def != null)
            {
                _ammoText.text = p.weapon.ammoInMag + " / " + p.weapon.ReserveAmmo;
                _ammoText.color = p.weapon.ammoInMag <= 5 ? new Color(1f, 0.45f, 0.35f) : Color.white;
                _weaponText.text = p.weapon.def.name + (p.weapon.reloading ? "  · 换弹中" : "");
            }
            else
            {
                _ammoText.text = "";
                _weaponText.text = "空手";
            }

            // 准星
            bool showCross = p.state == PlayerState.Ground && !(p.camRig != null && p.camRig.scope);
            var crossRoot = _crossLines[0].parent.gameObject;
            crossRoot.SetActive(showCross);
            if (showCross)
            {
                float spread = p.weapon != null && p.weapon.def != null ? p.weapon.spread : 1f;
                float gap = 5f + spread * 14f;
                _crossLines[0].anchoredPosition = new Vector2(0f, gap);
                _crossLines[1].anchoredPosition = new Vector2(0f, -gap);
                _crossLines[2].anchoredPosition = new Vector2(gap, 0f);
                _crossLines[3].anchoredPosition = new Vector2(-gap, 0f);
            }

            // 狙击镜
            bool scoped = p.camRig != null && p.camRig.scope && p.aiming;
            if (_scopeRoot.gameObject.activeSelf != scoped) _scopeRoot.gameObject.SetActive(scoped);

            // 命中标记
            if (_hitTimer > 0f)
            {
                _hitTimer -= dt;
                var c = _hitMarker.color;
                c.a = Mathf.Clamp01(_hitTimer / 0.18f);
                _hitMarker.color = c;
                _hitMarker.rectTransform.localScale = Vector3.one * (1.25f - 0.25f * (1f - c.a));
            }
            else
            {
                var c = _hitMarker.color;
                c.a = 0f;
                _hitMarker.color = c;
            }

            // 受击红屏
            if (_damageAlpha > 0f)
            {
                _damageAlpha = Mathf.Max(0f, _damageAlpha - dt * 0.9f);
                var c = _damageVignette.color;
                c.a = _damageAlpha * 0.42f;
                _damageVignette.color = c;
            }

            // 提示 / Toast
            if (_toastTimer > 0f)
            {
                _toastTimer -= dt;
                var c = _toastText.color;
                c.a = Mathf.Clamp01(_toastTimer);
                _toastText.color = c;
            }
            else if (_toastText.color.a > 0f)
            {
                var c = _toastText.color;
                c.a = 0f;
                _toastText.color = c;
            }

            UpdateDropUi(p);
            UpdateMinimap(gm, p);
            UpdateFeed(dt);

            if (gm.state == MatchState.Plane)
                _hintText.text = "点击「跳伞」离开运输机 · 可随时跳伞";
            else if (p.state == PlayerState.Freefall)
                _hintText.text = "自由落体中 · 点击「开伞」提前开伞";
            else if (p.state == PlayerState.Parachute)
                _hintText.text = "滑翔中 · 摇杆控制方向";
            else
                _hintText.text = "";
        }

        void UpdateDropUi(PlayerController p)
        {
            bool show = p.state == PlayerState.Plane || p.state == PlayerState.Freefall;
            if (_dropRoot.gameObject.activeSelf != show) _dropRoot.gameObject.SetActive(show);
            if (!show) return;

            if (p.state == PlayerState.Plane)
            {
                var gm = GameManager.Instance;
                float remain = gm.plane != null ? gm.plane.RemainingDistance : 0f;
                _altText.text = string.Format("高度 {0}m · 距航线终点 {1}m", Mathf.RoundToInt(gm.plane != null ? gm.plane.transform.position.y : 0f), Mathf.RoundToInt(remain));
                _dropBtnLabel.text = "跳伞";
            }
            else
            {
                _altText.text = "高度 " + Mathf.Max(0, Mathf.RoundToInt(p.altitude)) + "m";
                _dropBtnLabel.text = "开伞";
            }
        }

        void UpdateMinimap(GameManager gm, PlayerController p)
        {
            if (_minimap == null) return;
            float scale = _minimapSize / GameConfig.MapSize;

            Vector3 pos = p.transform.position;
            _playerMarker.anchoredPosition = new Vector2((pos.x + GameConfig.HalfMap) * scale, (pos.z + GameConfig.HalfMap) * scale);
            float yaw = p.camRig != null ? p.camRig.yaw : 0f;
            _playerMarker.localRotation = Quaternion.Euler(0f, 0f, -yaw);

            if (gm.zone != null)
            {
                _zoneRing.anchoredPosition = new Vector2((gm.zone.center.x + GameConfig.HalfMap) * scale, (gm.zone.center.z + GameConfig.HalfMap) * scale);
                float d = gm.zone.radius * 2f * scale;
                _zoneRing.sizeDelta = new Vector2(d, d);

                bool showNext = !gm.zone.finished;
                if (_nextRing.gameObject.activeSelf != showNext) _nextRing.gameObject.SetActive(showNext);
                if (showNext)
                {
                    _nextRing.anchoredPosition = new Vector2((gm.zone.nextCenter.x + GameConfig.HalfMap) * scale, (gm.zone.nextCenter.z + GameConfig.HalfMap) * scale);
                    float dn = gm.zone.nextRadius * 2f * scale;
                    _nextRing.sizeDelta = new Vector2(dn, dn);
                }
            }
        }

        void UpdateFeed(float dt)
        {
            for (int i = _feed.Count - 1; i >= 0; i--)
            {
                if (_feed[i] == null)
                {
                    _feed.RemoveAt(i);
                    _feedLife.RemoveAt(i);
                    continue;
                }
                _feedLife[i] -= dt;
                if (_feedLife[i] <= 0f)
                {
                    Destroy(_feed[i].gameObject);
                    _feed.RemoveAt(i);
                    _feedLife.RemoveAt(i);
                }
            }
            for (int i = 0; i < _feed.Count; i++)
                if (_feed[i] != null)
                    _feed[i].rectTransform.anchoredPosition = new Vector2(0f, -i * 30f);
        }
    }
}
