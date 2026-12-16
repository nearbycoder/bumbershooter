// Reeds, rushes, cattails: painted like Toon, bending with the gusts, lit through from behind.
Shader "Bumber/Foliage"
{
    SubShader
    {
        Tags { "RenderPipeline" = "UniversalPipeline" "RenderType" = "Opaque" "Queue" = "Geometry+10" }
        HLSLINCLUDE
        #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
        #include "Bumber.hlsl"
        float3 Bent (float3 os)
        {
            float3 root = TransformObjectToWorld(float3(0, 0, 0)), p = TransformObjectToWorld(os); float up = max(0, p.y - root.y), seed = frac(root.x * 0.317 + root.z * 0.713) * 6.28;
            float g = BGust(root.xz), t = _BTime.x, lean = 0.06 + g * 0.34 + sin(t * (1.6 + g * 2.6) + seed + root.x * 0.5) * (0.03 + 0.09 * g); float k = up * up * 0.34;
            float2 push = _BWind.xy * (lean * k) + float2(-_BWind.y, _BWind.x) * (sin(t * 2.3 + seed * 2.0) * 0.05 * k);
            p.xz += push; p.y -= dot(push, push) * 0.35 / max(up, 0.3); return p;
        }
        ENDHLSL
        Pass
        {
            Tags { "LightMode" = "UniversalForward" }
            Cull Off
            HLSLPROGRAM
            #pragma target 3.5
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_instancing
            #pragma instancing_options assumeuniformscaling
            #pragma multi_compile_fragment _ _MAIN_LIGHT_SHADOWS
            struct A { float4 p : POSITION; float3 n : NORMAL; half4 c : COLOR; UNITY_VERTEX_INPUT_INSTANCE_ID };
            struct V { float4 p : SV_POSITION; float3 ws : TEXCOORD0; half3 n : TEXCOORD1; half4 c : COLOR; };
            V vert (A i)
            {
                UNITY_SETUP_INSTANCE_ID(i); V o; o.ws = Bent(i.p.xyz); o.p = TransformWorldToHClip(o.ws); float3 root = TransformObjectToWorld(float3(0, 0, 0)); half s = frac(root.x * 1.37 + root.z * 2.11);
                o.n = normalize(TransformObjectToWorldNormal(i.n) + float3(0, 0.8, 0)); o.c = half4(BLinear(i.c.rgb) * (0.82h + 0.36h * s) * lerp(half3(1.06h, 1, 0.9h), half3(0.92h, 1, 1.08h), frac(s * 7.3)), i.c.a * saturate(0.4h + (TransformObjectToWorld(i.p.xyz).y - root.y) * 0.55h)); return o;
            }
            half4 frag (V i) : SV_Target
            {
                half3 n = normalize(i.n), v = normalize(_WorldSpaceCameraPos - i.ws); half sh = BShadow(i.ws), brush = BBrush(i.ws);
                half3 c = BLit(i.c.rgb, n, i.c.a, sh, brush); c += i.c.rgb * _SunGlow.rgb * (BThrough(v, (half3)_SunDir.xyz) * 1.1h * sh * i.c.a) + BRim(n, v, i.c.a) * 0.25h;
                return half4(BFog(BWet(c, i.c.rgb, n, v, i.ws, brush, 0.4h), i.ws), 1);
            }
            ENDHLSL
        }
        Pass
        {
            Tags { "LightMode" = "DepthOnly" }
            ColorMask R Cull Off
            HLSLPROGRAM
            #pragma target 3.5
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_instancing
            struct A { float4 p : POSITION; UNITY_VERTEX_INPUT_INSTANCE_ID };
            struct V { float4 p : SV_POSITION; };
            V vert (A i) { UNITY_SETUP_INSTANCE_ID(i); V o; o.p = TransformWorldToHClip(Bent(i.p.xyz)); return o; }
            half4 frag (V i) : SV_Target { return i.p.z; }
            ENDHLSL
        }
    }
}
