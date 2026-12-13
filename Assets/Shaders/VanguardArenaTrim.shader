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
                float2 scaledUV = input.uv * _GridScale;
                float2 gridUV = abs(frac(scaledUV - 0.5) - 0.5) / max(fwidth(scaledUV), 0.0005);
                float seamLine = 1.0 - saturate(min(gridUV.x, gridUV.y));

                // Subtle world-space concrete/metal micro-grain (cheap, zero texture samples)
                float2 wsCell = floor(input.positionWS.xz * 2.5 + input.positionWS.y * 1.3);
                float grain = frac(sin(dot(wsCell, float2(12.9898, 78.233))) * 43758.5453);

                float2 cellId = floor(scaledUV);
                float panelChecker = fmod(abs(cellId.x + cellId.y), 2.0);

                float edgeDist = min(min(input.uv.x, 1.0 - input.uv.x), min(input.uv.y, 1.0 - input.uv.y));
                float trimMask = 1.0 - smoothstep(_TrimWidth * 0.7, _TrimWidth, edgeDist);

                float pulse = 0.85 + 0.15 * sin(_Time.y * _PulseSpeed);

                Light mainLight = GetMainLight();
                half3 normalWS = normalize(input.normalWS);
                half3 viewDirWS = normalize(GetWorldSpaceViewDir(input.positionWS) + half3(0.0001h, 0.0001h, 0.0001h));
                half3 halfDir = normalize(mainLight.direction + viewDirWS + half3(0.0001h, 0.0001h, 0.0001h));

                half ndotl = saturate(dot(normalWS, mainLight.direction));
                half spec = pow(saturate(dot(normalWS, halfDir)), lerp(16.0h, 96.0h, _Smoothness)) * _Smoothness * 0.45h;
                half hemi = normalWS.y * 0.5h + 0.5h;
                half3 ambient = lerp(half3(0.09, 0.10, 0.13), half3(0.24, 0.28, 0.36), hemi);

                half3 panelBase = lerp(_BaseColor.rgb * 0.94h, _BaseColor.rgb * 1.06h, panelChecker);
                panelBase *= (0.95h + 0.10h * grain);
                half3 surfaceAlbedo = lerp(panelBase, _GridColor.rgb, saturate(seamLine * 0.35h));
                half3 litColor = surfaceAlbedo * (ambient + mainLight.color * ndotl) + mainLight.color * spec;
                half3 emissiveTrim = _TeamColor.rgb * (_TrimIntensity * 0.35h * trimMask * pulse);

                half3 finalColor = MixFog(litColor + emissiveTrim, input.fogCoord);
                return half4(finalColor, 1.0);
            }
            ENDHLSL
        }
    }

    FallBack "Universal Render Pipeline/Lit"
}
