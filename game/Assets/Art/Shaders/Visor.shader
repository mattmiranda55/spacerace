// See-through helmet glass that mirrors the sky and the sun.
Shader "Space Race/Visor"
{
    Properties
    {
        _Shine ("Color of what it mirrors", Color) = (1, 1, 1, 1)
        _Mirror ("Mirrors at least", Range(0, 1)) = 0
        _Through ("Lets through", Range(0, 1)) = 0.9
        _Rough ("Roughness", Range(0.02, 1)) = 0.05
    }
    SubShader
    {
        Tags { "RenderPipeline" = "UniversalPipeline" "RenderType" = "Transparent" "Queue" = "Transparent" }

        Pass
        {
            Name "Forward"
            Tags { "LightMode" = "UniversalForward" }
            Blend One SrcAlpha, Zero One
            ZWrite Off
            Cull Off

            HLSLPROGRAM
            #pragma target 3.5
            #pragma vertex Place
            #pragma fragment Paint
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
            #include "Air.hlsl"

            CBUFFER_START(UnityPerMaterial)
                half4 _Shine;
                half _Mirror, _Through, _Rough;
            CBUFFER_END

            struct Corner { float3 place : POSITION; float3 normal : NORMAL; };
            struct Point { float4 clip : SV_POSITION; float3 world : TEXCOORD0; float3 normal : TEXCOORD1; };

            Point Place(Corner corner)
            {
                Point p;
                p.world = TransformObjectToWorld(corner.place);
                p.clip = TransformWorldToHClip(p.world);
                p.normal = TransformObjectToWorldNormal(corner.normal);
                return p;
            }

            // The sun's own reflection, as wide as the glass is rough.
            half Glint(float3 normal, float3 sun, float3 view)
            {
                float a = _Rough * _Rough, near = saturate(dot(normal, normalize(sun + view)));
                float spread = near * near * (a * a - 1) + 1;
                return min(a * a / (spread * spread) * 0.25 * saturate(dot(normal, sun)), 30);
            }

            half4 Paint(Point p, bool front : SV_IsFrontFace) : SV_Target
            {
                float3 normal = normalize(p.normal) * (front ? 1 : -1), view = GetWorldSpaceNormalizeViewDir(p.world);
                half edge = 0.04 + 0.96 * pow(1 - saturate(dot(normal, view)), 5);
                half mirror = saturate(_Mirror + edge);
                Light sun = GetMainLight(TransformWorldToShadowCoord(p.world));
                half3 glint = sun.color * sun.shadowAttenuation * Glint(normal, sun.direction, view);
                return half4((Mirrored(view, normal, _Rough) + glint) * _Shine.rgb * mirror, _Through * (1 - mirror));
            }
            ENDHLSL
        }
    }
}
