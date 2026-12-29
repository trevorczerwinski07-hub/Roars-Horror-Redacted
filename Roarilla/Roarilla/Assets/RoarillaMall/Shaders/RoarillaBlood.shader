// Blood creeping in from the corners of your view. _RoarillaBlood: x = how much, y = blackout, z = heartbeat 0 to 1.
Shader "Roarilla/Blood"
{
    Properties
    {
        _MainTex ("Blood (r = how soon it appears, g = how thick)", 2D) = "black" {}
        _See ("How solid it is: 0 = invisible, 1 = solid", Range(0, 1)) = 0.24
    }
    SubShader
    {
        Tags { "RenderPipeline" = "UniversalPipeline" "RenderType" = "Transparent" "Queue" = "Overlay" }
        Pass
        {
            Name "Blood"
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
            TEXTURE2D(_MainTex); SAMPLER(sampler_MainTex);
            CBUFFER_START(UnityPerMaterial)
                float4 _MainTex_ST; float _See;
            CBUFFER_END
            float4 _RoarillaBlood;

            struct A { float4 pos : POSITION; float2 uv : TEXCOORD0; UNITY_VERTEX_INPUT_INSTANCE_ID };
            struct V { float4 pos : SV_POSITION; float2 q : TEXCOORD0; UNITY_VERTEX_OUTPUT_STEREO };
            V vert(A i)
            {
                V o = (V)0; UNITY_SETUP_INSTANCE_ID(i); UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);
                float2 n = i.uv * 2.0 - 1.0; o.pos = float4(n, UNITY_NEAR_CLIP_VALUE, 1.0);
                // work in angles, not pixels, so both eyes in a headset see the same picture in the same place
                float4x4 P = UNITY_MATRIX_P; float2 t = float2((n.x + P._m02) / P._m00, (n.y + P._m12) / P._m11), wide = float2((1.0 + abs(P._m02)) / abs(P._m00), (1.0 + abs(P._m12)) / abs(P._m11));
                o.q = t / wide; return o;
            }
            half4 frag(V i) : SV_Target
            {
                UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(i);
                float level = _RoarillaBlood.x * (0.94 + 0.10 * _RoarillaBlood.z); float2 uv = i.q * 0.5 + 0.5; float4 m = SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, uv);
                float line0 = 1.0 - level * 0.80, cover = smoothstep(line0, line0 + 0.055, m.r), deep = smoothstep(line0 + 0.02, line0 + 0.42, m.r);
                // wet edge: catches a little light where it is thickest
                float2 e = float2(0.0022, 0.0); float gx = SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, uv + e.xy).g - m.g, gy = SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, uv + e.yx).g - m.g; float shine = pow(saturate(0.5 + (gy - gx) * 5.0), 6.0) * 0.10;
                float3 c = lerp(float3(0.115, 0.0015, 0.0015), float3(0.035, 0.0005, 0.0006), saturate(deep * 0.75 + m.g * 0.35)) + shine * float3(0.45, 0.06, 0.05) * cover;
                float r = saturate(dot(i.q, i.q) * 0.62), haze = r * r * saturate(level) * 0.45, a = max(cover * (_See * (0.62 + 0.38 * deep)), haze * _See); c = lerp(float3(0.035, 0.0, 0.0), c, saturate(cover * 1.5));
                a = max(a, _RoarillaBlood.y); c *= 1.0 - _RoarillaBlood.y; return half4(c, a);
            }
            ENDHLSL
        }
    }
}
