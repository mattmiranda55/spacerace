// The sky, its light and the haze, for every shader. The camera is always at 0, 0, 0. SpaceRace.Drawing.Daylight sets the numbers.
#ifndef SPACE_RACE_AIR
#define SPACE_RACE_AIR

float4x4 _SkyFromWorld; // A direction in the world to one in the sky's picture, where z is up.
float4 _Height;         // Camera's height in meters, planet's radius, height the air thins over, share of the sky's light left
half4 _Below;           // Light coming up from the ground
half4 _GroundSun;       // Sunlight at the ground
TEXTURE2D(_SkyPicture);
TEXTURE2D(_ClearSky);
TEXTURE2D(_SkyLight);
SAMPLER(sky_trilinear_repeatU_clampV_sampler);

static const float PictureBottom = 0.48; // Of the whole way round. 0.5 is the horizon.
static const float HazeLength = 40000;   // Meters at the ground until about two thirds is haze
static const float CloudsUpTo = 3500;
static const half3 HighAir = half3(0.09, 0.2, 0.46), LowAir = half3(0.38, 0.55, 0.75);

// How blue the air looks from the camera's height. The painted sky is the one seen from the ground.
float FromAbove() { return smoothstep(800, 14000, _Height.x); }

float2 Around(float3 way) { return float2(atan2(way.x, way.y) / TWO_PI + 0.5, asin(clamp(way.z, -1, 1)) / PI + 0.5); }

float2 OnPicture(float2 around) { return float2(around.x, max((around.y - PictureBottom) / (1 - PictureBottom), 0.045)); }

half3 PaintedSky(float2 around, float blur)
{
    half3 clear = SAMPLE_TEXTURE2D_LOD(_ClearSky, sky_trilinear_repeatU_clampV_sampler, OnPicture(around), 0).rgb;
    half3 cloudy = SAMPLE_TEXTURE2D_LOD(_SkyPicture, sky_trilinear_repeatU_clampV_sampler, OnPicture(around), blur).rgb;
    return lerp(cloudy, clear, saturate(_Height.x / CloudsUpTo));
}

float Dip() { return acos(_Height.y / (_Height.y + max(_Height.x, 0))); }

// The sky in a direction of the picture's, thinner the higher the camera is. Alpha is how much it covers of what's behind.
half4 SkyAt(float3 way)
{
    float dip = Dip(), up = asin(clamp(way.z, -1, 1));
    float2 around = Around(way);
    around.y = (up + dip) / (HALF_PI + dip) * 0.5 + 0.5;
    float lowest = way.z < 0 ? (_Height.y + _Height.x) * sqrt(1 - way.z * way.z) - _Height.y : _Height.x;
    float through = way.z < 0 ? 14 : 1 / (way.z + 0.08);
    float cover = 1 - exp(-4 * through * exp(-max(lowest, 0) / _Height.z));
    half3 blue = lerp(HighAir, LowAir, exp(-max(lowest, 0) / _Height.z));
    return half4(lerp(PaintedSky(around, 0), blue, FromAbove() * 0.85) * cover, cover);
}

half3 LightFromSky(float3 normal)
{
    float3 way = mul((float3x3)_SkyFromWorld, normal);
    half3 sky = SAMPLE_TEXTURE2D_LOD(_SkyLight, sky_trilinear_repeatU_clampV_sampler, Around(way), 0).rgb;
    return sky * _Height.w + _Below.rgb * (0.5 - 0.5 * way.z);
}

half3 Mirrored(float3 view, float3 normal, float rough)
{
    float3 way = mul((float3x3)_SkyFromWorld, reflect(-view, normal));
    half3 sky = PaintedSky(Around(way), clamp(log2(rough * rough * 1300), 0, 8)) * _Height.w;
    float edge = 0.02 + rough * 0.6;
    return lerp(_Below.rgb, sky, smoothstep(-edge, edge, way.z));
}

half3 Hazy(half3 color, float3 world)
{
    float away = length(world);
    float3 way = mul((float3x3)_SkyFromWorld, world / away);
    float h = _Height.x, r = _Height.y + h;
    float there = max(h + away * way.z + away * away * (1 - way.z * way.z) / (2 * r), 0);
    float low = min(h, there), high = max(h, there), thick = _Height.z;
    float air = high - low < 1 ? exp(-low / thick) : thick * (exp(-low / thick) - exp(-high / thick)) / (high - low);
    float haze = 1 - exp(-away * air / HazeLength);
    half3 far = SAMPLE_TEXTURE2D_LOD(_ClearSky, sky_trilinear_repeatU_clampV_sampler, OnPicture(float2(Around(way).x, 0.51)), 0).rgb;
    float plain = lerp(0.9, 1, smoothstep(0.4, 0.9, -way.z)); // Straight down has no compass direction to take a color from.
    return lerp(color, lerp(far, LowAir * 0.75, FromAbove() * plain), haze);
}
#endif
