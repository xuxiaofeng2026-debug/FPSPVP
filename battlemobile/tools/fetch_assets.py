#!/usr/bin/env python3
"""
CC0 素材抓取脚本（Poly Haven）
--------------------------------
从 https://polyhaven.com 下载 CC0 授权的低模 / 贴图资源，落盘到 Unity 工程的
Assets/Art/Imported/<asset_id>/ 目录，并生成 CREDITS 记录。

用法：
    python3 tools/fetch_assets.py            # 下载全部
    python3 tools/fetch_assets.py --list     # 只看清单
    python3 tools/fetch_assets.py --only service_pistol,fir_tree_01
    python3 tools/fetch_assets.py --res 2k   # 换贴图分辨率（默认 1k，省包体）
"""
import argparse
import hashlib
import json
import os
import sys
import time
import urllib.request
import urllib.error

ROOT = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))
OUT_DIR = os.path.join(ROOT, "Assets", "Resources", "Art", "Imported")
CREDITS = os.path.join(ROOT, "Assets", "Resources", "Art", "CREDITS.md")

API_FILES = "https://api.polyhaven.com/files/{id}"
API_INFO = "https://api.polyhaven.com/info/{id}"
UA = "PUBGLikeMobile-asset-fetcher/1.0"

# id: (类别, 游戏内用途)
ASSETS = {
    # ---- 枪械 / 弹药 ----
    "service_pistol":            ("weapon",  "手枪（P92 位）"),
    "bolt_action_rifle_7_62":    ("weapon",  "栓动步枪（Kar98 位）"),
    "ammo_box":                  ("loot",    "弹药盒（战利品容器）"),
    "medical_box":               ("loot",    "医疗箱（战利品容器）"),
    "stick_grenade":             ("weapon",  "木柄手雷（投掷物）"),
    # ---- 掩体 / 战利品箱 ----
    "old_military_crate":        ("prop",    "军用物资箱"),
    "wooden_military_crate":     ("prop",    "木制军需箱"),
    "wooden_crate_01":           ("prop",    "木箱"),
    "Barrel_01":                 ("prop",    "铁桶"),
    "barrel_03":                 ("prop",    "油桶"),
    "old_tyre":                  ("prop",    "旧轮胎（掩体）"),
    "covered_car":               ("prop",    "盖布汽车（掩体）"),
    "portable_generator":        ("prop",    "便携发电机"),
    "street_lamp_01":            ("prop",    "路灯"),
    "industrial_pastic_container": ("prop",  "工业塑料箱"),
    "hand_truck":                ("prop",    "手推车"),
    # ---- 植被 / 岩石 ----
    # 说明：Poly Haven 的 fir_tree_01(259MB) / island_tree_01(67MB) / coast_rocks_01(55MB)
    # / coast_rocks_02(98MB) / dead_tree_trunk(11MB) / modular_chainlink_fence(16MB) 均为
    # 百万面级摄影测量扫描件，单棵树上百万三角面，移动端无法承载，因此本工程改为
    # 程序化低模植被与岩石（见 Assets/Scripts/World/WorldGenerator.cs），不抓取这些资源。
}


def http_get(url, retries=3, timeout=60):
    last = None
    for i in range(retries):
        try:
            req = urllib.request.Request(url, headers={"User-Agent": UA})
            with urllib.request.urlopen(req, timeout=timeout) as r:
                return r.read()
        except Exception as e:  # noqa
            last = e
            time.sleep(1.5 * (i + 1))
    raise RuntimeError("GET 失败 %s: %s" % (url, last))


def get_json(url):
    return json.loads(http_get(url).decode("utf-8"))


def md5_file(path):
    h = hashlib.md5()
    with open(path, "rb") as f:
        for chunk in iter(lambda: f.read(1 << 20), b""):
            h.update(chunk)
    return h.hexdigest()


def download(url, dest, expect_md5=None, expect_size=None):
    if os.path.exists(dest):
        if expect_md5 and md5_file(dest) == expect_md5:
            return False  # 已存在且校验通过
        if not expect_md5 and (expect_size is None or os.path.getsize(dest) == expect_size):
            return False
    os.makedirs(os.path.dirname(dest), exist_ok=True)
    data = http_get(url)
    tmp = dest + ".part"
    with open(tmp, "wb") as f:
        f.write(data)
    os.replace(tmp, dest)
    return True


def fetch_one(asset_id, res):
    files = get_json(API_FILES.format(id=asset_id))
    if "fbx" not in files:
        print("  [跳过] %s 没有 fbx 版本" % asset_id)
        return None
    res_key = res if res in files["fbx"] else sorted(files["fbx"].keys())[0]
    entry = files["fbx"][res_key]["fbx"]
    folder = os.path.join(OUT_DIR, asset_id)
    os.makedirs(folder, exist_ok=True)

    fbx_name = "%s.fbx" % asset_id
    fbx_path = os.path.join(folder, fbx_name)
    got = download(entry["url"], fbx_path, entry.get("md5"), entry.get("size"))

    tex_count = 0
    for rel_path, meta in (entry.get("include") or {}).items():
        # include 里的相对路径形如 textures/xxx.jpg，原样保留，Unity 导入 FBX 时会自动关联
        rel = rel_path.replace("\\", "/")
        dest = os.path.join(folder, rel)
        if download(meta["url"], dest, meta.get("md5"), meta.get("size")):
            tex_count += 1

    size_mb = os.path.getsize(fbx_path) / (1024 * 1024)
    print("  [%s] %s  fbx=%.2fMB  新贴图=%d" % ("下载" if got or tex_count else "已存在", asset_id, size_mb, tex_count))
    return {"id": asset_id, "folder": folder, "fbx": fbx_path}


def write_credits(records):
    lines = [
        "# 第三方素材来源与授权",
        "",
        "本目录下的模型与贴图全部来自 [Poly Haven](https://polyhaven.com)，授权协议为 **CC0 1.0（公有领域）**，",
        "可自由用于商业与非商业项目，无需署名。以下署名仅为来源追溯与致谢。",
        "",
        "抓取脚本：`tools/fetch_assets.py`（可重复执行，已存在文件不会重复下载）。",
        "",
        "| 素材 ID | 类别 | 游戏内用途 | 作者 | 来源 |",
        "| --- | --- | --- | --- | --- |",
    ]
    for r in records:
        lines.append("| %s | %s | %s | %s | https://polyhaven.com/a/%s |" % (
            r["id"], r["category"], r["usage"], r["author"], r["id"]))
    lines += [
        "",
        "## 未使用第三方素材的部分",
        "",
        "- 角色人形、武器（步枪/冲锋枪/霰弹枪/狙击枪/手枪的程序化版）、运输机、降落伞、手雷弹体、烟雾粒子、",
        "  地形、建筑、树木（备用）、UI 图标、全部音效，均由工程内 C# 代码在运行时程序化生成，无版权限制。",
        "- 未使用任何 PUBG / Krafton 的模型、贴图、动画、音频或代码。",
        "",
    ]
    with open(CREDITS, "w", encoding="utf-8") as f:
        f.write("\n".join(lines))


def main():
    ap = argparse.ArgumentParser()
    ap.add_argument("--list", action="store_true")
    ap.add_argument("--only", default="")
    ap.add_argument("--res", default="1k")
    args = ap.parse_args()

    if args.list:
        for k, (c, u) in ASSETS.items():
            print("%-28s %-8s %s" % (k, c, u))
        return 0

    ids = list(ASSETS.keys())
    if args.only:
        ids = [i.strip() for i in args.only.split(",") if i.strip()]

    print("开始抓取 %d 个 CC0 素材 -> %s" % (len(ids), OUT_DIR))
    records, failed = [], []
    for asset_id in ids:
        if asset_id not in ASSETS:
            print("  [跳过] 未知素材 %s" % asset_id)
            continue
        category, usage = ASSETS[asset_id]
        print("-> %s (%s)" % (asset_id, usage))
        try:
            info = get_json(API_INFO.format(id=asset_id))
            author = ", ".join(list((info.get("authors") or {}).keys())) or "Poly Haven"
            got = fetch_one(asset_id, args.res)
            if got:
                records.append({"id": asset_id, "category": category, "usage": usage,
                                "author": author})
        except Exception as e:  # noqa
            failed.append(asset_id)
            print("  [失败] %s: %s" % (asset_id, e))

    if records:
        write_credits(records)
        print("\n完成：成功 %d 个，失败 %d 个。CREDITS -> %s" % (len(records), len(failed), CREDITS))
    else:
        print("\n没有任何素材下载成功，请检查网络。")
    if failed:
        print("失败清单：", ", ".join(failed))
    return 0 if records else 1


if __name__ == "__main__":
    sys.exit(main())
