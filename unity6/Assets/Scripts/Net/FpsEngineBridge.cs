using UnityEngine;

namespace COVEPVP.Net
{
    /// <summary>
    /// 本地手感层接口：FPS Engine（Cowsins）或现有 PlayerFPS 实现它，
    /// NetPlayer 只读取本地输入、上报服务器，不反向依赖 FPS Engine 的内部网络模块。
    /// </summary>
    public interface ILocalFeelController
    {
        /// <summary>摇杆/移动方向输入。</summary>
        Vector2 MoveInput { get; }

        /// <summary>视角转向输入。</summary>
        Vector2 LookInput { get; }

        /// <summary>是否按住开火。</summary>
        bool FireHeld { get; }

        /// <summary>是否按住开镜。</summary>
        bool AimHeld { get; }

        /// <summary>本地应用后坐力（只影响本机视角，不回传服务器）。</summary>
        void ApplyRecoil(float amount);
    }

    /// <summary>
    /// FPS Engine 接入硬性边界（代码层强制约束，勿违反）：
    ///
    /// 1. FPS Engine 只负责本地：移动、滑铲、蹲伏、探头、瞄准、换弹、后坐力、武器手感、动画。
    /// 2. 严禁启用/导入 FPS Engine 自带的 Mirror 多人模块；Assembly 定义里不要引用 Mirror。
    /// 3. 严禁使用 Photon（含 Photon Fusion / Quantum）作为同步层。
    /// 4. 位置、血量、护甲、击杀、跳伞状态、毒圈、空投、拾取、命中判定全部走 NGO：
    ///    ServerRpc 上报意图，ClientRpc / NetworkVariable 复制结果，服务器权威。
    /// 5. 本项目存在两套网络风险点：Mirror 与 NGO 不能共存；接入 FPS Engine 前先在其
    ///    组件设置里关闭多人同步，删除对 Mirror 程序集的引用。
    /// 6. 禁止导入 MFPS 2.0。
    /// </summary>
    public static class FpsEngineBridge
    {
        /// <summary>标识当前联机栈为 NGO（供调试/日志核对，禁止出现 Mirror/Photon 字样）。</summary>
        public const string NetworkStack = "NGO + UnityTransport + Relay";
    }
}
