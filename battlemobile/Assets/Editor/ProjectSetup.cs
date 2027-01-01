using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace BR.EditorTools
{
    /// <summary>
    /// 一键工程脚本：
    /// 1) 配置项目（Android 横屏 / IL2CPP / 包名 / 画质 / 内置 Shader 兜底 / 模型导入设置）
    /// 2) 生成主场景并写入 Build Settings
    /// 3) 打包 Android APK
    /// 也可命令行调用：-executeMethod BR.EditorTools.ProjectSetup.BuildFromCommandLine
    /// </summary>
    public static class ProjectSetup
    {
        const string ScenePath = "Assets/Scenes/Main.unity";
        const string ApkPath = "Builds/BattleRoyaleMobile.apk";

        [MenuItem("BR/1. 配置项目（先执行一次）")]
        public static void ConfigureProject()
        {
            // ---------- 基础信息 ----------
            PlayerSettings.companyName = "BRDemo";
            PlayerSettings.productName = "BattleRoyaleMobile";
            PlayerSettings.bundleVersion = "1.0.0";
            PlayerSettings.Android.bundleVersionCode = 1;
            PlayerSettings.SetApplicationIdentifier(BuildTargetGroup.Android, "com.brdemo.battleroyale");
            PlayerSettings.SetApplicationIdentifier(BuildTargetGroup.Standalone, "com.brdemo.battleroyale");

            // ---------- 横屏 ----------
            PlayerSettings.defaultInterfaceOrientation = UIOrientation.LandscapeLeft;
            PlayerSettings.allowedAutorotateToLandscapeLeft = true;
            PlayerSettings.allowedAutorotateToLandscapeRight = true;
            PlayerSettings.allowedAutorotateToPortrait = false;
            PlayerSettings.allowedAutorotateToPortraitUpsideDown = false;

            // ---------- Android ----------
            PlayerSettings.Android.minSdkVersion = AndroidSdkVersions.AndroidApiLevel24;
            PlayerSettings.Android.targetSdkVersion = AndroidSdkVersions.AndroidApiLevelAuto;
            PlayerSettings.Android.targetArchitectures = AndroidArchitecture.ARM64;   // 只要 64 位：IL2CPP 编译更快、体积更小，现代安卓机均可安装
            PlayerSettings.SetScriptingBackend(BuildTargetGroup.Android, ScriptingImplementation.IL2CPP);
            PlayerSettings.Android.forceSDCardPermission = false;
            PlayerSettings.Android.forceInternetPermission = false;
            PlayerSettings.Android.blitType = AndroidBlitType.Auto;
            PlayerSettings.Android.renderOutsideSafeArea = true;

            // ---------- 渲染 / 画质（移动端）----------
            PlayerSettings.colorSpace = ColorSpace.Gamma;
            PlayerSettings.gpuSkinning = true;
            PlayerSettings.MTRendering = true;
            PlayerSettings.SetGraphicsAPIs(BuildTarget.Android, new[]
            {
                UnityEngine.Rendering.GraphicsDeviceType.OpenGLES3,
                UnityEngine.Rendering.GraphicsDeviceType.Vulkan
            });

            QualitySettings.vSyncCount = 0;
            QualitySettings.shadowDistance = 70f;
            QualitySettings.shadows = ShadowQuality.HardOnly;
            QualitySettings.pixelLightCount = 2;
            QualitySettings.anisotropicFiltering = AnisotropicFiltering.Disable;
            QualitySettings.antiAliasing = 0;
            QualitySettings.softParticles = false;
            QualitySettings.realtimeReflectionProbes = false;
            QualitySettings.skinWeights = SkinWeights.TwoBones;

            // ---------- 把运行时 Shader.Find 用到的内置 Shader 加入 Always Included ----------
            AddAlwaysIncludedShaders(new[]
            {
                "Standard", "Unlit/Color", "Sprites/Default", "UI/Default",
                "Skybox/Procedural", "Legacy Shaders/Diffuse",
                "Legacy Shaders/Particles/Alpha Blended"
            });

            ConfigureModelImports();
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            Debug.Log("[BR] 项目配置完成：Android 横屏 / IL2CPP / ARMv7+ARM64 / 内置 Shader 已加入兜底。");
        }

        static void AddAlwaysIncludedShaders(string[] names)
        {
            var gs = AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/GraphicsSettings.asset");
            if (gs == null || gs.Length == 0)
            {
                Debug.LogWarning("[BR] 未找到 GraphicsSettings.asset，跳过 Shader 兜底设置。");
                return;
            }
            var so = new SerializedObject(gs[0]);
            var prop = so.FindProperty("m_AlwaysIncludedShaders");
            if (prop == null) return;

            foreach (var name in names)
            {
                var shader = Shader.Find(name);
                if (shader == null) continue;
                bool exists = false;
                for (int i = 0; i < prop.arraySize; i++)
                {
                    if (prop.GetArrayElementAtIndex(i).objectReferenceValue == shader)
                    {
                        exists = true;
                        break;
                    }
                }
                if (exists) continue;
                prop.InsertArrayElementAtIndex(prop.arraySize);
                prop.GetArrayElementAtIndex(prop.arraySize - 1).objectReferenceValue = shader;
            }
            so.ApplyModifiedProperties();
        }

        static void ConfigureModelImports()
        {
            string root = "Assets/Resources/Art/Imported";
            if (!Directory.Exists(root))
            {
                Debug.LogWarning("[BR] 未找到 " + root + "，先执行 tools/fetch_assets.py 下载 CC0 模型。");
                return;
            }

            int count = 0;
            foreach (var file in Directory.GetFiles(root, "*.fbx", SearchOption.AllDirectories))
            {
                string path = file.Replace('\\', '/');
                var imp = AssetImporter.GetAtPath(path) as ModelImporter;
                if (imp == null) continue;
                bool dirty = false;

                if (!imp.isReadable) { imp.isReadable = true; dirty = true; }
                if (imp.meshCompression != ModelImporterMeshCompression.High)
                {
                    imp.meshCompression = ModelImporterMeshCompression.High;
                    dirty = true;
                }
                if (imp.importCameras) { imp.importCameras = false; dirty = true; }
                if (imp.importLights) { imp.importLights = false; dirty = true; }
                if (imp.importAnimation) { imp.importAnimation = false; dirty = true; }
                if (imp.animationType != ModelImporterAnimationType.None)
                {
                    imp.animationType = ModelImporterAnimationType.None;
                    dirty = true;
                }
                if (imp.materialImportMode != ModelImporterMaterialImportMode.ImportStandard)
                {
                    imp.materialImportMode = ModelImporterMaterialImportMode.ImportStandard;
                    dirty = true;
                }
                if (dirty) imp.SaveAndReimport();
                count++;
            }
            Debug.Log("[BR] 已检查 " + count + " 个 FBX 模型导入设置（开启 Read/Write 以支持运行时静态合批）。");
        }

        [MenuItem("BR/2. 生成主场景")]
        public static void CreateMainScene()
        {
            if (!Directory.Exists("Assets/Scenes")) Directory.CreateDirectory("Assets/Scenes");

            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            // 场景本身保持空白：GameBootstrap 会在运行时自动创建全部对象
            var marker = new GameObject("BR_Bootstrap_Marker");
            marker.transform.position = Vector3.zero;

            EditorSceneManager.SaveScene(scene, ScenePath);

            var list = new List<EditorBuildSettingsScene>
            {
                new EditorBuildSettingsScene(ScenePath, true)
            };
            EditorBuildSettings.scenes = list.ToArray();
            Debug.Log("[BR] 主场景已生成并加入 Build Settings: " + ScenePath);
        }

        [MenuItem("BR/3. 打包 Android APK")]
        public static void BuildAndroid()
        {
            BuildAndroidInternal();
        }

        static bool BuildAndroidInternal()
        {
            ConfigureProject();
            if (!File.Exists(ScenePath)) CreateMainScene();

            if (!File.Exists(ScenePath))
            {
                Debug.LogError("[BR] 场景生成失败，无法打包。");
                return false;
            }

            EditorUserBuildSettings.androidBuildSystem = AndroidBuildSystem.Gradle;
            EditorUserBuildSettings.buildAppBundle = false;
            EditorUserBuildSettings.SwitchActiveBuildTarget(BuildTargetGroup.Android, BuildTarget.Android);

            Directory.CreateDirectory("Builds");
            var opts = new BuildPlayerOptions
            {
                scenes = new[] { ScenePath },
                locationPathName = ApkPath,
                target = BuildTarget.Android,
                options = BuildOptions.None
            };

            var report = BuildPipeline.BuildPlayer(opts);
            var summary = report.summary;
            if (summary.result == BuildResult.Succeeded)
            {
                Debug.Log("[BR] APK 打包成功: " + ApkPath + "  大小: " + (summary.totalSize / (1024 * 1024)) + " MB");
                if (!Application.isBatchMode) EditorUtility.RevealInFinder(ApkPath);
                return true;
            }

            Debug.LogError("[BR] APK 打包失败: " + summary.result + "  错误数: " + summary.totalErrors);
            return false;
        }

        [MenuItem("BR/4. 打开素材抓取说明")]
        public static void ShowFetchHint()
        {
            EditorUtility.DisplayDialog("CC0 素材抓取",
                "在工程根目录执行：\n\npython3 tools/fetch_assets.py\n\n" +
                "脚本会从 Poly Haven（CC0 公有领域）下载枪械 / 军需箱 / 油桶 / 汽车 / 路灯等 16 个模型与贴图到\n" +
                "Assets/Resources/Art/Imported/，并生成 CREDITS.md。\n\n" +
                "已下载过的文件不会重复下载；不执行也能运行，缺失模型会自动使用程序化基元兜底。",
                "知道了");
        }

        /// <summary>命令行打包入口（CI / 无界面）：Unity -batchmode -quit -executeMethod BR.EditorTools.ProjectSetup.BuildFromCommandLine</summary>
        public static void BuildFromCommandLine()
        {
            bool ok = false;
            try
            {
                ConfigureProject();
                CreateMainScene();
                ok = BuildAndroidInternal();
            }
            catch (System.Exception e)
            {
                Debug.LogError("[BR] 命令行打包异常: " + e);
            }

            if (!ok)
            {
                // 让 CI 明确失败，而不是 batchmode 退出码 0
                EditorApplication.Exit(1);
            }
        }
    }
}
