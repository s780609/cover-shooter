#!/usr/bin/env python3
"""把 Noto Sans TC 縮成遊戲用到的字，輸出到 Assets/Resources/Fonts。

網頁版沒有系統字型，沒內嵌到的字會直接消失，所以改了介面文字就要重跑：

    pip install fonttools
    python3 Tools/build_font.py

只檢查現有字型夠不夠用（CI 會跑這個）：

    python3 Tools/build_font.py --check
"""
import re
import sys
import tempfile
import urllib.request
from pathlib import Path

from fontTools import subset
from fontTools.ttLib import TTFont
from fontTools.varLib import instancer

ROOT = Path(__file__).resolve().parent.parent
FONT = ROOT / "Assets/Resources/Fonts/NotoSansTC-Game.ttf"
SOURCE = "https://raw.githubusercontent.com/google/fonts/main/ofl/notosanstc/"
WEIGHT = 700


def used_characters():
    """ASCII 加上 Assets/Scripts 所有字串常值裡的字（不含註解）。"""
    characters = {chr(c) for c in range(0x20, 0x7F)}
    token = re.compile(r'//[^\n]*|/\*.*?\*/|"((?:\\.|[^"\\\n])*)"', re.S)
    for path in (ROOT / "Assets/Scripts").rglob("*.cs"):
        for match in token.finditer(path.read_text(encoding="utf-8")):
            characters.update(c for c in match.group(1) or "" if ord(c) >= 0x20)
    return characters


def check(characters):
    if not FONT.exists():
        sys.exit(f"找不到 {FONT.relative_to(ROOT)}，請執行 python3 Tools/build_font.py")
    missing = sorted(characters - {chr(c) for c in TTFont(FONT).getBestCmap()})
    if missing:
        sys.exit(f"字型缺少這些字：{''.join(missing)}\n請執行 python3 Tools/build_font.py 後一起 commit")
    print(f"字型完整，共 {len(characters)} 個字")


def build(characters):
    FONT.parent.mkdir(parents=True, exist_ok=True)
    with tempfile.TemporaryDirectory() as folder:
        source = Path(folder) / "source.ttf"
        urllib.request.urlretrieve(SOURCE + "NotoSansTC%5Bwght%5D.ttf", source)
        urllib.request.urlretrieve(SOURCE + "OFL.txt", FONT.parent / "OFL.txt")
        # 來源是可變字型，Unity 只會用預設的最細字重，要先固定成粗體
        font = instancer.instantiateVariableFont(TTFont(source), {"wght": WEIGHT})
        options = subset.Options()
        options.layout_features = ["kern", "mark", "ccmp"]
        options.name_IDs = ["*"]
        subsetter = subset.Subsetter(options)
        subsetter.populate(text="".join(characters))
        subsetter.subset(font)
        font.save(FONT)
    print(f"已輸出 {FONT.relative_to(ROOT)}（{FONT.stat().st_size // 1024} KB）")


if __name__ == "__main__":
    text = used_characters()
    if "--check" not in sys.argv:
        build(text)
    check(text)
