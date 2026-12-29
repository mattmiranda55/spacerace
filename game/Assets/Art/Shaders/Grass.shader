// Tufts of grass and sea oats, bent by the wind. SpaceRace.Drawing.Grass makes the blades and says where each tuft stands.
Shader "Space Race/Grass"
{
    Properties
    {
        _Low ("At the root", Color) = (0.17, 0.2, 0.09, 1)
        _Fresh ("Fresh blades", Color) = (0.42, 0.47, 0.22, 1)
        _Dry ("Dry blades", Color) = (0.76, 0.66, 0.4, 1)
        _Seed ("Seeds", Color) = (0.83, 0.69, 0.43, 1)
        [NoScaleOffset] _Noise ("Noise", 3D) = "" {}
    }
    SubShader
    {
        Tags { "RenderPipeline" = "UniversalPipeline" "RenderType" = "Opaque" "Queue" = "Geometry-10" }
        Cull Off

        HLSLINCLUDE
        #pragma target 4.5
        #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

        CBUFFER_START(UnityPerMaterial)
            half4 _Low, _Fresh, _Dry, _Seed;
        CBUFFER_END
        TEXTURE3D(_Noise);
        SAMPLER(sampler_Noise);

        #include "Crater.hlsl"

        struct Tuft { float3 place; float turn, size, rank, dry, bloom; };
        StructuredBuffer<Tuft> _Tufts;
        float4x4 _Meadow;  // From the site's model to the world
        float4 _MeadowEye; // The camera on the site's model, and how far away the last grass is
        float4 _Trodden;   // Feet on the site's model, and how far around them the grass bends
        float4 _Truck;     // The middle of the truck on the site's model, and how far to its sides the grass bends
        float4 _TruckAlong; // From there to its front, less that
        float _PixelWide;  // Of a pixel 1 m away, in meters

        struct Corner
        {
            float3 place : POSITION; // The middle of the blade
            float3 side : NORMAL;    // From there to its edge
            float4 kind : TEXCOORD0; // How far along the blade, a number of its own, and 1 for a stalk or 2 for seeds
            uint tuft : SV_InstanceID;
        };

        // The same as in SpaceRace.Drawing.Grass.
        float Share(float away, float last)
        {
            float share = away < 22 ? 1 : pow(22 / away, 1.15);
            return share * saturate((last - away) / (last * 0.25));
        }

        // Pushes a blade down and away from something that stands on it.
        void Bend(inout float3 place, float up, float3 root, float2 from, float bent, float height)
        {
            bent *= step(abs(root.y - height), 1.2);
            place.xz += from / max(length(from), 0.01) * bent * up * 0.8;
            place.y -= bent * up * 0.65;
        }

        float3 Blade(Corner corner, out float3 across, out float gone)
        {
            Tuft tuft = _Tufts[corner.tuft];
            float2 spin; sincos(tuft.turn, spin.x, spin.y);
            float3 middle = corner.place, side = corner.side;
            middle.xz = float2(middle.x * spin.y - middle.z * spin.x, middle.x * spin.x + middle.z * spin.y);
            side.xz = float2(side.x * spin.y - side.z * spin.x, side.x * spin.x + side.z * spin.y);

            float away = distance(tuft.place, _MeadowEye.xyz), share = Share(away, _MeadowEye.w);
            gone = saturate((share - tuft.rank) * 10);
            float along = corner.kind.x, height = tuft.size;
            if (_Craters > 0)
            {
                float2 lost = Mown(mul(_Meadow, float4(tuft.place, 1)).xyz);
                gone *= 1 - lost.x;
                height *= 1 - 0.75 * lost.y;
            }
            // Only some have stalks with seeds.
            if (corner.kind.z > 0.5 && corner.kind.y > tuft.bloom) gone = 0;
            middle *= height * gone;

            float gust = SAMPLE_TEXTURE3D_LOD(_Noise, sampler_Noise, float3(tuft.place.xz * 0.011 - _Time.y * float2(0.035, 0.012), _Time.y * 0.01), 0).r;
            float push = (0.1 + 0.55 * smoothstep(0.38, 0.68, gust)) * along * along * middle.y;
            float shiver = sin(_Time.y * (4 + 3 * corner.kind.y) + corner.kind.y * 40 + tuft.turn * 7) * 0.035 * along * along * middle.y;
            middle.xz += float2(0.94, 0.34) * push + float2(-0.34, 0.94) * shiver;
            middle.y -= push * push * 0.6;

            float3 place = tuft.place + middle;
            float2 from = place.xz - _Trodden.xz;
            Bend(place, middle.y, tuft.place, from, saturate(1 - length(from) / max(_Trodden.w, 0.001)), _Trodden.y);
            float2 by = place.xz - _Truck.xz;
            by -= _TruckAlong.xz * clamp(dot(by, _TruckAlong.xz) / max(dot(_TruckAlong.xz, _TruckAlong.xz), 0.001), -1, 1);
            Bend(place, middle.y * 1.3, tuft.place, by, saturate(2.5 * (1 - length(by) / max(_Truck.w, 0.001))), _Truck.y);

            // Never thinner than most of a pixel, so far blades don't flicker. The few that are left far away stand in for the rest.
            float wide = length(side), least = _PixelWide * away * 0.42;
            across = side / max(wide, 0.0001);
            wide *= clamp(pow(1 / max(share, 0.05), 0.55), 1, 3) * height;
            return place + across * (wide > 0 ? max(wide, least * step(0.00001, dot(corner.side, corner.side))) : 0) * step(0.001, gone);
        }
        ENDHLSL

        Pass
        {
            Name "Forward"
            Tags { "LightMode" = "UniversalForward" }

            HLSLPROGRAM
            #pragma vertex Grow
            #pragma fragment Paint
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE
            #pragma multi_compile_fragment _ _ADDITIONAL_LIGHTS
            #pragma multi_compile_fragment _ _CLUSTER_LIGHT_LOOP
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
            #include "Air.hlsl"
            #include "Lamps.hlsl"

            struct Point
            {
                float4 clip : SV_POSITION;
                float3 world : TEXCOORD0;
                half3 color : TEXCOORD1;
                half3 light : TEXCOORD2;
                half3 up : TEXCOORD3;
            };

            Point Grow(Corner corner)
            {
                Point p;
                float3 across; float gone;
                float3 place = Blade(corner, across, gone);
                Tuft tuft = _Tufts[corner.tuft];
                p.world = mul(_Meadow, float4(place, 1)).xyz;
                p.clip = TransformWorldToHClip(p.world);
                p.up = normalize(mul((float3x3)_Meadow, float3(0, 1, 0)));
                float3 side = mul((float3x3)_Meadow, across), view = normalize(p.world), sun = _MainLightPosition.xyz;
                float3 face = normalize(cross(side, p.up) + 0.0001);
                face *= dot(face, view) > 0 ? -1 : 1;

                float along = corner.kind.x;
                half3 blade = lerp(_Fresh.rgb, _Dry.rgb, saturate(tuft.dry + (corner.kind.y - 0.5) * 0.7 + along * along * 0.35));
                p.color = corner.kind.z > 1.5 ? _Seed.rgb : corner.kind.z > 0.5 ? _Dry.rgb : lerp(_Low.rgb, blade, smoothstep(0, 0.45, along));
                p.color *= 0.8 + 0.4 * frac(corner.kind.y * 7.3);
                if (_Craters > 0) p.color = lerp(p.color, half3(0.02, 0.018, 0.016), Mown(mul(_Meadow, float4(tuft.place, 1)).xyz).y * 0.9);

                float3 normal = normalize(p.up * 0.7 + face * 0.6);
                half open = lerp(0.3, 1, saturate(along * 1.6));
                // Blades glow when the sun is behind them.
                half through = pow(saturate(dot(view, sun)), 3) * 0.9;
                half facing = saturate(dot(normal, sun)) * 0.75 + abs(dot(face, sun)) * 0.25 + through;
                half shadow = MainLightRealtimeShadow(TransformWorldToShadowCoord(p.world + p.up * 0.03));
                p.light = _MainLightColor.rgb * (facing * shadow * open) + LightFromSky(p.up) * open;
                return p;
            }

            half4 Paint(Point p) : SV_Target
            {
                return half4(Hazy(p.color * (p.light + Lamps(p.world, p.up, p.clip)), p.world), 1);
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
                float3 across; float gone;
                float3 world = mul(_Meadow, float4(Blade(corner, across, gone), 1)).xyz;
                return ApplyShadowClamping(TransformWorldToHClip(ApplyShadowBias(world, _LightDirection, _LightDirection)));
            }
            half4 Nothing() : SV_Target { return 0; }
            ENDHLSL
        }
    }
}
