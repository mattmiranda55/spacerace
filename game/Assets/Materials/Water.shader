// The deluge. Every streak falls from the lip to the pad again and again, and is only drawn where there is water.
Shader "Space Race/Water"
{
    SubShader
    {
        Tags { "RenderPipeline" = "UniversalPipeline" "RenderType" = "Transparent" "Queue" = "Transparent-1" }
        Pass
        {
            Tags { "LightMode" = "UniversalForward" }
            Blend One OneMinusSrcAlpha
            ZWrite Off
            Cull Off

            HLSLPROGRAM
            #pragma vertex Vertex
            #pragma fragment Fragment
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "../Art/Shaders/Air.hlsl"

            float4 _Fallen; // Last drop, first drop and a clock, all in whole falls, then the seconds a fall takes

            struct Input { float3 lip : POSITION; float4 shape : TEXCOORD0; float3 thrown : TEXCOORD1; };
            struct Output
            {
                float4 clip : SV_POSITION;
                float4 place : TEXCOORD0; // along and across from -1 to 1, seed, how far through the fall
                half3 light : TEXCOORD1;
            };

            float Hash(float2 at) { return frac(sin(dot(at, float2(127.1, 311.7))) * 43758.5453); }

            float Noise(float2 at)
            {
                float2 cell = floor(at), part = frac(at);
                part = part * part * (3 - 2 * part);
                return lerp(lerp(Hash(cell), Hash(cell + float2(1, 0)), part.x), lerp(Hash(cell + float2(0, 1)), Hash(cell + 1), part.x), part.y);
            }

            Output Vertex(Input input)
            {
                Output output;
                float fallen = frac(_Fallen.z + input.shape.z), t = fallen * _Fallen.w;
                float3 speed = input.thrown - float3(0, 9.8 * t, 0);
                float3 at = input.lip + input.thrown * t - float3(0, 4.9 * t * t, 0);
                float3 seen = TransformWorldToView(TransformObjectToWorld(at));
                float3 going = mul((float3x3)UNITY_MATRIX_V, TransformObjectToWorldDir(speed, false));
                float2 along = going.xy / max(length(going.xy), 0.001);
                float narrow = lerp(0.3, 0.85, fallen), stretched = max(narrow, 0.16 * length(going.xy) + 0.35);
                seen.xy += along * (input.shape.x * stretched) + float2(-along.y, along.x) * (input.shape.y * narrow);
                bool there = fallen >= _Fallen.x && fallen <= _Fallen.y;
                output.clip = there ? TransformWViewToHClip(seen) : float4(0, 0, 0, 1);
                output.place = float4(input.shape.xy, input.shape.z * 91, fallen);
                float3 up = TransformObjectToWorldDir(float3(0, 1, 0));
                output.light = _MainLightColor.rgb * 0.55 + LightFromSky(up) * 0.9;
                return output;
            }

            half4 Fragment(Output input) : SV_Target
            {
                float2 place = input.place.xy;
                float body = saturate(1 - dot(place, place));
                // Long threads at the lip that turn to spray on the way down.
                float2 grain = float2(lerp(0.7, 3, input.place.w), 4.5);
                float torn = Noise(place * grain + input.place.z) * 0.65 + Noise(place * grain * 2.3 + input.place.z * 1.7) * 0.35;
                float alpha = smoothstep(0.1, 0.75, body * (0.5 + torn)) * lerp(0.75, 0.42, input.place.w) * saturate((1 - input.place.w) * 9);
                half3 color = half3(0.93, 0.97, 1) * input.light * (0.5 + 0.9 * torn);
                return half4(color * alpha, alpha);
            }
            ENDHLSL
        }
    }
}
