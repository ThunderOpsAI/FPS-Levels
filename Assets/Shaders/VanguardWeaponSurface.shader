Shader "VanguardBreach/URP/WeaponSurface"
{
    Properties
    {
        [MainTexture] _BaseMap("Base Map", 2D) = "white" {}
        [MainColor] _BaseColor("Base Color", Color) = (0.18, 0.20, 0.24, 1.0)
        _Metallic("Metallic", Range(0.0, 1.0)) = 0.78
        _Smoothness("Smoothness", Range(0.0, 1.0)) = 0.58
        [NoScaleOffset] _BumpMap("Normal Map", 2D) = "bump" {}
        _BumpScale("Normal Scale", Range(0.0, 2.0)) = 1.0
        _CamoMap("Circuit & Vent Mask (R=Circuit, G=Panel, B=HeatVent)", 2D) = "black" {}
        _AccentColor("Operator / Mastery Accent", Color) = (0.18, 0.61, 0.86, 1.0)
        _AccentIntensity("Accent Intensity", Range(0.0, 4.0)) = 1.0
        [HDR] _EmissionColor("Emission Color", Color) = (0.0, 0.0, 0.0, 1.0)

        [Header(Tactical Dynamic States)]
        _HeatRatio("Overheat Ratio", Range(0.0, 1.0)) = 0.0
        _FrostAmount("Cryo-Lock Frost", Range(0.0, 1.0)) = 0.0
        _BurnAmount("Dragon's Breath Burn", Range(0.0, 1.0)) = 0.0
    }

    SubShader
    {
        Tags
        {
            "RenderType" = "Opaque"
            "RenderPipeline" = "UniversalPipeline"
            "Queue" = "Geometry"
        }
        LOD 250

        Pass
        {
            Name "ForwardLit"
            Tags { "LightMode" = "UniversalForward" }

            Cull Back
            ZWrite On
            ZTest LEqual

            HLSLPROGRAM
            #pragma target 3.0
            #pragma vertex WeaponVert
            #pragma fragment WeaponFrag

            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE _MAIN_LIGHT_SHADOWS_SCREEN
            #pragma multi_compile _ _ADDITIONAL_LIGHTS_VERTEX _ADDITIONAL_LIGHTS
            #pragma multi_compile_fragment _ _SHADOWS_SOFT
            #pragma multi_compile_fog
            #pragma multi_compile_instancing

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"

            TEXTURE2D(_BaseMap);
            SAMPLER(sampler_BaseMap);
            TEXTURE2D(_BumpMap);
            SAMPLER(sampler_BumpMap);
            TEXTURE2D(_CamoMap);
            SAMPLER(sampler_CamoMap);

            CBUFFER_START(UnityPerMaterial)
                float4 _BaseMap_ST;
                float4 _CamoMap_ST;
                half4 _BaseColor;
                half _Metallic;
                half _Smoothness;
                half _BumpScale;
                half4 _AccentColor;
                half _AccentIntensity;
                half4 _EmissionColor;
                half _HeatRatio;
                half _FrostAmount;
                half _BurnAmount;
            CBUFFER_END

            struct Attributes
            {
                float4 positionOS : POSITION;
                float3 normalOS   : NORMAL;
                float4 tangentOS  : TANGENT;
                float2 uv         : TEXCOORD0;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float2 uv         : TEXCOORD0;
                float2 camoUV     : TEXCOORD1;
                float3 positionWS : TEXCOORD2;
                half3 normalWS    : TEXCOORD3;
                half4 tangentWS   : TEXCOORD4;
                half3 viewDirWS   : TEXCOORD5;
                half fogFactor    : TEXCOORD6;
                UNITY_VERTEX_INPUT_INSTANCE_ID
                UNITY_VERTEX_OUTPUT_STEREO
            };

            Varyings WeaponVert(Attributes input)
            {
                Varyings output = (Varyings)0;
                UNITY_SETUP_INSTANCE_ID(input);
                UNITY_TRANSFER_INSTANCE_ID(input, output);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(output);

                VertexPositionInputs posInputs = GetVertexPositionInputs(input.positionOS.xyz);
                VertexNormalInputs normInputs = GetVertexNormalInputs(input.normalOS, input.tangentOS);

                output.positionCS = posInputs.positionCS;
                output.positionWS = posInputs.positionWS;
                output.uv = TRANSFORM_TEX(input.uv, _BaseMap);
                output.camoUV = TRANSFORM_TEX(input.uv, _CamoMap);
                output.normalWS = half3(normInputs.normalWS);
                output.tangentWS = half4(normInputs.tangentWS, input.tangentOS.w * GetOddNegativeScale());
                output.viewDirWS = half3(GetWorldSpaceNormalizeViewDir(posInputs.positionWS));
                output.fogFactor = half(ComputeFogFactor(posInputs.positionCS.z));
                return output;
            }

            half4 WeaponFrag(Varyings input) : SV_Target
            {
                UNITY_SETUP_INSTANCE_ID(input);
                UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(input);

                half4 baseSample = SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, input.uv);
                half4 camoSample = SAMPLE_TEXTURE2D(_CamoMap, sampler_CamoMap, input.camoUV);
                half3 normalTS = UnpackNormalScale(SAMPLE_TEXTURE2D(_BumpMap, sampler_BumpMap, input.uv), _BumpScale);

                half3 bitangentWS = input.tangentWS.w * cross(input.normalWS, input.tangentWS.xyz);
                half3x3 tbn = half3x3(input.tangentWS.xyz, bitangentWS, input.normalWS);
                half3 normalWS = SafeNormalize(mul(normalTS, tbn));
                half3 viewDirWS = SafeNormalize(input.viewDirWS);

                half fresnel = pow(saturate(1.0h - dot(normalWS, viewDirWS)), 3.0h);

                // Base gunmetal + panel contrast + circuit accent pattern
                half panelTint = lerp(0.88h, 1.12h, camoSample.g);
                half3 albedo = baseSample.rgb * _BaseColor.rgb * panelTint;
                half circuitMask = camoSample.r;
                albedo = lerp(albedo, _AccentColor.rgb, saturate(circuitMask * 0.55h));

                // Cryo-Lock frost overlay: icy blue-white crystalline rim and elevated smoothness
                half frost = saturate(_FrostAmount);
                half frostPattern = saturate(fresnel * 1.35h + camoSample.g * 0.45h);
                half3 frostColor = half3(0.72h, 0.93h, 1.0h);
                albedo = lerp(albedo, frostColor, frost * frostPattern * 0.78h);

                // Dragon's Breath burn char darkening + ember glow
                half burn = saturate(_BurnAmount);
                half emberWave = 0.65h + 0.35h * sin(_Time.y * 8.0h + input.camoUV.x * 24.0h + input.camoUV.y * 16.0h);
                half emberMask = saturate(camoSample.r * 0.8h + fresnel * 0.65h);
                albedo = lerp(albedo, albedo * half3(0.45h, 0.38h, 0.35h), burn * 0.5h);

                // OverheatBehavior vent glow (orange -> white-hot)
                half heat = saturate(_HeatRatio);
                half ventMask = saturate(camoSample.b + fresnel * 0.35h);
                half3 heatColor = lerp(half3(1.0h, 0.32h, 0.04h), half3(1.0h, 0.88h, 0.45h), heat);

                half3 circuitEmission = _AccentColor.rgb * (circuitMask * _AccentIntensity * 0.45h);
                half3 heatEmission = heatColor * (heat * heat * 2.6h * ventMask);
                half3 frostEmission = half3(0.28h, 0.78h, 1.0h) * (frost * fresnel * 1.15h);
                half3 burnEmission = half3(1.0h, 0.36h, 0.06h) * (burn * emberMask * emberWave * 2.4h);

                SurfaceData surfaceData = (SurfaceData)0;
                surfaceData.albedo = albedo;
                surfaceData.metallic = lerp(_Metallic, 0.25h, frost * 0.5h);
                surfaceData.smoothness = saturate(lerp(_Smoothness, 0.92h, frost * 0.7h));
                surfaceData.normalTS = normalTS;
                surfaceData.occlusion = 1.0h;
                surfaceData.alpha = 1.0h;
                surfaceData.emission = _EmissionColor.rgb + circuitEmission + heatEmission + frostEmission + burnEmission;

                InputData inputData = (InputData)0;
                inputData.positionWS = input.positionWS;
                inputData.positionCS = input.positionCS;
                inputData.normalWS = normalWS;
                inputData.viewDirectionWS = viewDirWS;
                inputData.shadowCoord = TransformWorldToShadowCoord(input.positionWS);
                inputData.fogCoord = InitializeInputDataFog(float4(input.positionWS, 1.0), input.fogFactor);
                half3 shGI = SampleSH(normalWS);
                half hemi = normalWS.y * 0.5h + 0.5h;
                half3 fallbackAmbient = lerp(half3(0.14h, 0.16h, 0.20h), half3(0.32h, 0.38h, 0.46h), hemi);
                inputData.bakedGI = max(shGI, fallbackAmbient);
                inputData.normalizedScreenSpaceUV = GetNormalizedScreenSpaceUV(input.positionCS);

                half4 color = UniversalFragmentPBR(inputData, surfaceData);
                // Cheap mobile viewmodel rim/fill so metallic bevels and silhouette read in shadowed interiors.
                half3 fillTerm = lerp(albedo, half3(0.45h, 0.58h, 0.72h), _Metallic * 0.65h);
                color.rgb += fillTerm * (fresnel * 0.42h + hemi * 0.10h);
                color.rgb = MixFog(color.rgb, inputData.fogCoord);
                return color;
            }
            ENDHLSL
        }

        Pass
        {
            Name "ShadowCaster"
            Tags { "LightMode" = "ShadowCaster" }

            ZWrite On
            ZTest LEqual
            ColorMask 0
            Cull Back

            HLSLPROGRAM
            #pragma target 3.0
            #pragma vertex ShadowPassVertex
            #pragma fragment ShadowPassFragment
            #pragma multi_compile_instancing

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Shadows.hlsl"

            float3 _LightDirection;
            float3 _LightPosition;

            struct ShadowAttributes
            {
                float4 positionOS : POSITION;
                float3 normalOS   : NORMAL;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            struct ShadowVaryings
            {
                float4 positionCS : SV_POSITION;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            ShadowVaryings ShadowPassVertex(ShadowAttributes input)
            {
                ShadowVaryings output;
                UNITY_SETUP_INSTANCE_ID(input);
                UNITY_TRANSFER_INSTANCE_ID(input, output);

                float3 positionWS = TransformObjectToWorld(input.positionOS.xyz);
                float3 normalWS = TransformObjectToWorldNormal(input.normalOS);

                #if _CASTING_PUNCTUAL_LIGHT_SHADOW
                    float3 lightDirectionWS = normalize(_LightPosition - positionWS);
                #else
                    float3 lightDirectionWS = _LightDirection;
                #endif

                float4 positionCS = TransformWorldToHClip(ApplyShadowBias(positionWS, normalWS, lightDirectionWS));
                #if UNITY_REVERSED_Z
                    positionCS.z = min(positionCS.z, UNITY_NEAR_CLIP_VALUE);
                #else
                    positionCS.z = max(positionCS.z, UNITY_NEAR_CLIP_VALUE);
                #endif

                output.positionCS = positionCS;
                return output;
            }

            half4 ShadowPassFragment(ShadowVaryings input) : SV_Target
            {
                return 0;
            }
            ENDHLSL
        }

        Pass
        {
            Name "DepthOnly"
            Tags { "LightMode" = "DepthOnly" }

            ZWrite On
            ColorMask R
            Cull Back

            HLSLPROGRAM
            #pragma target 3.0
            #pragma vertex DepthVert
            #pragma fragment DepthFrag
            #pragma multi_compile_instancing

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            struct DepthAttributes
            {
                float4 positionOS : POSITION;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            struct DepthVaryings
            {
                float4 positionCS : SV_POSITION;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            DepthVaryings DepthVert(DepthAttributes input)
            {
                DepthVaryings output;
                UNITY_SETUP_INSTANCE_ID(input);
                UNITY_TRANSFER_INSTANCE_ID(input, output);
                output.positionCS = TransformObjectToHClip(input.positionOS.xyz);
                return output;
            }

            half4 DepthFrag(DepthVaryings input) : SV_Target
            {
                return 0;
            }
            ENDHLSL
        }
    }

    FallBack "Universal Render Pipeline/Lit"
}
