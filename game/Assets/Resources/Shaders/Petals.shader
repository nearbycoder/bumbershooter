// Leaves, petals and scraps on the wind, wrapped round the camera, or winding up an updraught. All motion is in the vertex shader.
Shader "Bumber/Petals"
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
                half4 _A, _B, _C;
                float4 _Column;      // x, radius, z, height of an updraught; radius 0 = loose on the wind
                float4 _Amount;      // share shown, size
            CBUFFER_END
            struct A { float3 p : POSITION; float4 q : TEXCOORD0; };        // place 0..1, corner xy, bend, seed
            struct V { float4 p : SV_POSITION; float3 ws : TEXCOORD0; half3 n : TEXCOORD1; half3 c : COLOR; };
            float3 Spin (float3 v, float3 k, float a) { float s, c; sincos(a, s, c); return v * c + cross(k, v) * s + k * (dot(k, v) * (1 - c)); }
            V vert (A i)
            {
                V o; float t = _BTime.x, s = i.q.w; float3 w, axis = normalize(i.p * 2 - 1 + 0.01); float shrink = step(s, _Amount.x);
                UNITY_BRANCH if (_Column.y > 0)
                {
                    float rise = frac(i.p.y + t * (0.05 + 0.05 * s)), a = i.p.x * 6.2832 + t * (0.9 + 0.8 * s) + rise * 5.0, r = _Column.y * (0.35 + 0.65 * i.p.z) * (0.75 + 0.6 * rise) + 0.15 * sin(t * 2 + s * 30);
                    w = float3(_Column.x + cos(a) * r + rise * rise * _BWind.x * 1.6, 0.1 + rise * _Column.w, _Column.z + sin(a) * r + rise * rise * _BWind.y * 1.6); shrink *= smoothstep(0, 0.06, rise) * smoothstep(1, 0.8, rise);
                }
                else
                {
                    float3 size = float3(52, 11, 52), look = -UNITY_MATRIX_V[2].xyz, mid = float3(_WorldSpaceCameraPos.x + look.x * 18, 5.2, _WorldSpaceCameraPos.z + look.z * 18);
                    w = i.p * size; w.xz += _BWind.xy * _BTime.y * (0.55 + 0.5 * s); w.y -= t * (0.35 + 0.3 * s); w += float3(sin(t * 0.9 + s * 50), sin(t * 1.3 + s * 80) * 0.6, cos(t * 1.1 + s * 20)) * 0.7;
                    w = (frac((w - mid) / size + 0.5) - 0.5) * size + mid; float3 e = abs(w - mid) / size; shrink *= smoothstep(0.5, 0.44, max(e.x, max(e.y, e.z))) * step(0.05, w.y);
                }
                shrink *= smoothstep(1.0, 3.4, distance(w, _WorldSpaceCameraPos));
                float spin = t * (2.2 + 3.5 * s) + s * 40; float3 v = float3(i.q.x * 0.55, i.q.z * 0.35, i.q.y) * _Amount.y * (0.6 + 0.8 * frac(s * 13.7)) * shrink; float3 n = float3(-i.q.x * 0.5, 1, 0);
                w += Spin(v, axis, spin); o.ws = w; o.n = Spin(normalize(n), axis, spin); o.p = TransformWorldToHClip(w);
                half k = frac(s * 37.3); o.c = k < 0.45h ? _A.rgb : k < 0.78h ? _B.rgb : _C.rgb; return o;
            }
            half4 frag (V i, bool front : SV_IsFrontFace) : SV_Target
            {
                half3 n = normalize(front ? i.n : -i.n), v = normalize(_WorldSpaceCameraPos - i.ws);
                half3 c = BLit(i.c, n, 1, 1, 0.5h) + i.c * _SunGlow.rgb * BThrough(v, (half3)_SunDir.xyz) * 0.8h; return half4(BFog(c, i.ws), 1);
            }
            ENDHLSL
        }
    }
}
