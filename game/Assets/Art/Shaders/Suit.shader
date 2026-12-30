// An astronaut, painted by the pictures that art/astronaut/light.py bakes, and lit like everything else.
Shader "Space Race/Suit"
{
    Properties
    {
        [NoScaleOffset] _Color ("Color", 2D) = "white" {}
        [NoScaleOffset] [Normal] _Normal ("Normal", 2D) = "bump" {}
        [NoScaleOffset] _Surface ("Metal, how open to the sky, glow, smoothness", 2D) = "black" {}
        _Glow ("How bright the lights are", Float) = 3
        _Indoors ("The light of the lamps in a room, and 1 for being in one", Vector) = (0, 0, 0, 0)
        _RoomUp ("Which way is up in there", Vector) = (0, 1, 0, 0)
    }
    SubShader
    {
        Tags { "RenderPipeline" = "UniversalPipeline" "RenderType" = "Opaque" "Queue" = "Geometry" }

        HLSLINCLUDE
        #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

        CBUFFER_START(UnityPerMaterial)
            float _Glow;
            float4 _Indoors, _RoomUp;
        CBUFFER_END
        TEXTURE2D(_Color);
        TEXTURE2D(_Normal);
        TEXTURE2D(_Surface);
        SAMPLER(sampler_Color);

        struct Corner { float3 place : POSITION; float3 normal : NORMAL; float4 along : TANGENT; float2 on : TEXCOORD0; };
        struct Point
        {
            float4 clip : SV_POSITION;
            float3 world : TEXCOORD0;
            float3 normal : TEXCOORD1;
            float4 along : TEXCOORD2;
            float2 on : TEXCOORD3; // Where it is on the pictures
        };

        Point Place(Corner corner)
        {
            Point p;
            p.world = TransformObjectToWorld(corner.place);
            p.clip = TransformWorldToHClip(p.world);
            p.normal = TransformObjectToWorldNormal(corner.normal);
            p.along = float4(TransformObjectToWorldDir(corner.along.xyz), corner.along.w * GetOddNegativeScale());
            p.on = corner.on;
            return p;
        }
        ENDHLSL

        Pass
        {
            Name "Forward"
            Tags { "LightMode" = "UniversalForward" }

            HLSLPROGRAM
            #pragma target 3.5
            #pragma vertex Place
            #pragma fragment Paint
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE
            #pragma multi_compile_fragment _ _SHADOWS_SOFT _SHADOWS_SOFT_LOW _SHADOWS_SOFT_MEDIUM _SHADOWS_SOFT_HIGH
            #pragma multi_compile_fragment _ _SCREEN_SPACE_OCCLUSION
            #pragma multi_compile_fragment _ _ADDITIONAL_LIGHTS
            #pragma multi_compile_fragment _ _CLUSTER_LIGHT_LOOP
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
            #include "Air.hlsl"
            #include "Lit.hlsl"

            half4 Paint(Point p) : SV_Target
            {
                half3 color = SAMPLE_TEXTURE2D(_Color, sampler_Color, p.on).rgb;
                half4 surface = SAMPLE_TEXTURE2D(_Surface, sampler_Color, p.on);
                half3 bump = UnpackNormal(SAMPLE_TEXTURE2D(_Normal, sampler_Color, p.on));
                float3 across = cross(p.normal, p.along.xyz) * p.along.w;
                float3 normal = normalize(bump.x * p.along.xyz + bump.y * across + bump.z * p.normal);
                // A room keeps most of the sky out. Its lamps are all around, and more of them are overhead.
                half3 lamps = _Indoors.rgb * surface.g * (0.68 + 0.32 * dot(normal, _RoomUp.xyz));
                half graze = pow(1 - saturate(dot(normal, GetWorldSpaceNormalizeViewDir(p.world))), 5) * surface.a * 0.4;
                return Lit(p.clip, p.world, normal, color, surface.r, 1 - surface.a, surface.g * (1 - 0.75 * _Indoors.w), color * surface.b * _Glow + lamps * (color + graze));
            }
            ENDHLSL
        }

        Pass
        {
            Name "Shadow"
            Tags { "LightMode" = "ShadowCaster" }
            ColorMask 0

            HLSLPROGRAM
            #pragma vertex Cast
            #pragma fragment Nothing
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Shadows.hlsl"
            float3 _LightDirection;

            float4 Cast(Corner corner) : SV_POSITION
            {
                float3 world = TransformObjectToWorld(corner.place), normal = TransformObjectToWorldNormal(corner.normal);
                return ApplyShadowClamping(TransformWorldToHClip(ApplyShadowBias(world, normal, _LightDirection)));
            }
            half4 Nothing() : SV_Target { return 0; }
            ENDHLSL
        }

        Pass
        {
            Name "Depth"
            Tags { "LightMode" = "DepthOnly" }
            ColorMask R

            HLSLPROGRAM
            #pragma vertex Place
            #pragma fragment Depth
            half Depth(Point p) : SV_Target { return p.clip.z; }
            ENDHLSL
        }

        Pass
        {
            Name "Depth and normals"
            Tags { "LightMode" = "DepthNormals" }

            HLSLPROGRAM
            #pragma vertex Place
            #pragma fragment Normals
            half4 Normals(Point p) : SV_Target { return half4(normalize(p.normal), 0); }
            ENDHLSL
        }
    }
}
