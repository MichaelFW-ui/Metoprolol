Shader "Mahjong/BodyBandUnlitURP"
{
    Properties
    {
        _SideColor   ("Side Color (main)", Color) = (0.85,0.85,0.85,1)
        _BackColor   ("Back Color",        Color) = (0.95,0.95,0.95,1)

        _FrontDirOS  ("Front Dir (Object)", Vector) = (0,0,1,0)
        _HalfThick   ("Half Thickness (m)", Float) = 0.006
        _SideFill    ("Back Fill Depth on Side (m)", Float) = 0.003
        _Blend       ("Blend Width (m)", Float) = 0.001

        _FaceThresh  ("Face Normal Threshold", Range(0.5,0.95)) = 0.8
        _SideEdge1   ("Side Normal Edge1", Range(0,0.5)) = 0.15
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

        // ====== Forward Lit Pass (保持原参数/逻辑，加入受光和阴影) ======
        Pass
        {
            Name "ForwardLitLike"
            Tags { "LightMode"="UniversalForward" }

            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma target 3.0
            #pragma multi_compile_instancing

            // Lighting & shadows keywords（URP 常规受光）
            #pragma multi_compile _ _ADDITIONAL_LIGHTS_VERTEX _ADDITIONAL_LIGHTS
            #pragma multi_compile_fragment _ _MAIN_LIGHT_SHADOWS
            #pragma multi_compile_fragment _ _MAIN_LIGHT_SHADOWS_CASCADE
            #pragma multi_compile_fragment _ _SHADOWS_SOFT
            #pragma multi_compile_fragment _ _SCREEN_SPACE_OCCLUSION
            #pragma multi_compile _ _FORWARD_PLUS
            #pragma multi_compile_fragment _ _ADDITIONAL_LIGHT_SHADOWS
            #pragma multi_compile_fragment _ _RECEIVE_SHADOWS_OFF

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"

            struct Attributes {
                float4 positionOS : POSITION;
                float3 normalOS   : NORMAL;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };
            struct Varyings {
                float4 positionHCS : SV_POSITION;
                float3 posOS       : TEXCOORD0;
                float3 nrmWS       : TEXCOORD1;
                float3 posWS       : TEXCOORD2;
                float4 shadowCoord : TEXCOORD3;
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

            // 安全 smoothstep：a..b 映射到 0..1
            float sstep(float a, float b, float x) { return saturate((x - a) / max(1e-6, b - a)); }

            Varyings vert(Attributes IN)
            {
                Varyings OUT;
                UNITY_SETUP_INSTANCE_ID(IN);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(OUT);

                float3 posWS = TransformObjectToWorld(IN.positionOS.xyz);
                OUT.positionHCS = TransformWorldToHClip(posWS);
                OUT.posOS = IN.positionOS.xyz;

                float3 nrmWS = TransformObjectToWorldNormal(IN.normalOS);
                OUT.nrmWS = normalize(nrmWS);
                OUT.posWS = posWS;

                #if defined(MAIN_LIGHT_CALCULATE_SHADOWS)
                    OUT.shadowCoord = TransformWorldToShadowCoord(posWS);
                #else
                    OUT.shadowCoord = float4(0,0,0,0);
                #endif
                return OUT;
            }

            float3 ComputeBodyBandAlbedoOS(float3 posOS, float3 nrmOS)
            {
                // —— 原始“Unlit”里的判定逻辑，作为 albedo —— 
                float3 fdir  = normalize(_FrontDirOS.xyz);
                float  nDot  = dot(nrmOS, fdir);   // +1=正面朝外, -1=背面朝外, 0≈侧面
                float  ndAbs = abs(nDot);
                float  d     = dot(posOS, fdir);   // 沿正面方向的位置（中心≈0）
                float  zBack = -_HalfThick;

                float backMask  = step(_FaceThresh, -nDot); // 背面
                float frontMask = step(_FaceThresh,  nDot); // 正面
                float sideMaskSoft = 1.0 - sstep(_SideEdge1, _SideEdge2, ndAbs); // 软侧面 0..1

                float zFillEnd  = zBack + _SideFill;         // 背色填充终点
                float zBlendEnd = zFillEnd + _Blend;         // 过渡结束点
                float wBackSide = (1.0 - sstep(zFillEnd, zBlendEnd, d)) * sideMaskSoft;

                float3 col = _SideColor.rgb;                     // 默认侧面色
                col = lerp(col, _BackColor.rgb, backMask);       // 背面强制背色
                float3 sideMix = lerp(_SideColor.rgb, _BackColor.rgb, wBackSide);
                float sideOnly = (1.0 - frontMask) * (1.0 - backMask);
                col = lerp(col, sideMix, sideOnly);              // 侧面从侧→背过渡

                return col;
            }

            float4 frag(Varyings IN) : SV_Target
            {
                UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(IN);

                // 1) 计算“材质基色”= 你原先的颜色规则
                float3 albedo = ComputeBodyBandAlbedoOS(IN.posOS, /*用WS法线推回OS判定近似也OK，这里直接用OS逻辑的nrm需要OS法线*/
                                                        /*为保持一致性，用 FrontDir 在 OS 空间，因此侧/背判定依旧与原版一致。*/
                                                        mul((float3x3)unity_WorldToObject, IN.nrmWS));

                // 2) 漫反射受光（Lambert）：主光 + 附加光 + SH 环境
                half3 N = normalize(IN.nrmWS);
                half3 V = normalize(_WorldSpaceCameraPos.xyz - IN.posWS);

                // 环境（球谐）
                half3 ambient = SampleSH(N);

                // 主光（含阴影）
                Light mainLight;
                #if defined(MAIN_LIGHT_CALCULATE_SHADOWS)
                    mainLight = GetMainLight(IN.shadowCoord);
                #else
                    mainLight = GetMainLight();
                #endif
                half NdotL = saturate(dot(N, mainLight.direction));
                half3 diffMain = NdotL * mainLight.color * mainLight.distanceAttenuation * mainLight.shadowAttenuation;

                // 附加光
                half3 diffAdd = 0;
                #if defined(_ADDITIONAL_LIGHTS)
                    uint lightCount = GetAdditionalLightsCount();
                    for (uint li = 0u; li < lightCount; li++)
                    {
                        Light l = GetAdditionalLight(li, IN.posWS);
                        half ndl = saturate(dot(N, l.direction));
                        diffAdd += ndl * l.color * l.distanceAttenuation * l.shadowAttenuation;
                    }
                #endif

                half3 lighting = ambient + diffMain + diffAdd;

                // 3) 输出（纯漫反射，不加金属/高光；保持不透明）
                half3 color = albedo * lighting;
                return half4(color, 1);
            }
            ENDHLSL
        }

        // ====== ShadowCaster（方便投射阴影；不新增任何属性） ======
        Pass
        {
            Name "ShadowCaster"
            Tags { "LightMode"="ShadowCaster" }

            ZWrite On
            ZTest LEqual
            Cull Back

            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma target 3.0
            #pragma multi_compile_instancing
            #pragma multi_compile_vertex _ _CASTING_PUNCTUAL_LIGHT_SHADOW

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/ShadowCasterPass.hlsl"

            struct Attributes
            {
                float4 positionOS : POSITION;
                float3 normalOS   : NORMAL;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };
            struct Varyings
            {
                float4 positionHCS : SV_POSITION;
                UNITY_VERTEX_INPUT_INSTANCE_ID
                UNITY_VERTEX_OUTPUT_STEREO
            };

            Varyings vert (Attributes IN)
            {
                Varyings OUT;
                UNITY_SETUP_INSTANCE_ID(IN);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(OUT);
                float3 posWS = TransformObjectToWorld(IN.positionOS.xyz);
                float3 nrmWS = TransformObjectToWorldNormal(IN.normalOS);
                OUT.positionHCS = GetShadowPositionHClip(posWS, nrmWS);
                return OUT;
            }

            float4 frag(Varyings IN) : SV_Target
            {
                return 0;
            }
            ENDHLSL
        }
    }
    FallBack Off
}
