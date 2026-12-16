// Writes impact rings into the ripple map (Water.cs): slope split into +x +z -x -z, so plain bytes can be added up.
Shader "Bumber/Ripple"
{
    SubShader
    {
        Tags { "RenderPipeline" = "UniversalPipeline" }
        Pass
        {
            Blend One One ZTest Always ZWrite Off Cull Off
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            struct A { float3 p : POSITION; float4 q : TEXCOORD0; float2 k : TEXCOORD1; };       // p.xy = 0..1 in the map, q = metres from the middle, front radius, packet width, k = strength, wave number
            struct V { float4 p : SV_POSITION; float4 q : TEXCOORD0; float2 k : TEXCOORD1; };
            V vert (A i)
            {
                V o; o.p = float4(i.p.xy * 2 - 1, 0.5, 1); o.q = i.q; o.k = i.k;
            #if UNITY_UV_STARTS_AT_TOP
                o.p.y = -o.p.y;
            #endif
                return o;
            }
            half4 frag (V i) : SV_Target
            {
                float r = length(i.q.xy), x = (r - i.q.z) / i.q.w; half2 s = i.q.xy / max(r, 1e-3) * (sin(x * i.k.y) * exp(-x * x * 2.2) * i.k.x * smoothstep(0, 0.12, r));
                return half4(max(s, 0), max(-s, 0));
            }
            ENDHLSL
        }
    }
}
