using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using UnityEngine;
using UnityEngine.Networking;

/// <summary>
/// 资源分包（APK 只带代码与核心场景，高清贴图/模型/音效走外部资源包）：
/// 首次启动把 covpvp_pack.unity3d 下到 persistentDataPath，之后按版本号复用；
/// 下载失败/超时一律静默回退到程序化贴图，保证任何网络条件下都能进游戏。
/// </summary>
public static class AssetPack
{
    /// <summary>资源包版本：内容有变动时 +1，旧缓存会被丢弃重下。</summary>
    public const int PackVersion = 5;
    public const string BundleName = "covpvp_pack.unity3d";

    /// <summary>资源包地址（按顺序尝试，第一个成功即停）。</summary>
    static readonly string[] Urls =
    {
        "https://github.com/xuxiaofeng2026-debug/FPSPVP/releases/download/unity6-latest/covpvp_pack.unity3d"
    };

    public static bool Ready { get; private set; }
    public static bool Downloaded { get; private set; }
    public static string Status = "检查资源包";
    public static float Progress;
    public static string PackSource = "-";

    static AssetBundle bundle;
    static Dictionary<string, string> names;

    static string SavePath { get { return Path.Combine(Application.persistentDataPath, BundleName); } }
    static string VerPath { get { return Path.Combine(Application.persistentDataPath, "pack.version"); } }

    static bool CacheValid()
    {
        try
        {
            if (!File.Exists(SavePath)) return false;
            if (!File.Exists(VerPath)) return false;
            return File.ReadAllText(VerPath).Trim() == PackVersion.ToString();
        }
        catch { return false; }
    }

    /// <summary>确保资源包可用：本地缓存命中直接加载，缺失则下载。</summary>
    public static IEnumerator Ensure(float timeout = 150f)
    {
        if (Ready) yield break;

        if (CacheValid())
        {
            Status = "加载本地资源包";
            Progress = 0.6f;
            LoadBundle();
            Progress = 1f;
            yield break;
        }

        string dir = Path.GetDirectoryName(SavePath);
        try { if (!Directory.Exists(dir)) Directory.CreateDirectory(dir); } catch { }

        foreach (var url in Urls)
        {
            if (string.IsNullOrEmpty(url)) continue;
            string tmp = SavePath + ".part";
            try { if (File.Exists(tmp)) File.Delete(tmp); } catch { }

            float deadline = Time.realtimeSinceStartup + timeout;
            Status = "下载高清资源包";
            Progress = 0f;

            UnityWebRequest req = null;
            try { req = UnityWebRequest.Get(url); req.timeout = (int)timeout; req.downloadHandler = new DownloadHandlerFile(tmp); req.SendWebRequest(); }
            catch (Exception e) { Debug.LogWarning("[COVEPVP] 资源包请求失败: " + e.Message); }

            if (req != null)
            {
                while (!req.isDone)
                {
                    Progress = Mathf.Clamp01(req.downloadProgress);
                    Status = "下载高清资源包 " + Mathf.RoundToInt(req.downloadProgress * 100f) + "%";
                    if (Time.realtimeSinceStartup > deadline) { try { req.Abort(); } catch { } break; }
                    yield return null;
                }

                bool ok = false;
                try { ok = string.IsNullOrEmpty(req.error) && File.Exists(tmp) && new FileInfo(tmp).Length > 512 * 1024; }
                catch { ok = false; }

                if (!ok) Debug.LogWarning("[COVEPVP] 资源包下载失败: " + url + " / " + (req.error ?? "大小异常"));
                try { req.Dispose(); } catch { }

                if (ok)
                {
                    try
                    {
                        if (File.Exists(SavePath)) File.Delete(SavePath);
                        File.Move(tmp, SavePath);
                        File.WriteAllText(VerPath, PackVersion.ToString());
                        Downloaded = true;
                        PackSource = url;
                    }
                    catch (Exception e) { Debug.LogWarning("[COVEPVP] 保存资源包失败: " + e.Message); }
                }
                else
                {
                    try { if (File.Exists(tmp)) File.Delete(tmp); } catch { }
                }
            }

            if (File.Exists(SavePath) && new FileInfo(SavePath).Length > 512 * 1024) break;
        }

        Status = "加载资源包";
        Progress = 0.9f;
        LoadBundle();
        Progress = 1f;

        if (!Ready)
        {
            Status = "资源包不可用，使用内置贴图";
            Progress = 1f;
        }
    }

    static void LoadBundle()
    {
        try
        {
            if (!File.Exists(SavePath)) return;
            bundle = AssetBundle.LoadFromFile(SavePath);
            if (bundle == null) { Debug.LogWarning("[COVEPVP] 资源包加载返回空"); return; }
            names = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
            foreach (var n in bundle.GetAllAssetNames())
            {
                string file = Path.GetFileName(n);
                if (!names.ContainsKey(file)) names[file] = n;
            }
            Ready = true;
            Debug.Log("[COVEPVP] 资源包就绪，资产数=" + names.Count);
        }
        catch (Exception e)
        {
            Debug.LogWarning("[COVEPVP] 资源包加载异常: " + e.Message);
            Ready = false;
        }
    }

    public static T Load<T>(string fileName) where T : UnityEngine.Object
    {
        if (!Ready || bundle == null || names == null) return null;
        string path;
        if (!names.TryGetValue(fileName, out path)) return null;
        try { return bundle.LoadAsset<T>(path); } catch { return null; }
    }

    /// <summary>取高清底色贴图（文件名不带扩展名，如 grass）。</summary>
    public static Texture2D Tex(string key)
    {
        if (string.IsNullOrEmpty(key)) return null;
        Texture2D t = Load<Texture2D>(key + ".jpg");
        if (t == null) t = Load<Texture2D>(key + ".png");
        return t;
    }

    /// <summary>取法线贴图（命名约定：<key>_n.jpg）。</summary>
    public static Texture2D Normal(string key)
    {
        if (string.IsNullOrEmpty(key)) return null;
        Texture2D t = Load<Texture2D>(key + "_n.jpg");
        if (t == null) t = Load<Texture2D>(key + "_n.png");
        return t;
    }

    /// <summary>取资源包里的真实模型（Poly Haven CC0 扫描道具，导入后为 <name>_1k.fbx）。</summary>
    public static GameObject Model(string name)
    {
        if (!Ready || string.IsNullOrEmpty(name)) return null;
        GameObject go = Load<GameObject>(name + "_1k.fbx");
        if (go != null) return go;
        return Load<GameObject>(name + ".fbx");
    }

    public static void Unload()
    {
        try { if (bundle != null) bundle.Unload(false); } catch { }
        bundle = null;
        names = null;
        Ready = false;
    }
}
