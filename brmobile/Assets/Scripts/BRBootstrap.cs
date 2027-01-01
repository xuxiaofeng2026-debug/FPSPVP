using UnityEngine;

namespace BR
{
    /// <summary>场景入口：挂在空物体上即可，全部内容在运行时生成</summary>
    public class BRBootstrap : MonoBehaviour
    {
        void Awake()
        {
            // 手机横屏
            Screen.autorotateToLandscapeLeft = true;
            Screen.autorotateToLandscapeRight = true;
            Screen.autorotateToPortrait = false;
            Screen.autorotateToPortraitUpsideDown = false;
            Screen.orientation = ScreenOrientation.AutoRotation;

            QualitySettings.vSyncCount = 0;
            QualitySettings.shadows = ShadowQuality.Disable;
            QualitySettings.antiAliasing = 0;
            QualitySettings.pixelLightCount = 1;
            QualitySettings.anisotropicFiltering = AnisotropicFiltering.Disable;

            BRGame.Boot(transform);
        }

        void Update()
        {
            BRGame.Update(Time.deltaTime);
        }

        void OnApplicationPause(bool paused)
        {
            if (paused && BRGame.phase != BRGame.Phase.Menu && BRGame.phase != BRGame.Phase.Result)
                BRGame.paused = true;
        }

        void OnDestroy()
        {
            Sfx.SetAmbience(0f, 0f);
        }
    }
}
