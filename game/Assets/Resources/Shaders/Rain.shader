// Every drop is a quad that wraps round the camera in the vertex shader: one mesh, one draw, no work on the CPU.
Shader "Bumber/Rain"
{
    SubShader
    {
        Tags { "RenderPipeline" = "UniversalPipeline" "RenderType" = "Transparent" "Queue" = "Transparent+50" }
        Pass
        {
            Tags { "LightMode" = "UniversalForward" }
            Blend One OneMinusSrcAlpha ZWrite Off Cull Off
            HLSLPROGRAM
            #pragma target 3.5
            #pragma vertex vert
            #pragma fragment frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Bumber.hlsl"
            CBUFFER_START(UnityPerMaterial)
                float4 _Move;        // metres fallen and blown so far, w = hang: 0 falling .. 1 hanging in the air
                float4 _Fall;        // velocity
                half4 _Tint;         // a = share of the drops to show
            CBUFFER_END
            struct A { float3 p : POSITION; float4 q : TEXCOORD0; };        // place in the box, corner xy, seed, layer
            struct V { float4 p : SV_POSITION; half4 c : COLOR; half2 uv : TEXCOORD0; };
            V vert (A i)
            {
                V o; float layer = i.q.w; float3 size = layer < 0.5 ? float3(9, 8, 9) : layer < 1.5 ? float3(30, 16, 30) : float3(84, 34, 84);
                float wide = layer < 0.5 ? 0.0045 : layer < 1.5 ? 0.011 : 0.034, len = layer < 0.5 ? 0.26 : layer < 1.5 ? 0.62 : 1.7; half strength = layer < 0.5 ? 0.34h : layer < 1.5 ? 0.30h : 0.20h;
                float3 look = -UNITY_MATRIX_V[2].xyz, mid = _WorldSpaceCameraPos + float3(look.x, 0.1, look.z) * size * 0.36;
                float3 w = i.p * size + _Move.xyz * (0.85 + 0.3 * i.q.z); w = (frac((w - mid) / size + 0.5) - 0.5) * size + mid;
                float3 dir = normalize(_Fall.xyz), to = w - _WorldSpaceCameraPos; float d = length(to); float3 side = normalize(cross(dir, to));
                float hang = _Move.w, l = lerp(len * (0.6 + 0.8 * i.q.z), wide * 3.0, hang); wide *= lerp(1, 2.6, hang);
                w += side * (i.q.x * wide) + dir * ((i.q.y - 0.5) * l);
                half keep = step(i.q.z, _Tint.a) * step(0.02, w.y) * saturate((d - 0.5) * 1.2) * smoothstep(0.5, 0.36, abs(w.y - mid.y) / size.y) * (layer < 0.5 ? 1 : layer < 1.5 ? smoothstep(1.6, 5.0, d) : smoothstep(7.0, 20.0, d));
                half3 sky = BSky(normalize(float3(to.x, abs(to.y) * 0.5 + 0.35 * d, to.z))); half back = saturate(dot(to / d, _SunDir.xyz)); back *= back; back *= back;
                half shine = 1.12h + 0.5h * back + hang * (0.5h + 0.5h * sin(_BTime.x * 2 + i.q.z * 60)); half a = strength * keep * (0.7h + 0.5h * i.q.z) * lerp(1, 1.7, hang);
                o.c = half4((sky * 0.62h + _Tint.rgb * 0.34h + _SunGlow.rgb * back * 0.6h) * shine * a, a * 0.75h); o.uv = half2(i.q.x, i.q.y); o.p = TransformWorldToHClip(w); if (keep <= 0) o.p = float4(0, 0, -2, 1); return o;
            }
            half4 frag (V i) : SV_Target { half edge = 1 - i.uv.x * i.uv.x, tip = smoothstep(0, 0.35h, i.uv.y) * smoothstep(1, 0.72h, i.uv.y); return i.c * (edge * tip); }
            ENDHLSL
        }
    }
}
