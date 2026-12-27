# COVEPVP 美术资产接入说明

本目录与 `Resources/` 存放外部现成模型/贴图素材（AI 不做从零自研建模，只做导入、摆放、组装与 URP 材质适配）。

## 目录与可用性

| 路径 | 内容 | Unity 2022.3 可用性 |
|---|---|---|
| `Resources/Weapons/Weapons Pack.fbx` | 合并枪械模型（M4A1 / AK47 / SCARL / GROZA / M249 / MiniUzi / M14 / G36 / AN94 / AWM / KAR98K / M24 / M82B / M1014 / DesertEagle / M9 等及近战） | FBX 可直接导入，可经 `Resources.Load<GameObject>("Weapons/Weapons Pack")` 运行时加载 |
| `Resources/Weapons/*.png` | 与上面枪械一一对应的漫反射贴图 | 可直接作为 Albedo 贴图 |
| `Resources/Characters/Soldier.fbx` | 士兵角色（持枪）模型 | FBX 可直接导入 |
| `Resources/Tex/City/*` | 战后城市场景的漫反射/法线等贴图（城市场景提取自 USDZ） | 贴图可用，场景网格见下方限制 |
| `Art/IncomingUSDZ/Postwar_City_-_Exterior_Scene.usdz` | 战后城市 exterior 场景（地图网格） | **不可直接导入**：内部是 `scene.usdc`（USD 二进制），Unity 2022.3 原生不识别 USDZ/USDC |
| `Art/IncomingUSDZ/Spartan_Armour_MKV_-_Halo_Reach.usdz` | 斯巴达护甲人物模型 | **不可直接导入**，同上 |

## 已知限制与接入步骤

### 1. FBX 贴图重映射（武器包 / 士兵）
- FBX 内部记录的贴图路径是原作者机器的绝对路径（`C:\Users\RGB\...`），导入后材质不会自动绑到旁置的 PNG。
- 在 Unity 编辑器里选中 FBX → Materials 页 → 把对应 PNG 拖到材质 Albedo；材质 shader 统一改为 **URP/Lit**（URP 兼容）。
- 代码侧 `WeaponModels.Build` 仍保留程序化枪模作为回退；FBX 子网格需在编辑器确认子物体名后，再按名挂接到第一/第三人称持枪节点。

### 2. USDZ 地图 / 护甲（必须先离线转换）
二选一：
- **方案 A（推荐）**：在装有 Blender/Unity USD 插件的机器上把 USDZ 导出为 `.fbx`（或 glTF），再放回 `Resources/`；
- **方案 B**：在 CI 工程清单加入 Unity 官方 USD 预览包 `com.unity.formats.usd`，由编辑器导入 USDZ（该包为 preview，需在 2022.3 实测兼容后再保留）。
- 转换完成前，城市地图网格与护甲**不会**出现在场景内，不要在代码里硬引用其网格。

### 3. 材质规范
- 所有导入材质统一转 URP/Lit；PBR 贴图：baseColor→Albedo、metallicRoughness_metal→Metallic、rough→Roughness、normal→Normal。
- 贴图若不带法线/粗糙度，先复用程序化兜底材质，避免紫模/黑模。
