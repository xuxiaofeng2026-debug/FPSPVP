# 大逃杀 · 手机版（Unity 工程）

一个可直接用 **Unity 2022.3 LTS** 打开、一键配置、一键出 APK 的移动端 3D 大逃杀工程。
玩法规则对标 PUBG：100 人运输机跳伞 → 自由落体 / 开伞 → 搜刮枪械弹药防具 → 8 阶段毒圈收缩 →
最后一人生还。全部模型、动画、UI、音效均由工程内 C# 代码在运行时生成，不依赖手写场景与预制体。

> ⚠️ 关于本工程的边界，请先读 [已知限制](#已知限制) 一节：**当前版本是单机（你 + AI 敌人）**，
> 未包含联网对战；**没有使用任何 PUBG 的模型/贴图/动画/音频**，美术为程序化风格 + CC0 素材。

---

## 1. 快速开始

环境要求：Unity Hub + **Unity 2022.3.x LTS**（安装时勾选 *Android Build Support*，含 SDK/NDK/OpenJDK）。

1. Unity Hub → Add → 选择本目录 `PUBGLikeMobile`，用 2022.3 LTS 打开。
2. 菜单栏 **BR → 1. 配置项目（先执行一次）**：设置横屏、包名、IL2CPP、ARMv7+ARM64、画质、内置 Shader 兜底、FBX 导入参数。
3. 菜单栏 **BR → 2. 生成主场景**：生成 `Assets/Scenes/Main.unity` 并加入 Build Settings（场景是空场景，所有对象由 `GameBootstrap` 运行时创建）。
4. 直接点 **Play** 即可在编辑器里玩完整一局（PC 键鼠操作见下表）。
5. 出包：**BR → 3. 打包 Android APK** → 产物在 `Builds/BattleRoyaleMobile.apk`。

命令行打包（CI / 无界面）：

```bash
"/Applications/Unity/Hub/Editor/2022.3.22f1/Unity.app/Contents/MacOS/Unity" \
  -batchmode -quit -projectPath "$(pwd)" \
  -executeMethod BR.EditorTools.ProjectSetup.BuildFromCommandLine \
  -logFile build.log
```

### 素材抓取（可选，已抓好的 16 个模型已在仓库里）

```bash
python3 tools/fetch_assets.py            # 从 Poly Haven 拉取 CC0 模型与贴图
python3 tools/fetch_assets.py --list     # 查看清单
python3 tools/fetch_assets.py --only service_pistol,fir_tree_01
python3 tools/fetch_assets.py --res 2k   # 换贴图分辨率
```

脚本写入 `Assets/Resources/Art/Imported/<id>/`，并生成 `Assets/Resources/Art/CREDITS.md`。
**不执行也能玩**：任何外部模型缺失时，代码会自动退回程序化基元模型。

---

## 2. 操作方式

| 功能 | 移动端（触屏） | PC（编辑器调试） |
| --- | --- | --- |
| 移动 | 左下虚拟摇杆（推满前进 = 奔跑） | WASD，Shift 奔跑 |
| 转视角 | 屏幕空白处滑动 | 鼠标移动 |
| 开火 | 右下「开火」按住（全自动武器连发） | 鼠标左键 |
| 开镜 | 「开镜」按住（狙击枪进镜） | 鼠标右键 |
| 换弹 | 「换弹」 | R |
| 跳 / 蹲 / 趴 | 「跳跃」「蹲」「趴」 | 空格 / C / Z |
| 切枪 | 「切枪」 | 1 / 2 / Tab |
| 检视枪械 | 「检视」 | T |
| 手雷 / 烟雾弹 | 「手雷」「烟雾」 | G / H |
| 用药 | 「用药」（绷带 → 急救包 → 能量饮料自动选择） | F |
| 跳伞 / 开伞 | 屏幕下方大按钮 | 回车 / 空格 |

---

## 3. 已实现的玩法系统

**对局流程**
- 100 人局（1 玩家 + 14 个真实模拟 AI + 85 个虚拟玩家按节奏淘汰，存活人数与播报与 PUBG 一致）
- 随机航线运输机（模型、螺旋桨旋转、引擎 3D 音效），可随时跳伞或到航线末端自动跳伞
- 自由落体（俯冲姿态、水平滑翔、自动/手动开伞）→ 开伞滑翔（伞盖与伞绳模型、摆荡动画）→ 落地

**战斗**
- 6 把武器：M416、AKM（全自动步枪）、UMP45（冲锋枪）、S686（霰弹枪 9 弹丸）、Kar98k（栓动狙击，带狙击镜黑边）、P92（手枪）
- 射速、单发/全自动、弹匣、换弹（拔匣-插匣-拉栓动画 + 音效）、腰射/开镜散布、连续射击散布成长与回复、后坐力上跳与回正、距离伤害衰减、爆头倍率、护甲减伤
- 爆头判定：解析射线-球/胶囊求交，头部命中倍率生效，不受物理层影响
- 弹道曳光、枪口火焰（点光 + 粒子）、命中血雾/尘土、命中标记（普通/爆头/击杀）
- 投掷物：破片手雷（物理抛物线 + 弹跳 + 4.2s 引信 + 9m 范围伤害与震屏）、烟雾弹（14s 浓烟）

**搜刮与生存**
- 战利品：武器、4 种口径弹药（背包容量随背包等级提升）、三级头盔/防弹衣/背包、绷带、急救包、能量饮料、手雷、烟雾弹
- 靠近自动拾取（带发光底座、浮动旋转、Toast 提示），血量/能量/护甲减伤
- 8 阶段毒圈：等待 → 收缩，圈外持续掉血（伤害逐阶段递增），蓝圈墙 + 下一个白圈可视化，小地图同步

**AI**
- 状态机：巡逻 / 交战（点射 + 侧向走位 + 拉近拉远）/ 跑毒 / 残血自救
- 视线检测（世界遮挡判定）、按技能值计算的射击误差、被击中立刻反击、武器打空自动换弹
- 不依赖 NavMesh，避免烘焙与运行时寻路开销

**表现层**
- 程序化人形骨架（15 个节点）：待机、走、跑、蹲、趴、瞄准、换弹、检视、受击抖动、俯冲、开伞滑翔、阵亡
- 程序化武器动画：腰射/开镜过渡、后坐力回弹、换弹四段动作、检视翻枪、切枪抬枪、移动摆动、呼吸摆动
- 地形（128×128 高度场 + 噪声贴图）、水面、9 个建筑群（带门洞/窗洞的房屋、隔断）、低模植被与岩石、CC0 道具
- 移动端 HUD：血条/能量/护甲、弹药与武器名、存活与击杀、毒圈计时、击杀播报、小地图（玩家朝向 + 蓝圈 + 白圈）、动态准星、狙击镜、受击红屏、治疗进度、跳伞高度提示、开始/结算面板
- 全程序化合成音效：5 类枪声、换弹、命中、爆炸、烟雾、风声、飞机引擎、脚步/落地/拾取等

---

## 4. 工程结构

```
PUBGLikeMobile/
├─ Assets/
│  ├─ Scripts/
│  │  ├─ Core/      GameBootstrap(启动入口) GameManager(对局总控) GameConfig(全部数值) Util
│  │  ├─ Art/       MatLib(材质) ProcMesh(网格) TexLib(贴图) ModelLibrary(外部模型)
│  │  │             HumanoidRig(人形骨架) CharacterAnimator(角色动画)
│  │  │             WeaponModels(枪械模型) WeaponAnimator(武器动画)
│  │  ├─ World/     MapLayout(高度场/建筑群) WorldGenerator(地形/建筑/植被/道具/战利品点)
│  │  ├─ Player/    PlayerController CameraRig PlayerInput Inventory Damageable
│  │  ├─ Weapons/   WeaponDef+WeaponDB WeaponSystem BulletFx(FxRunner) CombatMath
│  │  ├─ Items/     ItemDef+ItemDB PickupItem+LootSpawner
│  │  ├─ Throwables/Throwable(手雷/烟雾)
│  │  ├─ Zone/      SafeZone
│  │  ├─ Drop/      DropPlane
│  │  ├─ AI/        BotAgent BotManager
│  │  ├─ UI/        UIFactory HudController VirtualJoystick+LookPad
│  │  └─ Audio/     ProceduralAudio AudioManager
│  ├─ Editor/       ProjectSetup(配置/场景/打包)
│  ├─ Resources/Art/Imported/   16 个 CC0 模型（Poly Haven）
│  ├─ Scenes/       Main.unity（由菜单 BR/2 生成）
│  └─ Art 的许可说明见 Resources/Art/CREDITS.md
├─ Packages/manifest.json       仅依赖 ugui + 内置模块（无 URP/新输入系统，减少踩坑）
├─ ProjectSettings/ProjectVersion.txt
└─ tools/fetch_assets.py         CC0 素材抓取脚本
```

**调数值只改一个文件**：`Assets/Scripts/Core/GameConfig.cs`
（移动速度、跳伞高度与下落速度、FOV、8 阶段毒圈的等待/收缩/半径/伤害、投掷物与药品数值、配色）。
**改枪械数值**：`Assets/Scripts/Weapons/WeaponDef.cs` 的 `WeaponDB`。
**改掉落权重**：`Assets/Scripts/Items/PickupItem.cs` 的 `LootSpawner.Roll`。

---

## 5. 设计取舍

- **运行时全代码生成**：不手写 `.unity` / `.prefab` / `.anim` YAML，避免版本差异导致的资源损坏；代价是无法在 Inspector 里可视化编辑，好处是「打开就能跑」且 diff 友好。
- **解析命中判定**：不建角色碰撞体、不用 Layer，子弹用射线-球/胶囊解析求交，头/身判定精确且移动端零 GC。
- **两档 AI**：14 个真实 AI + 85 个虚拟玩家，保证 100 人节奏的同时把移动端 CPU 控制在可接受范围。
- **程序化动画**：没有 mocap 资产也能有完整的换弹/检视/开火/奔跑/跳伞动作；`CharacterAnimator` 与 `WeaponAnimator` 是独立组件，将来接入真实骨骼动画时直接禁用它们、换 Animator 即可。
- **CC0 素材**：Poly Haven 的写实扫描树/岩石单棵 50–260MB、百万面级，移动端无法承载，所以植被与岩石改为程序化低模；只保留体积合理的枪械、军需箱、油桶、汽车、路灯等道具模型。

---

## 6. 已知限制

1. **没有联网对战**：目前是单机（你 vs AI）。要做真 100 人联机需要接入网络层（Netcode for GameObjects / Mirror / Photon）并做服务器权威、客户端预测、房间匹配、断线重连——这是一整个独立工程阶段，本仓库未包含。
2. **美术非 PUBG 品质**：角色是程序化方块人形、枪械是程序化基元拼装（弹匣/枪机可动），动画是程序化正弦/弹簧驱动，不是动捕。玩法循环完整，但美术观感与商业大逃杀有差距。
3. **未做性能优化收尾**：14 个 AI + 程序化场景在低端机上的帧率未做实测；建议后续加 LOD、遮挡剔除、对象池化弹壳/拾取物、把 `Physics.RaycastAll` 换为 `RaycastNonAlloc`。
4. **本仓库未编译验证**：产出环境没有 Unity Editor（也无 GPU / 许可证），代码经过独立 C# 编译器 + Unity API 桩的类型检查（0 错误），但**首次在 Unity 里打开仍可能有警告或需要微调**（例如不同 Unity 版本 API 差异）。
5. **本工程不包含任何 PUBG / Krafton 的资产**，玩法规则可参考，美术与音频均为自制或 CC0。

---

## 7. 建议的下一步

| 优先级 | 事项 |
| --- | --- |
| 高 | 在 Unity 2022.3 里实机跑一局，校准手感数值（`GameConfig`）、AI 强度、毒圈节奏 |
| 高 | 接入联机（Netcode for GameObjects 起步：同步玩家位置/朝向/开火/血量/拾取/毒圈状态） |
| 中 | 替换为带骨骼动画的角色与枪械模型（Mixamo / Quaternius / 自制），用 Animator 替换程序化动画 |
| 中 | 性能：`RaycastNonAlloc`、拾取物对象池、AI 分帧思考、地形分块剔除 |
| 低 | 载具、8 倍镜/红点、配件系统、段位与结算数据、UI 美术化 |
