Shader "WhatStays/OutlineFullscreen"
{
    Properties
    {
        _OutlineColor ("Outline Color", Color) = (0.07, 0.05, 0.04, 1)
        _Thickness ("Thickness (pixels)", Range(0.5, 4)) = 1.0
        _DepthThreshold ("Depth Threshold", Range(0.001, 0.5)) = 0.06
        _NormalThreshold ("Normal Threshold", Range(0.05, 2)) = 0.5
        _FadeStart ("Fade Start (metres)", Float) = 20
        _FadeEnd ("Fade End (metres)", Float) = 50
    }

    SubShader
    {
        Tags { "RenderType" = "Opaque" "RenderPipeline" = "UniversalPipeline" }

        ZWrite Off
        ZTest Always
        Cull Off
        Blend Off

        Pass
        {
            Name "Outline"

            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.core/Runtime/Utilities/Blit.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/DeclareDepthTexture.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/DeclareNormalsTexture.hlsl"

            CBUFFER_START(UnityPerMaterial)
                half4 _OutlineColor;
                float _Thickness;
                float _DepthThreshold;
                float _NormalThreshold;
                float _FadeStart;
                float _FadeEnd;
            CBUFFER_END

            float LinearDepthAt(float2 uv)
            {
                return LinearEyeDepth(SampleSceneDepth(uv), _ZBufferParams);
            }

            half4 Frag(Varyings input) : SV_Target
            {
                UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(input);

                float2 uv = input.texcoord;
                half4 color = SAMPLE_TEXTURE2D_X(_BlitTexture, sampler_LinearClamp, uv);

                float2 texel = _BlitTexture_TexelSize.xy * _Thickness;
                float2 uv0 = uv + texel * float2(-1, -1);
                float2 uv1 = uv + texel * float2( 1,  1);
                float2 uv2 = uv + texel * float2(-1,  1);
                float2 uv3 = uv + texel * float2( 1, -1);

                // Roberts cross on linear depth
                float d0 = LinearDepthAt(uv0);
                float d1 = LinearDepthAt(uv1);
                float d2 = LinearDepthAt(uv2);
                float d3 = LinearDepthAt(uv3);
                float centre = LinearDepthAt(uv);

                float depthDiff = sqrt((d1 - d0) * (d1 - d0) + (d3 - d2) * (d3 - d2));
                float depthRatio = depthDiff / max(centre * _DepthThreshold, 1e-4);
                float depthEdge = smoothstep(0.6, 1.0, depthRatio);

                // Roberts cross on normals
                half3 n0 = SampleSceneNormals(uv0);
                half3 n1 = SampleSceneNormals(uv1);
                half3 n2 = SampleSceneNormals(uv2);
                half3 n3 = SampleSceneNormals(uv3);

                float normalDiff = sqrt(dot(n1 - n0, n1 - n0) + dot(n3 - n2, n3 - n2));
                float normalEdge = smoothstep(_NormalThreshold * 0.8, _NormalThreshold, normalDiff);

                // Fade out with distance so far geometry does not shimmer
                float fade = 1.0 - smoothstep(_FadeStart, max(_FadeEnd, _FadeStart + 0.01), centre);

                float edge = saturate(max(depthEdge, normalEdge)) * fade;
                color.rgb = lerp(color.rgb, _OutlineColor.rgb, edge * _OutlineColor.a);
                return color;
            }
            ENDHLSL
        }
    }
}
