using UnityEngine;

/// <summary>整局游戏的自动装配入口：光照、地图、玩家、毒圈、HUD，全部运行时生成，场景可以是空的。</summary>
[DefaultExecutionOrder(-500)]
public class GameBootstrap : MonoBehaviour
{
    public ErangelGenerator World;
    public PlayerFPS Player;
    public BattleRoyaleManager BR;
    public HudUI Hud;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void AutoBoot()
    {
        if (FindObjectOfType<GameBootstrap>() != null) return;
        var go = new GameObject("COVEPVP_Game");
        go.AddComponent<GameBootstrap>();
    }

    void Awake()
    {
        Application.targetFrameRate = 60;
        Screen.sleepTimeout = SleepTimeout.NeverSleep;
        if (Application.isMobilePlatform)
        {
            Screen.orientation = ScreenOrientation.LandscapeLeft;
            Screen.autorotateToLandscapeLeft = true;
            Screen.autorotateToLandscapeRight = true;
            Screen.autorotateToPortrait = false;
            Screen.autorotateToPortraitUpsideDown = false;
        }

        SetupRendering();
        SetupLighting();

        World = gameObject.AddComponent<ErangelGenerator>();
        World.Generate();

        var playerGO = new GameObject("Player");
        Player = playerGO.AddComponent<PlayerFPS>();
        Player.Init(World);

        if (Player.Cam != null)
        {
            Player.Cam.clearFlags = CameraClearFlags.SolidColor;
            Player.Cam.backgroundColor = new Color(0.70f, 0.77f, 0.83f);
        }

        var brGO = new GameObject("BattleRoyale");
        BR = brGO.AddComponent<BattleRoyaleManager>();
        BR.Init(World, Player);

        Hud = gameObject.AddComponent<HudUI>();
        Hud.Init(Player, BR);

        var culler = gameObject.AddComponent<ChunkCuller>();
        culler.Init(World.ChunksRoot, Player.transform);
    }

    void SetupRendering()
    {
        QualitySettings.shadowDistance = 180f;
        QualitySettings.shadows = ShadowQuality.HardOnly;
        QualitySettings.shadowCascades = 2;
        QualitySettings.antiAliasing = 0;
        QualitySettings.pixelLightCount = 1;

        RenderSettings.fog = true;
        RenderSettings.fogMode = FogMode.Linear;
        RenderSettings.fogStartDistance = 650f;
        RenderSettings.fogEndDistance = 5200f;
        RenderSettings.fogColor = new Color(0.70f, 0.77f, 0.83f);

        RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Trilight;
        RenderSettings.ambientSkyColor = new Color(0.55f, 0.60f, 0.66f);
        RenderSettings.ambientEquatorColor = new Color(0.40f, 0.42f, 0.40f);
        RenderSettings.ambientGroundColor = new Color(0.20f, 0.20f, 0.18f);

        RenderSettings.skybox = null;
    }

    void SetupLighting()
    {
        var sun = new GameObject("Sun");
        var light = sun.AddComponent<Light>();
        light.type = LightType.Directional;
        light.intensity = 1.05f;
        light.color = new Color(1f, 0.96f, 0.90f);
        light.shadows = LightShadows.Soft;
        light.shadowStrength = 0.7f;
        sun.transform.rotation = Quaternion.Euler(52f, -35f, 0f);
    }
}
