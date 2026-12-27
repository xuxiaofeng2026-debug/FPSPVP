using System;
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// 启动诊断层：用 OnGUI 直接画，不依赖 Canvas / 着色器 / 字体资源，
/// 保证「进游戏黑屏什么都不显示」时也能看到加载进度和报错原因。
/// </summary>
public class BootDiag : MonoBehaviour
{
    public static BootDiag I;

    static readonly List<string> lines = new List<string>();
    static string stepText = "正在启动";
    static float progress = 0f;
    static string fatal = null;
    static bool visible = true;
    static float hideTime = -1f;

    GUIStyle title, sub, small, err;

    public static void Create()
    {
        if (I != null) return;
        var go = new GameObject("BootDiag");
        go.AddComponent<BootDiag>();
    }

    void Awake()
    {
        I = this;
        visible = true;
        hideTime = -1f;
        Application.logMessageReceived += OnLog;
    }

    void OnDestroy()
    {
        Application.logMessageReceived -= OnLog;
    }

    static void OnLog(string condition, string stackTrace, LogType type)
    {
        if (type != LogType.Error && type != LogType.Exception && type != LogType.Assert) return;
        if (lines.Count > 40) lines.RemoveAt(0);
        string oneLine = condition == null ? "" : condition.Replace("\n", " ");
        if (oneLine.Length > 160) oneLine = oneLine.Substring(0, 160);
        lines.Add(oneLine);
    }

    public static void Step(string text, float p = -1f)
    {
        stepText = text;
        if (p >= 0f) progress = Mathf.Clamp01(p);
        Debug.Log("[BOOT] " + text);
    }

    public static void Error(string where, Exception e)
    {
        string msg = e == null ? "未知错误" : e.GetType().Name + ": " + e.Message;
        fatal = where + " → " + msg;
        if (lines.Count > 40) lines.RemoveAt(0);
        lines.Add("[" + where + "] " + msg);
        Debug.LogError("[BOOT] " + where + " 失败: " + e);
    }

    public static void Finish(float delay = 1.6f)
    {
        progress = 1f;
        stepText = "进入战场";
        hideTime = Time.unscaledTime + delay;
    }

    public static string LastError { get { return fatal; } }

    void BuildStyles()
    {
        if (GUI.skin == null) return;
        title = new GUIStyle(GUI.skin.label) { alignment = TextAnchor.MiddleCenter, wordWrap = false };
        sub = new GUIStyle(GUI.skin.label) { alignment = TextAnchor.MiddleCenter };
        small = new GUIStyle(GUI.skin.label) { alignment = TextAnchor.UpperLeft, wordWrap = true };
        err = new GUIStyle(GUI.skin.label) { alignment = TextAnchor.UpperLeft, wordWrap = true };
    }

    void Update()
    {
        if (hideTime > 0f && Time.unscaledTime > hideTime)
        {
            visible = false;
            enabled = false;
        }
    }

    void OnGUI()
    {
        if (!visible) return;
        if (title == null) { BuildStyles(); if (title == null) return; }

        float h = Screen.height;
        float s = Mathf.Max(0.55f, h / 1080f);

        title.fontSize = Mathf.RoundToInt(64 * s);
        sub.fontSize = Mathf.RoundToInt(30 * s);
        small.fontSize = Mathf.RoundToInt(22 * s);
        err.fontSize = Mathf.RoundToInt(24 * s);

        GUI.color = new Color(0.07f, 0.08f, 0.10f, 1f);
        GUI.DrawTexture(new Rect(0, 0, Screen.width, Screen.height), Texture2D.whiteTexture, ScaleMode.StretchToFill, false);

        GUI.color = new Color(1f, 0.85f, 0.35f, 1f);
        GUI.Label(new Rect(0, h * 0.24f, Screen.width, 90 * s), "COVEPVP", title);

        GUI.color = Color.white;
        GUI.Label(new Rect(0, h * 0.24f + 92 * s, Screen.width, 60 * s), "艾伦格 · 大逃杀", sub);

        // 进度条
        float bw = Screen.width * 0.5f, bh = 18 * s;
        float bx = (Screen.width - bw) * 0.5f, by = h * 0.55f;
        GUI.color = new Color(0.18f, 0.19f, 0.22f, 1f);
        GUI.DrawTexture(new Rect(bx, by, bw, bh), Texture2D.whiteTexture);
        GUI.color = new Color(0.45f, 0.85f, 0.45f, 1f);
        GUI.DrawTexture(new Rect(bx, by, bw * Mathf.Clamp01(progress), bh), Texture2D.whiteTexture);

        GUI.color = Color.white;
        GUI.Label(new Rect(bx, by + bh + 10 * s, bw, 44 * s),
            stepText + "  " + Mathf.RoundToInt(progress * 100f) + "%", sub);

        // 报错信息
        float y = by + bh + 64 * s;
        if (!string.IsNullOrEmpty(fatal))
        {
            GUI.color = new Color(1f, 0.45f, 0.4f, 1f);
            GUI.Label(new Rect(Screen.width * 0.08f, y, Screen.width * 0.84f, 120 * s), "启动异常：" + fatal, err);
            y += 130 * s;
        }

        GUI.color = new Color(0.75f, 0.78f, 0.82f, 1f);
        int shown = 0;
        for (int i = lines.Count - 1; i >= 0 && shown < 5; i--, shown++)
        {
            GUI.Label(new Rect(Screen.width * 0.08f, y + shown * 30 * s, Screen.width * 0.84f, 30 * s), lines[i], small);
        }

        GUI.color = Color.white;
    }
}
