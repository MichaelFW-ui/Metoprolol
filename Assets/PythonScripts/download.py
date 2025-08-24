import os, math, json, time, hashlib
import requests
from io import BytesIO
from PIL import Image

BASE = "https://wiki.lingshangkaihua.com/mediawiki/images"
OUT_DIR_RAW = "tiles_raw"
OUT_DIR = "atlas_out"
ATLAS_IMG = os.path.join(OUT_DIR, "tile_atlas.png")
ATLAS_META = os.path.join(OUT_DIR, "tile_atlas_uv.json")

# 全部牌面代号：0-9m/p/s + 1-7z
SUITS = ['m', 'p', 's']
CODES = [f"{n}{s}" for s in SUITS for n in range(0, 10)] + [f"{i}z" for i in range(1, 8)]
# => 30 + 7 = 37 张

HEADERS = {"User-Agent": "TileAtlasBuilder/1.0"}
os.makedirs(OUT_DIR_RAW, exist_ok=True)
os.makedirs(OUT_DIR, exist_ok=True)

def mediawiki_md5_path(filename: str):
    """返回 (md5[0], md5[:2])"""
    h = hashlib.md5(filename.encode('utf-8')).hexdigest()
    return h[0], h[:2]

def build_direct_url(code: str):
    """根据 MediaWiki 分片算法拼直链"""
    filename = f"{code}.png"
    a, ab = mediawiki_md5_path(filename)
    return f"{BASE}/{a}/{ab}/{filename}"

def download_png(code: str) -> Image.Image:
    url = build_direct_url(code)
    r = requests.get(url, headers=HEADERS, timeout=15, verify=False)
    if r.status_code != 200 or not r.headers.get("Content-Type", "").startswith("image/"):
        raise RuntimeError(f"HTTP {r.status_code} for {code} at {url}")
    return Image.open(BytesIO(r.content)).convert("RGBA")

def safe_download_all():
    images = {}
    for i, code in enumerate(CODES, 1):
        out_path = os.path.join(OUT_DIR_RAW, f"{code}.png")
        if os.path.exists(out_path):
            img = Image.open(out_path).convert("RGBA")
            images[code] = img
            print(f"[SKIP] {code} (cached)")
            continue
        try:
            print(f"[{i}/{len(CODES)}] downloading {code} -> {build_direct_url(code)}")
            img = download_png(code)
            img.save(out_path)
            images[code] = img
            time.sleep(0.2)
        except Exception as e:
            print(f"[WARN] {code} failed: {e}")
    if not images:
        raise SystemExit("No images downloaded.")
    return images

def uniform_height(images: dict, target_h=None):
    """统一高度；不失真缩放到相同高度（默认取最大高度）"""
    H = target_h or max(im.height for im in images.values())
    out = {}
    for k, im in images.items():
        scale = H / im.height
        W = int(round(im.width * scale))
        out[k] = im.resize((W, H), Image.LANCZOS)
    return out

def pack_grid(images: dict, order: list, cols=12, padding=4, pow2=True):
    """把图按固定顺序排入网格；记录每张的归一化 uv 矩形"""
    wmax = max(im.width for im in images.values())
    hmax = max(im.height for im in images.values())
    cell_w, cell_h = wmax + padding*2, hmax + padding*2
    rows = math.ceil(len(order) / cols)
    atlas_w, atlas_h = cols*cell_w, rows*cell_h

    if pow2:
        def np2(x):
            v = 1
            while v < x: v <<= 1
            return v
        atlas_w, atlas_h = np2(atlas_w), np2(atlas_h)

    atlas = Image.new("RGBA", (atlas_w, atlas_h), (0, 0, 0, 0))
    meta = {}

    for idx, code in enumerate(order):
        im = images[code]
        r, c = divmod(idx, cols)
        x = c*cell_w + padding
        y = r*cell_h + padding
        atlas.paste(im, (x, y))

        # 归一化 UV（基于像素 / atlas 尺寸）
        u = x / atlas_w
        v = y / atlas_h
        su = im.width  / atlas_w
        sv = im.height / atlas_h
        meta[code] = {"u": u, "v": v, "su": su, "sv": sv}

    return atlas, meta

def main():
    imgs = safe_download_all()
    # 统一高度（不指定就取原图最高值；你也可以固定到 256/512 之类）
    uni = uniform_height(imgs, target_h=None)
    atlas, meta = pack_grid(uni, order=CODES, cols=12, padding=4, pow2=True)

    atlas.save(ATLAS_IMG)
    with open(ATLAS_META, "w", encoding="utf-8") as f:
        json.dump(meta, f, ensure_ascii=False, indent=2)

    print(f"[OK] Atlas saved: {ATLAS_IMG}")
    print(f"[OK] Meta  saved: {ATLAS_META}")

if __name__ == "__main__":
    main()
