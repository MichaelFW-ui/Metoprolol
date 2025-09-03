using System.Collections.Generic;
using UnityEngine;

public class TilePlayground : MonoBehaviour
{
    [Header("Assign")]
    public TileView tilePrefab;
    public Camera cam;               // 不填就用 Camera.main

    [Header("Tile setup")]
    public string initialCode = "5m";
    public float desiredHeightMeters = 0.1f; // 想要的“成品高度”（米），比如 0.1=10cm
    public bool orthographic = true;         // 选透视 or 正交
    public float fitMargin = 1.1f;           // 画面边距系数（1.1=留10%空白）

    private TileView tile;
    private List<string> codes = new List<string>();
    private int idx = 0;

    void Start()
    {
        if (!tilePrefab) { Debug.LogError("请把 Tile.prefab 拖到 tilePrefab"); return; }
        if (!cam) cam = Camera.main;
        if (!cam) { Debug.LogError("场景里没有 Camera，或没有指定 cam"); return; }

        // 1) 实例化
        tile = Instantiate(tilePrefab, Vector3.zero, Quaternion.identity, transform);
        tile.name = "Tile_Runtime";

        // 2) 预备测试用 code 列表
        for (int n = 0; n <= 9; n++) { codes.Add(n + "m"); codes.Add(n + "p"); codes.Add(n + "s"); }
        for (int z = 1; z <= 7; z++) codes.Add(z + "z");

        // 3) 先设一张牌
        idx = Mathf.Clamp(codes.IndexOf(initialCode), 0, codes.Count - 1);
        ApplyCode();

        // 4) 按目标高度等比缩放整张牌
        if (desiredHeightMeters > 0f)
            ScaleTileToHeight(tile.gameObject, desiredHeightMeters);

        // 5) 相机模式与取景
        cam.orthographic = orthographic;
        CameraFit.Fit(cam, GetWorldBounds(tile.gameObject), fitMargin);
    }

    void Update()
    {
        if (!tile) return;

        // 切牌
        if (Input.GetKeyDown(KeyCode.D)) { idx = (idx + 1) % codes.Count; ApplyCode(); }
        if (Input.GetKeyDown(KeyCode.A)) { idx = (idx - 1 + codes.Count) % codes.Count; ApplyCode(); }

        // JSON 上下原点切换（通常需要开启）
        if (Input.GetKeyDown(KeyCode.Z))
        {
            tile.frontFace.originTopLeft = !tile.frontFace.originTopLeft;
            ApplyCode();
            Debug.Log("originTopLeft = " + tile.frontFace.originTopLeft);
        }

        // 旋转 FrontQuad（方向不对时用这个，最稳）
        if (Input.GetKeyDown(KeyCode.X)) RotateFront(+90f);
        if (Input.GetKeyDown(KeyCode.C)) RotateFront(-90f);

        // 滚轮缩放镜头
        float scroll = Input.GetAxis("Mouse ScrollWheel");
        if (Mathf.Abs(scroll) > 0.0001f)
        {
            if (cam.orthographic)
            {
                cam.orthographicSize = Mathf.Max(0.001f, cam.orthographicSize * (1f - scroll));
            }
            else
            {
                // 透视：沿视线方向移动相机
                Vector3 dir = (GetWorldBounds(tile.gameObject).center - cam.transform.position).normalized;
                cam.transform.position += dir * (-scroll) * 0.5f; // 0.5 调整敏感度
            }
        }

        // 按空格 重新取景（比如你改了参数）
        if (Input.GetKeyDown(KeyCode.Space))
            CameraFit.Fit(cam, GetWorldBounds(tile.gameObject), fitMargin);
    }

    void ApplyCode()
    {
        tile.SetCode(codes[idx]);
    }

    void RotateFront(float deg)
    {
        var t = tile.frontFace.transform;
        t.Rotate(0, 0, deg, Space.Self);

        // 如果你把 FrontQuad 旋了 90°，它的长宽会互换；可以在这里自动互换一次保持 257:347 外形（可选）
        // var ls = t.localScale; t.localScale = new Vector3(ls.y, ls.x, ls.z);
    }

    // 计算整张牌的世界包围盒（包含子节点和 FrontQuad）
    Bounds GetWorldBounds(GameObject go)
    {
        var renderers = go.GetComponentsInChildren<Renderer>();
        if (renderers.Length == 0) return new Bounds(go.transform.position, Vector3.one * 0.1f);
        Bounds b = renderers[0].bounds;
        for (int i = 1; i < renderers.Length; i++) b.Encapsulate(renderers[i].bounds);
        return b;
    }

    // 等比缩放：把对象当前“世界高度”缩到 targetHeight
    void ScaleTileToHeight(GameObject go, float targetHeight)
    {
        Bounds b = GetWorldBounds(go);
        float currentH = Mathf.Max(0.0001f, b.size.y);
        float factor = targetHeight / currentH;
        go.transform.localScale *= factor;
    }
}
