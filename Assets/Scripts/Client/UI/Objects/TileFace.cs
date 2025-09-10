using UnityEngine;

[RequireComponent(typeof(MeshRenderer))]
public class TileFace : MonoBehaviour
{
    public enum Pipeline { URP, BuiltIn }
    public Pipeline pipeline = Pipeline.URP;

    public bool originTopLeft = true;   // 你的python一般是以左上为原点 -> 勾上
    MeshRenderer mr;
    MaterialPropertyBlock mpb;

    void Awake()
    {
        mr = GetComponent<MeshRenderer>();
        mpb = new MaterialPropertyBlock();
    }

    // 允许外部设置atlas贴图（可选）
    public void SetAtlas(Texture atlas)
    {
        mr.GetPropertyBlock(mpb);
        if (pipeline == Pipeline.URP) mpb.SetTexture("_BaseMap", atlas);
        else mpb.SetTexture("_MainTex", atlas);
        mr.SetPropertyBlock(mpb);
    }

    public void SetRect(TileRect r)
    {
        // 先准备原始 ST
        float u = r.u, v = r.v, su = r.su, sv = r.sv;

        // 1) 如果JSON的v是“自上而下”，Unity需要“自下而上”
        if (originTopLeft)
        {
            v = 1f - v - sv;
        }


        // 贴图尺寸（像素）
        var tex = (pipeline == Pipeline.URP) ?
            (Texture)GetComponent<MeshRenderer>().sharedMaterial.GetTexture("_BaseMap") :
            (Texture)GetComponent<MeshRenderer>().sharedMaterial.GetTexture("_MainTex");

        int texW = tex ? tex.width : 4096;
        int texH = tex ? tex.height : 4096;

        // 内缩的像素数（按经验 1~2 像素；你之前 atlas 脚本的 padding=4，可以设2更稳）
        const int insetPx = 2;
        float epsU = insetPx / (float)texW;
        float epsV = insetPx / (float)texH;

        // // JSON 通常 v 从顶开始，Unity 从底开始 —— 先修这个
        // if (originTopLeft)
        //     v = 1f - v - sv;

        // 在修正完原点后，再向内缩边界
        u += epsU; v += epsV;
        su -= epsU * 2f; sv -= epsV * 2f;


             // 写回 ST
        var ST = new Vector4(su, sv, u, v);
        mr.GetPropertyBlock(mpb);
        if (pipeline == Pipeline.URP) mpb.SetVector("_BaseMap_ST", ST);
        else mpb.SetVector("_MainTex_ST", ST);
        mr.SetPropertyBlock(mpb);
    }
}
