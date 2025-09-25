using UnityEngine;
using UnityEditor;
using UnityEngine.Rendering;
using System.IO;

public class UVBaker : EditorWindow
{
    public MeshRenderer targetRenderer;
    public Material bakeMaterial;    // 用上面 "Mahjong/BakeBodyBandToUV"
    public int resolution = 2048;
    public int dilation = 8;
    public string savePath = "Assets/Baked/mat_bodyband_base.png";

    [MenuItem("Tools/Mahjong/UV Baker (BodyBand)")]
    static void Open() => GetWindow<UVBaker>("UV Baker");

    void OnGUI()
    {
        targetRenderer = (MeshRenderer)EditorGUILayout.ObjectField("Renderer", targetRenderer, typeof(MeshRenderer), true);
        bakeMaterial   = (Material)EditorGUILayout.ObjectField("Bake Material", bakeMaterial, typeof(Material), false);
        resolution     = EditorGUILayout.IntField("Resolution", resolution);
        dilation       = EditorGUILayout.IntSlider("Edge Dilation (px)", dilation, 0, 32);
        savePath       = EditorGUILayout.TextField("Save Path", savePath);

        using (new EditorGUI.DisabledScope(!targetRenderer || !bakeMaterial))
            if (GUILayout.Button("Bake BaseMap")) Bake(false);

        using (new EditorGUI.DisabledScope(!targetRenderer || !bakeMaterial))
            if (GUILayout.Button("Bake ID Mask (R:Side  G:Back  B:Front)")) Bake(true);
    }

    void Bake(bool bakeIDMask)
    {
        var mf = targetRenderer.GetComponent<MeshFilter>();
        if (!mf || !mf.sharedMesh) { Debug.LogError("Missing MeshFilter/Mesh."); return; }

        // 用 RenderTextureDescriptor 来设置
var desc = new RenderTextureDescriptor(resolution, resolution, RenderTextureFormat.ARGB32, 0);
desc.sRGB = true; // 这里可以控制是否使用 sRGB 颜色空间
desc.useMipMap = false;
desc.autoGenerateMips = false;
desc.msaaSamples = 1;

var rt = new RenderTexture(desc);

        var prev = RenderTexture.active;
        RenderTexture.active = rt;
        GL.Clear(true, true, Color.clear);

        // 准备一份材质副本（可在此切换“ID Mask”变体）
        var mat = new Material(bakeMaterial);
        if (bakeIDMask)
        {
            // 可选：用关键字/开关切换到“输出通道权重”的分支（见下方扩展）
            mat.EnableKeyword("BAKE_ID_MASK");
        }

        // 使用 CB 绘制
        var cb = new CommandBuffer { name = "Bake BodyBand to UV" };
        cb.SetRenderTarget(rt);
        cb.ClearRenderTarget(true, true, Color.clear);
        cb.DrawRenderer(targetRenderer, mat, 0, 0);
        Graphics.ExecuteCommandBuffer(cb);
        cb.Release();

        // 读回像素
        var tex = new Texture2D(resolution, resolution, TextureFormat.RGBA32, false, false);
        tex.ReadPixels(new Rect(0, 0, resolution, resolution), 0, 0);
        tex.Apply();

        // 简单 dilation，减少 UV 接缝
        for (int i = 0; i < dilation; i++) tex = Dilate(tex);

        // 保存
        var bytes = tex.EncodeToPNG();
        Directory.CreateDirectory(Path.GetDirectoryName(savePath));
        File.WriteAllBytes(savePath, bytes);
        AssetDatabase.ImportAsset(savePath);
        var ti = (TextureImporter)AssetImporter.GetAtPath(savePath);
        ti.sRGBTexture = true;
        ti.mipmapEnabled = true;
        ti.wrapMode = TextureWrapMode.Clamp;
        ti.textureCompression = TextureImporterCompression.Uncompressed;
        ti.SaveAndReimport();

        // 清理
        RenderTexture.active = prev;
        rt.Release();
        DestroyImmediate(tex);
        DestroyImmediate(mat);

        Debug.Log($"[UVBaker] Saved: {savePath}");
    }

    // 朴素 3x3 膨胀
    Texture2D Dilate(Texture2D src)
    {
        int w = src.width, h = src.height;
        var srcPx = src.GetPixels32();
        var dstPx = new Color32[srcPx.Length];
        System.Array.Copy(srcPx, dstPx, srcPx.Length);
        int[] off = { -1, 0, 1 };
        for (int y = 1; y < h - 1; y++)
        for (int x = 1; x < w - 1; x++)
        {
            int idx = y * w + x;
            if (srcPx[idx].a == 0)
            {
                for (int dy = 0; dy < 3; dy++)
                for (int dx = 0; dx < 3; dx++)
                {
                    var p = srcPx[(y + off[dy]) * w + (x + off[dx])];
                    if (p.a > 0) { dstPx[idx] = p; goto next; }
                }
            }
            next: ;
        }
        var tex = new Texture2D(w, h, TextureFormat.RGBA32, false, false);
        tex.SetPixels32(dstPx); tex.Apply();
        return tex;
    }
}
