// Waves that come in, break and run up the beach. Needs _Noise and Grain.hlsl first.
#ifndef SPACE_RACE_SHORE
#define SPACE_RACE_SHORE

static const float WaveEvery = 7, WaveApart = 26, RunsUp = 0.006; // Seconds, meters and kilometers

struct Shore
{
    float reach;  // How far up the land the water is right now, in kilometers inland
    float wet;    // How wet the sand is
    float cloudy; // How much of the bottom the water hides
    float foam;
    float2 tilt;  // Of the water, east and north
};

// `repeats` has to be whole both ways, because the meters start again every 20 km.
float Lumps(float2 meters, float2 repeats, float layer) { return Grain(float3(meters * (repeats / 20000), layer)); }

Shore ShoreAt(float2 meters, float inland, float away)
{
    Shore shore = (Shore)0;
    float off = -inland * 1000, time = _Time.y;
    float seen = exp(-away / 6000) * smoothstep(-20, -8, off) * smoothstep(300, 120, off);
    shore.cloudy = 1;
    float close = exp(-away / 220);
    float2 drift = float2(-0.35, 0.12) * time;
    if (close > 0.01)
    {
        // Longer along the beach than across it.
        float2 ripples = float2(Lumps(meters + drift, float2(7600, 3100), time * 0.03) - 0.5, Lumps(meters + drift * 0.7, float2(5200, 4100), time * 0.03 + 0.5) - 0.5);
        ripples += (float2(Lumps(meters - drift, float2(31000, 17000), time * 0.05), Lumps(meters - drift * 1.4, float2(23000, 21000), time * 0.05 + 0.5)) - 0.5) * 0.45;
        shore.tilt = ripples * float2(0.36, 0.2) * close;
    }
    if (seen <= 0) return shore;

    // Each stretch of beach gets its waves a little earlier or later.
    float late = (Lumps(meters, 23, 0.2) - 0.5) * 6 + (Lumps(meters, 160, 0.4) - 0.5) * 0.9, turn = time / WaveEvery + late;
    float run = 0.5 - 0.5 * cos(TWO_PI * (turn + 0.1));
    // It never runs up in a straight line.
    float ragged = (Lumps(meters, 500, 0.7) - 0.5) * 2.6 + (Lumps(meters, 2100, 0.1) - 0.5) * 0.9;
    shore.reach = RunsUp * run * (run * 0.75 + ragged);
    shore.wet = smoothstep(-RunsUp * 1000 - 5, -RunsUp * 1000 + 1, off + (Lumps(meters, 700, 0.8) - 0.5) * 8);
    float deep = off + shore.reach * 1000;
    shore.cloudy = 1 - exp(-max(deep, 0) * 0.09);

    // Foam holds together at first, then tears into lace.
    float web = abs(Lumps(meters + drift * 0.3, 2900, 0.3 + time * 0.012) - 0.5) + abs(Lumps(meters, 9100, 0.6 + time * 0.02) - 0.5) * 0.6;
    float place = off / WaveApart + turn, wide = fwidth(off) / WaveApart, behind = frac(place);
    float number = floor(place), breaks = smoothstep(0.38, 0.52, Lumps(meters, float2(70, 45), frac(number * 0.37)));
    float zone = smoothstep(4, 12, off) * (1 - smoothstep(45, 100, off));
    float front = smoothstep(0, 0.03, behind) * (1 - smoothstep(0.06, 0.2, behind)), crest = smoothstep(0, 0.03, behind) * (1 - smoothstep(0.05, 0.6, behind));
    float thick = (crest * 0.6 + front * 2.6) * breaks * zone;
    // Too far to tell waves apart.
    thick = lerp(thick, 0.35 * zone * breaks, smoothstep(0.3, 0.9, wide));
    float edge = smoothstep(-0.2, 0.1, deep) * (1 - smoothstep(0.15, 3.5 + 2 * run, deep)) * 0.8;
    thick = max(thick, edge * lerp(1, 0.4, smoothstep(0.3, 0.9, wide)));
    shore.foam = saturate(smoothstep(0.02, 0.05, thick) * (1 - smoothstep(thick * 0.13, thick * 0.13 + 0.035, web)) * saturate(0.45 + thick)) * seen;
    // The water heaps up before it breaks.
    shore.tilt.x += sin(TWO_PI * behind) * 0.2 * zone * exp(-away / 700) * saturate(1 - wide);
    return shore;
}
#endif
