// The planet on a crew's map, seen straight on from far away. It fills its picture from edge to edge.
Shader "Space Race/Globe"
{
    Properties { _Land ("Where there's land", 2D) = "black" {} }
    SubShader
    {
        Pass
        {
            Cull Off ZWrite Off ZTest Always Blend Off
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #include "UnityCG.cginc"

            sampler2D _Land;
            /// The place in the middle: longitude and latitude in radians. Z is how many pixels the globe is wide.
            float4 _Middle;
            static const float3 Lamp = float3(-0.42, 0.50, 0.76);

            struct Seen { float4 clip : SV_POSITION; float2 at : TEXCOORD0; };

            Seen Vert(appdata_img v)
            {
                Seen o;
                o.clip = UnityObjectToClipPos(v.vertex);
                o.at = v.texcoord * 2 - 1;
                return o;
            }

            // Lines 15 degrees apart, a pixel or so wide.
            float Line(float degrees, float wide)
            {
                float off = abs(frac(degrees / 15 + 0.5) - 0.5) * 15;
                return 1 - smoothstep(wide * 0.5, wide * 1.5, off);
            }

            float4 Frag(Seen i) : SV_Target
            {
                float far = dot(i.at, i.at);
                float3 p = float3(i.at, sqrt(saturate(1 - far)));
                float s, c;
                sincos(_Middle.y, s, c);
                float lat = asin(clamp(p.y * c + p.z * s, -1, 1)), lon = _Middle.x + atan2(p.x, p.z * c - p.y * s);
                float2 on = float2(frac(lon / (2 * UNITY_PI) + 0.5), lat / UNITY_PI + 0.5);
                float land = smoothstep(0.35, 0.65, tex2Dlod(_Land, float4(on, 0, 0)).r), lit = max(0.10, dot(p, Lamp));
                float3 sea = float3(8, 16, 40) + float3(14, 30, 58) * lit;
                float pixel = 180 / (UNITY_PI * _Middle.z * max(p.z, 0.15)) * 2;
                sea += float3(16, 24, 40) * max(Line(degrees(lon), pixel / max(cos(lat), 0.2)), Line(degrees(lat), pixel)) * (cos(lat) > 0.12);
                float3 ground = float3(205, 216, 232) * 0.92 * lit + float3(20, 26, 44);
                float3 color = lerp(sea, ground, land) + float3(0.4, 0.7, 1) * pow(1 - p.z, 3) * 120 * lit;
                float edge = saturate((1 - sqrt(far)) * _Middle.z * 0.5);
                return float4(GammaToLinearSpace(color / 255), edge);
            }
            ENDHLSL
        }
    }
}
