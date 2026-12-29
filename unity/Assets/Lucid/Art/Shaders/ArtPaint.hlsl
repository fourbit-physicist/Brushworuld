#ifndef LUCID_ART_PAINT_INCLUDED
#define LUCID_ART_PAINT_INCLUDED
#include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

// What every painted surface shares. The place's director (StarryNight.cs) sets these once a frame.
// One sheet of brushstrokes, all lying along u, that repeats in both directions:
// r, g: how the paint's surface slopes along and across the stroke; b: how thick the paint is; a: which stroke.
TEXTURE2D(_ArtStrokes); SAMPLER(sampler_ArtStrokes);
float _ArtTime;          // the place's own clock, so a still picture and a run agree
float4 _ArtMoonDir;      // toward the moon
float4 _ArtWest;         // toward the weak second light, low in the west of the place
float4 _ArtMoonColor;
float4 _ArtAir;          // light from the whole sky
float4 _ArtMist;         // rgb: the color far things go to, a: how fast, per meter
float4 _ArtWalker;       // xyz: the person's feet, w: how far around them plants give way
float4 _ArtWind;         // xy: the way it blows, z: how hard
float4 _ArtLampPos[8];   // xyz, w: reach in meters. The eight lamps nearest the person
float4 _ArtLampColor[8];

struct ArtDab
{
    float thick;         // 0 is bare canvas, 1 the thickest paint
    float2 slope;        // along and across the stroke
    float id;            // the same all over one stroke, so a stroke can be one pigment
};

ArtDab ArtDabAt(float2 uv, float2 dx, float2 dy)
{
    float4 t = SAMPLE_TEXTURE2D_GRAD(_ArtStrokes, sampler_ArtStrokes, uv, dx, dy);
    ArtDab d;
    d.slope = t.rg * 2 - 1;
    d.thick = t.b;
    d.id = t.a;
    return d;
}

// Strokes of about the same size on the eye wherever they are: `fine` halves the stroke each time it rises by
// one, and between two sizes the thicker paint shows through first, as one layer of strokes laid over another.
ArtDab ArtDabs(float2 uv, float2 dx, float2 dy, float fine)
{
    float k = floor(fine), f = fine - k;
    float a = exp2(k), b = a * 2;
    // Each size has its own place on the sheet, the same whether it is the larger of the two or the smaller: else every
    // stroke is cut where one pair of sizes hands over to the next.
    ArtDab A = ArtDabAt(uv * a + frac(k * float2(0.37, 0.61)), dx * a, dy * a);
    ArtDab B = ArtDabAt(uv * b + frac((k + 1) * float2(0.37, 0.61)), dx * b, dy * b);
    float w = smoothstep(0.42, 0.58, f + (B.thick - A.thick) * 0.45);
    ArtDab d;
    d.thick = lerp(A.thick, B.thick, w);
    d.slope = lerp(A.slope, B.slope, w);
    d.id = w > 0.5 ? B.id : A.id;
    return d;
}

// 1 inside a stroke, 0 where one gives way to the next: there the sheet reads as every number between the two, and a
// color picked by number would come out as specks.
float ArtWithin(ArtDab d) { return 1 - smoothstep(0.004, 0.03, fwidth(d.id)); }

// What a place painted on bare board sets, and any other leaves at nothing.
float4 _ArtGround;       // rgb: the board itself, w: how much of it shows where the paint is thin
float4 _ArtDusk;         // rgb: what a shadow turns to, w: 1 to use it in place of the night's blue
// A cry that goes through the land as a wave. xz: where it comes from, w: how far it has come, in meters.
float4 _ArtCry;
float4 _ArtCryTune;      // x: how far it bends things, as a slope; y: from crest to crest; z: how deep the wave is; w: how it reddens

float ArtCryAt(float3 world)
{
    float past = (distance(world.xz, _ArtCry.xz) - _ArtCry.w) / max(_ArtCryTune.z, 1);
    return exp(-past * past);
}

// It bends what is far and leaves what is near alone, so that nobody's own floor ever moves.
float3 ArtCried(float3 world)
{
    if (_ArtCryTune.x <= 0) return world;
    float far = distance(world.xz, _ArtWalker.xz);
    float most = _ArtCryTune.x * ArtCryAt(world) * smoothstep(12, 80, far) * min(far, 1400);
    float turn = (distance(world.xz, _ArtCry.xz) - _ArtCry.w) * (6.2832 / max(_ArtCryTune.y, 1));
    world.y += most * sin(turn);
    world.xz += normalize(world.zx * float2(1, -1) + 1e-4) * (most * 0.7 * sin(turn * 0.6 + world.y * 0.02));
    return world;
}

// Color comes to the land outward from where the person stands, once, as they arrive. Before it a thing is only the
// night's dark. xyz: from where, w: one over how far it has come, and 0 when it is everywhere.
float4 _ArtWake;

float3 ArtWoken(float3 c, float3 world, float id)
{
    float come = smoothstep(1.0, 0.7, length(world - _ArtWake.xyz) * _ArtWake.w + (id - 0.5) * 0.14);
    return lerp(float3(0.004, 0.009, 0.035) + dot(c, float3(0.3, 0.5, 0.2)) * float3(0.07, 0.14, 0.44), c, come);
}

// Four pigments in a row. A stroke is mostly one of them, with a short wet blend between neighbors.
float3 ArtRamp4(float3 c0, float3 c1, float3 c2, float3 c3, float t)
{
    t = saturate(t) * 3;
    float i = min(floor(t), 2), f = smoothstep(0.22, 0.78, t - i);
    float3 lo = i < 0.5 ? c0 : (i < 1.5 ? c1 : c2);
    float3 hi = i < 0.5 ? c1 : (i < 1.5 ? c2 : c3);
    return lerp(lo, hi, f);
}

float ArtHash(float n) { return frac(sin(n * 12.9898) * 43758.5453); }

float3 ArtLamps(float3 world, float3 n, out float warmth)
{
    float3 sum = 0;
#ifdef ART_LIGHT
    for (int i = 0; i < 4; i++)
#else
    for (int i = 0; i < 8; i++)
#endif
    {
        float3 to = _ArtLampPos[i].xyz - world;
        float far = length(to);
        float reach = max(_ArtLampPos[i].w, 0.01);
        float fall = saturate(1 - far / reach);
        fall = fall * fall / (1 + far * far * 0.08);
        sum += _ArtLampColor[i].rgb * (fall * saturate(dot(n, to / max(far, 1e-3)) * 0.6 + 0.4));
    }
    warmth = dot(sum, float3(0.4, 0.45, 0.15));
    return sum;
}

// What ArtShade.cs drew on arrival: two sheets along the moon's light, one straight down.
TEXTURE2D_ARRAY(_ArtShade); SAMPLER(sampler_ArtShade);
float4x4 _ArtShadeOf[3];
float4 _ArtShadeTune;    // xy: a texel of each moon sheet in meters, zw: how deep each looks
float4 _ArtShadeOver;    // x: the height the last sheet looks down from, y: how deep, z: 1 when there are sheets
float4 _ArtBlob[3];      // things that move and darken the ground under them: xyz, w: how big

float ArtMoonTap(float2 at, float sheet, float far)
{
    float2 uv = at * 0.5 + 0.5;
    float4 four = GATHER_TEXTURE2D_ARRAY(_ArtShade, sampler_ArtShade, uv, sheet);
    float2 f = frac(uv * _ArtShadeOver.w - 0.5);
    float4 open = step(far, four);
    return lerp(lerp(open.w, open.z, f.x), lerp(open.x, open.y, f.x), f.y);
}

// How much of the moon a spot sees. `rag` moves the whole of a brushstroke a little, so that the edge of a
// shadow is made of strokes, as a painter would leave it.
float ArtMoonSeen(float3 world, float3 n, float3 rag)
{
    if (_ArtShadeOver.z < 0.5) return 1;
    float3 at = world + rag;
    float3 a = mul(_ArtShadeOf[0], float4(at + n * (_ArtShadeTune.x * 1.6), 1)).xyz;
    float sheet = 0, texel = _ArtShadeTune.x, deep = _ArtShadeTune.z;
    if (max(abs(a.x), abs(a.y)) > 0.97)
    {
        a = mul(_ArtShadeOf[1], float4(at + n * (_ArtShadeTune.y * 1.6), 1)).xyz;
        sheet = 1; texel = _ArtShadeTune.y; deep = _ArtShadeTune.w;
        if (max(abs(a.x), abs(a.y)) > 0.99) return 1;
    }
    float far = a.z - texel * 1.2 / deep;
#ifdef ART_LIGHT
    return ArtMoonTap(a.xy, sheet, far);
#endif
    float2 r = float2(2.2, 0.8) / _ArtShadeOver.w * 2;
    return (ArtMoonTap(a.xy + float2(r.x, r.y), sheet, far) + ArtMoonTap(a.xy + float2(-r.y, r.x), sheet, far)
        + ArtMoonTap(a.xy - float2(r.x, r.y), sheet, far) + ArtMoonTap(a.xy + float2(r.y, -r.x), sheet, far)) * 0.25;
}

// How open a spot is to the sky: less at the foot of a wall, under eaves, between stalks and in a corner.
float ArtOpen(float3 world, float3 n, float turn)
{
    if (_ArtShadeOver.z < 0.5) return 1;
    float shut = 0;
    // A phone asks in three places, the headset in six and at two distances.
#ifdef ART_LIGHT
    const int Asks = 3;
#else
    const int Asks = 6;
#endif
    [unroll] for (int i = 0; i < Asks; i++)
    {
        float a = (i + turn) * (6.2832 / Asks), r = Asks == 3 ? 0.9 : (i & 1) ? 0.42 : 1.5;
        float3 q = world + n * (r * 0.55) + float3(cos(a), 0, sin(a)) * r;
        float2 at = mul(_ArtShadeOf[2], float4(q, 1)).xy;
        if (max(abs(at.x), abs(at.y)) > 0.99) continue;
        float high = _ArtShadeOver.x - SAMPLE_TEXTURE2D_ARRAY_LOD(_ArtShade, sampler_ArtShade, at * 0.5 + 0.5, 2, 0).r * _ArtShadeOver.y;
        float over = high - q.y;
        shut += saturate(over / r) * lerp(1, 0.35, saturate(over / (r * 6)));
    }
    float open = 1 - shut / Asks;
    [unroll] for (int b = 0; b < 3; b++)
    {
        float3 to = _ArtBlob[b].xyz - world;
        float far2 = max(dot(to, to), 1e-4), big = _ArtBlob[b].w;
        open *= 1 - 0.85 * saturate(big * big / far2) * saturate(dot(n, to / sqrt(far2)) * 0.8 + 0.2);
    }
    return open;
}

// The breeze of ArtBreeze.cs: waves that cross the land one after another. x: seconds since each was at the middle of the world,
// y: how strong, z: a number of its own, w: 1 while there is a breeze at all.
float4 _ArtBreeze[4];

float ArtBreeze(float2 at)
{
    float2 way = normalize(_ArtWind.xy + 1e-5);
    float side = at.y * way.x - at.x * way.y, along = dot(at, way) / 6.5, most = 0;
    [unroll] for (int i = 0; i < 4; i++)
    {
        float4 w = _ArtBreeze[i];
        float d = w.x - along + 0.55 * sin(side * 0.11 + w.z) + 0.25 * sin(side * 0.31 + w.z * 2);
        d /= d < 0 ? 1.1 : 2.6;
        most = max(most, w.y * exp(-d * d));
    }
    return most;
}

float3 ArtWithMist(float3 c, float3 world, float3 eye)
{
    float far = distance(world, eye);
    return lerp(c, _ArtMist.rgb, saturate(1 - exp(-far * _ArtMist.a)));
}

#endif
