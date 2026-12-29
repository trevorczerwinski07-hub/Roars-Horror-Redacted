// Covers the whole view with darkness and television static. _RoarillaFear: x = darkness, y = static, z = how close she is, w = blackout.
Shader "Roarilla/Fear"
{
    SubShader
    {
        Tags { "RenderPipeline" = "UniversalPipeline" "RenderType" = "Transparent" "Queue" = "Overlay" }
        Pass
        {
            Name "Fear"
            Tags { "LightMode" = "UniversalForward" }
            Blend SrcAlpha OneMinusSrcAlpha
            ZTest Always
            ZWrite Off
            Cull Off

            HLSLPROGRAM
            #pragma target 3.5
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_instancing
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            float4 _RoarillaFear;

            struct A { float4 pos : POSITION; float2 uv : TEXCOORD0; UNITY_VERTEX_INPUT_INSTANCE_ID };
            struct V { float4 pos : SV_POSITION; float2 uv : TEXCOORD0; UNITY_VERTEX_OUTPUT_STEREO };
            V vert(A i)
            {   // ignores where the card is and stretches it over the view
                V o = (V)0; UNITY_SETUP_INSTANCE_ID(i); UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);
                float2 n = i.uv * 2.0 - 1.0; o.pos = float4(n, UNITY_NEAR_CLIP_VALUE, 1.0);
                // in angles, so both eyes in a headset get the same grain in the same place
                float4x4 P = UNITY_MATRIX_P; o.uv = float2((n.x + P._m02) / P._m00 * abs(P._m00) / (1.0 + abs(P._m02)), (n.y + P._m12) / P._m11 * abs(P._m11) / (1.0 + abs(P._m12))) * 0.5 + 0.5; return o;
            }
            float Rand(float2 p) { float3 q = frac(p.xyx * 0.1031); q += dot(q, q.yzx + 33.33); return frac((q.x + q.y) * q.z); }

            half4 frag(V i) : SV_Target
            {
                UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(i);
                // new grain 18 times a second, in specks and short dashes
                float tick = floor(_Time.y * 18.0), seed = frac(tick * 0.0731) * 311.0; float2 px = i.uv * float2(460.0, 430.0);
                float n = Rand(floor(px) + seed), dash = Rand(floor(px * float2(0.16, 1.0)) + seed * 1.7), grain = n * 0.72 + step(0.93, dash) * 0.55;
                // a slow band rolling up, like a badly tuned set
                float roll = frac(i.uv.y - _Time.y * 0.11), band = smoothstep(0.0, 0.05, roll) * smoothstep(0.22, 0.06, roll);
                float2 d = i.uv - 0.5; float edge = saturate(dot(d, d) * 2.6);
                float st = saturate(_RoarillaFear.y * (0.65 + 0.7 * band + 0.7 * edge)), dark = saturate(_RoarillaFear.x * (0.55 + 1.1 * edge) + _RoarillaFear.w);
                float a = 1.0 - (1.0 - dark) * (1.0 - st * 0.75); float3 c = grain * grain * float3(0.50, 0.53, 0.56) * (st * 0.75) / max(a, 0.001) * (1.0 - _RoarillaFear.w * 0.85);
                return half4(c, a);
            }
            ENDHLSL
        }
    }
}
