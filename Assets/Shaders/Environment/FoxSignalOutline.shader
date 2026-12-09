Shader "Hidden/Two Tails/Fox Signal Outline"
{
    SubShader
    {
        Tags { "RenderPipeline" = "UniversalPipeline" }
        Cull Off
        ZWrite Off
        ZTest Always

        HLSLINCLUDE
        #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
        #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/DeclareDepthTexture.hlsl"

        TEXTURE2D(_FoxSignalAlphaMap);
        SAMPLER(sampler_FoxSignalAlphaMap);
        TEXTURE2D(_FoxSignalMask);
        float4 _FoxSignalAlphaST, _FoxSignalMaskSize, _FoxSignalTint;
        float _FoxSignalStrength, _FoxSignalCutoff;

        struct Attributes { float3 positionOS : POSITION; float2 uv : TEXCOORD0; };
        struct Varyings { float4 positionCS : SV_POSITION; float2 uv : TEXCOORD0; };

        Varyings MeshVertex(Attributes input)
        {
            Varyings output;
            output.positionCS = TransformObjectToHClip(input.positionOS);
            output.uv = input.uv * _FoxSignalAlphaST.xy + _FoxSignalAlphaST.zw;
            return output;
        }

        half MaskValue(Varyings input)
        {
            if (_FoxSignalCutoff > 0)
                clip(SAMPLE_TEXTURE2D(_FoxSignalAlphaMap, sampler_FoxSignalAlphaMap, input.uv).a - _FoxSignalCutoff);
            return _FoxSignalStrength;
        }

        half2 VisibleMask(Varyings input) : SV_Target
        {
            float depth = SampleSceneDepth(input.positionCS.xy * _FoxSignalMaskSize.xy);
            float sceneEye = LinearEyeDepth(depth, _ZBufferParams);
            float objectEye = LinearEyeDepth(input.positionCS.z, _ZBufferParams);
            half coverage = MaskValue(input);
            return half2(coverage, objectEye <= sceneEye + .015 ? coverage : 0);
        }

        half2 FullMask(Varyings input) : SV_Target { return MaskValue(input).xx; }

        float4 ScreenVertex(uint id : SV_VertexID) : SV_POSITION
        {
            return GetFullScreenTriangleVertexPosition(id);
        }

        half2 SampleMask(float2 uv)
        {
            return SAMPLE_TEXTURE2D(_FoxSignalMask, sampler_PointClamp, uv).rg;
        }

        half4 Outline(float4 position : SV_POSITION) : SV_Target
        {
            float2 uv = position.xy * _FoxSignalMaskSize.xy;
            if (SampleMask(uv).r > 0) return 0;
            half edge = 0;
            [unroll] for (int direction = 0; direction < 8; direction++)
            {
                float angle = direction * 0.78539816339;
                float2 stepUV = float2(cos(angle), sin(angle)) * _FoxSignalMaskSize.xy;
                [unroll] for (int pixel = 1; pixel <= 6; pixel++)
                    if (pixel <= _FoxSignalMaskSize.z)
                        edge = max(edge, SampleMask(uv + stepUV * pixel).g);
            }
            // Small gaps between adjoining planks should not turn into interior outlines.
            [unroll] for (int axis = 0; axis < 4; axis++)
            {
                float angle = axis * 0.78539816339;
                float2 delta = float2(cos(angle), sin(angle)) * _FoxSignalMaskSize.xy * 2;
                if (SampleMask(uv + delta).r > 0 && SampleMask(uv - delta).r > 0)
                    return 0;
            }
            return half4(_FoxSignalTint.rgb, edge);
        }
        ENDHLSL

        Pass
        {
            Blend One One
            BlendOp Max
            HLSLPROGRAM
            #pragma vertex MeshVertex
            #pragma fragment VisibleMask
            ENDHLSL
        }
        Pass
        {
            Blend One One
            BlendOp Max
            HLSLPROGRAM
            #pragma vertex MeshVertex
            #pragma fragment FullMask
            ENDHLSL
        }
        Pass
        {
            Blend SrcAlpha OneMinusSrcAlpha, Zero One
            HLSLPROGRAM
            #pragma vertex ScreenVertex
            #pragma fragment Outline
            ENDHLSL
        }
    }
}
