import os, math, json, time, hashlib, warnings
import requests
from io import BytesIO
from PIL import Image, ImageDraw

# ========= 基本配置 =========
BASE = "https://wiki.lingshangkaihua.com/mediawiki/images"

# 新的输出目录（与之前不同）
OUT_RAW = "tiles_raw_noborder_v2_fixed"
OUT_DIR = "atlas_out_noborder_v2_fixed"
ATLAS_IMG = os.path.join(OUT_DIR, "tile_atlas_noborder_v2_fixed.png")
ATLAS_META = os.path.join(OUT_DIR, "tile_atlas_noborder_v2_fixed_uv.json")

# 需要的全部牌面
SUITS = ['m', 'p', 's']
CODES = [f"{n}{s}" for s in SUITS for n in range(0, 10)] + [f"{i}z" for i in range(1, 8)]

HEADERS = {"User-Agent": "TileAtlasBuilder/1.3"}
SKIP_SSL_VERIFY = True      # 证书问题就保持 True
DELAY_BETWEEN = 0.12

# 固定裁剪参数（你指定的）
CROP_W, CROP_H = 257, 347   # 保留大小
BOTTOM_OFFSET = 7           # 距离底边 7 像素
RADIUS = 40                 # 四角圆角半径，角处涂白

# 图集参数
COLS = 12
PADDING = 4
FORCE_POW2 = True
UNIFY_HEIGHT = None         # None=保持最大高度；也可填 256/512

# ========= 初始化 =========
os.makedirs(OUT_RAW, exist_ok=True)
os.makedirs(OUT_DIR, exist_ok=True)

if SKIP_SSL_VERIFY:
    warnings.filterwarnings("ignore", message=".*InsecureRequestWarning.*")
    import urllib3
    urllib3.disable_warnings(urllib3.exceptions.InsecureRequestWarning)

# ========= MediaWiki 直链 =========
def mediawiki_md5_path(filename: str):
    h = hashlib.md5(filename.encode('utf-8')).hexdigest()
    return h[0], h[:2]

def build_direct_url(code: str):
    filename = f"{code}.png"
    a, ab = mediawiki_md5_path(filename)
    return f"{BASE}/{a}/{ab}/{filename}"

def download_png(code: str) -> Image.Image:
    url = build_direct_url(code)
    r = requests.get(url, headers=HEADERS, timeout=15, verify=not SKIP_SSL_VERIFY)
    if r.status_code != 200 or not r.headers.get("Content-Type","").startswith("image/"):
        raise RuntimeError(f"HTTP {r.status_code} for {code} at {url}")
    return Image.open(BytesIO(r.content)).convert("RGBA")

def safe_download_all():
    images = {}
    for i, code in enumerate(CODES, 1):
        try:
            print(f"[{i}/{len(CODES)}] {code} -> {build_direct_url(code)}")
            im = download_png(code)
            images[code] = im
            time.sleep(DELAY_BETWEEN)
        except Exception as e:
            print(f"[WARN] {code} failed: {e}")
    if not images:
        raise SystemExit("No images downloaded.")
    return images

# ========= 固定裁剪 + 圆角涂白 =========
def crop_fixed_with_round_white(im: Image.Image) -> Image.Image:
    W, H = im.size

    # 计算裁剪框：水平居中；底边距整图底部 7px
    x0 = max(0, (W - CROP_W) // 2)
    y1 = H - BOTTOM_OFFSET
    y0 = y1 - CROP_H
    if y0 < 0:          # 若原图太矮，向上对齐
        y0 = 0
        y1 = CROP_H
    if y1 > H:          # 安全钳制
        y1 = H
        y0 = max(0, H - CROP_H)

    # 裁剪
    crop = im.crop((x0, y0, x0 + CROP_W, y0 + CROP_H))

    # 生成圆角遮罩：圆角内保留原图，圆角外涂白
    mask = Image.new("L", (CROP_W, CROP_H), 0)
    draw = ImageDraw.Draw(mask)
    draw.rounded_rectangle((0, 0, CROP_W, CROP_H), radius=RADIUS, fill=255)

    white_bg = Image.new("RGBA", (CROP_W, CROP_H), (245, 246, 247, 255))
    # 用 mask 把原图“扣进”白底：mask=255 取原图，否则取白色
    result = Image.composite(crop, white_bg, mask)

    return result

# ========= 统一高度 & 打包 =========
def build_uniform(images: dict, target_h=None):
    if target_h is None:
        target_h = max(im.height for im in images.values())
    out = {}
    for k, im in images.items():
        scale = target_h / im.height
        new_w = int(round(im.width * scale))
        out[k] = im.resize((new_w, target_h), Image.LANCZOS)
    return out

def pack_grid(images: dict, order: list, cols=12, padding=4, pow2=True):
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

    atlas = Image.new("RGBA", (atlas_w, atlas_h), (0,0,0,0))
    meta = {}

    for idx, code in enumerate(order):
        im = images[code]
        r, c = divmod(idx, cols)
        x = c*cell_w + padding
        y = r*cell_h + padding
        atlas.paste(im, (x, y))

        # 归一化 UV
        u = x / atlas_w
        v = y / atlas_h
        su = im.width  / atlas_w
        sv = im.height / atlas_h
        meta[code] = {"u": u, "v": v, "su": su, "sv": sv}

    return atlas, meta

def main():
    imgs = safe_download_all()

    # 按固定规则裁剪 + 圆角涂白
    processed = {}
    for code, im in imgs.items():
        out = crop_fixed_with_round_white(im)
        processed[code] = out
        out.save(os.path.join(OUT_RAW, f"{code}.png"))

    # 统一高度（可选）
    uni = build_uniform(processed, target_h=UNIFY_HEIGHT)

    # 打包图集 + UV
    atlas, meta = pack_grid(uni, order=CODES, cols=COLS, padding=PADDING, pow2=FORCE_POW2)
    atlas.save(ATLAS_IMG)
    with open(ATLAS_META, "w", encoding="utf-8") as f:
        json.dump(meta, f, ensure_ascii=False, indent=2)

    print(f"[OK] Singles(fixed crop): {OUT_RAW}/<code>.png")
    print(f"[OK] Atlas: {ATLAS_IMG}")
    print(f"[OK] Meta : {ATLAS_META}")

if __name__ == "__main__":
    main()
