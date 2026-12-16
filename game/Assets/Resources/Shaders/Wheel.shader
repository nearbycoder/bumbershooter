// The great wheel of the Eye: thousands of far umbrellas going round and up with the storm. One mesh, every motion is made here. World/Wheel.cs says how many and how fast.
Shader "Bumber/Wheel"
{
    SubShader
    {
        Tags { "RenderPipeline" = "UniversalPipeline" "RenderType" = "Opaque" "Queue" = "Geometry+20" }
        Pass
        {
            Tags { "LightMode" = "UniversalForward" }
            Cull Off
            HLSLPROGRAM
            #pragma target 3.5
            #pragma vertex vert
            #pragma fragment frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Bumber.hlsl"
            CBUFFER_START(UnityPerMaterial)
                float4 _Ride;        // how far the wheel has turned, how far it has climbed 0..1, share of it there 0..1, gone 0..1
            CBUFFER_END
            struct A { float3 at : POSITION; float4 q : TEXCOORD0; float2 k : TEXCOORD1; float3 n : NORMAL; half4 c : COLOR; };       // angle, height 0..1, how far out; corner xyz, seed; size, place in the queue 0..1
            struct V { float4 p : SV_POSITION; float3 ws : TEXCOORD0; half3 n : TEXCOORD1; half3 c : COLOR; };
            V vert (A i)
            {
                V o; float t = _BTime.x, s = i.q.w, away = _Ride.w * _Ride.w * (0.6 + 0.8 * s);
                float h = frac(i.at.y + _Ride.y), grow = saturate((_Ride.z - i.k.y) * 14) * smoothstep(0, 0.05, h) * smoothstep(1, 0.93, h) * saturate(3 - 3.2 * _Ride.w * (0.7 + 0.5 * s));
                // arms wound like a snail: the higher, the further round and the further out
                float a = i.at.x + _Ride.x * (1.12 - 0.3 * h) + h * 3.4, r = 64 + 44 * h * h + i.at.z * (7 + 12 * h) + 2.2 * sin(t * 0.5 + s * 60) + away * 34;
                float3 mid = float3(sin(a) * r, 9 + 96 * h + 2.4 * sin(t * 0.63 + s * 90) + away * 120, cos(a) * r);
                // leaning into the turn, rocking, turning on their shafts
                float turn = t * (0.5 + s) + s * 40, st, ct, sl, cl; sincos(turn, st, ct); float lean = 0.42 + 0.34 * sin(t * 1.1 + s * 70); sincos(lean, sl, cl);
                float3 v = i.q.xyz, n = i.n; v.xz *= 1 + 0.07 * sin(t * 2.6 + s * 50); v = float3(v.x * ct - v.z * st, v.y, v.x * st + v.z * ct); n = float3(n.x * ct - n.z * st, n.y, n.x * st + n.z * ct);
                float3 on = float3(cos(a), 0, -sin(a)), into = float3(-sin(a), 0, -cos(a)), up = float3(0, 1, 0), tip = up * cl + (on * 0.8 + into * 0.6) * sl, side = normalize(cross(tip, into)), ahead = cross(side, tip);
                o.ws = mid + (side * v.x + tip * v.y + ahead * v.z) * (i.k.x * grow); o.n = side * n.x + tip * n.y + ahead * n.z; o.p = TransformWorldToHClip(o.ws); o.c = BLinear(i.c.rgb); return o;
            }
            half4 frag (V i, bool front : SV_IsFrontFace) : SV_Target
            {
                half3 n = normalize(i.n), v = normalize(_WorldSpaceCameraPos - i.ws); half under = step(dot(n, v), 0); if (under > 0) n = -n;
                half3 c = BLit(i.c, n, 1 - 0.35h * under, 1, 0.5h) + i.c * _SunGlow.rgb * (BThrough(v, (half3)_SunDir.xyz) * 0.8h + 0.10h * under);
                return half4(BFog(c, i.ws), 1);
            }
            ENDHLSL
        }
    }
}
