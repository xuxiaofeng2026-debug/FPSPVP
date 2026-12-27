#if UNITY_EDITOR
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEngine;

/// <summary>GitHub Actions（game-ci）与编辑器菜单共用的出包入口：-executeMethod BuildAndroid.Build</summary>
public static class BuildAndroid
{
    public static void Build()
    {
        COVEPVPSetup.EnsureScene();
        COVEPVPSetup.ApplyAndroidSettings();

        // 出包前强制指定 64 位架构（Unity 6 安卓只支持 ARM64）
        try
        {
            PlayerSettings.Android.targetArchitectures = AndroidArchitecture.ARM64;
            Debug.Log("[COVEPVP] targetArchitectures = " + PlayerSettings.Android.targetArchitectures);
        }
        catch (System.Exception e)
        {
            Debug.LogWarning("[COVEPVP] 架构设置异常: " + e);
        }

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
