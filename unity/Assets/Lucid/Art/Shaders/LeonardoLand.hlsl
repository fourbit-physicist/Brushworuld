#ifndef LUCID_LEONARDO_LAND_INCLUDED
#define LUCID_LEONARDO_LAND_INCLUDED
// The land behind Lisa in the paint of the panel itself. From where the painter stood each place in it lies on his line of sight
// to that place on the panel, so there the land is the painting; and the farther one walks from his line of sight, the more it is
// the land's own. One picture holds all of it (art/likeness/land.py makes it), carried on to both sides and behind her:
// rows 0 to 879 the land, 900 to 1339 the sky without its mountains, 1360 to 1799 how much mountain there is before the sky.
TEXTURE2D(_LeoLand); SAMPLER(sampler_LeoLand);
float4 _LeoEasel;        // the painter's eye, and w: 1 when there is such a land at all
float4 _LeoAcross;       // xz: to the right of the panel, zw: into it

// Across the panel in pixels of its thousand, from its middle, and down it. `way` is a direction from the painter's eye.
float2 LeoPanelAt(float3 way)
{
    float x = dot(way.xz, _LeoAcross.xy), z = dot(way.xz, _LeoAcross.zw);
    return float2(atan2(x, z), -way.y / max(length(float2(x, z)), 1e-4)) * 3193 + float2(0, 395);
}
float3 LeoLandRow(float2 at, float top, float rows, float lod)
{
    // Past the end of what was carried on it runs back again, and both ends meet behind him.
    float t = abs(at.x) / 4096;
    t = t > 1 ? 1 - (t - 1) * 0.69 : t;
    float2 uv = float2(0.5 + 0.5 * t * sign(at.x), 1 - (top + clamp(at.y, 2, rows - 3)) / 2048);
    return SAMPLE_TEXTURE2D_LOD(_LeoLand, sampler_LeoLand, uv, lod).rgb;
}
float LeoLandLod(float3 way)
{
    float3 a = ddx(way), b = ddy(way);
    return max(0, 0.5 * log2(max(dot(a, a), dot(b, b)) * 3193 * 3193));
}
// The place's own color `c`, already aged, and over it the panel's.
float3 LeoPainted(float3 c, float3 world, float3 eye)
{
    if (_LeoEasel.w < 0.5) return c;
    float3 off = world - _LeoEasel.xyz;
    float far = length(off);
    float3 way = off / max(far, 0.01);
    float lod = LeoLandLod(way);
    float2 at = LeoPanelAt(way);
    // What one stands beside is the thing itself: his paint is for what lies far from the eye as well.
    float off_ = length(world - eye), apart = smoothstep(45, 120, off_);
    float there = smoothstep(14, 45, far) * smoothstep(12, 45, off_);
    // What lies below the picture's edge, before the low wall, takes the color the land has along that edge.
    float3 edge = LeoLandRow(float2(at.x, 790 + 24 * sin(at.x * 0.011)), 0, 880, 5.5);
    float light = dot(c, float3(0.30, 0.55, 0.15));
    float own = saturate(1 - length(eye - _LeoEasel.xyz) / 60);
    c = lerp(c, edge * clamp(light / 0.12, 0.35, 1.15), 0.80 * there * (0.35 + 0.65 * own) * smoothstep(560, 760, at.y));
    float seen = smoothstep(0.900, 0.985, dot(way, normalize(world - eye)));
    float in_ = smoothstep(384, 398, at.y) * smoothstep(872, 838, at.y) * smoothstep(24, 46, far) * smoothstep(24, 60, off_);
    if (in_ * seen <= 0) return c;
    return lerp(c, LeoLandRow(at, 0, 880, lod), in_ * seen);
}
// His sky, which goes over into the place's own higher up.
float3 LeoPaintedSky(float3 c, float3 way)
{
    if (_LeoEasel.w < 0.5) return c;
    float2 at = LeoPanelAt(way);
    float in_ = smoothstep(-1500, 40, at.y), above = max(0, 60 - at.y);
    // Over the panel's upper edge its color goes on, softer the higher it is, and no row comes twice.
    at.y = above > 0 ? 60 + 120 * (1 - exp(-above / 200)) : at.y;
    return in_ <= 0 ? c : lerp(c, LeoLandRow(at, 900, 440, LeoLandLod(way) + 4.6 * smoothstep(0, 140, above)), in_);
}
#endif
