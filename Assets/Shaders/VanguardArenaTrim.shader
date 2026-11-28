Shader "VanguardBreach/URP/ArenaTrim"
{
    Properties
    {
        _BaseColor ("Base Color", Color) = (0.12, 0.14, 0.18, 1)
        _GridColor ("Grid Line Color", Color) = (0.22, 0.26, 0.32, 1)
        _TeamColor ("Team Trim Color", Color) = (0.176, 0.612, 0.859, 1)
        _TrimIntensity ("Trim Intensity", Range(0, 5)) = 1.8
        _GridScale ("Grid Scale", Float) = 4.0
        _TrimWidth ("Trim Width", Range(0.01, 0.45)) = 0.08
        _PulseSpeed ("Pulse Speed", Float) = 1.5
        _Smoothness ("Smoothness", Range(0, 1)) = 0.45
    }

    SubShader
    {
        Tags
        {
            "RenderType" = "Opaque"
            "RenderPipeline" = "UniversalPipeline"
            "Queue" = "Geometry"
        }

        Pass
        {
            Name "ForwardLit"
            Tags { "LightMode" = "UniversalForward" }

            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_fog

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"

            struct Attributes
            {
                float4 positionOS : POSITION;
                float3 normalOS : NORMAL;
                float2 uv : TEXCOORD0;
            };

            struct Varyings
            {
                float4 positionHCS : SV_POSITION;
                float3 positionWS : TEXCOORD0;
                float3 normalWS : TEXCOORD1;
                float2 uv : TEXCOORD2;
                float fogCoord : TEXCOORD3;
            };

            CBUFFER_START(UnityPerMaterial)
                half4 _BaseColor;
                half4 _GridColor;
                half4 _TeamColor;
                half _TrimIntensity;
                float _GridScale;
                half _TrimWidth;
                float _PulseSpeed;
                half _Smoothness;
            CBUFFER_END

            Varyings vert(Attributes input)
            {
                Varyings output;
                VertexPositionInputs posInputs = GetVertexPositionInputs(input.positionOS.xyz);
                VertexNormalInputs normInputs = GetVertexNormalInputs(input.normalOS);

                output.positionHCS = posInputs.positionCS;
                output.positionWS = posInputs.positionWS;
                output.normalWS = NormalizeNormalPerVertex(normInputs.normalWS);
                output.uv = input.uv;
                output.fogCoord = ComputeFogFactor(posInputs.positionCS.z);
                return output;
            }

            half4 frag(Varyings input) : SV_Target
            {
                float2 gridUV = abs(frac(input.uv * _GridScale - 0.5) - 0.5) / fwidth(input.uv * _GridScale);
                float gridLine = 1.0 - saturate(min(gridUV.x, gridUV.y));

                float edgeDist = min(min(input.uv.x, 1.0 - input.uv.x), min(input.uv.y, 1.0 - input.uv.y));
                float trimMask = 1.0 - smoothstep(_TrimWidth * 0.7, _TrimWidth, edgeDist);

                float pulse = 0.8 + 0.2 * sin(_Time.y * _PulseSpeed);

                Light mainLight = GetMainLight();
                half3 normalWS = normalize(input.normalWS);
                half ndotl = saturate(dot(normalWS, mainLight.direction));
                half3 ambient = half3(0.18, 0.20, 0.24);

                half3 surfaceAlbedo = lerp(_BaseColor.rgb, _GridColor.rgb, gridLine * 0.65);
                half3 litColor = surfaceAlbedo * (ambient + mainLight.color * ndotl);
                half3 emissiveTrim = _TeamColor.rgb * (_TrimIntensity * trimMask * pulse);

                half3 finalColor = MixFog(litColor + emissiveTrim, input.fogCoord);
                return half4(finalColor, 1.0);
            }
            ENDHLSL
        }
    }

    FallBack "Universal Render Pipeline/Lit"
}
