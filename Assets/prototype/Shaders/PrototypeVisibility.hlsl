#ifndef TWO_TAILS_VISIBILITY
#define TWO_TAILS_VISIBILITY
#include "PrototypeReveal.hlsl"
float AnimalLocalLight(float3 positionWS,float2 normalizedScreenSpaceUV)
{
 InputData inputData=(InputData)0;
 inputData.positionWS=positionWS;
 inputData.normalizedScreenSpaceUV=normalizedScreenSpaceUV;
 float amount=0;uint count=GetAdditionalLightsCount();
 LIGHT_LOOP_BEGIN(count)
  Light l=GetAdditionalLight(lightIndex,positionWS,half4(1,1,1,1));
  amount+=max(l.color.r,max(l.color.g,l.color.b))*l.distanceAttenuation*l.shadowAttenuation;
 LIGHT_LOOP_END
 return saturate(amount);
}
half3 AnimalFinish(half3 lit,float visible,float localLight)
{
 float lightReveal=smoothstep(0,max(_AnimalLightFadeWidth,.001),saturate(localLight));
 float combinedReveal=max(visible,lightReveal);
 // Multiplication after PBR also removes reflection-probe/specular leakage at exactly zero visibility.
 if(_AnimalVisionEnabled>.5&&combinedReveal<=.00001)return 0;
 if(_AnimalVisionEnabled>.5)lit*=saturate(combinedReveal);
 if(_AnimalFox.x>.5)lit=pow(max(lit*_AnimalFox.y,0),1/max(_AnimalFox.z,.1));
 return lit;
}
#endif

