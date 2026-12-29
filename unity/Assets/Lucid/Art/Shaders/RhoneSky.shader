Shader "Lucid/Art/RhoneSky"
{
    // The sky over the Rhône: level strokes of blue-green, with blocks of upright ones among them, palest over the bend of
    // the river. The stars hang before it and are not here. The strokes go around a whole number of times: there is no seam.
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

            float4 _RhoneSky[6];              // from the deepest to the palest
            float4 _RhoneTune;                // y, z: the way the canvas looks

            struct A { float4 v : POSITION; UNITY_VERTEX_INPUT_INSTANCE_ID };
            struct V { float4 pos : SV_POSITION; float3 dir : TEXCOORD0; UNITY_VERTEX_OUTPUT_STEREO };

            V Vert(A v)
            {
                V o; UNITY_SETUP_INSTANCE_ID(v); ZERO_INITIALIZE(V, o); UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);
                o.dir = TransformObjectToWorldDir(v.v.xyz);
                o.pos = TransformWorldToHClip(GetCameraPositionWS() + o.dir * (_ProjectionParams.z * 0.9));
                return o;
            }

            float3 Blue(float t)
            {
                t = saturate(t) * 5;
                int i = (int)min(floor(t), 4);
                return lerp(_RhoneSky[i].rgb, _RhoneSky[i + 1].rgb, smoothstep(0.2, 0.8, t - i));
            }

            half4 Frag(V i) : SV_Target
            {
                UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(i);
                float3 d = normalize(i.dir);
                float up = clamp(d.y, -0.9995, 0.9995);
                float az = atan2(d.x * _RhoneTune.z - d.z * _RhoneTune.y, dot(d.xz, _RhoneTune.yz));
                float mu = 0.5 * log((1 + up) / (1 - up));
                float2 dAz = float2(ddx(az), ddy(az));
                dAz -= TWO_PI * round(dAz / TWO_PI);
                float2 dMu = float2(ddx(mu), ddy(mu));
                const float Times = 14;
                float level = sqrt(max(1 - up * up, 1e-4)), fine = clamp(log2(level) + 1, -3, 1);
                float a = Times * 0.5 / TWO_PI, b = Times / TWO_PI, bow = 0.05 * sin(5 * az + 3 * mu);
                ArtDab flat_ = ArtDabs(float2(az * a, (mu + bow) * b), float2(dAz.x * a, dMu.x * b), float2(dAz.y * a, dMu.y * b), fine);
                ArtDab tall = ArtDabs(float2(mu * a, az * b), float2(dMu.x * a, dAz.x * b), float2(dMu.y * a, dAz.y * b), fine);
                // More of the upright ones low down and to the sides.
                float which = sin(9 * az + 2.3 * sin(4 * mu)) * sin(11 * mu + 3 * sin(3 * az)) + (tall.thick - flat_.thick) * 0.5 - 0.25;
                float w = smoothstep(-0.08, 0.08, which);
                ArtDab dab;
                dab.thick = lerp(flat_.thick, tall.thick, w); dab.slope = lerp(flat_.slope, tall.slope, w); dab.id = w > 0.5 ? tall.id : flat_.id;
                float one = dab.id - 0.5, two = frac(dab.id * 7.31) - 0.5;

                float rise = asin(up);
                float light = 0.36 + 0.24 * exp(-pow((az - 0.06) / 0.42, 2) - pow((rise - 0.17) / 0.15, 2)) + 0.07 * exp(-pow(rise / 0.10, 2));
                light -= 0.12 * smoothstep(0.5, 1.4, rise) + 0.06 * smoothstep(0.7, 2.4, abs(az));
                light += 0.06 * sin(4 * az + 2.2 * mu) + one * 0.44;
                float3 c = Blue(light);
                c = lerp(c, c * float3(0.75, 1.18, 0.92), step(0.34, two) * 0.7);
                c *= 0.86 + 0.22 * dab.thick - 0.10 * dab.slope.y;
                c *= lerp(0.4, 1, smoothstep(-0.30, 0.0, d.y));
                return half4(c, 1);
            }
            ENDHLSL
        }
    }
}
