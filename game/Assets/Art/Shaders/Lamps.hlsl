// Light from flames and lamps on dull things. Needs URP's Lighting.hlsl first.
#ifndef SPACE_RACE_LAMPS
#define SPACE_RACE_LAMPS

half3 Lamps(float3 world, float3 normal, float4 clip)
{
    half3 sum = 0;
    #if defined(_ADDITIONAL_LIGHTS)
        InputData inputData = (InputData)0;
        inputData.positionWS = world;
        inputData.normalizedScreenSpaceUV = GetNormalizedScreenSpaceUV(clip);
        uint count = GetAdditionalLightsCount();
        LIGHT_LOOP_BEGIN(count)
            Light lamp = GetAdditionalLight(lightIndex, world);
            sum += lamp.color * (lamp.distanceAttenuation * saturate(dot(lamp.direction, normal)));
        LIGHT_LOOP_END
    #endif
    return sum;
}
#endif
