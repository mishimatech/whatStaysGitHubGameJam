Shader "WhatStays/Toon"
{
    Properties
    {
        [MainTexture] _BaseMap ("Base Map", 2D) = "white" {}
        [MainColor] _BaseColor ("Base Color", Color) = (1, 1, 1, 1)

        [Header(Tone bands)]
        _ShadowTint ("Shadow Tint", Color) = (0.72, 0.66, 0.82, 1)
        [IntRange] _Bands ("Tone Bands (2 or 3)", Range(2, 3)) = 3
        _ShadowCut ("Shadow Cut", Range(0, 1)) = 0.12
        _LightCut ("Light Cut", Range(0, 1)) = 0.5
        _Softness ("Edge Softness", Range(0.001, 0.3)) = 0.04

        [Header(Rim)]
        _RimStrength ("Rim Strength", Range(0, 1)) = 0
        _RimPower ("Rim Power", Range(0.5, 8)) = 3

        [Header(Emission)]
        [HDR] _EmissionColor ("Emission", Color) = (0, 0, 0, 1)

        [Header(Paper grain)]
        _GrainTex ("Grain Texture", 2D) = "gray" {}
        _GrainScale ("Grain Scale (pixels)", Float) = 512
        _GrainStrength ("Grain Strength", Range(0, 0.3)) = 0.05

        // Needed by the shared depth/shadow passes.
        _Cutoff ("Alpha Cutoff", Range(0, 1)) = 0.5
    }

    SubShader
    {
        Tags
        {
            "RenderType" = "Opaque"
            "RenderPipeline" = "UniversalPipeline"
            "UniversalMaterialType" = "Lit"
            "Queue" = "Geometry"
        }

        Pass
        {
            Name "ForwardLit"
            Tags { "LightMode" = "UniversalForward" }

            Cull Back
            ZWrite On

            HLSLPROGRAM
            #pragma target 3.5
            #pragma vertex vert
            #pragma fragment frag

            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE
            #pragma multi_compile _ _ADDITIONAL_LIGHTS_VERTEX _ADDITIONAL_LIGHTS
            #pragma multi_compile _ _FORWARD_PLUS _CLUSTER_LIGHT_LOOP
            #pragma multi_compile_fragment _ _ADDITIONAL_LIGHT_SHADOWS
            #pragma multi_compile_fragment _ _SHADOWS_SOFT
            #pragma multi_compile_fog

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"

            TEXTURE2D(_BaseMap);  SAMPLER(sampler_BaseMap);
            TEXTURE2D(_GrainTex); SAMPLER(sampler_GrainTex);

            CBUFFER_START(UnityPerMaterial)
                float4 _BaseMap_ST;
                half4 _BaseColor;
                half4 _ShadowTint;
                half _Bands;
                half _ShadowCut;
                half _LightCut;
                half _Softness;
                half _RimStrength;
                half _RimPower;
                half4 _EmissionColor;
                float _GrainScale;
                half _GrainStrength;
                half _Cutoff;
            CBUFFER_END

            struct Attributes
            {
                float4 positionOS : POSITION;
                float3 normalOS   : NORMAL;
                float2 uv         : TEXCOORD0;
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float2 uv         : TEXCOORD0;
                float3 positionWS : TEXCOORD1;
                half3  normalWS   : TEXCOORD2;
                half   fogFactor  : TEXCOORD3;
            };

            Varyings vert(Attributes v)
            {
                Varyings o;
                VertexPositionInputs pos = GetVertexPositionInputs(v.positionOS.xyz);
                VertexNormalInputs nrm = GetVertexNormalInputs(v.normalOS);

                o.positionCS = pos.positionCS;
                o.positionWS = pos.positionWS;
                o.normalWS = nrm.normalWS;
                o.uv = TRANSFORM_TEX(v.uv, _BaseMap);
                o.fogFactor = ComputeFogFactor(pos.positionCS.z);
                return o;
            }

            // Turns a 0..1 light amount into flat tone bands.
            half ToonRamp(half amount)
            {
                half t1 = smoothstep(_ShadowCut - _Softness, _ShadowCut + _Softness, amount);
                half t2 = smoothstep(_LightCut - _Softness, _LightCut + _Softness, amount);
                return (_Bands > 2.5h) ? (t1 + t2) * 0.5h : t1;
            }

            half4 frag(Varyings i) : SV_Target
            {
                half4 tex = SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, i.uv);
                half3 baseCol = tex.rgb * _BaseColor.rgb;
                half3 N = normalize(i.normalWS);

                InputData inputData = (InputData)0;
                inputData.positionWS = i.positionWS;
                inputData.normalWS = N;
                inputData.viewDirectionWS = GetWorldSpaceNormalizeViewDir(i.positionWS);
                inputData.shadowCoord = TransformWorldToShadowCoord(i.positionWS);
                inputData.normalizedScreenSpaceUV = GetNormalizedScreenSpaceUV(i.positionCS);

                half4 shadowMask = half4(1, 1, 1, 1);
                AmbientOcclusionFactor aoFactor = (AmbientOcclusionFactor)0;
                aoFactor.indirectAmbientOcclusion = 1;
                aoFactor.directAmbientOcclusion = 1;

                half3 lightAccum = 0;

                // Main light (the sun)
                Light mainLight = GetMainLight(inputData.shadowCoord, inputData.positionWS, shadowMask);
                half mainAmount = saturate(dot(N, mainLight.direction)) * mainLight.shadowAttenuation;
                lightAccum += mainLight.color * ToonRamp(mainAmount);

                // Lamps and other point/spot lights
                #if defined(_ADDITIONAL_LIGHTS)
                    uint pixelLightCount = GetAdditionalLightsCount();
                    LIGHT_LOOP_BEGIN(pixelLightCount)
                        Light l = GetAdditionalLight(lightIndex, inputData, shadowMask, aoFactor);
                        half atten = saturate(l.distanceAttenuation * l.shadowAttenuation);
                        half amount = saturate(dot(N, l.direction)) * atten;
                        lightAccum += l.color * ToonRamp(amount);
                    LIGHT_LOOP_END
                #endif

                // Ambient is tinted by the shadow colour so shadows are never dead black.
                half3 ambient = SampleSH(N);
                half3 color = baseCol * (_ShadowTint.rgb * ambient + lightAccum);

                // Rim light
                half rim = pow(1.0h - saturate(dot(N, inputData.viewDirectionWS)), _RimPower) * _RimStrength;
                color += rim * baseCol;

                // Paper grain in screen space
                float2 grainUV = inputData.normalizedScreenSpaceUV * _ScreenParams.xy / max(_GrainScale, 1.0);
                half grain = SAMPLE_TEXTURE2D(_GrainTex, sampler_GrainTex, grainUV).r - 0.5h;
                color *= 1.0h + grain * _GrainStrength;

                color += _EmissionColor.rgb;
                color = MixFog(color, i.fogFactor);

                return half4(color, 1);
            }
            ENDHLSL
        }

        // Shared passes from URP Lit: shadows, depth and normals (needed by the outline).
        UsePass "Universal Render Pipeline/Lit/ShadowCaster"
        UsePass "Universal Render Pipeline/Lit/DepthOnly"
        UsePass "Universal Render Pipeline/Lit/DepthNormals"
    }
}
