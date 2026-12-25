# COVEPVP 自动打包教程（大白话版）

## 这是干什么的

你在 GitHub 上一推送代码，云端就自动用 Unity 把游戏打成 APK；
打版本标签（v1.0.0）时，还会自动把 APK 发到 Releases，
COVEPVP 官网下载区会自动显示这个安装包，不用你手动传。

## 第一步：建仓库

在 GitHub 新建一个 **public** 仓库，名字就叫 `FPSPVP`
（不要勾选 README、.gitignore、license，保持空仓库）。

> 如果你想用别的名字也行，记住仓库名，后面官网下载区要对应改。

## 第二步：把 Unity 工程传上去

把你电脑上的 Unity 游戏工程整个传进这个仓库根目录，
保证仓库里能看到 `Assets`、`ProjectSettings`、`Packages` 这三个文件夹。

- 工程在根目录：什么都不用改。
- 工程在子文件夹（比如 `COVEPVP/`）：
  打开 `.github/workflows/build-apk.yml`，把 `projectPath: .`
  改成 `projectPath: COVEPVP`。

## 第三步：放工作流文件

把这个文件夹里的 `.github` 整个复制到仓库根目录，
最终结构必须是：

```
FPSPVP/
├── Assets/
├── ProjectSettings/
├── Packages/
└── .github/
    └── workflows/
        └── build-apk.yml
```

提交并推送。

## 第四步：确认三个秘密

仓库 → Settings → Secrets and variables → Actions，确认有：

- `UNITY_LICENSE`：`.ulf` 文件全文（你已经搞好了）
- `UNITY_EMAIL`：Unity 邮箱
- `UNITY_PASSWORD`：Unity 密码（只用字母数字）

## 第五步：看打包结果

推送后去仓库的 **Actions** 页，等「构建 COVEPVP APK」跑完（第一次可能 10–30 分钟）。

- 成功：点进这次运行，在 Artifacts 里下载 `COVEPVP-APK`。
- 失败：点红色的步骤看报错，最常见是许可证没生效或工程路径不对。

## 第六步：发布正式版本（让官网自动上架）

打包成功后，在仓库里打一个版本标签：

```bash
git tag v1.0.0
git push origin v1.0.0
```

云端会自动把 APK 发到 Releases。
官网 `glmegf-ef.xin/COVEPVP` 的下载区读的就是这个仓库的 Release，
约 1 分钟后刷新就能看到下载按钮。

## 关于签名

- 不配签名：用 Unity 默认调试签名，手机上可以直接安装，适合内测。
- 要正式签名：先在 Unity 里生成 keystore，把它转成 Base64，
  再在 Secrets 里加 `ANDROID_KEYSTORE_BASE64`、`ANDROID_KEYSTORE_PASS`、
  `ANDROID_KEYALIAS_NAME`、`ANDROID_KEYALIAS_PASS`，
  然后把 yml 里被注释的 4 行打开。

## 常见问题

1. **许可证报错**：确认 `UNITY_LICENSE` 是整段 `.ulf` 内容、没有多余空格；
   电脑上 Unity Hub 已退出登录（释放个人席位）。
2. **找不到 APK**：看日志里的输出路径，确认 `projectPath` 对不对。
3. **官网没出现下载按钮**：必须是 Release 里上传了 `.apk` 附件，
   且仓库名是 `FPSPVP`（改名了就改官网 `index.html` 里的 `REPO`）。
