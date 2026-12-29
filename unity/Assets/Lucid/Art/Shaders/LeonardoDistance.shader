Shader "Lucid/Art/LeonardoDistance"
{
    // The mountains at the end of Lisa's land: shapes that stand kilometers off, in the paint of the panel, and gone where he let
    // them go into the air. Their edges are his, soft, so they are laid over the sky and not cut out of it.
    Properties
    {
        _BaseMap ("The land of the panel", 2D) = "gray" {}
    }
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "Queue"="Transparent-200" "RenderType"="Transparent" }
        Pass
        {
            Name "Distance"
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
            #include "LeonardoLand.hlsl"

            struct A { float4 v : POSITION; UNITY_VERTEX_INPUT_INSTANCE_ID };
            struct V { float4 pos : SV_POSITION; float3 w : TEXCOORD0; UNITY_VERTEX_OUTPUT_STEREO };

            V Vert(A v)
            {
                V o; UNITY_SETUP_INSTANCE_ID(v); ZERO_INITIALIZE(V, o); UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);
                o.w = TransformObjectToWorld(v.v.xyz);
                o.pos = TransformWorldToHClip(o.w);
                return o;
            }

            half4 Frag(V i) : SV_Target
            {
                UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(i);
                float3 way = normalize(i.w - _LeoEasel.xyz);
                float2 at = LeoPanelAt(way);
                float lod = LeoLandLod(way);
                return half4(ArtWoken(LeoLandRow(at, 0, 880, lod), i.w, 0.5), LeoLandRow(at, 1360, 440, lod).g);
            }
            ENDHLSL
        }
    }
}
