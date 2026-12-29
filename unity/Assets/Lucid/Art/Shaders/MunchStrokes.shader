Shader "Lucid/Art/MunchStrokes"
{
    // The red sky of The Scream as strokes in the air (ScreamHeaven.cs lays them). Each belongs to one of his bands and runs
    // along it, so when the bands swing the strokes swing, and when the scream comes the whole sky bends and draws nearer.
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "Queue"="Geometry+40" "RenderType"="Opaque" }
        Pass
        {
            Tags { "LightMode"="UniversalForward" }
            ZWrite On
            Cull Off
            HLSLPROGRAM
            #pragma target 4.5
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma multi_compile_instancing
            #include "ArtPaint.hlsl"
            #include "MunchSky.hlsl"

            float4 _ArtHeaven;                       // where the sky is hung from, and how far it has come out
            float4 _MunchLow;                        // toward the hillside (x, z), and the sine of how high the land stands across the water and there

            struct A
            {
                float3 from : POSITION;              // around, which band, half its length (radians)
                float3 bend : NORMAL;                // how far off, its own number, how far it slides
                float4 to : TANGENT;                 // w: where in its way it begins
                float4 on : TEXCOORD0;               // across -1 to 1, along 0 to 1, half its width (radians)
                float4 paint : TEXCOORD1;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };
            struct V
            {
                float4 pos : SV_POSITION; float4 paint : TEXCOORD0; float4 on : TEXCOORD1; float3 along : TEXCOORD2; float3 side : TEXCOORD3; float3 way : TEXCOORD4;
                UNITY_VERTEX_OUTPUT_STEREO
            };

            // Where along its band: the same place the dome gives that band.
            float3 Toward(float az, float across)
            {
                float mu = across;
                [unroll] for (int i = 0; i < 3; i++) mu = across - MunchCalm(az, mu) * MunchEven(mu);
                mu -= MunchBent(az, mu) * MunchEven(mu);
                float level = 1 / cosh(mu);
                return float3(-cos(az) * level, tanh(mu), sin(az) * level);
            }

            V Vert(A v)
            {
                V o; UNITY_SETUP_INSTANCE_ID(v); ZERO_INITIALIZE(V, o); UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);
                float own = v.bend.y, t = frac(_ArtTime * lerp(0.016, 0.026, own) + v.to.w);
                float size = smoothstep(0, 0.18, t) * smoothstep(1, 0.82, t) * _ArtHeaven.w;
                float az = v.from.x + (0.5 - t) * v.bend.z, half_ = v.from.z * lerp(0.35, 1, size);
                float here = az + (v.on.y * 2 - 1) * half_;
                float3 way = Toward(here, v.from.y), along = normalize(Toward(here + 0.02, v.from.y) - way);
                float3 side = normalize(cross(along, way));
                // The whole stroke is as far off as its middle is, so that it stays one stroke.
                float3 mid = Toward(az, v.from.y);
                float deep = v.bend.x * (1 - _MunchCry.x * 0.20 * (0.5 + 0.5 * sin(4 * az + 7 * v.from.y - 2.6 * _MunchCry.y)));
                // Low over the land it is behind the land.
                float2 flat_ = normalize(mid.xz + 1e-5);
                float land = lerp(_MunchLow.z, _MunchLow.w, smoothstep(-0.20, 0.45, dot(flat_, _MunchLow.xy)));
                deep = max(deep, 1 / lerp(1.0 / 2400, 1.0 / 48, smoothstep(land, land + 0.24, mid.y)));
                float round_ = 2 * v.on.y - 1;
                float wide = v.on.z * deep * size * lerp(0.30, 1, sqrt(saturate(1 - round_ * round_)));
                // Thick paint: its middle stands out toward the eye.
                float3 p = way * deep + side * (v.on.x * wide) - way * (wide * 0.55 * (1 - abs(v.on.x)));
                // It turns with its place, as the dome behind it does.
                p = TransformObjectToWorldDir(p, false); way = TransformObjectToWorldDir(way); along = TransformObjectToWorldDir(along); side = TransformObjectToWorldDir(side);
                o.paint = float4(v.paint.rgb, own);
                o.on = float4(v.on.x, v.on.y * half_ * 9 + own * 17, v.on.y, size);
                o.along = along; o.side = side; o.way = way;
                o.pos = TransformWorldToHClip(_ArtHeaven.xyz + p);
                return o;
            }

            half4 Frag(V i) : SV_Target
            {
                UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(i);
                clip(i.on.w - 0.02);
                float2 uv = float2(i.on.y * 0.35, i.on.x * 0.11 + i.paint.w * 9);
                ArtDab dab = ArtDabAt(uv, ddx(uv), ddy(uv));
                // Ragged ends, and the bare board where the crayon skipped.
                clip(0.985 + 0.10 * dab.thick - abs(2 * i.on.z - 1) - 0.06 * abs(i.on.x));
                float3 n = normalize(-i.way + i.side * (i.on.x * 0.75 + dab.slope.y * 0.5) + i.along * dab.slope.x * 0.25);
                float lit = dot(n, _ArtMoonDir.xyz) - dot(-normalize(i.way), _ArtMoonDir.xyz);
                float3 c = i.paint.rgb * (0.90 + 0.18 * dab.thick) * (1 + 0.36 * clamp(lit, -0.7, 0.7));
                c *= 1 - 0.18 * smoothstep(0.70, 1, abs(i.on.x));
                c = lerp(c, c * float3(1.35, 0.72, 0.58) + float3(0.05, 0, 0), _MunchCry.z * saturate(0.2 + i.paint.w));
                return half4(c, 1);
            }
            ENDHLSL
        }
    }
}
