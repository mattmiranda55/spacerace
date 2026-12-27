// What the ground looks like from a person's height: grains, ripples and dead grass. Fades out before it would shimmer. Needs _Noise first.
#ifndef SPACE_RACE_GRAIN
#define SPACE_RACE_GRAIN

static const float GrainsUpTo = 70; // Meters away

// The noise repeats every 1, and has 8 lumps on the way. A little sharper than usual, because the ground is mostly seen from the side.
float Grain(float3 at) { return _Noise.SampleBias(sampler_Noise, at, -0.8).r; }

// Tilts a surface by how fast a height changes across the screen.
float3 Bumped(float3 normal, float3 world, float height)
{
    float3 dx = ddx(world), dy = ddy(world);
    float3 r1 = cross(dy, normal), r2 = cross(normal, dx);
    float area = dot(dx, r1);
    float3 slope = sign(area) * (ddx(height) * r1 + ddy(height) * r2);
    return normalize(abs(area) * normal - slope);
}

// Dead stalks lying one way. 0 is between them.
float Stalks(float2 at, float2 way, float layer, float bent)
{
    float2 along = float2(dot(at, way), dot(at, float2(-way.y, way.x)));
    along.y += bent * 0.9;
    return smoothstep(0.52, 0.7, Grain(float3(along.x * 0.7, along.y * 4.4, layer)));
}

// at is in meters, grown is how much scrub there is, and wet how wet the sand is. Small bumps go in tilt, along at, and wide ones in height,
// because Bumped works in blocks of 2 pixels, and that shows on anything small.
void GrainyGround(float2 at, float away, float grown, float wet, inout half3 color, inout float height, inout float2 tilt)
{
    float near = 1 - smoothstep(GrainsUpTo * 0.5, GrainsUpTo, away);
    if (near <= 0) return;
    float bare = (1 - grown) * (1 - wet);
    float fine = Grain(float3(at.x, 0.37, at.y) * 3.7) - 0.5, middle = Grain(float3(at.y, 0.71, at.x) * 0.57) - 0.5, broad = Grain(float3(at.x, 0.13, at.y) * 0.045) - 0.5;

    // The wind's ripples, steeper on the far side.
    float turn = dot(at, float2(0.93, 0.37)) * 52 + broad * 60 + middle * 7;
    float strong = saturate(1.3 - fwidth(turn) * 0.45) * bare * smoothstep(-0.02, 0.09, broad + middle * 0.3);
    float ripple = sin(turn + 0.45 * sin(turn)) * strong, slope = cos(turn + 0.45 * sin(turn)) * (1 + 0.45 * cos(turn)) * strong;

    half3 shade = 1 + fine * lerp(1.15, 0.6, wet) + middle * lerp(0.55, 0.25, wet) + ripple * 0.06;
    // Bits of shell, and dark grains.
    float bits = Grain(float3(at.x + at.y, 0.9, at.y - at.x) * 1.9);
    shade += (smoothstep(0.79, 0.84, bits) * 0.45 - smoothstep(0.24, 0.17, bits) * 0.4) * (1 - grown);
    height += near * middle * 0.02 * (1 - 0.7 * wet);
    tilt += near * (float2(fine, bits - 0.5) * 0.8 * (1 - 0.7 * wet) - float2(0.93, 0.37) * slope * 0.17);

    if (grown > 0)
    {
        float lying = max(Stalks(at, float2(0.8, 0.6), 0.2, middle), max(Stalks(at, float2(-0.28, 0.96), 0.5, -middle) * 0.9, Stalks(at, float2(0.99, -0.14), 0.8, broad * 3) * 0.8));
        shade *= lerp(1, half3(0.66, 0.64, 0.6) + lying * half3(0.66, 0.6, 0.46), grown * 0.85);
    }
    color *= lerp(1, max(shade, 0.1), near);
}

// Stones in tarmac, pits in concrete, cracks and blown sand. kind is how much of each.
void GrainyStone(float3 at, float away, float4 kind, half3 sand, inout half3 color, inout float height, inout float3 tilt)
{
    float near = 1 - smoothstep(GrainsUpTo * 0.5, GrainsUpTo, away);
    if (near <= 0) return;
    float2 stones = float2(Grain(at * 6.3), Grain(at.yzx * 3.1 + at.zxy * 1.7)) - 0.5;
    float fine = stones.x * 0.6 + stones.y * 0.4, middle = Grain(at.zxy * 0.7 + 0.3) - 0.5, broad = Grain(at * 0.05) - 0.5;
    half3 shade = 1 + fine * kind.x * 2 + middle * 0.7;
    shade += kind.x * (smoothstep(0.08, 0.15, fine) * 0.8 - smoothstep(-0.08, -0.17, fine) * 0.35);
    shade *= 1 - kind.y * smoothstep(-0.17, -0.23, Grain(at * 2.3 + 0.6) - 0.5) * 0.55;
    height += near * middle * 0.006;
    tilt += near * kind.x * float3(stones.x, stones.y - stones.x, stones.y) * 0.38;
    if (kind.z > 0)
    {
        float line_ = abs(Grain(at.yzx * 0.043 + 0.2) - 0.5 + middle * 0.045), wide = fwidth(line_);
        float crack = (1 - smoothstep(0.0012, 0.003 + wide, line_)) * saturate(0.004 / max(wide, 0.0001)) * smoothstep(-0.01, 0.04, broad) * kind.z;
        shade *= 1 - crack * 0.75;
    }
    color *= lerp(1, max(shade, 0.08), near);
    if (kind.w > 0)
    {
        float drift = smoothstep(0.02, 0.24, broad * 0.9 + middle * 0.35 + fine * 0.45) * kind.w * 0.8;
        color = lerp(color, sand * (1 + fine), drift * near);
    }
}
#endif
