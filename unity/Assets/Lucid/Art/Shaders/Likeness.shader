Shader "Lucid/Art/Likeness"
{
    // Lisa, in the paint of the panel itself. His light and shadow are in that paint already, so nothing lights her a second
    // time. What moves in her face is the paint: the iris goes along with whoever is there, the upper lid comes down with its
    // own brushwork, and the corners of the mouth sink a little while one looks straight at them.
    Properties
    {
        _BaseMap ("What each part of her wears", 2D) = "gray" {}
    }
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "Queue"="Geometry" "RenderType"="Opaque" }
        Pass
        {
            Name "Likeness"
            Tags { "LightMode"="UniversalForward" }
            Cull Back
            HLSLPROGRAM
            #pragma target 4.5
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma multi_compile_instancing
            #include "ArtPaint.hlsl"

            TEXTURE2D(_BaseMap); SAMPLER(sampler_BaseMap);
            CBUFFER_START(UnityPerMaterial)
            float4 _BaseMap_ST;
            CBUFFER_END
            float4 _LisaNeck;                 // what her head turns about, in her own frame
            float4 _LisaTurn;                 // how it is turned: a quaternion
            float4 _LisaSpine;                // what her shoulders turn about, and by how much
            float4 _LisaLook;                 // gaze across and down in panel units, how far the lids are shut, her breath
            float _LeoSmile;

            struct A { float4 v : POSITION; float3 n : NORMAL; float4 made : TEXCOORD3; float2 uv : TEXCOORD0; float2 panel : TEXCOORD1; float4 kind : TEXCOORD2; UNITY_VERTEX_INPUT_INSTANCE_ID };
            // kind: how much it goes with her head; behind her or not; how far in from the outline; panel units to the picture
            // made: how little of his paint is on it; hair; skin; and 1 for her closed skin, which has normals
            struct V { float4 pos : SV_POSITION; float3 w : TEXCOORD0; float2 uv : TEXCOORD1; float2 panel : TEXCOORD2; float4 kind : TEXCOORD3; float2 deep : TEXCOORD4; float3 n : TEXCOORD5; float4 made : TEXCOORD6; float3 own : TEXCOORD7; UNITY_VERTEX_OUTPUT_STEREO };

            float3 Turned(float3 p, float4 q) { return p + 2 * cross(q.xyz, cross(q.xyz, p) + q.w * p); }

            // Where a point of her is now: she breathes, her head turns, and her shoulders come round with it.
            float3 Moved(float3 p, A v)
            {
                // The breast comes forward by two millimeters, and what is above it rises by one.
                float2 from = (v.panel - float2(500, 860)) / float2(260, 190);
                p.z -= 0.0020 * _LisaLook.w * exp(-dot(from, from)) * (1 - v.kind.x);
                p.y += 0.0011 * _LisaLook.w * smoothstep(1050, 760, v.panel.y);
                p = lerp(p, _LisaNeck.xyz + Turned(p - _LisaNeck.xyz, _LisaTurn), v.kind.x);
                float round = _LisaSpine.w * smoothstep(1130, 760, v.panel.y), s = sin(round), c = cos(round);
                float2 off = p.xz - _LisaSpine.xz;
                p.xz = _LisaSpine.xz + float2(off.x * c + off.y * s, off.y * c - off.x * s);
                return p;
            }

            V Vert(A v)
            {
                V o; UNITY_SETUP_INSTANCE_ID(v); ZERO_INITIALIZE(V, o); UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);
                float3 p = v.v.xyz, his = normalize(p - float3(0, 1.62, 0));
                o.w = TransformObjectToWorld(Moved(p, v));
                o.pos = TransformWorldToHClip(o.w);
                o.uv = v.uv; o.panel = v.panel; o.kind = v.kind; o.made = v.made; o.own = p;
                o.n = TransformObjectToWorldDir(Moved(p + v.n * 0.01, v) - Moved(p, v));
                // How far from his own line of sight this is seen: along it his paint is whole, and nothing is put in its place.
                float3 way = normalize(o.w - TransformObjectToWorld(Moved(p - his * 0.05, v)));
                o.deep = float2(p.z, smoothstep(0.997, 0.950, dot(way, normalize(o.w - GetCameraPositionWS()))));
                return o;
            }

            float Clump(float2 p)
            {
                float2 i = floor(p), f = frac(p);
                f = f * f * (3 - 2 * f);
                #define CLUMP_AT(o) frac(sin(dot(i + o, float2(127.1, 311.7))) * 43758.5453)
                return lerp(lerp(CLUMP_AT(float2(0, 0)), CLUMP_AT(float2(1, 0)), f.x), lerp(CLUMP_AT(float2(0, 1)), CLUMP_AT(float2(1, 1)), f.x), f.y);
            }

            float Round(float2 p, float2 at, float2 wide) { p = (p - at) / wide; return exp(-dot(p, p)); }

            // Where on the panel the paint for this place comes from. a: outer and inner corner, where the lid's edge and the lower lid are.
            float2 Eyed(float2 p, float4 a, float2 iris)
            {
                float t = (p.x - a.x) / (a.y - a.x);
                if (t <= 0 || t >= 1) return p;
                float s = pow(4 * t * (1 - t), 0.75), base = 348;
                float top = lerp(base, a.z, s), low = lerp(base, a.w, s);
                float edge = lerp(top, low + 0.5, _LisaLook.z);
                float fold = top - 6.5 * s;
                if (_LisaLook.z > 0.01 && p.y > fold && p.y < edge)
                    // The lid that shows above the eye is drawn down over it, its dark edge with it.
                    return float2(p.x, lerp(fold, top + 1.2, saturate((p.y - fold) / max(edge - fold, 0.01))));
                float in_ = smoothstep(0, 1.6, p.y - top) * smoothstep(0, 1.4, low - p.y) * smoothstep(0, 0.12, t) * smoothstep(0, 0.12, 1 - t);
                float2 off = (p - iris - _LisaLook.xy) / float2(13, 14);
                return p - _LisaLook.xy * exp(-dot(off, off) * 0.7) * in_;
            }

            half4 Frag(V i) : SV_Target
            {
                UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(i);
                float2 p = i.panel, from = p;
                float2 toMap = i.kind.zw;
                if (i.kind.x > 0.5 && i.kind.y < 0.02 && p.x < 580 && p.x > 355)
                {
                    from = p.x < 447 ? Eyed(p, float4(377, 423, 339, 354), float2(404, 346)) : Eyed(p, float4(471, 531, 337.5, 354), float2(503.5, 345.5));
                    float sober = 1 - _LeoSmile;
                    from.y -= sober * (2.6 * (Round(p, float2(410, 463), float2(11, 9)) + Round(p, float2(490, 462), float2(12, 9)))
                        + 1.5 * (Round(p, float2(392, 430), float2(20, 26)) + Round(p, float2(515, 430), float2(24, 26)))
                        - 1.0 * Round(p, float2(447, 468), float2(16, 7)));
                    from.x += sober * 1.6 * (Round(p, float2(490, 462), float2(12, 10)) - Round(p, float2(410, 463), float2(11, 10)));
                }
                float2 uv = i.uv + (from - p) * toMap;
                float3 c = SAMPLE_TEXTURE2D_GRAD(_BaseMap, sampler_BaseMap, uv, ddx(i.uv), ddy(i.uv)).rgb;
                if (i.made.w > 0.5 && i.made.x > 0.002)
                {
                    // What he did not paint of her: her hair under the thin dark veil, her mantle and skirts, in his browns and his light.
                    float3 n = normalize(i.n), q = i.own - float3(0.006, 0, 1.97);
                    float lit = saturate(0.32 + 0.68 * dot(n, normalize(float3(-0.55, 0.62, -0.56)))), low = 0.5 + 0.5 * n.y;
                    float around = atan2(q.x, q.z) * 0.11 + 0.004 * sin(i.own.y * 34 + q.x * 30);
                    float strand = 0.45 * Clump(float2(around * 260, i.own.y * 7)) + 0.33 * Clump(float2(around * 700 + 0.8 * sin(i.own.y * 40), i.own.y * 14 + 9)) + 0.22 * Clump(float2(around * 1700, i.own.y * 30 + 4));
                    float weave = 0.6 * Clump(float2(i.own.x * 70 + i.own.z * 50, i.own.y * 9)) + 0.4 * Clump(float2(i.own.x * 260 - i.own.z * 220, i.own.y * 40));
                    float3 hair = float3(0.0400, 0.0165, 0.0062) * (0.35 + 1.25 * strand), cloth = float3(0.0235, 0.0130, 0.0078) * (0.78 + 0.44 * weave), skin = float3(0.34, 0.180, 0.055) * (0.30 + 0.75 * lit);
                    // Her silk sleeves, gathered in rings along the arm.
                    float along = (i.own.x < 0.02 && i.own.y > 1.16 ? i.own.z - 0.4 * i.own.x : i.own.x + 0.7 * i.own.z) * 130 + 2.2 * sin(i.own.y * 70 + i.own.z * 20), ring = 0.6 * Clump(float2(along, i.own.y * 18)) + 0.4 * Clump(float2(along * 2.3, i.own.y * 30 + 7));
                    float3 gold = lerp(float3(0.022, 0.0080, 0.0060), float3(0.205, 0.085, 0.017), ring * ring * ring * 1.6) * (0.30 + 0.90 * lit);
                    float3 made = lerp(lerp(cloth, hair, i.made.y) * (0.20 + 0.95 * lit * lit + 0.22 * low), lerp(skin, gold, i.made.y), i.made.z);
                    c = lerp(c, made, saturate(i.made.x * max(i.deep.y, smoothstep(0.90, 1.0, i.made.x))));
                }
                return half4(ArtWoken(ArtWithMist(c, i.w, GetCameraPositionWS()), i.w, 0.5), 1);
            }
            ENDHLSL
        }
    }
}
