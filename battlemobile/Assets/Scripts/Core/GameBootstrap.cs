using UnityEngine;

namespace BR
{
    /// <summary>
    /// 启动入口：任意场景加载后自动创建 GameRoot（无需手写场景与预制体）。
    /// 这样即使打开的是空场景，直接点 Play 也能跑完整局游戏。
    /// </summary>
    public static class GameBootstrap
    {
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Boot()
        {
            if (Object.FindObjectOfType<GameManager>() != null) return;
            var go = new GameObject("GameRoot");
            go.AddComponent<GameManager>();
        }
    }
}
