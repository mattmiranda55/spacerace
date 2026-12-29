// What a crash does to the ground's colors. SpaceRace.Drawing.CraterModel says where. Needs _Noise first.
#ifndef SPACE_RACE_CRATER
#define SPACE_RACE_CRATER

#define MOST_CRATERS 4
float _Craters;                      // How many there are
float4x4 _CraterFrom[MOST_CRATERS];  // From the world to meters along it, up and across it
float4 _CraterSize[MOST_CRATERS];    // From the middle to the rim along and across, how far round it's burnt, and how much more was thrown forward
float4 _CraterOwn[MOST_CRATERS];     // Where in the noise its own pattern is, and how deep it is

// The noise, with only the detail that can be seen from this far away.
float Speck(float3 at, float often, float away) { return SAMPLE_TEXTURE3D_LOD(_Noise, sampler_Noise, at, log2(max(often * away * 0.16, 1))).r; }

// open is how much of the sky it still sees. walls is for anything but bare ground.
void Cratered(float3 world, float3 normal, bool walls, inout half3 color, inout half rough, inout half open)
{
    float seen = length(world);
    [loop] for (int i = 0; i < (int)_Craters; i++)
    {
        float3 at = mul(_CraterFrom[i], float4(world, 1)).xyz;
        float4 size = _CraterSize[i], own = _CraterOwn[i];
        float2 out1 = at.xz / size.xy;
        float away = length(out1), meters = length(at.xz);
        if (abs(at.y) > own.w + 3 || away > 9 && meters > size.z * 1.9) continue;
        // Buildings stay clean: only what lies on the ground gets dirty, and slabs that the rim has lifted.
        if (walls && at.y > 0.6 + (away < 1.9 ? own.w * 0.25 : 0)) continue;
        float2 way = out1 / max(away, 0.001);
        float coarse = Speck(float3(at.x, 0.3, at.z) * 0.09 + own.xyz, 0.09, seen) - 0.5, fine = Speck(float3(at.x, 0.7, at.z) * 0.62 + own.zxy, 0.62, seen) - 0.5;

        // Damp sand from below: all of the hole, and thrown out in rays that thin out with the distance.
        float rays = Speck(float3(way * 0.36, 0) + own.xyz, 0.06, seen) * 0.65 + Speck(float3(way * 1.15, 0.5) + own.yzx, 0.18, seen) * 0.35;
        float reach = 1.45 + 6 * pow(saturate((rays - 0.38) * 2.4), 1.6) * (1 + 1.6 * size.w * way.x);
        float thrown = saturate((reach - away) / (reach * 0.55) + (fine + coarse) * 0.9 * saturate(away - 0.7));
        half3 damp = half3(0.33, 0.25, 0.155) * (1 + fine * 0.9 + coarse * 0.5);
        // Lighter where it slid down from the rim.
        damp *= lerp(0.72, 1.1, smoothstep(0.15, 0.95, away + coarse * 0.5));
        float lies = walls ? smoothstep(0.5, 0.8, dot(normal, _CraterFrom[i][1].xyz)) : 1;
        thrown *= lies;
        color = lerp(color, damp, thrown);
        rough = lerp(rough, 0.92, thrown);

        // Soot, blown outward too.
        float burnt = 1 - smoothstep(0.15, 1, meters / size.z * (1.35 - 0.7 * rays) - coarse * 0.55 - fine * 0.2);
        // Most of what's in the hole was still under the ground when it burned.
        burnt *= size.z > 0 ? lerp(0.45, 1, smoothstep(0.6, 1.1, away)) * lies : 0;
        color = lerp(color, half3(0.022, 0.019, 0.017) * (1 + fine), burnt * 0.88);
        rough = lerp(rough, 0.95, burnt);

        // Low in the hole there's less sky.
        open *= 1 - 0.45 * saturate(-at.y / max(own.w, 0.01)) * saturate(1.2 - away);
    }
}

// How much of the grass is gone, and how much of the rest is burnt.
float2 Mown(float3 world)
{
    float2 lost = 0;
    [loop] for (int i = 0; i < (int)_Craters; i++)
    {
        float3 at = mul(_CraterFrom[i], float4(world, 1)).xyz;
        float ragged = Speck(float3(at.x, 0.3, at.z) * 0.09 + _CraterOwn[i].xyz, 1, 1) - 0.5;
        lost.x = max(lost.x, smoothstep(1.9, 1.6, length(at.xz / _CraterSize[i].xy) + ragged * 1.4));
        lost.y = max(lost.y, smoothstep(1.25, 0.6, length(at.xz) / max(_CraterSize[i].z, 0.01) + ragged * 0.8));
    }
    return lost;
}
#endif
