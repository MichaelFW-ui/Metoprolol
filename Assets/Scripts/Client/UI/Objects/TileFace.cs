using UnityEngine;

[RequireComponent(typeof(MeshRenderer))]
public class TileFace : MonoBehaviour
{
    public enum Pipeline { URP, BuiltIn }
    public Pipeline pipeline = Pipeline.URP;

    [Header("方向修正")]
    public bool originTopLeft = true;   // 你的python一般是以左上为原点 -> 勾上
    [Range(0, 3)] public int rotate90Steps = 0; // 贴图旋转次数(0/1/2/3)*90°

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


        // 2) 按90°步进旋转贴图（围绕子块中心）
        //    0°: (u,v,su,sv)
        //   90°: 交换su<->sv，并把u/v按旋转后的块位置改掉
        //  180°: u+=su 后反向; v+=sv 后反向（等价于 ST x、y取负再平移）
        //  270°: 同90°再来一次
        switch (rotate90Steps & 3)
        {
            case 0:
                break;
            case 1: // 逆时针90°
                {
                    // 旋转90°等价于：交换su<->sv，并将新u、v定位到“旋转后块”的左下
                    // 简单做法：把Quad旋转会更直观；这里提供数学版：
                    float oldSu = su, oldSv = sv;
                    su = oldSv;
                    sv = oldSu;
                    // 以块中心为轴旋转，旋转后新左下=(旧左下沿块内相对坐标旋转得到)
                    // 近似处理：因为atlas块都是直放正方形，这里用“原块左下→新块左下”的换位：
                    float newU = u;
                    float newV = v + sv; // 这一步因各项目atlas差异可能需要你调一调
                    u = newU;
                    v = newV - sv;
                    break;
                }
            case 2: // 180°
                {
                    // ST 取反：tiling取负，offset平移一个块
                    u = u + su;
                    v = v + sv;
                    su = -su;
                    sv = -sv;
                    break;
                }
            case 3: // 270°
                {
                    // 建议直接把 FrontQuad 在场景里旋转 -90° 更直观
                    // 这里给一个对称处理（与 case 1 类似），若不合适就别用这档
                    float oldSu = su, oldSv = sv;
                    su = oldSv;
                    sv = oldSu;
                    float newU = u + su;
                    float newV = v;
                    u = newU - su;
                    v = newV;
                    break;
                }
        }

        // 写回 ST
        var ST = new Vector4(su, sv, u, v);
        mr.GetPropertyBlock(mpb);
        if (pipeline == Pipeline.URP) mpb.SetVector("_BaseMap_ST", ST);
        else mpb.SetVector("_MainTex_ST", ST);
        mr.SetPropertyBlock(mpb);
    }
}
