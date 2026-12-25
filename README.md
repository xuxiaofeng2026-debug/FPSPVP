# COVEPVP / FPSPVP

安卓安装包，两种实现并存：

## 1) `unity/` —— Unity 原生版（当前主线）
- Unity **2022.3.22f1** 工程，纯 C# 程序化生成场景（无美术资源依赖）
- 74×74 外场，两张地图：海岛前哨 / 沙漠遗迹
- 触屏操作：左半屏摇杆、右半屏转向、右下开火/跳跃/换弹/下蹲
- 射击命中判定、敌人 AI、血条护甲、计时、击杀统计、**震动反馈**（可开关）
- GitHub Actions 自动出包：`构建 Unity APK` 工作流 → Release `latest` 里的 `COVEPVP-unity-3.1.0.apk`

## 2) `game/` + `app/` —— 网页版 WebView 壳（备用）
Three.js 网页游戏 + 安卓 WebView 壳，见 `game/index.html`。

## 构建
推送到 main（改到 `unity/**` 时触发），或手动 Run workflow。
需要 Secrets：`UNITY_LICENSE`（Unity 个人版 .ulf 全文）、`UNITY_EMAIL`、`UNITY_PASSWORD`。

## 地图
| id | 名称 | 特点 |
|---|---|---|
| island | 海岛前哨 | 建筑群 + 金属掩体，中近距离 |
| desert | 沙漠遗迹 | 土坯建筑 + 中央高塔，远距离 |

## 官网
https://glmegf-ef.xin/COVEPVP
