# COVEPVP / FPSPVP

## 这是什么
一个 **Three.js 网页 3D 射击游戏** + 一个 **安卓 WebView 壳**，由 GitHub Actions 自动打成 APK。

游戏本体在 `game/`，安卓壳在 `app/`（立项包名 `xin.glmegf.covepvp`）。

## 自动出包
推送到 `main` 或手动运行 `构建 APK` 工作流：
- 产物：`COVEPVP-3.0.56.apk`（Debug 签名，可直接安装）
- 自动发布到本仓库 Release `latest`，官网下载区会自动出现按钮

## 本地看网页版
直接用浏览器打开 `game/index.html`，或访问 https://glmegf-ef.xin/COVEPVP/game/index.html

## 地图
- 海岛前哨（默认）
- 沙漠遗迹（大厅切换，选择会记住）

## 安装注意
Debug 签名安装时手机可能提示「未知来源」，允许即可。
要上架或长期分发，需要用你自己的 keystore 签 release 包。
