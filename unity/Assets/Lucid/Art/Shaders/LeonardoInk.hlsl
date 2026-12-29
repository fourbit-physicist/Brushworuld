#ifndef LUCID_LEONARDO_INK_INCLUDED
#define LUCID_LEONARDO_INK_INCLUDED
// A world still in pen and ink. Shade is lines, as he made it: closer together and heavier where it is darker, slanting from
// the upper left to the lower right as a left hand draws them. The lines lie in the world, not on the glass, and are as wide
// on the eye far away as near by. Color runs out over it from one spot, and can run back.
float4 _LeoInk;          // xyz: where the color comes from, w: how far it has come, in meters
float4 _LeoInkTune;      // x: 1 when there is ink at all, y: how wide the wet edge is, in meters
float4 _LeoEye;          // between the eyes of the person, so that both eyes see the same lines
float4 _LeoPaper, _LeoLine[2];   // the sheet, and its two inks: the first, reddish and thin, and the second, dark

// What five hundred years of varnish have done to a panel: all of it lower, browner and greener. rgb: the varnish, w: how much of it.
float4 _LeoAge;
float LeoClump(float2 p)
{
    float2 i = floor(p), f = frac(p);
    f = f * f * (3 - 2 * f);
    #define LEO_AT(o) frac(sin(dot(i + o, float2(127.1, 311.7))) * 43758.5453)
    return lerp(lerp(LEO_AT(float2(0, 0)), LEO_AT(float2(1, 0)), f.x), lerp(LEO_AT(float2(0, 1)), LEO_AT(float2(1, 1)), f.x), f.y);
}
// Glazes over what is far away: streaks up and down in the mountains, softer and level in the sky. `way`: from the eye, `far`: 0 to 1.
float3 LeoGlazed(float3 c, float3 way, float far, float sky)
{
    if (_LeoAge.w <= 0 || far <= 0) return c;
    // Counted from before one to both sides, so that nowhere a stripe ends against another number.
    float2 at = float2(abs(atan2(way.x, way.z)) + 0.9, way.y) * 57;
    float2 lean = float2(at.x + 0.07 * at.y, at.y);
    float streak = LeoClump(lean * float2(3.1, 0.55)) * 0.5 + LeoClump(lean * float2(9.3, 1.3) + 7) * 0.3 + LeoClump(lean * float2(23, 3.1) + 3) * 0.2;
    float drift = LeoClump(at * float2(0.10, 0.34) + 11) * 0.55 + LeoClump(at * float2(0.31, 1.1) + 5) * 0.3 + LeoClump(at * float2(1.7, 3.7)) * 0.15;
    float t = lerp(streak, drift, sky) - 0.5;
    return c * (1 + far * lerp(0.85, 0.50, sky) * t) * lerp(float3(1, 1, 1), t > 0 ? float3(1.05, 1.02, 0.93) : float3(0.93, 1.0, 1.05), far * saturate(abs(t) * 4));
}
float3 LeoAged(float3 c)
{
    float dim = dot(c, float3(0.30, 0.55, 0.15));
    return lerp(c, lerp(c, dim.xxx, 0.22) * _LeoAge.rgb * (0.72 + 0.42 * smoothstep(0, 0.55, dim)), _LeoAge.w);
}

// 0 in ink, 1 in color. The edge is ragged, as a wash is on paper.
float LeoColored(float3 world)
{
    if (_LeoInkTune.x < 0.5) return 1;
    float far = distance(world, _LeoInk.xyz);
    float rag = sin(world.x * 0.31 + sin(world.z * 0.23)) + sin(world.z * 0.37 + world.y * 0.29 + sin(world.x * 0.17)) + 0.5 * sin(world.x * 1.7 + world.y * 2.1) * sin(world.z * 1.9);
    return smoothstep(0, max(_LeoInkTune.y, 0.01), _LeoInk.w - far - rag * _LeoInkTune.y * 0.22);
}

float LeoRag(float n) { return frac(sin(n * 91.345) * 47453.5453); }

// Lines where `f` passes a whole number of steps. `rate`: how much f changes for each radian on the eye. `along` runs with the
// line, in radians on the eye, and is where one stroke ends and the next begins. Returns how much ink there is.
float LeoLines(float f, float rate, float along, float dark, float apart)
{
    float fine = log2(1 / max(apart * rate, 1e-6)), o = floor(fine), in_ = fine - o;
    float x = f * exp2(o + 1);                  // twice as many as are wanted: every other one is still coming in
    float wave = 0.16 * sin(along * 21 + f * 0.7) + 0.09 * sin(along * 53 + f * 2.1);
    x += wave;
    float id = floor(x + 0.5), off = abs(x - id);
    float half_ = abs(frac(id * 0.5)) > 0.25 ? 1 : 0;
    float there = lerp(1, smoothstep(0.15, 0.95, in_), half_);
    // Every line lets go of the paper now and then, more often where there is little to shade.
    float at = along * 7 + LeoRag(id) * 17, piece = floor(at), rest = frac(at);
    float some = LeoRag(id * 3.7 + piece * 1.3);
    float press = smoothstep(0, 0.10, rest) * smoothstep(1, 0.72, rest);
    there *= lerp(1, press, 0.75) * smoothstep(some * 0.95 - 0.12, some * 0.95 + 0.10, dark * 1.25);
    float width = lerp(0.09, 0.31, dark) * lerp(1.0, 1.4, in_) * there;
    float soft = max(fwidth(x), 0.02);
    // Lines finer than the glass can show go over into a tint of the same strength.
    float line_ = smoothstep(width + soft * 0.7, width - soft * 0.7, off) * saturate(there * 3);
    return lerp(line_, saturate(width * 2), smoothstep(0.55, 1.1, soft));
}

// The paper itself: warm, a little stained, with the fine lines of the mold it was made in.
float3 LeoSheet(float2 at)
{
    float stain = sin(at.x * 1.3 + sin(at.y * 0.9)) * sin(at.y * 1.7 + sin(at.x * 1.1)) + 0.5 * sin(at.x * 4.1 + at.y * 2.3) * sin(at.y * 5.3);
    float laid = sin(at.y * 420) * 0.5 + 0.5, wires = smoothstep(0.97, 1.0, sin(at.x * 26) * 0.5 + 0.5);
    float2 px = fwidth(at * float2(26, 420));
    return _LeoPaper.rgb * (1 + 0.035 * stain - 0.016 * laid * saturate(1.0 - px.y * 0.6) - 0.018 * wires * saturate(1.0 - px.x * 0.6));
}

float2 LeoGlance(float3 world)
{
    float3 d = normalize(world - _LeoEye.xyz);
    return float2(atan2(d.x, d.z), asin(clamp(d.y, -1, 1)));
}

// `light` 0 to 1 is how light the thing is, `n` its smooth face, `mist` how much air lies before it, `own` 0 or 1 a thing drawn
// in the darker ink.
float3 LeoDrawn(float3 world, float3 n, float light, float mist, float own)
{
    float3 look = _LeoEye.xyz - world;
    float far = max(length(look), 0.05);
    look /= far;
    float dark = saturate((0.80 - light) * 1.45);
    dark *= 1 - 0.55 * mist;
    float2 glance = LeoGlance(world);
    float3 sheet = LeoSheet(glance);

    // Which way the lines run over this face: aslant over what is steep, level over what is flat.
    float3 d1 = normalize(float3(0.52, 0.78, 0.34)), d2 = normalize(float3(-0.16, 1.0, 0.10));
    float ink = 0;
    [unroll] for (int k = 0; k < 2; k++)
    {
        float3 d = k == 0 ? d1 : d2;
        float3 g = d - n * dot(d, n);
        float steep = max(length(g), 0.02);
        float3 way = g / steep, run = cross(n, way);
        // How far one goes on the eye for a meter over the face.
        float shown = length(way - look * dot(way, look)), ran = length(run - look * dot(run, look));
        float rate = far * steep / max(shown, 0.12);
        float much = k == 0 ? dark : saturate((dark - 0.42) * 1.5);
        // Where a face lies almost level the first set would open up into nothing: there it rests on the ground's own depth.
        ink = max(ink, LeoLines(dot(world, d), rate, dot(world, run) * max(ran, 0.12) / far, much, k == 0 ? 0.0105 : 0.0085) * smoothstep(0.03, 0.12, much));
    }
    // An edge that turns away is drawn round with the pen.
    float turn = saturate(dot(n, look));
    float edge = smoothstep(0.30, 0.10, turn) * (1 - 0.6 * mist);
    ink = saturate(max(ink, edge * 0.85));
    float3 pen = lerp(_LeoLine[0].rgb, _LeoLine[1].rgb, saturate(own * 0.6 + dark * 0.7 - 0.7 * mist));
    // A thin wash holds the darkest parts together.
    float3 c = sheet * lerp(1, 0.74, dark * dark);
    return lerp(c, pen, ink * lerp(0.92, 0.42, mist));
}
#endif
