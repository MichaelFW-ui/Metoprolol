# TileMesh.prefab 制作流程笔记

## 1. 素材 → 图集 (Atlas)
- 使用 `download2.py` 脚本：
  - 固定裁切：257×347，底边距 7px，四角白底圆角 r=40。
  - 输出：
    - `tile_atlas_noborder_v2_fixed.png` （图集）
    - `tile_atlas_noborder_v2_fixed_uv.json` （UV 索引表）
- 合图参数推荐：
  - `cols=12`，`padding=8~16`，`pow2=true`。

---

## 2. Unity 贴图导入设置
**Atlas Import Settings**
- Wrap Mode = **Clamp**
- Generate Mip Maps = **On**
- Filter = **Trilinear**
- Compression = **None**（测试阶段）

---

## 3. 牌身材质 (Body)
- Shader: `Mahjong/BodyBandUnlitURP` (自定义 URP Unlit)
- 逻辑：
  - 背面整块 = `_BackColor`
  - 侧面：从背面向内 `_SideFill` 深度 = `_BackColor`  
    → 再用 `_Blend` 过渡到 `_SideColor`
  - 正面 ≈ `_SideColor`（被 FrontQuad 覆盖）
- 关键参数：
  - `_FrontDirOS`：模型正面方向 (常见 `(0,0,1)`)
  - `_HalfThick`：牌厚一半（米）
  - `_SideFill`：背色延伸深度（米）
  - `_Blend`：过渡宽度（米）
  - `_FaceThresh`：正/背识别阈值
  - `_SideEdge1/_SideEdge2`：侧面软判定

测试中并不好用。调参出结果就行了。累了。
---

## 4. 牌面材质 (Front)
- 材质：`Mat_TileFront` → **URP/Lit / Opaque**
- Base Map = tile_atlas_noborder_v2_fixed.png
- 运行时通过 **MaterialPropertyBlock** 修改 `_BaseMap_ST`，切换子图。

---

## 5. Prefab 结构
```

TileMesh (Prefab 根)
├─ Body       ← FBX 网格，材质 = Mat\_TileBody（BodyBandUnlitURP）
└─ FrontQuad  ← Quad，材质 = Mat\_TileFront（atlas）

````
- **FrontQuad** 放置：
  - Quad 法线朝外（Unity 默认 +Z）
  - 沿法线前移 `0.001m` 防止 Z-fighting
  - 缩放比例：257:347（按项目单位）(实际上并没有遵守)

---

## 6. 数据表 (ScriptableObject)
**TileAtlasDB.asset**（通过 `TileAtlasDB.cs` 创建）
- `atlasTexture` → atlas 图集
- `jsonMeta` → UV JSON
- 功能：`TryGet("5m", out TileRect)` → 返回 `(u,v,su,sv)`

---

## 7. 脚本

### TileFace.cs（挂在 FrontQuad）
- 功能：把 atlas 子图 UV 写入材质 (MPB)。
- 关键点：
  - `originTopLeft = true` → JSON 原点在左上
  - UV 内缩 1–2px（防止黑边）
  - 旋转修正 → 推荐直接旋转 FrontQuad 节点，而非算 UV。

### TileMesh.cs（挂在 TileMesh 根）
```csharp
public class TileMesh : MonoBehaviour
{
    public TileAtlasDB atlasDB;
    public TileFace frontFace;

    public void SetCode(string code)
    {
        if (atlasDB && atlasDB.TryGet(code, out var rect))
            frontFace.SetRect(rect);
        else
            Debug.LogWarning($"Unknown code: {code}");
    }
}
````

---

## 8. 测试工具 (可选)

### TilePlayground.cs

* 功能：

  * 实例化 `TileMesh.prefab`
  * 自动缩放到目标高度
  * 相机自适应取景
  * 热键：

    * `A/D` → 上/下一张牌
    * `Z` → 切换 JSON 原点
    * `X/C` → 旋转 FrontQuad ±90°
    * 滚轮 → 缩放相机
    * 空格 → 重新取景

---

## 9. 常见问题

* **黑边**


缩放一下UV就行了。
  <!-- * Clamp
  * Atlas padding ≥ 8 ✅
  * UV 内缩 1–2px ✅ -->
* **正面不可见** → FrontQuad 法线朝里，旋转 180° 或 Cull Off 检查
* **Z-fighting** → 前移 0.001–0.003m
* **方向颠倒** → 开关 `originTopLeft`，或旋转 FrontQuad ±90°
* **材质灰不可改** → Unpack Prefab 或 Prefab Variant

---

## 10. 最终交付清单

* Python 脚本：`download2.py`
* Unity 资源：

  * `tile_atlas_noborder_v2_fixed.png`
  * `tile_atlas_noborder_v2_fixed_uv.json`
  * `TileAtlasDB.asset`
  * `Mat_TileFront`（URP/Lit）
  * `Mat_TileBody`（BodySideFillURP）
  * `BodyBandUnlitURP.shader`
  * `TileMesh.prefab`
  * 脚本：`TileMesh.cs`、`TileFace.cs`
  * （可选）`TilePlayground.cs`、`CameraFit.cs`

```
