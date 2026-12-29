#!/usr/bin/env python3
"""檢查 Assets/StreamingAssets/Themes/casino 裡的圖：大小、夠不夠亮、背景的牆地交界在哪。

    python3 Tools/theme_check.py            只印報告
    python3 Tools/theme_check.py --write    順便把量到的交界位置寫進 theme.json

遊戲會照 theme.json 的 horizon / horizonPortrait 把背景的交界對到敵人走出來的地方，
所以背景圖換了以後要重跑一次 --write。
"""
import json
import re
import sys
from pathlib import Path

from PIL import Image

ROOT = Path(__file__).resolve().parent.parent
FOLDER = ROOT / "Assets" / "StreamingAssets" / "Themes" / "casino"
BACKGROUNDS = {"background": "horizon", "background_portrait": "horizonPortrait"}
# 低於這個亮度的圖，在很暗的賭場地板上會看不清楚
DARK = 40


def luminance(pixel):
    return 0.2126 * pixel[0] + 0.7152 * pixel[1] + 0.0722 * pixel[2]


def horizon(image):
    """最強的一條橫向明暗交界，回傳它在圖由上往下的比例。"""
    rgb = image.convert("RGB")
    width, height = rgb.size
    rows = [sum(luminance(rgb.getpixel((x, y))) for x in range(0, width, 16)) for y in range(height)]
    # 最上面和最下面一成通常是天花板和邊框，不算
    best = max(range(height // 10, height * 9 // 10), key=lambda y: abs(rows[y + 2] - rows[y - 2]))
    return round(best / height, 3)


def sizes_from_docs():
    """docs/assets.md 的表格：檔名 → (寬, 高)。"""
    result = {}
    for line in (ROOT / "docs" / "assets.md").read_text(encoding="utf-8").splitlines():
        match = re.match(r"\| `([\w]+)\.png`.*?\| (\d+) × (\d+) \|", line)
        if match:
            result.setdefault(match.group(1), (int(match.group(2)), int(match.group(3))))
    for stage in range(4):
        result.setdefault(f"cover_{stage}", (1340, 400))
    return result


def main():
    wanted = sizes_from_docs()
    settings = {}
    for path in sorted(FOLDER.glob("*.png")):
        image = Image.open(path)
        notes = []
        if path.stem in wanted and image.size != wanted[path.stem]:
            notes.append(f"大小應該是 {wanted[path.stem][0]}x{wanted[path.stem][1]}")
        if path.stem in BACKGROUNDS:
            settings[BACKGROUNDS[path.stem]] = horizon(image)
            notes.append(f"牆地交界在由上往下 {settings[BACKGROUNDS[path.stem]]:.0%}")
        else:
            rgba = image.convert("RGBA")
            solid = [p for p in rgba.get_flattened_data() if p[3] > 200]
            mean = sum(luminance(p) for p in solid) / max(1, len(solid))
            bright = sum(1 for p in solid if luminance(p) > 90) / max(1, len(solid))
            notes.append(f"平均亮度 {mean:.0f}，亮的部分 {bright:.0%}")
            if mean < DARK:
                notes.append("太暗")
        print(f"{path.name:26s} {image.width}x{image.height}  " + "；".join(notes))

    if "--write" in sys.argv and settings:
        target = FOLDER / "theme.json"
        current = json.loads(target.read_text(encoding="utf-8")) if target.exists() else {}
        current.update(settings)
        target.write_text(json.dumps(current, indent=2) + "\n", encoding="utf-8")
        print(f"已寫入 {target.relative_to(ROOT)}：{current}")


if __name__ == "__main__":
    main()
