// The air in front of something that falls into it from orbit. It can't get out of the way in time, so it piles up in a shock
// that wraps round the front and trails off behind, and it's so hot that it shines.
// First a small picture is made of the thing as the wind sees it: how far forward its front is at every spot. A shock off one
// point opens up behind it like a parabola, so the shock off all of it is the foremost of the parabolas off every spot.
// Then every pixel looks through that air, step by step.
// Only the first pass is for the screen. The others have a light mode of their own, or Unity would draw them there as well.
Shader "Space Race/Plasma"
{
    HLSLINCLUDE
    #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

    float4x4 _Flat;  // from the world to the box, whose z points into the wind and which runs from -0.5 to 0.5
    float4 _Box;     // its size in meters, and half the width of the thing
    float4 _Curve;   // how sharply the skin of hot air and the shock bend, and how far they stand off the front. In meters
    float4 _Map;     // points across and down in the picture, and meters between them
    Texture2D<float4> _From, _Front;

    struct Corner { float4 clip : SV_POSITION; };
    Corner Whole(uint id : SV_VertexID)
    {
        Corner corner;
        corner.clip = float4(float2((id << 1) & 2, id & 2) * 2 - 1, 0.5, 1);
        return corner;
    }
    int2 Inside(int2 at) { return clamp(at, 0, (int2)_Map.xy - 1); }
    ENDHLSL

    SubShader
    {
        Tags { "RenderPipeline" = "UniversalPipeline" "RenderType" = "Transparent" "Queue" = "Transparent+20" }

        Pass // 0: looks through the air
        {
            Tags { "LightMode" = "UniversalForward" }
            Blend One OneMinusSrcAlpha
            ZWrite Off
            ZTest Always
            Cull Front

            HLSLPROGRAM
            #pragma vertex Vertex
            #pragma fragment Fragment
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/DeclareDepthTexture.hlsl"

            Texture2D<float4> _Shocks, _Heats;
            Texture3D<float> _Streaks;
            float4 _Hot, _Near, _Edge, _Far; // right against the front, round it, on the shock, and in the air behind it
            float4 _Time2;                   // seconds, how fast it streams past
            static const int Steps = 44;

            struct Output { float4 clip : SV_POSITION; float3 world : TEXCOORD0; };

            Output Vertex(float3 at : POSITION)
            {
                Output output;
                output.world = TransformObjectToWorld(at);
                output.clip = TransformWorldToHClip(output.world);
                return output;
            }

            float3 ToBox(float3 world) { return TransformWorldToObject(world) * _Box.xyz; }

            // How bright something is on average between two distances from a surface, if it fades by these lengths in front of it and behind it.
            float Upto(float away, float ahead, float behind) { return away > 0 ? ahead + behind * (1 - exp(-away / behind)) : ahead * exp(away / ahead); }
            float Between(float2 away, float ahead, float behind)
            {
                float apart = away.y - away.x;
                if (abs(apart) < 1e-4) { apart = 1e-4; away.y = away.x + apart; }
                return (Upto(away.y, ahead, behind) - Upto(away.x, ahead, behind)) / apart;
            }

            // How far a spot is behind the hot skin and the shock, in half widths, and how squarely the wind meets both.
            void Look(float3 at, float2 spot, out float2 away, out float2 slant, out bool solid, out float heat)
            {
                float4 shock = _Shocks.SampleLevel(sampler_LinearClamp, spot, 0);
                float4 more = _Heats.SampleLevel(sampler_LinearClamp, spot, 0);
                float2 front = more.zw;
                slant = shock.zw;
                away = (shock.xy - at.z) * slant / _Box.w;
                solid = front.x > -500 && at.z < front.x - 0.02 * _Box.w && at.z > -front.y;
                heat = more.x;
                // Right behind the thing the hot air closes in from all sides, so it's never far away.
                if (front.x > -500 && at.z <= -front.y)
                {
                    float closes = more.y * smoothstep(0, 0.8, (-front.y - at.z) / _Box.w);
                    slant = lerp(slant, min(slant, float2(0.16, 0.4)), closes);
                    away = lerp(away, min(away, float2(0.25, 0.4)), closes);
                }
            }

            half4 Fragment(Output input) : SV_Target
            {
                float3 from = ToBox(GetCameraPositionWS()), way = normalize(ToBox(input.world) - from), half_ = _Box.xyz / 2;
                float3 slope = 1 / (abs(way) < 1e-5 ? 1e-5 : way), a = (-half_ - from) * slope, b = (half_ - from) * slope;
                float start = max(max(min(a.x, b.x), min(a.y, b.y)), max(min(a.z, b.z), 0)), end = min(min(max(a.x, b.x), max(a.y, b.y)), max(a.z, b.z));
                float2 screen = GetNormalizedScreenSpaceUV(input.clip);
                float depth = SampleSceneDepth(screen);
                bool sky = depth == UNITY_RAW_FAR_CLIP_VALUE;
                if (!sky) end = min(end, dot(ToBox(ComputeWorldSpacePosition(screen, depth, UNITY_MATRIX_I_VP)) - from, way));
                if (end <= start) return 0;

                float wide = _Box.w, on = start, hides = 0;
                float3 light = 0, at = from + way * on;
                float2 spot = at.xy / _Box.xy + 0.5, before, slantBefore;
                bool indoors;
                float heat;
                Look(at, spot, before, slantBefore, indoors, heat);
                float offset = InterleavedGradientNoise(input.clip.xy, 0);
                for (int i = 0; i < Steps && on < end; i++)
                {
                    // Small steps where something is close, and longer ones the farther the look has come.
                    float pace = clamp(0.6 * min(abs(before.x), abs(before.y)), 0.03 * (1 + 0.16 * i), 0.7) * wide;
                    if (i == 0) pace *= offset + 0.02;
                    pace = min(pace, end - on);
                    on += pace;
                    at = from + way * on;
                    spot = at.xy / _Box.xy + 0.5;
                    float2 now, slantNow;
                    bool solid;
                    Look(at, spot, now, slantNow, solid, heat);
                    // The lower slant, or a step from in front of the belly into a sheet beside it would light up.
                    float2 skin = float2(before.x, now.x), behind = float2(before.y, now.y), slant = min(slantBefore, slantNow);
                    before = now;
                    slantBefore = slantNow;
                    // From inside the cabin, nothing glows until the look is out through the window.
                    indoors = indoors && solid;
                    if (indoors) continue;

                    float2 edge = saturate((0.5 - abs(spot - 0.5)) * 8);
                    float left = at.z / _Box.z + 0.5, whole = edge.x * edge.y * smoothstep(0, 0.45, left) * saturate((1 - left) * 12) * pace / wide;
                    // Long streaks along the wind, hardly changing.
                    float streaks = 0.55 + 0.9 * _Streaks.SampleLevel(sampler_LinearRepeat, float3(at.xy / wide * 0.17, at.z / wide * 0.012 + _Time2.x * _Time2.y), 0);

                    // Air that hits the front straight on gets hottest. Where the shock slants, only the speed across it counts.
                    float straight = slant.x * slant.x * heat;
                    float within = Between(behind, 0.02, 1000), hot = Between(skin, 0.045, 0.045) * straight * heat * 0.6 * smoothstep(0, 0.3, slant.x);
                    float3 gas = (_Hot.rgb * hot + _Near.rgb * Between(skin, 0.16, 0.2) * lerp(straight, slant.x, 0.07)) * within;
                    gas += (_Edge.rgb * Between(behind, 0.01, 0.09) * sqrt(slant.y) + _Far.rgb * Between(behind, 0.01, 0.75) * slant.y) * streaks;
                    // It shines ahead a little too.
                    gas += _Far.rgb * _Far.w * Between(behind, 0.9, 0.9) * slant.y;
                    light += gas * whole;
                    hides += hot * within * whole * _Hot.w;
                }
                return half4(light, saturate(hides));
            }
            ENDHLSL
        }

        Pass // 1: how far forward the front is, and how far back the back is
        {
            Tags { "LightMode" = "PlasmaPicture" }
            Blend One One
            BlendOp Max
            ZWrite Off
            ZTest Always
            Cull Off

            HLSLPROGRAM
            #pragma vertex Vertex
            #pragma fragment Fragment
            struct Output { float4 clip : SV_POSITION; float along : TEXCOORD0; };
            Output Vertex(float3 at : POSITION)
            {
                Output output;
                float3 inBox = mul(_Flat, float4(TransformObjectToWorld(at), 1)).xyz;
                output.clip = float4(inBox.xy * 2, 0.5, 1);
                #if UNITY_UV_STARTS_AT_TOP
                output.clip.y = -output.clip.y;
                #endif
                output.along = inBox.z * _Box.z;
                return output;
            }
            float4 Fragment(Output input) : SV_Target { return float4(input.along, -input.along, 0, 0); }
            ENDHLSL
        }

        Pass // 2: the foremost of the parabolas, across
        {
            Tags { "LightMode" = "PlasmaPicture" }
            ZWrite Off
            ZTest Always
            Cull Off
            HLSLPROGRAM
            #pragma vertex Whole
            #pragma fragment Fragment
            float4 Fragment(Corner input) : SV_Target
            {
                int2 at = input.clip.xy;
                float2 most = -1000;
                for (int i = -110; i <= 110; i++) most = max(most, _From.Load(int3(Inside(at + int2(i, 0)), 0)).xx - i * i * _Map.z * _Map.z / (2 * _Curve.xy));
                return float4(most, 0, 0);
            }
            ENDHLSL
        }

        Pass // 3: and down
        {
            Tags { "LightMode" = "PlasmaPicture" }
            ZWrite Off
            ZTest Always
            Cull Off
            HLSLPROGRAM
            #pragma vertex Whole
            #pragma fragment Fragment
            float4 Fragment(Corner input) : SV_Target
            {
                int2 at = input.clip.xy;
                float2 most = -1000;
                for (int i = -110; i <= 110; i++) most = max(most, _From.Load(int3(Inside(at + int2(0, i)), 0)).xy - i * i * _Map.w * _Map.w / (2 * _Curve.xy));
                return float4(most + _Curve.zw, 0, 0);
            }
            ENDHLSL
        }

        Pass // 4: and how squarely the wind hits it, as the sine of its slant
        {
            Tags { "LightMode" = "PlasmaPicture" }
            ZWrite Off
            ZTest Always
            Cull Off
            HLSLPROGRAM
            #pragma vertex Whole
            #pragma fragment Fragment
            float4 Fragment(Corner input) : SV_Target
            {
                int2 at = input.clip.xy;
                float2 here = _From.Load(int3(at, 0)).xy;
                // The steepest side counts, because two shocks meet in a crease and it would look flat there.
                float2 x = max(abs(here - _From.Load(int3(Inside(at + int2(1, 0)), 0)).xy), abs(here - _From.Load(int3(Inside(at - int2(1, 0)), 0)).xy)) / _Map.z;
                float2 y = max(abs(here - _From.Load(int3(Inside(at + int2(0, 1)), 0)).xy), abs(here - _From.Load(int3(Inside(at - int2(0, 1)), 0)).xy)) / _Map.w;
                return float4(here, 1 / sqrt(1 + x * x + y * y));
            }
            ENDHLSL
        }

        Pass // 5: how hot the air gets for how sharp the front is there, and whether it's in the middle of something wide. A bend with a quarter of the radius gets twice the heat
        {
            Tags { "LightMode" = "PlasmaPicture" }
            ZWrite Off
            ZTest Always
            Cull Off
            HLSLPROGRAM
            #pragma vertex Whole
            #pragma fragment Fragment
            float4 Fragment(Corner input) : SV_Target
            {
                int2 at = input.clip.xy, far = max(1, (int2)round(0.14 * _Box.w / _Map.zw));
                float here = 2 * _From.Load(int3(at, 0)).x;
                float x = here - _From.Load(int3(Inside(at + int2(far.x, 0)), 0)).x - _From.Load(int3(Inside(at - int2(far.x, 0)), 0)).x;
                float y = here - _From.Load(int3(Inside(at + int2(0, far.y)), 0)).x - _From.Load(int3(Inside(at - int2(0, far.y)), 0)).x;
                float2 apart = far * _Map.zw;
                float bend = max(x / (apart.x * apart.x), 0) + max(y / (apart.y * apart.y), 0);
                // Where it's solid. Only if the picture is solid all round, or walls along the wind would flicker between inside and outside.
                float2 solid = 1000;
                for (int k = 0; k < 9; k++) solid = min(solid, _Front.Load(int3(Inside(at + int2(k % 3, k / 3) - 1), 0)).xy);
                float full = 0;
                for (int i = -2; i <= 2; i++)
                    for (int j = -2; j <= 2; j++) full += _Front.Load(int3(Inside(at + int2(i, j) * far), 0)).x > -500 ? 0.04 : 0;
                return float4(clamp(sqrt(bend * _Box.w), 0.35, 2.4), smoothstep(0.5, 1, full), solid);
            }
            ENDHLSL
        }
    }
}
