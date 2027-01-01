using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace BR.EditorTools
{
    /// <summary>工程一键配置 / 场景生成 / 打包（菜单 BR ...，也支持命令行 -executeMethod）</summary>
    public static class BREditorTools
    {
        const string ScenePath = "Assets/Scenes/Main.unity";

        [MenuItem("BR/① 一键配置工程（推荐先点这个）")]
        public static void SetupProject()
        {
            PlayerSettings.companyName = "BRStudio";
            PlayerSettings.productName = "绝地行动";
            PlayerSettings.bundleVersion = "1.0.0";
            PlayerSettings.SetApplicationIdentifier(BuildTargetGroup.Android, "com.brstudio.brmobile");
            PlayerSettings.SetApplicationIdentifier(BuildTargetGroup.Standalone, "com.brstudio.brmobile");
            PlayerSettings.defaultInterfaceOrientation = UIOrientation.LandscapeLeft;
            PlayerSettings.allowedAutorotateToLandscapeLeft = true;
            PlayerSettings.allowedAutorotateToLandscapeRight = true;
            PlayerSettings.allowedAutorotateToPortrait = false;
            PlayerSettings.allowedAutorotateToPortraitUpsideDown = false;
            PlayerSettings.colorSpace = ColorSpace.Gamma;
            PlayerSettings.Android.minSdkVersion = AndroidSdkVersions.AndroidApiLevel24;
            PlayerSettings.Android.targetSdkVersion = AndroidSdkVersions.AndroidApiLevelAuto;
            PlayerSettings.Android.forceSDCardPermission = false;
            PlayerSettings.Android.renderOutsideSafeArea = false;
            // 图形 API：优先 OpenGL ES 3（自定义 CG Shader 兼容性最好）
            PlayerSettings.SetUseDefaultGraphicsAPIs(BuildTarget.Android, false);
            PlayerSettings.SetGraphicsAPIs(BuildTarget.Android, new[] { UnityEngine.Rendering.GraphicsDeviceType.OpenGLES3 });
            // 代码裁剪关闭，避免运行时反射/资源加载被误裁
            PlayerSettings.SetManagedStrippingLevel(BuildTargetGroup.Android, ManagedStrippingLevel.Disabled);
            PlayerSettings.SetManagedStrippingLevel(BuildTargetGroup.Standalone, ManagedStrippingLevel.Disabled);

            ConfigureAndroidBackend(false);

            if (!File.Exists(ScenePath)) CreateScene();
            AssetDatabase.Refresh();
            EditorBuildSettings.scenes = new[] { new EditorBuildSettingsScene(ScenePath, true) };
            AssetDatabase.SaveAssets();
            Debug.Log("[BR] 工程配置完成：场景 = " + ScenePath);
        }

        /// <summary>Android 脚本后端：默认 IL2CPP + ARMv7/ARM64（需要 NDK）；mono32=true 则退回 Mono + ARMv7</summary>
        static void ConfigureAndroidBackend(bool mono32)
        {
            if (mono32)
            {
                PlayerSettings.SetScriptingBackend(BuildTargetGroup.Android, ScriptingImplementation.Mono2x);
                PlayerSettings.Android.targetArchitectures = AndroidArchitecture.ARMv7;
            }
            else
            {
                PlayerSettings.SetScriptingBackend(BuildTargetGroup.Android, ScriptingImplementation.IL2CPP);
                PlayerSettings.Android.targetArchitectures = AndroidArchitecture.ARMv7 | AndroidArchitecture.ARM64;
            }
        }

        [MenuItem("BR/② 生成主场景")]
        public static void CreateScene()
        {
            if (!Directory.Exists("Assets/Scenes")) Directory.CreateDirectory("Assets/Scenes");
            AssetDatabase.Refresh();
            Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            GameObject go = new GameObject("BRGame");
            go.AddComponent<BRBootstrap>();
            EditorSceneManager.SaveScene(scene, ScenePath);
            AssetDatabase.Refresh();
            Debug.Log("[BR] 已生成场景 " + ScenePath);
        }

        [MenuItem("BR/③ 构建 Android APK（IL2CPP 64位，推荐）")]
        public static void BuildAndroid()
        {
            SetupProject();
            ConfigureAndroidBackend(false);
            BuildAndroidInternal("Builds/BRMobile.apk");
        }

        [MenuItem("BR/③b 构建 Android APK（Mono 32位，缺少 NDK 时用）")]
        public static void BuildAndroidMono()
        {
            SetupProject();
            ConfigureAndroidBackend(true);
            BuildAndroidInternal("Builds/BRMobile_Mono32.apk");
        }

        static void BuildAndroidInternal(string path)
        {
            if (!EditorUserBuildSettings.SwitchActiveBuildTarget(BuildTargetGroup.Android, BuildTarget.Android))
            {
                Debug.LogError("[BR] 无法切换到 Android 平台：请先在 Unity Hub 为 2022.3 安装 Android Build Support（含 SDK/NDK/OpenJDK）");
                return;
            }
            if (!Directory.Exists("Builds")) Directory.CreateDirectory("Builds");
            BuildPlayerOptions opt = new BuildPlayerOptions
            {
                scenes = new[] { ScenePath },
                locationPathName = path,
                target = BuildTarget.Android,
                options = BuildOptions.None
            };
            var report = BuildPipeline.BuildPlayer(opt);
            Debug.Log("[BR] Android 构建结果: " + report.summary.result + " 大小: " + (report.summary.totalSize / 1024 / 1024) + " MB -> " + path);
        }


        /// <summary>CI 入口：配置 + 生成场景 + IL2CPP(ARMv7/ARM64) 打包到 build/Android/BRMobile.apk，失败即退出码 1</summary>
        public static void BuildCI()
        {
            SetupProject();
            ConfigureAndroidBackend(false);
            if (!Directory.Exists("build/Android")) Directory.CreateDirectory("build/Android");
            if (!EditorUserBuildSettings.SwitchActiveBuildTarget(BuildTargetGroup.Android, BuildTarget.Android))
            {
                Debug.LogError("[BR] 无法切换到 Android 平台");
                EditorApplication.Exit(1);
                return;
            }
            BuildPlayerOptions opt = new BuildPlayerOptions
            {
                scenes = new[] { ScenePath },
                locationPathName = "build/Android/BRMobile.apk",
                target = BuildTarget.Android,
                options = BuildOptions.None
            };
            var report = BuildPipeline.BuildPlayer(opt);
            Debug.Log("[BR] CI 构建结果: " + report.summary.result + " 大小: " + (report.summary.totalSize / 1024 / 1024) + " MB");
            if (report.summary.result != UnityEditor.Build.Reporting.BuildResult.Succeeded) EditorApplication.Exit(1);
        }

        [MenuItem("BR/④ 构建 Windows 预览版")]
        public static void BuildWindows()
        {
            SetupProject();
            if (!EditorUserBuildSettings.SwitchActiveBuildTarget(BuildTargetGroup.Standalone, BuildTarget.StandaloneWindows64))
            {
                Debug.LogError("[BR] 无法切换到 Windows 平台：请先安装 Windows Build Support 模块");
                return;
            }
            if (!Directory.Exists("Builds/Windows")) Directory.CreateDirectory("Builds/Windows");
            string path = "Builds/Windows/BRMobile.exe";
            BuildPlayerOptions opt = new BuildPlayerOptions
            {
                scenes = new[] { ScenePath },
                locationPathName = path,
                target = BuildTarget.StandaloneWindows64,
                options = BuildOptions.None
            };
            var report = BuildPipeline.BuildPlayer(opt);
            Debug.Log("[BR] Windows 构建结果: " + report.summary.result + " -> " + path);
        }

        [MenuItem("BR/打开主场景")]
        public static void OpenScene()
        {
            if (File.Exists(ScenePath)) EditorSceneManager.OpenScene(ScenePath);
            else CreateScene();
        }
    }
}
