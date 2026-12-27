# COVEPVP · Unity 6 艾伦格大逃杀（工程包）

这套工程是**可直接运行的 Unity 6 项目**：打开后不用摆场景、不用拖预制体，运行即自动生成 8×8km 艾伦格风格海岛、10 个据点可进入建筑、跳伞开局、毒圈、AI 敌人、战利品和手机触屏操作。

## 一、怎么跑起来
1. Unity Hub → Add → 选择本文件夹（Unity 版本 6000.x，即 Unity 6）。
2. 首次打开会自动创建 `Assets/Scenes/Main.unity` 并写入包名 `com.xiyu.covepvp`、横屏、IL2CPP/ARM64。
3. 点 Play：先空投（自由下落，按跳跃键开伞或 200m 自动开伞）→ 落地 → 搜物资打 AI。

键鼠（编辑器内测试）：WASD 移动，鼠标视角，左键开火，R 换弹，1/2 切枪，空格跳伞/跳跃，回车重开。

## 二、出安卓 APK
- 编辑器菜单：`COVEPVP → 打包 Android APK`，输出 `Builds/COVEPVP.apk`。
- 需要先装 Unity 的 Android Build Support（SDK/NDK/JDK 可在 Unity Hub 勾选安装）。
- 包名 `com.xiyu.covepvp`，横屏，最低 Android 7.0（API 24）。

## 三、内容清单
| 模块 | 文件 | 说明 |
|---|---|---|
| 启动装配 | `Scripts/Core/GameBootstrap.cs` | 光照、渲染、地图、玩家、毒圈、HUD 全运行时生成 |
| 地图生成 | `Scripts/World/ErangelGenerator.cs` | 8×8km 地形、海岸线、山地、河流、公路、沙滩/草地/岩石分层、2600 棵树、10 据点 |
| 建筑 | `Scripts/World/BuildingBuilder.cs` | 墙体分段留出门窗真空隙、楼板留楼梯洞、实心楼梯、可上屋顶，整栋合并成 1 个 mesh |
| 玩家 | `Scripts/Player/PlayerFPS.cs` | 跳伞、移动、冲刺、跳跃、受击、护甲、死亡重开 |
| 枪械 | `Scripts/Player/WeaponSystem.cs` | M416（连发）/ Kar98K（栓动）、射线命中、后坐力、弹道拖尾、枪口闪光、换弹 |
| 对局 | `Scripts/Game/BattleRoyaleManager.cs` | 6 阶段缩圈、圈外掉血、35 个 AI、140 个战利品、存活人数、吃鸡判定 |
| AI | `Scripts/Game/BotAI.cs` | 巡逻、发现玩家、开火、受击死亡 |
| HUD/触屏 | `Scripts/UI/HudUI.cs` | 摇杆、开火（可边开火边滑屏转视角）、跳跃、换弹、切枪、血甲条、击杀数、缩圈倒计时、结算 |
| 编辑器 | `Assets/Editor/COVEPVPSetup.cs` | 自动建场景、安卓配置、一键打包菜单 |

## 四、后续可继续加的内容（按优先级）
1. 写实枪模 + 手臂动画（当前为逻辑枪械，命中/后坐力已完整）。
2. 地图缩略图 / 小地图、跳伞航线、载具。
3. 建筑贴图换成写实材质（现在用程序化混凝土/木料颜色）。
4. 地图分块流式加载（`ChunkCuller` 已按 1km 区块开关，可扩展成 Addressables 动态加载）。
5. 联机：接 Photon Fusion / Netcode 做真人匹配。
