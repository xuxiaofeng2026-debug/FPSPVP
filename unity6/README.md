# COVEPVP · 大逃杀（Unity 2022.3 LTS + NGO 联机）

写实风安卓大逃杀原型：运输机航线 → 跳伞 → 缩圈 → 拾取 → 枪械对战 → 结算。
本工程包含两条可运行路径：

- **单机练枪（Solo）**：自动装配，开箱即玩，用于调手感与测地图。
- **NGO 联机（Online）**：Netcode for GameObjects + UnityTransport + Relay + Matchmaker（排队预留），服务器权威同步。

## 一、运行环境

- 编辑器：Unity **2022.3 LTS**（ProjectVersion 为 2022.3.22f1）。
- 目标平台：Android（API 24+，IL2CPP / ARM64，横屏）。
- 渲染管线：URP（包已引入；现有程序化材质走 Standard/Unlit 兜底链，保证出包不黑屏）。

## 二、已安装的官方包（Packages/manifest.json）

| 包 | 用途 |
|---|---|
| com.unity.netcode.gameobjects 1.9.1 | 联机网络层（唯一同步层） |
| com.unity.transport 1.4.0 | UTP 传输（版本锁定，配合 Relay/NGO） |
| com.unity.services.relay 1.1.1 | Relay 中继分配 |
| com.unity.services.matchmaker 1.1.5 | 匹配排队（预留接入点） |
| com.unity.services.authentication 2.7.4 | 匿名登录 |
| com.unity.render-pipelines.universal 14.0.11 | URP |
| com.unity.inputsystem 1.7.0 | 新输入系统（旧 Input 同步保留可用） |
| com.unity.cinemachine 2.9.7 | 相机/第三人称过肩 |
| com.unity.textmeshpro 3.0.6 | HUD 文本 |
| com.unity.burst 1.8.17 | AI/弹道/Burst 优化 |
| com.unity.ugui 2.0.0 | UI |
| com.unity.collections | 不固定版本，随 Transport 1.4.0 解析为 1.2.4（勿升到 2.x，会触发 Transport 内 Count 调用错配） |

### 暂缓接入的包（首版先保证可出包，编辑器阶段再补）

| 包 | 暂缓原因 | 后续 |
|---|---|---|
| com.unity.services.vivox 16.10.0 | 语音服务，首版无语音入口 | 队伍语音阶段引入 |
| com.unity.multiplayer.tools 1.1.0 | 拉取 collections 1.1.0，与 Transport 1.2.4 冲突 | 编辑器调试阶段再评估 |
| com.unity.terrain-tools 3.0.0-preview | 预览版编辑器 API 与 2022.3 不兼容（IOnInspectorGUI/TerrainPaintTool 解析不到） | 用兼容版本或在编辑器内手工塑形 |
| com.unity.animation.rigging | 暂未用到骨骼约束 | IK/动画细化阶段引入 |
| com.unity.addressables 1.21.20 | 地图分块流式加载尚未实现 | 大地图内存优化阶段引入 |
| com.unity.probuilder 5.2.0 | 编辑器拼装，出包运行时不需要 | 原型拼装阶段引入 |
| com.unity.timeline 1.7.6 | 开场过场动画尚未实现 | 开场动画阶段引入 |

## 三、网络架构（硬性规则，勿违反）

```
本地手感层（PlayerFPS / FPS Engine）
   · 移动、滑铲、蹲伏、探头、瞄准、换弹、后坐力、武器手感、动画
        │  只上报意图（ServerRpc），不自改服务器状态
        ▼
NGO 服务器（权威）
   · 位置/旋转/血量/护甲/击杀/跳伞状态/毒圈/空投/拾取/命中判定
        │  NetworkVariable / ClientRpc 复制结果
        ▼
其他客户端（插值表现）
```

- **唯一同步层是 NGO**：禁止 Mirror、禁止 Photon（Fusion/Quantum）。
- **FPS Engine（Cowsins）只做本地手感**：接入前关闭其 Mirror 多人模块，不引用 Mirror 程序集；代码边界见 `Assets/Scripts/Net/FpsEngineBridge.cs`。
- 服务器侧战斗数值表在 `Net/CombatAuthoritative.cs`，客户端不能自报伤害。

## 四、脚本清单

### 联机层 `Assets/Scripts/Net/`

| 文件 | 职责 |
|---|---|
| NetworkBootstrap.cs | 创建 NetworkManager + UnityTransport、注册网络预制体、Host/Join/Leave |
| RelayConnector.cs | 创建/加入 Relay 分配，生成与传递房间号 |
| MatchmakerConnector.cs | 匹配排队预留点（TODO 接 Matchmaker SDK） |
| NetPlayer.cs | 玩家网络实体：位置/血量/护甲/击杀/跳伞状态同步，开火/跳伞/开伞请求，命中结算 |
| NetZone.cs | 服务器推进毒圈阶段与收缩，圈外掉血服务器结算 |
| NetLoot.cs | 地面拾取物：服务器生成、服务器结算拾取 |
| NetAirdrop.cs | 空投管理器 + 补给箱网络实体 |
| NetBot.cs | 联机 Bot：服务器模拟、状态复制 |
| NetMatchDirector.cs | 对局编排：开局生成毒圈/空投/Bot |
| CombatAuthoritative.cs | 服务器枪械伤害/射程表 |
| SimpleObjectPool.cs | 曳光/特效/掉落物对象池 |
| NetLobbyUI.cs | OnGUI 联机大厅：创建房间 / 加入房间 / 单机练枪 |
| FpsEngineBridge.cs | 手感层接口与接入红线说明 |
| NetConfig.cs | 对局数值与模式枚举 |

### 单机层（沿用，未改动联机规则）

`Scripts/Core` 启动装配、`Scripts/World` 地形/建筑/运输机/伞降、`Scripts/Player` 本地手感与枪械、`Scripts/Game` 单机对局与 AI、`Scripts/UI` HUD、`Scripts/Units` 人形/枪模。

## 五、美术资产导入映射（Asset Store，手工导入）

| 资产包 | 替换位置 | 当前兜底 |
|---|---|---|
| POLYGON Battle Royale Pack | 运输机/角色/枪械/载具/建筑 | 程序化几何体拼装 |
| 写实 PBR 武器包（AK/M4/98k） | WeaponModels 枪模槽位 | 程序化拆件枪模 |
| 降落伞 + 空投箱资产包 | ParachuteRig / NetAirdropCrate | 程序化伞面/箱子 |
| 海岛城镇地图资产包 | 道路/树林/房屋/掩体 | ErangelGenerator 程序化地形与据点 |

## 六、第三方插件（部分需手工购买/导入，代码层已留替代）

| 插件 | 说明 | 工程内替代 |
|---|---|---|
| A* Pathfinding Project | 大图 Bot 寻路（可选，可替 NavMesh） | 当前平面巡逻，接口可替换 |
| DOTween | 补间动画 | 现有 Coroutine/Lerp |
| Object Pooler | 对象池 | `SimpleObjectPool.cs` |
| Odin Inspector | 编辑器 Inspector | 暂不依赖，编辑器菜单配置 |
| Easy Save | 本地存档 | PlayerPrefs/JSON 预留 |

## 七、出安卓 APK

- 编辑器：菜单 `COVEPVP → 打包 Android APK`，输出 `build/Android/COVEPVP.apk`。
- GitHub Actions：推送到 main 自动构建（工作流 `.github/workflows/build-unity6-apk.yml`），产物发布到 Release `unity6-latest`。
- 联机功能需在 Unity Dashboard 关联项目 ID：Relay / Matchmaker / Vivox 凭据由服务侧注入，无需在包内写密钥。

## 八、红线（禁止事项）

- 不导入 MFPS 2.0。
- 不使用 Photon 网络。
- 不启用 FPS Engine 的 Mirror 多人功能，不出现第二套网络。
- 不把客户端上报的开火/伤害结果直接当作服务器判定结果。

## 九、后续迭代优先级

1. 跳伞状态全链路细化（自由落体/开伞/落地状态机双向同步 + 运输机航线复制）。
2. 地图 Addressables 分块流式加载，控制安卓内存。
3. 小地图、击杀播报、装备面板、设置面板接 TMP。
4. Vivox 队伍语音与 3D 空间音效。
5. Bot 接入 NavMesh / A* 跑毒寻路。
6. 写实枪模与角色 IK 动画替换。
