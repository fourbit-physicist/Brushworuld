Shader "Lucid/Art/Paint"
{
    // Anything solid in a painted place: ground, hills, walls, trees, creatures. Light does not shade the
    // surface smoothly. It decides which of four pigments each brushstroke is, so a wall in moonlight is light
    // strokes and its shadow is dark ones, with the thick paint catching a gleam. A second pass draws the dark
    // line he put around things.
    Properties
    {
        _C0 ("Darkest pigment", Color) = (0.05, 0.08, 0.20, 1)
        _C1 ("Dark pigment", Color) = (0.12, 0.20, 0.45, 1)
        _C2 ("Light pigment", Color) = (0.30, 0.45, 0.70, 1)
        _C3 ("Lightest pigment", Color) = (0.80, 0.86, 0.90, 1)
        _Accent ("Pigment in lamplight", Color) = (0.95, 0.78, 0.30, 1)
        _Glow ("Own light, and how much", Color) = (0, 0, 0, 0)
        _Line ("Outline", Color) = (0.03, 0.05, 0.12, 1)
        _Stroke ("Stroke sheet in meters, spread of pigments, gleam, relief", Vector) = (1.6, 0.5, 0.35, 1)
        _Shape ("Sway in meters, outline width, flicker, swell", Vector) = (0, 1, 0, 0)
        _Tone ("Light: base, from the moon, from the sky, size at distance", Vector) = (0.16, 0.5, 0.18, 1)
        _Odd ("A crayon line here and there, and how many", Color) = (0, 0, 0, 0)
        _Even ("Another, and how many", Color) = (0, 0, 0, 0)
        _Other ("What strokes turn to where the shape asks", Color) = (0, 0, 0, 0)
        _Drift ("Strokes drift, in meters a second", Float) = 0
        _Fade ("Gone, stroke by stroke", Range(0, 1)) = 0
        _Cull ("Cull", Float) = 2
    }
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "Queue"="Geometry" "RenderType"="Opaque" }

        HLSLINCLUDE
        #pragma target 4.5
        #pragma multi_compile_instancing
        #pragma multi_compile _ ART_LIGHT
        #pragma shader_feature_local ART_FADE
        #include "ArtPaint.hlsl"

        CBUFFER_START(UnityPerMaterial)
        float4 _C0, _C1, _C2, _C3, _Accent, _Glow, _Line, _Stroke, _Shape, _Tone, _Odd, _Even, _Other;
        float _Cull, _Drift, _Fade;
        CBUFFER_END

        // Plants lean with the wind and away from whoever walks through them; tall trees flicker like flame;
        // far hills rise and fall as slowly as breathing. `weight` is 0 at a root and 1 at a tip.
        float3 ArtMoved(float3 world, float weight)
        {
            world = ArtCried(world);
            float bend = weight * weight;
            if (bend <= 0) return world;
            float2 gust = sin(world.xz * 0.21 + _ArtTime * float2(0.9, 0.7)) + 0.5 * sin(world.xz * 0.53 + _ArtTime * 1.7);
            // Where a breeze comes and goes, it is calmer in between and stronger while it passes.
            float blown = _ArtBreeze[0].w > 0.5 ? 0.30 + 0.20 * gust.x + 1.15 * ArtBreeze(world.xz) : 0.6 + 0.4 * gust.x;
            float2 push = _ArtWind.xy * (_ArtWind.z * blown) + 0.15 * gust.yx;
            float2 away = world.xz - _ArtWalker.xz;
            float far = max(length(away), 0.05), reach = max(_ArtWalker.w, 0.01);
            push += away / far * (exp(-far * far / (reach * reach)) * 1.5 * step(abs(world.y - _ArtWalker.y - 0.5), 1.5) * step(_Shape.x, 0.6));
            world.xz += push * (bend * _Shape.x);
            world.y -= dot(push, push) * bend * _Shape.x * 0.22;
            world.xz += float2(sin(_ArtTime * 1.3 + world.y * 0.42), cos(_ArtTime * 1.05 + world.y * 0.31)) * (bend * _Shape.z);
            world.y += sin(_ArtTime * 0.23 + world.x * 0.004 + world.z * 0.003) * _Shape.w * weight;
            return world;
        }
        ENDHLSL

        Pass
        {
            Name "Paint"
            Tags { "LightMode"="UniversalForward" }
            Cull [_Cull]
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            // uv: meters along and across the strokes. tone: lighter or darker, how much it sways, its own light, a number of its own
            struct A { float4 v : POSITION; float3 n : NORMAL; float2 uv : TEXCOORD0; float4 tone : TEXCOORD1; UNITY_VERTEX_INPUT_INSTANCE_ID };
            struct V { float4 pos : SV_POSITION; float3 w : TEXCOORD0; float3 n : TEXCOORD1; float2 uv : TEXCOORD2; float4 tone : TEXCOORD3; UNITY_VERTEX_OUTPUT_STEREO };

            V Vert(A v)
            {
                V o; UNITY_SETUP_INSTANCE_ID(v); ZERO_INITIALIZE(V, o); UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);
                o.w = ArtMoved(TransformObjectToWorld(v.v.xyz), v.tone.y);
                o.n = TransformObjectToWorldNormal(v.n);
                o.uv = v.uv; o.tone = v.tone;
                o.pos = TransformWorldToHClip(o.w);
                return o;
            }

            half4 Frag(V i, bool front : SV_IsFrontFace) : SV_Target
            {
                UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(i);
                float3 eye = GetCameraPositionWS();
                float3 look = eye - i.w;
                float far = max(length(look), 0.05);
                look /= far;
                float3 n = normalize(i.n) * (front ? 1 : -1);

                // Strokes stay about the same size on the eye: each doubling of distance doubles them.
                float2 sheet = float2(_Stroke.x, _Stroke.x * 0.5);
                float2 uv = i.uv / sheet;
                uv.x += _ArtTime * _Drift / sheet.x;
                float fine = clamp(-log2(far / (3.0 * _Tone.w)), -11, 2);
                float2 dx = ddx(uv), dy = ddy(uv);

                // Which way the strokes lie on the surface, in the world.
                float3 px = ddx(i.w), py = ddy(i.w);
                float3 alongStroke = px * dy.y - py * dx.y, acrossStroke = py * dx.x - px * dy.x;
                float turned = dx.x * dy.y - dx.y * dy.x;
                alongStroke = normalize(alongStroke * sign(turned) + 1e-6 * n.yzx);
                acrossStroke = normalize(acrossStroke * sign(turned) + 1e-6 * n.zxy);

                // Up close the paint stands off the surface: the look goes down into it until it meets a ridge, so
                // each eye sees a different side of a stroke, and a thick one hides what lies behind it.
                float close = saturate(1.35 - far * 0.27) * _Stroke.w;
                float2 moonWay = float2(dot(_ArtMoonDir.xyz, alongStroke), dot(_ArtMoonDir.xyz, acrossStroke));
            #ifndef ART_LIGHT
                [branch] if (close > 0.01)
                {
                    float2 slant = float2(dot(look, alongStroke), dot(look, acrossStroke)) / max(dot(look, n), 0.28);
                    float2 deep = slant * (0.022 * close * exp2(-max(fine, 0) * 0.5)) / sheet;
                    float2 at = uv;
                    [unroll] for (int s = 0; s < 3; s++)
                        at = lerp(at, uv - deep * (1 - ArtDabs(at, dx, dy, fine).thick), 0.7);
                    uv = at;
                }
            #endif
                ArtDab dab = ArtDabs(uv, dx, dy, fine);
                float behind = 0;
            #ifndef ART_LIGHT
                [branch] if (close > 0.01)
                    behind = saturate((ArtDabs(uv + moonWay * (0.016 * exp2(-max(fine, 0) * 0.5)) / sheet, dx, dy, fine).thick - dab.thick) * 2.2) * close;
            #endif

            #ifdef ART_FADE
                clip(dab.id * 0.98 + 0.01 - _Fade);
            #endif

                // The paint's own relief tilts the surface, so its ridges catch light.
                float3 nn = normalize(n - _Stroke.w * 0.55 * (dab.slope.x * alongStroke + dab.slope.y * acrossStroke));
                float one = dab.id - 0.5, two = frac(dab.id * 7.31) - 0.5;

                // Three lights that each come from somewhere, so every side of a thing is its own shade: the moon,
                // which things stand in the way of; the great star in the west, much weaker; and the open sky.
                float size = exp2(-fine) * 0.05;
                float3 rag = float3(_ArtMoonDir.z, 0, -_ArtMoonDir.x) * (one * min(size, 1.2) * 2) + float3(0, two * min(size, 1.2), 0);
                float toMoon = dot(nn, _ArtMoonDir.xyz);
                float seen = toMoon > -0.25 || _Cull < 0.5 ? ArtMoonSeen(i.w, n, rag) : 0;
                float moon = saturate(toMoon * 0.85 + 0.15) * seen * (1 - 0.6 * behind);
                float west = saturate(dot(nn, dot(_ArtWest.xyz, _ArtWest.xyz) > 0.1 ? _ArtWest.xyz : float3(-0.72, 0.52, 0.46)));
                float open = ArtOpen(i.w, n, two * 2);
                open *= 1 - 0.35 * behind;
                float sky = (nn.y * 0.5 + 0.5) * open;

                float warmth;
                float3 lamps = ArtLamps(i.w, nn, warmth);
                lamps *= 0.35 + 0.65 * open; warmth *= 0.35 + 0.65 * open;
                float light = _Tone.x + _Tone.y * (moon * 1.25 + west * 0.30 - 0.10) + _Tone.z * sky + i.tone.x + one * _Stroke.y + warmth * 0.55 - (1 - open) * 0.30;

                float3 c = ArtRamp4(_C0.rgb, _C1.rgb, _C2.rgb, _C3.rgb, light);
                c = lerp(c, _Other.rgb * (0.30 + 1.5 * saturate(light)), step(dab.id * 0.96 + 0.02, i.tone.w * _Other.a));
                // A line of crayon drawn over the paint, as Munch did: a stroke of another color altogether.
                float within = ArtWithin(dab);
                c = lerp(c, _Odd.rgb * (0.72 + 0.5 * saturate(light)), step(1 - _Odd.a, two + 0.5) * within);
                c = lerp(c, _Even.rgb * (0.72 + 0.5 * saturate(light)), step(two + 0.5, _Even.a) * within);
                // Lamplight changes a stroke's pigment, but not every stroke's, and a side turned away stays darker.
                float3 warm = _Accent.rgb * (0.34 + 0.62 * saturate(light) + 0.30 * two);
                c = lerp(c, warm, saturate(warmth * 1.1) * (0.45 + 0.40 * step(-0.1, two)));
                // His shadows are never grey: what the moon does not reach goes blue.
                float3 shadow = lerp(float3(0.52, 0.62, 0.88), float3(0.66, 0.72, 0.90), west);
                shadow = lerp(shadow, _ArtDusk.rgb, _ArtDusk.w);
                c *= (lerp(shadow, _ArtMoonColor.rgb * 1.18, moon) + _ArtAir.rgb * sky) * (0.42 + 0.58 * open) + lamps * 0.5;
                float3 half_ = normalize(look + _ArtMoonDir.xyz);
                c += _ArtMoonColor.rgb * (pow(saturate(dot(nn, half_)), 48) * _Stroke.z * (0.3 + 0.7 * dab.thick) * seen);
                // An edge with the moon behind it is lit from behind: a thing stands clear of what is past it.
                float edge = pow(1 - saturate(dot(n, look)), 3.5) * saturate(dot(-look, _ArtMoonDir.xyz) * 0.6 + 0.5) * saturate(toMoon + 0.45);
                c += lerp(_C3.rgb, _ArtMoonColor.rgb, 0.35) * (edge * seen * open * 0.34 * saturate(1.25 - far * 0.012));
                c *= 0.86 + 0.20 * dab.thick;
                // Thin paint lets the dark underpainting through.
                float3 under = lerp(_C0.rgb, _C1.rgb, 0.55) * 0.62;
                under = lerp(under, _ArtGround.rgb * (0.30 + 0.70 * saturate(light)), _ArtGround.w);
                c = lerp(under, c, smoothstep(0.04, 0.17, dab.thick));
                if (_ArtCryTune.w > 0)
                    c = lerp(c, c * float3(1.45, 0.80, 0.66) + float3(0.05, 0, 0), _ArtCryTune.w * ArtCryAt(i.w) * saturate(0.75 + two));

                float own = saturate(_Glow.a * max(i.tone.z, step(0.999, _Glow.a)));
                float3 lit = ArtRamp4(_C0.rgb, _C1.rgb, _C2.rgb, _C3.rgb, 0.62 + one * _Stroke.y) * _Glow.rgb * (0.9 + 0.2 * dab.thick);
                c = lerp(c, lit, own);
                return half4(ArtWoken(lerp(ArtWithMist(c, i.w, eye), lit, own * 0.7), i.w, dab.id), 1);
            }
            ENDHLSL
        }

        Pass
        {
            // The dark line around a thing: its own shape, a little larger, seen only past its edge.
            Name "Line"
            Tags { "LightMode"="SRPDefaultUnlit" }
            Cull Front
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            struct A { float4 v : POSITION; float3 n : NORMAL; float4 tone : TEXCOORD1; float3 round : TEXCOORD3; UNITY_VERTEX_INPUT_INSTANCE_ID };
            struct V { float4 pos : SV_POSITION; float3 w : TEXCOORD0; UNITY_VERTEX_OUTPUT_STEREO };

            V Vert(A v)
            {
                V o; UNITY_SETUP_INSTANCE_ID(v); ZERO_INITIALIZE(V, o); UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);
                float3 w = ArtMoved(TransformObjectToWorld(v.v.xyz), v.tone.y);
                float3 out_ = dot(v.round, v.round) > 0.01 ? v.round : v.n;
                // A line is what makes a thing look cut out of paper, so near ones have a hair of it and light does the
                // rest. Far away it widens to about a fifth of a degree, where the canvas has it.
                float off = distance(w, GetCameraPositionWS());
                float wide = clamp(off * lerp(0.0009, 0.0034, saturate(off / 220)), 0.002, 6.0) * _Shape.y;
                w += normalize(TransformObjectToWorldNormal(out_)) * wide;
                o.w = w;
                o.pos = _Shape.y > 0 ? TransformWorldToHClip(w) : float4(0, 0, -2, 1);
            #ifdef ART_FADE
                if (_Fade > 0.02) o.pos = float4(0, 0, -2, 1);
            #endif
                return o;
            }

            half4 Frag(V i) : SV_Target
            {
                UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(i);
                return half4(ArtWoken(ArtWithMist(_Line.rgb, i.w, GetCameraPositionWS()), i.w, 0.5), 1);
            }
            ENDHLSL
        }
    }
}
