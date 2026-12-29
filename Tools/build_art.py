#!/usr/bin/env python3
"""把可以抽換的圖片和設定檔放到建置好的遊戲旁邊。

圖片不打包進遊戲：Assets/StreamingAssets 裡的 PNG 和 JSON 原樣放在網站的
StreamingAssets 資料夾，遊戲開場時才下載。所以只換圖的時候不用重新建置 Unity，
把這個資料夾換掉就上線了。

    python3 Tools/build_art.py 建置輸出的資料夾（裡面有 index.html）

做三件事：
1. 把角色的 GIF 轉成格子圖（Tools/build_characters.py）
2. 把 PNG 和 JSON 複製過去，GIF 原檔不放
3. 產生 art.json：檔案清單、現在用哪個角色（別的角色的圖遊戲不會下載）和版本代號。瀏覽器沒辦法列出資料夾，遊戲靠這份清單知道有哪些圖；
   版本代號會接在圖片網址後面，圖一換代號就變，瀏覽器才不會拿到舊圖。
"""
import hashlib
import json
import re
import shutil
import sys
from pathlib import Path

import build_characters

ROOT = Path(__file__).resolve().parent.parent
SOURCE = ROOT / "Assets" / "StreamingAssets"
MANIFEST = "art.json"
KEEP = (".png", ".json")
# 檔名會直接變成網址，只收不用跳脫的字
SAFE = re.compile(r"^[A-Za-z0-9_\-./]+$")


def collect(source):
    """回傳 [(相對路徑, 檔案)]，照路徑排序。"""
    found = []
    for path in sorted(source.rglob("*")):
        relative = path.relative_to(source).as_posix()
        if not path.is_file() or path.suffix.lower() not in KEEP or relative == MANIFEST:
            continue
        if not SAFE.match(relative):
            raise SystemExit(f"檔名只能用英文、數字、底線和連字號：{relative}")
        found.append((relative, path))
    return found


def publish(source, player):
    target = player / "StreamingAssets"
    if target.exists():
        shutil.rmtree(target)
    digest = hashlib.sha256()
    files = []
    for relative, path in collect(source):
        out = target / relative
        out.parent.mkdir(parents=True, exist_ok=True)
        shutil.copyfile(path, out)
        digest.update(relative.encode("utf-8"))
        digest.update(path.read_bytes())
        files.append(relative)
    target.mkdir(parents=True, exist_ok=True)
    choice = source / "character.json"
    character = json.loads(choice.read_text(encoding="utf-8-sig")).get("use", "") if choice.exists() else ""
    manifest = {"version": digest.hexdigest()[:12], "character": character, "files": files}
    (target / MANIFEST).write_text(json.dumps(manifest, indent=1) + "\n", encoding="utf-8")
    return manifest


def main():
    if len(sys.argv) != 2:
        raise SystemExit(__doc__)
    player = Path(sys.argv[1])
    if not (player / "index.html").exists():
        raise SystemExit(f"{player} 裡沒有 index.html，不是建置好的遊戲")
    build_characters.build_all(SOURCE, remove_gifs=False)
    manifest = publish(SOURCE, player)
    size = sum((player / "StreamingAssets" / name).stat().st_size for name in manifest["files"])
    print(f"放了 {len(manifest['files'])} 個檔案，共 {size / 1024 / 1024:.1f} MB，版本 {manifest['version']}")


if __name__ == "__main__":
    main()
