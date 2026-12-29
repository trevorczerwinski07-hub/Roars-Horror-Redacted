// Makes the cosmetics look like real materials: gold, knitted wool, leather, porcelain and so on.
// Reflections are faked with a few soft lights, so it stays cheap on Quest.
Shader "Roarilla/Cosmetic"
{
    Properties { _MainTex ("Material sheet", 2D) = "white" {} _Bright ("Brightness", Float) = 1 }
    SubShader
    {
        Tags { "RenderPipeline" = "UniversalPipeline" "RenderType" = "Opaque" "Queue" = "Geometry" }

        HLSLINCLUDE
        #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
        TEXTURE2D(_MainTex); SAMPLER(sampler_MainTex);
        CBUFFER_START(UnityPerMaterial)
            float4 _MainTex_ST;
            float _Bright;
        CBUFFER_END
        ENDHLSL

        Pass
        {
            Name "Cosmetic"
            Tags { "LightMode" = "UniversalForward" }
            HLSLPROGRAM
            #pragma target 3.5
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_instancing

            struct A { float4 pos : POSITION; float3 n : NORMAL; float4 light : COLOR; float2 uv : TEXCOORD0; float4 tint : TEXCOORD1; UNITY_VERTEX_INPUT_INSTANCE_ID };
            struct V { float4 pos : SV_POSITION; float2 uv : TEXCOORD0; float4 tint : TEXCOORD1; float3 w : TEXCOORD2; float3 n : TEXCOORD3; float light : TEXCOORD4; UNITY_VERTEX_OUTPUT_STEREO };

            V vert(A i)
            {
                V o = (V)0;
                UNITY_SETUP_INSTANCE_ID(i);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);
                o.w = TransformObjectToWorld(i.pos.xyz); o.pos = TransformWorldToHClip(o.w); o.n = TransformObjectToWorldNormal(i.n);
                o.uv = i.uv; o.tint = float4(i.tint.rgb * i.tint.rgb, i.tint.a); o.light = i.light.g * i.light.g * 2.0; return o;
            }

            // a dark room with warm lamps above, a pink sign on one side and a blue one on the other
            float3 Room(float3 r, float gloss)
            {
                float edge = lerp(0.45, 0.10, gloss);
                float3 c = lerp(float3(0.05, 0.05, 0.07), float3(0.55, 0.50, 0.45), smoothstep(-0.1, 1.0, r.y));
                c += float3(2.6, 2.4, 2.1) * smoothstep(0.86 - edge, 0.86 + edge * 0.4, dot(r, float3(0.36, 0.86, 0.36)));
                c += float3(1.5, 1.4, 1.3) * smoothstep(0.90 - edge, 0.90 + edge * 0.4, dot(r, float3(-0.64, 0.58, 0.50)));
                c += float3(1.0, 0.18, 0.55) * smoothstep(0.30 + edge, 0.0, abs(r.y - 0.12)) * smoothstep(0.25, 0.9, r.x) * 0.8;
                c += float3(0.12, 0.60, 1.0) * smoothstep(0.30 + edge, 0.0, abs(r.y - 0.12)) * smoothstep(0.25, 0.9, -r.x) * 0.8;
                return c;
            }

            half4 frag(V i) : SV_Target
            {
                UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(i);
                float id = floor(i.tint.a), glow = max(0.0, (frac(i.tint.a) - 0.02) / 0.24);
                float2 cell = float2(fmod(id, 4.0), floor(id * 0.25)), uv = (cell + 0.02 + frac(i.uv) * 0.96) * 0.25;
                float4 m = SAMPLE_TEXTURE2D_GRAD(_MainTex, sampler_MainTex, uv, ddx(i.uv) * 0.24, ddy(i.uv) * 0.24);
                float3 n = normalize(i.n), v = normalize(GetCameraPositionWS() - i.w), base = m.rgb * i.tint.rgb;
                float nv = saturate(dot(n, v)), gloss = m.a, metal = (id > 3.5 && id < 5.5) || (id > 11.5 && id < 12.5) ? 1.0 : 0.0, cloth = (id > 0.5 && id < 2.5) || (id > 12.5 && id < 13.5) ? 1.0 : 0.0;
                float shade = lerp(0.42, 1.0, n.y * 0.5 + 0.5) + 0.85 * saturate(dot(n, float3(0.36, 0.86, 0.36)));
                float rim = pow(1.0 - nv, 4.0);
                float3 c = base * shade * lerp(2.0, 0.42, metal) + base * cloth * rim * 2.2;
                float3 shine = lerp((0.045 + 0.55 * rim).xxx, base * (1.15 + 0.6 * rim), metal);
                c += Room(reflect(-v, n), gloss) * shine * gloss * lerp(2.0, 2.3, metal);
                c = c * i.light * _Bright + i.tint.rgb * glow * min(_Bright, 1.0);
                return half4(c, 1);
            }
            ENDHLSL
        }

        Pass
        {
            Name "DepthOnly"
            Tags { "LightMode" = "DepthOnly" }
            ZWrite On
            ColorMask R
            HLSLPROGRAM
            #pragma target 3.5
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_instancing
            struct A { float4 pos : POSITION; UNITY_VERTEX_INPUT_INSTANCE_ID };
            struct V { float4 pos : SV_POSITION; UNITY_VERTEX_OUTPUT_STEREO };
            V vert(A i) { V o = (V)0; UNITY_SETUP_INSTANCE_ID(i); UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o); o.pos = TransformObjectToHClip(i.pos.xyz); return o; }
            half4 frag(V i) : SV_Target { UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(i); return i.pos.z; }
            ENDHLSL
        }
    }
}
