Shader "Lucid/Art/PaintSky"
{
    // The sky of The Starry Night, all the way round. Its brushstrokes lie along a flow: a steady wind, a whirl
    // around every star, and the great spiral. The flow is worked out exactly at every point (a sum of
    // whirlpools in a wind), and each whirl's strength is a whole number of the stroke sheet's repeats, so the
    // strokes join with no seam anywhere in the sky.
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "Queue"="AlphaTest+10" "RenderType"="Background" }
        Pass
        {
            Tags { "LightMode"="UniversalForward" }
            // After all that is solid, so that it is painted only where it is seen: each point of it takes a great deal of working out.
            ZWrite Off
            ZTest LEqual
            Cull Off
            HLSLPROGRAM
            #pragma target 4.5
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma multi_compile_instancing
            #include "ArtPaint.hlsl"

            #define ART_WHIRLS 32
            float4 _ArtSkyX, _ArtSkyY, _ArtSkyZ;     // the frame the flow is laid out in: toward the middle, along the wind, its pole
            float4 _ArtWhirl[ART_WHIRLS];            // where in that frame (two numbers), how strongly it turns, how strongly it draws in
            float4 _ArtStar[ART_WHIRLS];             // toward the star, and how wide its glow is (0: no light; below 0: light without a star's rings)
            float4 _ArtStarLook[ART_WHIRLS];         // how yellow, how bright, how wide its heart, and a number of its own
            float _ArtWhirlCount;
            float4 _ArtSkyCool[8];                   // the blues, from the deepest to cream
            float4 _ArtSkyWarm[8];                   // around a star: from blue through green and yellow to gold
            float4 _ArtMoon;                         // toward the moon, and the size of its disc
            float4 _ArtSkyBand;                      // the pale band low in the sky: its middle (east and south), height, depth
            float4 _ArtSkyTune;                      // stroke repeat along the flow, drift per second, relief, canvas showing
            float4 _ArtSkyTilt;                      // x: how much the whole wind climbs toward the pole (so it winds in there); y: where coarser strokes may begin
            float4 _ArtCanvas;
            float4 _ArtGaze;                         // where the eyes rest (a direction), and how settled they are, 0 to 1

            struct A { float4 v : POSITION; UNITY_VERTEX_INPUT_INSTANCE_ID };
            struct V { float4 pos : SV_POSITION; float3 dir : TEXCOORD0; float3 own : TEXCOORD7; UNITY_VERTEX_OUTPUT_STEREO };

            V Vert(A v)
            {
                V o; UNITY_SETUP_INSTANCE_ID(v); ZERO_INITIALIZE(V, o); UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);
                o.dir = v.v.xyz;
                // The sky is laid out in the place's own directions, and the place may be turned.
                o.own = TransformWorldToObjectDir(_ArtGaze.xyz, false);
                // Around the eye and as far as the eye can see, so the sky never slides as the person walks.
                o.pos = TransformWorldToHClip(GetCameraPositionWS() + TransformObjectToWorldDir(v.v.xyz) * (_ProjectionParams.z * 0.9));
                // Behind everything, however far the land goes.
                #if UNITY_REVERSED_Z
                o.pos.z = 1e-7 * o.pos.w;
                #else
                o.pos.z = 0.999999 * o.pos.w;
                #endif
                return o;
            }

            float3 Ramp8(float4 table[8], float t)
            {
                t = saturate(t) * 7;
                int i = (int)min(floor(t), 6);
                return lerp(table[i].rgb, table[i + 1].rgb, smoothstep(0.2, 0.8, t - i));
            }

            half4 Frag(V i) : SV_Target
            {
                UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(i);
                float3 d = normalize(i.dir);
                float3 q = float3(dot(d, _ArtSkyX.xyz), dot(d, _ArtSkyY.xyz), dot(d, _ArtSkyZ.xyz));
                float3 qx = float3(dot(ddx(d), _ArtSkyX.xyz), dot(ddx(d), _ArtSkyY.xyz), dot(ddx(d), _ArtSkyZ.xyz));
                float3 qy = float3(dot(ddy(d), _ArtSkyX.xyz), dot(ddy(d), _ArtSkyY.xyz), dot(ddy(d), _ArtSkyZ.xyz));

                // The sky as a flat sheet that keeps every shape true (a Mercator map lying on its side).
                float lam = atan2(q.y, q.x);
                float up = clamp(q.z, -0.9995, 0.9995);
                float mu = 0.5 * log((1 + up) / (1 - up));
                float round2 = max(q.x * q.x + q.y * q.y, 1e-6);
                float2 dlam = float2(q.x * qx.y - q.y * qx.x, q.x * qy.y - q.y * qy.x) / round2;   // across the screen, and down it
                float2 dmu = float2(qx.z, qy.z) / (1 - up * up);

                // Along the flow (x) and across it (y), and how fast the flow runs here.
                // The wind climbs a little as it goes, so around the flow's pole it winds inward instead of closing in rings.
                float tilt = _ArtSkyTilt.x;
                float2 flow = float2(lam + tilt * mu, mu - tilt * lam);
                float2 run = float2(1, -tilt);
                float light = 0, warm = 0, heart = 0, heartWarm = 0;
                float nearRel = 9, nearAway = 1;
                float3 nearStar = float3(1, 0, 0);
                int count = (int)_ArtWhirlCount;
                for (int k = 0; k < ART_WHIRLS; k++)
                {
                    if (k >= count) break;
                    float4 w = _ArtWhirl[k];
                    float a = (lam - w.x) * 0.5, b = (mu - w.y) * 0.5;
                    float e = exp(-2 * abs(b)), side = b >= 0 ? 1 : -1;
                    float s2, c2; sincos(2 * a, s2, c2);
                    float re = 1 - e * c2, im = -e * s2;
                    float size2 = re * re + im * im + 1e-9;
                    float far = abs(b) + 0.5 * log(size2);
                    float turn = side * (atan2(im, re) - a) - (side > 0 ? 0 : PI);
                    flow += float2(w.z * turn + w.w * far, w.w * turn - w.z * far);
                    float2 cot = float2(2 * e * s2, -side * (1 - e * e)) / size2;
                    run += 0.5 * float2(w.w * cot.x + w.z * cot.y, w.w * cot.y - w.z * cot.x);

                    float4 star = _ArtStar[k];
                    // Farther off than four times its glow a star gives this point nothing, so most of them need no more than this.
                    float wideMost = abs(star.w) * 1.25;
                    if (star.w != 0 && 2 - 2 * dot(d, star.xyz) < 16 * wideMost * wideMost)
                    {
                        float4 look = _ArtStarLook[k];
                        float away = acos(clamp(dot(d, star.xyz), -1, 1));
                        // A star that is looked at kindles: wider, brighter, warmer.
                        float seen = _ArtGaze.w * smoothstep(0.24, 0.06, acos(clamp(dot(star.xyz, i.own), -1, 1)));
                        float wide = abs(star.w) * (1 + 0.07 * sin(_ArtTime * (0.45 + 0.35 * frac(look.w * 7.7)) + look.w * 40)) * (1 + 0.16 * seen);
                        float glow = exp(-pow(away / (wide * 0.62), 2));
                        light += look.y * glow * (1 + 0.45 * seen);
                        warm = max(warm, look.x * exp(-pow(away / (wide * 0.78), 2)));
                        float core = look.z > 0 ? smoothstep(look.z, look.z * 0.55, away) : 0;
                        heartWarm = core > heart ? look.x : heartWarm;
                        heart = max(heart, core);
                        float rel = away / wide;
                        if (star.w > 0 && rel < nearRel) { nearRel = rel; nearAway = away; nearStar = star.xyz; }
                    }
                }

                float period = _ArtSkyTune.x;
                float2 uv = float2(flow.x / period + _ArtTime * _ArtSkyTune.y, flow.y / (period * 0.5));
                float2 ux = float2(run.x * dlam.x - run.y * dmu.x, run.x * dmu.x + run.y * dlam.x) / float2(period, period * 0.5);
                float2 uy = float2(run.x * dlam.y - run.y * dmu.y, run.x * dmu.y + run.y * dlam.y) / float2(period, period * 0.5);
                float speed = max(length(run), 1e-4);
                float level = sqrt(1 - up * up);
                // Strokes shrink where the flow runs fast. Larger ones may take over only near the pole: a larger
                // stroke sheet lines up across the one seam there, but not across the cuts behind the whirls.
                float coarsest = -min(2.0, max(0.0, (mu - _ArtSkyTilt.y) * 3.0));
                ArtDab dab = ArtDabs(uv, ux, uy, clamp(log2(level / speed), coarsest, 3));

                // Close around a star the strokes are his rings of short dashes, laid over the flowing ones. They
                // keep one size from the star's heart to the edge of its glow: sixteen repeats of the sheet around
                // the star, of which a ring nearer in uses fewer.
                float3 east = normalize(cross(float3(0, 1, 0), nearStar) + float3(1e-5, 0, 0));
                float3 north = cross(nearStar, east);
                float around = atan2(dot(d, north), dot(d, east));
                float2 dAround = float2(ddx(around), ddy(around));
                dAround -= TWO_PI * round(dAround / TWO_PI);
                float out_ = log(max(nearAway, 1e-4));
                float2 ringUv = float2(around * (16 / TWO_PI), out_ * (16 / PI));
                float2 ringX = float2(dAround.x * (16 / TWO_PI), ddx(out_) * (16 / PI));
                float2 ringY = float2(dAround.y * (16 / TWO_PI), ddy(out_) * (16 / PI));
                float ringed = smoothstep(1.05, 0.55, nearRel);
                if (ringed > 0)
                {
                    ArtDab ring = ArtDabs(ringUv, ringX, ringY, clamp(log2(nearAway / 0.88), -4, 0));
                    float over = smoothstep(0.42, 0.58, ringed + (ring.thick - dab.thick) * 0.45);
                    dab.thick = lerp(dab.thick, ring.thick, over);
                    dab.slope = lerp(dab.slope, ring.slope, over);
                    dab.id = over > 0.5 ? ring.id : dab.id;
                }

                // Which blue: bands of light and dark that lie along the flow and travel with it, a pale band low
                // in the east, darker overhead, and each stroke a little off its neighbors.
                float rise = asin(clamp(d.y, -1, 1));
                light += 0.33 + 0.15 * sin(TWO_PI * uv.y + 1.0) + 0.10 * sin(TWO_PI * (2 * uv.y + uv.x) + 2.0);
                light -= 0.12 * saturate((rise - 0.5) / 0.6);
                float south = atan2(-d.z, d.x);                                   // 0 east, rising toward the south
                float bandAt = _ArtSkyBand.x + _ArtSkyBand.y * smoothstep(0.08, 0.75, south);
                float band = exp(-pow((rise - bandAt) / _ArtSkyBand.z, 2)) * smoothstep(-2.4, -0.9, south) * smoothstep(2.6, 1.3, south);
                light += _ArtSkyBand.w * band;
                float one = dab.id - 0.5, two = frac(dab.id * 7.31) - 0.5;
                light += one * 0.56;

                float3 c = Ramp8(_ArtSkyCool, light);
                float3 gold = Ramp8(_ArtSkyWarm, 0.16 + warm * 0.58 + one * 0.34);
                c = lerp(c, gold, saturate(warm * 1.5) * (0.72 + 0.28 * step(-0.22, two)));
                // Here and there a stroke of green or of violet, as he mixed on the canvas.
                c = lerp(c, c.grb * float3(0.86, 1.04, 0.90), step(0.38, two) * 0.55 * saturate(light * 1.6 - 0.3));
                c = lerp(c, c * float3(1.08, 0.86, 1.10), step(two, -0.40) * 0.5);

                // The heart of a star: cream, or gold for the yellow ones.
                float3 heartColor = lerp(_ArtSkyCool[7].rgb * 1.08, lerp(_ArtSkyWarm[6].rgb, _ArtSkyWarm[7].rgb, saturate(0.5 + one)), saturate(heartWarm * 1.3));
                c = lerp(c, heartColor, heart);

                // The moon: a pale disc with a golden crescent on its lower left.
                float3 moonAcross = normalize(cross(float3(0, 1, 0), _ArtMoon.xyz));
                float3 moonUp = cross(_ArtMoon.xyz, moonAcross);
                float2 m = float2(dot(d, moonAcross), dot(d, moonUp)) / max(_ArtMoon.w, 1e-4);
                float disc = smoothstep(1.0, 0.94, length(m)) * step(0, dot(d, _ArtMoon.xyz));
                float crescent = disc * smoothstep(0.74, 0.80, length(m - float2(0.42, 0.34)));
                c = lerp(c, lerp(_ArtSkyWarm[5].rgb, _ArtSkyWarm[6].rgb, 0.3) * (0.98 + one * 0.16) + 0.04, disc);
                c = lerp(c, lerp(_ArtSkyWarm[7].rgb, _ArtSkyWarm[6].rgb, saturate(0.5 + one * 1.6)), crescent);

                // Thick paint catches the moon on the side that faces it; thin paint lets the canvas through.
                float2 along = float2(run.x, -run.y) / speed, across = float2(run.y, run.x) / speed;
                float2 toMoon = float2(_ArtSkyTune.z, 0);
                float3 mq = float3(dot(_ArtMoon.xyz, _ArtSkyX.xyz), dot(_ArtMoon.xyz, _ArtSkyY.xyz), dot(_ArtMoon.xyz, _ArtSkyZ.xyz));
                float turnTo = atan2(mq.y, mq.x) - lam;
                turnTo -= TWO_PI * floor(turnTo / TWO_PI + 0.5);
                float mz = clamp(mq.z, -0.9995, 0.9995);
                float2 lit = normalize(float2(turnTo, 0.5 * log((1 + mz) / (1 - mz)) - mu) + 1e-5);
                float facing = -(dab.slope.x * dot(along, lit) + dab.slope.y * dot(across, lit));
                c *= 1 + _ArtSkyTune.z * facing * (0.4 + 0.6 * dab.thick);
                c *= 0.90 + 0.16 * dab.thick;
                c = lerp(_ArtCanvas.rgb, c, lerp(1, smoothstep(0.02, 0.10, dab.thick), _ArtSkyTune.w));

                // Under the land's edge the sky is only the dark the land sits on.
                c *= lerp(0.42, 1, smoothstep(-0.30, 0.0, d.y));
                return half4(c, 1);
            }
            ENDHLSL
        }
    }
}
