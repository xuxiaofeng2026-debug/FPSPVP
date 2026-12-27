#if UNITY_EDITOR
using System.Collections.Generic;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.SceneManagement;
using UnityEngine;

/// <summary>工程自动配置：建主场景、加 Build Settings、写安卓包名/横屏/架构。批处理和编辑器都可用。</summary>
[InitializeOnLoad]
public static class COVEPVPSetup
{
    public const string ScenePath = "Assets/Scenes/Main.unity";
    public const string PackageName = "com.xiyu.covepvp";

    static COVEPVPSetup()
    {
        EditorApplication.delayCall += AutoConfigure;
    }

    static void AutoConfigure()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode) return;
        if (Application.isBatchMode) return; // 批处理由 BuildAndroid.Build 显式调用
        try
        {
            EnsureScene();
            ApplyAndroidSettings();
        }
        catch (System.Exception e)
        {
            Debug.LogWarning("[COVEPVP] 自动配置提醒：" + e.Message);
        }
    }

    public static void EnsureScene()
    {
        if (!System.IO.File.Exists(ScenePath))
        {
            System.IO.Directory.CreateDirectory("Assets/Scenes");
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            EditorSceneManager.SaveScene(scene, ScenePath);
            AssetDatabase.Refresh();
            EditorSceneManager.OpenScene(ScenePath);
            Debug.Log("[COVEPVP] 已创建主场景 " + ScenePath);
        }

        var list = new List<EditorBuildSettingsScene>(EditorBuildSettings.scenes);
        if (!list.Exists(s => s.path == ScenePath))
        {
            list.Insert(0, new EditorBuildSettingsScene(ScenePath, true));
            EditorBuildSettings.scenes = list.ToArray();
        }
    }

    public static void ApplyAndroidSettings()
    {
        PlayerSettings.companyName = "Xiyu";
        PlayerSettings.productName = "COVEPVP";
        PlayerSettings.defaultInterfaceOrientation = UIOrientation.LandscapeLeft;

        try { PlayerSettings.SetApplicationIdentifier(NamedBuildTarget.Android, PackageName); }
        catch (System.Exception e) { Debug.LogWarning("[COVEPVP] 包名设置：" + e.Message); }

        try { PlayerSettings.Android.minSdkVersion = AndroidSdkVersions.AndroidApiLevel24; }
        catch (System.Exception e) { Debug.LogWarning("[COVEPVP] minSdk：" + e.Message); }

        try { PlayerSettings.Android.targetSdkVersion = (AndroidSdkVersions)34; }
        catch (System.Exception e) { Debug.LogWarning("[COVEPVP] targetSdk：" + e.Message); }

        // 64 位：IL2CPP + ARM64（Unity 2022 里 Mono 不支持 ARM64）
        try { PlayerSettings.SetScriptingBackend(NamedBuildTarget.Android, ScriptingImplementation.IL2CPP); }
        catch (System.Exception e) { Debug.LogWarning("[COVEPVP] 脚本后端：" + e.Message); }

        try { PlayerSettings.Android.targetArchitectures = AndroidArchitecture.ARM64; }
        catch (System.Exception e) { Debug.LogWarning("[COVEPVP] 目标架构：" + e.Message); }

        try { PlayerSettings.SetManagedStrippingLevel(NamedBuildTarget.Android, ManagedStrippingLevel.Low); }
        catch (System.Exception e) { Debug.LogWarning("[COVEPVP] 代码裁剪：" + e.Message); }

        try { PlayerSettings.SetIl2CppCompilerConfiguration(NamedBuildTarget.Android, Il2CppCompilerConfiguration.Release); }
        catch (System.Exception e) { Debug.LogWarning("[COVEPVP] IL2CPP 配置：" + e.Message); }

        try { PlayerSettings.colorSpace = ColorSpace.Gamma; } catch { }
        try { PlayerSettings.stripEngineCode = false; } catch { }
        try { PlayerSettings.graphicsJobs = false; } catch { }

        EnsureShaders();
    }

    /// <summary>
    /// 把运行时用到的着色器塞进 Graphics 的 Always Included Shaders。
    /// 不加这一步，打包后 Shader.Find("Standard") 会返回 null，游戏就是一片黑。
    /// </summary>
    public static void EnsureShaders()
    {
        string[] want =
        {
            "Standard", "Unlit/Texture", "Unlit/Transparent", "Sprites/Default",
            "UI/Default", "Legacy Shaders/Diffuse", "Mobile/Diffuse"
        };
        try
        {
            var objs = AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/GraphicsSettings.asset");
            if (objs == null || objs.Length == 0)
            {
                Debug.LogWarning("[COVEPVP] 读不到 GraphicsSettings.asset");
                return;
            }
            var so = new SerializedObject(objs[0]);
            var arr = so.FindProperty("m_AlwaysIncludedShaders");
            if (arr == null)
            {
                Debug.LogWarning("[COVEPVP] 找不到 m_AlwaysIncludedShaders");
                return;
            }
            for (int w = 0; w < want.Length; w++)
            {
                Shader sh = Shader.Find(want[w]);
                if (sh == null) continue;
                bool has = false;
                for (int i = 0; i < arr.arraySize; i++)
                {
                    if (arr.GetArrayElementAtIndex(i).objectReferenceValue == sh) { has = true; break; }
                }
                if (has) continue;
                arr.InsertArrayElementAtIndex(arr.arraySize);
                arr.GetArrayElementAtIndex(arr.arraySize - 1).objectReferenceValue = sh;
                Debug.Log("[COVEPVP] 已内置着色器 " + want[w]);
            }
            so.ApplyModifiedProperties();
            AssetDatabase.SaveAssets();
        }
        catch (System.Exception e)
        {
            Debug.LogWarning("[COVEPVP] 内置着色器设置失败：" + e.Message);
        }
    }

    [MenuItem("COVEPVP/打开主场景")]
    static void OpenMainScene()
    {
        EnsureScene();
        EditorSceneManager.OpenScene(ScenePath);
    }

    [MenuItem("COVEPVP/打包 Android APK")]
    static void BuildApk()
    {
        BuildAndroid.Build();
    }
}
#endif
