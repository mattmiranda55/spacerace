// A burning piece and the glowing air it leaves behind. Wreckage's Streaks lay out the strips: X runs from the piece to the end, Y across.
Shader "Space Race/Streak"
{
    SubShader
    {
        Tags { "RenderPipeline" = "UniversalPipeline" "RenderType" = "Transparent" "Queue" = "Transparent+20" }
        Pass
        {
            Tags { "LightMode" = "UniversalForward" }
            Blend One One
            ZWrite Off
            Cull Off

            HLSLPROGRAM
            #pragma vertex Vertex
            #pragma fragment Fragment
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            struct Corner { float3 at : POSITION; float4 spot : TEXCOORD0; }; // along, across, how bright, a number of its own
            struct Output { float4 clip : SV_POSITION; float4 spot : TEXCOORD0; };
            Output Vertex(Corner corner)
            {
                Output output;
                output.clip = TransformWorldToHClip(corner.at);
                output.spot = corner.spot;
                return output;
            }

            half4 Fragment(Output input) : SV_Target
            {
                float on = input.spot.x, off = input.spot.y, lit = input.spot.z;
                // The head is round, and what's behind it gets thinner and redder as it cools.
                float2 head = float2((on - 0.04) * 26, off * 1.6);
                float wide = lerp(0.75, 0.12, sqrt(on)), flickers = 0.8 + 0.2 * sin(on * 40 + input.spot.w * 60 + _Time.y * 50);
                float tail = exp(-on * 3.6) * exp(-off * off / (wide * wide) * 2.5) * smoothstep(0, 0.05, on) * saturate((1 - on) * 3) * saturate((1 - abs(off)) * 4) * flickers;
                float3 light = float3(1, 0.86, 0.66) * exp(-dot(head, head) * 1.8) * 9 + lerp(float3(1, 0.62, 0.3), float3(0.9, 0.16, 0.08), saturate(on * 2.2)) * tail * 3.2;
                return half4(light * lit, 0);
            }
            ENDHLSL
        }
    }
}
