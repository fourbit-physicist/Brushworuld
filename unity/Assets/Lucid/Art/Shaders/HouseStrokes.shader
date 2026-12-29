Shader "Lucid/Art/HouseStrokes"
{
    // The same blue as strokes that hang in the air (YellowHeaven.cs lays them), some upright and some level, and around the
    // sun in rings. Each creeps along its own length, wears out and is laid again, as heat stirs the air.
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

            struct A
            {
                float3 from : POSITION;              // toward its middle
                float3 bend : NORMAL;                // how far off, its own number, how much it bows
                float4 to : TANGENT;                 // the way it runs, and where in its life it begins
                float4 on : TEXCOORD0;               // across -1 to 1, along 0 to 1, half its width and half its length (radians)
                float4 paint : TEXCOORD1;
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
                float own = v.bend.y, t = frac(_ArtTime * lerp(0.018, 0.034, own) + v.to.w);
                float size = smoothstep(0, 0.16, t) * smoothstep(1, 0.84, t) * _ArtHeaven.w;
                float3 along = v.to.xyz, mid = v.from, side = normalize(cross(along, mid));
                float half_ = v.on.w * lerp(0.35, 1, size), round_ = 2 * v.on.y - 1;
                float at = (t - 0.5) * 0.6 * v.on.w + round_ * half_;
                float3 way = normalize(mid + along * at + side * (v.bend.z * (1 - round_ * round_) * half_));
                float deep = v.bend.x, wide = v.on.z * deep * size * lerp(0.34, 1, sqrt(saturate(1 - round_ * round_)));
                // Thick paint: its middle stands out toward the eye.
                float3 p = way * deep + side * (v.on.x * wide) - way * (wide * 0.6 * (1 - abs(v.on.x)));
                // The place it belongs to may be turned.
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
                clip(0.985 + 0.10 * dab.thick - abs(2 * i.on.z - 1) - 0.06 * abs(i.on.x));
                float3 n = normalize(-i.way + i.side * (i.on.x * 0.8 + dab.slope.y * 0.6) + i.along * dab.slope.x * 0.25);
                float lit = dot(n, _ArtMoonDir.xyz) - dot(-normalize(i.way), _ArtMoonDir.xyz);
                float3 c = i.paint.rgb * (0.90 + 0.18 * dab.thick) * (1 + 0.30 * clamp(lit, -0.7, 0.7));
                c *= 1 - 0.14 * smoothstep(0.70, 1, abs(i.on.x));
                return half4(c, 1);
            }
            ENDHLSL
        }
    }
}
