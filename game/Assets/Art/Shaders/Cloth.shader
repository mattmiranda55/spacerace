// Parachutes. SpaceRace.Drawing.CanopyMesh gives every point where it is with the canopy open and with its mouth held shut, and Parachutes says how far it is between the two.
Shader "Space Race/Cloth"
{
    Properties
    {
        _Orange ("Orange", Color) = (0.95, 0.41, 0.11, 1)
        _White ("White", Color) = (0.93, 0.92, 0.89, 1)
        _Tape ("Tape", Color) = (0.85, 0.84, 0.79, 1)
        _Cord ("Lines", Color) = (0.8, 0.79, 0.74, 1)
        _Strap ("Straps", Color) = (0.27, 0.26, 0.24, 1)
        [NoScaleOffset] _Noise ("Noise", 3D) = "" {}
    }
    SubShader
    {
        Tags { "RenderPipeline" = "UniversalPipeline" "RenderType" = "Opaque" "Queue" = "Geometry" }
        Pass
        {
            Tags { "LightMode" = "UniversalForward" }
            Cull Off

            HLSLPROGRAM
            #pragma target 4.5
            #pragma vertex Hang
            #pragma fragment Paint
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
            #include "Air.hlsl"

            CBUFFER_START(UnityPerMaterial)
                half4 _Orange, _White, _Tape, _Cord, _Strap;
                float4 _Shape; // How far open, how wide next to that shape, how far the lines are pulled out, and how limp
                float4 _Cut;   // Its radius, a number of its own, half the thickness of a line, and the number of gores
                float4 _Sea;   // Up, and what to add for the height over the sea
            CBUFFER_END
            TEXTURE3D(_Noise);
            SAMPLER(sampler_Noise);

            // What a point belongs to.
            #define LINE 2.5
            #define STRAP 3.5

            struct Corner
            {
                float3 open : POSITION;
                float3 openOut : NORMAL;
                float4 shut : TEXCOORD0;    // and what it is: 0 orange, 1 white, 3 a line, 4 a strap
                float4 shutOut : TEXCOORD1; // and how far from the top to the edge
                float4 place : TEXCOORD2;   // Gores round it, how far along a line, which side of the line, and meters from the middle
            };

            struct Point
            {
                float4 clip : SV_POSITION;
                float3 world : TEXCOORD0;
                float3 outward : TEXCOORD1;
                float4 place : TEXCOORD2; // Gores round it, from the top to the edge, meters from the middle, and what it is
                float3 around : TEXCOORD3;
            };

            // Nothing goes under the sea, and limp cloth lies down on it in folds.
            float3 OverSea(float3 world, float2 fold, float limp)
            {
                float high = dot(world, _Sea.xyz) + _Sea.w;
                float folds = 0.14 + 0.1 * sin(fold.x * 2.3 + _Time.y * 0.8) + 0.08 * sin(fold.x * 5.1 + fold.y * 17 - _Time.y * 1.1);
                return world + _Sea.xyz * (max(lerp(high, min(high, folds), limp), 0.03) - high);
            }

            float3 Shaped(Corner corner, out float3 outward)
            {
                float open = _Shape.x, t = corner.shutOut.w, turn = corner.place.x / _Cut.w * TWO_PI;
                float3 p = lerp(corner.shut.xyz, corner.open, open);
                outward = normalize(lerp(corner.shutOut.xyz, corner.openOut, open));
                p.xz *= _Shape.y;
                p.y *= _Shape.z;
                // The edge flaps, and slow waves run round the rest.
                float time = _Time.y + _Cut.y * 17, loose = 1.4 - open;
                float flap = sin(turn * 5 - time * 4.1) * 0.5 + sin(turn * 11 + time * 7.3) * 0.3 + sin(turn * 3 + t * 6 - time * 2.2) * 0.6;
                return p + outward * (flap * t * t * _Cut.x * 0.011 * loose);
            }

            Point Hang(Corner corner)
            {
                Point p;
                float what = corner.shut.w, limp = _Shape.w;
                float2 fold = float2(corner.place.x, corner.shutOut.w);
                p.place = float4(corner.place.x, corner.shutOut.w, corner.place.w, what);
                if (what > STRAP)
                {
                    p.world = TransformObjectToWorld(corner.open);
                    p.outward = TransformObjectToWorldNormal(corner.openOut);
                    p.around = 0;
                }
                else
                {
                    float3 outward, shaped = Shaped(corner, outward);
                    p.world = TransformObjectToWorld(shaped);
                    p.outward = normalize(TransformObjectToWorldDir(outward, false));
                    p.around = normalize(TransformObjectToWorldDir(cross(float3(0, 1, 0), outward) + float3(0.0001, 0, 0), false));
                    if (what > LINE)
                    {
                        float3 foot = TransformObjectToWorld(float3(0, 0, 0)), along = p.world - foot;
                        // Slack lines lie in curves.
                        float slack = limp * sin(corner.place.y * PI), wander = sin(corner.place.y * 9 + corner.place.x * 1.9 + _Cut.y * 9) + 0.5 * sin(corner.place.y * 21 - corner.place.x * 2.7 + _Time.y * 0.5);
                        p.world = OverSea(foot + along * corner.place.y + normalize(cross(along, _Sea.xyz)) * (wander * slack * 0.7), fold, limp * 0.9 * saturate(corner.place.y * 8));
                        float3 side = normalize(cross(along, p.world) + float3(0.0001, 0, 0));
                        // Never thinner than most of a pixel, so far lines don't flicker.
                        float pixel = 2 * length(p.world) / (abs(UNITY_MATRIX_P._m11) * _ScreenParams.y);
                        p.world += side * (corner.place.z * max(_Cut.z, pixel * 0.36));
                        p.outward = normalize(-p.world);
                    }
                    else
                    {
                        p.world = OverSea(p.world, fold, limp);
                        p.outward = normalize(lerp(p.outward, _Sea.xyz + p.around * 0.35 * sin(fold.x * 2.3 + _Time.y * 0.8), limp * 0.9));
                    }
                }
                p.clip = TransformWorldToHClip(p.world);
                return p;
            }

            half4 Paint(Point p) : SV_Target
            {
                float what = p.place.w;
                float3 view = normalize(-p.world), sun = _MainLightPosition.xyz, n = normalize(p.outward);
                if (what > LINE)
                {
                    half3 plain = what > STRAP ? _Strap.rgb : _Cord.rgb;
                    half lit = what > STRAP ? saturate(dot(n, sun)) * 0.8 + 0.1 : 0.45;
                    return half4(Hazy(plain * (_MainLightColor.rgb * lit + LightFromSky(n)), p.world), 1);
                }
                half3 color = what > 0.5 ? _White.rgb : _Orange.rgb;
                // Tapes over the seams, and round the top and the edge.
                float apart = min(frac(p.place.x), 1 - frac(p.place.x)) * TWO_PI * p.place.z / _Cut.w, wide = 0.0035 * _Cut.x + 0.006, soft = max(fwidth(p.place.z / _Cut.w * TWO_PI * p.place.x), 0.002);
                float tape = 1 - smoothstep(wide - soft, wide + soft, apart);
                tape = max(tape * saturate(wide * 3 / soft), max(step(p.place.y, 0.012), step(0.992, p.place.y)));
                color = lerp(color, _Tape.rgb, tape);

                float creases = SAMPLE_TEXTURE3D(_Noise, sampler_Noise, float3(p.place.x * 0.31, p.place.y * 1.7, _Cut.y)).r - 0.5;
                creases += (SAMPLE_TEXTURE3D(_Noise, sampler_Noise, float3(p.place.x * 0.83, p.place.y * 4.1, _Cut.y + 0.4)).r - 0.5) * 0.6;
                n = normalize(n + normalize(p.around) * (creases * 0.9));

                // Thin nylon lets some of the light through to its other side.
                bool outside = dot(p.outward, view) > 0;
                float facing = dot(n, sun);
                half direct = outside ? (facing > 0 ? facing * 0.72 : -facing * 0.18) : (facing > 0 ? facing * 0.42 : -facing * 0.3);
                half3 through = outside == facing > 0 ? 1 : color;
                float3 seen = n * (outside ? 1.0 : -1.0);
                half3 sky = LightFromSky(seen) * 0.7 + LightFromSky(seen * -1.0) * color * 0.25;
                return half4(Hazy(color * (_MainLightColor.rgb * direct * lerp(1, through, 0.5) + sky), p.world), 1);
            }
            ENDHLSL
        }
    }
}
