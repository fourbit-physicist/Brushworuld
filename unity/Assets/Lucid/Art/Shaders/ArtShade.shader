Shader "Lucid/Art/Shade"
{
    // Draws how far things are along one look, for ArtShade.cs: once, on arrival. Never seen by a camera.
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" }
        Pass
        {
            Name "Shade"
            Cull Off
            ZWrite On
            ZTest LEqual
            HLSLPROGRAM
            #pragma target 4.5
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            float4x4 _ArtShadeDraw;
            struct V { float4 pos : SV_POSITION; float far : TEXCOORD0; };

            V Vert(float4 v : POSITION)
            {
                V o;
                float3 at = mul(_ArtShadeDraw, float4(TransformObjectToWorld(v.xyz), 1)).xyz;
                #if UNITY_UV_STARTS_AT_TOP
                at.y = -at.y;
                #endif
                #if UNITY_REVERSED_Z
                o.pos = float4(at.xy, 1 - at.z, 1);
                #else
                o.pos = float4(at.xy, at.z * 2 - 1, 1);
                #endif
                o.far = at.z;
                return o;
            }

            float4 Frag(V i) : SV_Target { return i.far; }
            ENDHLSL
        }
    }
}
