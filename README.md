# FPSPVP · COVEPVP 游戏仓库

当前游戏是 **Three.js 网页 3D 射击游戏**（`game/index.html` + `three.min.js`），
不是 Unity 工程，所以之前的 Unity 打包工作流不适用，已替换为 JS 语法检查。

## 目录
- `game/` 网页游戏源码（可直接用浏览器打开）
- `CI使用说明.md` 旧的 Unity 打包说明（仅当以后改用 Unity 工程时参考）

## 官网
https://glmegf-ef.xin/COVEPVP
- 试玩：`/COVEPVP/game/index.html`
- 地图资源：`/COVEPVP/assets/maps/`

## 打包成 APK（待接入）
网页版要变成安卓安装包，需要套一层 WebView 壳（Capacitor / Cordova），
或继续用现有 APK 的 WebView 容器把 `game/` 打包进去。需要时我再补。

## 地图
- 海岛前哨（默认）
- 沙漠遗迹（`?map=desert` 或大厅切换）
