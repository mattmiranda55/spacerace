// Sun, sky, mirrored sky and haze on a surface. Needs URP's Lighting.hlsl and Air.hlsl first.
#ifndef SPACE_RACE_LIT
#define SPACE_RACE_LIT

half4 Lit(float4 clip, float3 world, float3 normal, half3 color, half metal, half rough, half open, half3 glow)
{
    InputData place = (InputData)0;
    place.positionWS = world;
    place.positionCS = clip;
    place.normalWS = normal;
    place.viewDirectionWS = GetWorldSpaceNormalizeViewDir(world);
    place.shadowCoord = TransformWorldToShadowCoord(world);
    place.bakedGI = LightFromSky(normal);
    place.normalizedScreenSpaceUV = GetNormalizedScreenSpaceUV(clip);
    place.shadowMask = 1;
    place.preExposureMultiplier = GetPreExposureMultiplier();

    SurfaceData surface = (SurfaceData)0;
    surface.albedo = color;
    surface.metallic = metal;
    surface.smoothness = 1 - rough;
    surface.occlusion = open;
    surface.alpha = 1;
    BRDFData finish = InitializeBRDFData(surface, false, false);
    half3 mirrored = Mirrored(place.viewDirectionWS, normal, rough) * EnvironmentBRDFSpecular(finish, Pow4(1 - saturate(dot(normal, place.viewDirectionWS)))) * open;
    #if defined(_SCREEN_SPACE_OCCLUSION)
        mirrored *= GetScreenSpaceAmbientOcclusion(place.normalizedScreenSpaceUV).indirectAmbientOcclusion;
    #endif
    surface.emission = glow + mirrored;
    return half4(Hazy(UniversalFragmentPBR(place, surface, false, true, false, false, true, false, false).rgb, world), 1);
}
#endif
