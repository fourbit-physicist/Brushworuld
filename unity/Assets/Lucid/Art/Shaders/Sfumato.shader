Shader "Lucid/Art/Sfumato"
{
    // Leonardo's surfaces: no strokes and no lines. Light goes over into shadow without an edge, the shadows are warm and
    // brown, and what is far away goes blue. It reads the same numbers as the painted surface (PaintSurface.shader), so a look
    // is written down the same way for either.
    Properties
    {
        _C0 ("Darkest pigment", Color) = (0.05, 0.08, 0.20, 1)
        _C1 ("Dark pigment", Color) = (0.12, 0.20, 0.45, 1)
        _C2 ("Light pigment", Color) = (0.30, 0.45, 0.70, 1)
        _C3 ("Lightest pigment", Color) = (0.80, 0.86, 0.90, 1)
        _Accent ("Pigment in lamplight", Color) = (0.95, 0.78, 0.30, 1)
        _Glow ("Light of the room, and how much", Color) = (0, 0, 0, 0)
        _Line ("Not used here", Color) = (0.03, 0.05, 0.12, 1)
        _Stroke ("Grain in meters, how much of it, gleam, relief", Vector) = (0.6, 0.1, 0.35, 1)
        _Shape ("Sway in meters, -, how much the soft light models it, how much of a face's other expression", Vector) = (0, 1, 0, 0)
        _Tone ("Light: base, from the sun, from the sky, size at distance", Vector) = (0.16, 0.5, 0.18, 1)
        _Odd ("Threads of another color, and how many", Color) = (0, 0, 0, 0)
        _Even ("Another, and how many", Color) = (0, 0, 0, 0)
        _Other ("What it turns to where the shape asks", Color) = (0, 0, 0, 0)
        _Drift ("-", Float) = 0
        _Fade ("-", Range(0, 1)) = 0
        _Cull ("Cull", Float) = 2
    }
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "Queue"="Geometry" "RenderType"="Opaque" }
        Pass
        {
            Name "Sfumato"
            Tags { "LightMode"="UniversalForward" }
            Cull [_Cull]
            HLSLPROGRAM
            #pragma target 4.5
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma multi_compile_instancing
            #pragma multi_compile _ ART_LIGHT
            #include "ArtPaint.hlsl"
            #include "LeonardoInk.hlsl"
            #include "LeonardoLand.hlsl"

            CBUFFER_START(UnityPerMaterial)
            float4 _C0, _C1, _C2, _C3, _Accent, _Glow, _Line, _Stroke, _Shape, _Tone, _Odd, _Even, _Other;
            float _Cull, _Drift, _Fade;
            CBUFFER_END
            float4 _LeoSide;                  // the way to the soft light of a room
            float _LeoSmile;                  // 0 to 1: how far a face has gone over to its other expression

            struct A { float4 v : POSITION; float3 n : NORMAL; float2 uv : TEXCOORD0; float4 tone : TEXCOORD1; float4 deep : TEXCOORD2; float3 turn : TEXCOORD4; UNITY_VERTEX_INPUT_INSTANCE_ID };
            struct V { float4 pos : SV_POSITION; float3 w : TEXCOORD0; float3 n : TEXCOORD1; float2 uv : TEXCOORD2; float4 tone : TEXCOORD3; UNITY_VERTEX_OUTPUT_STEREO };

            V Vert(A v)
            {
                V o; UNITY_SETUP_INSTANCE_ID(v); ZERO_INITIALIZE(V, o); UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);
                // Only a face that has two expressions brings the way from one to the other with it.
                float smile = _Shape.w * _LeoSmile;
                if (smile > 0) { v.v.z += v.deep.x * smile; v.tone.xw += v.deep.yz * smile; v.n = normalize(v.n + v.turn * smile); }
                o.w = TransformObjectToWorld(v.v.xyz);
                float bend = v.tone.y * v.tone.y * _Shape.x;
                o.w.xz += (_ArtWind.xy * _ArtWind.z + 0.4) * sin(_ArtTime * 0.9 + o.w.zx * 0.7) * bend;
                o.n = TransformObjectToWorldNormal(v.n);
                o.uv = v.uv; o.tone = v.tone;
                o.pos = TransformWorldToHClip(o.w);
                return o;
            }

            float3 Ramp(float t)
            {
                t = saturate(t) * 3;
                float i = min(floor(t), 2), f = t - i;
                float3 lo = i < 0.5 ? _C0.rgb : (i < 1.5 ? _C1.rgb : _C2.rgb), hi = i < 0.5 ? _C1.rgb : (i < 1.5 ? _C2.rgb : _C3.rgb);
                return lerp(lo, hi, lerp(f, smoothstep(0, 1, f), 0.5));
            }

            half4 Frag(V i, bool front : SV_IsFrontFace) : SV_Target
            {
                UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(i);
                float3 eye = GetCameraPositionWS(), look = eye - i.w;
                float far = max(length(look), 0.05);
                look /= far;
                float3 n = normalize(i.n) * (front ? 1 : -1);
                float2 sheet = float2(_Stroke.x, _Stroke.x * 0.5), uv = i.uv / sheet;
                float fine = clamp(-log2(far / (2.0 * _Tone.w)), -9, 2);
                ArtDab dab = ArtDabs(uv, ddx(uv), ddy(uv), fine);
                float one = dab.id - 0.5, two = frac(dab.id * 7.31) - 0.5;
                // Cloudy, as thin glazes over one another are.
                float cloud = sin(i.w.x * 1.7 + sin(i.w.y * 2.3 + i.w.z)) * sin(i.w.y * 1.3 + i.w.z * 1.9 + sin(i.w.x * 0.9));

                float toSun = dot(n, _ArtMoonDir.xyz);
                float seen = toSun > -0.3 || _Cull < 0.5 ? ArtMoonSeen(i.w, n * (1 + 4 * saturate(1 - toSun * 1.6)), 0) : 0;
                float sun = smoothstep(-0.25, 1.0, toSun) * seen;
                float open = ArtOpen(i.w, n, one * 0.5);
                float sky = (n.y * 0.5 + 0.5) * open;
                // Out of doors the half of the sky the sun stands in is the brighter one, and shapes what lies in shade.
                if (_LeoInkTune.x > 0.5) sky = saturate(sky + 0.42 * dot(n, normalize(float3(_ArtMoonDir.x, 0.15, _ArtMoonDir.z))) * open);
                float warmth;
                float3 lamps = ArtLamps(i.w, n, warmth) * (0.35 + 0.65 * open);
                float room = saturate(_Glow.a * i.tone.z);
                float side = smoothstep(-0.75, 1.0, dot(n, _LeoSide.xyz));
                // Skin that is shown close up is modeled by the soft light alone, with no edge anywhere in it.
                if (_Shape.z > 0) { open = 0.8; sky = (n.y * 0.5 + 0.5) * open; }
                float close = pow(1 - saturate(dot(n, look)), 2.5);

                float light = _Tone.x + _Tone.y * sun * 1.15 + _Tone.z * sky + room * (0.06 + 0.66 * side) * (0.55 + 0.45 * open)
                    + warmth * 0.45 + i.tone.x + one * _Stroke.y + 0.042 * cloud - (1 - open) * 0.16 - 0.10 * close
                    + _Shape.z * (smoothstep(-0.55, 0.95, dot(n, _LeoSide.xyz)) - 0.62);
                float3 c = Ramp(light);
                c = lerp(c, _Other.rgb * (0.40 + 1.1 * saturate(light)), saturate(i.tone.w) * _Other.a);
                float within = ArtWithin(dab);
                c = lerp(c, _Odd.rgb * (0.45 + 0.9 * saturate(light)), step(1 - _Odd.a, two + 0.5) * within);
                c = lerp(c, _Even.rgb * (0.45 + 0.9 * saturate(light)), step(two + 0.5, _Even.a) * within);
                float3 shade = lerp(_ArtDusk.rgb, float3(1.02, 1.00, 0.96), saturate(room * side + sky * 0.5));
                c *= lerp(shade, _ArtMoonColor.rgb * 1.22, sun) + _ArtAir.rgb * sky;
                c += _Accent.rgb * lamps * 0.35 * saturate(light + 0.2);
                float3 half_ = normalize(look + normalize(_LeoSide.xyz + _ArtMoonDir.xyz * sun));
                c += (0.25 + 0.75 * sun) * pow(saturate(dot(n, half_)), 60) * _Stroke.z * _ArtMoonColor.rgb;
                c *= 1 + (dab.thick - 0.5) * 0.35 * min(_Stroke.y, 0.16);
                float own = step(0.999, _Glow.a);
                c = lerp(c, Ramp(0.62 + i.tone.x) * _Glow.rgb, own);
                c = ArtWithMist(c, i.w, eye);
                if (_LeoInkTune.x > 0.5)
                {
                    float colored = LeoColored(i.w);
                    if (colored < 0.999)
                    {
                        float mist = 1 - exp(-far * _ArtMist.a);
                        float dim = dot(Ramp(light), float3(0.3, 0.55, 0.15));
                        float bright = lerp(saturate(sqrt(dim)), 0.88, own) * lerp(0.62, 1.12, saturate(sun + 0.35 * sky));
                        float3 drawn = LeoDrawn(i.w, n, bright, mist, step(far, 40));
                        // Where the color arrives the paper is wet.
                        drawn = lerp(drawn, drawn * float3(0.86, 0.88, 0.90), smoothstep(0, 0.4, colored));
                        c = lerp(drawn, c, colored);
                    }
                }
                return half4(ArtWoken(LeoPainted(LeoAged(LeoGlazed(c, -look, smoothstep(110, 420, far), smoothstep(0.55, 0.9, n.y))), i.w, eye), i.w, 0.5 + 0.2 * cloud), 1);
            }
            ENDHLSL
        }
    }
}
