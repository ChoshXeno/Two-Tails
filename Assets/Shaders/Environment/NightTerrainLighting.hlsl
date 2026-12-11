#include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
#include "../../prototype/Shaders/PrototypeVisibility.hlsl"
float4 _AnimalMaterialTuning;

half4 NightTerrainPBR(InputData data, half3 albedo, half metallic, half3 specular,
    half smoothness, half occlusion, half3 emission, half alpha)
{
    half4 lit = UniversalFragmentPBR(data, albedo, metallic, specular, smoothness, occlusion, emission, alpha);
    if (_AnimalVisionEnabled < .5 || _AnimalFox.w > .5) return lit;
    float visible = AnimalVisibility(data.positionWS);
    // Use the same cluster coordinates as the terrain PBR pass.
    float localLight = 0;
    UNITY_BRANCH
    if (visible < 1)
        localLight = AnimalLocalLight(data.positionWS, data.normalizedScreenSpaceUV);
    half strength = _AnimalFox.x > .5 ? _AnimalMaterialTuning.y : _AnimalMaterialTuning.x;
    half hemi = .35 + .65 * saturate(dot(data.normalWS, normalize(half3(-.4,.8,-.3))));
    lit.rgb += albedo * lerp(half3(1,1,1), _AnimalNightTint.rgb, .45) * strength * hemi;
    lit.rgb = AnimalFinish(lit.rgb, visible, localLight);
    return lit;
}

// Leave splat blending, additive layer weighting, basemaps and URP PBR in the package.
#define UniversalFragmentPBR NightTerrainPBR
#include "Packages/com.unity.render-pipelines.universal/Shaders/Terrain/TerrainLitPasses.hlsl"
#undef UniversalFragmentPBR
