// The whole ground: sea, beaches, scrub and forest from the coast map. Always lit as if it were late afternoon, so there's something to see all the way round.
Shader "Space Race/Planet"
{
    Properties
    {
        [NoScaleOffset] _Noise ("Noise", 3D) = "" {}
        [NoScaleOffset] _Coast ("Kilometers inside the land: near, wide", 2D) = "black" {}
        _SandA ("Sand A", Color) = (1, 1, 1, 1)
        _SandB ("Sand B", Color) = (1, 1, 1, 1)
        _ScrubA ("Scrub A", Color) = (1, 1, 1, 1)
        _ScrubB ("Scrub B", Color) = (1, 1, 1, 1)
        _ForestA ("Forest A", Color) = (0.16, 0.2, 0.11, 1)
        _ForestB ("Forest B", Color) = (0.36, 0.35, 0.2, 1)
        _Shallow ("Shallow sea", Color) = (0.36, 0.55, 0.54, 1)
        _Deep ("Deep sea", Color) = (0.11, 0.27, 0.4, 1)
        // For the patch that a crater is in: its number, from 1.
        [HideInInspector] _Dug ("Crater", Float) = 0
    }
    SubShader
    {
        Tags { "RenderPipeline" = "UniversalPipeline" "RenderType" = "Opaque" "Queue" = "Geometry+10" }

        HLSLINCLUDE
        #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
        CBUFFER_START(UnityPerMaterial)
            half4 _SandA, _SandB, _ScrubA, _ScrubB, _ForestA, _ForestB, _Shallow, _Deep;
            float _Dug;
        CBUFFER_END
        TEXTURE3D(_Noise);
        SAMPLER(sampler_Noise);
        TEXTURE2D(_Coast);
        SAMPLER(sampler_Coast);
        float4 _Hole; // The site's turn as cosine and sine, half its size in meters, and how far toward the sea it reaches

        #include "Crater.hlsl"
        float4 _CraterMap[MOST_CRATERS];    // Where on the map its middle is
        float4 _CraterAcross[MOST_CRATERS]; // From meters on the map to where the patch ends, at 1

        struct Corner { float3 place : POSITION; float3 normal : NORMAL; float2 tile : TEXCOORD0; float2 map : TEXCOORD1; };
        struct Point
        {
            float4 clip : SV_POSITION;
            float3 world : TEXCOORD0;
            float3 normal : TEXCOORD1;
            float2 meters : TEXCOORD2; // Less whole 20 km squares
            float2 map : TEXCOORD3;    // Kilometers east and north of the pad
        };

        Point Place(Corner corner)
        {
            Point p;
            p.world = TransformObjectToWorld(corner.place);
            p.clip = TransformWorldToHClip(p.world);
            p.normal = TransformObjectToWorldNormal(corner.normal);
            p.meters = corner.tile * 100;
            p.map = corner.map;
            return p;
        }

        // Leaves room for the modeled site and for craters.
        void Cut(Point p)
        {
            float2 at = p.map * 1000, turned = float2(at.x * _Hole.x - at.y * _Hole.y, at.x * _Hole.y + at.y * _Hole.x);
            clip(max(max(abs(turned.x), abs(turned.y)) - _Hole.z, at.x - _Hole.w));
            if (_Dug > 0) return;
            [loop] for (int i = 0; i < (int)_Craters; i++)
            {
                float2 from = (p.map - _CraterMap[i].xy) * 1000;
                float2 out1 = float2(dot(from, _CraterAcross[i].xy), dot(from, _CraterAcross[i].zw));
                clip(dot(out1, out1) - 0.97);
            }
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
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE
            #pragma multi_compile_fragment _ _SHADOWS_SOFT _SHADOWS_SOFT_LOW _SHADOWS_SOFT_MEDIUM _SHADOWS_SOFT_HIGH
            #pragma multi_compile_fragment _ _SCREEN_SPACE_OCCLUSION
            #pragma multi_compile_fragment _ _ADDITIONAL_LIGHTS
            #pragma multi_compile_fragment _ _CLUSTER_LIGHT_LOOP
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
            #include "Air.hlsl"
            #include "Grain.hlsl"
            #include "Shore.hlsl"
            #include "Lamps.hlsl"

            // How far inside any land, and inside land that isn't a sandy island.
            float2 Inland(float2 map, float2 meters)
            {
                float3 maps = SAMPLE_TEXTURE2D(_Coast, sampler_Coast, map / 64 + 0.5).rgb;
                float wide = SAMPLE_TEXTURE2D(_Coast, sampler_Coast, map / 800 + 0.5).g;
                float away = max(abs(map.x), abs(map.y));
                float ragged = (Lumps(meters, 3, 0.3) - 0.5) * 2 + (Lumps(meters, 17, 0.7) - 0.5) * 0.7 + (Lumps(meters, 90, 0.4) - 0.5) * 0.25;
                float2 near = maps.rb + ragged * 0.35 * saturate((length(map) - 1) / 3);
                float far = lerp(wide + ragged * 1.5, -60, smoothstep(360, 395, away));
                return lerp(near, far, smoothstep(24, 31, away));
            }

            half4 Paint(Point p) : SV_Target
            {
                Cut(p);
                float2 inside = Inland(p.map, p.meters);
                float inland = inside.x;
                float3 normal = normalize(p.normal), view = normalize(-p.world);
                float away = length(p.world);
                float sharp = max(fwidth(inland), 0.004);

                float broad = Lumps(p.meters, 60, 0.1) * 0.6 + Lumps(p.meters, 300, 0.1) * 0.4, mid = Lumps(p.meters, 1250, 0.5), wide = Lumps(p.meters, 25, 0.9);
                half3 sand = lerp(_SandA.rgb, _SandB.rgb, saturate((mid - 0.35) / 0.3));
                half3 scrub = lerp(_ScrubA.rgb, _ScrubB.rgb, saturate((broad - 0.35) / 0.3));
                half3 forest = lerp(_ForestA.rgb, _ForestB.rgb, saturate((Lumps(p.meters, 4, 0.8) * 0.5 + wide * 0.3 + broad * 0.2 - 0.42) / 0.16));
                float grown = saturate((broad * 0.8 + mid * 0.2 - 0.47) * 9) * smoothstep(0.02, 0.12, inland);
                half3 land = lerp(sand, scrub, grown);
                land = lerp(land, forest, smoothstep(0.1, 0.5, inside.y + (wide - 0.5) * 0.6));
                Shore shore = ShoreAt(p.meters, inland, away);
                land *= lerp(1, half3(0.6, 0.6, 0.6), shore.wet);
                float height = 0;
                float2 tilt = 0;
                GrainyGround(p.meters, away, grown, shore.wet, land, height, tilt);
                half rough1 = 1, open = 1;
                if (_Craters > 0) Cratered(p.world, normal, false, land, rough1, open);
                // The light is made for flat ground, so a slope is measured against that.
                float3 plain = _Dug > 0 ? _CraterFrom[(int)_Dug - 1][1].xyz : normal;
                float3 east = normalize(cross(normal, float3(0.31, 0.95, 0.02))), north = cross(east, normal);

                float shadow = GetMainLight(TransformWorldToShadowCoord(p.world)).shadowAttenuation;
                half3 sky = LightFromSky(normal);
                #if defined(_SCREEN_SPACE_OCCLUSION)
                    sky *= GetScreenSpaceAmbientOcclusion(GetNormalizedScreenSpaceUV(p.clip)).indirectAmbientOcclusion;
                #endif
                // The sky's light is left at its strength on the ground, however high the camera is.
                half3 day = half3(0.225, 0.29, 0.41);
                half3 sun = lerp(_GroundSun.rgb * 0.26, half3(0.62, 0.55, 0.48), FromAbove());
                float3 rough = normalize(Bumped(normal, p.world, height) + east * tilt.x + north * tilt.y);
                float high = max(dot(plain, _MainLightPosition.xyz), 0.12);
                sun *= clamp(1 + (dot(rough, _MainLightPosition.xyz) - dot(plain, _MainLightPosition.xyz)) / high, 0.2, 2.5);
                half3 light = sun * shadow + lerp(day, sky, exp(-away / 2000) * _Height.w) * open + Lamps(p.world, normal, p.clip);
                half3 color = land * light;

                float2 wave = float2(Lumps(p.meters, 700, 0.2) - 0.5, Lumps(p.meters, 700, 0.6) - 0.5) * 0.25 * exp(-away / 3000);
                wave += shore.tilt;
                float3 facing = normalize(normal + east * wave.x + north * wave.y);
                float level = saturate(dot(facing, view)), mirror = 0.02 + 0.98 * pow(1 - level, 5) * 0.6;
                float3 up = mul((float3x3)_SkyFromWorld, reflect(-view, facing));
                half3 above = SAMPLE_TEXTURE2D_LOD(_ClearSky, sky_trilinear_repeatU_clampV_sampler, OnPicture(Around(float3(up.xy, abs(up.z) + 0.17))), 0).rgb;
                float glint = saturate(dot(facing, normalize(_MainLightPosition.xyz + view)));
                above = lerp(above, LowAir * 0.6, FromAbove());
                half3 deep = lerp(_Shallow.rgb, _Deep.rgb, saturate(-inland / 0.9));
                deep = lerp(land, deep, shore.cloudy);
                half3 sea = deep * light * 0.8 + above * mirror + _GroundSun.rgb * (pow(glint, 180) * 1.2 * shadow * saturate(dot(normal, _MainLightPosition.xyz) * 12));
                sea = lerp(sea, half3(1, 0.98, 0.94) * light * (1.35 + 0.8 * (Lumps(p.meters, 31000, 0.35) - 0.5)), shore.foam);
                // Wet sand shines a little.
                color += above * mirror * shore.wet * 0.35;
                color = lerp(sea, color, smoothstep(-sharp, sharp, inland - shore.reach));
                return half4(Hazy(color, p.world), 1);
            }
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
            half Depth(Point p) : SV_Target { Cut(p); return p.clip.z; }
            ENDHLSL
        }

        Pass
        {
            Name "Depth and normals"
            Tags { "LightMode" = "DepthNormals" }
            HLSLPROGRAM
            #pragma vertex Place
            #pragma fragment Normals
            half4 Normals(Point p) : SV_Target { Cut(p); return half4(normalize(p.normal), 0); }
            ENDHLSL
        }
    }
}
