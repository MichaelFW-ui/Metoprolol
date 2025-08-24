Shader "Mahjong/BodyBandUnlitURP"
{
    Properties
    {
        _SideColor   ("Side Color (main)", Color) = (0.85,0.85,0.85,1)
        _BackColor   ("Back Color",        Color) = (0.95,0.95,0.95,1)

        _FrontDirOS  ("Front Dir (Object)", Vector) = (0,0,1,0) // 模型正面方向（对象空间）
        _HalfThick   ("Half Thickness (m)", Float) = 0.006      // 中心→前/后面的距离
        _SideFill    ("Back Fill Depth on Side (m)", Float) = 0.003 // 背色在侧面填充的深度
        _Blend       ("Blend Width (m)", Float) = 0.001           // 背→侧的过渡宽度

        _FaceThresh  ("Face Normal Threshold", Range(0.5,0.95)) = 0.8 // 判定正/背面的阈值（越大越严格）
        _SideEdge1   ("Side Normal Edge1", Range(0,0.5)) = 0.15       // 侧面软判定
        _SideEdge2   ("Side Normal Edge2", Range(0,0.5)) = 0.35
    }

    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "Queue"="Geometry" "RenderType"="Opaque" }
        LOD 100
        Cull Back
        ZWrite On
        ZTest LEqual
        Blend Off

        Pass
        {
            Name "ForwardUnlit"
            Tags { "LightMode"="UniversalForward" }

            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma target 3.0
            #pragma multi_compile_instancing

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            struct Attributes {
                float4 positionOS : POSITION;
                float3 normalOS   : NORMAL;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };
            struct Varyings {
                float4 positionHCS : SV_POSITION;
                float3 posOS       : TEXCOORD0;
                float3 nrmOS       : TEXCOORD1;
                UNITY_VERTEX_INPUT_INSTANCE_ID
                UNITY_VERTEX_OUTPUT_STEREO
            };

            CBUFFER_START(UnityPerMaterial)
                float4 _SideColor;
                float4 _BackColor;
                float4 _FrontDirOS;
                float  _HalfThick;
                float  _SideFill;
                float  _Blend;
                float  _FaceThresh;
                float  _SideEdge1;
                float  _SideEdge2;
            CBUFFER_END

            Varyings vert(Attributes IN)
            {
                Varyings OUT;
                UNITY_SETUP_INSTANCE_ID(IN);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(OUT);
                OUT.positionHCS = TransformObjectToHClip(IN.positionOS.xyz);
                OUT.posOS = IN.positionOS.xyz;
                OUT.nrmOS = normalize(IN.normalOS);
                return OUT;
            }

            // 安全 smoothstep：a..b 映射到 0..1
            float sstep(float a, float b, float x) { return saturate((x - a) / max(1e-6, b - a)); }

            float4 frag(Varyings IN) : SV_Target
            {
                float3 fdir  = normalize(_FrontDirOS.xyz);
                float  nDot  = dot(IN.nrmOS, fdir);   // +1=正面朝外, -1=背面朝外, 0≈侧面
                float  ndAbs = abs(nDot);
                float  d     = dot(IN.posOS, fdir);   // 沿正面方向的坐标（中心≈0）
                float  zBack = -_HalfThick;

                // —— 区域判定（用“正确”的 step(edge,x) 顺序）——
                float backMask  = step(_FaceThresh, -nDot); // -nDot >= thresh → 背面
                float frontMask = step(_FaceThresh,  nDot); //  nDot >= thresh → 正面
                float sideMaskSoft = 1.0 - sstep(_SideEdge1, _SideEdge2, ndAbs); // 0..1 软侧面

                // —— 侧面上的“背色填充 + 过渡”权重 —— 
                float zFillEnd  = zBack + _SideFill;         // 背色填充终点
                float zBlendEnd = zFillEnd + _Blend;         // 过渡结束点
                // 1 - sstep(...)：d <= zFillEnd → 1；d >= zBlendEnd → 0；中间线性
                float wBackSide = (1.0 - sstep(zFillEnd, zBlendEnd, d)) * sideMaskSoft;

                // 先给一个默认：侧面主色
                float3 col = _SideColor.rgb;

                // 背面强制 = 背色（即使不是“侧面”）
                col = lerp(col, _BackColor.rgb, backMask);

                // 侧面区域按 wBackSide 从 Side→Back 过渡
                float3 sideMix = lerp(_SideColor.rgb, _BackColor.rgb, wBackSide);
                float sideOnly = (1.0 - frontMask) * (1.0 - backMask); // 只在非正非背的区域应用
                col = lerp(col, sideMix, sideOnly);

                return float4(col, 1);
            }
            ENDHLSL
        }
    }
    FallBack Off
}
