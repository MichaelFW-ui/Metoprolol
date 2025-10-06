import argparse
import json
import math
import os
from collections import OrderedDict, defaultdict
from typing import Dict, List, Tuple

from PIL import Image

DEFAULT_OUT_DIR = "atlas_out_attachment"
DEFAULT_ATLAS_NAME = "tile_atlas_attatchment.png"
DEFAULT_META_NAME = "tile_atlas_attachment_uv.json"


def load_meta(path: str) -> OrderedDict:
    with open(path, "r", encoding="utf-8") as f:
        return json.load(f, object_pairs_hook=OrderedDict)


def extract_tiles(atlas: Image.Image, meta: Dict[str, Dict[str, float]]) -> Tuple[Dict[str, Image.Image], List[Tuple[str, int, int, int, int]]]:
    width, height = atlas.size
    tiles = {}
    placements = []
    for code, uv in meta.items():
        x = int(round(uv["u"] * width))
        y = int(round(uv["v"] * height))
        w = int(round(uv["su"] * width))
        h = int(round(uv["sv"] * height))

        # Clamp 范围避免越界
        x = max(0, min(x, width - 1))
        y = max(0, min(y, height - 1))
        w = max(1, min(w, width - x))
        h = max(1, min(h, height - y))

        tile = atlas.crop((x, y, x + w, y + h))
        tiles[code] = tile
        placements.append((code, x, y, w, h))
    return tiles, placements


def infer_layout(placements: List[Tuple[str, int, int, int, int]]) -> Tuple[int, int]:
    if not placements:
        return 12, 4

    rows = defaultdict(list)
    for code, x, y, w, h in placements:
        rows[y].append((x, w, h))

    max_cols = max(len(col) for col in rows.values())
    if max_cols == 0:
        max_cols = len(placements)

    padding_candidates = []
    for cols in rows.values():
        cols.sort()
        if len(cols) <= 1:
            continue
        for (x0, w0, _), (x1, _, _) in zip(cols[:-1], cols[1:]):
            cell_w = x1 - x0
            if cell_w <= 0:
                continue
            padding = max(0, round((cell_w - w0) / 2))
            padding_candidates.append(padding)

    if padding_candidates:
        padding = int(round(sum(padding_candidates) / len(padding_candidates)))
    else:
        padding = 4

    return max_cols or 12, padding


def pack_grid(images: Dict[str, Image.Image], order: List[str], cols: int, padding: int, pow2: bool) -> Tuple[Image.Image, Dict[str, Dict[str, float]]]:
    if cols <= 0:
        raise ValueError("列数必须大于 0")

    wmax = max(im.width for im in images.values())
    hmax = max(im.height for im in images.values())
    cell_w = wmax + padding * 2
    cell_h = hmax + padding * 2
    rows = math.ceil(len(order) / cols)
    atlas_w = cols * cell_w
    atlas_h = rows * cell_h

    if pow2:
        def np2(x: int) -> int:
            v = 1
            while v < x:
                v <<= 1
            return v
        atlas_w = np2(atlas_w)
        atlas_h = np2(atlas_h)

    atlas = Image.new("RGBA", (atlas_w, atlas_h), (0, 0, 0, 0))
    meta = {}

    for idx, code in enumerate(order):
        im = images[code]
        r, c = divmod(idx, cols)
        x = c * cell_w + padding
        y = r * cell_h + padding
        atlas.paste(im, (x, y))

        u = x / atlas_w
        v = y / atlas_h
        su = im.width / atlas_w
        sv = im.height / atlas_h
        meta[code] = {"u": u, "v": v, "su": su, "sv": sv}

    return atlas, meta


def ensure_size_consistency(images: Dict[str, Image.Image]) -> Tuple[int, int]:
    widths = {im.width for im in images.values()}
    heights = {im.height for im in images.values()}
    if len(heights) != 1:
        raise ValueError("现有牌高度不一致，无法推断目标高度")
    target_h = heights.pop()
    target_w = max(widths)
    return target_w, target_h


def trim_transparent_border(image: Image.Image) -> Image.Image:
    if image.mode != "RGBA":
        image = image.convert("RGBA")
    alpha = image.split()[-1]
    bbox = alpha.getbbox()
    if bbox is None:
        raise ValueError("追加的图片完全透明，无法裁剪")
    return image.crop(bbox)


def resize_to_match(image: Image.Image, target_w: int, target_h: int) -> Image.Image:
    if image.mode != "RGBA":
        image = image.convert("RGBA")
    return image.resize((target_w, target_h), Image.LANCZOS)


def main():
    parser = argparse.ArgumentParser(description="在现有牌面图集中追加新图片")
    parser.add_argument("new_image", help="需要追加的图片路径")
    parser.add_argument("code", help="新图片对应的代号（例如 back、joker 等）")
    parser.add_argument("--atlas", default=os.path.join("atlas_out", "tile_atlas.png"), help="现有图集路径")
    parser.add_argument("--meta", default=os.path.join("atlas_out", "tile_atlas_uv.json"), help="现有图集 UV 信息路径")
    parser.add_argument("--out-dir", default=DEFAULT_OUT_DIR, help="输出目录")
    parser.add_argument("--cols", type=int, default=None, help="自定义布局列数（缺省时自动推断）")
    parser.add_argument("--padding", type=int, default=None, help="自定义单元格 padding（缺省时自动推断）")
    parser.add_argument("--no-pow2", action="store_true", help="关闭输出尺寸自动补齐 2 次幂")
    args = parser.parse_args()

    if not os.path.exists(args.atlas):
        raise SystemExit(f"找不到现有图集：{args.atlas}")
    if not os.path.exists(args.meta):
        raise SystemExit(f"找不到现有 UV 文件：{args.meta}")
    if not os.path.exists(args.new_image):
        raise SystemExit(f"找不到追加图片：{args.new_image}")

    atlas = Image.open(args.atlas).convert("RGBA")
    meta = load_meta(args.meta)

    if args.code in meta:
        raise SystemExit(f"代号 {args.code} 已存在，请使用新的代号")

    tiles, placements = extract_tiles(atlas, meta)

    try:
        target_w, target_h = ensure_size_consistency(tiles)
    except ValueError:
        raise SystemExit("原始图集的牌尺寸不统一，无法自动处理")

    new_tile_raw = Image.open(args.new_image).convert("RGBA")
    trimmed_tile = trim_transparent_border(new_tile_raw)
    new_tile = resize_to_match(trimmed_tile, target_w, target_h)

    tiles[args.code] = new_tile

    order = list(meta.keys()) + [args.code]

    cols = args.cols
    padding = args.padding
    if cols is None or padding is None:
        inferred_cols, inferred_padding = infer_layout(placements)
        cols = cols or inferred_cols
        padding = padding if padding is not None else inferred_padding

    os.makedirs(args.out_dir, exist_ok=True)

    atlas_out, meta_out = pack_grid(tiles, order, cols=cols, padding=padding, pow2=not args.no_pow2)

    atlas_path = os.path.join(args.out_dir, DEFAULT_ATLAS_NAME)
    meta_path = os.path.join(args.out_dir, DEFAULT_META_NAME)

    atlas_out.save(atlas_path)
    with open(meta_path, "w", encoding="utf-8") as f:
        json.dump(meta_out, f, ensure_ascii=False, indent=2)

    print(f"[OK] 输出图集: {atlas_path}")
    print(f"[OK] 输出 UV : {meta_path}")


if __name__ == "__main__":
    main()

r"""
python .\PythonScripts\attach_tile.py  --atlas Resources\Images\atlas_out\tile_atlas.png --meta Resources\Images\atlas_out\tile_atlas_uv.json --out-dir Resources\Images\atlas_out_attachment C:\Users\Michael\Downloads\牌背.png 0z
"""