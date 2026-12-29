// Rounded boxes, outlines, soft glows and lettering for the touch screens. Edges stay sharp at any distance.
Shader "Roarilla/Screen"
{
    Properties { _Bright ("Brightness", Float) = 1 }
    SubShader
    {
        Tags { "RenderPipeline" = "UniversalPipeline" "RenderType" = "Transparent" "Queue" = "Transparent" }
        Pass
        {
            Name "Screen"
            Tags { "LightMode" = "UniversalForward" }
            Blend One OneMinusSrcAlpha
            ZWrite Off
            Cull Back
            Offset -1, -1
            HLSLPROGRAM
            #pragma target 3.5
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_instancing
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            CBUFFER_START(UnityPerMaterial)
                float _Bright;
            CBUFFER_END
            struct A { float4 pos : POSITION; float4 top : COLOR; float4 shape : TEXCOORD0; float4 style : TEXCOORD1; float4 low : TEXCOORD2; UNITY_VERTEX_INPUT_INSTANCE_ID };
            struct V { float4 pos : SV_POSITION; float4 shape : TEXCOORD0; float4 style : TEXCOORD1; float4 col : TEXCOORD2; UNITY_VERTEX_OUTPUT_STEREO };
            V vert(A i)
            {
                V o = (V)0; UNITY_SETUP_INSTANCE_ID(i); UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);
                o.pos = TransformObjectToHClip(i.pos.xyz); o.shape = i.shape; o.style = i.style;
                float4 c = lerp(i.low, i.top, saturate(i.shape.y / max(i.shape.w, 1e-3) * 0.5 + 0.5)); o.col = float4(c.rgb * c.rgb, c.a); return o;
            }
            half4 frag(V i) : SV_Target
            {
                UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(i);
                float2 q = abs(i.shape.xy) - i.shape.zw + i.style.x;
                float d = length(max(q, 0)) + min(max(q.x, q.y), 0) - i.style.x;
                if (i.style.z > 0) d = abs(d + i.style.z * 0.5) - i.style.z * 0.5;
                float aa = max(length(float2(ddx(d), ddy(d))), 1e-3), a = i.style.y > 0 ? 1.0 - smoothstep(-i.style.y, i.style.y, d) : saturate(0.5 - d / aa);
                a *= i.col.a; return half4(i.col.rgb * _Bright * a, a);
            }
            ENDHLSL
        }
    }
}
