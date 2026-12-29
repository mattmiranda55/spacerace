// Looks through the gas that Blast.compute works out: how bright it shines for how hot it is, what the soot hides, and how the sun and the fire light the smoke.
Shader "Space Race/Blast"
{
    SubShader
    {
        Tags { "RenderPipeline" = "UniversalPipeline" "RenderType" = "Transparent" "Queue" = "Transparent+10" }
        Pass
        {
            Tags { "LightMode" = "UniversalForward" }
            Blend One OneMinusSrcAlpha
            ZWrite Off
            ZTest Always
            Cull Front

            HLSLPROGRAM
            #pragma vertex Vertex
            #pragma fragment Fragment
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/DeclareDepthTexture.hlsl"
            #include "../Art/Shaders/Air.hlsl"

            Texture3D<float4> _Gas, _Lit;
            Texture3D<float> _Lumps;
            float3 _Own;
            float4 _Size2; // the box in meters, and how much a meter of the thickest soot hides
            float4 _Look2; // seconds, how much of it is left, meters across, seconds the fire lasts
            static const int Steps = 72;

            struct Output { float4 clip : SV_POSITION; float3 world : TEXCOORD0; };
            Output Vertex(float3 at : POSITION)
            {
                Output output;
                output.world = TransformObjectToWorld(at);
                output.clip = TransformWorldToHClip(output.world);
                return output;
            }

            // Wien's law, next to a black body of 2200 K, for the middle of red, green and blue.
            float3 Shining(float kelvin) { return float3(1, 0.52, 0.137) * exp(float3(-23587, -26160, -30942) * (1 / max(kelvin, 300) - 1 / 2200.0)); }
            float Rough(float3 at) { return _Lumps.SampleLevel(sampler_LinearRepeat, at + _Own, 0) - 0.5; }

            half4 Fragment(Output input) : SV_Target
            {
                float3 box = _Size2.xyz, from = TransformWorldToObject(GetCameraPositionWS()) * box, way = normalize(TransformWorldToObject(input.world) * box - from), half_ = box / 2;
                float3 slope = 1 / (abs(way) < 1e-5 ? 1e-5 : way), a = (-half_ - from) * slope, b = (half_ - from) * slope;
                float start = max(max(min(a.x, b.x), min(a.y, b.y)), max(min(a.z, b.z), 0)), end = min(min(max(a.x, b.x), max(a.y, b.y)), max(a.z, b.z));
                float2 screen = GetNormalizedScreenSpaceUV(input.clip);
                float depth = SampleSceneDepth(screen);
                if (depth != UNITY_RAW_FAR_CLIP_VALUE) end = min(end, dot(TransformWorldToObject(ComputeWorldSpacePosition(screen, depth, UNITY_MATRIX_I_VP)) * box - from, way));
                if (end <= start) return 0;

                float wide = _Look2.z, pace = box.x / Steps * 1.25, on = start + pace * InterleavedGradientNoise(input.clip.xy, 0), clear = 1;
                float3 light = 0, sun = _MainLightColor.rgb, sky = half3(0.27, 0.31, 0.38) * _Height.w;
                // Bigger steps through clear air, and deep in the smoke, where little can still be seen.
                float goes = pace;
                for (int i = 0; i < Steps * 2 && on < end && clear > 0.02; i++, on += goes)
                {
                    goes = pace * (2 - clear);
                    float3 at = from + way * on, spot = at / box + 0.5;
                    float4 gas = _Gas.SampleLevel(sampler_LinearClamp, spot, 0);
                    if (gas.y + gas.w < 0.012) { goes = pace * 1.7; continue; }
                    // Lumps too small for the grid, that roll upward with the cloud.
                    float3 rolls = at / wide - float3(0, _Look2.x * 0.05, 0);
                    float lumps = Rough(rolls * 1.9) + 0.6 * Rough(rolls * 4.7 + 0.3) + 0.35 * Rough(rolls * 11.3 + 0.6);
                    float3 edge = saturate((0.5 - abs(spot - 0.5)) * 12);
                    if (_Size2.y > 0) edge.y = saturate((1 - spot.y) * 6);
                    float whole = edge.x * edge.y * edge.z * _Look2.y;
                    float soot = saturate(gas.y * (1 + 1.5 * lumps) - 0.05 - 0.12 * saturate(-lumps * 3)) * whole, dust = saturate(gas.w * (1 + 1.6 * lumps) - 0.04) * whole;
                    float thick = (soot + dust * 0.55) * _Size2.w;
                    if (thick <= 0) continue;
                    float hides = 1 - exp(-thick * goes);
                    float kelvin = gas.x * 1000 * (1 + 0.62 * lumps);
                    float4 lit = _Lit.SampleLevel(sampler_LinearClamp, spot, 0);
                    // Dark soot and pale sand.
                    float3 skin = lerp(float3(0.085, 0.078, 0.072), float3(0.6, 0.5, 0.38), dust / (soot + dust + 1e-4));
                    float3 shines = skin * (sun * lit.r * 0.75 + sky * (0.45 + 0.55 * saturate(spot.y * 1.5)) + float3(1, 0.36, 0.09) * lit.g * 3.5);
                    shines += Shining(kelvin) * 7 * soot / (soot + dust + 1e-4);
                    light += shines * hides * clear;
                    clear *= 1 - hides;
                }
                return half4(light, 1 - clear);
            }
            ENDHLSL
        }
    }
}
