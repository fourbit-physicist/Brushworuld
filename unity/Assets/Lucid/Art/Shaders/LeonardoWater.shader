Shader "Lucid/Art/LeonardoWater"
{
    // Water as he watched it: falling in long threads, and going round in curls like hair where it has fallen. The same shader
    // is the pool and the falling water: the shape says which (tone.w 0 lies, 1 falls).
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "Queue"="AlphaTest" "RenderType"="TransparentCutout" }
        Pass
        {
            Name "Water"
            Tags { "LightMode"="UniversalForward" }
            Cull Off
            HLSLPROGRAM
            #pragma target 4.5
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma multi_compile_instancing
            #pragma multi_compile _ ART_LIGHT
            #include "ArtPaint.hlsl"
            #include "LeonardoInk.hlsl"
            #include "LeonardoLand.hlsl"
            #define LEO_RINGS 8

            float4 _LeoAir[4];
            float4 _LeoRing[LEO_RINGS];       // x, z, when it began, how strong
            float4 _LeoFoot;                  // where the water comes down, and how far its foam goes
            float4 _LeoPart[2];               // what stands in the falling water: x, y (up), half width, how much. A hand, or someone who walks through

            struct A { float4 v : POSITION; float3 n : NORMAL; float2 uv : TEXCOORD0; float4 tone : TEXCOORD1; UNITY_VERTEX_INPUT_INSTANCE_ID };
            struct V { float4 pos : SV_POSITION; float3 w : TEXCOORD0; float3 n : TEXCOORD1; float2 uv : TEXCOORD2; float4 tone : TEXCOORD3; UNITY_VERTEX_OUTPUT_STEREO };

            V Vert(A v)
            {
                V o; UNITY_SETUP_INSTANCE_ID(v); ZERO_INITIALIZE(V, o); UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);
                o.w = TransformObjectToWorld(v.v.xyz);
                o.n = TransformObjectToWorldNormal(v.n);
                if (v.tone.w > 0.5) o.w += o.n * (0.05 * sin(o.w.y * 2.1 + _ArtTime * 7 + o.w.x * 3) * saturate(v.uv.y * 0.12));
                o.uv = v.uv; o.tone = v.tone;
                o.pos = TransformWorldToHClip(o.w);
                return o;
            }

            float Cell(float2 p) { return frac(sin(dot(p, float2(127.1, 311.7))) * 43758.5453); }
            float Soft(float2 p)
            {
                float2 i = floor(p), f = frac(p); f = f * f * (3 - 2 * f);
                return lerp(lerp(Cell(i), Cell(i + float2(1, 0)), f.x), lerp(Cell(i + float2(0, 1)), Cell(i + 1), f.x), f.y);
            }

            // A field that curls: whole circles of flow, each turning its own way, carried off from where the water falls.
            float Curl(float2 p, out float2 slope)
            {
                float h = 0; slope = 0;
                [unroll] for (int k = 0; k < 3; k++)
                {
                    float size = k == 0 ? 2.6 : (k == 1 ? 1.35 : 0.7);
                    float2 q = p / size + float2(k * 3.7, k * 1.9) - float2(0, _ArtTime * 0.10 / size);
                    float2 c = floor(q), at = frac(q) - 0.5;
                    float spin = Cell(c + k) > 0.5 ? 1 : -1, r = length(at);
                    float a = atan2(at.y, at.x), in_ = smoothstep(0.5, 0.12, r);
                    float w = sin(r * 22 - spin * a * 2 - _ArtTime * 1.6) * in_;
                    h += w * size * 0.4;
                    slope += float2(cos(a), sin(a)) * cos(r * 22 - spin * a * 2 - _ArtTime * 1.6) * in_;
                }
                return h;
            }

            half4 Frag(V i, bool front : SV_IsFrontFace) : SV_Target
            {
                UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(i);
                float3 eye = GetCameraPositionWS(), look = eye - i.w;
                float far = max(length(look), 0.05);
                look /= far;
                float3 c; float light, ink; float3 n = float3(0, 1, 0);
                if (i.tone.w < 0.5)
                {
                    // The bank is where it is deep enough to be water, not where two coarse shapes happen to meet.
                    clip(i.tone.x - 0.035 - 0.05 * Soft(i.w.xz * 2.3) - 0.012 * sin(_ArtTime * 0.9 + i.w.x));
                    float2 slope;
                    float curl = Curl(i.w.xz, slope);
                    float from = distance(i.w.xz, _LeoFoot.xz);
                    float near = smoothstep(_LeoFoot.w * 2.6, _LeoFoot.w * 0.4, from);
                    float ring = 0;
                    [unroll] for (int k = 0; k < LEO_RINGS; k++)
                    {
                        float age = _ArtTime - _LeoRing[k].z;
                        if (_LeoRing[k].w <= 0 || age < 0 || age > 7) continue;
                        float r = distance(i.w.xz, _LeoRing[k].xy), front_ = 0.10 + age * 0.75, wide = 0.04 + 0.035 * age;
                        float a = (r - front_) / wide, b = (r - front_ * 0.62) / wide, d = (r - front_ * 0.3) / wide;
                        ring += _LeoRing[k].w * exp(-age * 0.6) * (exp(-a * a) + 0.7 * exp(-b * b) + 0.5 * exp(-d * d));
                    }
                    float out_ = sin(from * 5.5 - _ArtTime * 5) * near;
                    n = normalize(float3(slope.x * 0.07 * (0.3 + near), 1, slope.y * 0.07 * (0.3 + near)) + float3(0.10 * out_, 0, 0.05 * out_));
                    float glance = pow(1 - saturate(dot(n, look)), 4);
                    float3 back = reflect(-look, n);
                    float3 sky = lerp(_LeoAir[0].rgb, _LeoAir[2].rgb, smoothstep(0.02, 0.8, saturate(back.y)));
                    // The wooded hill stands in it upside down on the right.
                    float hill = smoothstep(0.62, 0.30, back.y) * smoothstep(-0.5, 0.4, back.x + back.z * 0.4);
                    sky = lerp(sky, float3(0.055, 0.085, 0.045), hill * 0.75);
                    float deep = saturate(i.tone.x);
                    float3 bed = lerp(float3(0.17, 0.14, 0.055), float3(0.022, 0.075, 0.075), smoothstep(0.0, 0.55, deep));
                    c = lerp(bed, sky, 0.12 + 0.80 * glance);
                    float foam = smoothstep(0.80, 1.05, Soft(i.w.xz * 3.1 + float2(0, -_ArtTime * 0.7)) * 0.55 + Soft(i.w.xz * 9 + _ArtTime * 0.9) * 0.35 + near * 0.55);
                    foam = max(foam, smoothstep(0.75, 1.1, near + 0.25 * Soft(i.w.xz * 6 - _ArtTime)));
                    c = lerp(c, float3(0.80, 0.84, 0.80), saturate(foam * 0.85 + ring * 0.35));
                    // The curls catch the light as strands of hair do.
                    float strand = smoothstep(0.55, 1.0, sin(curl * 9 + 2.2 * Soft(i.w.xz * 0.7)));
                    c *= 1 + (0.34 * strand - 0.12) * saturate(1.2 - far * 0.02);
                    float3 half_ = normalize(look + _ArtMoonDir.xyz);
                    c += _ArtMoonColor.rgb * pow(saturate(dot(n, half_)), 240) * 1.6 * ArtMoonSeen(i.w, float3(0, 1, 0), 0);
                    light = 0.55;
                    // Drawn, it is the curls themselves, and level lines where it is quiet.
                    float px = max(fwidth(curl * 3), 0.02), line_ = abs(frac(curl * 3 + ring * 0.8) - 0.5) * 2;
                    ink = smoothstep(0.30 + px, 0.12, line_) * (0.35 + 0.65 * near) * saturate(1.4 - px * 2.2);
                    float level = i.w.z * 4 + 0.6 * sin(i.w.x * 0.9);
                    float lp = max(fwidth(level), 0.02);
                    ink = max(ink, smoothstep(0.24 + lp, 0.10, abs(frac(level) - 0.5) * 2) * step(0.45, Soft(float2(i.w.x * 0.5, floor(level) * 7))) * saturate(1.3 - lp * 2) * 0.8);
                    ink = max(ink, saturate(ring * 1.4 - 0.4));
                }
                else
                {
                    float down = i.uv.y;
                    // It falls faster the farther it has fallen, and pulls apart into threads.
                    float run = sqrt(max(down, 0) * 2 / 9.8 + 0.02) * 9.8 * 0.55 - _ArtTime * 5.2;
                    float threads = Soft(float2(i.uv.x * 7, run * 0.42)) * 0.50 + Soft(float2(i.uv.x * 19, run * 0.62)) * 0.32 + Soft(float2(i.uv.x * 47, run * 0.9)) * 0.24;
                    float side = smoothstep(0, 0.10, i.tone.z) * smoothstep(1, 0.90, i.tone.z);
                    float body = threads + 0.34 * side - 0.018 * down + i.tone.x;
                    [unroll] for (int k = 0; k < 2; k++)
                    {
                        // What stands in it parts it, and below that it stays parted.
                        float in_ = smoothstep(1.25, 0.75, abs(i.w.x - _LeoPart[k].x) / max(_LeoPart[k].z, 0.01)) * smoothstep(0.12, -0.05, i.w.y - _LeoPart[k].y);
                        body -= in_ * _LeoPart[k].w;
                    }
                    // Someone who stands close sees through it more.
                    clip(body - lerp(0.52, 0.42, smoothstep(1.5, 8, far)));
                    n = normalize(i.n);
                    float sun = ArtMoonSeen(i.w, n, 0) * (0.35 + 0.65 * abs(dot(n, _ArtMoonDir.xyz)));
                    light = saturate(0.42 + 0.5 * threads + 0.25 * sun);
                    c = lerp(float3(0.20, 0.30, 0.31), float3(0.78, 0.83, 0.80), smoothstep(0.42, 0.95, threads + 0.16 * sun)) * (0.62 + 0.55 * sun);
                    // From behind, the light of the valley comes through.
                    if (dot(n, look) * (front ? 1 : -1) < 0) c *= 1.0;
                    float x = i.uv.x * 9 + 0.35 * sin(down * 0.9 + i.uv.x * 5), px = max(fwidth(x), 0.02);
                    float broken = Soft(float2(floor(x) * 3.1, run * 0.35));
                    ink = smoothstep(0.34 + px, 0.14, abs(frac(x) - 0.5) * 2) * smoothstep(0.38, 0.5, broken) * saturate(1.6 - px * 1.6);
                }
                c = ArtWithMist(c, i.w, eye);
                float colored = LeoColored(i.w);
                if (colored < 0.999)
                {
                    float3 drawn = lerp(LeoSheet(LeoGlance(i.w)), lerp(_LeoLine[0].rgb, _LeoLine[1].rgb, 0.6), ink * 0.85);
                    c = lerp(drawn, c, colored);
                }
                return half4(ArtWoken(LeoPainted(LeoAged(LeoGlazed(c, -look, smoothstep(110, 420, far) * 0.6, 1)), i.w, eye), i.w, 0.5), 1);
            }
            ENDHLSL
        }
    }
}
