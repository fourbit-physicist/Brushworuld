Shader "Lucid/Art/LeonardoFace"
{
    // Portrait.shader for Leonardo's people. He let edges go into smoke and drew no line around anything, so a face here only
    // turns a little darker toward its edge, and the skin under the jaw is in the shade of the head.
    // A face in the painter's own paint, standing in the light of the place. The paint keeps the light he gave it, and the
    // moon, the lamps and the open sky go over that, more gently than over a bare thing.
    Properties
    {
        [MainTexture] _BaseMap ("Paint", 2D) = "gray" {}
        [HideInInspector] _FaceSeed ("Seed", Float) = 0
        [HideInInspector] _FaceOwn ("Own light", Float) = 0
    }
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "Queue"="Geometry" "RenderType"="Opaque" }
        Pass
        {
            Name "Portrait"
            Tags { "LightMode"="UniversalForward" }
            Cull Back
            HLSLPROGRAM
            #pragma target 4.5
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma multi_compile_instancing
            #pragma multi_compile _ ART_LIGHT
            #include "ArtPaint.hlsl"

            TEXTURE2D(_BaseMap); SAMPLER(sampler_BaseMap);
            float _FaceSeed, _FaceOwn;

            struct A { float4 v : POSITION; float3 n : NORMAL; float2 uv : TEXCOORD0; UNITY_VERTEX_INPUT_INSTANCE_ID };
            struct V { float4 pos : SV_POSITION; float3 w : TEXCOORD0; float3 n : TEXCOORD1; float2 uv : TEXCOORD2; float shut : TEXCOORD3; UNITY_VERTEX_OUTPUT_STEREO };

            // How far the lids are down: a blink every few seconds, now and then two.
            float Shut()
            {
                float t = _ArtTime / 4.3 + _FaceSeed, k = floor(t), at = (t - k) * 4.3 - 0.4 - 3.0 * ArtHash(k + _FaceSeed);
                float once = saturate(1 - abs(at) / 0.11), again = saturate(1 - abs(at - 0.34) / 0.11) * step(ArtHash(k * 1.7 + _FaceSeed), 0.25);
                return smoothstep(0, 0.8, max(once, again));
            }

            V Vert(A v)
            {
                V o; UNITY_SETUP_INSTANCE_ID(v); ZERO_INITIALIZE(V, o); UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);
                o.w = ArtCried(TransformObjectToWorld(v.v.xyz));
                o.n = TransformObjectToWorldNormal(v.n);
                o.uv = v.uv;
                o.shut = Shut();
                o.pos = TransformWorldToHClip(o.w);
                return o;
            }

            half4 Frag(V i) : SV_Target
            {
                UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(i);
                float2 dx = ddx(i.uv), dy = ddy(i.uv), cell = floor(i.uv * float2(4, 3)), in_ = i.uv * float2(4, 3) - cell;
                // Every head has its eyes in the same place on the sheet. A lid comes down with the paint from above the eye.
                float side = abs(in_.x - 0.5) - 0.1164, across = side / 0.040, lash = 0;
                if (abs(across) < 1 && i.shut > 0.01)
                {
                    float round_ = sqrt(1 - across * across), top = 0.5190 + 0.026 * round_, low = 0.5190 - 0.022 * round_;
                    float lid = lerp(top, low, i.shut);
                    if (in_.y > lid && in_.y < top + 0.02)
                    {
                        float k = (in_.y - lid) / max(top + 0.02 - lid, 1e-3);
                        in_.y = lerp(top + 0.004, top + 0.02, k);
                    }
                    lash = saturate(1 - abs(in_.y - lid) / 0.0045) * i.shut * round_;
                }
                float3 paint = SAMPLE_TEXTURE2D_GRAD(_BaseMap, sampler_BaseMap, (cell + in_) / float2(4, 3), dx, dy).rgb;
                paint *= 1 - 0.62 * lash;

                float3 eye = GetCameraPositionWS(), look = eye - i.w;
                float far = max(length(look), 0.05);
                look /= far;
                float3 n = normalize(i.n);
                float toMoon = dot(n, _ArtMoonDir.xyz), seen = toMoon > -0.25 ? ArtMoonSeen(i.w, n, 0) : 0;
                float moon = saturate(toMoon * 0.75 + 0.25) * seen;
                float west = saturate(dot(n, dot(_ArtWest.xyz, _ArtWest.xyz) > 0.1 ? _ArtWest.xyz : float3(-0.72, 0.52, 0.46)));
                float open = ArtOpen(i.w, n, 0.3), sky = (n.y * 0.5 + 0.5) * open, warmth;
                float3 lamps = ArtLamps(i.w, n, warmth) * (0.35 + 0.65 * open);
                float3 shadow = lerp(lerp(float3(0.52, 0.62, 0.88), float3(0.66, 0.72, 0.90), west), _ArtDusk.rgb, _ArtDusk.w);
                float light = saturate(0.34 + 0.44 * moon + 0.16 * west + 0.20 * sky + 0.55 * saturate(warmth));
                // His lamplight is yellow paint, not a yellow lamp: a face there goes warm and stays a face.
                float3 c = paint * (0.35 + 0.85 * light) * (lerp(shadow, _ArtMoonColor.rgb * 1.18, moon) + _ArtAir.rgb * sky) * (0.50 + 0.50 * open);
                c += paint * lamps * 0.85;
                c = lerp(c, paint * (0.55 + 0.45 * light), _FaceOwn);
                // He models a face by letting it go slowly from light into shade, on the side away from the light.
                float3 from = normalize((dot(_ArtMoonDir.xyz, _ArtMoonDir.xyz) > 0.1 ? _ArtMoonDir.xyz : float3(-0.5, 0.6, 0.4)) + float3(0, 0.35, 0));
                c *= lerp(float3(0.74, 0.65, 0.60), 1.16, smoothstep(-0.40, 0.75, dot(n, from)));
                // Smoke, not a line.
                float edge = 1 - saturate(dot(n, look));
                c *= (1 - 0.20 * smoothstep(0.45, 1.0, edge)) * (1 - 0.24 * smoothstep(0.35, 0.95, -n.y));
                return half4(ArtWoken(ArtWithMist(c, i.w, eye), i.w, 0.5), 1);
            }
            ENDHLSL
        }
    }
}
