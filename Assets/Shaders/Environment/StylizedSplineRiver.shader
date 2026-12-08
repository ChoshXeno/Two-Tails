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
        _WaveFrequency("Wave Frequency", Float) = 1
        _WaveStrength("Wave Strength", Range(0,2)) = .45
        _WaveAnimationSpeed("Wave Animation Speed", Float) = .25
        _WaveStretch("Wave Stretch", Float) = 1
        _Smoothness("Smoothness", Range(0,1)) = .77
        _SpecularIntensity("Specular Intensity", Range(0,2)) = .65
        _FresnelStrength("Fresnel Strength", Range(0,2)) = .3
        _FresnelPower("Fresnel Power", Float) = 4
        _EnvironmentReflectionIntensity("Environment Reflection Intensity", Range(0,1)) = .25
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
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/DeclareDepthTexture.hlsl"
            #include "../../prototype/Shaders/PrototypeVisibility.hlsl"
            float4 _AnimalMaterialTuning;
            CBUFFER_START(UnityPerMaterial)
            half4 _WaterColor, _FoamColor, _DeepColor;
            float4 _RiverTiling;
            float _FlowSpeed, _FoamIntensity, _FoamScale;
            float _Opacity, _PatternScale, _PatternIntensity, _IntersectionEnabled, _FoamWidth;
            float _FoamAnimationSpeed, _FoamSoftness, _EdgeEnabled, _EdgeWidth, _EdgeIntensity;
            float _WaveFrequency, _WaveStrength, _WaveAnimationSpeed, _WaveStretch;
            float _Smoothness, _SpecularIntensity, _FresnelStrength, _FresnelPower, _EnvironmentReflectionIntensity;
            CBUFFER_END
            TEXTURE2D(_WaveNormal); SAMPLER(sampler_WaveNormal);
            struct Attributes { float3 positionOS : POSITION; float3 normalOS : NORMAL; float4 tangentOS : TANGENT; float2 uv : TEXCOORD0; };
            struct Varyings { float4 positionCS : SV_POSITION; float3 positionWS : TEXCOORD0; float3 normalWS : TEXCOORD2; float3 tangentWS : TEXCOORD3; float3 bitangentWS : TEXCOORD4; float2 uv : TEXCOORD1; };
            Varyings Vert(Attributes input)
            {
                Varyings output;
                output.positionWS = TransformObjectToWorld(input.positionOS);
                output.positionCS = TransformWorldToHClip(output.positionWS);
                output.normalWS = TransformObjectToWorldNormal(input.normalOS);
                output.tangentWS = TransformObjectToWorldDir(input.tangentOS.xyz);
                output.bitangentWS = cross(output.normalWS, output.tangentWS) * input.tangentOS.w;
                output.uv = input.uv;
                return output;
            }
            half4 Frag(Varyings input) : SV_Target
            {
                float2 flow = float2(input.uv.x, input.uv.y - _Time.y * _FlowSpeed) * _RiverTiling.xy;
                float2 waveUV = flow * float2(1, 1 / max(_WaveStretch,.1)) * _WaveFrequency * _PatternScale;
                half3 a = UnpackNormal(SAMPLE_TEXTURE2D(_WaveNormal, sampler_WaveNormal,
                    waveUV + float2(0,-_Time.y * _WaveAnimationSpeed)));
                half3 b = UnpackNormal(SAMPLE_TEXTURE2D(_WaveNormal, sampler_WaveNormal,
                    waveUV * .35 + float2(.27,.43 - _Time.y * _WaveAnimationSpeed * .45)));
                // Bitgem's normal blend, with both layers transported in river UV space.
                half3 wave = normalize(half3(a.xy + b.xy, a.z * b.z));
                half3 normalWS = normalize(input.normalWS * wave.z +
                    (input.tangentWS * wave.x + input.bitangentWS * wave.y) * _WaveStrength);
                half3 viewDir = normalize(GetWorldSpaceViewDir(input.positionWS));
                Light mainLight = GetMainLight(TransformWorldToShadowCoord(input.positionWS));
                half3 halfDir = normalize(viewDir + mainLight.direction);
                half specular = pow(saturate(dot(normalWS, halfDir)), lerp(8, 128, _Smoothness))
                    * _SpecularIntensity * mainLight.distanceAttenuation * mainLight.shadowAttenuation;
                half fresnel = pow(1 - saturate(dot(normalWS, viewDir)), _FresnelPower) * _FresnelStrength;
                float gap = 1000;
                if (_IntersectionEnabled > .5)
                {
                    float2 screenUV = GetNormalizedScreenSpaceUV(input.positionCS);
                    float depth = SampleSceneDepth(screenUV);
                    // Match URP soft particles: sample the target pixel, then compare eye depths.
                    // No inverse projection of target-wide UVs into a split-camera viewport.
                    if (abs(depth - UNITY_RAW_FAR_CLIP_VALUE) > 1e-6)
                    {
                        float sceneEyeDepth = unity_OrthoParams.w == 0
                            ? LinearEyeDepth(depth, _ZBufferParams) : LinearDepthToEyeDepth(depth);
                        gap = max(0, sceneEyeDepth + TransformWorldToView(input.positionWS).z);
                    }
                }
                half noise = SAMPLE_TEXTURE2D(_WaveNormal, sampler_WaveNormal,
                    flow * _FoamScale + float2(0, -_Time.y * _FoamAnimationSpeed)).g;
                half contact = (1 - smoothstep(_FoamWidth * (1 - _FoamSoftness), _FoamWidth,
                    gap + noise * _FoamWidth * .5)) * _IntersectionEnabled;
                half edge = (1 - smoothstep(_EdgeWidth * .3, _EdgeWidth,
                    min(input.uv.x, 1 - input.uv.x))) * lerp(.6, 1, noise) * _EdgeEnabled * _EdgeIntensity;
                half3 color = lerp(_WaterColor.rgb, _DeepColor.rgb, saturate(gap / 3));
                color *= 1 + wave.x * _PatternIntensity;
                color += mainLight.color * specular + _FoamColor.rgb * fresnel * .3;
                color += GlossyEnvironmentReflection(reflect(-viewDir, normalWS), _Smoothness, 1)
                    * _EnvironmentReflectionIntensity * fresnel;
                half foam = saturate(max(contact, edge) * _FoamIntensity);
                color = lerp(color, _FoamColor.rgb, foam);
                float visibility = AnimalVisibility(input.positionWS);
                color = AnimalFinish(color, visibility, 0);
                if (_AnimalVisionEnabled > .5 && _AnimalFox.w < .5) color *= _AnimalMaterialTuning.z;
                return half4(color, lerp(_Opacity, 1, foam) * visibility);
            }
            ENDHLSL
        }
    }
}
