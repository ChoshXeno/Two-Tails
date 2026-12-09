#ifndef TWO_TAILS_PAINTED_FOLIAGE_SILHOUETTE
#define TWO_TAILS_PAINTED_FOLIAGE_SILHOUETTE

#include "Assets/prototype/Shaders/PrototypeReveal.hlsl"

float _PaintedFoliageSilhouette;

void PaintedFoliageSurface_float(float3 BaseColor, float3 Specular, float Smoothness, float3 PositionWS,
    out float3 ColorOut, out float3 SpecularOut, out float SmoothnessOut)
{
    float visible = _PaintedFoliageSilhouette > .5 ? AnimalVisibility(PositionWS) : 1.0;
    ColorOut = BaseColor * visible;
    SpecularOut = Specular * visible;
    SmoothnessOut = Smoothness * visible;
}

void PaintedFoliageSurface_half(half3 BaseColor, half3 Specular, half Smoothness, float3 PositionWS,
    out half3 ColorOut, out half3 SpecularOut, out half SmoothnessOut)
{
    half visible = _PaintedFoliageSilhouette > .5 ? AnimalVisibility(PositionWS) : 1.0h;
    ColorOut = BaseColor * visible;
    SpecularOut = Specular * visible;
    SmoothnessOut = Smoothness * visible;
}

#endif
