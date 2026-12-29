// Puffs of smoke and dust, lit by the sun and faded where they meet the ground.
Shader "Space Race/Smoke"
{
    Properties { _MainTex ("Cloud", 2D) = "white" {} }
    SubShader
    {
        Tags { "RenderPipeline" = "UniversalPipeline" "RenderType" = "Transparent" "Queue" = "Transparent" }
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

            TEXTURE2D(_MainTex);
            SAMPLER(sampler_MainTex);
            float3 _Up;

            struct Input { float3 puff : POSITION; float4 shape : TEXCOORD0; float4 look : TEXCOORD1; };
            struct Output
            {
                float4 clip : SV_POSITION;
                float4 place : TEXCOORD0; // texture, corner as seen
                float4 look : TEXCOORD1;  // opacity, heat, dust or steam, meters above the ground
                float ground : TEXCOORD2; // meters to fade over at the ground
                nointerpolation float3 sun : TEXCOORD3; // the way to the sun, as seen
            };

            Output Vertex(Input input)
            {
                Output output;
                float3 world = TransformObjectToWorld(input.puff);
                float3 seen = TransformWorldToView(world);
                float turn = input.shape.w * 2 * PI, s = sin(turn), c = cos(turn);
                float2 corner = float2(input.shape.x * c - input.shape.y * s, input.shape.x * s + input.shape.y * c);
                float2 offset = corner * input.shape.z * 0.5;
                output.place = float4(input.shape.xy * 0.5 + 0.5, corner);
                // The camera can be in the smoke, which would fill the picture.
                float clear = saturate((-seen.z - 2) / 12);
                float3 aside = mul((float3x3)UNITY_MATRIX_I_V, float3(offset, 0));
                output.look = float4(input.look.x * clear, input.look.yz, input.look.w + dot(aside, _Up));
                output.ground = min(input.shape.z * 0.4, 1.5);
                seen.xy += offset;
                output.sun = mul((float3x3)UNITY_MATRIX_V, _MainLightPosition.xyz);
                // Too faint to see, so none of it gets drawn.
                output.clip = output.look.x < 0.004 ? float4(0, 0, 0, 1) : TransformWViewToHClip(seen);
                return output;
            }

            half4 Fragment(Output input) : SV_Target
            {
                half2 cloud = SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, input.place.xy).rg;
                float alpha = cloud.r * input.look.x * smoothstep(0, input.ground, input.look.w);
                // Steam is torn to white rags as it thins, instead of going see-through all over.
                if (input.look.z < 0) alpha = saturate((cloud.r * (0.5 + cloud.g) - (1 - input.look.x) * 0.85) * 2.5) * saturate(input.look.x * 4) * smoothstep(0, input.ground, input.look.w);
                float2 out2 = input.place.zw;
                float3 bulge = float3(out2, sqrt(saturate(1 - dot(out2, out2))));
                half3 light = (_MainLightColor.rgb * saturate(dot(bulge, input.sun) * 0.4 + 0.4) + half3(0.27, 0.31, 0.38) * _Height.w) * (0.65 + 0.7 * cloud.g);
                half3 color = lerp(half3(0.8, 0.8, 0.82), input.look.z > 0 ? half3(0.6, 0.52, 0.42) : half3(0.97, 0.98, 1), min(abs(input.look.z), 1)) * light;
                if (input.look.z > 1.5) color = half3(0.1, 0.092, 0.086) * light;
                half3 fire = half3(4.5, 1.7, 0.35) * (0.5 + cloud.g);
                color = lerp(color, fire, saturate(input.look.y));
                return half4(color * alpha, alpha);
            }
            ENDHLSL
        }
    }
}
