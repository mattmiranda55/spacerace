// An engine's flame. Thick air squeezes it narrow and bright; in thin air it spreads out and fades.
Shader "Space Race/Flame"
{
    SubShader
    {
        Tags { "RenderPipeline" = "UniversalPipeline" "RenderType" = "Transparent" "Queue" = "Transparent+10" }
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

            float4 _Shape; // width, length, air, glow
            float4 _Look;  // burning, seconds, seed

            struct Input { float3 at : POSITION; float2 kind : TEXCOORD0; };
            struct Output
            {
                float4 clip : SV_POSITION;
                float3 normal : TEXCOORD0;
                float3 toEye : TEXCOORD1;
                float4 place : TEXCOORD2; // along, angle, glow corner
                float glow : TEXCOORD3;
            };

            float Radius(float along)
            {
                float air = _Shape.z;
                float narrow = (1 + 0.35 * sin(along * PI)) * sqrt(max(1 - along, 0));
                float wide = 1 + 7 * pow(saturate(along), 0.7);
                return _Shape.x * 0.5 * lerp(wide, narrow, smoothstep(0.1, 0.8, air));
            }

            Output Vertex(Input input)
            {
                Output output = (Output)0;
                if (input.kind.x > 0.5)
                {
                    float3 middle = TransformWorldToView(TransformObjectToWorld(float3(0, -_Shape.w * 0.25, 0)));
                    // Nearer than the rocket's end, so that doesn't cut the glow in half.
                    middle.z += _Shape.w * 0.3;
                    middle.xy += input.at.xy * _Shape.w;
                    output.clip = TransformWViewToHClip(middle);
                    output.place.zw = input.at.xy;
                    output.glow = 1;
                    return output;
                }
                float along = input.at.y;
                float length = _Shape.y * (1 + 0.06 * sin(_Look.y * 71 + _Look.z * 5)) * lerp(1.8, 1, _Shape.z) * (0.3 + 0.7 * _Look.x);
                float radius = Radius(along), next = Radius(min(along + 0.02, 1));
                float3 local = float3(input.at.x * radius, -along * length, input.at.z * radius);
                float slope = (next - radius) / (0.02 * length);
                float3 world = TransformObjectToWorld(local);
                output.normal = TransformObjectToWorldDir(float3(input.at.x, slope, input.at.z));
                output.toEye = GetWorldSpaceViewDir(world);
                output.clip = TransformWorldToHClip(world);
                output.place.xy = float2(along, atan2(input.at.z, input.at.x));
                return output;
            }

            half4 Fragment(Output input) : SV_Target
            {
                float air = _Shape.z, burning = _Look.x;
                if (input.glow > 0.5)
                {
                    float near = saturate(1 - length(input.place.zw));
                    float strength = near * near * near * 0.55 * burning * lerp(0.35, 1, air);
                    return half4(half3(2.6, 1.2, 0.4) * strength, 0);
                }
                float along = input.place.x;
                float facing = abs(dot(normalize(input.normal), normalize(input.toEye)));
                float soft = facing * facing * (3 - 2 * facing);
                float ripple = 1 + lerp(0.05, 0.15, air) * (-1 + sin(along * 34 - _Look.y * 60 + sin(input.place.y * 2 + _Look.z) * 1.6));
                float fade = pow(saturate(1 - along), lerp(2.2, 1.1, air));
                float core = (facing * facing * facing) * pow(saturate(1 - along), 2.5);
                float diamonds = pow(0.5 + 0.5 * cos(along * 38), 6) * exp(-along * 4) * smoothstep(0.55, 0.95, air);
                half3 color = lerp(half3(1, 0.36, 0.08), half3(1, 0.72, 0.3), soft);
                color = lerp(color, half3(0.75, 0.8, 1), 0.6 * (1 - air));
                color = lerp(color, half3(1, 0.97, 0.88), saturate(core * 1.3 + diamonds * facing));
                float strength = soft * ripple * fade * burning * lerp(0.24, 0.9, air);
                return half4(color * color * strength * lerp(3, 9, air), strength * lerp(0.2, 0.8, air));
            }
            ENDHLSL
        }
    }
}
