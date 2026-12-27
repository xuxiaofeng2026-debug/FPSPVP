using UnityEngine;

/// <summary>
/// 本地设置持久化与运行时应用：音量、画质档位（低/中/高）、视角灵敏度。
/// 纯本机 PlayerPrefs，不走服务器、不参与联机同步；断线重开后保留。
/// </summary>
public static class SettingsStore
{
    const string KVolume = "covepvp_volume";
    const string KQuality = "covepvp_quality";
    const string KSens = "covepvp_sensitivity";

    /// <summary>全局音量（0~1）。</summary>
    public static float Volume { get; private set; } = 0.8f;
    /// <summary>画质档位：0 低 / 1 中 / 2 高。</summary>
    public static int QualityTier { get; private set; } = 1;
    /// <summary>视角灵敏度（倍率）。</summary>
    public static float Sensitivity { get; private set; } = 0.12f;

    static bool loaded;

    /// <summary>启动时读取存档并应用一次。</summary>
    public static void Load()
    {
        if (loaded) return;
        loaded = true;
        Volume = PlayerPrefs.GetFloat(KVolume, 0.8f);
        QualityTier = PlayerPrefs.GetInt(KQuality, 1);
        Sensitivity = PlayerPrefs.GetFloat(KSens, 0.12f);
        Apply();
    }

    public static void SetQuality(int tier)
    {
        QualityTier = Mathf.Clamp(tier, 0, 2);
        PlayerPrefs.SetInt(KQuality, QualityTier);
        Apply();
    }

    public static void SetVolume(float v)
    {
        Volume = Mathf.Clamp01(v);
        PlayerPrefs.SetFloat(KVolume, Volume);
        Apply();
    }

    public static void SetSensitivity(float s)
    {
        Sensitivity = Mathf.Clamp(s, 0.02f, 0.4f);
        PlayerPrefs.SetFloat(KSens, Sensitivity);
        Apply();
    }

    /// <summary>把存档值重新应用到音频与画质管线。</summary>
    public static void Apply()
    {
        ApplyAudio();
        ApplyQuality();
    }

    static void ApplyAudio()
    {
        AudioListener.volume = Volume;
    }

    static void ApplyQuality()
    {
        bool high = QualityTier == 2;
        bool mid = QualityTier == 1;

        QualitySettings.shadowDistance = high ? 220f : mid ? 140f : 60f;
        QualitySettings.shadows = high ? ShadowQuality.All : mid ? ShadowQuality.HardOnly : ShadowQuality.Disable;
        QualitySettings.shadowCascades = high ? 4 : 1;
        QualitySettings.antiAliasing = high ? 2 : 0;
        QualitySettings.pixelLightCount = high ? 2 : 1;
        QualitySettings.lodBias = high ? 1.5f : mid ? 1.0f : 0.7f;
        Application.targetFrameRate = high ? 60 : 45;
    }

    /// <summary>把存档灵敏度写到本机玩家控制器。</summary>
    public static void ApplyTo(PlayerFPS player)
    {
        if (player != null) player.Sensitivity = Sensitivity;
    }
}
