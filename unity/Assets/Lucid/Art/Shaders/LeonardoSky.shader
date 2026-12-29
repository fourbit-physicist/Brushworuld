Shader "Lucid/Art/LeonardoSky"
{
    // His air: palest at the edge of the world, where one looks through most of it, and bluer the higher one looks.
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
            #include "LeonardoInk.hlsl"
            #include "LeonardoLand.hlsl"
            TEXTURE2D(_LeoWriting); SAMPLER(sampler_LeoWriting);
            float4 _LeoWrote;                 // middle of the writing, around and up, and half its size, in radians
            float4 _LeoTurned;                // x: from 1, as he wrote it, to -1, as others read

            float4 _LeoAir[4];                // at the edge of the world, above it, high up, and the clouds
            struct A { float4 v : POSITION; UNITY_VERTEX_INPUT_INSTANCE_ID };
            struct V { float4 pos : SV_POSITION; float3 dir : TEXCOORD0; UNITY_VERTEX_OUTPUT_STEREO };

            V Vert(A v)
            {
                V o; UNITY_SETUP_INSTANCE_ID(v); ZERO_INITIALIZE(V, o); UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);
                o.dir = v.v.xyz;
                o.pos = TransformWorldToHClip(GetCameraPositionWS() + normalize(v.v.xyz) * (_ProjectionParams.z * 0.9));
                return o;
            }

            float Hash3(float3 p) { p = frac(p * 0.3183099 + 0.1); p *= 17; return frac(p.x * p.y * p.z * (p.x + p.y + p.z)); }
            float Noise3(float3 p)
            {
                float3 i = floor(p), f = frac(p);
                f = f * f * (3 - 2 * f);
                return lerp(lerp(lerp(Hash3(i), Hash3(i + float3(1, 0, 0)), f.x), lerp(Hash3(i + float3(0, 1, 0)), Hash3(i + float3(1, 1, 0)), f.x), f.y),
                    lerp(lerp(Hash3(i + float3(0, 0, 1)), Hash3(i + float3(1, 0, 1)), f.x), lerp(Hash3(i + float3(0, 1, 1)), Hash3(i + 1), f.x), f.y), f.z);
            }

            half4 Frag(V i) : SV_Target
            {
                UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(i);
                float3 d = normalize(i.dir);
                float up = saturate(d.y);
                float3 c = lerp(_LeoAir[0].rgb, _LeoAir[1].rgb, smoothstep(0.0, 0.20, up));
                c = lerp(c, _LeoAir[2].rgb, smoothstep(0.10, 0.85, up));
                float3 p = d / (0.25 + up) * float3(1.6, 2.6, 1.6) + float3(_ArtTime * 0.004, 0, 0);
                float cloud = 0, high = 0.5;
                [unroll] for (int k = 0; k < 5; k++) { cloud += Noise3(p) * high; p = p * 2.03 + 7.1; high *= 0.5; }
                float some = smoothstep(0.50, 0.78, cloud) * smoothstep(0.02, 0.16, up) * smoothstep(1.0, 0.45, up);
                c = lerp(c, _LeoAir[3].rgb * (0.86 + 0.22 * cloud), some * 0.62);
                float sun = saturate(dot(d, _ArtMoonDir.xyz));
                c += _ArtMoonColor.rgb * (0.10 * pow(sun, 6) + 0.30 * pow(sun, 80));
                c *= lerp(0.55, 1, smoothstep(-0.25, 0.0, d.y));
                if (_LeoInkTune.x > 0.5)
                {
                    float2 at = float2(atan2(d.x, d.z), asin(clamp(d.y, -1, 1)));
                    float3 sheet = LeoSheet(at);
                    // Color comes up out of the land into the sky.
                    float colored = smoothstep(0, 0.35, _LeoInk.w * 0.0011 - max(d.y, 0) - 0.25 + 0.05 * sin(at.x * 7 + sin(at.x * 3)));
                    c = lerp(sheet, c, colored);
                    float2 q = (at - _LeoWrote.xy) / max(_LeoWrote.zw, 1e-3);
                    float turned = _LeoTurned.x;
                    q.x /= abs(turned) < 0.03 ? 0.03 : turned;
                    float wrote = SAMPLE_TEXTURE2D_LOD(_LeoWriting, sampler_LeoWriting, q * 0.5 + 0.5, 0).r;
                    wrote *= step(max(abs(q.x), abs(q.y)), 1) * _LeoTurned.y;
                    c = lerp(c, _LeoLine[1].rgb, wrote * lerp(0.9, 0.35, colored));
                }
                return half4(LeoPaintedSky(LeoAged(LeoGlazed(c, d, 1, 1)), d), 1);
            }
            ENDHLSL
        }
    }
}
