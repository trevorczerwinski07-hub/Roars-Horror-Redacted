// The crawler: bloodless skin with pores and light bleeding through it, wet eyes and teeth, cloth, and hair that shines along its strands.
// Lit by your headlamp and a trace of cold light, like the wrecked cinema around her.
Shader "Roarilla/Monster"
{
    Properties
    {
        _MainTex ("Detail", 2D) = "gray" {}
        [Toggle(_HAIR)] _Hair ("Hair", Float) = 0
        _Room ("Light in the room, when the power is on", Color) = (0, 0, 0, 1)
        _Cold ("Cold light", Color) = (0.030, 0.040, 0.052, 1)
        [HideInInspector] _Cull ("Cull", Float) = 2
    }
    SubShader
    {
        Tags { "RenderPipeline" = "UniversalPipeline" "RenderType" = "Opaque" "Queue" = "Geometry" }

        HLSLINCLUDE
        #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
        TEXTURE2D(_MainTex); SAMPLER(sampler_MainTex);
        CBUFFER_START(UnityPerMaterial)
            float4 _MainTex_ST;
            float4 _Cold, _Room;
            float _Hair, _Cull;
        CBUFFER_END
        float4 _RoarillaTorchPos, _RoarillaTorchDir, _RoarillaCine;
        ENDHLSL

        Pass
        {
            Name "Monster"
            Tags { "LightMode" = "UniversalForward" }
            Cull [_Cull]

            HLSLPROGRAM
            #pragma target 3.5
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_instancing
            #pragma shader_feature_local_fragment _HAIR

            struct A { float4 pos : POSITION; float3 n : NORMAL; float2 uv : TEXCOORD0; float4 tint : TEXCOORD1; UNITY_VERTEX_INPUT_INSTANCE_ID };
            struct V { float4 pos : SV_POSITION; float2 uv : TEXCOORD0; float4 tint : TEXCOORD1; float3 w : TEXCOORD2; float3 n : TEXCOORD3; UNITY_VERTEX_OUTPUT_STEREO };

            V vert(A i)
            {
                V o = (V)0;
                UNITY_SETUP_INSTANCE_ID(i);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);
                o.w = TransformObjectToWorld(i.pos.xyz); o.pos = TransformWorldToHClip(o.w); o.n = TransformObjectToWorldNormal(i.n);
                o.uv = i.uv; o.tint = float4(i.tint.rgb * i.tint.rgb, i.tint.a); return o;
            }

            float Torch(float3 w, out float3 toLight)
            {
                float3 d = w - _RoarillaTorchPos.xyz; float len = max(length(d), 0.001); d /= len; toLight = -d;
                float t = smoothstep(0.84, 0.97, dot(d, _RoarillaTorchDir.xyz)) * _RoarillaTorchPos.w * 5.0 / (1.0 + len * len * 0.16);
                return t / (1.0 + t * 0.30);   // so her face does not burn out to white up close
            }

            half4 frag(V i) : SV_Target
            {
                UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(i);
                float4 m = SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, i.uv);
                float3 n = normalize(i.n), v = normalize(GetCameraPositionWS() - i.w), l; float t = Torch(i.w, l); float3 warm = float3(1.0, 0.93, 0.78) * t, c;
                #if defined(_HAIR)
                    clip(m.a - 0.45);
                    if (dot(n, v) < 0.0) n = -n;
                    float3 al = i.tint.rgb * m.rgb * 1.6, along = normalize(float3(0.25 * sin(i.uv.x * 40.0), -1.0, 0.25 * cos(i.uv.x * 33.0))); along = normalize(along - n * dot(along, n) + 0.0001);
                    float3 h = normalize(l + v); float th = dot(along, h), s = sqrt(max(0.0, 1.0 - th * th));
                    c = al * warm * saturate(dot(n, l) * 0.6 + 0.4) + warm * 0.020 * pow(s, 60.0) * m.r + al * _Cold.rgb * 1.5; float gloss = 0.05, tight = 20.0;
                #else
                    float id = floor(i.tint.a); float3 al = i.tint.rgb, bleed = 0.0; float gloss = 0.18, tight = 22.0, wrap = 0.25;
                    if (id < 0.5)
                    {   // skin: tiny bumps from the height in the texture, fading out before they shimmer
                        al *= m.rgb * 1.35; float2 ux = ddx(i.uv), uy = ddy(i.uv); float3 px = ddx(i.w), py = ddy(i.w); float keep = saturate(1.0 - max(length(ux), length(uy)) * 180.0);
                        if (keep > 0.0) { float hx = SAMPLE_TEXTURE2D_LOD(_MainTex, sampler_MainTex, i.uv + ux, 0).a - m.a, hy = SAMPLE_TEXTURE2D_LOD(_MainTex, sampler_MainTex, i.uv + uy, 0).a - m.a; float3 a = cross(py, n), b = cross(n, px); float det = dot(px, a); n = normalize(abs(det) * n - sign(det) * (hx * a + hy * b) * (0.0009 * keep)); }
                        gloss = (0.16 + 0.20 * m.a) * saturate(dot(al, float3(0.33, 0.34, 0.33)) * 14.0); tight = 26.0; wrap = 0.35;
                    }
                    else if (id < 1.5) { al *= 0.55 + 0.6 * m.a; gloss = 0.03; tight = 8.0; }
                    else if (id < 2.5) { gloss = 0.25 + 1.15 * saturate(dot(al, float3(0.33, 0.34, 0.33)) * 5.0); tight = 240.0; wrap = 0.5; }
                    else if (id < 3.5) { gloss = 0.7; tight = 70.0; wrap = 0.5; }
                    else { gloss = 0.35; tight = 45.0; }
                    float nl = dot(n, l), nv = saturate(dot(n, v)); if (id < 0.5) bleed = float3(0.27, 0.045, 0.03) * clamp(0.35 - abs(nl - 0.05), 0.0, 0.35);
                    float3 h = normalize(l + v); float edge = 0.04 + 0.96 * pow(1.0 - saturate(dot(h, v)), 5.0);
                    c = al * warm * (saturate((nl + wrap) / (1.0 + wrap)) + bleed) + warm * gloss * pow(saturate(dot(n, h)), tight) * (tight + 2.0) * 0.035 * max(nl, 0.0) * (edge * 6.0 + 0.25);
                    c += al * _Cold.rgb * 1.5 * (0.35 + 0.65 * (n.y * 0.5 + 0.5)) + al * _Cold.rgb * 3.0 * pow(1.0 - nv, 3.0);
                    // a pinprick of light in each eye, so you can find them in the dark
                    if (id > 1.5 && id < 2.5) c += float3(0.9, 1.0, 0.95) * smoothstep(0.9965, 0.9985, dot(n, normalize(v + float3(0.12, 0.30, 0.0)))) * 0.12;
                #endif
                // upstairs: warm lamps out in the lobby, in front of the counter. Gone when the power is
                float3 room = _Room.rgb * (1.0 - _RoarillaCine.x); float key = saturate(dot(n, normalize(float3(-0.15, 0.55, -0.80))) * 0.75 + 0.25);
                c += al * room * (0.30 + 0.25 * n.y + 0.75 * key) + room * gloss * 0.10 * pow(saturate(dot(n, normalize(v + float3(-0.15, 0.55, -0.80)))), tight * 0.6) * (tight * 0.05 + 0.4);
                float f = distance(i.w, GetCameraPositionWS()) * 0.017; c = lerp(float3(0.008, 0.011, 0.015), c, exp(-f * sqrt(f)));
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
            Cull [_Cull]
            HLSLPROGRAM
            #pragma target 3.5
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_instancing
            #pragma shader_feature_local_fragment _HAIR
            struct A { float4 pos : POSITION; float2 uv : TEXCOORD0; UNITY_VERTEX_INPUT_INSTANCE_ID };
            struct V { float4 pos : SV_POSITION; float2 uv : TEXCOORD0; UNITY_VERTEX_OUTPUT_STEREO };
            V vert(A i) { V o = (V)0; UNITY_SETUP_INSTANCE_ID(i); UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o); o.pos = TransformObjectToHClip(i.pos.xyz); o.uv = i.uv; return o; }
            half4 frag(V i) : SV_Target
            {
                UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(i);
                #if defined(_HAIR)
                clip(SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, i.uv).a - 0.45);
                #endif
                return i.pos.z;
            }
            ENDHLSL
        }
    }
}
