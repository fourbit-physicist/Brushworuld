Shader "Lucid/Art/RhoneWater"
{
    // The Rhône by gaslight: short level strokes of blue, and under each lamp of the town a ladder of gold that comes over
    // the water toward whoever looks. A reflection belongs to the eye that sees it, so each ladder turns with the person,
    // while the strokes it is made of stay where they are on the river and only change color.
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "Queue"="Geometry" "RenderType"="Opaque" }
        Pass
        {
            Tags { "LightMode"="UniversalForward" }
            Cull Off
            HLSLPROGRAM
            #pragma target 4.5
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma multi_compile_instancing
            #pragma multi_compile _ ART_LIGHT
            #include "ArtPaint.hlsl"

            #define RHONE_LAMPS 24
            #define RHONE_RINGS 8
            #define RHONE_STARS 32
            #if defined(ART_LIGHT)
                #define RHONE_SHOWN 14
            #else
                #define RHONE_SHOWN 32
            #endif
            float4 _RhoneLamp[RHONE_LAMPS];   // a lamp, and how near to the person its ladder comes, in meters. 0: no lamp
            float4 _RhoneRing[RHONE_RINGS];   // x, z, when it began, how strong
            float4 _RhoneBlue[5];             // from the deepest to the palest
            float4 _RhoneGold[4];             // green bronze to yellow
            float4 _RhoneEye;                 // between the eyes of the person: both eyes agree on which stroke is gold
            float4 _RhoneTune;                // the water's height, the way the canvas looks (x, z), and how much of the stars it shows
            float4 _RhoneStar[RHONE_STARS];   // the way from the person down to a star in the water, and how large it is
            float4 _RhoneFrom;                // where the place stands (x, z)

            // The strokes lie across the river as it is painted, whichever way the place is turned.
            float2 Along(float2 v) { return float2(v.x * _RhoneTune.z - v.y * _RhoneTune.y, dot(v, _RhoneTune.yz)); }

            struct A { float4 v : POSITION; UNITY_VERTEX_INPUT_INSTANCE_ID };
            struct V { float4 pos : SV_POSITION; float3 w : TEXCOORD0; UNITY_VERTEX_OUTPUT_STEREO };

            V Vert(A v)
            {
                V o; UNITY_SETUP_INSTANCE_ID(v); ZERO_INITIALIZE(V, o); UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);
                o.w = TransformObjectToWorld(v.v.xyz);
                float near = smoothstep(60, 10, distance(o.w.xz, _RhoneEye.xz));
                float2 own = Along(o.w.xz - _RhoneFrom.xy);
                o.w.y += near * (0.022 * sin(own.x * 0.8 + _ArtTime * 0.9) + 0.018 * sin(own.y * 1.1 - _ArtTime * 1.2));
                o.pos = TransformWorldToHClip(o.w);
                return o;
            }

            // A stroke seen aslant must be longer that way to look the same size: along x and along z each finds its own.
            ArtDab Dabs(float2 uv, float2 dx, float2 dy, float2 fine)
            {
                float2 k = floor(fine), f = fine - k;
                ArtDab d[2];
                [unroll] for (int i = 0; i < 2; i++)
                {
                    float2 a = exp2(float2(k.x + i, k.y)), b = float2(a.x, a.y * 2);
                    ArtDab P = ArtDabAt(uv * a + frac(float2(k.x + i, k.y) * float2(0.37, 0.61)), dx * a, dy * a);
                    ArtDab Q = ArtDabAt(uv * b + frac(float2(k.x + i, k.y + 1) * float2(0.37, 0.61)), dx * b, dy * b);
                    float w = smoothstep(0.42, 0.58, f.y + (Q.thick - P.thick) * 0.45);
                    d[i].thick = lerp(P.thick, Q.thick, w);
                    d[i].slope = lerp(P.slope, Q.slope, w);
                    d[i].id = w > 0.5 ? Q.id : P.id;
                }
                float w2 = smoothstep(0.42, 0.58, f.x + (d[1].thick - d[0].thick) * 0.45);
                ArtDab o;
                o.thick = lerp(d[0].thick, d[1].thick, w2);
                o.slope = lerp(d[0].slope, d[1].slope, w2);
                o.id = w2 > 0.5 ? d[1].id : d[0].id;
                return o;
            }

            half4 Frag(V i) : SV_Target
            {
                UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(i);
                float2 off = i.w.xz - _RhoneEye.xz;
                float along = max(length(off), 0.05), high = max(_RhoneEye.y - _RhoneTune.x, 0.4);
                float far = sqrt(along * along + high * high);
                float2 way = off / along;
                float slant = far / high;
                float2 own = Along(i.w.xz - _RhoneFrom.xy), to_ = Along(way);
                float2 size = far * (1 + (slant - 1) * to_ * to_);
                float2 fine = clamp(-log2(size / 2.5), -13, 2);

                float2 sheet = float2(1.7, 0.62);
                float2 at = own + float2(_ArtTime * 0.10, 0.05 * sin(own.x * 0.9 + _ArtTime * 0.7) + 0.03 * sin(own.x * 2.3 - _ArtTime));
                float2 uv = at / sheet;
                ArtDab dab = Dabs(uv, ddx(uv), ddy(uv), fine);
                float one = dab.id - 0.5, two = frac(dab.id * 7.31) - 0.5, three = frac(dab.id * 23.7) - 0.5;

                // The sky it lies under: palest where he left the sky pale.
                float turn = atan2(to_.x, to_.y), rise = atan2(high, along);
                float light = 0.27 + 0.24 * exp(-pow((turn - 0.10) / 0.34, 2) - pow((rise - 0.22) / 0.16, 2)) + one * 0.62;

                // Rings from a stone, a frog, a fish or a hand.
                float ring = 0;
                [unroll] for (int k = 0; k < RHONE_RINGS; k++)
                {
                    float age = _ArtTime - _RhoneRing[k].z;
                    if (_RhoneRing[k].w <= 0 || age < 0 || age > 7) continue;
                    float r = distance(i.w.xz, _RhoneRing[k].xy), front = 0.10 + age * 0.75, wide = 0.035 + 0.035 * age;
                    float a = (r - front) / wide, b = (r - front * 0.62) / wide, c = (r - front * 0.3) / wide;
                    ring += _RhoneRing[k].w * exp(-age * 0.65) * (exp(-a * a) + 0.7 * exp(-b * b) + 0.5 * exp(-c * c));
                }
                light += ring * 0.75 * (0.6 + 0.8 * dab.thick);

                float t = saturate(light) * 4;
                int n = (int)min(floor(t), 3);
                float3 color = lerp(_RhoneBlue[n].rgb, _RhoneBlue[n + 1].rgb, smoothstep(0.2, 0.8, t - n));
                // Here and there a stroke of green or violet lies among the blue ones.
                color = lerp(color, color * float3(0.85, 1.35, 0.72), step(0.36, two));
                color = lerp(color, color * float3(1.4, 0.86, 1.2), step(two, -0.40));

                float gold = 0, lit = 0;
                [loop] for (int q = 0; q < RHONE_LAMPS; q++)
                {
                    float4 lamp = _RhoneLamp[q];
                    if (lamp.w <= 0) continue;
                    float2 to = lamp.xz - _RhoneEye.xz;
                    float whole = length(to);
                    to /= max(whole, 0.1);
                    float ran = dot(off, to);
                    if (ran <= 0.5 || ran >= whole) continue;
                    float aside = (off.x * to.y - off.y * to.x) / ran;
                    float down = saturate(1 - ran / whole);
                    // Narrow under the lamp and wider toward the person, and no stroke quite where the next one is.
                    float half_ = lerp(0.0060, 0.0235, down * sqrt(down));
                    float sway = one * half_ * 1.5 + 0.0035 * sin(_ArtTime * 1.3 + ran * 0.6 + q * 2) * down;
                    float in_ = 1 - smoothstep(half_ * 0.72, half_, abs(aside + sway));
                    in_ *= smoothstep(lamp.w * 0.85, lamp.w * 1.5, ran + two * lamp.w * 0.5);
                    // Broken by the water's own movement.
                    in_ *= step(three, 0.06 + 0.10 * sin(_ArtTime * (1.1 + one) + q + three * 20));
                    if (in_ <= gold) continue;
                    gold = in_;
                    lit = 0.92 - 0.62 * down + two * 0.5;
                }
                float3 flame = ArtRamp4(_RhoneGold[0].rgb, _RhoneGold[1].rgb, _RhoneGold[2].rgb, _RhoneGold[3].rgb, lit);
                flame = lerp(flame, float3(0.86, 0.42, 0.07) * (0.6 + 0.5 * saturate(lit)), step(0.33, three + 0.1 * one) * 0.8);
                color = lerp(color, flame, gold * smoothstep(0.05, 0.2, dab.thick));

                // Out on the river the stars lie in it: a few long strokes for each, drawn out toward the person by the ripples.
                float halo = 0, heart = 0;
                [branch] if (_RhoneTune.w > 0.001)
                {
                    float3 look = float3(off.x, -high, off.y) / far;
                    [loop] for (int e = 0; e < RHONE_SHOWN; e++)
                    {
                        float4 star = _RhoneStar[e];
                        if (star.w <= 0 || dot(look, star.xyz) < 0.985) continue;
                        float3 side = normalize(float3(star.z, 0, -star.x) + float3(1e-4, 0, 0));
                        float wide = star.w * 1.5;
                        float a = dot(look, side) / wide + one * 0.8 + 0.30 * sin(_ArtTime * 0.9 + e * 1.7 + own.y * 2.1);
                        float b = dot(look, cross(star.xyz, side)) / (wide * 2.6) + two * 0.5;
                        float r = length(float2(a, b));
                        halo = max(halo, smoothstep(1.1, 0.45, r) * step(three, 0.30));
                        heart = max(heart, smoothstep(0.50, 0.25, r));
                    }
                    halo *= _RhoneTune.w; heart *= _RhoneTune.w;
                    color = lerp(color, float3(0.10, 0.30, 0.25) * (1 + 0.5 * two), halo * 0.8 * smoothstep(0.05, 0.2, dab.thick));
                    color = lerp(color, float3(0.80, 0.86, 0.56) * (0.9 + 0.3 * one), heart * smoothstep(0.05, 0.2, dab.thick));
                }

                color *= 0.84 + 0.24 * dab.thick - 0.12 * dab.slope.y;
                color = lerp(_RhoneBlue[0].rgb * 0.7, color, smoothstep(0.03, 0.15, dab.thick));
                float3 misted = ArtWithMist(color, i.w, GetCameraPositionWS());
                return half4(ArtWoken(lerp(misted, color, max(gold, heart) * 0.7), i.w, dab.id), 1);
            }
            ENDHLSL
        }
    }
}
