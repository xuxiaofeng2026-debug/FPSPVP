using System;
using System.Collections;
using UnityEngine;

/// <summary>
/// 整局游戏的自动装配入口：诊断层 → 光照 → 地图（分帧生成，带进度）→ 玩家 → 毒圈 → HUD。
/// 每一步都有兜底，任何一步失败都不会再出现「进去黑屏什么都没有」。
/// </summary>
[DefaultExecutionOrder(-500)]
public class GameBootstrap : MonoBehaviour
{
    public ErangelGenerator World;
    public PlayerFPS Player;
    public BattleRoyaleManager BR;
    public HudUI Hud;

    public static string BuildTag = "v2.3-realprops";

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void AutoBoot()
    {
        if (FindObjectOfType<GameBootstrap>() != null) return;
        var go = new GameObject("COVEPVP_Game");
        go.AddComponent<GameBootstrap>();
    }

    void Awake()
    {
        try
        {
            Application.targetFrameRate = 60;
            Screen.sleepTimeout = SleepTimeout.NeverSleep;
            Screen.orientation = ScreenOrientation.LandscapeLeft;
            Screen.autorotateToLandscapeLeft = true;
            Screen.autorotateToLandscapeRight = true;
            Screen.autorotateToPortrait = false;
            Screen.autorotateToPortraitUpsideDown = false;
        }
        catch (Exception e) { Debug.LogWarning("[COVEPVP] 屏幕设置: " + e.Message); }

        BootDiag.Create();
        BootDiag.Step("初始化渲染", 0.01f);

        StartCoroutine(BootRoutine());
    }

    IEnumerator BootRoutine()
    {
        yield return null;

        // 1. 渲染与光照
        try { SetupRendering(); }
        catch (Exception e) { BootDiag.Error("渲染设置", e); }

        try { SetupLighting(); }
        catch (Exception e) { BootDiag.Error("光照", e); }

        // 1.5 高清资源包（APK 之外的素材）：命中缓存直接加载，否则下载；失败静默回退内置贴图
        IEnumerator pack = null;
        try { pack = AssetPack.Ensure(); }
        catch (Exception e) { Debug.LogWarning("[COVEPVP] 资源包初始化: " + e.Message); }

        if (pack != null)
        {
            while (true)
            {
                bool moved;
                try { moved = pack.MoveNext(); }
                catch (Exception e) { Debug.LogWarning("[COVEPVP] 资源包: " + e.Message); break; }

                try { BootDiag.Step(AssetPack.Status, 0.02f + AssetPack.Progress * 0.04f); } catch { }
                if (!moved) break;

                object cur = null;
                try { cur = pack.Current; } catch { }
                yield return cur;
            }
            try { BootDiag.Step(AssetPack.Ready ? "资源包已就绪" : "使用内置贴图", 0.07f); } catch { }
        }

        // 2. 世界（分帧生成，失败则退化为平地，保证还能玩）
        World = GetComponent<ErangelGenerator>();
        if (World == null) World = gameObject.AddComponent<ErangelGenerator>();

        IEnumerator gen = null;
        try { gen = World.GenerateCo((p, label) => BootDiag.Step(label, 0.05f + p * 0.80f)); }
        catch (Exception e) { BootDiag.Error("世界生成（准备）", e); }

        if (gen != null)
        {
            while (true)
            {
                object cur;
                try
                {
                    if (!gen.MoveNext()) break;
                    cur = gen.Current;
                }
                catch (Exception e)
                {
                    BootDiag.Error("世界生成", e);
                    break;
                }
                yield return cur;
            }
        }

        if (World.Terrain == null)
        {
            try { BuildFallbackGround(); }
            catch (Exception e) { BootDiag.Error("兜底地面", e); }
        }

        BootDiag.Step("放置玩家", 0.88f);
        yield return null;

        // 2.5 真实道具（资源包里的 CC0 扫描模型：军用木箱/路障/油桶/岩石）
        try
        {
            var props = gameObject.AddComponent<PropsLayer>();
            props.Scatter(World);
        }
        catch (Exception e) { BootDiag.Error("真实道具", e); }

        // 3. 玩家
        try
        {
            var playerGO = new GameObject("Player");
            Player = playerGO.AddComponent<PlayerFPS>();
            Player.Init(World);
            if (Player.Cam != null)
            {
                Player.Cam.clearFlags = CameraClearFlags.SolidColor;
                Player.Cam.backgroundColor = new Color(0.70f, 0.77f, 0.83f);
            }
        }
        catch (Exception e) { BootDiag.Error("玩家初始化", e); }

        BootDiag.Step("部署毒圈与 AI", 0.93f);
        yield return null;

        // 4. 毒圈 / AI
        if (Player != null)
        {
            try
            {
                var brGO = new GameObject("BattleRoyale");
                BR = brGO.AddComponent<BattleRoyaleManager>();
                BR.Init(World, Player);
            }
            catch (Exception e) { BootDiag.Error("毒圈/AI", e); }
        }

        BootDiag.Step("构建 HUD", 0.97f);
        yield return null;

        // 5. HUD（没有它也能动，只是没有界面）
        if (Player != null && BR != null)
        {
            try
            {
                Hud = gameObject.AddComponent<HudUI>();
                Hud.Init(Player, BR);
            }
            catch (Exception e) { BootDiag.Error("HUD", e); }
        }

        if (World.ChunksRoot != null && Player != null)
        {
            try
            {
                var culler = gameObject.AddComponent<ChunkCuller>();
                culler.Init(World.ChunksRoot, Player.transform);
            }
            catch (Exception e) { BootDiag.Error("区块调度", e); }
        }

        BootDiag.Step("准备完成", 1f);
        BootDiag.Finish(string.IsNullOrEmpty(BootDiag.LastError) ? 1.4f : 8f);
        Debug.Log("[COVEPVP] 启动完成 " + BuildTag + (string.IsNullOrEmpty(BootDiag.LastError) ? "" : " 有异常：" + BootDiag.LastError));
    }

    void BuildFallbackGround()
    {
        var plane = GameObject.CreatePrimitive(PrimitiveType.Plane);
        plane.name = "FallbackGround";
        plane.transform.position = new Vector3(ErangelGenerator.MapSize * 0.5f, 0f, ErangelGenerator.MapSize * 0.5f);
        plane.transform.localScale = new Vector3(400f, 1f, 400f);
        var mr = plane.GetComponent<MeshRenderer>();
        var mat = MeshUtils.Mat(new Color(0.34f, 0.40f, 0.22f));
        if (mat != null && mr != null) mr.sharedMaterial = mat;
    }

    void SetupRendering()
    {
        QualitySettings.shadowDistance = 160f;
        QualitySettings.shadows = ShadowQuality.HardOnly;
        QualitySettings.shadowCascades = 1;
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
