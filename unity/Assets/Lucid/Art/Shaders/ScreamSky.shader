Shader "Lucid/Art/ScreamSky"
{
    // The sky of The Scream, all the way round. Long bands of red, orange and buff that rise and fall together and close
    // over the head in a slow whirl. Strokes lie along the bands. The sheet of strokes goes around the sky a whole number
    // of times at every size it is used, so there is no seam.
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

            float4 _MunchBand[28];
            #include "MunchSky.hlsl"
            float4 _ArtGaze;

            struct A { float4 v : POSITION; UNITY_VERTEX_INPUT_INSTANCE_ID };
            struct V { float4 pos : SV_POSITION; float3 dir : TEXCOORD0; UNITY_VERTEX_OUTPUT_STEREO };

            V Vert(A v)
            {
                V o; UNITY_SETUP_INSTANCE_ID(v); ZERO_INITIALIZE(V, o); UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);
                o.dir = v.v.xyz;
                o.pos = TransformWorldToHClip(GetCameraPositionWS() + TransformObjectToWorldDir(v.v.xyz) * (_ProjectionParams.z * 0.9));
                return o;
            }

            float Swing(float az, float mu) { return (MunchCalm(az, mu) + MunchBent(az, mu)) * MunchEven(mu); }

            float3 Band(float k)
            {
                k = clamp(k, 0, 26.999);
                int i = (int)k;
                return lerp(_MunchBand[i].rgb, _MunchBand[i + 1].rgb, smoothstep(0.30, 0.70, k - i));
            }

            half4 Frag(V i) : SV_Target
            {
                UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(i);
                float3 d = normalize(i.dir);
                float up = clamp(d.y, -0.9995, 0.9995);
                // 0 in the middle of the picture, growing to the right.
                float az = atan2(d.z, -d.x);
                float mu = 0.5 * log((1 + up) / (1 - up));
                float across = mu + Swing(az, mu);

                float2 dAz = float2(ddx(az), ddy(az));
                dAz -= TWO_PI * round(dAz / TWO_PI);
                float2 dAc = float2(ddx(across), ddy(across));
                const float Times = 8;                              // repeats of the sheet around the sky
                float2 uv = float2(az * (Times / TWO_PI) + _ArtTime * 0.004, across * (Times / PI));
                float2 ux = float2(dAz.x * (Times / TWO_PI), dAc.x * (Times / PI));
                float2 uy = float2(dAz.y * (Times / TWO_PI), dAc.y * (Times / PI));
                float level = sqrt(max(1 - up * up, 1e-4));
                ArtDab dab = ArtDabs(uv, ux, uy, clamp(log2(level), -3, 0));
                float one = dab.id - 0.5, two = frac(dab.id * 7.31) - 0.5;

                // Fourteen bands from the hills to the canvas's top edge, then broader ones.
                float k = across < 0.60 ? across * (14.0 / 0.60) : 14 + (across - 0.60) * 6.2;
                float3 c = Band(max(k, 0) + one * 2.1);
                // Crayon over the paint: teal, a pale blue, a pink.
                float onCanvas = smoothstep(0.02, 0.10, across) * ArtWithin(dab);
                c = lerp(c, float3(0.075, 0.33, 0.27), step(two, -0.452) * onCanvas);
                c = lerp(c, float3(0.42, 0.44, 0.47), step(0.455, two) * onCanvas * step(across, 1.2));
                // Behind the person the day is nearly gone.
                float behind = smoothstep(0.9, 2.7, abs(az)) * smoothstep(1.6, 0.2, mu);
                c = lerp(c, c * float3(0.50, 0.46, 0.66) + float3(0.012, 0.010, 0.030), behind * 0.8);
                // Brightest low over the water.
                c *= 1 + 0.22 * exp(-mu * 5) * smoothstep(1.6, 0.2, abs(az));
                c = lerp(c, c * float3(1.35, 0.72, 0.58) + float3(0.05, 0, 0), _MunchCry.z * saturate(0.7 + two));

                // His paint is thin: a little light on its edges, and the bare board between.
                c *= 0.88 + 0.20 * dab.thick - 0.10 * dab.slope.y;
                float3 board = _ArtGround.rgb * lerp(0.92, 0.42, saturate(behind + smoothstep(0.9, 2.2, mu)));
                c = lerp(board, c, smoothstep(0.03, 0.14, dab.thick));
                c *= lerp(0.5, 1, smoothstep(-0.30, 0.0, d.y));
                return half4(c, 1);
            }
            ENDHLSL
        }
    }
}
