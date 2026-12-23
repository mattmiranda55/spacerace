// Two colors mixed by noise and lit by the sun and sky. Matches what the Blender scripts in art/outer-banks do.
Shader "Space Race/Surface"
{
    Properties
    {
        _ColorA ("Color A", Color) = (1, 1, 1, 1)
        _ColorB ("Color B", Color) = (1, 1, 1, 1)
        [HDR] _Glow ("Glow", Color) = (0, 0, 0, 1)
        _Rough ("Roughness", Range(0, 1)) = 0.5
        _Metal ("Metal", Range(0, 1)) = 0
        _Lumps ("Lumps per meter, each way", Vector) = (1, 1, 1, 0)
        _Mix ("Where A ends and B starts", Vector) = (0.35, 0.65, 0, 0)
        _Bump ("Bump height, meters", Float) = 0
        _Streak ("How dark streaks of dirt get. Over 0, vertex color is dirt too", Range(0, 1)) = 0
        [NoScaleOffset] _Noise ("Noise", 3D) = "" {}
        [Enum(UnityEngine.Rendering.CullMode)] _Cull ("Cull", Float) = 2

        [Toggle(_DUNE)] _Dune ("Sand, scrub and wet sand by vertex color", Float) = 0
        _ScrubA ("Scrub A", Color) = (1, 1, 1, 1)
        _ScrubB ("Scrub B", Color) = (1, 1, 1, 1)
        _WetA ("Wet sand A", Color) = (1, 1, 1, 1)
        _WetB ("Wet sand B", Color) = (1, 1, 1, 1)
    }
    SubShader
    {
        Tags { "RenderPipeline" = "UniversalPipeline" "RenderType" = "Opaque" "Queue" = "Geometry" }
        Cull [_Cull]

        HLSLINCLUDE
        #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

        CBUFFER_START(UnityPerMaterial)
            half4 _ColorA, _ColorB, _Glow, _ScrubA, _ScrubB, _WetA, _WetB;
            float4 _Lumps, _Mix;
            half _Rough, _Metal, _Streak;
            float _Bump, _Cull, _Dune;
        CBUFFER_END
        TEXTURE3D(_Noise);
        SAMPLER(sampler_Noise);

        struct Corner { float3 place : POSITION; float3 normal : NORMAL; half4 color : COLOR; };
        struct Point
        {
            float4 clip : SV_POSITION;
            float3 world : TEXCOORD0;
            float3 normal : TEXCOORD1;
            half4 color : TEXCOORD2;
            float3 own : TEXCOORD3; // Where it is on the model, in meters
        };

        Point Place(Corner corner)
        {
            Point p;
            p.world = TransformObjectToWorld(corner.place);
            p.clip = TransformWorldToHClip(p.world);
            p.normal = TransformObjectToWorldNormal(corner.normal);
            p.color = corner.color;
            p.own = corner.place;
            return p;
        }

        half3 Facing(float3 normal, bool front)
        {
            return normalize(normal) * (front || _Cull > 0.5 ? 1 : -1);
        }
        ENDHLSL

        Pass
        {
            Name "Forward"
            Tags { "LightMode" = "UniversalForward" }

            HLSLPROGRAM
            #pragma target 3.5
            #pragma vertex Place
            #pragma fragment Paint
            #pragma shader_feature_local_fragment _DUNE
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE
            #pragma multi_compile_fragment _ _SHADOWS_SOFT _SHADOWS_SOFT_LOW _SHADOWS_SOFT_MEDIUM _SHADOWS_SOFT_HIGH
            #pragma multi_compile_fragment _ _SCREEN_SPACE_OCCLUSION
            #pragma multi_compile_fragment _ _ADDITIONAL_LIGHTS
            #pragma multi_compile_fragment _ _CLUSTER_LIGHT_LOOP
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
            #include "Air.hlsl"

            // The noise repeats every 8 lumps. The second, turned copy hides that and adds the fine grain.
            float Lumpy(float3 at)
            {
                float broad = SAMPLE_TEXTURE3D(_Noise, sampler_Noise, at / 8).r;
                float fine = SAMPLE_TEXTURE3D(_Noise, sampler_Noise, float3(at.x * 0.8 - at.z * 0.6, at.y, at.x * 0.6 + at.z * 0.8) * 0.7).r;
                return broad + (fine - 0.5) * 0.35;
            }

            float3 Bumped(float3 normal, float3 world, float height)
            {
                float3 dx = ddx(world), dy = ddy(world);
                float3 r1 = cross(dy, normal), r2 = cross(normal, dx);
                float area = dot(dx, r1);
                float3 slope = sign(area) * (ddx(height) * r1 + ddy(height) * r2);
                return normalize(abs(area) * normal - slope);
            }

            half4 Paint(Point p, bool front : SV_IsFrontFace) : SV_Target
            {
                float lump = Lumpy(p.own * _Lumps.xyz);
                half3 color = lerp(_ColorA.rgb, _ColorB.rgb, saturate((lump - _Mix.x) / (_Mix.y - _Mix.x)));
                half rough = _Rough;
                #if _DUNE
                    float wide = Lumpy(p.own * 0.31);
                    float mottled = saturate((wide - 0.35) / 0.3);
                    float grown = saturate(p.color.r * 1.6 + Lumpy(p.own * 1.7) * 1.6 - 1.3);
                    color = lerp(color, lerp(_ScrubA.rgb, _ScrubB.rgb, mottled), grown);
                    color = lerp(color, lerp(_WetA.rgb, _WetB.rgb, mottled), p.color.g);
                    rough = lerp(rough, 0.35, p.color.g);
                #endif
                if (_Streak > 0)
                {
                    float run = SAMPLE_TEXTURE3D(_Noise, sampler_Noise, p.own * float3(1, 0.044, 1)).r;
                    half dirt = saturate(p.color.r * 0.6 + smoothstep(0.45, 0.75, run) * _Streak);
                    color *= lerp(1, half3(0.3, 0.26, 0.22), dirt);
                    rough = lerp(rough, 0.8, dirt);
                }
                float3 normal = Facing(p.normal, front);
                if (_Bump > 0) normal = Bumped(normal, p.world, lump * _Bump);

                InputData place = (InputData)0;
                place.positionWS = p.world;
                place.positionCS = p.clip;
                place.normalWS = normal;
                place.viewDirectionWS = GetWorldSpaceNormalizeViewDir(p.world);
                place.shadowCoord = TransformWorldToShadowCoord(p.world);
                place.bakedGI = LightFromSky(normal);
                place.normalizedScreenSpaceUV = GetNormalizedScreenSpaceUV(p.clip);
                place.shadowMask = 1;
                place.preExposureMultiplier = GetPreExposureMultiplier();

                SurfaceData surface = (SurfaceData)0;
                surface.albedo = color;
                surface.metallic = _Metal;
                surface.smoothness = 1 - rough;
                surface.occlusion = 1;
                surface.alpha = 1;
                BRDFData finish = InitializeBRDFData(surface, false, false);
                half3 mirrored = Mirrored(place.viewDirectionWS, normal, rough) * EnvironmentBRDFSpecular(finish, Pow4(1 - saturate(dot(normal, place.viewDirectionWS))));
                #if defined(_SCREEN_SPACE_OCCLUSION)
                    mirrored *= GetScreenSpaceAmbientOcclusion(place.normalizedScreenSpaceUV).indirectAmbientOcclusion;
                #endif
                surface.emission = _Glow.rgb + mirrored;
                return half4(Hazy(UniversalFragmentPBR(place, surface, false, true, false, false, true, false, false).rgb, p.world), 1);
            }
            ENDHLSL
        }

        Pass
        {
            Name "Shadow"
            Tags { "LightMode" = "ShadowCaster" }
            ColorMask 0

            HLSLPROGRAM
            #pragma vertex Cast
            #pragma fragment Nothing
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Shadows.hlsl"
            float3 _LightDirection;

            float4 Cast(Corner corner) : SV_POSITION
            {
                float3 world = TransformObjectToWorld(corner.place), normal = TransformObjectToWorldNormal(corner.normal);
                return ApplyShadowClamping(TransformWorldToHClip(ApplyShadowBias(world, normal, _LightDirection)));
            }
            half4 Nothing() : SV_Target { return 0; }
            ENDHLSL
        }

        Pass
        {
            Name "Depth"
            Tags { "LightMode" = "DepthOnly" }
            ColorMask R

            HLSLPROGRAM
            #pragma vertex Place
            #pragma fragment Depth
            half Depth(Point p) : SV_Target { return p.clip.z; }
            ENDHLSL
        }

        Pass
        {
            Name "Depth and normals"
            Tags { "LightMode" = "DepthNormals" }

            HLSLPROGRAM
            #pragma vertex Place
            #pragma fragment Normals
            half4 Normals(Point p, bool front : SV_IsFrontFace) : SV_Target { return half4(Facing(p.normal, front), 0); }
            ENDHLSL
        }
    }
}
