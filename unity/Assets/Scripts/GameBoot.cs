using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public enum Phase { Lobby, Loading, Play, Pause, Dead }

// 主控：状态机 / 输入 / HUD / 生成
public class GameBoot : MonoBehaviour
{
    public static GameBoot I;

    public Phase phase = Phase.Lobby;
    public Camera cam;
    public PlayerRig player;

    public string mapId = "island";
    string selectedId = "island";
    Transform worldRoot;
    readonly List<Enemy> enemies = new List<Enemy>();

    public int kills;
    public int deaths;
    public float timeLeft = 300f;
    public bool vibrateOn = true;

    public Camera mapCam;
    public RenderTexture mapRT;
    bool mapOpen;
    float mapTimer;
    string zoneName = "野外";
    float zoneTimer;

    float hitMarkerT;
    float hurtT;
    float lastVib;
    string toast = "";
    float toastT;

    Texture2D lobbyBg;
    string dbgTap = "";
    string runtimeErr = "";

    // 加载界面
    float loadP;
    string loadText = "";
    string loadErr = "";
    float loadT;
    bool loading;

    // 输入状态
    int joyId = -1;
    Vector2 joyOrigin;
    Vector2 joyNow;
    int lookId = -1;
    Vector2 lookPrev;
    int fireId = -1;
    bool fireHeld;
    bool crouchHeld;
    bool jumpQueued;
    bool invY;      // 视角上下反转
    bool invStick;  // 摇杆上下反转

    // UI 布局
    float uiScale = 1f;
    float uiW = 1280f;
    Rect rCard1, rCard2, rStart, rVib, rPause, rMap, rFire, rJump, rReload, rCrouch, rJoy, rResume, rRetry, rLobby, rRetry2, rLobby2, rInvY, rInvStick, rSens, rTab1, rTab2, rTab3, rModeCard;
    Vector2 joyCenter;

    GUIStyle sTitle, sSub, sBig, sMid, sSmall, sBtn, sCenter, sLeft;
    bool stylesReady;

    void Awake()
    {
        I = this;
        Application.targetFrameRate = 60;
        QualitySettings.vSyncCount = 0;
        Screen.sleepTimeout = SleepTimeout.NeverSleep;
        CreateCamera();
        UpdateLayout();
        lobbyBg = Resources.Load<Texture2D>("lobby_bg");
        if (lobbyBg != null) Debug.Log("[COVE] lobby_bg " + lobbyBg.width + "x" + lobbyBg.height);
        invY = PlayerPrefs.GetInt("cove_invy", 0) == 1;
        invStick = PlayerPrefs.GetInt("cove_invstick", 0) == 1;
        sensStep = PlayerPrefs.GetInt("cove_sens", 1);
        ApplySensitivity();
    }

    int sensStep = 1;
    static readonly float[] SensValues = { 0.070f, 0.100f, 0.135f, 0.180f };
    static readonly string[] SensNames = { "慢", "标准", "快", "很快" };
    string sensLabel { get { return SensNames[Mathf.Clamp(sensStep, 0, 3)]; } }

    void ApplySensitivity()
    {
        if (player != null) player.sensitivity = SensValues[Mathf.Clamp(sensStep, 0, 3)];
    }

    void CycleSensitivity()
    {
        sensStep = (sensStep + 1) % SensValues.Length;
        PlayerPrefs.SetInt("cove_sens", sensStep);
        PlayerPrefs.Save();
        ApplySensitivity();
    }

    void CreateCamera()
    {
        var go = new GameObject("MainCamera");
        go.tag = "MainCamera";
        cam = go.AddComponent<Camera>();
        cam.fieldOfView = 74f;
        cam.nearClipPlane = 0.05f;
        cam.farClipPlane = 1200f;
        cam.clearFlags = CameraClearFlags.SolidColor;
        cam.backgroundColor = new Color(0.56f, 0.70f, 0.80f);
        go.transform.position = new Vector3(0f, 1.6f, 26f);
    }

    // 俯视小地图相机（手动渲染，省性能）
    void CreateMapCam()
    {
        if (mapCam != null) return;
        var go = new GameObject("MapCam");
        mapCam = go.AddComponent<Camera>();
        mapCam.orthographic = true;
        mapCam.orthographicSize = 300f;
        mapCam.transform.rotation = Quaternion.Euler(90f, 0f, 0f);
        mapCam.clearFlags = CameraClearFlags.SolidColor;
        mapCam.backgroundColor = new Color(0.05f, 0.08f, 0.10f);
        mapCam.nearClipPlane = 1f;
        mapCam.farClipPlane = 1500f;
        mapCam.depth = -10f;
        mapCam.enabled = false;
        mapRT = new RenderTexture(512, 512, 16);
        mapRT.filterMode = FilterMode.Bilinear;
        mapCam.targetTexture = mapRT;
    }

    void RenderMap()
    {
        if (mapCam == null || player == null) return;
        Vector3 pp = player.transform.position;
        if (mapOpen)
        {
            mapCam.orthographicSize = World.Half * 1.03f;
            mapCam.transform.position = new Vector3(0f, 900f, 0f);
        }
        else
        {
            mapCam.orthographicSize = 300f;
            mapCam.transform.position = new Vector3(pp.x, pp.y + 700f, pp.z);
        }
        mapCam.transform.rotation = Quaternion.Euler(90f, 0f, 0f);
        bool fog = RenderSettings.fog;
        RenderSettings.fog = false;
        mapCam.enabled = true;
        mapCam.Render();
        mapCam.enabled = false;
        RenderSettings.fog = fog;
    }

    /* ---------------- 开局 / 重置 ---------------- */

    public void StartGame(string id)
    {
        if (loading) return;
        mapId = id;
        var spec = World.Get(id);
        if (spec == null) return;

        loading = true;
        loadP = 0f; loadErr = ""; loadT = 0f;
        loadText = "准备生成世界…";
        joyId = -1; lookId = -1; fireId = -1;
        fireHeld = false; crouchHeld = false;
        Time.timeScale = 1f;
        phase = Phase.Loading;
        StartCoroutine(LoadRoutine(spec));
    }

    void LoadFail(string where, System.Exception e)
    {
        loadErr = where + " 失败：" + e.GetType().Name + " " + e.Message;
        loading = false;
        Debug.LogError(loadErr);
    }

    IEnumerator LoadRoutine(MapSpec spec)
    {
        // 先让加载界面画出来（关键：不要同步做完再显示）
        loadText = "初始化…";
        yield return null;
        yield return null;

        loadText = "清理旧场景…";
        loadP = 0.02f;
        yield return null;
        if (worldRoot != null) Destroy(worldRoot.gameObject);
        worldRoot = null;
        for (int i = 0; i < enemies.Count; i++) if (enemies[i] != null) Destroy(enemies[i].gameObject);
        enemies.Clear();
        if (player != null) { player.cam = null; player.enabled = false; Destroy(player.gameObject); player = null; }
        if (mapCam != null) { Destroy(mapCam.targetTexture); Destroy(mapCam.gameObject); mapCam = null; mapRT = null; }
        Resources.UnloadUnusedAssets();
        yield return null;

        loadText = "生成写实材质（18 套 PBR 贴图）…";
        loadP = 0.08f;
        yield return null;
        try { Tex.Warm(); } catch (System.Exception e) { LoadFail("贴图生成", e); }
        if (loadErr.Length > 0) { yield return StartCoroutine(ErrBack()); yield break; }
        yield return null;

        loadText = "生成 8×8 公里高度场…";
        loadP = 0.16f;
        yield return null;
        Transform root = null;
        try { root = World.BeginBuild(spec, null); } catch (System.Exception e) { LoadFail("地形高度场", e); }
        if (loadErr.Length > 0) { yield return StartCoroutine(ErrBack()); yield break; }
        yield return null;

        int total = Terr.Chunks * Terr.Chunks;
        for (int i = 0; i < total; i += 2)
        {
            int to = Mathf.Min(total, i + 2);
            loadText = "雕刻地形分块 " + to + " / " + total;
            loadP = 0.18f + 0.46f * ((float)to / total);
            yield return null;
            try { World.BuildChunks(i, to); } catch (System.Exception e) { LoadFail("地形网格", e); }
            if (loadErr.Length > 0) { yield return StartCoroutine(ErrBack()); yield break; }
            yield return null;
        }

        loadText = "注入水面与公路…";
        loadP = 0.66f;
        yield return null;
        try { World.BuildWaterRoads(root, spec); } catch (System.Exception e) { LoadFail("水面公路", e); }
        if (loadErr.Length > 0) { yield return StartCoroutine(ErrBack()); yield break; }
        yield return null;

        loadText = "搭建主城 / 港口 / 工厂 / 军事基地…";
        loadP = 0.72f;
        yield return null;
        try { World.BuildProps(root, spec); } catch (System.Exception e) { LoadFail("据点建筑", e); }
        if (loadErr.Length > 0) { yield return StartCoroutine(ErrBack()); yield break; }
        yield return null;

        loadText = "种树、撒礁石、铺农田…";
        loadP = 0.86f;
        yield return null;
        try { World.BuildScatter(root, spec); } catch (System.Exception e) { LoadFail("植被地形细节", e); }
        if (loadErr.Length > 0) { yield return StartCoroutine(ErrBack()); yield break; }
        yield return null;

        worldRoot = root;
        loadText = "合并静态网格（提速）…";
        loadP = 0.93f;
        yield return null;
        try { World.FinishBuild(root, spec); } catch (System.Exception e) { LoadFail("静态合批", e); }

        loadText = "部署玩家与敌人…";
        loadP = 0.97f;
        yield return null;
        try { SetupPlayerAndEnemies(spec); } catch (System.Exception e) { LoadFail("玩家部署", e); }

        loadP = 1f;
        loadText = "进入战场";
        yield return null;
        yield return null;

        loading = false;
        phase = Phase.Play;
        ShowToast(spec.title + " · 开始");
    }

    IEnumerator ErrBack()
    {
        loadT = 0f;
        while (loadT < 3.5f) { loadT += Time.unscaledDeltaTime; yield return null; }
        phase = Phase.Lobby;
        loading = false;
    }

    void SetupPlayerAndEnemies(MapSpec spec)
    {
        CreateMapCam();
        mapOpen = false;
        zoneName = World.PoiAt(World.Spawns[0]);
        var go = new GameObject("Player");
        Vector3 sp = World.Spawns[0];
        sp.y = World.SampleHeight(sp.x, sp.z) + 0.6f;
        go.transform.position = sp;
        var cc = go.AddComponent<CharacterController>();
        cc.height = 1.8f;
        cc.radius = 0.4f;
        cc.center = new Vector3(0f, 0.9f, 0f);
        cc.slopeLimit = 50f;
        cc.stepOffset = 0.4f;

        var rig = go.AddComponent<PlayerRig>();
        rig.cc = cc;
        rig.cam = cam;
        float lookX = World.Pois.Count > 0 ? World.Pois[0].pos.x - sp.x : 0f;
        float lookZ = World.Pois.Count > 0 ? World.Pois[0].pos.z - sp.z : 1f;
        rig.yaw = Mathf.Atan2(lookX, lookZ) * Mathf.Rad2Deg;
        player = rig;
        ApplySensitivity();

        cam.transform.position = go.transform.position + Vector3.up * 1.62f;
        cam.transform.rotation = Quaternion.Euler(0f, rig.yaw, 0f);

        kills = 0;
        deaths = 0;
        timeLeft = 300f;
        fireHeld = false;
        crouchHeld = false;
        joyId = -1;
        lookId = -1;
        fireId = -1;

        cam.backgroundColor = spec.sky;
        SpawnWave(spec);
    }

    void SpawnWave(MapSpec spec)
    {
        for (int i = 1; i < World.Spawns.Length && i <= 6; i++)
        {
            Vector3 ep = World.Spawns[i];
            ep.y = World.SampleHeight(ep.x, ep.z) + 0.3f;
            var e = Enemy.Spawn(ep, worldRoot, player.transform, new Color(0.72f, 0.32f, 0.28f));
            enemies.Add(e);
        }
    }

    int AliveCount()
    {
        int n = 0;
        for (int i = 0; i < enemies.Count; i++) if (enemies[i] != null && !enemies[i].dead) n++;
        return n;
    }

    void RespawnTick()
    {
        if (phase != Phase.Play) return;
        if (AliveCount() >= 6) return;
        int idx = Random.Range(1, World.Spawns.Length);
        Vector3 ep = World.Spawns[idx];
        ep.y = World.SampleHeight(ep.x, ep.z) + 0.3f;
        var e = Enemy.Spawn(ep, worldRoot, player.transform, new Color(0.72f, 0.32f, 0.28f));
        enemies.Add(e);
    }

    public void RespawnPlayer()
    {
        if (player == null) return;
        Vector3 sp = World.Spawns[0];
        sp.y = World.SampleHeight(sp.x, sp.z) + 0.6f;
        player.transform.position = sp;
    }

    /* ---------------- 回调 ---------------- */

    public void OnPlayerShot()
    {
        Vibrate();
    }

    public void OnPlayerHurt(float dmg)
    {
        hurtT = Mathf.Min(1f, hurtT + dmg * 0.05f);
        Vibrate();
    }

    public void OnHitMarker()
    {
        hitMarkerT = 0.14f;
    }

    public void OnMantle()
    {
        ShowToast("翻越 +1");
        Vibrate();
    }

    public void OnReloadStart()
    {
        ShowToast("换弹中…");
    }

    public void OnPlayerDead()
    {
        deaths++;
        phase = Phase.Dead;
        Time.timeScale = 0f;
    }

    public void OnEnemyKilled(Enemy e)
    {
        kills++;
        Vibrate();
        ShowToast("击杀 +1  合击 " + kills);
    }

    void Vibrate()
    {
        if (!vibrateOn) return;
        if (Time.unscaledTime - lastVib < 0.16f) return;
        lastVib = Time.unscaledTime;
        try { Handheld.Vibrate(); } catch { }
    }

    void ShowToast(string s)
    {
        toast = s;
        toastT = 1.6f;
    }

    /* ---------------- 布局 ---------------- */

    void UpdateLayout()
    {
        uiScale = Mathf.Max(0.4f, Screen.height / 720f);
        uiW = Screen.width / uiScale;

        float cw = Mathf.Min(340f, (uiW - 130f) * 0.5f);
        float cx = uiW * 0.5f;
        rCard1 = new Rect(20f, 150f, 136f, 52f);
        rCard2 = new Rect(20f, 212f, 136f, 52f);
        rTab1 = rCard1;
        rTab2 = rCard2;
        rTab3 = new Rect(20f, 274f, 136f, 52f);
        rModeCard = new Rect(20f, 344f, 300f, 104f);
        rStart = new Rect(cx - 180f, 612f, 360f, 86f);
        rVib = new Rect(uiW - 208f, 632f, 184f, 48f);

        rFire = new Rect(uiW - 215f, 500f, 175f, 175f);
        rJump = new Rect(uiW - 410f, 520f, 104f, 104f);
        rReload = new Rect(uiW - 410f, 400f, 104f, 104f);
        rCrouch = new Rect(uiW - 250f, 356f, 104f, 104f);
        rPause = new Rect(uiW - 76f, 22f, 52f, 52f);
        rMap = new Rect(uiW - 136f, 22f, 52f, 52f);

        joyCenter = new Vector2(160f, 560f);
        rJoy = new Rect(joyCenter.x - 105f, joyCenter.y - 105f, 210f, 210f);

        rResume = new Rect(cx - 150f, 330f, 300f, 62f);
        rRetry = new Rect(cx - 150f, 400f, 300f, 62f);
        rLobby = new Rect(cx - 150f, 470f, 300f, 62f);
        rInvY = new Rect(cx - 150f, 546f, 146f, 54f);
        rInvStick = new Rect(cx + 4f, 546f, 146f, 54f);
        rSens = new Rect(cx - 150f, 610f, 300f, 50f);
        rRetry2 = new Rect(cx - 150f, 470f, 300f, 64f);
        rLobby2 = new Rect(cx - 150f, 546f, 300f, 64f);
    }

    // 统一成 GUI 坐标（左上原点、y 向下），和所有 Rect 完全一致
    Vector2 ScreenToUi(Vector2 screenPos)
    {
        return new Vector2(screenPos.x / uiScale, screenPos.y / uiScale);
    }

    /* ---------------- 输入 ---------------- */

    void Update()
    {
        try { Tick(); }
        catch (System.Exception e) { runtimeErr = e.GetType().Name + " " + e.Message; }
    }

    void Tick()
    {
        UpdateLayout();
        float dt = Time.unscaledDeltaTime;

        if (hitMarkerT > 0f) hitMarkerT -= dt;
        if (hurtT > 0f) hurtT = Mathf.Max(0f, hurtT - dt * 1.6f);
        if (toastT > 0f) toastT -= dt;

#if UNITY_EDITOR || UNITY_STANDALONE
        if (Input.GetMouseButtonDown(0))
        {
            Vector2 p = ScreenToUi(Input.mousePosition);
            if (phase == Phase.Lobby) TapLobby(p);
            else if (phase == Phase.Pause) TapPause(p);
            else if (phase == Phase.Dead) TapDead(p);
        }
#endif

        if (phase == Phase.Loading) return;

        // 触屏：任何阶段都先派发，由 TouchDown 按阶段分流（大厅/暂停/死亡也能点按钮）
        for (int i = 0; i < Input.touchCount; i++)
        {
            var t = Input.touches[i];
            Vector2 p = ScreenToUi(t.position);
            switch (t.phase)
            {
                case TouchPhase.Began: TouchDown(t.fingerId, p); break;
                case TouchPhase.Moved:
                case TouchPhase.Stationary: TouchMove(t.fingerId, p); break;
                default: TouchUp(t.fingerId); break;
            }
        }

        if (phase != Phase.Play) return;

#if UNITY_EDITOR || UNITY_STANDALONE
        DesktopInput();
#endif

        // 应用移动
        if (player != null)
        {
            Vector2 mv = Vector2.zero;
            if (joyId >= 0)
            {
                Vector2 d = (joyNow - joyOrigin) / 85f;
                d.y = -d.y;                      // 屏幕 y 向下 → 前为正
                if (invStick) d.y = -d.y;
                if (d.magnitude < 0.16f) d = Vector2.zero;   // 死区，避免手抖乱走
                mv = Vector2.ClampMagnitude(d, 1f);
            }
            player.moveInput = mv;
            player.sprint = mv.magnitude > 0.86f;
            player.crouch = crouchHeld;

            if (jumpQueued) { player.Jump(); jumpQueued = false; }
            if (fireHeld) player.TryFire();
        }

        // 计时
        if (phase == Phase.Play)
        {
            timeLeft -= Time.deltaTime;
            if (timeLeft <= 0f)
            {
                timeLeft = 0f;
                phase = Phase.Dead;
                Time.timeScale = 0f;
            }
        }

        if (Time.frameCount % 90 == 0) RespawnTick();

        if (phase == Phase.Play && player != null)
        {
            mapTimer -= dt;
            if (mapTimer <= 0f)
            {
                mapTimer = 0.16f;
                RenderMap();
            }
            zoneTimer -= dt;
            if (zoneTimer <= 0f)
            {
                zoneTimer = 0.6f;
                string z = World.PoiAt(player.transform.position);
                if (z != zoneName)
                {
                    zoneName = z;
                    ShowToast("进入 " + z);
                }
            }
        }
    }

    void TouchDown(int id, Vector2 p)
    {
        if (phase != Phase.Play) return;
        if (rPause.Contains(p)) { PauseGame(); return; }
        if (rMap.Contains(p)) { mapOpen = !mapOpen; mapTimer = 0f; return; }
        if (rFire.Contains(p)) { fireId = id; fireHeld = true; return; }
        if (rJump.Contains(p)) { jumpQueued = true; return; }
        if (rReload.Contains(p)) { if (player != null) player.Reload(); return; }
        if (rCrouch.Contains(p)) { crouchHeld = !crouchHeld; return; }

        bool inStick = (p - joyCenter).magnitude < 215f || (p.x < uiW * 0.40f && p.y > 470f);
        if (inStick)
        {
            if (joyId < 0) { joyId = id; joyOrigin = p; joyNow = p; }
            return;
        }
        if (lookId < 0) { lookId = id; lookPrev = p; }
    }

    void TouchMove(int id, Vector2 p)
    {
        if (id == joyId) { joyNow = p; return; }
        if (id == lookId)
        {
            if (phase != Phase.Play) { lookPrev = p; return; }
            Vector2 d = p - lookPrev;
            lookPrev = p;
            if (player != null) player.AddLook(d.x, invY ? -d.y : d.y);
        }
    }

    void TouchUp(int id)
    {
        if (id == joyId) { joyId = -1; }
        if (id == lookId) { lookId = -1; }
        if (id == fireId) { fireId = -1; fireHeld = false; }
    }

    void DesktopInput()
    {
        if (player == null) return;
        float h = 0f, v = 0f;
        if (Input.GetKey(KeyCode.A)) h -= 1f;
        if (Input.GetKey(KeyCode.D)) h += 1f;
        if (Input.GetKey(KeyCode.W)) v += 1f;
        if (Input.GetKey(KeyCode.S)) v -= 1f;

        if (joyId < 0)
        {
            player.moveInput = new Vector2(h, v);
            player.sprint = Input.GetKey(KeyCode.LeftShift);
            player.crouch = crouchHeld || Input.GetKey(KeyCode.LeftControl);
        }

        if (lookId < 0 && Input.GetMouseButton(1))
        {
            player.AddLook(Input.GetAxisRaw("Mouse X") * 6f, -(Input.GetAxisRaw("Mouse Y") * 6f));
        }
        if (Input.GetMouseButton(0) && fireId < 0 && !rFire.Contains(ScreenToUi(Input.mousePosition)))
        {
            player.TryFire();
        }
        if (Input.GetKeyDown(KeyCode.Space)) player.Jump();
        if (Input.GetKeyDown(KeyCode.R)) player.Reload();
    }

    void TapLobby(Vector2 p)
    {
        dbgTap = "最近点击 " + Mathf.RoundToInt(p.x) + ", " + Mathf.RoundToInt(p.y);
        if (rTab1.Contains(p)) { selectedId = World.All[0].id; return; }
        if (rTab2.Contains(p) && World.All.Count > 1) { selectedId = World.All[1].id; return; }
        if (rTab3.Contains(p)) { selectedId = World.All[0].id; return; }
        if (rVib.Contains(p)) { vibrateOn = !vibrateOn; return; }
        if (rStart.Contains(p) || rModeCard.Contains(p) || p.y > 600f) { StartGame(selectedId); return; }
    }

    void PauseGame()
    {
        if (phase != Phase.Play) return;
        phase = Phase.Pause;
        Time.timeScale = 0f;
        fireHeld = false;
        joyId = -1;
        lookId = -1;
    }

    void ResumeGame()
    {
        phase = Phase.Play;
        Time.timeScale = 1f;
    }

    void BackToLobby()
    {
        Time.timeScale = 1f;
        phase = Phase.Lobby;
        if (worldRoot != null) Destroy(worldRoot.gameObject);
        worldRoot = null;
        for (int i = 0; i < enemies.Count; i++) if (enemies[i] != null) Destroy(enemies[i].gameObject);
        enemies.Clear();
        if (player != null) { player.cam = null; player.enabled = false; Destroy(player.gameObject); }
        player = null;
        mapOpen = false;
        if (mapCam != null) { Destroy(mapCam.targetTexture); Destroy(mapCam.gameObject); mapCam = null; mapRT = null; }
    }

    void TapPause(Vector2 p)
    {
        if (rResume.Contains(p)) ResumeGame();
        else if (rRetry.Contains(p)) StartGame(mapId);
        else if (rLobby.Contains(p)) BackToLobby();
        else if (rInvY.Contains(p)) { invY = !invY; PlayerPrefs.SetInt("cove_invy", invY ? 1 : 0); PlayerPrefs.Save(); }
        else if (rInvStick.Contains(p)) { invStick = !invStick; PlayerPrefs.SetInt("cove_invstick", invStick ? 1 : 0); PlayerPrefs.Save(); }
        else if (rSens.Contains(p)) CycleSensitivity();
    }

    void TapDead(Vector2 p)
    {
        if (rRetry2.Contains(p)) StartGame(mapId);
        else if (rLobby2.Contains(p)) BackToLobby();
    }

    /* ---------------- 绘制 ---------------- */

    void EnsureStyles()
    {
        if (stylesReady) return;
        sTitle = new GUIStyle(GUI.skin.label);
        sTitle.fontSize = 64;
        sTitle.fontStyle = FontStyle.Bold;
        sTitle.alignment = TextAnchor.MiddleCenter;

        sSub = new GUIStyle(GUI.skin.label);
        sSub.fontSize = 20;
        sSub.alignment = TextAnchor.MiddleCenter;

        sBig = new GUIStyle(GUI.skin.label);
        sBig.fontSize = 30;
        sBig.fontStyle = FontStyle.Bold;
        sBig.alignment = TextAnchor.MiddleCenter;

        sMid = new GUIStyle(GUI.skin.label);
        sMid.fontSize = 22;
        sMid.alignment = TextAnchor.MiddleCenter;

        sSmall = new GUIStyle(GUI.skin.label);
        sSmall.fontSize = 16;
        sSmall.alignment = TextAnchor.MiddleCenter;

        sBtn = new GUIStyle(GUI.skin.label);
        sBtn.fontSize = 26;
        sBtn.fontStyle = FontStyle.Bold;
        sBtn.alignment = TextAnchor.MiddleCenter;

        sCenter = new GUIStyle(GUI.skin.label);
        sCenter.fontSize = 18;
        sCenter.alignment = TextAnchor.MiddleCenter;

        sLeft = new GUIStyle(GUI.skin.label);
        sLeft.fontSize = 18;
        sLeft.alignment = TextAnchor.MiddleLeft;

        stylesReady = true;
    }

    static void Fill(Rect r, Color c)
    {
        var old = GUI.color;
        GUI.color = c;
        GUI.DrawTexture(r, Kit.White);
        GUI.color = old;
    }

    static void Disc(Rect r, Color c)
    {
        var old = GUI.color;
        GUI.color = c;
        GUI.DrawTexture(r, Kit.CircleTex);
        GUI.color = old;
    }

    void OnGUI()
    {
        EnsureStyles();
        UpdateLayout();
        GUI.matrix = Matrix4x4.TRS(Vector3.zero, Quaternion.identity, new Vector3(uiScale, uiScale, 1f));

        if (phase == Phase.Loading) { DrawLoading(); return; }
        if (phase == Phase.Lobby) DrawLobby();
        else
        {
            DrawHud();
            if (mapOpen) DrawBigMap();
            if (phase == Phase.Pause) DrawPause();
            if (phase == Phase.Dead) DrawDead();
        }

        if (runtimeErr.Length > 0)
        {
            var es = new GUIStyle(sSmall);
            es.normal.textColor = new Color(1f, 0.45f, 0.4f);
            GUI.Label(new Rect(20f, 690f, uiW - 40f, 26f), "ERR " + runtimeErr, es);
        }
        MenuEvent();
    }

    // 菜单点击统一走 IMGUI 事件：坐标与绘制使用同一个 GUI.matrix，不会再错位
    void MenuEvent()
    {
        var e = Event.current;
        if (e == null) return;
        if (e.type != EventType.MouseUp) return;
        if (e.button != 0) return;
        Vector2 p = e.mousePosition;

        if (phase == Phase.Lobby) { TapLobby(p); e.Use(); }
        else if (phase == Phase.Pause) { TapPause(p); e.Use(); }
        else if (phase == Phase.Dead) { TapDead(p); e.Use(); }
        else if (phase == Phase.Play)
        {
            if (rPause.Contains(p)) { PauseGame(); e.Use(); }
            else if (rMap.Contains(p)) { mapOpen = !mapOpen; mapTimer = 0f; e.Use(); }
        }
    }

    static readonly string[] LoadTips =
    {
        "落地先抢枪，再找护甲，别空手跑进主城",
        "高点视野好，但也是活靶子，开完枪就换位置",
        "开车比跑图快，但引擎声会把附近的人叫来",
        "医疗包要先打满血再补护甲，别反过来",
        "圈外会持续掉血，提前 60 秒贴圈边走"
    };

    void DrawLoading()
    {
        Fill(new Rect(0, 0, uiW, 720f), new Color(0.03f, 0.05f, 0.04f, 1f));
        Fill(new Rect(0, 0, uiW, 300f), new Color(0.10f, 0.32f, 0.20f, 0.28f));

        var t = new GUIStyle(sTitle);
        t.normal.textColor = new Color(0.42f, 0.94f, 0.62f);
        GUI.Label(new Rect(0f, 150f, uiW, 80f), "COVEPVP", t);

        var st = new GUIStyle(sMid);
        st.normal.textColor = new Color(0.85f, 0.92f, 0.88f, 0.9f);
        string mapName = World.Get(mapId) != null ? World.Get(mapId).title : "战场";
        GUI.Label(new Rect(0f, 226f, uiW, 34f), mapName + " · 正在部署 8 公里战场", st);

        float bw = Mathf.Min(560f, uiW - 160f);
        float bx = uiW * 0.5f - bw * 0.5f, by = 360f;
        Fill(new Rect(bx - 2f, by - 2f, bw + 4f, 26f), new Color(0f, 0f, 0f, 0.55f));
        Fill(new Rect(bx, by, bw, 22f), new Color(1f, 1f, 1f, 0.10f));
        Fill(new Rect(bx, by, bw * Mathf.Clamp01(loadP), 22f), new Color(0.35f, 0.88f, 0.55f, 0.95f));

        var pt = new GUIStyle(sCenter);
        pt.normal.textColor = Color.white;
        GUI.Label(new Rect(bx, by - 34f, bw, 28f), loadText + "   " + Mathf.RoundToInt(loadP * 100f) + "%", pt);

        int tipIdx = Mathf.Abs(Mathf.FloorToInt(Time.realtimeSinceStartup * 0.25f)) % LoadTips.Length;
        var tp = new GUIStyle(sSmall);
        tp.normal.textColor = new Color(0.78f, 0.85f, 0.80f, 0.85f);
        GUI.Label(new Rect(0f, 430f, uiW, 26f), "小贴士：" + LoadTips[tipIdx], tp);

        if (loadErr.Length > 0)
        {
            var er = new GUIStyle(sMid);
            er.normal.textColor = new Color(1f, 0.55f, 0.5f);
            GUI.Label(new Rect(60f, 520f, uiW - 120f, 120f), loadErr, er);
        }
    }

    void DrawLobby()
    {
        // 背景：写实海岛黄昏图（无图时退回渐变）
        if (lobbyBg != null) GUI.DrawTexture(new Rect(0f, 0f, uiW, 720f), lobbyBg, ScaleMode.ScaleAndCrop, false);
        else Fill(new Rect(0f, 0f, uiW, 720f), new Color(0.05f, 0.08f, 0.07f, 1f));
        Fill(new Rect(0f, 0f, uiW, 720f), new Color(0.02f, 0.05f, 0.04f, 0.30f));

        // 顶部渐变 + 底部压暗
        Fill(new Rect(0f, 0f, uiW, 74f), new Color(0f, 0f, 0f, 0.55f));
        Fill(new Rect(0f, 596f, uiW, 124f), new Color(0f, 0f, 0f, 0.62f));

        // ---- 顶部：头像 / 昵称 / 等级 / 资源 ----
        Disc(new Rect(20f, 12f, 46f, 46f), new Color(0.35f, 0.86f, 0.60f, 0.95f));
        var av = new GUIStyle(sMid); av.normal.textColor = new Color(0.03f, 0.10f, 0.06f);
        GUI.Label(new Rect(20f, 12f, 46f, 46f), "C", av);

        var nm = new GUIStyle(sMid); nm.normal.textColor = Color.white; nm.alignment = TextAnchor.MiddleLeft;
        GUI.Label(new Rect(74f, 10f, 260f, 26f), "COVE_新兵", nm);
        var lv = new GUIStyle(sSmall); lv.normal.textColor = new Color(0.75f, 0.92f, 0.82f); lv.alignment = TextAnchor.MiddleLeft;
        GUI.Label(new Rect(74f, 32f, 260f, 22f), "Lv.1 · 战绩 " + kills + " 杀", lv);

        var res = new GUIStyle(sMid); res.normal.textColor = new Color(1f, 0.92f, 0.62f); res.alignment = TextAnchor.MiddleRight;
        GUI.Label(new Rect(uiW - 340f, 12f, 320f, 24f), "金币 3,000     UC 120", res);
        var res2 = new GUIStyle(sSmall); res2.normal.textColor = new Color(0.80f, 0.88f, 0.84f); res2.alignment = TextAnchor.MiddleRight;
        GUI.Label(new Rect(uiW - 340f, 36f, 320f, 22f), "本机存档 · 无需联网", res2);

        // ---- 左侧模式列表 ----
        DrawTab(rTab1, "经典模式", selectedId == World.All[0].id);
        if (World.All.Count > 1) DrawTab(rTab2, "沙漠模式", selectedId == World.All[1].id);
        DrawTab(rTab3, "训练场", false);

        // ---- 选中地图信息卡 ----
        var spec = World.Get(selectedId);
        Fill(rModeCard, new Color(0f, 0f, 0f, 0.42f));
        Fill(new Rect(rModeCard.x, rModeCard.y, 4f, rModeCard.height), new Color(0.35f, 0.90f, 0.60f, 1f));
        var mt = new GUIStyle(sMid); mt.normal.textColor = Color.white; mt.alignment = TextAnchor.UpperLeft;
        GUI.Label(new Rect(rModeCard.x + 16f, rModeCard.y + 8f, 270f, 30f), spec != null ? spec.title : "海岛", mt);
        var mp = new GUIStyle(sSmall); mp.normal.textColor = new Color(0.80f, 0.86f, 0.83f); mp.wordWrap = true;
        GUI.Label(new Rect(rModeCard.x + 16f, rModeCard.y + 40f, 270f, 56f), spec != null ? spec.tip : "", mp);

        // ---- 右侧提示 ----
        var h1 = new GUIStyle(sMid); h1.normal.textColor = new Color(0.90f, 0.96f, 0.92f); h1.alignment = TextAnchor.MiddleRight;
        GUI.Label(new Rect(uiW - 420f, 440f, 400f, 28f), "8×8 公里海岛 · 11 据点 · 可上楼可翻窗", h1);
        var h2 = new GUIStyle(sSmall); h2.normal.textColor = new Color(0.78f, 0.86f, 0.82f); h2.alignment = TextAnchor.MiddleRight;
        GUI.Label(new Rect(uiW - 420f, 470f, 400f, 24f), "左半屏拖动移动 · 右半屏拖动转向 · 右下开火", h2);

        // ---- 底部：队伍 + 开始按钮 + 震动 ----
        var sq = new GUIStyle(sSmall); sq.normal.textColor = new Color(0.86f, 0.92f, 0.88f); sq.alignment = TextAnchor.MiddleLeft;
        GUI.Label(new Rect(28f, 632f, 260f, 48f), "队伍 1/4  ·  单人四排", sq);

        Fill(new Rect(rStart.x - 3f, rStart.y - 3f, rStart.width + 6f, rStart.height + 6f), new Color(0f, 0f, 0f, 0.35f));
        Fill(rStart, new Color(0.94f, 0.72f, 0.20f, 1f));
        Fill(new Rect(rStart.x, rStart.y + rStart.height - 6f, rStart.width, 6f), new Color(0.72f, 0.50f, 0.10f, 1f));
        var bt = new GUIStyle(sBig);
        bt.normal.textColor = new Color(0.10f, 0.08f, 0.02f);
        bt.fontSize = sBig.fontSize + 6;
        GUI.Label(rStart, "开 始 游 戏", bt);

        Fill(rVib, new Color(1f, 1f, 1f, 0.12f));
        var vt = new GUIStyle(sSmall);
        vt.normal.textColor = vibrateOn ? new Color(0.55f, 0.95f, 0.70f) : new Color(0.70f, 0.72f, 0.70f);
        GUI.Label(rVib, vibrateOn ? "震动：开" : "震动：关", vt);

        if (dbgTap.Length > 0)
        {
            var dt2 = new GUIStyle(sSmall);
            dt2.normal.textColor = new Color(0.65f, 0.70f, 0.68f, 0.7f);
            dt2.alignment = TextAnchor.MiddleLeft;
            GUI.Label(new Rect(28f, 592f, 600f, 20f), dbgTap, dt2);
        }
    }

    void DrawTab(Rect r, string label, bool on)
    {
        Fill(r, on ? new Color(0.94f, 0.72f, 0.20f, 0.92f) : new Color(0f, 0f, 0f, 0.45f));
        if (on) Fill(new Rect(r.x, r.y, 4f, r.height), new Color(1f, 1f, 1f, 0.85f));
        var st = new GUIStyle(sMid);
        st.normal.textColor = on ? new Color(0.10f, 0.08f, 0.02f) : new Color(0.85f, 0.90f, 0.87f);
        GUI.Label(r, label, st);
    }

    void DrawCard(Rect r, string title, string tip, bool on)
    {
        Fill(r, on ? new Color(0.16f, 0.45f, 0.30f, 0.95f) : new Color(1f, 1f, 1f, 0.06f));
        if (on) Fill(new Rect(r.x, r.y, r.width, 4f), new Color(0.35f, 0.90f, 0.60f, 1f));

        var h = new GUIStyle(sBig);
        h.normal.textColor = on ? Color.white : new Color(0.8f, 0.84f, 0.81f);
        GUI.Label(new Rect(r.x, r.y + 26f, r.width, 40f), title, h);

        var p = new GUIStyle(sSmall);
        p.normal.textColor = new Color(0.78f, 0.83f, 0.80f);
        p.wordWrap = true;
        GUI.Label(new Rect(r.x + 18f, r.y + 78f, r.width - 36f, 100f), tip, p);
    }

    void DrawHud()
    {
        // 受伤泛红
        if (hurtT > 0.01f) Fill(new Rect(0, 0, uiW, 720f), new Color(0.8f, 0.1f, 0.1f, hurtT * 0.30f));

        if (player == null) return;

        // 血条
        float hpR = Mathf.Clamp01(player.hp / player.hpMax);
        float arR = Mathf.Clamp01(player.armor / player.armorMax);
        Fill(new Rect(36f, 36f, 300f, 20f), new Color(0f, 0f, 0f, 0.45f));
        Fill(new Rect(36f, 36f, 300f * hpR, 20f), Color.Lerp(new Color(0.9f, 0.25f, 0.2f), new Color(0.35f, 0.9f, 0.5f), hpR));
        Fill(new Rect(36f, 62f, 300f, 14f), new Color(0f, 0f, 0f, 0.40f));
        Fill(new Rect(36f, 62f, 300f * arR, 14f), new Color(0.35f, 0.65f, 0.95f));

        var lb = new GUIStyle(sLeft);
        lb.normal.textColor = Color.white;
        GUI.Label(new Rect(44f, 32f, 300f, 26f), "生命 " + Mathf.CeilToInt(player.hp) + "  护甲 " + Mathf.CeilToInt(player.armor), lb);

        // 计时
        int mm = Mathf.FloorToInt(timeLeft / 60f);
        int ss = Mathf.FloorToInt(timeLeft % 60f);
        var tm = new GUIStyle(sBig);
        tm.normal.textColor = timeLeft < 30f ? new Color(1f, 0.55f, 0.45f) : Color.white;
        GUI.Label(new Rect(uiW * 0.5f - 90f, 26f, 180f, 40f), string.Format("{0:00}:{1:00}", mm, ss), tm);

        // 击杀
        var kl = new GUIStyle(sMid);
        kl.normal.textColor = new Color(0.85f, 0.92f, 0.88f);
        GUI.Label(new Rect(uiW - 300f, 26f, 200f, 30f), "击杀 " + kills, kl);

        // 暂停
        Disc(rPause, new Color(0f, 0f, 0f, 0.35f));
        var pb = new GUIStyle(sCenter);
        pb.normal.textColor = Color.white;
        GUI.Label(rPause, "II", pb);

        // 当前区域
        var zs = new GUIStyle(sSmall);
        zs.normal.textColor = new Color(0.85f, 0.92f, 0.88f, 0.9f);
        GUI.Label(new Rect(uiW * 0.5f - 160f, 66f, 320f, 24f), zoneName, zs);

        // 小地图
        if (mapRT != null && !mapOpen)
        {
            Rect mr = new Rect(uiW - 208f, 88f, 180f, 180f);
            Fill(new Rect(mr.x - 3f, mr.y - 3f, mr.width + 6f, mr.height + 6f), new Color(0f, 0f, 0f, 0.35f));
            GUI.DrawTexture(mr, mapRT);
            float mx = mr.x + mr.width * 0.5f;
            float my = mr.y + mr.height * 0.5f;
            Disc(new Rect(mx - 7f, my - 7f, 14f, 14f), new Color(0.35f, 0.95f, 0.60f, 0.95f));
        }

        // 地图按钮
        DrawBtn(rMap, "图", new Color(0.2f, 0.35f, 0.55f, 0.55f));

        // 准星
        var cx = uiW * 0.5f;
        var cy = 360f;
        Fill(new Rect(cx - 1.5f, cy - 14f, 3f, 10f), Color.white);
        Fill(new Rect(cx - 1.5f, cy + 4f, 3f, 10f), Color.white);
        Fill(new Rect(cx - 14f, cy - 1.5f, 10f, 3f), Color.white);
        Fill(new Rect(cx + 4f, cy - 1.5f, 10f, 3f), Color.white);

        // 命中标记
        if (hitMarkerT > 0f)
        {
            var c = new Color(1f, 0.9f, 0.5f, Mathf.Clamp01(hitMarkerT / 0.14f));
            Fill(new Rect(cx - 16f, cy - 16f, 10f, 3f), c);
            Fill(new Rect(cx + 6f, cy - 16f, 10f, 3f), c);
            Fill(new Rect(cx - 16f, cy + 13f, 10f, 3f), c);
            Fill(new Rect(cx + 6f, cy + 13f, 10f, 3f), c);
        }

        // 摇杆
        Disc(rJoy, new Color(1f, 1f, 1f, 0.08f));
        Disc(new Rect(joyCenter.x - 55f, joyCenter.y - 55f, 110f, 110f), new Color(1f, 1f, 1f, 0.10f));
        Vector2 knob = joyCenter;
        if (joyId >= 0)
        {
            Vector2 d = Vector2.ClampMagnitude(joyNow - joyOrigin, 85f);
            knob = joyOrigin + d;
        }
        Disc(new Rect(knob.x - 34f, knob.y - 34f, 68f, 68f), new Color(0.45f, 0.95f, 0.68f, 0.75f));
        if (joyId < 0)
        {
            var jl = new GUIStyle(sSmall);
            jl.normal.textColor = new Color(1f, 1f, 1f, 0.55f);
            GUI.Label(new Rect(joyCenter.x - 60f, joyCenter.y - 12f, 120f, 24f), "移动", jl);
        }

        // 开火
        Disc(rFire, new Color(0.85f, 0.28f, 0.24f, fireHeld ? 0.85f : 0.55f));
        var fb = new GUIStyle(sBtn);
        fb.normal.textColor = Color.white;
        GUI.Label(rFire, "开火", fb);

        // 其它按钮
        DrawBtn(rJump, "跳跃", new Color(0.2f, 0.55f, 0.85f, 0.5f));
        DrawBtn(rReload, "换弹", new Color(0.5f, 0.5f, 0.55f, 0.5f));
        DrawBtn(rCrouch, crouchHeld ? "站起" : "下蹲", new Color(0.5f, 0.5f, 0.55f, crouchHeld ? 0.8f : 0.45f));

        // 弹药
        var am = new GUIStyle(sBig);
        am.normal.textColor = player.mag == 0 ? new Color(1f, 0.45f, 0.4f) : Color.white;
        GUI.Label(new Rect(uiW - 470f, 650f, 300f, 44f), player.mag + " / " + player.reserve, am);

        if (player.Reloading)
        {
            float rr = 1f - Mathf.Clamp01(player.ReloadLeft / 1.85f);
            Fill(new Rect(cx - 110f, 470f, 220f, 10f), new Color(0f, 0f, 0f, 0.5f));
            Fill(new Rect(cx - 110f, 470f, 220f * rr, 10f), new Color(0.45f, 0.9f, 0.7f, 1f));
        }

        if (toastT > 0f)
        {
            var ts = new GUIStyle(sMid);
            ts.normal.textColor = new Color(1f, 1f, 1f, Mathf.Clamp01(toastT));
            GUI.Label(new Rect(0, 610f, uiW, 30f), toast, ts);
        }
    }

    void DrawBigMap()
    {
        Fill(new Rect(0f, 0f, uiW, 720f), new Color(0.02f, 0.04f, 0.03f, 0.92f));
        if (mapRT == null) return;

        float size = 660f;
        Rect mr = new Rect((uiW - size) * 0.5f, 34f, size, size);
        Fill(new Rect(mr.x - 4f, mr.y - 4f, mr.width + 8f, mr.height + 8f), new Color(1f, 1f, 1f, 0.16f));
        GUI.DrawTexture(mr, mapRT);

        float ppm = size / (World.Half * 2f * 1.03f);
        float mx = mr.x + mr.width * 0.5f;
        float my = mr.y + mr.height * 0.5f;

        var lb = new GUIStyle(sSmall);
        lb.normal.textColor = new Color(1f, 1f, 1f, 0.92f);
        for (int i = 0; i < World.Pois.Count; i++)
        {
            var poi = World.Pois[i];
            float px = mx + poi.pos.x * ppm;
            float py = my - poi.pos.z * ppm;
            Fill(new Rect(px - 3f, py - 3f, 6f, 6f), new Color(1f, 0.85f, 0.35f, 0.95f));
            GUI.Label(new Rect(px - 60f, py + 4f, 120f, 20f), poi.name, lb);
        }

        if (player != null)
        {
            float px = mx + player.transform.position.x * ppm;
            float py = my - player.transform.position.z * ppm;
            Disc(new Rect(px - 8f, py - 8f, 16f, 16f), new Color(0.35f, 0.98f, 0.62f, 1f));
        }

        var h = new GUIStyle(sMid);
        h.normal.textColor = Color.white;
        GUI.Label(new Rect(0f, 700f, uiW, 20f), "点击右上角「图」关闭地图", h);
    }

    void DrawBtn(Rect r, string label, Color c)
    {
        Disc(r, c);
        var st = new GUIStyle(sMid);
        st.normal.textColor = Color.white;
        GUI.Label(r, label, st);
    }

    void DrawOverlay()
    {
        Fill(new Rect(0, 0, uiW, 720f), new Color(0.02f, 0.04f, 0.03f, 0.78f));
    }

    void DrawPause()
    {
        DrawOverlay();
        var h = new GUIStyle(sTitle);
        h.normal.textColor = Color.white;
        GUI.Label(new Rect(0, 260f, uiW, 70f), "已暂停", h);

        Fill(rResume, new Color(0.20f, 0.72f, 0.44f, 1f));
        var b = new GUIStyle(sBtn);
        b.normal.textColor = new Color(0.02f, 0.10f, 0.06f);
        GUI.Label(rResume, "继续游戏", b);

        Fill(rRetry, new Color(1f, 1f, 1f, 0.10f));
        var b2 = new GUIStyle(sBtn);
        b2.normal.textColor = Color.white;
        GUI.Label(rRetry, "重新开始", b2);

        Fill(rLobby, new Color(1f, 1f, 1f, 0.10f));
        GUI.Label(rLobby, "返回大厅", b2);

        var bs = new GUIStyle(sBtn); bs.fontSize = sBtn.fontSize - 6;
        Fill(rInvY, invY ? new Color(0.85f, 0.55f, 0.25f, 0.85f) : new Color(1f, 1f, 1f, 0.10f));
        bs.normal.textColor = Color.white;
        GUI.Label(rInvY, invY ? "视角反向：开" : "视角反向：关", bs);
        Fill(rInvStick, invStick ? new Color(0.85f, 0.55f, 0.25f, 0.85f) : new Color(1f, 1f, 1f, 0.10f));
        GUI.Label(rInvStick, invStick ? "摇杆反向：开" : "摇杆反向：关", bs);
        Fill(rSens, new Color(1f, 1f, 1f, 0.10f));
        GUI.Label(rSens, "灵敏度：" + sensLabel, bs);
    }

    void DrawDead()
    {
        DrawOverlay();
        var h = new GUIStyle(sTitle);
        h.normal.textColor = player != null && !player.alive ? new Color(1f, 0.45f, 0.4f) : Color.white;
        string t = (player != null && !player.alive) ? "已被击倒" : "时间到";
        GUI.Label(new Rect(0, 250f, uiW, 70f), t, h);

        var st = new GUIStyle(sMid);
        st.normal.textColor = new Color(0.85f, 0.9f, 0.87f);
        GUI.Label(new Rect(0, 336f, uiW, 30f), "本局击杀 " + kills + " · 命中 " + (player != null ? player.hits : 0) + " / " + (player != null ? player.shots : 0), st);

        Fill(rRetry2, new Color(0.20f, 0.72f, 0.44f, 1f));
        var b = new GUIStyle(sBtn);
        b.normal.textColor = new Color(0.02f, 0.10f, 0.06f);
        GUI.Label(rRetry2, "再来一局", b);

        Fill(rLobby2, new Color(1f, 1f, 1f, 0.10f));
        var b2 = new GUIStyle(sBtn);
        b2.normal.textColor = Color.white;
        GUI.Label(rLobby2, "返回大厅", b2);
    }
}
