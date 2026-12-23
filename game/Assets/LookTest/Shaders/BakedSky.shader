// The sky and clouds as Blender drew them, from just under the horizon up. Below that, light bounced off the sand.
Shader "Space Race/Baked sky"
{
    Properties
    {
        [NoScaleOffset] _Sky ("Sky", 2D) = "black" {}
        _Lowest ("Bottom of the picture, 0.5 is the horizon", Float) = 0.48
        [HDR] _Ground ("Below the horizon", Color) = (0.2, 0.16, 0.1, 1)
    }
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

            TEXTURE2D(_Sky);
            SAMPLER(sampler_Sky);
            float _Lowest;
            half4 _Ground;

            struct Point { float4 clip : SV_POSITION; float3 way : TEXCOORD0; };

            Point Vertex(float3 place : POSITION)
            {
                Point p;
                p.clip = TransformObjectToHClip(place);
                p.way = place;
                return p;
            }

            half4 Fragment(Point p) : SV_Target
            {
                float3 way = normalize(p.way);
                float up = asin(clamp(way.y, -1, 1)) / PI + 0.5;
                // Blender's x is Unity's -x, and its y is Unity's -z.
                float2 at = float2(atan2(-way.x, -way.z) / TWO_PI + 0.5, (up - _Lowest) / (1 - _Lowest));
                half3 sky = SAMPLE_TEXTURE2D_LOD(_Sky, sampler_Sky, float2(at.x, max(at.y, 0.002)), 0).rgb;
                return half4(lerp(_Ground.rgb, sky, smoothstep(_Lowest, _Lowest + 0.01, up)), 1);
            }
            ENDHLSL
        }
    }
}
