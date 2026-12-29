Shader "Lucid/Art/LikenessEdge"
{
    // Where Lisa ends, he let her go over into the air: a few millimeters of the same paint, thinner and thinner. The veil too.
    Properties
    {
        _BaseMap ("What each part of her wears", 2D) = "gray" {}
    }
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "Queue"="Transparent" "RenderType"="Transparent" }
        Pass
        {
            Name "LikenessEdge"
            Tags { "LightMode"="UniversalForward" }
            Cull Off
            ZWrite Off
            Blend SrcAlpha OneMinusSrcAlpha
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

            struct A { float4 v : POSITION; float2 uv : TEXCOORD0; float2 panel : TEXCOORD1; float4 kind : TEXCOORD2; UNITY_VERTEX_INPUT_INSTANCE_ID };
            // kind: how much it goes with her head; how much of it there is
            struct V { float4 pos : SV_POSITION; float3 w : TEXCOORD0; float2 uv : TEXCOORD1; float2 panel : TEXCOORD2; float4 kind : TEXCOORD3; UNITY_VERTEX_OUTPUT_STEREO };

            float3 Turned(float3 p, float4 q) { return p + 2 * cross(q.xyz, cross(q.xyz, p) + q.w * p); }

            V Vert(A v)
            {
                V o; UNITY_SETUP_INSTANCE_ID(v); ZERO_INITIALIZE(V, o); UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);
                float3 p = v.v.xyz;
                // She breathes: the breast comes forward by two millimeters, and what is above it rises by one.
                float2 from = (v.panel - float2(500, 860)) / float2(260, 190);
                p.z -= 0.0020 * _LisaLook.w * exp(-dot(from, from)) * (1 - v.kind.x);
                p.y += 0.0011 * _LisaLook.w * smoothstep(1050, 760, v.panel.y);
                p = lerp(p, _LisaNeck.xyz + Turned(p - _LisaNeck.xyz, _LisaTurn), v.kind.x);
                // Her shoulders come round with her, and her lap stays where it is.
                float round = _LisaSpine.w * smoothstep(1130, 760, v.panel.y), s = sin(round), c = cos(round);
                float2 off = p.xz - _LisaSpine.xz;
                p.xz = _LisaSpine.xz + float2(off.x * c + off.y * s, off.y * c - off.x * s);
                o.w = TransformObjectToWorld(p);
                o.pos = TransformWorldToHClip(o.w);
                o.uv = v.uv; o.panel = v.panel; o.kind = v.kind;
                return o;
            }

            half4 Frag(V i) : SV_Target
            {
                UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(i);
                float3 c = SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, i.uv).rgb;
                // It is for the painter's own view. From the side the strips would stand beside her like a second outline.
                float3 his = TransformObjectToWorldDir(float3(0, 0, 1)), look = normalize(i.w - GetCameraPositionWS());
                float before = smoothstep(0.988, 0.9985, dot(his, look));
                return half4(ArtWoken(ArtWithMist(c, i.w, GetCameraPositionWS()), i.w, 0.5), saturate(i.kind.y) * before);
            }
            ENDHLSL
        }
    }
}
