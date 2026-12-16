// Strings between the town and its umbrellas. Each end follows its own thing (_Canopy moves the upper ends); never thinner than a pixel, they only get fainter, also right in front of the lens.
Shader "Bumber/FinaleString"
{
    Properties { _Tint ("Colour, linear", Vector) = (.9,.8,.6,1) }
    SubShader
    {
        Tags { "RenderPipeline" = "UniversalPipeline" "RenderType" = "Transparent" "Queue" = "Transparent-60" }
        Pass
        {
            Tags { "LightMode" = "UniversalForward" }
            Blend SrcAlpha OneMinusSrcAlpha ZWrite Off Cull Off
            HLSLPROGRAM
            #pragma target 3.5
            #pragma vertex vert
            #pragma fragment frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Bumber.hlsl"
            CBUFFER_START(UnityPerMaterial) half4 _Tint; float4x4 _Canopy; CBUFFER_END
            struct A { float3 p : POSITION; float3 along : NORMAL; float4 k : TEXCOORD0; };      // k: side, half width, share of the canopy, bow
            struct V { float4 p : SV_POSITION; float3 ws : TEXCOORD0; half2 a : TEXCOORD1; };
            V vert (A i)
            {
                V o; float3 p = lerp(TransformObjectToWorld(i.p), mul(_Canopy, float4(i.p, 1)).xyz, i.k.z);
                p.xz += _BWind.xy * (i.k.w * (0.35 + 0.25 * sin(_BTime.x * 1.9 + i.p.x * 1.3 + i.p.z)));
                float3 to = p - _WorldSpaceCameraPos; float far = length(to), pixel = far * 1.3 / (_ScreenParams.y * UNITY_MATRIX_P._m11 * sign(UNITY_MATRIX_P._m11)), thin = min(i.k.y, far * 0.0028), w = max(thin, pixel);
                o.a = half2(saturate(thin / pixel) * smoothstep(1, 5, far), i.k.x); p += normalize(cross(to, TransformObjectToWorldDir(i.along))) * (i.k.x * w); o.ws = p; o.p = TransformWorldToHClip(p); return o;
            }
            half4 frag (V i) : SV_Target
            {
                half3 c = _Tint.rgb * (_AmbSky.rgb * 0.8h + _KeyLight.rgb * (0.35h + 0.35h * i.a.y)); return half4(BFog(c, i.ws), sqrt(i.a.x) * 0.95h);
            }
            ENDHLSL
        }
    }
}
