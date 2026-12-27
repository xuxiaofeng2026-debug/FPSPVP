#if UNITY_EDITOR
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEngine;

/// <summary>GitHub Actions（game-ci）与编辑器菜单共用的出包入口：-executeMethod BuildAndroid.Build</summary>
public static class BuildAndroid
{
    public static void Build()
    {
        COVEPVPSetup.EnsureScene();
        COVEPVPSetup.EnsureShaders();
        COVEPVPSetup.ApplyAndroidSettings();

        // 64 位包：IL2CPP + ARM64
        try
        {
            PlayerSettings.SetScriptingBackend(NamedBuildTarget.Android, ScriptingImplementation.IL2CPP);
            PlayerSettings.Android.targetArchitectures = AndroidArchitecture.ARM64;
            Debug.Log("[COVEPVP] backend=" + PlayerSettings.GetScriptingBackend(NamedBuildTarget.Android) +
                      " arch=" + PlayerSettings.Android.targetArchitectures);
        }
        catch (System.Exception e)
        {
            Debug.LogWarning("[COVEPVP] 架构设置异常: " + e);
        }

        // 资源分包：先把高清素材打成 covpvp_pack，与 APK 分离发布（失败不影响出包）
        try { PackBuilder.BuildPack(); }
        catch (System.Exception e) { Debug.LogWarning("[COVEPVP] 资源包步骤异常: " + e); }

        EditorUserBuildSettings.buildAppBundle = false;

        System.IO.Directory.CreateDirectory("build/Android");

        var options = new BuildPlayerOptions
        {
            scenes = new[] { COVEPVPSetup.ScenePath },
            locationPathName = "build/Android/COVEPVP.apk",
            target = BuildTarget.Android,
            options = BuildOptions.None
        };

        BuildReport report = BuildPipeline.BuildPlayer(options);
        Debug.Log("[COVEPVP] 构建结果：" + report.summary.result +
                  " 大小：" + (report.summary.totalSize / 1024 / 1024) + "MB");

        if (report.summary.result != BuildResult.Succeeded)
            EditorApplication.Exit(1);
    }
}
#endif
