// Two colors mixed by noise and lit by the sun and sky. Matches what the Blender scripts in art/outer-banks do.
Shader "Space Race/Surface"
{
    Properties
    {
        _ColorA ("Color A", Color) = (1, 1, 1, 1)
        _ColorB ("Color B", Color) = (1, 1, 1, 1)
        [HDR] _Glow ("Glow", Color) = (0, 0, 0, 1)
        _Rough ("Roughness", Range(0, 1)) = 0.5
        _Metal ("Metal", Range(0, 1)) = 0
        _Lumps ("Lumps per meter, each way", Vector) = (1, 1, 1, 0)
        _Mix ("Where A ends and B starts", Vector) = (0.35, 0.65, 0, 0)
        _Bump ("Bump height, meters", Float) = 0
        _Streak ("How dark streaks of dirt get. Over 0, vertex color is dirt too", Range(0, 1)) = 0
        _Stone ("Stones, pits, cracks and blown sand", Vector) = (0, 0, 0, 0)
        _Blown ("Blown sand", Color) = (0.6, 0.5, 0.4, 1)
        [NoScaleOffset] _Noise ("Noise", 3D) = "" {}
        _Shaded ("How much the vertex color's green shuts out the sky", Range(0, 1)) = 0
        [Enum(UnityEngine.Rendering.CullMode)] _Cull ("Cull", Float) = 2
        _Holes ("Rows of holes: meters between two, and how wide half of one is", Vector) = (0, 0, 0, 0)
        // Indoors: the light of the lamps, worked out in Blender. On a screen: its picture.
        [NoScaleOffset] _Lamps ("Lamplight, or a screen's picture", 2D) = "black" {}
        _LampPower ("How bright that is", Float) = 1

        // Set for each thing that can be in a room with lamps or outdoors. See AstronautModel.InRoom.
        [HideInInspector] _Indoors ("The light of the lamps in a room, and 1 for being in one", Vector) = (0, 0, 0, 0)
        [HideInInspector] _RoomUp ("Which way is up in it", Vector) = (0, 1, 0, 0)

        // Set for each part of something that came home from orbit. See Scorch.hlsl.
        [HideInInspector] _Burnt ("Where the wind came from, and how burnt it is", Vector) = (0, 0, 0, 0)
        [HideInInspector] _BurntShape ("Half its width, its bottom and its top in meters, and how hot it is in kelvin", Vector) = (1, 0, 1, 0)
        [HideInInspector] _BurntMark ("Where in the noise this flight's own pattern is, and how much it tumbled", Vector) = (0, 0, 0, 0)
        [HideInInspector] _BurntBare ("The first hole in its heat shield, and how many", Vector) = (0, 0, 0, 0)
        [HideInInspector] _OnRocketX ("From the part's own axes to the rocket's", Vector) = (1, 0, 0, 0)
        [HideInInspector] _OnRocketY ("Y", Vector) = (0, 1, 0, 0)
        [HideInInspector] _OnRocketZ ("Z", Vector) = (0, 0, 1, 0)

        [Toggle(_DUNE)] _Dune ("Sand, scrub and wet sand by vertex color", Float) = 0
        _ScrubA ("Scrub A", Color) = (1, 1, 1, 1)
        _ScrubB ("Scrub B", Color) = (1, 1, 1, 1)
        _WetA ("Wet sand A", Color) = (1, 1, 1, 1)
        _WetB ("Wet sand B", Color) = (1, 1, 1, 1)
    }
    SubShader
    {
        Tags { "RenderPipeline" = "UniversalPipeline" "RenderType" = "Opaque" "Queue" = "Geometry" }
        Cull [_Cull]

        HLSLINCLUDE
        #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

        CBUFFER_START(UnityPerMaterial)
            half4 _ColorA, _ColorB, _Glow, _ScrubA, _ScrubB, _WetA, _WetB, _Blown;
            float4 _Lumps, _Mix, _Stone, _Holes, _Burnt, _BurntShape, _BurntMark, _BurntBare, _OnRocketX, _OnRocketY, _OnRocketZ, _Indoors, _RoomUp;
            half _Rough, _Metal, _Streak, _Shaded;
            float _Bump, _Cull, _Dune, _LampPower;
        CBUFFER_END
        TEXTURE3D(_Noise);
        SAMPLER(sampler_Noise);
        TEXTURE2D(_Lamps);
        SAMPLER(sampler_Lamps);

        struct Corner { float3 place : POSITION; float3 normal : NORMAL; half4 color : COLOR; float2 lit : TEXCOORD0; };
        struct Point
        {
            float4 clip : SV_POSITION;
            float3 world : TEXCOORD0;
            float3 normal : TEXCOORD1;
            half4 color : TEXCOORD2;
            float3 own : TEXCOORD3; // Where it is on the model, in meters
            float2 lit : TEXCOORD4;
            float3 ownNormal : TEXCOORD5;
        };

        Point Place(Corner corner)
        {
            Point p;
            p.world = TransformObjectToWorld(corner.place);
            p.clip = TransformWorldToHClip(p.world);
            p.normal = TransformObjectToWorldNormal(corner.normal);
            p.color = corner.color;
            p.own = corner.place;
            p.lit = corner.lit;
            p.ownNormal = corner.normal;
            return p;
        }

        half3 Facing(float3 normal, bool front)
        {
            return normalize(normal) * (front || _Cull > 0.5 ? 1 : -1);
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
            #pragma shader_feature_local_fragment _DUNE
            #pragma shader_feature_local_fragment _ _LAMPS _SCREEN
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE
            #pragma multi_compile_fragment _ _SHADOWS_SOFT _SHADOWS_SOFT_LOW _SHADOWS_SOFT_MEDIUM _SHADOWS_SOFT_HIGH
            #pragma multi_compile_fragment _ _SCREEN_SPACE_OCCLUSION
            #pragma multi_compile_fragment _ _ADDITIONAL_LIGHTS
            #pragma multi_compile_fragment _ _CLUSTER_LIGHT_LOOP
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
            #include "Air.hlsl"
            #include "Lit.hlsl"
            #include "Grain.hlsl"
            #include "Scorch.hlsl"
            #include "Crater.hlsl"

            // The noise repeats every 8 lumps. The second, turned copy hides that and adds the fine grain.
            float Lumpy(float3 at)
            {
                float broad = SAMPLE_TEXTURE3D(_Noise, sampler_Noise, at / 8).r;
                float fine = SAMPLE_TEXTURE3D(_Noise, sampler_Noise, float3(at.x * 0.8 - at.z * 0.6, at.y, at.x * 0.6 + at.z * 0.8) * 0.7).r;
                return broad + (fine - 0.5) * 0.35;
            }

            // Fades to an even gray where the holes get smaller than a pixel.
            half Holed(float3 at, float3 normal)
            {
                float3 side = abs(normal);
                float2 flat_ = (side.y > side.x && side.y > side.z ? at.xz : side.x > side.z ? at.zy : at.xy) / _Holes.x;
                float far = length(fwidth(flat_)), radius = _Holes.y / _Holes.x;
                float hole = 1 - smoothstep(radius - far * 0.5, radius + far * 0.5, length(frac(flat_) - 0.5));
                return lerp(hole, 3.1416 * radius * radius, saturate(far * 1.6 - 0.4));
            }

            half4 Paint(Point p, bool front : SV_IsFrontFace) : SV_Target
            {
                float lump = Lumpy(p.own * _Lumps.xyz);
                half3 color = lerp(_ColorA.rgb, _ColorB.rgb, saturate((lump - _Mix.x) / (_Mix.y - _Mix.x)));
                half rough = _Rough, metal = _Metal;
                float height = lump * _Bump, away = length(p.world);
                float3 tilt = 0;
                #if _DUNE
                    float wide = Lumpy(p.own * 0.31);
                    float mottled = saturate((wide - 0.35) / 0.3);
                    float grown = saturate(p.color.r * 1.6 + Lumpy(p.own * 1.7) * 1.6 - 1.3);
                    color = lerp(color, lerp(_ScrubA.rgb, _ScrubB.rgb, mottled), grown);
                    color = lerp(color, lerp(_WetA.rgb, _WetB.rgb, mottled), p.color.g);
                    rough = lerp(rough, 0.35, p.color.g);
                    GrainyGround(p.own.xz, away, grown, p.color.g, color, height, tilt.xz);
                #endif
                if (any(_Stone > 0)) GrainyStone(p.own, away, _Stone, _Blown.rgb, color, height, tilt);
                half open = 1 - _Shaded * p.color.g;
                #if _DUNE
                    if (_Craters > 0) Cratered(p.world, p.normal, false, color, rough, open);
                #else
                    if (_Craters > 0) Cratered(p.world, normalize(p.normal), true, color, rough, open);
                #endif
                if (_Streak > 0)
                {
                    float run = SAMPLE_TEXTURE3D(_Noise, sampler_Noise, p.own * float3(1, 0.044, 1)).r;
                    half dirt = saturate(p.color.r * 0.6 + smoothstep(0.45, 0.75, run) * _Streak);
                    color *= lerp(1, half3(0.3, 0.26, 0.22), dirt);
                    rough = lerp(rough, 0.8, dirt);
                }
                if (_Holes.x > 0) color *= 1 - 0.93 * Holed(p.own, p.normal);
                float3 normal = Facing(p.normal, front);
                if (_Bump > 0) normal = normalize(Bumped(normal, p.world, height) + TransformObjectToWorldDir(tilt, false));

                half3 glow = _Glow.rgb;
                if (_Burnt.w > 0) Scorch(p.own, p.ownNormal * (front || _Cull > 0.5 ? 1 : -1), color, rough, metal, open, glow);
                #if _LAMPS
                    // The lamps are all around, so metal and the shine at a grazing angle just get their color back.
                    half3 lamps = SAMPLE_TEXTURE2D(_Lamps, sampler_Lamps, p.lit).rgb * _LampPower;
                    half graze = pow(1 - saturate(dot(normal, GetWorldSpaceNormalizeViewDir(p.world))), 5) * (1 - rough) * 0.6;
                    glow += lamps * (color + graze);
                #elif _SCREEN
                    glow += SAMPLE_TEXTURE2D(_Lamps, sampler_Lamps, p.lit).rgb * _LampPower;
                #else
                    // The same as on a suit. Lamps all around reach deeper into corners than the sky does, and even black paint shines a little.
                    half edge = 0.04 + pow(1 - saturate(dot(normal, GetWorldSpaceNormalizeViewDir(p.world))), 5) * (1 - rough) * 0.6;
                    glow += _Indoors.rgb * sqrt(open) * (0.68 + 0.32 * dot(normal, _RoomUp.xyz)) * (color + edge);
                    open *= 1 - 0.75 * _Indoors.w;
                #endif
                return Lit(p.clip, p.world, normal, color, metal, rough, open, glow);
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
            half4 Normals(Point p, bool front : SV_IsFrontFace) : SV_Target { return half4(Facing(p.normal, front), 0); }
            ENDHLSL
        }
    }
}
