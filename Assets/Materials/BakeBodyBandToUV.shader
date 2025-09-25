Shader "Mahjong/BakeBodyBandToUV"
{
    Properties
    {
        _SideColor ("Side Color (main)", Color) = (0.85,0.85,0.85,1)
        _BackColor ("Back Color",        Color) = (0.95,0.95,0.95,1)

        _FrontDirOS ("Front Dir (Object)", Vector) = (0,0,1,0)
        _HalfThick  ("Half Thickness (m)", Float)  = 0.006
        _SideFill   ("Back Fill Depth on Side (m)", Float) = 0.003
        _Blend      ("Blend Width (m)", Float)     = 0.001

        _FaceThresh ("Face Normal Threshold", Range(0.5,0.95)) = 0.8
        _SideEdge1  ("Side Normal Edge1", Range(0,0.5)) = 0.15
        _SideEdge2  ("Side Normal Edge2", Range(0,0.5)) = 0.35

        // ===== UV 调整参数 =====
        _FlipU     ("Flip U", Float) = 0
        _FlipV     ("Flip V", Float) = 0
        _Rotate90  ("Rotate 90°", Float) = 0
        _Rotate180 ("Rotate 180°", Float) = 0
        _SwapUV    ("Swap U/V", Float) = 0
        _UVScale   ("UV Scale", Vector) = (1,1,0,0)
        _UVOffset  ("UV Offset", Vector) = (0,0,0,0)
    }

    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "Queue"="Geometry" "RenderType"="Opaque" }
        LOD 50
        Cull Off
        ZWrite Off
        ZTest Always
        Blend Off

        Pass
        {
            Name "BakeToUV"
            Tags { "LightMode"="UniversalForward" }

            HLSLPROGRAM
            #pragma target 3.0
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_instancing

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            struct appdata {
                float4 vertex   : POSITION;
                float3 normal   : NORMAL;
                float2 uv       : TEXCOORD0;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };
            struct v2f {
                float4 posCS    : SV_POSITION;
                float3 posOS    : TEXCOORD0;
                float3 nrmOS    : TEXCOORD1;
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

                float _FlipU, _FlipV, _Rotate90, _Rotate180, _SwapUV;
                float4 _UVScale;
                float4 _UVOffset;
            CBUFFER_END

            float sstep(float a, float b, float x) { return saturate((x - a) / max(1e-6, b - a)); }

            // 原始 BodyBand 逻辑
            float3 ComputeBodyBandAlbedoOS(float3 posOS, float3 nrmOS)
            {
                float3 fdir  = normalize(_FrontDirOS.xyz);
                float  nDot  = dot(nrmOS, fdir);
                float  ndAbs = abs(nDot);
                float  d     = dot(posOS, fdir);
                float  zBack = -_HalfThick;

                float backMask     = step(_FaceThresh, -nDot);
                float frontMask    = step(_FaceThresh,  nDot);
                float sideMaskSoft = 1.0 - sstep(_SideEdge1, _SideEdge2, ndAbs);

                float zFillEnd  = zBack + _SideFill;
                float zBlendEnd = zFillEnd + _Blend;
                float wBackSide = (1.0 - sstep(zFillEnd, zBlendEnd, d)) * sideMaskSoft;

                float3 col = _SideColor.rgb;
                col = lerp(col, _BackColor.rgb, backMask);
                float3 sideMix = lerp(_SideColor.rgb, _BackColor.rgb, wBackSide);
                float sideOnly = (1.0 - frontMask) * (1.0 - backMask);
                col = lerp(col, sideMix, sideOnly);

                return col;
            }

            v2f vert (appdata v)
            {
                v2f o;
                UNITY_SETUP_INSTANCE_ID(v);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);

                float2 uv = v.uv;

                // ===== UV 变换开关 =====
                if (_SwapUV > 0.5) uv = uv.yx;
                if (_FlipU > 0.5) uv.x = 1.0 - uv.x;
                if (_FlipV > 0.5) uv.y = 1.0 - uv.y;

                if (_Rotate90 > 0.5) {
                    float2 p = uv - 0.5;
                    uv = float2(-p.y, p.x) + 0.5;
                }
                if (_Rotate180 > 0.5) {
                    uv = 1.0 - uv;
                }

                uv = uv * _UVScale.xy + _UVOffset.xy;

                o.posCS = float4(uv * 2.0 - 1.0, 0.0, 1.0);
                o.posOS = v.vertex.xyz;
                o.nrmOS = normalize(v.normal);

                return o;
            }

            float4 frag (v2f i) : SV_Target
            {
                float3 albedo = ComputeBodyBandAlbedoOS(i.posOS, i.nrmOS);
                return float4(albedo, 1.0);
            }
            ENDHLSL
        }
    }

    FallBack Off
}
