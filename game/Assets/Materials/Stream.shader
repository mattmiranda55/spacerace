// One engine's exhaust. Every pixel looks through the inside of the stream, step by step, so its shocks have a real shape.
// The gas is squeezed into a point below the bell, bounces back out as a cone, and does so again and again: mach diamonds.
Shader "Space Race/Stream"
{
    SubShader
    {
        Tags { "RenderPipeline" = "UniversalPipeline" "RenderType" = "Transparent" "Queue" = "Transparent+10" }
        Pass
        {
            Tags { "LightMode" = "UniversalForward" }
            Blend One OneMinusSrcAlpha
            ZWrite Off
            Cull Back

            HLSLPROGRAM
            #pragma vertex Vertex
            #pragma fragment Fragment
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            float4 _Shape;  // width of the bell, length, air, size of the glow. In meters
            float4 _Look;   // burning, seconds, seed, how much soot hides the diamonds
            float4 _Shocks; // the first diamond and the distance between two, in bells, how clear they are, how wide the stream gets

            float4 _Bend;   // how far it bends aside while its bell turns, in bells for each bell down squared

            static const int Steps = 14;

            float2 Middle(float down) { return _Bend.xz * down * down; }

            struct Input { float3 at : POSITION; float2 kind : TEXCOORD0; };
            struct Output
            {
                float4 clip : SV_POSITION;
                float3 place : TEXCOORD0; // in bells from the middle of the mouth, y going down
                float3 eye : TEXCOORD1;
                float glow : TEXCOORD2;
            };

            float Length() { return _Shape.y / _Shape.x * (0.25 + 0.75 * _Look.x); }

            // How fast changes travel down the stream, in bells a second. The real gas is too fast to see.
            static const float Speed = 55;

            // Half the stream's width without its waist, in bells.
            float Outside(float down)
            {
                float swell = lerp(1, _Shocks.w, smoothstep(0, clamp(_Shocks.x, 0.5, 8), down));
                return 0.5 * swell * (1 + 0.035 * down * _Shape.z);
            }

            float3 Inside(float3 world)
            {
                float3 local = TransformWorldToObject(world) / _Shape.x;
                return float3(local.x, -local.y, local.z);
            }

            Output Vertex(Input input)
            {
                Output output = (Output)0;
                output.eye = Inside(GetCameraPositionWS());
                if (input.kind.x > 0.5)
                {
                    float3 middle = TransformWorldToView(TransformObjectToWorld(float3(0, -_Shape.w * 0.25, 0)));
                    // Nearer than the rocket's end, so that doesn't cut the glow in half.
                    middle.z += _Shape.w * 0.3;
                    middle.xy += input.at.xy * _Shape.w;
                    output.clip = TransformWViewToHClip(middle);
                    // From close by it would only fog up the view.
                    output.place = float3(input.at.xy, smoothstep(0.7, 3.5, -middle.z / _Shape.w));
                    output.glow = 1;
                    return output;
                }
                float down = input.at.y * Length(), radius = Outside(down) * 1.12;
                output.place = float3(input.at.x * radius, down, input.at.z * radius);
                output.place.xz += Middle(down);
                output.clip = TransformObjectToHClip(float3(output.place.x, -down, output.place.z) * _Shape.x);
                return output;
            }

            float Some(float2 at) { return frac(sin(dot(at, float2(12.9898, 78.233))) * 43758.5453); }

            // Smooth noise that closes up after so many steps round the stream.
            float Noise(float2 at, float round_)
            {
                float2 low = floor(at), part = at - low;
                part *= part * (3 - 2 * part);
                float here = fmod(low.x, round_), next = fmod(low.x + 1, round_);
                return lerp(lerp(Some(float2(here, low.y)), Some(float2(next, low.y)), part.x),
                    lerp(Some(float2(here, low.y + 1)), Some(float2(next, low.y + 1)), part.x), part.y);
            }

            // What one spot in the stream gives off, and in w how much it hides.
            float4 Gas(float3 at, float seconds)
            {
                at.xz -= Middle(at.y);
                float down = at.y, away = length(at.xz), air = _Shape.z, clear = _Shocks.z * (1 - _Look.w);
                // Burning is never even. Gas that left at a higher pressure has its shocks further down, by the root of the pressure.
                float left = seconds - down / Speed + _Look.z * 7;
                float pressure = 1 + 0.09 * sin(left * 11) + 0.05 * sin(left * 37 + 1) + 0.03 * sin(left * 83 + 2);
                float cell = (down / sqrt(pressure) - _Shocks.x) / _Shocks.y;
                float late = max(cell, 0), weaker = exp(-0.2 * late);
                float waist = 0.5 + 0.5 * cos(6.2832 * cell);
                float out01 = away / (Outside(down) * (1 - 0.3 * clear * weaker * waist * waist));
                // Air mixes in and tears up the edge further down.
                float torn = saturate(late / 5);
                out01 *= 1 + 0.16 * torn * (1 + sin(down * 2.3 - seconds * 120 + _Look.z * 3) * sin(at.x * 5 + at.z * 7 + down - seconds * 53));
                if (out01 > 1) return 0;

                // Long streaks that run down with the gas, finer near the bell.
                float turn = atan2(at.z, at.x) / 6.2832 + 1, run = (down - seconds * Speed) / 3 + _Look.z * 40;
                float streaks = 0.55 * Noise(float2(turn * 11, run), 11) + 0.45 * Noise(float2(turn * 27, run * 1.7), 27);
                // In the very middle they would all meet in a seam.
                streaks = lerp(0.5, smoothstep(0.15, 0.85, streaks), smoothstep(0.1, 0.55, out01));
                streaks *= streaks * 1.9;

                // Cones run in to a point in the middle and back out again. The gas glows most right behind the point.
                float behind = cell - 0.2 * out01, since = frac(behind);
                float passed = smoothstep(-0.03, 0.05, behind);
                float hot = passed * smoothstep(0, 0.05, since) * exp(-since * 4.5) * saturate(1.15 - out01 * out01);
                float ridge = passed * exp(-since * since * 500) + 0.7 * exp(-(1 - since) * (1 - since) * 500) * step(-0.5, behind);
                float arrives = frac(cell + 0.36 * out01);
                float inward = exp(-(1 - arrives) * (1 - arrives) * 900) * step(-1, cell);
                float diamonds = clear * weaker;

                float edge = smoothstep(1, 0.8, out01), skin = exp(-(out01 - 0.84) * (out01 - 0.84) * 70);
                float mixed = saturate(late / 4);
                // Clear gas under the bell, with a bright skin, and glowing all through once it has been squeezed.
                float body = lerp(lerp(0.16, 0.5, passed), 0.75, mixed) * edge, rim = skin * lerp(0.75, 0.3, mixed);
                float far = down / Length(), fade = saturate(1 - far) * exp(-far * lerp(2.5, 1.5, air));

                half3 warm = lerp(half3(1, 0.15, 0.008), half3(1, 0.4, 0.04), saturate(edge * (1 - out01) + 0.35 * streaks));
                warm = lerp(warm, half3(0.55, 0.66, 1), 0.75 * (1 - air));
                half3 light = warm * (body + rim) * (0.15 + 1.1 * streaks) * lerp(0.35, 1.2, air);
                light += half3(1, 0.5, 0.13) * diamonds * (hot * 2.4 + ridge * edge * 1.5 + inward * edge * 0.3) * lerp(0.4, 1, air);
                light += half3(0.9, 0.95, 1) * diamonds * hot * hot * saturate(1 - out01 * 1.6) * 3;
                float hides = ((body + rim) * 0.9 + diamonds * hot * 1.2) * lerp(0.12, 1, air);
                float thin = 1 / max(_Shocks.w * _Shocks.w, 0.6);
                return float4(light, hides) * fade * lerp(sqrt(thin), 1, air);
            }

            half4 Fragment(Output input) : SV_Target
            {
                float burning = _Look.x, seconds = _Look.y;
                if (input.glow > 0.5)
                {
                    float near = saturate(1 - length(input.place.xy));
                    float strength = near * near * near * 0.4 * input.place.z * burning * lerp(0.35, 1, _Shape.z);
                    return half4(half3(2.6, 1.2, 0.4) * strength, 0);
                }
                float3 way = normalize(input.place - input.eye), from = input.eye;
                // Where the look passes closest to the middle, and how far it goes through the gas around there.
                float across = max(dot(way.xz, way.xz), 1e-4), middle = -dot(from.xz, way.xz) / across;
                // The stream may be bent, so it's where the stream is at that height. Once more from there is close enough.
                float2 aside = Middle(clamp(from.y + middle * way.y, 0, Length()));
                middle = -dot(from.xz - aside, way.xz) / across;
                float height = clamp(from.y + middle * way.y, 0, Length());
                aside = Middle(height);
                // Along the stream it passes through much of the bend.
                float radius = Outside(height) * 1.02 + way.y * way.y * length(Middle(Length()));
                float2 closest = from.xz - aside + way.xz * middle;
                float room = radius * radius - dot(closest, closest);
                if (room <= 0) return 0;
                float half_ = sqrt(room / across), start = max(middle - half_, 0), end = middle + half_;
                // It doesn't look above the bell's mouth or past the end.
                float mouth = -from.y / (abs(way.y) < 1e-4 ? 1e-4 : way.y), tip = (Length() - from.y) / (abs(way.y) < 1e-4 ? 1e-4 : way.y);
                start = max(start, min(mouth, tip));
                end = min(end, max(mouth, tip));
                if (end <= start) return 0;
                float pace = (end - start) / Steps, seen = 1;
                float3 light = 0;
                // Each pixel starts a little further on than the next, which hides the steps.
                float offset = InterleavedGradientNoise(input.clip.xy, 0);
                for (int i = 0; i < Steps; i++)
                {
                    float4 gas = Gas(from + way * (start + pace * (i + offset)), seconds);
                    light += gas.rgb * seen * pace;
                    seen *= exp(-gas.w * 3.8 * pace);
                }
                return half4(light * 3.4 * burning, (1 - seen) * burning);
            }
            ENDHLSL
        }
    }
}
