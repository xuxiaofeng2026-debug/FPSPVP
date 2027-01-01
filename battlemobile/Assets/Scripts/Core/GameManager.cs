using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace BR
{
    public enum MatchState { Lobby, Plane, Playing, Ended }

    /// <summary>
    /// 对局总控：环境搭建、地图生成、开局、运输机 / 缩圈 / AI 驱动、
    /// 击杀与存活统计、胜负结算、重开。
    /// </summary>
    public class GameManager : MonoBehaviour
    {
        public static GameManager Instance;

        public MatchState state = MatchState.Lobby;
        public readonly List<Damageable> Characters = new List<Damageable>();

        public PlayerController Player;
        public CameraRig CamRig;
        public Camera MainCam;
        public WorldGenerator World;
        public SafeZone zone;
        public DropPlane plane;
        public BotManager bots;
        public Transform matchRoot;
        public HudController hud;

        public int kills;
        public float matchTime;
        public bool playerWon;
        public int placement;
        public System.Random rng;
        public int seed;

        public event Action<string, string, string> OnKillFeed;
        public event Action<int> OnAliveChanged;
        public event Action<MatchState> OnStateChanged;

        public int AliveCount
        {
            get
            {
                int n = bots != null ? bots.AliveTotal : 0;
                if (Player != null && Player.IsAlive) n++;
                return n;
            }
        }

        public int AliveCountDisplay { get { return Mathf.Max(1, AliveCount); } }

        void Awake()
        {
            Instance = this;
            DontDestroyOnLoad(gameObject);
            Application.targetFrameRate = 60;
            QualitySettings.vSyncCount = 0;
            Physics.autoSyncTransforms = true;

            seed = 20260101;
            rng = new System.Random(seed);

            Util.GetOrAdd<PlayerInput>(gameObject);
            Util.GetOrAdd<AudioManager>(gameObject);
            SetupCamera();
            SetupLighting();
        }

        void Start()
        {
            BuildMatch();
            SetState(MatchState.Lobby);
            if (hud != null) hud.ShowStartPanel();
        }

        // ---------------- 环境 ----------------
        void SetupCamera()
        {
            // 关闭场景里已有的相机 / 监听器，避免重复
            foreach (var c in FindObjectsOfType<Camera>())
                c.gameObject.SetActive(false);
            foreach (var l in FindObjectsOfType<AudioListener>())
                l.enabled = false;

            var camGo = new GameObject("MainCamera");
            camGo.tag = "MainCamera";
            camGo.transform.SetParent(transform, false);
            MainCam = camGo.AddComponent<Camera>();
            MainCam.nearClipPlane = 0.12f;
            MainCam.farClipPlane = 1200f;
            MainCam.fieldOfView = GameConfig.FovDefault;
            MainCam.backgroundColor = new Color(0.62f, 0.72f, 0.82f);
            MainCam.clearFlags = CameraClearFlags.SolidColor;
            camGo.AddComponent<AudioListener>();

            var skyShader = Shader.Find("Skybox/Procedural");
            if (skyShader != null)
            {
                var sky = new Material(skyShader);
                if (sky.HasProperty("_SunSize")) sky.SetFloat("_SunSize", 0.04f);
                if (sky.HasProperty("_AtmosphereThickness")) sky.SetFloat("_AtmosphereThickness", 0.85f);
                if (sky.HasProperty("_Exposure")) sky.SetFloat("_Exposure", 1.15f);
                RenderSettings.skybox = sky;
                MainCam.clearFlags = CameraClearFlags.Skybox;
            }

            CamRig = camGo.AddComponent<CameraRig>();
            CamRig.cam = MainCam;
        }

        void SetupLighting()
        {
            var lightGo = new GameObject("SunLight");
            lightGo.transform.SetParent(transform, false);
            lightGo.transform.rotation = Quaternion.Euler(52f, -35f, 0f);
            var light = lightGo.AddComponent<Light>();
            light.type = LightType.Directional;
            light.color = new Color(1f, 0.96f, 0.88f);
            light.intensity = 1.25f;
            light.shadows = LightShadows.Soft;
            light.shadowStrength = 0.75f;

            RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Flat;
            RenderSettings.ambientLight = new Color(0.52f, 0.57f, 0.62f);
            RenderSettings.fog = true;
            RenderSettings.fogMode = FogMode.Linear;
            RenderSettings.fogColor = new Color(0.68f, 0.76f, 0.84f);
            RenderSettings.fogStartDistance = 150f;
            RenderSettings.fogEndDistance = 620f;
        }

        // ---------------- 构建对局 ----------------
        void BuildMatch()
        {
            Characters.Clear();

            matchRoot = new GameObject("Match").transform;
            matchRoot.SetParent(transform, false);

            MapLayout.Build(seed);

            var worldGo = new GameObject("WorldGenerator");
            worldGo.transform.SetParent(matchRoot, false);
            World = worldGo.AddComponent<WorldGenerator>();
            World.Generate(seed);

            var zoneGo = new GameObject("SafeZone");
            zoneGo.transform.SetParent(matchRoot, false);
            zone = zoneGo.AddComponent<SafeZone>();
            zone.Init();

            var playerGo = new GameObject("Player");
            playerGo.transform.SetParent(matchRoot, false);
            playerGo.transform.position = new Vector3(0f, MapLayout.Height(0f, 0f) + 2f, 0f);
            Player = playerGo.AddComponent<PlayerController>();
            Player.camRig = CamRig;
            Player.Init();
            CamRig.target = Player.transform;
            CamRig.SnapBehind(0f);

            var botsGo = new GameObject("Bots");
            botsGo.transform.SetParent(matchRoot, false);
            bots = botsGo.AddComponent<BotManager>();

            var planeGo = new GameObject("DropPlane");
            planeGo.transform.SetParent(matchRoot, false);
            plane = planeGo.AddComponent<DropPlane>();

            var hudGo = new GameObject("HUD");
            hudGo.transform.SetParent(matchRoot, false);
            hud = hudGo.AddComponent<HudController>();
            hud.Build();

            Characters.Add(Player.dmg);
        }

        // ---------------- 开局 ----------------
        public void StartMatch()
        {
            if (state != MatchState.Lobby) return;

            seed = 20260101 + UnityEngine.Random.Range(0, 9999);
            rng = new System.Random(seed);
            kills = 0;
            matchTime = 0f;
            playerWon = false;
            placement = 0;
            Player.kills = 0;
            Player.dmg.ResetAll();
            Player.inv.ResetAll();
            Player.state = PlayerState.Plane;

            // 战利品
            var lootRoot = World.lootRoot;
            for (int i = 0; i < World.lootPoints.Count; i++)
            {
                Vector3 p = World.lootPoints[i];
                if (p.y < GameConfig.WaterLevel + 0.5f) p.y = MapLayout.Height(p.x, p.z);
                LootSpawner.SpawnAt(p, rng, lootRoot, 1f);
            }

            // 运输机航线
            float ang = (float)rng.NextDouble() * Mathf.PI * 2f;
            Vector3 dir = new Vector3(Mathf.Cos(ang), 0f, Mathf.Sin(ang));
            Vector3 side = Vector3.Cross(Vector3.up, dir);
            Vector3 offset = side * (((float)rng.NextDouble() * 2f - 1f) * 180f);
            Vector3 start = -dir * (GameConfig.HalfMap + 220f) + offset + Vector3.up * GameConfig.PlaneAltitude;
            Vector3 end = dir * (GameConfig.HalfMap + 220f) + offset + Vector3.up * GameConfig.PlaneAltitude;
            plane.Init(start, end);

            // AI
            bots.Init(GameConfig.TotalPlayers, GameConfig.ActiveBots, rng, matchRoot.Find("Bots"), zone);

            Characters.Clear();
            Characters.Add(Player.dmg);
            for (int i = 0; i < bots.active.Count; i++)
                Characters.Add(bots.active[i].dmg);

            SetState(MatchState.Plane);
            if (hud != null) hud.ShowHud(true);
        }

        // ---------------- 帧更新 ----------------
        void Update()
        {
            if (state == MatchState.Lobby || state == MatchState.Ended)
            {
                // 结算界面下仍允许飞机继续飞离
                if (plane != null && !plane.Finished && state == MatchState.Ended) plane.Tick(Time.deltaTime);
                return;
            }

            float dt = Time.deltaTime;
            matchTime += dt;

            if (plane != null && !plane.Finished) plane.Tick(dt);

            if (state == MatchState.Plane)
            {
                if (plane != null && (plane.Finished || plane.RemainingDistance <= GameConfig.AutoEjectDist))
                {
                    plane.Ejected = true;
                    Player.BeginFreefall(plane.Forward);
                }
            }

            if (state == MatchState.Plane && Player.state != PlayerState.Plane)
                SetState(MatchState.Playing);

            if (state == MatchState.Playing)
            {
                zone.Tick(dt);
                bots.Tick(dt);
                AudioManager.SetWind(Player.state == PlayerState.Freefall);
            }

            CheckEnd();
        }

        void CheckEnd()
        {
            if (state != MatchState.Playing) return;

            if (Player.IsAlive && AliveCount <= 1)
            {
                playerWon = true;
                placement = 1;
                EndMatch();
            }
        }

        void EndMatch()
        {
            if (state == MatchState.Ended) return;
            SetState(MatchState.Ended);
            AudioManager.SetWind(false);
            if (hud != null) hud.ShowResult(playerWon, placement, kills, matchTime);
        }

        void SetState(MatchState s)
        {
            if (state == s) return;
            state = s;
            OnStateChanged?.Invoke(s);
        }

        // ---------------- 击杀统计 ----------------
        public void ReportDeath(Damageable victim, Damageable killer, string weapon)
        {
            if (victim == null) return;
            Characters.Remove(victim);

            string killerName = killer != null ? killer.displayName : (weapon ?? "环境");
            OnKillFeed?.Invoke(killerName, victim.displayName, weapon ?? "");

            if (killer != null && killer.isPlayer && victim != killer)
            {
                kills++;
                if (Player != null) Player.kills = kills;
            }

            var bot = victim.GetComponent<BotAgent>();
            if (bot != null && bots != null) bots.NotifyBotDied(bot);

            if (victim.isPlayer)
            {
                placement = AliveCountDisplay;
                EndMatch();
            }
            else if (Player != null && Player.IsAlive && AliveCount <= 1 && state == MatchState.Playing)
            {
                playerWon = true;
                placement = 1;
                EndMatch();
            }
        }

        public void ReportVirtualKill(string killer, string victim, string weapon)
        {
            OnKillFeed?.Invoke(killer, victim, weapon);
        }

        public void OnPlayerDied(Damageable killer)
        {
            placement = AliveCountDisplay;
            EndMatch();
        }

        public void OnPlayerLanded()
        {
            if (hud != null) hud.Toast("已着陆，寻找武器！");
        }

        // ---------------- 重开 ----------------
        public void Restart()
        {
            StartCoroutine(RestartRoutine());
        }

        IEnumerator RestartRoutine()
        {
            SetState(MatchState.Lobby);
            AudioManager.SetWind(false);
            if (PlayerInput.Instance != null) PlayerInput.Instance.ClearHeld();
            if (matchRoot != null) Destroy(matchRoot.gameObject);
            yield return null;
            BuildMatch();
            if (hud != null) hud.ShowHud(true);
            StartMatch();
        }
    }
}
