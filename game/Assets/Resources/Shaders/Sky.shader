// The painted dome: graded bands, two layers of painted clouds (art/world_paint.py), rays, far rain, stars, lightning inside the clouds.
Shader "Bumber/Sky"
{
    Properties { _Bank ("Cloud panorama", 2D) = "black" {} _Ceil ("Clouds overhead", 2D) = "black" {} }
    SubShader
    {
        Tags { "RenderPipeline" = "UniversalPipeline" "RenderType" = "Opaque" "Queue" = "Geometry+480" }
        Pass
        {
            Tags { "LightMode" = "UniversalForward" }
            ZWrite Off Cull Off
            HLSLPROGRAM
            #pragma target 3.5
            #pragma vertex vert
            #pragma fragment frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Bumber.hlsl"
            TEXTURE2D(_Bank); SAMPLER(sampler_Bank); TEXTURE2D(_Ceil); SAMPLER(sampler_Ceil);
            CBUFFER_START(UnityPerMaterial)
                half4 _CloudLit, _CloudLitB, _CloudBody, _CloudShade;
                float4 _Drift;       // x panorama turns, yz ceiling offset, w tiles of ceiling
                half4 _Cover;        // x bank, y ceiling, z haze on far clouds, w stars
                half4 _Extra;        // x rays, y far rain, z how hard the light on clouds is, w swirl of the ceiling (the Eye)
                float4 _FlashAt;     // direction, w strength
            CBUFFER_END
            struct A { float4 p : POSITION; float2 uv : TEXCOORD0; };
            struct V { float4 p : SV_POSITION; float3 d : TEXCOORD0; float u : TEXCOORD1; };
            V vert (A i)
            {
                V o; o.d = i.p.xyz; o.u = i.uv.x; o.p = TransformWorldToHClip(i.p.xyz * 100 + _WorldSpaceCameraPos);
            #if UNITY_REVERSED_Z
                o.p.z = 1e-6 * o.p.w;
            #else
                o.p.z = o.p.w * 0.999999;
            #endif
                return o;
            }

            half3 Cloud (half4 t, half3 sky, float3 d, half side, half flash)
            {
                half3 c = lerp(_CloudShade.rgb, _CloudBody.rgb, t.b);
                c = lerp(c, lerp(_CloudLitB.rgb, _CloudLit.rgb, side), smoothstep(0.42h, 0.92h, t.g) * _Extra.z);
                c += _Flash.rgb * (flash * (0.35h + 1.6h * t.b * t.b));
                return lerp(c, sky, saturate(t.a * _Cover.z));
            }

            half4 frag (V i) : SV_Target
            {
                float3 d = normalize(i.d); d.y = abs(d.y); float az = i.u * 6.2831853; float up = asin(saturate(d.y)) / 1.178;      // 67.5 degrees
                half long0 = SAMPLE_TEXTURE2D(_BPaint, sampler_BPaint, float2(i.u * 3, up * 1.2)).g, dab = SAMPLE_TEXTURE2D(_BPaint, sampler_BPaint, float2(i.u * 18, up * 3.4)).r;
                float3 w = d; w.y = max(0, w.y + (long0 - 0.5) * 0.035 * saturate(d.y * 6)); half3 sky = BSky(w);
                float s = dot(d, _SunDir.xyz); half side = saturate(dot(normalize(d.xz + 1e-5), normalize(_SunDir.xz + 1e-5)) * 0.5 + 0.5);
                half flash = (0.12 + pow(saturate(dot(d, _FlashAt.xyz)), 6.0)) * _FlashAt.w;
                half3 c = sky * (0.985h + 0.03h * dab);

                UNITY_BRANCH if (_Cover.w > 0)
                {
                    float2 g = float2(i.u * 150, up * 28); float2 id = floor(g), f = frac(g) - 0.5; float h = frac(sin(dot(id, float2(127.1, 311.7))) * 43758.55);
                    float2 o = float2(frac(h * 57.3), frac(h * 91.7)) * 0.6 - 0.3; half star = smoothstep(0.02 + 0.055 * frac(h * 13.1), 0.01, length((f - o) * float2(cos(up * 1.178), 1))) * step(0.70, h);
                    c += _Cover.w * star * smoothstep(0.22, 0.7, up) * (0.55 + 0.45 * sin(_BTime.x * (1 + h * 3) + h * 40)) * half3(1, 0.93, 0.82);
                }

                // overhead: a flat sheet of cloud, so it runs away in perspective; in the Eye it winds round the middle
                float2 flat0 = d.xz / (d.y + 0.16);
                UNITY_BRANCH if (_Extra.w > 0) { float a = _BTime.x * 0.02 * _Extra.w + length(flat0) * 1.6; flat0 = float2(flat0.x * cos(a) - flat0.y * sin(a), flat0.x * sin(a) + flat0.y * cos(a)); }
                half4 t = SAMPLE_TEXTURE2D(_Ceil, sampler_Ceil, flat0 * _Drift.w + _Drift.yz);
                half cover = smoothstep(1.0h - _Cover.y, 1.25h - _Cover.y * 0.6h, t.r) * smoothstep(0.16h, 0.5h, d.y) * _Cover.y;
                t.a = 0.35h + 0.5h * (1 - smoothstep(0.2h, 0.8h, d.y)); c = lerp(c, Cloud(t, sky, d, side, flash), cover * 0.8h);

                // round the horizon
                float lift = up + (dab - 0.5) * 0.004; t = SAMPLE_TEXTURE2D(_Bank, sampler_Bank, float2(i.u + _Drift.x, lift));
                half body = smoothstep(0.10h, 0.86h, t.r); cover = body * _Cover.x * (1 - smoothstep(0.80h, 0.98h, up)); c = lerp(c, Cloud(t, sky, d, side, flash), cover);
                half lining = saturate(s); lining *= lining * lining; c += _SunGlow.rgb * (body * (1 - body) * cover * lining * lining * 0.9h);        // edges light up near the sun

                // rain falling out of the far clouds
                UNITY_BRANCH if (_Extra.y > 0)
                {
                    half where = SAMPLE_TEXTURE2D(_BPaint, sampler_BPaint, float2(i.u * 2 + _Drift.x * 3, 0.31)).a, streak = SAMPLE_TEXTURE2D(_BPaint, sampler_BPaint, float2(up * 1.1 + _BTime.x * 0.02, i.u * 9 + up * 0.5)).g;
                    half fall = smoothstep(0.52h, 0.8h, where) * smoothstep(0.30h, 0.06h, up) * (0.55h + 0.9h * (streak - 0.3h)) * _Extra.y; c = lerp(c, lerp(_CloudShade.rgb, sky, 0.35h), saturate(fall));
                }

                // light pouring past the clouds
                float3 right = normalize(cross(float3(0, 1, 0), _SunDir.xyz)), top = cross(_SunDir.xyz, right); float2 q = float2(dot(d, right), dot(d, top));
                half ray = SAMPLE_TEXTURE2D_LOD(_BPaint, sampler_BPaint, float2(atan2(q.y, q.x) * 0.48 + _BTime.x * 0.0021, 0.17 + _BTime.x * 0.004), 2).a;
                c += _SunGlow.rgb * (smoothstep(0.45h, 0.95h, ray) * _Extra.x * saturate(s) * exp2(-length(q) * 2.6) * saturate(length(q) * 5));

                half grain = SAMPLE_TEXTURE2D(_BPaint, sampler_BPaint, i.p.xy / 512.0).b; return half4(c * (0.992h + 0.016h * grain), 1);     // paper, and it hides banding
            }
            ENDHLSL
        }
    }
}
