// Water leaving a town in a hurry: sheets off the rim, broken by the brush into dabs the further they fall, and drops off every root.
Shader "Bumber/FinalePour"
{
    Properties { _Pour ("Amount, speed, length, drops", Vector) = (1,1,30,1) }
    SubShader
    {
        Tags { "RenderPipeline" = "UniversalPipeline" "RenderType" = "Transparent" "Queue" = "Transparent-40" }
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
            CBUFFER_START(UnityPerMaterial) float4 _Pour; CBUFFER_END
            struct A { float3 p : POSITION; float3 side : NORMAL; float4 k : TEXCOORD0; };       // sheets: k = across -1..1, down 0..1, seed, half width. Drops: k.w < 0, then k = corner, seed
            struct V { float4 p : SV_POSITION; float3 ws : TEXCOORD0; half4 k : TEXCOORD1; half2 uv : TEXCOORD2; };
            V vert (A i)
            {
                V o; float3 p = TransformObjectToWorld(i.p); o.k = half4(i.k.xyz, 0); o.uv = 0;
                if (i.k.w < 0)
                {
                    float life = 0.9 + i.k.z * 0.9, t = frac(_BTime.x * _Pour.y / life + i.k.z * 17.0) * life, fall = 1.2 * t + 5.5 * t * t, len = 0.10 + 0.17 * t, on = step(frac(i.k.z * 37.0), _Pour.w);
                    float3 to = _WorldSpaceCameraPos - p; float3 across = normalize(float3(to.z, 0, -to.x)); p += across * (i.k.x * (0.035 + 0.03 * i.k.z) * on) + float3(0, i.k.y * len - fall, 0); o.k.w = 1; o.k.z = saturate(t * 8) * saturate((life - t) * 3); o.uv = half2(i.k.xy);
                }
                else
                {
                    float v = i.k.y, d = v * _Pour.z, t = sqrt(d / 5.0); float3 dir = TransformObjectToWorldDir(i.side); float3 out_ = float3(-dir.z, 0, dir.x);      // water leaves the edge with a little of the town's own sway
                    p += dir * (i.k.x * i.k.w * (1 + v * 0.7)) + out_ * (0.9 * sqrt(v) + sin(_BTime.x * 1.7 + i.k.z * 20 + v * 5) * 0.3 * v) + float3(0, -d, 0); p.xz += _BWind.xy * (v * v * 2.2); o.uv = half2(i.k.x * i.k.w * 0.16 + i.k.z * 7, t * 0.75 - _BTime.x * _Pour.y * 0.8);
                }
                o.ws = p; o.p = TransformWorldToHClip(p); return o;
            }
            half4 frag (V i) : SV_Target
            {
                half a, white;
                if (i.k.w > 0.5h) { a = saturate(1 - i.uv.x * i.uv.x) * saturate(1.2h - abs(i.uv.y)) * i.k.z; white = 0.7h; }
                else
                {
                    half2 s = SAMPLE_TEXTURE2D(_BPaint, sampler_BPaint, i.uv.yx * half2(0.34, 1)).gr; half body = s.x * 0.72h + s.y * 0.38h, edge = 1 - abs(i.k.x); edge = smoothstep(0, 0.5h, edge + (s.y - 0.5h) * 0.5h);
                    half need = lerp(0.95h, 0.22h + 0.62h * i.k.y, saturate(_Pour.x)); a = smoothstep(need, need + 0.16h, body + 0.08h) * edge * saturate((1 - i.k.y) * 3) * saturate(_Pour.x * 4); white = smoothstep(need + 0.10h, need + 0.3h, body);
                }
                half3 c = lerp(lerp(_SkyMid.rgb, _SkyTop.rgb, 0.4h) * 0.92h, _AmbSky.rgb * 0.55h + _KeyLight.rgb * 0.42h + 0.12h, white); clip(a - 0.02h);
                return half4(BFog(c, i.ws), a * (0.72h + 0.24h * white));
            }
            ENDHLSL
        }
    }
}
