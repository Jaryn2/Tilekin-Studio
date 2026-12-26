"""Run with Pillow on an Exchange folder from ReleaseCheck.Run."""
import itertools
import json
from pathlib import Path
import struct
import sys
import xml.etree.ElementTree as ET
from PIL import Image


def check(root):
    data = json.loads((root / "Atlas.json").read_text())
    n, gap, ticks = (data[k] for k in ("tileSize", "spacing", "timeline"))
    assert len(data["masks"]) == 64 and len(data["sample"]) == 108
    atlas = Image.open(root / "Atlas.png").convert("RGBA")
    assert atlas.size == tuple(data[k] * (n + gap) - gap for k in ("columns", "rows"))
    frames = []
    for frame in range(data["frames"]):
        sheet = Image.new("RGBA", (8*n, 8*n))
        for cell in range(64):
            x, y = cell % 8, cell // 8
            left, top = x * (n + gap), (y + frame*8) * (n + gap)
            piece = Image.open(root / "Tiles" / f"Tile-{cell:02}-{frame:02}.png").convert("RGBA")
            assert atlas.crop((left, top, left+n, top+n)).tobytes() == piece.tobytes()
            sheet.paste(piece, (x*n, y*n))
        frames.append(sheet.tobytes())
    tsx = ET.parse(root / "Terrain.tsx").getroot()
    assert len(tsx.findall("tile")) == 64
    for tile in tsx.findall("tile"):
        cell = int(tile.get("id"))
        assert [int(f.get("tileid")) for f in tile.find("animation")] == [cell + 64*i for i in ticks]
    godot = (root / "Terrain.tres").read_text()
    assert 'path="Atlas.png"' in godot and godot.count("/0 = 0") == data["frames"] * 64
    with Image.open(root / "Motion.gif") as gif:
        assert gif.size == (n, n)
        duration = 0
        for i in range(gif.n_frames):
            gif.seek(i)
            gif.load()
            duration += gif.info["duration"]
        assert abs(duration - 1000 * len(ticks) / data["fps"]) <= 10 * len(ticks)
    raw = (root / "Terrain.aseprite").read_bytes()
    size, magic, count, w, h, depth = struct.unpack_from("<I5H", raw)
    assert (size, magic, w, h, depth) == (len(raw), 0xa5e0, 8*n, 8*n, 32)
    groups = [(k, len(list(v))) for k, v in itertools.groupby(ticks)]
    assert count == len(groups)
    pos = 128
    for k, hold in groups:
        length, tag, chunks, ms = struct.unpack_from("<I3H", raw, pos)
        assert tag == 0xf1fa and abs(ms - 1000*hold / data["fps"]) <= 1
        cursor = pos + 16
        found = False
        for _ in range(chunks):
            span, kind = struct.unpack_from("<IH", raw, cursor)
            if kind == 0x2005:
                assert raw[cursor+26:cursor+span] == frames[k]
                found = True
            cursor += span
        pos += length
        assert cursor == pos and found
    assert pos == len(raw)
    print("Exchange verified", root.name, len(frames)*64, "tiles,", count, "Aseprite cels")


if __name__ == "__main__":
    for arg in sys.argv[1:]:
        check(Path(arg))
