# 将提供的图片中“接近白色”的像素改成透明，保存为新文件
from PIL import Image
import numpy as np
from pathlib import Path

src_path = Path("/mnt/c/Code/unity/Metoprolol/Assets/Resources/Images/atlas_out_noborder_v2_fixed/tile_atlas_noborder_v2_fixed.png")
dst_path = Path("/mnt/c/Code/unity/Metoprolol/Assets/Resources/Images/atlas_out_noborder_v2_fixed/tile_atlas_noborder_v2_fixed_trans.png")

# 读取并转为RGBA
im = Image.open(src_path).convert("RGBA")
arr = np.array(im)

# 设定“接近白色”的阈值（0-255）。阈值越小，越严格。
threshold = 240
# 生成mask：R/G/B 都大于阈值的像素视为“白色区域”
rgb = arr[..., :3]
mask = (rgb >= threshold).all(axis=-1)

# 将这些像素的Alpha设为0（透明）
arr[..., 3][mask] = 0

# 保存结果
out = Image.fromarray(arr, mode="RGBA")
out.save(dst_path)

dst_path.as_posix()
