Shader "VanguardBreach/URP/HoloBarrier"
{
    Properties
    {
        _HexMap("Hex Pattern", 2D) = "white" {}
        _HexScale("Hex Tiling", Float) = 6.0
        _TeamColor("Team Color", Color) = (0.18, 0.61, 0.86, 1.0)
        _FresnelPower("Fresnel Power", Range(0.5, 8.0)) = 2.5
        _BaseAlpha("Base Alpha", Range(0.0, 1.0)) = 0.25
        _HitPulse("Hit Pulse", Range(0.0, 1.0)) = 0.0
        _HitOrigin("Hit Origin (Object Space)", Vector) = (0.0, 0.0, 0.0, 0.0)
        _PulseSpeed("Scan Speed", Float) = 2.2
    }

    SubShader
    {
        Tags
        {
            "Queue" = "Transparent"
            "RenderType" = "Transparent"
            "RenderPipeline" = "UniversalPipeline"
            "IgnoreProjector" = "True"
        }
        LOD 200

        Pass
        {
            Name "HoloBarrierForward"
            Tags { "LightMode" = "UniversalForward" }

            Blend SrcAlpha OneMinusSrcAlpha
            ZWrite Off
            Cull Off

            HLSLPROGRAM
            #pragma target 3.0
            #pragma vertex HoloVert
            #pragma fragment HoloFrag
            #pragma multi_compile_fog
            #pragma multi_compile_instancing

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            TEXTURE2D(_HexMap);
            SAMPLER(sampler_HexMap);

            CBUFFER_START(UnityPerMaterial)
                float4 _HexMap_ST;
                float _HexScale;
                half4 _TeamColor;
                half _FresnelPower;
                half _BaseAlpha;
                half _HitPulse;
                float4 _HitOrigin;
                float _PulseSpeed;
            CBUFFER_END

            struct Attributes
            {
                float4 positionOS : POSITION;
                float3 normalOS   : NORMAL;
                float2 uv         : TEXCOORD0;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float2 uv         : TEXCOORD0;
                float3 positionOS : TEXCOORD1;
                float3 positionWS : TEXCOORD2;
                half3 normalWS    : TEXCOORD3;
                half3 viewDirWS   : TEXCOORD4;
                half fogFactor    : TEXCOORD5;
                UNITY_VERTEX_INPUT_INSTANCE_ID
                UNITY_VERTEX_OUTPUT_STEREO
            };

            // Procedural fallback hex-grid metric so barrier reads crisply even with default white texture
            half ProceduralHexEdge(float2 p)
            {
                float2 r = float2(1.0, 1.7320508);
                float2 h = r * 0.5;
                float2 a = fmod(p, r) - h;
                float2 b = fmod(p - h, r) - h;
                float2 gv = dot(a, a) < dot(b, b) ? a : b;
                float hexDist = max(abs(gv.x), dot(abs(gv), normalize(r)));
                return smoothstep(0.42, 0.49, hexDist);
            }

            Varyings HoloVert(Attributes input)
            {
                Varyings output = (Varyings)0;
                UNITY_SETUP_INSTANCE_ID(input);
                UNITY_TRANSFER_INSTANCE_ID(input, output);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(output);

                VertexPositionInputs posInputs = GetVertexPositionInputs(input.positionOS.xyz);
                output.positionCS = posInputs.positionCS;
                output.positionOS = input.positionOS.xyz;
                output.positionWS = posInputs.positionWS;
                output.uv = TRANSFORM_TEX(input.uv, _HexMap);
                output.normalWS = half3(TransformObjectToWorldNormal(input.normalOS));
                output.viewDirWS = half3(GetWorldSpaceNormalizeViewDir(posInputs.positionWS));
                output.fogFactor = half(ComputeFogFactor(posInputs.positionCS.z));
                return output;
            }

            half4 HoloFrag(Varyings input, half facing : VFACE) : SV_Target
            {
                UNITY_SETUP_INSTANCE_ID(input);
                UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(input);

                half3 normalWS = SafeNormalize(input.normalWS * facing);
                half3 viewDirWS = SafeNormalize(input.viewDirWS);

                half ndotv = abs(dot(normalWS, viewDirWS));
                half fresnel = pow(saturate(1.0h - ndotv), _FresnelPower);

                float2 hexUV = input.uv * _HexScale;
                half texHex = SAMPLE_TEXTURE2D(_HexMap, sampler_HexMap, hexUV).r;
                half procHex = ProceduralHexEdge(hexUV * 2.0);
                half hexPattern = saturate(max(1.0h - texHex, procHex));

                // Vertical energy scanline
                half scan = pow(saturate(0.5h + 0.5h * sin(input.positionWS.y * 8.0 - _Time.y * _PulseSpeed)), 4.0h);

                // Expanding impact ripple from _HitOrigin when _HitPulse > 0
                float hitDist = distance(input.positionOS, _HitOrigin.xyz);
                float rippleRadius = (1.0 - _HitPulse) * 2.2;
                half rippleRing = half(exp(-abs(hitDist - rippleRadius) * 8.0)) * saturate(_HitPulse);
                half hitFlash = saturate(_HitPulse) * 0.45h + rippleRing * 1.4h;

                half3 coreColor = _TeamColor.rgb * (0.75h + hexPattern * 0.85h + scan * 0.45h);
                half3 rimColor = lerp(_TeamColor.rgb, half3(1.0h, 1.0h, 1.0h), 0.55h);
                half3 finalColor = coreColor + rimColor * (fresnel * 1.35h + hitFlash);

                half alpha = saturate(_BaseAlpha + hexPattern * 0.28h + fresnel * 0.55h + scan * 0.14h + hitFlash * 0.55h) * _TeamColor.a;
                finalColor = MixFog(finalColor, input.fogFactor);

                return half4(finalColor, alpha);
            }
            ENDHLSL
        }
    }

    FallBack "Universal Render Pipeline/Unlit"
}
