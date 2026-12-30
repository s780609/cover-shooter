#!/usr/bin/env python3
"""把角色資料夾裡的 GIF 拆成 Unity 讀得懂的格子圖。

遊戲讀不了 GIF，所以部署前先把每個
Assets/StreamingAssets/Characters/角色/{peek,fire,duck,reload}.gif
轉成 Assets/StreamingAssets/Generated/Characters/角色/ 底下的一張格子圖（PNG）
和一份說明（JSON：幾欄幾列、每格多大、每格停幾秒）。
部署時由 Tools/build_art.py 呼叫；在自己電腦的 Unity 編輯器裡要看 GIF 角色時才需要手動跑。

    python3 Tools/build_characters.py                # 轉換
    python3 Tools/build_characters.py --self-test    # 檢查這支程式本身

需要 Pillow：pip install pillow
"""
import json
import math
import shutil
import sys
import tempfile
from pathlib import Path

from PIL import Image, ImageSequence

ROOT = Path(__file__).resolve().parent.parent
SLOTS = ("peek", "fire", "duck", "reload")
# 手機瀏覽器能安全使用的貼圖大小
SHEET_LIMIT = 2048
MAX_FRAMES = 48
# 每格四周留白，縮放取樣時才不會沾到隔壁那一格
PADDING = 2
DEFAULT_SECONDS = 0.1


def read_frames(path):
    """回傳 [(RGBA 圖, 秒數)]；每一格都是合成後的完整畫面。"""
    frames = []
    with Image.open(path) as gif:
        for frame in ImageSequence.Iterator(gif):
            seconds = frame.info.get("duration", 0) / 1000.0
            frames.append((frame.convert("RGBA"), seconds if seconds > 0 else DEFAULT_SECONDS))
    if not frames:
        raise ValueError(f"{path} 沒有任何畫面")
    return frames


def thin_out(frames):
    """格數太多就每幾格留一格，被拿掉的時間加到留下的那一格。"""
    if len(frames) <= MAX_FRAMES:
        return frames
    step = math.ceil(len(frames) / MAX_FRAMES)
    kept = []
    for start in range(0, len(frames), step):
        group = frames[start:start + step]
        kept.append((group[0][0], sum(seconds for _, seconds in group)))
    return kept


def layout(count, width, height):
    """挑一個欄數，讓每一格縮得最少。回傳 (欄, 列, 縮放)。"""
    best = None
    for columns in range(1, count + 1):
        rows = math.ceil(count / columns)
        scale = min(1.0,
                    (SHEET_LIMIT / columns - 2 * PADDING) / width,
                    (SHEET_LIMIT / rows - 2 * PADDING) / height)
        if best is None or scale > best[2] + 1e-9:
            best = (columns, rows, scale)
    return best


def build_sheet(gif_path, out_folder, slot):
    frames = thin_out(read_frames(gif_path))
    source_width, source_height = frames[0][0].size
    columns, rows, scale = layout(len(frames), source_width, source_height)
    if scale <= 0:
        raise ValueError(f"{gif_path} 太大，放不進 {SHEET_LIMIT}x{SHEET_LIMIT}")
    width = max(1, int(source_width * scale))
    height = max(1, int(source_height * scale))
    cell_width, cell_height = width + 2 * PADDING, height + 2 * PADDING

    sheet = Image.new("RGBA", (columns * cell_width, rows * cell_height), (0, 0, 0, 0))
    for index, (image, _) in enumerate(frames):
        if image.size != (width, height):
            image = image.resize((width, height), Image.LANCZOS)
        sheet.paste(image, ((index % columns) * cell_width + PADDING, (index // columns) * cell_height + PADDING))

    out_folder.mkdir(parents=True, exist_ok=True)
    sheet.save(out_folder / f"{slot}.png")
    info = {
        "columns": columns,
        "rows": rows,
        "count": len(frames),
        "frameWidth": width,
        "frameHeight": height,
        "padding": PADDING,
        "sourceWidth": source_width,
        "sourceHeight": source_height,
        "durations": [round(seconds, 4) for _, seconds in frames],
    }
    (out_folder / f"{slot}.json").write_text(json.dumps(info, indent=2) + "\n", encoding="utf-8")
    return info


def build_all(resources, remove_gifs):
    generated = resources / "Generated"
    if generated.exists():
        shutil.rmtree(generated)
    count = 0
    for folder in sorted((resources / "Characters").iterdir()):
        if not folder.is_dir():
            continue
        for slot in SLOTS:
            gif = folder / f"{slot}.gif"
            if not gif.exists():
                continue
            info = build_sheet(gif, generated / "Characters" / folder.name, slot)
            print(f"{folder.name}/{slot}.gif：{info['count']} 格，"
                  f"每格 {info['frameWidth']}x{info['frameHeight']}，"
                  f"共 {sum(info['durations']):.2f} 秒")
            count += 1
            if remove_gifs:
                gif.unlink()
    print(f"轉換了 {count} 個 GIF")


def self_test():
    with tempfile.TemporaryDirectory() as temp:
        resources = Path(temp)
        folder = resources / "Characters" / "test"
        folder.mkdir(parents=True)
        colors = [(255, 0, 0, 255), (0, 255, 0, 255), (0, 0, 255, 255)]
        frames = []
        for color in colors:
            frame = Image.new("RGBA", (40, 60), (0, 0, 0, 0))
            frame.paste(color, (10, 10, 30, 50))
            frames.append(frame)
        frames[0].save(folder / "reload.gif", save_all=True, append_images=frames[1:],
                       duration=[100, 300, 50], loop=0, disposal=2, transparency=0)
        (folder / "peek.png").write_bytes(b"")

        build_all(resources, remove_gifs=True)

        out = resources / "Generated" / "Characters" / "test"
        info = json.loads((out / "reload.json").read_text(encoding="utf-8"))
        sheet = Image.open(out / "reload.png").convert("RGBA")
        assert info["count"] == 3, info
        assert info["durations"] == [0.1, 0.3, 0.05], info
        assert (info["frameWidth"], info["frameHeight"]) == (40, 60), info
        assert (info["sourceWidth"], info["sourceHeight"]) == (40, 60), info
        assert sheet.size == (info["columns"] * 44, info["rows"] * 64), sheet.size
        for index, color in enumerate(colors):
            x = (index % info["columns"]) * 44 + PADDING
            y = (index // info["columns"]) * 64 + PADDING
            assert sheet.getpixel((x + 20, y + 30)) == color, (index, sheet.getpixel((x + 20, y + 30)))
            assert sheet.getpixel((x + 2, y + 2))[3] == 0, "格子邊緣應該是透明的"
        assert not (folder / "reload.gif").exists(), "--remove-gifs 應該刪掉 GIF"
        assert not (out / "peek.json").exists()

        # 很多格、很大張：要縮到放得進去，時間總和不變
        big = [Image.new("RGBA", (600, 900), (index, 0, 0, 255)) for index in range(100)]
        big[0].save(folder / "duck.gif", save_all=True, append_images=big[1:], duration=20, loop=0)
        build_all(resources, remove_gifs=False)
        info = json.loads((out / "duck.json").read_text(encoding="utf-8"))
        sheet = Image.open(out / "duck.png")
        assert info["count"] <= MAX_FRAMES, info["count"]
        assert abs(sum(info["durations"]) - 2.0) < 0.01, sum(info["durations"])
        assert max(sheet.size) <= SHEET_LIMIT, sheet.size
        assert (folder / "duck.gif").exists()
        assert not (out / "reload.json").exists(), "每次都要先清掉舊的產出"
    print("自我檢查通過")


def main():
    if "--self-test" in sys.argv:
        self_test()
    else:
        build_all(ROOT / "Assets" / "StreamingAssets", "--remove-gifs" in sys.argv)


if __name__ == "__main__":
    main()
