// The sky as Blender drew it, thinning to black with stars on the way to space, and the sun.
Shader "Space Race/Sky"
{
    SubShader
    {
        Tags { "RenderPipeline" = "UniversalPipeline" "Queue" = "Background" "RenderType" = "Background" "PreviewType" = "Skybox" }
        Cull Off
        ZWrite Off

        Pass
        {
            HLSLPROGRAM
            #pragma vertex Vertex
            #pragma fragment Fragment
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Air.hlsl"

            struct Point { float4 clip : SV_POSITION; float3 way : TEXCOORD0; };

            Point Vertex(float3 place : POSITION)
            {
                Point p;
                p.clip = TransformObjectToHClip(place);
                // As far as anything can be, or it covers the sea near the horizon for a camera that also sees things right in front of it.
                p.clip.z = UNITY_RAW_FAR_CLIP_VALUE * p.clip.w;
                p.way = place;
                return p;
            }

            float Star(float3 way)
            {
                float3 at = way * 110, cell = floor(at);
                float3 dice = frac(sin(float3(dot(cell, float3(127.1, 311.7, 74.7)), dot(cell, float3(269.5, 183.3, 246.1)), dot(cell, float3(113.5, 271.9, 124.6)))) * 43758.5);
                float away = length(at - cell - 0.2 - dice * 0.6);
                return dice.x > 0.985 ? smoothstep(0.16, 0.02, away) * dice.y * dice.y : 0;
            }

            half4 Fragment(Point p) : SV_Target
            {
                float3 way = normalize(p.way);
                half4 sky = SkyAt(mul((float3x3)_SkyFromWorld, way));
                float fromSun = acos(clamp(dot(way, _MainLightPosition.xyz), -1, 1));
                half3 sun = _MainLightColor.rgb * (30 * smoothstep(0.0062, 0.005, fromSun) + 0.5 * exp(-fromSun * 28));
                return half4(sky.rgb + sun + Star(way) * (1 - sky.a), 1);
            }
            ENDHLSL
        }
    }
}
