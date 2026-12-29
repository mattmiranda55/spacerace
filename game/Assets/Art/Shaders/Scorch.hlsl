// What coming home from orbit does to paint and metal: soot in streaks along the wind, char where it was hottest, flakes that came off, and the
// red heat itself. SpaceRace.Drawing.Scorch sets the numbers. Needs _Noise first.
#ifndef SPACE_RACE_SCORCH
#define SPACE_RACE_SCORCH

// Where pieces of heat shields flew off, for every rocket: on the rocket, and how far the hole reaches. All in meters.
float4 _BareSpots[128];

// Every flight looks at another part of the noise, so no two burn the same.
float Specks(float3 at) { return _Noise.Sample(sampler_Noise, at + _BurntMark.xyz).r; }

// The middle of the six-sided tile this is on.
float2 Tile(float2 at, float wide)
{
    float2 grid = float2(wide, wide * 1.7320508), a = (floor(at / grid) + 0.5) * grid, b = floor(at / grid + 0.5) * grid;
    float2 toA = at - a, toB = at - b;
    return dot(toA, toA) < dot(toB, toB) ? a : b;
}

// Holes where tiles are gone, with sharp edges, and the mark of the hot, rough air that runs on behind each.
void Holes(float3 at, float3 normal, float3 wind, float radius, float across, float narrow, out float bare, out float trail)
{
    bare = trail = 0;
    for (int i = 0; i < (int)_BurntBare.y; i++)
    {
        float4 spot = _BareSpots[(int)_BurntBare.x + i];
        float2 from, way;
        if (across > 0.5)
        {
            // Rolled out flat: round the hull, and along it. The air parts at the front and runs to both sides.
            from = float2(atan2(at.z * spot.x - at.x * spot.z, dot(at.xz, spot.xz)) * radius, at.y - spot.y);
            way = normalize(float2(sign(spot.z * wind.x - spot.x * wind.z) * across, -wind.y * 0.6));
            if (length(at.xz) > radius * 1.12) continue;
        }
        else
        {
            from = at.xz - spot.xz;
            way = normalize(spot.xz + 1e-3);
            if (normal.y * wind.y < 0.3) continue;
        }
        float size = spot.w, tile = clamp(size * 0.45, 0.16, 0.42);
        // The tiles don't care where the hole's middle is, and it's longer one way than the other.
        float2 shifts = frac(spot.xy * 7.31) * tile * float2(1, 1.73), middle = Tile(from + shifts, tile) - shifts;
        float leans = frac(spot.y * 3.7) * 3.14;
        float2 long_ = float2(cos(leans), sin(leans));
        float away = length(float2(dot(middle, long_) * 0.72, dot(middle, float2(-long_.y, long_.x)) * 1.35));
        bare = max(bare, step(away + frac(sin(dot(floor(middle / tile * 4 + 0.5), float2(12.99, 78.23)) + spot.y) * 43758.5) * size * 0.75, size));
        float on = dot(from, way) / size, off = abs(dot(from, float2(-way.y, way.x))) / size;
        trail = max(trail, smoothstep(-0.4, 0.7, on) * exp(-max(on - 0.7, 0) / 4.5) * smoothstep(1.15 + 0.08 * on, 0.25, off + (narrow - 0.5) * 1.3));
    }
}

// What a black body shines with next to one of 2200 K, at the middle of red, green and blue. Wien's law.
half3 Shining(float kelvin)
{
    return float3(1, 0.52, 0.137) * exp(float3(-23587, -26160, -30942) * (1 / max(kelvin, 300) - 1 / 2200.0));
}

// The air runs round the hull and toward its end at the same time. On a round one, with the wind this far off its length, that makes lines on which
// tan(angle / 2) grows evenly with e to the distance, so following one back tells which streak a spot is on.
float3 AlongTheWind(float3 at, float3 wind, float radius, float behind)
{
    float across = length(wind.xz);
    float2 side = across > 0.05 ? wind.xz / across : float2(1, 0);
    float angle = atan2(dot(at.xz, float2(-side.y, side.x)), dot(at.xz, side));
    float before = 2 * atan(tan(clamp(angle, -3.1, 3.1) * 0.5) * exp(-behind / radius * 0.3 * across));
    return float3(cos(before) * radius, behind * 0.055, sin(before) * radius);
}

void Scorch(float3 own, float3 ownNormal, inout half3 color, inout half rough, inout half metal, inout half open, inout half3 glow)
{
    float4 local = float4(own, 1);
    float3 at = float3(dot(_OnRocketX, local), dot(_OnRocketY, local), dot(_OnRocketZ, local));
    float3 normal = normalize(float3(dot(_OnRocketX.xyz, ownNormal), dot(_OnRocketY.xyz, ownNormal), dot(_OnRocketZ.xyz, ownNormal)));
    float3 wind = _Burnt.xyz;
    float amount = _Burnt.w, radius = _BurntShape.x, low = _BurntShape.y, high = _BurntShape.z;
    float facing = dot(normal, wind), across = length(wind.xz);

    // How far behind the front it is, in half widths: round the side, or along it when it falls end first.
    float around = across > 0.05 ? 1 - dot(at.xz, wind.xz / across) / radius : 1;
    float along = (wind.y < 0 ? at.y - low : high - at.y);
    float behind = lerp(along / radius, around, smoothstep(0.45, 0.8, across));
    float reach = lerp(saturate(1.12 - behind * 0.5) + 0.25 * saturate(facing), 0.8, _BurntMark.w);

    float3 streaked = AlongTheWind(at, wind, radius, along);
    float fine = 1 / sqrt(radius);
    float wide = Specks(streaked * 0.16 * fine + 0.3), narrow = Specks(streaked * float3(0.62, 0.8, 0.62) * fine), lumps = Specks(at * 0.11 * fine + 0.7), grain = Specks(at * 0.9);
    float thin = Specks(streaked * float3(2.1, 1.3, 2.1) * fine + 0.4);
    narrow = lerp(narrow, thin, 0.4);
    float soot = amount * reach * 1.45 - 0.42 + (wide - 0.5) * 1.7 + (narrow - 0.5) * 1.1 + (lumps - 0.5) * 0.9;
    float bare = 0, trail = 0;
    if (_BurntBare.y > 0) Holes(at, normal, wind, radius, across, narrow, bare, trail);
    soot += trail * 1.5;
    // The gaps between two parts fill up with it.
    half gap = smoothstep(0.96, 0.99, abs(normal.y)) * across;
    soot += gap;
    open *= 1 - 0.95 * gap;
    float brown = smoothstep(-0.12, 0.5, soot) * amount, black = smoothstep(0.35, 1.05, soot) * amount;

    float bright = dot(color, half3(0.3, 0.6, 0.1)), pale = smoothstep(0.05, 0.25, bright);
    half3 toasted = lerp(color * half3(0.95, 0.72, 0.42), half3(0.125, 0.068, 0.031), brown);
    half3 burnt = lerp(color, toasted, brown * lerp(0.55, 1, pale));
    burnt = lerp(burnt, half3(0.013, 0.0115, 0.0105) * (0.6 + 0.8 * grain), black);
    // Metal in what burned off turns to rust, in big patches that trail off with the wind. Only something wide that came down side first has room for them.
    float side = smoothstep(0.45, 0.8, across);
    float patches = Specks(streaked * float3(0.09, 0.05, 0.09) * fine + 0.55) + (narrow - 0.5) * 0.6 + (lumps - 0.5) * 0.35
        + 0.3 * smoothstep(0.62, 0.3, (at.y - low) / (high - low)) - 0.08;
    float rust = smoothstep(0.47, 0.66, patches) * smoothstep(1.75, 0.9, behind) * brown * side;
    black *= 1 - 0.5 * rust;
    burnt = lerp(burnt, lerp(half3(0.1, 0.03, 0.011), half3(0.34, 0.125, 0.034), saturate(narrow * 1.6 - 0.35)) * (0.75 + 0.5 * grain), rust * smoothstep(0.24, 0.5, thin) * 0.92);
    // Pale ash that ran along with the wind.
    float ash = smoothstep(0.52, 0.74, narrow + (wide - 0.5) * 0.9 + (lumps - 0.5) * 0.4) * smoothstep(0.35, 0.8, brown);
    burnt = lerp(burnt, half3(0.4, 0.37, 0.33) * (0.7 + 0.6 * grain), ash * lerp(0.45, 0.75, side));
    // Flakes that came off with their char, more of them in some places than in others.
    float far = length(fwidth(at)), groups = Specks(at * 0.07 * fine + 0.21);
    float flakes = smoothstep(0.735, 0.76, Specks(at * float3(0.42, 0.3, 0.42) + 0.13) + (groups - 0.55) * 0.55 + (grain - 0.5) * 0.12) * smoothstep(0.35, 0.7, brown) * saturate(1.4 - far * 6);
    burnt = lerp(burnt, half3(0.62, 0.59, 0.54) * (0.75 + 0.4 * grain), flakes * lerp(1, 0.75, side));

    // The steel under a lost tile, blued and browned by the heat.
    burnt = lerp(burnt, lerp(half3(0.36, 0.34, 0.32), half3(0.2, 0.13, 0.1), saturate(wide * 1.6 - 0.4)) * (0.65 + 0.7 * grain), bare);
    color = burnt;
    float covered = saturate(brown * 0.7 + black) * (1 - bare);
    metal = lerp(metal, 0.75, bare);
    rough = lerp(rough, 0.5, bare);
    rough = lerp(rough, 0.85, covered);
    metal *= 1 - covered;

    // Red hot, as hot as the wind can keep it at that slant.
    float kelvin = _BurntShape.w * pow(saturate(facing * 0.95 + 0.05), 0.25) * (0.93 + 0.14 * narrow) * (1 + 0.14 * bare + 0.05 * trail);
    if (_BurntShape.w > 700) glow += Shining(kelvin) * 9;
}
#endif
