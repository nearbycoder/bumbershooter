// Placeholder so the scaffold renders. Owner: world agent (see docs/DESIGN.md, vertex colour convention).
Shader "Bumber/Toon"
{
    Properties { _KeyA ("Key A", Color) = (1,.4,.5,1) _KeyB ("Key B", Color) = (.4,.8,.5,1) _KeyC ("Key C", Color) = (.3,.5,.9,1) }
    SubShader
    {
        Tags { "RenderPipeline" = "UniversalPipeline" "RenderType" = "Opaque" }
        Pass
        {
            Tags { "LightMode" = "UniversalForward" }
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_instancing
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            CBUFFER_START(UnityPerMaterial) half4 _KeyA, _KeyB, _KeyC; CBUFFER_END
            struct A { float4 p : POSITION; float3 n : NORMAL; half4 c : COLOR; UNITY_VERTEX_INPUT_INSTANCE_ID };
            struct V { float4 p : SV_POSITION; half3 n : TEXCOORD0; half4 c : COLOR; };
            V vert (A i) { UNITY_SETUP_INSTANCE_ID(i); V o; o.p = TransformObjectToHClip(i.p.xyz); o.n = TransformObjectToWorldNormal(i.n); o.c = i.c; return o; }
            half4 frag (V i) : SV_Target { half l = dot(normalize(i.n), normalize(half3(.4,.8,-.3))) * .4 + .6; return half4(i.c.rgb * l, 1); }
            ENDHLSL
        }
    }
}
