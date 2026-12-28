#if UNITY_EDITOR
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEngine;

/// <summary>
/// 资源包（AssetBundle）构建：把 Assets/AssetPacks 下的高清素材打成 covpvp_pack，
/// 与 APK 分离发布，App 首次启动按需下载。资源缺失时只跳过、不影响 APK 出包。
/// </summary>
public static class PackBuilder
{
    public const string SourceDir = "Assets/AssetPacks";
    public const string BundleName = "covpvp_pack";
    public const string OutDir = "build/Android/pack";

    public static void BuildPack()
    {
        try
        {
            if (!Directory.Exists(SourceDir))
            {
                Debug.Log("[COVEPVP] 没有 " + SourceDir + "，跳过资源包构建");
                return;
            }

            var names = new List<string>();
            foreach (var f in Directory.GetFiles(SourceDir, "*.*", SearchOption.AllDirectories))
            {
                string p = f.Replace("\\", "/");
                if (p.EndsWith(".meta")) continue;
                string ext = Path.GetExtension(p).ToLowerInvariant();
                if (ext == ".jpg" || ext == ".png" || ext == ".fbx" || ext == ".wav" || ext == ".mp3" ||
                    ext == ".mat" || ext == ".prefab" || ext == ".asset" || ext == ".obj")
                    names.Add(p);
            }

            if (names.Count == 0)
            {
                Debug.Log("[COVEPVP] AssetPacks 里没有可用素材，跳过资源包构建");
                return;
            }

            Directory.CreateDirectory(OutDir);
            AssetDatabase.Refresh();

            var build = new AssetBundleBuild
            {
                assetBundleName = BundleName,
                assetNames = names.ToArray()
            };

            var manifest = BuildPipeline.BuildAssetBundles(
                OutDir,
                new[] { build },
                BuildAssetBundleOptions.ChunkBasedCompression | BuildAssetBundleOptions.StripUnusedAssets,
                BuildTarget.Android);

            string path = Path.Combine(OutDir, BundleName);
            if (manifest != null && File.Exists(path))
            {
                var fi = new FileInfo(path);
                Debug.Log("[COVEPVP] 资源包构建完成：" + names.Count + " 个素材，" + (fi.Length / 1024 / 1024) + "MB");
                File.WriteAllText(Path.Combine(OutDir, "pack_info.txt"),
                    "assets=" + names.Count + "\nbytes=" + fi.Length + "\nbundle=" + BundleName + "\n");
            }
            else
            {
                Debug.LogWarning("[COVEPVP] 资源包构建未产出文件");
            }
        }
        catch (System.Exception e)
        {
            Debug.LogWarning("[COVEPVP] 资源包构建异常（不影响 APK）: " + e);
        }
    }
}

/// <summary>AssetPacks 内素材的导入规则：2K 上限、*_n 自动识别为法线贴图。</summary>
public class PackImportSettings : AssetPostprocessor
{
    void OnPreprocessTexture()
    {
        if (!assetPath.Replace("\\", "/").StartsWith(PackBuilder.SourceDir + "/")) return;
        var ti = assetImporter as TextureImporter;
        if (ti == null) return;

        ti.maxTextureSize = 2048;
        ti.mipmapEnabled = true;
        ti.wrapMode = TextureWrapMode.Repeat;
        ti.anisoLevel = 4;

        string lower = assetPath.ToLowerInvariant();
        if (lower.Contains("_n.") || lower.Contains("_normal"))
        {
            ti.textureType = TextureImporterType.NormalMap;
            ti.sRGBTexture = false;
        }
        else
        {
            ti.textureType = TextureImporterType.Default;
            ti.sRGBTexture = true;
        }
    }
}
#endif
