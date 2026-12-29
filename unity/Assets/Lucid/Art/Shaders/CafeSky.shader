Shader "Lucid/Art/CafeSky"
{
    // The sky over the Place du Forum: short upright strokes of blue, and stars that open like flowers, each a pale heart
    // in a ring of dabs. Nothing turns in it. The sheet of strokes goes around a whole number of times, so it has no seam.
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "Queue"="Background" "RenderType"="Background" }
        Pass
        {
            Tags { "LightMode"="UniversalForward" }
            ZWrite Off
            Cull Off
            HLSLPROGRAM
            #pragma target 4.5
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma multi_compile_instancing
            #include "ArtPaint.hlsl"

            #define CAFE_STARS 64
            float4 _CafeStar[CAFE_STARS];   // toward the star, and how wide it opens
            float4 _CafeBlue[6];            // from the deepest to the palest
            float4 _ArtGaze;

            struct A { float4 v : POSITION; UNITY_VERTEX_INPUT_INSTANCE_ID };
            struct V { float4 pos : SV_POSITION; float3 dir : TEXCOORD0; float3 own : TEXCOORD7; UNITY_VERTEX_OUTPUT_STEREO };

            V Vert(A v)
            {
                V o; UNITY_SETUP_INSTANCE_ID(v); ZERO_INITIALIZE(V, o); UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);
                o.dir = v.v.xyz;
                // The sky is laid out in the place's own directions, and the place may be turned.
                o.own = TransformWorldToObjectDir(_ArtGaze.xyz, false);
                o.pos = TransformWorldToHClip(GetCameraPositionWS() + TransformObjectToWorldDir(v.v.xyz) * (_ProjectionParams.z * 0.9));
                return o;
            }

            float3 Blue(float t)
            {
                t = saturate(t) * 5;
                int i = (int)min(floor(t), 4);
                return lerp(_CafeBlue[i].rgb, _CafeBlue[i + 1].rgb, smoothstep(0.2, 0.8, t - i));
            }

            half4 Frag(V i) : SV_Target
            {
                UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(i);
                float3 d = normalize(i.dir);
                float up = clamp(d.y, -0.9995, 0.9995);
                float az = atan2(d.x, -d.z);
                float mu = 0.5 * log((1 + up) / (1 - up));
                float2 dAz = float2(ddx(az), ddy(az));
                dAz -= TWO_PI * round(dAz / TWO_PI);
                float2 dMu = float2(ddx(mu), ddy(mu));
                // Along the strokes is up and down; they lean a little, the same way after a whole turn.
                const float Times = 16;
                float lean = 0.10 * sin(3 * az + 2 * mu) + 0.05 * sin(7 * az - 3 * mu);
                float2 uv = float2((mu + lean) * (Times * 0.5 / TWO_PI), az * (Times / TWO_PI));
                float2 ux = float2(dMu.x * (Times * 0.5 / TWO_PI), dAz.x * (Times / TWO_PI));
                float2 uy = float2(dMu.y * (Times * 0.5 / TWO_PI), dAz.y * (Times / TWO_PI));
                float level = sqrt(max(1 - up * up, 1e-4));
                ArtDab dab = ArtDabs(uv, ux, uy, clamp(log2(level) + 1, -3, 1));
                float one = dab.id - 0.5, two = frac(dab.id * 7.31) - 0.5;

                float rise = asin(up);
                // Brightest in the middle of the picture, deepest overhead and behind.
                float light = 0.44 + 0.16 * exp(-pow((rise - 0.42) / 0.40, 2)) - 0.20 * smoothstep(0.7, 1.5, rise) - 0.12 * smoothstep(0.8, 2.6, abs(az));
                light += 0.07 * sin(5 * az + 2.2 * mu) + one * 0.46;
                float3 c = Blue(light);
                c = lerp(c, c * float3(1.5, 0.80, 1.06), step(two, -0.42) * 0.6);

                float glow = 0;
                for (int k = 0; k < CAFE_STARS; k++)
                {
                    float4 s = _CafeStar[k];
                    if (s.w <= 0) break;
                    float near = dot(d, s.xyz);
                    if (near < 0.985) continue;
                    float seen = _ArtGaze.w * smoothstep(0.20, 0.05, acos(clamp(dot(s.xyz, i.own), -1, 1)));
                    float wide = s.w * (1 + 0.05 * sin(_ArtTime * (0.5 + 0.13 * (k % 7)) + k)) * (1 + 0.35 * seen);
                    float3 east = normalize(cross(float3(0, 1, 0), s.xyz) + float3(1e-5, 0, 0));
                    float2 p = float2(dot(d, east), dot(d, cross(s.xyz, east))) / wide;
                    float r = length(p), a = atan2(p.y, p.x);
                    glow = max(glow, exp(-r * r * 0.55) * (0.6 + 0.6 * seen));
                    // Petals: a few thick dabs around the heart, no two stars alike.
                    float n = 5 + k % 3, petal = abs(frac(a * n / TWO_PI + k * 0.37) - 0.5) * 2;
                    float which = frac(sin((floor(a * n / TWO_PI + k * 0.37) + k * 17) * 12.99) * 43758.5);
                    float edge = 0.74 + 0.30 * (1 - petal * petal) - 0.12 * which + one * 0.12;
                    float in_ = smoothstep(edge, edge - 0.12, r);
                    float3 ring = lerp(float3(0.72, 0.80, 0.66), lerp(float3(0.90, 0.80, 0.42), float3(0.94, 0.93, 0.80), which), 0.75);
                    float3 heart = k % 4 == 1 ? float3(0.93, 0.66, 0.22) : float3(1.02, 0.98, 0.84);
                    float3 star = lerp(ring, heart, smoothstep(0.46, 0.34, r)) * (0.88 + 0.22 * (1 - petal)) * (0.86 + 0.24 * seen + 0.14 * dab.thick);
                    c = lerp(c, star, in_);
                }
                c = lerp(c, Blue(light + 0.42) * float3(1.0, 1.08, 0.98), saturate(glow) * 0.42 * step(-0.2, two));

                c *= 0.88 + 0.20 * dab.thick - 0.10 * dab.slope.y;
                c *= lerp(0.4, 1, smoothstep(-0.30, 0.0, d.y));
                return half4(c, 1);
            }
            ENDHLSL
        }
    }
}
