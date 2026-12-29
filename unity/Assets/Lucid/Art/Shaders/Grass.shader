Shader "Lucid/Art/Grass"
{
    // Long strap leaves that lie over one another. A patch brings only where each blade stands and a few numbers of its own;
    // how high the ground is there, how long the blade grows and which way it lies come from the map ArtGrass.cs made.
    Properties
    {
        // Named here and left out of the shared block on purpose: grass and wheat each keep numbers of their own, and the
        // fast path for materials that look alike would draw both with the last one's.
        [HideInInspector] _GrassOver("Over", Vector) = (0, 0, 1, 0)
        [HideInInspector] _GrassTune("Tune", Vector) = (1, 1, 0, 1)
        [HideInInspector] _GrassMeet("Meet", Vector) = (0, 0, 0, 0)
    }
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "Queue"="Geometry" "RenderType"="Opaque" }
        Pass
        {
            Name "Grass"
            Tags { "LightMode"="UniversalForward" }
            Cull Off
            HLSLPROGRAM
            #pragma target 4.5
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma multi_compile_instancing
            #pragma multi_compile _ ART_LIGHT
            #include "ArtPaint.hlsl"

            TEXTURE2D(_GrassMap); SAMPLER(sampler_GrassMap);
            float4 _GrassOver;                // where the map begins, and one over the meters between two of its spots
            float4x4 _GrassTo, _GrassFrom;    // from the world to the place, and back
            float4 _GrassPaint[5];            // between the tufts, in shade, in light, yellow, and the shine
            float4 _GrassHand[2];             // xyz, w: how far around a hand the blades give way
            float4 _GrassTune;                // how many spots across and down, how far the grass is drawn, how much of it

            float4 _GrassMeet;                // the ground's color where the grass ends, and whether the far blades go over into it

            // uv: which side of the blade, and how far along it. own: its place in the order they go in, and three numbers of its own
            struct A { float4 v : POSITION; float2 uv : TEXCOORD0; float4 own : TEXCOORD1; UNITY_VERTEX_INPUT_INSTANCE_ID };
            struct V { float4 pos : SV_POSITION; float3 w : TEXCOORD0; float3 n : TEXCOORD1; float3 along : TEXCOORD2; float4 uv : TEXCOORD3; float4 lamp : TEXCOORD4; float2 own : TEXCOORD5; float ear : TEXCOORD6; UNITY_VERTEX_OUTPUT_STEREO };

            float4 Spot(float2 at)
            {
                float2 uv = (at - _GrassOver.xy) * _GrassOver.z;
            #ifdef ART_LIGHT
                // A phone does not blend between numbers as fine as these by itself.
                float2 i = floor(uv), f = uv - i;
                float2 most = _GrassTune.xy - 1;
                #define SPOT(o) LOAD_TEXTURE2D(_GrassMap, clamp(i + o, 0, most))
                return lerp(lerp(SPOT(float2(0, 0)), SPOT(float2(1, 0)), f.x), lerp(SPOT(float2(0, 1)), SPOT(float2(1, 1)), f.x), f.y);
            #else
                return SAMPLE_TEXTURE2D_LOD(_GrassMap, sampler_GrassMap, (uv + 0.5) / _GrassTune.xy, 0);
            #endif
            }

            float Clump(float2 p)
            {
                float2 i = floor(p), f = frac(p);
                f = f * f * (3 - 2 * f);
                #define CLUMP_AT(o) frac(sin(dot(i + o, float2(127.1, 311.7))) * 43758.5453)
                return lerp(lerp(CLUMP_AT(float2(0, 0)), CLUMP_AT(float2(1, 0)), f.x), lerp(CLUMP_AT(float2(0, 1)), CLUMP_AT(float2(1, 1)), f.x), f.y);
            }

            V Vert(A v)
            {
                V o; UNITY_SETUP_INSTANCE_ID(v); ZERO_INITIALIZE(V, o); UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);
                float3 foot = TransformObjectToWorld(v.v.xyz);
                float2 mine = mul(_GrassTo, float4(foot, 1)).xz;
                float4 spot = Spot(mine);
                float far = distance(foot.xz, GetCameraPositionWS().xz);
                // Fewer of them with every meter, and each a little broader, so that the ground stays as covered.
                float keep = min(1, pow(4.2 / max(far, 4.2), 1.35)) * _GrassTune.w;
                float there = saturate((keep - v.own.x) / (0.22 * keep)) * smoothstep(_GrassTune.z, _GrassTune.z * 0.86, far);
                bool wheat = _GrassOver.w > 0.5;
                float tall = spot.y * (wheat ? lerp(0.86, 1.12, v.own.y) : lerp(0.62, 1.22, v.own.y)) * there;
                if (tall < 0.02) { o.pos = float4(2, 2, 2, 1); return o; }

                float3 root = mul(_GrassFrom, float4(mine.x, spot.x - 0.015, mine.y, 1)).xyz;
                float2 lie = mul((float3x3)_GrassFrom, float3(spot.z, 0, spot.w)).xz;
                float flat_ = saturate(length(lie));
                // Neighbors lie nearly alike, tuft by tuft; each blade differs a little from its tuft.
                float turn = (v.own.z - 0.5) * lerp(2.4, 0.95, flat_) + (Clump(mine * 3.1) - 0.5) * 1.3;
                float s = sin(turn), c = cos(turn);
                lie = normalize(lie + 1e-4);
                lie = float2(lie.x * c - lie.y * s, lie.x * s + lie.y * c);

                // One in eight is last year's: broad, dark and flat on the ground, so that no bare earth shows between the others.
                bool old = v.own.w < 0.125;
                // At the thin edge of a tuft they would lie on bare earth like chips of coal: there are none there, and near it they are paler.
                float thick = smoothstep(0.10, 0.30, spot.y);
                if (old && v.own.y > thick) { o.pos = float4(2, 2, 2, 1); return o; }
                // How steeply it leaves the ground, and how its tip hangs.
                float rise = lerp(1.42, 1.02, flat_) + (v.own.w - 0.5) * 0.42, tip = lerp(0.55, -0.42, flat_) + (v.own.y - 0.5) * 0.7;
                bool eared = wheat && v.own.w > 0.30;
                // A stalk stands, and nods only where the ear weighs it down.
                if (eared) { rise = lerp(1.54, 1.36, flat_) + (v.own.w - 0.65) * 0.16; tip = lerp(1.05, 0.35, flat_) - 0.5 * v.own.y; }
                else if (wheat && !old) { tall *= 0.72; tip -= 0.3; }
                if (old) { rise = 0.16 + 0.12 * v.own.y; tip = -0.16; tall = min(tall, 0.30) * 0.9; }
                // A little air always moves it. When the breeze comes, whole stretches bow before it and rise again behind it,
                // with quick ripples running through them, and every blade trembles by itself.
                float2 blows = normalize(_ArtWind.xy + 1e-5);
                float over = dot(root.xz, blows), rock = sin(over * 0.75 - _ArtTime * 1.5 + 2.2 * Clump(mine * 0.16)) * 0.5 + 0.5;
                float come = ArtBreeze(root.xz), ripple = sin(over * 2.6 - _ArtTime * 7.5 + 3.0 * Clump(mine * 0.7)) * 0.5 + 0.5;
                float blow = _ArtWind.z * (0.16 * rock + come * (0.85 + 0.75 * ripple));
                lie = normalize(lie + blows * (blow * 1.3));
                rise -= blow * 0.34;
                tip -= blow * 0.62 * saturate(0.4 + dot(blows, lie)) + (0.02 + 0.07 * come) * sin(_ArtTime * (4.6 + 2.0 * v.own.x) + v.own.y * 40);
                // It gives way to feet, and lies flat under them.
                float2 away = root.xz - _ArtWalker.xz;
                float near_ = exp(-dot(away, away) / 0.11) * step(abs(root.y - _ArtWalker.y), 0.6);
                lie = normalize(lie + away / max(length(away), 0.02) * near_ * 2.2);
                rise = lerp(rise, 0.22, near_ * 0.9);
                tip = lerp(tip, -0.05, near_ * 0.9);

                // An arc whose slope goes evenly from one to the other.
                float t = v.uv.y;
                if (eared) t = 1 - pow(1 - t, 1.9);
                float bend = min(tip - rise, -0.02), at = rise + bend * t;
                float2 arc = float2(sin(at) - sin(rise), cos(rise) - cos(at)) * (tall / bend);
                float3 p = root + float3(lie.x * arc.x, arc.y, lie.y * arc.x);
                float3 along = float3(lie.x * cos(at), sin(at), lie.y * cos(at));
                [unroll] for (int h = 0; h < 2; h++)
                {
                    float3 to = p - _GrassHand[h].xyz;
                    float d = length(to), push = saturate(1 - d / _GrassHand[h].w);
                    p += to / max(d, 0.01) * (push * push * 0.13 * t);
                    p.y = max(p.y, root.y + 0.02);
                }

                // Folded along its middle, rolled a little to one side, and drawn out to a point.
                float3 side = float3(-lie.y, 0, lie.x), face = cross(side, along);
                face *= sign(face.y + 1e-3);
                float roll = (v.own.z - 0.5) * 1.5 * (0.35 + t);
                side = side * cos(roll) + face * sin(roll);
                float3 up = cross(side, along);
                up *= sign(dot(up, face) + 1e-3);
                float width = (old ? 0.030 : lerp(0.0056, 0.0102, v.own.w) * (wheat ? 0.62 : 1) * (0.70 + 0.55 * t)) * sqrt(saturate(1 - t * t * t)) * pow(keep / _GrassTune.w, -0.78);
                float ear = eared ? smoothstep(0.75, 0.82, t) * sqrt(saturate((1 - t) / 0.16)) : 0;
                if (eared) width = lerp(0.0021, 0.0088 * saturate(0.35 + 0.75 * spot.y), ear) * step(t, 0.999) * pow(keep / _GrassTune.w, -0.78);
                width = max(width, far * 0.00055 * (1 - t));
                p += side * (v.uv.x * width);
                o.w = p;
                o.n = normalize(up);
                o.along = along;
                // How deep in the mat this is: near the ground hardly any light comes.
                float mat_ = spot.y * lerp(0.62, 0.30, flat_);
                float open = saturate((p.y - root.y) / max(mat_, 0.03));
                if (wheat) open = saturate(open * 0.62 + 0.10 * t);
                o.uv = float4(v.uv.x, t, open, ArtMoonSeen(p + float3(0, 0.05, 0), float3(0, 1, 0), 0));
                float warm;
                o.lamp = float4(ArtLamps(p, float3(0, 1, 0), warm), 0);
                o.lamp.w = Clump(mine * 0.55) * 0.55 + Clump(mine * 1.9 + 7) * 0.45;
                o.ear = eared ? 1 : 0;
                o.own = float2(v.own.y, old ? -max(thick, 0.02) : frac(v.own.x * 977.13 + v.own.z));
                o.pos = TransformWorldToHClip(p);
                return o;
            }

            half4 Frag(V i, bool front : SV_IsFrontFace) : SV_Target
            {
                UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(i);
                float3 eye = GetCameraPositionWS(), look = normalize(eye - i.w), along = normalize(i.along);
                // The two halves of a blade face a little apart, with a pale line between.
                float3 side = normalize(cross(i.n, along));
                float3 n = normalize(normalize(i.n) + side * (i.uv.x * 0.42));
                n *= sign(dot(n, look) + 1e-3);
                float t = i.uv.y, open = i.uv.z;

                // Whole tufts are fresher or drier than others, and among them single blades that have gone yellow.
                float dry = smoothstep(0.50, 0.78, i.lamp.w + (i.own.x - 0.5) * 0.35);
                dry = max(dry * 0.75, step(0.95, i.own.y) * 0.9);
                float3 leaf = lerp(_GrassPaint[1].rgb, _GrassPaint[2].rgb, saturate(0.12 + 0.55 * i.own.y + 0.42 * t));
                leaf = lerp(leaf, _GrassPaint[3].rgb, dry * (0.45 + 0.55 * t));
                leaf *= 0.90 + 0.16 * sin(i.uv.x * 9.0 + i.own.x * 6) * saturate(1 - fwidth(i.uv.x) * 3);
                leaf *= 1 + 0.26 * exp(-i.uv.x * i.uv.x * 60) * saturate(1 - fwidth(i.uv.x) * 4);

                if (i.ear > 0.5)
                {
                    // Grain by grain up both sides of the ear, a dark line between each and the next.
                    float in_ = smoothstep(0.75, 0.80, t), rows = t * 72 + abs(i.uv.x) * 1.4 + (i.uv.x > 0 ? 0.5 : 0), sharp = saturate(1.2 - fwidth(rows) * 1.6);
                    leaf = lerp(lerp(_GrassPaint[1].rgb, _GrassPaint[3].rgb, saturate(t * 1.3)), lerp(_GrassPaint[3].rgb, _GrassPaint[2].rgb, i.own.x), in_);
                    leaf *= 1 - in_ * sharp * 0.62 * (1 - smoothstep(0.05, 0.42, abs(frac(rows) - 0.5) < 0.5 ? 0.5 - abs(frac(rows) - 0.5) : 0)) - in_ * sharp * 0.25 * exp(-i.uv.x * i.uv.x * 40);
                }

                float3 moon = _ArtMoonDir.xyz;
                float seen = i.uv.w, face = dot(n, moon);
                // Light that falls on it, and what comes through it from behind.
                float lit = saturate(face * 0.75 + 0.25) * 0.85 + saturate(-face) * 0.35 * saturate(dot(look, -moon) * 0.5 + 0.6);
                // Smooth leaves shine along their length where they lie across the light.
                float3 half_ = normalize(moon + look);
                float th = dot(along, half_), shine = pow(saturate(1 - th * th), 14) * saturate(face * 1.4 + 0.25);
                float dark = i.own.y < 0 ? lerp(0.40, 0.12, -i.own.y) : lerp(0.030, 1.06, pow(smoothstep(0.04, 1.0, open), 1.25));
                float3 sky = _ArtAir.rgb * (0.55 + 0.45 * n.y);
                float3 c = leaf * (_ArtMoonColor.rgb * (lit * seen) * 1.25 + sky * 0.70 + i.lamp.rgb) * dark;
                c += _GrassPaint[4].rgb * _ArtMoonColor.rgb * (shine * (0.12 + 0.88 * seen) * 0.34 * dark);
                c += _GrassPaint[4].rgb * sky * (pow(1 - saturate(dot(n, look)), 3) * 0.22 * dark);
                c = lerp(_GrassPaint[0].rgb * (0.35 + 0.65 * dot(sky, 0.5)), c, max(smoothstep(0, 0.30, open), i.own.y < 0 ? 1 + i.own.y : 0));
                // Where they end they are no more than a tint on the ground, lit as the ground is.
                float3 flat_ = _GrassMeet.rgb * (_ArtMoonColor.rgb * (saturate(moon.y * 0.75 + 0.25) * seen) * 1.25 + _ArtAir.rgb * 0.70 + i.lamp.rgb);
                c = lerp(c, flat_, _GrassMeet.w * smoothstep(0.35, 0.90, distance(eye.xz, i.w.xz) / _GrassTune.z));
                return half4(ArtWoken(ArtWithMist(c, i.w, eye), i.w, abs(i.own.y)), 1);
            }
            ENDHLSL
        }
    }
}
