Shader "Lucid/Art/HouseSky"
{
    // The blue over the Yellow House, laid on as he laid it: short strokes upright in one patch and level in the next. Behind
    // whoever looks at the canvas stands what lights it, a sun of sulfur with its own rings of paint.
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

            float4 _HouseBlue[6];           // from the deepest to the palest

            struct A { float4 v : POSITION; UNITY_VERTEX_INPUT_INSTANCE_ID };
            struct V { float4 pos : SV_POSITION; float3 dir : TEXCOORD0; float3 own : TEXCOORD7; UNITY_VERTEX_OUTPUT_STEREO };

            V Vert(A v)
            {
                V o; UNITY_SETUP_INSTANCE_ID(v); ZERO_INITIALIZE(V, o); UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);
                o.dir = v.v.xyz;
                // The sky is laid out in the place's own directions, and the place may be turned.
                o.own = TransformWorldToObjectDir(_ArtMoonDir.xyz, false);
                o.pos = TransformWorldToHClip(GetCameraPositionWS() + TransformObjectToWorldDir(v.v.xyz) * (_ProjectionParams.z * 0.9));
                return o;
            }

            float3 Blue(float t)
            {
                t = saturate(t) * 5;
                int i = (int)min(floor(t), 4);
                return lerp(_HouseBlue[i].rgb, _HouseBlue[i + 1].rgb, smoothstep(0.2, 0.8, t - i));
            }

            half4 Frag(V i) : SV_Target
            {
                UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(i);
                float3 d = normalize(i.dir);
                float up = clamp(d.y, -0.9995, 0.9995);
                float az = atan2(d.x, d.z);
                float mu = 0.5 * log((1 + up) / (1 - up));
                float2 dAz = float2(ddx(az), ddy(az));
                dAz -= TWO_PI * round(dAz / TWO_PI);
                float2 dMu = float2(ddx(mu), ddy(mu));
                const float Times = 14;
                float a = Times / TWO_PI, b = a * 0.5;
                float level = sqrt(max(1 - up * up, 1e-4));
                float fine = clamp(log2(level) + 1, -3, 1);
                // Along a stroke is up and down in one, around in the other.
                ArtDab tall = ArtDabs(float2(mu * b, az * a), float2(dMu.x * b, dAz.x * a), float2(dMu.y * b, dAz.y * a), fine);
                ArtDab flat_ = ArtDabs(float2(az * a, mu * a * 2), float2(dAz.x * a, dMu.x * a * 2), float2(dAz.y * a, dMu.y * a * 2), fine);
                float patch_ = sin(9 * d.x + 4 * sin(5 * d.z)) + sin(8 * d.z - 5 * d.y) + sin(11 * d.y + 6 * d.x);
                float over = smoothstep(0.42, 0.58, 0.40 + patch_ * 0.35 + (flat_.thick - tall.thick) * 0.45);
                ArtDab dab;
                dab.thick = lerp(tall.thick, flat_.thick, over);
                dab.slope = lerp(tall.slope, flat_.slope.yx, over);
                dab.id = over > 0.5 ? flat_.id : tall.id;
                float one = dab.id - 0.5, two = frac(dab.id * 7.31) - 0.5;

                float rise = asin(up), off = acos(clamp(dot(d, i.own), -1, 1));
                float light = 0.30 + 0.20 * exp(-pow(max(rise, 0) / 0.20, 2)) - 0.14 * smoothstep(0.35, 1.2, rise) + one * 0.34;
                light += 0.55 * exp(-off * off / 0.10) + 0.22 * exp(-off * off / 0.6);
                float3 c = Blue(light);
                c = lerp(c, c.rbg * float3(0.7, 1.05, 1.0), step(0.40, two) * 0.35);

                // Rings of sulfur and pale green around the sun, and the sun itself.
                float ringed = saturate(exp(-off * off / 0.030) * 1.5 + one * 0.7 - 0.12);
                c = lerp(c, lerp(float3(0.62, 0.74, 0.40), float3(0.95, 0.80, 0.24), saturate(ringed * 1.2 + two * 0.5)), smoothstep(0.35, 0.6, ringed));
                float disc = smoothstep(0.094, 0.088, off + one * 0.006);
                c = lerp(c, float3(1.06, 0.98, 0.52) * (0.96 + 0.16 * one), disc);

                c *= 0.88 + 0.20 * dab.thick - 0.10 * dab.slope.y;
                return half4(c, 1);
            }
            ENDHLSL
        }
    }
}
