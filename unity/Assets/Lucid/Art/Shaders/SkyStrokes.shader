Shader "Lucid/Art/SkyStrokes"
{
    // Strokes of sky that hang in the air (StarryHeaven.cs lays them). Each is a piece of a curve and slides along it, out of
    // nothing at one end and into nothing at the other, so the whole streams without a script.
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

            float4 _ArtHeaven;                       // where the sky is hung from, and how far it has come out
            float4 _ArtGaze;                         // where the eyes rest (a direction), and how settled they are

            struct A
            {
                float3 from : POSITION; float3 bend : NORMAL; float4 to : TANGENT;
                float4 on : TEXCOORD0;               // across -1 to 1, along 0 to 1, half its width in meters, how much of the curve it covers
                float4 paint : TEXCOORD1;            // its color, and how much of a star's gold it has
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };
            struct V
            {
                float4 pos : SV_POSITION; float4 paint : TEXCOORD0; float4 on : TEXCOORD1; float3 along : TEXCOORD2; float3 side : TEXCOORD3; float3 way : TEXCOORD4;
                UNITY_VERTEX_OUTPUT_STEREO
            };

            V Vert(A v)
            {
                V o; UNITY_SETUP_INSTANCE_ID(v); ZERO_INITIALIZE(V, o); UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);
                float moves = step(0, v.to.w), own = ArtHash(dot(v.from, float3(0.013, 0.071, 0.037)));
                float t = frac(_ArtTime * lerp(0.030, 0.046, own) + v.to.w);
                float size = lerp(1, smoothstep(0, 0.20, t) * smoothstep(1, 0.80, t), moves) * _ArtHeaven.w;
                float k = lerp(0.5, t * (1 - v.on.w) + v.on.w * 0.5, moves) + (v.on.y - 0.5) * v.on.w * lerp(0.35, 1, size);
                float3 a = lerp(v.from, v.bend, k), b = lerp(v.bend, v.to.xyz, k), p = lerp(a, b, k);
                float3 along = normalize(b - a + 1e-5), way = normalize(p), side = normalize(cross(along, way));
                float round_ = 2 * v.on.y - 1;
                float wide = v.on.z * size * lerp(0.30, 1, sqrt(saturate(1 - round_ * round_)));
                // Thick paint: its middle stands out toward the eye.
                p += side * (v.on.x * wide) - way * (wide * 0.55 * (1 - abs(v.on.x)));
                // The place it belongs to may be turned.
                p = TransformObjectToWorldDir(p, false); way = TransformObjectToWorldDir(way); along = TransformObjectToWorldDir(along); side = TransformObjectToWorldDir(side);
                float seen = _ArtGaze.w * smoothstep(0.22, 0.05, acos(clamp(dot(way, _ArtGaze.xyz), -1, 1)));
                o.paint = float4(v.paint.rgb * (1 + v.paint.w * (0.06 * sin(_ArtTime * (0.6 + own) + own * 40) + 0.42 * seen)), own);
                o.on = float4(v.on.x, k * 3 + own * 17, v.on.y, size);
                o.along = along; o.side = side; o.way = way;
                o.pos = TransformWorldToHClip(_ArtHeaven.xyz + p);
                return o;
            }

            half4 Frag(V i) : SV_Target
            {
                UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(i);
                clip(i.on.w - 0.02);
                // Bristles: the same sheet of paint as everywhere, drawn out along the stroke.
                float2 uv = float2(i.on.y * 0.35, i.on.x * 0.11 + i.paint.w * 9);
                ArtDab dab = ArtDabAt(uv, ddx(uv), ddy(uv));
                // Ragged ends.
                clip(0.985 + 0.10 * dab.thick - abs(2 * i.on.z - 1) - 0.06 * abs(i.on.x));
                float3 n = normalize(-i.way + i.side * (i.on.x * 0.75 + dab.slope.y * 0.5) + i.along * dab.slope.x * 0.25);
                float lit = dot(n, _ArtMoonDir.xyz) - dot(-normalize(i.way), _ArtMoonDir.xyz);
                float3 c = i.paint.rgb * (0.93 + 0.14 * dab.thick) * (1 + 0.42 * clamp(lit, -0.7, 0.7));
                c *= 1 - 0.16 * smoothstep(0.72, 1, abs(i.on.x));
                return half4(c, 1);
            }
            ENDHLSL
        }
    }
}
