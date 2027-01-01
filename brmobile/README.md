# 绝地行动 · 手机端 3D 大逃杀（Unity 2022.3 LTS 工程）

> 工程根目录：`BRMobileUnity/`（Unity 2022.3.20f1，Android 横屏）
> 玩法对标 PUBG / 和平精英：100 人运输机航线 → 跳伞 → 搜刮物资 → 信号区缩圈 → 活到最后。

---

## 一、30 秒打开并打包

1. 安装 **Unity Hub**，安装 **Unity 2022.3 LTS**（建议 2022.3.20f1 或更高的 2022.3.x），安装时勾选模块：
   - **Android Build Support**（含 OpenJDK、Android SDK & NDK Tools）
   - Windows Build Support（可选，用于在 PC 上直接试玩）
2. Unity Hub → **Add / 添加** → 选择本目录 `BRMobileUnity` → 打开工程（首次导入会编译脚本、导入 100 个模型与字体，约 1~3 分钟）。
3. 菜单栏出现 **BR**：
   - `BR/① 一键配置工程（推荐先点这个）`：写入产品名、包名、横屏、OpenGL ES3、IL2CPP、场景等设置。
   - `BR/② 生成主场景`（① 会自动调用）：生成 `Assets/Scenes/Main.unity`，场景里只有一个挂着 `BRBootstrap` 的空物体，**所有地图、模型、UI 都是运行时生成**。
   - `BR/③ 构建 Android APK（IL2CPP 64位，推荐）` → 产物 `Builds/BRMobile.apk`
   - `BR/③b 构建 Android APK（Mono 32位，缺少 NDK 时用）` → 产物 `Builds/BRMobile_Mono32.apk`
   - `BR/④ 构建 Windows 预览版` → `Builds/Windows/BRMobile.exe`（编辑器里直接点 Play 也可以试玩）
4. 命令行 / 自动打包：
   ```bat
   "C:\Program Files\Unity\Hub\Editor\2022.3.20f1\Editor\Unity.exe" -batchmode -quit ^
     -projectPath "D:\BRMobileUnity" ^
     -executeMethod BR.EditorTools.BREditorTools.BuildAndroid ^
     -logFile build.log
   ```
   把 `BuildAndroid` 换成 `BuildWindows` 可出 PC 包。

> 说明：如果不用菜单，直接在编辑器里 Play 也能玩，但建议至少点一次 `BR/①`（配置横屏与图形 API）。

---

## 二、操作方式

### 手机触屏（横屏）
| 区域 | 作用 |
|---|---|
| 左下虚拟摇杆 | 移动；向前推满 = 奔跑 |
| 屏幕右侧空白处拖动 | 转动视角 / 瞄准 |
| 右下红色圆钮「火」 | 开火（按住连发） |
| 「瞄」 | 开镜（狙击枪 4 倍镜带黑边遮罩） |
| 「跳」「蹲」「弹」「看」 | 跳跃 / 下蹲 / 换弹 / 检视枪械 |
| 「雷」「烟」「药」 | 投掷手雷 / 烟雾弹 / 使用绷带或急救包 |
| 底部中间武器栏（3 格） | 切换主武器 1、主武器 2、副武器 |
| 左上「暂」「视」「枪」 | 暂停（可重开）、第一/第三人称、换枪 |
| 靠近物资时中间出现「拾」 | 拾取 / 换装 |

### 编辑器 / PC 键鼠（方便调试）
`WASD` 移动，**按住右键**拖动转视角（同时开镜），`左键`开火，`空格`跳（飞机上为跳伞、自由落体时为提前开伞），`C` 蹲，`R` 换弹，`I` 检视，`F` 拾取，`G` 手雷，`T` 烟雾弹，`H` 治疗，`V` 切视角，`Tab` 换枪，`1/2/3` 切槽位，`Esc` 暂停。鼠标左键可以直接点击界面按钮。

---

## 三、玩法流程（与本工程实现一致）

- **100 人**：玩家 + 99 个 AI（`K.Bots = 99`）。
- **运输机**：`craft_cargoA` 模型沿随机航线飞越 900m 岛屿（飞行约 17 秒）。航线进入岛屿上空（进度 ≥ 0.12）后点「跳」跳伞；不跳则 0.74 进度强制弹出。
- **跳伞**：自由落体（可操控、`跳` 提前开伞，110m 自动开伞）→ 开伞滑翔（程序生成的 12×7 网格伞盖 + 4 根伞绳，跟随角色）→ 落地进入地面阶段。
- **物资**：12 个建筑群（含可进入的铁皮房：金属板墙 + 拱门 + 金属板屋顶，屋内有 3 个物资点）+ 60 个野外物资点。物品种类：8 把枪（M416 / SCAR-L / AKM / UMP45 / Vector / S686 / M24 / P92）、三种弹药、1~3 级防弹衣与头盔、绷带、急救包、破片手雷、烟雾弹。
- **枪械**：拉取的 `blaster-*` 模型 + 程序化可动零件：换弹动画（弹匣下坠/推入 + 枪机拉栓 + 枪身摆动）、检视动画（抬枪旋转）、开火动画（枪口焰、曳光、弹壳、后坐位移与回正）、开镜（FOV 拉伸 + 枪模对齐瞄具，M24 装 `scope-large-a` 4 倍镜 + 狙击遮罩）、8 霰弹丸、栓动上膛、切枪抬枪。
- **信号区**：8 个阶段（等待 → 收缩，半径 470 → 300 → 210 → 145 → 98 → 64 → 40 → 22 → 8m），蓝色半透明光墙（自定义圆柱网格 Shader），圈外每秒掉血，圈位置随机偏向当前圈内。
- **AI**：99 个 AI 按航线进度分散跳伞 → 落地搜物资/跑圈 → 在 85m 内发现并射击玩家（有射线遮挡与烟雾遮挡判定）；远处 AI 之间按阶段节奏做抽象交火，保证 100 人战局在 8 分钟左右自然收束。距离玩家 180m 内最多 14 个 AI 使用真正的角色模型（4 种体型 × 5 种皮肤），阵亡后保留 6 秒尸体。
- **结算**：淘汰或吃鸡后显示名次、淘汰数、造成伤害、存活时间，可「再来一局」。

---

## 四、目录与代码结构

```
BRMobileUnity/
├─ Assets/
│  ├─ Editor/
│  │  ├─ BREditorTools.cs         菜单 BR/...：配置、生成场景、构建 APK/Windows
│  │  └─ BRModelPostprocessor.cs  自动给 Resources/Models 下的模型开启 Read/Write、关动画导入、限制贴图
│  ├─ Resources/
│  │  ├─ Fonts/SourceHanSansSC.otf      思源黑体（SIL OFL）
│  │  ├─ Models/                        拉取的全部模型（见下）
│  │  └─ Shaders/  BRLit / BRUnlit / BRAdd / BRSky / BRWater（CG，兼容 OpenGL ES3）
│  └─ Scripts/
│     ├─ BRBootstrap.cs   场景入口 MonoBehaviour（横屏、画质、驱动 BRGame.Update）
│     ├─ BRGame.cs        对局总控：阶段流转、航线/跳伞、投掷物、结算
│     ├─ BRCore.cs        K 常量表、配色 C、数学工具 M、随机 Rng、地形 Terrain
│     ├─ BRModels.cs      程序贴图 Tex / 材质仓库 Mats / 模型实例化 Models
│     ├─ BRWorld.cs       地形网格、海面、天空、建筑群、铁皮房、植被、碰撞体登记
│     ├─ BRChars.cs       CharRig：骨骼角色 + 程序化姿态（走/跑/蹲/持枪/俯冲/开伞/倒地）
│     ├─ BRWeapons.cs     武器数据表 Weapons.Defs、枪模视图 GunView
│     ├─ BRPlayer.cs      输入 Inp、玩家 BRPlayer（镜头、移动、射击、换弹、检视、投掷、治疗）
│     ├─ BRBots.cs        99 个 AI
│     ├─ BRLoot.cs        物资生成、可视化 LOD、拾取
│     ├─ BRFX.cs          特效 FX（公告板精灵池）+ 音效 Sfx（全部实时合成，无音频文件）
│     ├─ BRAir.cs         运输机 Air + 信号区 Zone
│     └─ BRHud.cs         全代码 uGUI：开始页/操作说明/HUD/暂停/结算、小地图、安全区适配
├─ Packages/manifest.json        仅启用必要模块（ugui、physics、audio、ui 等）
└─ ProjectSettings/ProjectVersion.txt
```

### 拉取的模型（`Assets/Resources/Models/`，约 4.4MB）
| 目录 | 来源包（全部 CC0） | 内容 |
|---|---|---|
| `survival/` | Kenney Survival Kit | 金属板墙/地板/拱门/支架、箱子、油桶、帐篷、栅栏、路牌、床铺等（用 `colormap.png` 图集） |
| `suburban/` | Kenney City Kit (Suburban) | 12 种实心楼房 `building-type-*`、栅栏、树、花坛等 |
| `blaster/` | Kenney Blaster Kit | 14 把枪械 `blaster-*`、手雷、烟雾弹、瞄准镜、弹药箱、木箱 |
| `space/` | Kenney Space Kit | 运输机 `craft_cargoA` |
| `nature/` | Kenney Nature Kit | 7 种树、4 种岩石、灌木草丛 |
| `chars/` | Kenney Animated Characters | 4 种体型角色（带完整骨架）+ 5 张皮肤贴图 |
| `palette.txt` | — | space / nature 包的纯色材质配色表（模型未自带贴图，运行时按材质名上色） |

角色动画不使用烘焙的 AnimationClip（导入时已关闭动画导入），而是由 `CharRig` 每帧驱动骨架（Hips/Spine/Chest/Neck/Head/双臂/双腿/脚趾）：
行走与奔跑（腿摆 + 手臂自然摆动）、持枪瞄准（双手贴合枪身握把）、下蹲、奔跑前倾、自由落体俯冲、开伞拉绳、向前扑倒死亡。全部按帧率无关方式平滑混合。

---

## 五、常用调参入口

| 想改什么 | 位置 |
|---|---|
| 人数、运输机高度/速度、开伞高度、角色身高、地图大小 | `BRCore.cs` → `K` 常量表 |
| 枪械伤害/射速/后坐力/换弹时间/散布/倍镜 | `BRWeapons.cs` → `Weapons.Defs`（一行一把枪） |
| 物资刷新概率 | `BRLoot.cs` → `SpawnRandom`、`weaponWeight` |
| 信号区各阶段时间/半径/掉血 | `BRAir.cs` → `Zone` 的 `waitT / shrinkT / targetR / dpsTab` |
| AI 强度、跳伞范围、远处交火节奏 | `BRBots.cs` → `SpawnAll`、`BotShoot`、`duelRate` |
| 地图生成（建筑群数量/位置、树的数量） | `BRWorld.cs` → `PlanCompounds`、`BuildShed`、`BuildVegetation` |
| 操作灵敏度 | `BRPlayer.cs` → `Inp.touchSens / mouseSens` |
| 界面布局 | `BRHud.cs` → `BuildHud / BuildMenu` |

---

## 六、素材许可

- 模型：**Kenney**（kenney.nl）Survival Kit / Blaster Kit / City Kit Suburban / Nature Kit / Space Kit / Animated Characters，全部 **CC0 1.0（公共领域）**，可商用、无需署名（工程内已保留来源说明）。
- 字体：**思源黑体 Source Han Sans SC**，**SIL Open Font License 1.1**。
- 音效与 UI 图标、伞盖、光墙、特效贴图：全部由代码运行时合成，无第三方素材。

---

## 七、已知限制与注意事项

1. 本工程在交付环境（Linux 容器，无 Unity Editor 与 Android SDK）中**只做了脚本级编译校验**（用 UnityEngine/UnityEditor API 存根 + dotnet 编译，0 error），**未能在真实 Unity 中运行过**。首次打开若出现个别导入/运行问题，请把 Console 报错发回即可定位。
2. 未在实机测过帧率；已做的优化：关闭实时阴影、关闭 MSAA、静态合批（建筑/道具/植被）、AI 分帧思考（每 5 帧）、物资与 AI 模型近距 LOD、公告板对象池、合批后的简化材质。若低端机偏卡，可调低 `BRWorld.BuildVegetation` 的数量或把 AI 思考步长 `K.BotThink` 从 5 改为 6~8。
3. Android 默认使用 IL2CPP + ARMv7/ARM64（需要 Unity 安装 Android NDK）；若未装 NDK 请用菜单 `BR/③b` 的 Mono 32 位方案（部分只支持 64 位的 2023 年后新机无法安装）。
4. 角色动画为程序化骨骼姿态，不含动作捕捉级细节；模型动画资源未使用，以控制包体（整个工程资源约 21MB）。
5. 水面为可涉水的浅水（移动速度减半），不做游泳/溺水；载具、救援、空投补给箱、8 倍镜等未实现。
6. 联机为纯单机 PvE（AI 对战），未接网络同步。
