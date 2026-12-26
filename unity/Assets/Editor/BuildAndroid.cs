using System.IO;
using UnityEditor;
using UnityEditor.Android;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;

// 构建入口：Unity 2022.3 Android APK
public static class BuildAndroid
{
    const string ScenePath = "Assets/Scenes/Main.unity";
    const string OutPath = "build/Android/COVEPVP.apk";

    public static void Build()
    {
        try
        {
            PrepareProject();
            MakeScene();
            EnsureShaderAssets();
            ApplyPlayerSettings();
            SetAppIcon();
            AddAlwaysIncludedShader("Standard");
            AddAlwaysIncludedShader("Sprites/Default");
            AddAlwaysIncludedShader("Unlit/Color");
            AddAlwaysIncludedShader("Legacy Shaders/Diffuse");

            Directory.CreateDirectory("build/Android");

            var opts = new BuildPlayerOptions
            {
                scenes = new[] { ScenePath },
                locationPathName = OutPath,
                target = BuildTarget.Android,
                targetGroup = BuildTargetGroup.Android,
                options = BuildOptions.None
            };

            var report = BuildPipeline.BuildPlayer(opts);
            var sum = report.summary;
            Debug.Log("[BUILD] result=" + sum.result + " size=" + sum.totalSize + " errors=" + sum.totalErrors);
            if (sum.result != BuildResult.Succeeded)
            {
                Debug.LogError("[BUILD] 构建失败");
                EditorApplication.Exit(1);
                return;
            }
            Debug.Log("[BUILD] 成功: " + Path.GetFullPath(OutPath));
            EditorApplication.Exit(0);
        }
        catch (System.Exception e)
        {
            Debug.LogError("[BUILD] 异常: " + e);
            EditorApplication.Exit(1);
        }
    }

    static void PrepareProject()
    {
        if (!EditorUserBuildSettings.SwitchActiveBuildTarget(BuildTargetGroup.Android, BuildTarget.Android))
        {
            Debug.LogWarning("[BUILD] 切换 Android 平台返回 false，继续尝试构建");
        }
        if (!Directory.Exists("Assets/Scenes")) Directory.CreateDirectory("Assets/Scenes");
        AssetDatabase.Refresh();
    }

    static void MakeScene()
    {
        var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
        var go = new GameObject("Game");
        go.AddComponent<GameBoot>();
        EditorSceneManager.SaveScene(scene, ScenePath);
        AssetDatabase.Refresh();
        Debug.Log("[BUILD] 场景已生成 " + ScenePath);
    }

    static void ApplyPlayerSettings()
    {
        PlayerSettings.companyName = "COVEPVP";
        PlayerSettings.productName = "COVEPVP";
        PlayerSettings.SetApplicationIdentifier(BuildTargetGroup.Android, "xin.glmegf.covepvp");
        PlayerSettings.bundleVersion = "3.4.0";
        PlayerSettings.Android.bundleVersionCode = 34000;

        PlayerSettings.defaultInterfaceOrientation = UIOrientation.LandscapeLeft;
        PlayerSettings.allowedAutorotateToPortrait = false;
        PlayerSettings.allowedAutorotateToPortraitUpsideDown = false;
        PlayerSettings.allowedAutorotateToLandscapeLeft = true;
        PlayerSettings.allowedAutorotateToLandscapeRight = true;

        PlayerSettings.Android.minSdkVersion = AndroidSdkVersions.AndroidApiLevel23;
        PlayerSettings.Android.targetSdkVersion = AndroidSdkVersions.AndroidApiLevelAuto;
        PlayerSettings.Android.targetArchitectures = AndroidArchitecture.ARMv7 | AndroidArchitecture.ARM64;
        PlayerSettings.SetScriptingBackend(BuildTargetGroup.Android, ScriptingImplementation.Mono2x);
        PlayerSettings.Android.useAPKExpansionFiles = false;
        PlayerSettings.Android.useCustomKeystore = false;
        PlayerSettings.colorSpace = ColorSpace.Linear;
        PlayerSettings.stripEngineCode = false;

        PlayerSettings.SetUseDefaultGraphicsAPIs(BuildTarget.Android, false);
        PlayerSettings.SetGraphicsAPIs(BuildTarget.Android, new[] { GraphicsDeviceType.OpenGLES3 });

        EditorUserBuildSettings.buildAppBundle = false;
        EditorUserBuildSettings.androidBuildSubtarget = MobileTextureSubtarget.Generic;
    }


    // 生成 Resources 里的材质模板，保证自定义着色器被打进包
    static void EnsureShaderAssets()
    {
        if (!Directory.Exists("Assets/Resources")) Directory.CreateDirectory("Assets/Resources");
        string[,] list = new string[,] {
            { "Assets/Resources/WorldUV.mat", "COVE/WorldUV" },
            { "Assets/Resources/Terrain4.mat", "COVE/Terrain4" },
            { "Assets/Resources/Water.mat", "COVE/Water" }
        };
        for (int i = 0; i < list.GetLength(0); i++)
        {
            var sh = Shader.Find(list[i, 1]);
            if (sh == null)
            {
                Debug.LogWarning("[BUILD] 找不到着色器 " + list[i, 1]);
                continue;
            }
            var m = AssetDatabase.LoadAssetAtPath<Material>(list[i, 0]);
            if (m == null)
            {
                m = new Material(sh);
                m.name = Path.GetFileNameWithoutExtension(list[i, 0]);
                AssetDatabase.CreateAsset(m, list[i, 0]);
            }
            else if (m.shader != sh)
            {
                m.shader = sh;
                EditorUtility.SetDirty(m);
            }
            AddAlwaysIncludedShader(list[i, 1]);
        }
        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();
    }

    // 设置游戏图标
    static void SetAppIcon()
    {
        try
        {
            var tex = AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/Art/app_icon.png");
            if (tex == null)
            {
                Debug.LogWarning("[BUILD] 找不到图标 Assets/Art/app_icon.png");
                return;
            }
            PlayerSettings.SetIcons(NamedBuildTarget.Android, new Texture2D[] { tex }, IconKind.Application);
            PlayerSettings.SetIcons(NamedBuildTarget.Android, new Texture2D[] { tex }, IconKind.Round);
            Debug.Log("[BUILD] 已设置游戏图标");
        }
        catch (System.Exception e)
        {
            Debug.LogWarning("[BUILD] 设置图标失败: " + e.Message);
        }
    }

    static void AddAlwaysIncludedShader(string shaderName)
    {
        try
        {
            var shader = Shader.Find(shaderName);
            if (shader == null) return;
            var assets = AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/GraphicsSettings.asset");
            if (assets == null || assets.Length == 0) return;
            var so = new SerializedObject(assets[0]);
            var arr = so.FindProperty("m_AlwaysIncludedShaders");
            if (arr == null) return;
            for (int i = 0; i < arr.arraySize; i++)
            {
                if (arr.GetArrayElementAtIndex(i).objectReferenceValue == shader) return;
            }
            arr.InsertArrayElementAtIndex(arr.arraySize);
            arr.GetArrayElementAtIndex(arr.arraySize - 1).objectReferenceValue = shader;
            so.ApplyModifiedProperties();
            AssetDatabase.SaveAssets();
        }
        catch (System.Exception e)
        {
            Debug.LogWarning("[BUILD] 加入常驻着色器失败 " + shaderName + " : " + e.Message);
        }
    }
}

// 给最终 manifest 补振动权限
public class VibrateManifestFix : IPostGenerateGradleAndroidProject
{
    public int callbackOrder { get { return 1; } }

    public void OnPostGenerateGradleAndroidProject(string path)
    {
        try
        {
            string manifest = Path.Combine(path, "src/main/AndroidManifest.xml");
            if (!File.Exists(manifest)) return;
            string text = File.ReadAllText(manifest);
            if (text.Contains("android.permission.VIBRATE")) return;
            string tag = "<uses-permission android:name=\"android.permission.VIBRATE\" />";
            int idx = text.IndexOf("<application");
            if (idx > 0)
            {
                text = text.Substring(0, idx) + "    " + tag + "\n" + text.Substring(idx);
                File.WriteAllText(manifest, text);
                Debug.Log("[BUILD] 已补 VIBRATE 权限");
            }
        }
        catch (System.Exception e)
        {
            Debug.LogWarning("[BUILD] 补振动权限失败: " + e.Message);
        }
    }
}
