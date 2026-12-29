// One shader for the whole mall. The lighting is already baked into every vertex, so it is very cheap on Quest.
Shader "Roarilla/Mall"
{
    Properties
    {
        _MainTex ("Texture", 2D) = "white" {}
        _Mode ("Mode (0 lit, 2 beam, 3 unlit, 4 dead film screen, 5 working film screen, 6 flickering tube, 7 dust, 8-9 neon, 10-11 neon haze, 12 snow)", Float) = 0
        _Bright ("Brightness", Float) = 1.5
        _FogColor ("Fog colour", Color) = (0.070, 0.092, 0.125, 1)
        _FogAmount ("Fog amount", Float) = 0.017
        [HideInInspector] _Src ("Src", Float) = 1
        [HideInInspector] _Dst ("Dst", Float) = 0
        [HideInInspector] _ZW ("ZWrite", Float) = 1
        [HideInInspector] _Cull ("Cull", Float) = 2
        [HideInInspector] _Off ("Offset", Float) = 0
    }
    SubShader
    {
        Tags { "RenderPipeline" = "UniversalPipeline" "RenderType" = "Opaque" "Queue" = "Geometry" }

        HLSLINCLUDE
        #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
        TEXTURE2D(_MainTex); SAMPLER(sampler_MainTex);
        CBUFFER_START(UnityPerMaterial)
            float4 _MainTex_ST;
            float4 _FogColor;
            float _Mode, _Bright, _FogAmount, _Src, _Dst, _ZW, _Cull, _Off;
        CBUFFER_END
        float _RoarillaDim;          // 0 = flickering tubes fully on, 1 = off
        float _RoarillaSignDim;      // same, for the broken neon signs
        float4 _RoarillaCine;        // Cinema 6: x = how far the lights are out, y and z = how bright the projectors in theaters 1 and 4 are
        float4 _RoarillaTorchPos;    // w = strength
        float4 _RoarillaTorchDir;
        ENDHLSL

        Pass
        {
            Name "Mall"
            Tags { "LightMode" = "UniversalForward" }
            Blend [_Src] [_Dst]
            ZWrite [_ZW]
            Cull [_Cull]
            Offset [_Off], [_Off]

            HLSLPROGRAM
            #pragma target 3.5
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_instancing
            #pragma shader_feature_local_fragment _CLIP

            struct A { float4 pos : POSITION; float3 n : NORMAL; float4 light : COLOR; float2 uv : TEXCOORD0; float4 tint : TEXCOORD1; UNITY_VERTEX_INPUT_INSTANCE_ID };
            struct V { float4 pos : SV_POSITION; float2 uv : TEXCOORD0; float4 tint : TEXCOORD1; float4 light : TEXCOORD2; float3 w : TEXCOORD3; float3 n : TEXCOORD4; UNITY_VERTEX_OUTPUT_STEREO };

            V vert(A i)
            {
                V o = (V)0;
                UNITY_SETUP_INSTANCE_ID(i);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);
                o.w = TransformObjectToWorld(i.pos.xyz);
                if (_Mode > 11.5)
                {   // snow: tint = size, speed, phase, sway
                    float lo = 12.2, H = 18.0, k = frac((o.w.y - lo) / H - _Time.y * i.tint.y / H);
                    float3 c = float3(o.w.x + sin(_Time.y * 0.7 + i.tint.z) * i.tint.w, lo + k * H, o.w.z + cos(_Time.y * 0.55 + i.tint.z * 1.7) * i.tint.w);
                    o.w = c + UNITY_MATRIX_V[0].xyz * ((i.uv.x - 0.5) * i.tint.x) + UNITY_MATRIX_V[1].xyz * ((i.uv.y - 0.5) * i.tint.x);
                    o.pos = TransformWorldToHClip(o.w); o.uv = i.uv; o.tint = float4(1, 1, 1, saturate(k * 24.0) * saturate((1.0 - k) * 6.0)); return o;
                }
                o.pos = TransformWorldToHClip(o.w);
                o.n = TransformObjectToWorldNormal(i.n);
                o.uv = i.uv;
                o.tint = float4(i.tint.rgb * i.tint.rgb, i.tint.a);
                o.light = i.light * i.light * 2.0;
                return o;
            }

            half4 frag(V i) : SV_Target
            {
                UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(i);
                float4 m = SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, i.uv);
                #if defined(_CLIP)
                clip(m.a - 0.5);
                #endif

                if (_Mode > 11.5) return half4(0.62, 0.72, 0.88, m.a * i.tint.a * 0.85);
                if (_Mode > 7.5)
                {
                    float g = i.tint.a * ((_Mode > 8.5 && _Mode < 9.5) || _Mode > 10.5 ? 1.0 - _RoarillaSignDim : 1.0), q = distance(i.w, GetCameraPositionWS()) * _FogAmount, clear = exp(-q * sqrt(q) * 0.6);
                    if (_Mode > 9.5) return half4(i.tint.rgb * (m.r * g * clear), 1);
                    float core = saturate(dot(normalize(i.n), normalize(GetCameraPositionWS() - i.w))); core *= core;
                    return half4(lerp(_FogColor.rgb, lerp(i.tint.rgb, lerp(i.tint.rgb, float3(1, 1, 1), 0.72) * 1.5, core) * g + 0.03, clear), 1);
                }
                if (_Mode > 6.5) return half4(i.light.rgb * 0.5, m.a * i.light.a * 0.5);
                if (_Mode > 2.5 && _Mode < 3.5) return half4(m.rgb * _Bright, m.a);
                if (_Mode > 1.5 && _Mode < 2.5)
                {
                    float e = smoothstep(0.0, 0.35, i.uv.x) * smoothstep(1.0, 0.65, i.uv.x) * i.uv.y;
                    return half4(sqrt(i.tint.rgb) * i.tint.a * e * 0.25, 1);
                }

                float on = 1.0 - _RoarillaDim, haze = 1.0, power = 1.0, lamp = 1.0;
                if (i.w.x < -44.35)
                {   // inside Cinema 6: the lights can go out up here, and nothing works underground
                    bool up = i.w.y > -4.5; power = up ? 1.0 - _RoarillaCine.x * 0.994 : lerp(0.60, 1.0, smoothstep(-9.0, -4.5, i.w.y)); lamp = up ? 1.0 - _RoarillaCine.x : 1.0; haze = up ? lerp(0.03, 0.55, lamp) : 0.06;
                    if (abs(i.w.z) > 12.2 && i.w.x > -80.6) on = i.w.z < 0.0 ? _RoarillaCine.y : _RoarillaCine.z;
                }
                float3 paint = m.rgb * i.tint.rgb;
                float3 lit = i.light.rgb * power + float3(0.86, 1.0, 0.9) * (i.light.a * on * lamp);

                float3 d = i.w - _RoarillaTorchPos.xyz;
                float len = max(length(d), 0.001); d /= len;
                float cone = smoothstep(0.84, 0.97, dot(d, _RoarillaTorchDir.xyz)) * _RoarillaTorchPos.w;
                lit += float3(1.0, 0.93, 0.78) * (cone * saturate(dot(normalize(i.n), -d) * 0.8 + 0.2) * 5.0 / (1.0 + len * len * 0.16));

                float3 c;
                if (_Mode > 3.5 && _Mode < 5.5)
                {   // film screen: old cloth with a picture you can only just make out, unless the projector stutters on
                    float film = _Mode > 4.5 ? (i.w.z < 0.0 ? _RoarillaCine.y : _RoarillaCine.z) : 0.0;
                    c = i.tint.rgb * lit * (_Bright * 0.075) + m.rgb * (0.024 + 0.62 * film * film) + float3(0.010, 0.012, 0.015) * film;
                }
                else c = paint * lit * _Bright + i.tint.rgb * (i.tint.a * (_Mode > 5.5 ? on : 1.0) * lamp);
                float f = distance(i.w, GetCameraPositionWS()) * _FogAmount;
                c = lerp(_FogColor.rgb * haze, c, exp(-f * sqrt(f)));
                return half4(c, m.a);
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
            #pragma shader_feature_local_fragment _CLIP
            struct A { float4 pos : POSITION; float2 uv : TEXCOORD0; UNITY_VERTEX_INPUT_INSTANCE_ID };
            struct V { float4 pos : SV_POSITION; float2 uv : TEXCOORD0; UNITY_VERTEX_OUTPUT_STEREO };
            V vert(A i) { V o = (V)0; UNITY_SETUP_INSTANCE_ID(i); UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o); o.pos = TransformObjectToHClip(i.pos.xyz); o.uv = i.uv; return o; }
            half4 frag(V i) : SV_Target
            {
                UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(i);
                #if defined(_CLIP)
                clip(SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, i.uv).a - 0.5);
                #endif
                return i.pos.z;
            }
            ENDHLSL
        }
    }
}
