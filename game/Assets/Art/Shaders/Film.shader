// Turns light into screen colors the way Blender's film look does, from a table Blender saved.
Shader "Space Race/Film"
{
    Properties { [NoScaleOffset] _Film ("Table", 2D) = "white" {} }
    SubShader
    {
        Tags { "RenderPipeline" = "UniversalPipeline" }
        Cull Off
        ZWrite Off
        ZTest Always

        Pass
        {
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Fragment
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.core/Runtime/Utilities/Blit.hlsl"

            TEXTURE2D(_Film);
            static const float Size = 48;

            half4 Fragment(Varyings p) : SV_Target
            {
                float4 seen = SAMPLE_TEXTURE2D_X_LOD(_BlitTexture, sampler_LinearClamp, p.texcoord, 0);
                // Only pictures of parts have see-through pixels, and there the light is already dimmed by how solid they are.
                float3 light = seen.rgb / max(seen.a, 1e-3);
                float3 at = saturate((log2(max(light, 1e-7) / 0.18) + 12.47393) / 16.5) * (Size - 1);
                float slice = floor(at.b);
                float2 uv = float2((at.r + 0.5) / (Size * Size), (at.g + 0.5) / Size);
                half3 low = SAMPLE_TEXTURE2D_LOD(_Film, sampler_LinearClamp, uv + float2(slice / Size, 0), 0).rgb;
                half3 high = SAMPLE_TEXTURE2D_LOD(_Film, sampler_LinearClamp, uv + float2(min(slice + 1, Size - 1) / Size, 0), 0).rgb;
                return half4(lerp(low, high, at.b - slice), seen.a);
            }
            ENDHLSL
        }
    }
}
