Shader "Two Tails/Stylized Spline River"
{
    Properties
    {
        _WaterColor("Water Color", Color) = (.05,.48,.63,1)
        _FoamColor("Foam Color", Color) = (.85,.96,1,1)
        _FlowSpeed("Flow Speed", Float) = 1
        _FoamIntensity("Foam Intensity", Range(0,1)) = .55
        _FoamScale("Foam Scale", Float) = 2
        _RiverTiling("UV Tiling", Vector) = (1,.35,0,0)
        _WaveNormal("Bitgem Wave Normal", 2D) = "bump" {}
        _DeepColor("Deep Water Color", Color) = (.049,.213,.453,1)
        _Opacity("Water Opacity", Range(0,1)) = .8
        _PatternScale("Surface Pattern Scale", Float) = 1
        _PatternIntensity("Surface Pattern Intensity", Range(0,1)) = .4
        _IntersectionEnabled("Enable Intersection Foam", Float) = 1
        _FoamWidth("Foam Distance", Float) = .35
        _FoamAnimationSpeed("Foam Animation Speed", Float) = .4
        _FoamSoftness("Foam Softness", Float) = .25
        _EdgeEnabled("Enable River Edge Foam", Float) = 1
        _EdgeWidth("Edge Foam Width (UV)", Float) = .035
        _EdgeIntensity("Edge Foam Intensity", Float) = .35
    }
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "RenderType"="Transparent" "Queue"="Transparent" }
        Pass
        {
            Tags { "LightMode"="UniversalForwardOnly" }
            Blend SrcAlpha OneMinusSrcAlpha
            ZWrite Off
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/DeclareDepthTexture.hlsl"
            #include "../../prototype/Shaders/PrototypeVisibility.hlsl"
            CBUFFER_START(UnityPerMaterial)
            half4 _WaterColor, _FoamColor, _DeepColor;
            float4 _RiverTiling;
            float _FlowSpeed, _FoamIntensity, _FoamScale;
            float _Opacity, _PatternScale, _PatternIntensity, _IntersectionEnabled, _FoamWidth;
            float _FoamAnimationSpeed, _FoamSoftness, _EdgeEnabled, _EdgeWidth, _EdgeIntensity;
            CBUFFER_END
            TEXTURE2D(_WaveNormal); SAMPLER(sampler_WaveNormal);
            struct Attributes { float3 positionOS : POSITION; float2 uv : TEXCOORD0; };
            struct Varyings { float4 positionCS : SV_POSITION; float3 positionWS : TEXCOORD0; float2 uv : TEXCOORD1; };
            Varyings Vert(Attributes input)
            {
                Varyings output;
                output.positionWS = TransformObjectToWorld(input.positionOS);
                output.positionCS = TransformWorldToHClip(output.positionWS);
                output.uv = input.uv;
                return output;
            }
            half4 Frag(Varyings input) : SV_Target
            {
                float2 flow = float2(input.uv.x, input.uv.y - _Time.y * _FlowSpeed) * _RiverTiling.xy;
                half3 a = UnpackNormal(SAMPLE_TEXTURE2D(_WaveNormal, sampler_WaveNormal, flow * _PatternScale));
                half3 b = UnpackNormal(SAMPLE_TEXTURE2D(_WaveNormal, sampler_WaveNormal,
                    flow * (_PatternScale * .35) + float2(.27,.43)));
                // Bitgem's normal blend, with both layers transported in river UV space.
                half3 wave = normalize(half3(a.xy + b.xy, a.z * b.z));
                float gap = 1000;
                if (_IntersectionEnabled > .5)
                {
                    float2 screenUV = GetNormalizedScreenSpaceUV(input.positionCS);
                    float depth = SampleSceneDepth(screenUV);
                    #if !UNITY_REVERSED_Z
                        depth = lerp(UNITY_NEAR_CLIP_VALUE, 1, depth);
                    #endif
                    float3 sceneWS = ComputeWorldSpacePosition(screenUV, depth, UNITY_MATRIX_I_VP);
                    gap = max(0, -TransformWorldToView(sceneWS).z + TransformWorldToView(input.positionWS).z);
                }
                half noise = SAMPLE_TEXTURE2D(_WaveNormal, sampler_WaveNormal,
                    flow * _FoamScale + float2(0, -_Time.y * _FoamAnimationSpeed)).g;
                half contact = (1 - smoothstep(_FoamWidth * (1 - _FoamSoftness), _FoamWidth,
                    gap + noise * _FoamWidth * .5)) * _IntersectionEnabled;
                half edge = (1 - smoothstep(_EdgeWidth * .3, _EdgeWidth,
                    min(input.uv.x, 1 - input.uv.x) + noise * _EdgeWidth * .5)) * _EdgeEnabled * _EdgeIntensity;
                half3 color = lerp(_WaterColor.rgb, _DeepColor.rgb, saturate(gap / 3));
                color *= 1 + wave.x * _PatternIntensity;
                half foam = saturate(max(contact, edge) * _FoamIntensity);
                color = lerp(color, _FoamColor.rgb, foam);
                float visibility = AnimalVisibility(input.positionWS);
                return half4(AnimalFinish(color, visibility, 0), lerp(_Opacity, 1, foam) * visibility);
            }
            ENDHLSL
        }
    }
}
