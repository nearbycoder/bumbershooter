// The flood: a true mirror (Water.cs), or on weak machines a still panorama of the place, broken into gouache dabs, rain rings, impact rings, gusts crossing, foam, mud showing through at your feet.
Shader "Bumber/Water"
{
    Properties { _Ripples ("Ripples", 2D) = "grey" {} _Rings ("Rain rings", 2D) = "black" {} _Bank ("Cloud panorama", 2D) = "black" {} }
    SubShader
    {
        Tags { "RenderPipeline" = "UniversalPipeline" "RenderType" = "Transparent" "Queue" = "Transparent-100" }
        Pass
        {
            Tags { "LightMode" = "UniversalForward" }
            Blend SrcAlpha OneMinusSrcAlpha, One One
            ZWrite On
            HLSLPROGRAM
            #pragma target 3.5
            #pragma vertex vert
            #pragma fragment frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/DeclareDepthTexture.hlsl"
            #include "Bumber.hlsl"
            TEXTURE2D(_Ripples); SAMPLER(sampler_Ripples); TEXTURE2D(_Rings); SAMPLER(sampler_Rings); TEXTURE2D(_Bank); SAMPLER(sampler_Bank);
            TEXTURE2D(_MirrorTex); SAMPLER(sampler_MirrorTex); TEXTURE2D(_RippleMap); SAMPLER(sampler_RippleMap);
            float4 _RippleArea;      // x, z of the corner, 1 / size
            float4 _MirrorX, _MirrorY, _MirrorW;      // the mirror camera of the frame that filmed it, so a picture that is one frame old still lies where it belongs
            CBUFFER_START(UnityPerMaterial)
                half4 _Deep, _Shallow, _Foam;
                half4 _CloudBody, _CloudLit;
                half4 _Look;         // x mirror on, y depth texture on, z rain 0..1, w choppiness
                half4 _Look2;        // x reflection strength looking down, y glitter, z mud, w panorama drift
            CBUFFER_END
            struct V { float4 p : SV_POSITION; float3 ws : TEXCOORD0; float4 sp : TEXCOORD1; };
            V vert (float4 p : POSITION) { V o; o.ws = float3(p.x + _WorldSpaceCameraPos.x, 0, p.z + _WorldSpaceCameraPos.z); o.p = TransformWorldToHClip(o.ws); o.sp = ComputeScreenPos(o.p); return o; }

            // rings running out from where each drop falls; z = the splash in the middle of it
            half3 Rain (float2 uv, float t)
            {
                half4 r = SAMPLE_TEXTURE2D(_Rings, sampler_Rings, uv); half2 dir = r.yz * 2 - 1; float ph = frac(r.w + t); half k = saturate(1.15h - ph) * saturate(r.x * 1.6h);
                return half3(dir * (k * sin(clamp((ph - 1 + r.x) * 9.0, 0, 3) * 3.14159)), smoothstep(0.88h, 0.97h, r.x) * saturate(1 - ph * 7.0));
            }
            half3 SkyAt (float3 d)
            {   // above the panorama: the sky's base plus the painted bank
                half3 c = BSky(d); float up = asin(saturate(d.y)) / 1.178; half4 t = SAMPLE_TEXTURE2D_LOD(_Bank, sampler_Bank, float2(atan2(d.x, d.z) / 6.2831853 + 0.5 + _Look2.w, up), 1.5);
                return lerp(c, lerp(lerp(_CloudBody.rgb, _CloudLit.rgb, t.g * t.g), c, t.a * 0.7h), t.r * 0.85h * (1 - smoothstep(0.8, 0.98, up)));
            }

            // Water.Film: four looks from the middle of the pond, side by side, from the horizon to 45 degrees up. Read as if everything stood 45 m away.
            half3 Still (float3 p, float3 r)
            {
                float2 q = p.xz - float2(0, 4); q *= min(1, 30 / max(length(q), 1e-3)); float a = dot(r.xz, r.xz) + 1e-4, b = dot(q, r.xz); float t = (sqrt(max(0, b * b - a * (dot(q, q) - 2025))) - b) / a;
                float3 d = float3(q.x + r.x * t, r.y * t, q.y + r.z * t); bool side = abs(d.x) > abs(d.z); float far = side ? abs(d.x) : abs(d.z), face = side ? (d.x > 0 ? 1 : 3) : (d.z > 0 ? 0 : 2), across = side ? (d.x > 0 ? -d.z : d.z) : (d.z > 0 ? d.x : -d.x), up = d.y / far;
                half3 c = SAMPLE_TEXTURE2D_LOD(_MirrorTex, sampler_MirrorTex, float2((clamp(across / far, -0.992, 0.992) * 0.5 + 0.5 + face) * 0.25, saturate((up + 0.02) / 1.02)), 0).rgb;
                UNITY_BRANCH if (up > 0.7) c = lerp(c, SkyAt(normalize(r)), smoothstep(0.7, 0.98, up)); return c;
            }

            half4 frag (V i) : SV_Target
            {
                float3 to = i.ws - _WorldSpaceCameraPos; float dist = length(to); float3 v = -to / dist; float2 xz = i.ws.xz; half sinG = v.y;
                float2 ahead = normalize(to.xz + 1e-5), side = float2(ahead.y, -ahead.x), wind = _BWind.xy * _BTime.y;
                half gust = BGust(xz), near0 = saturate(1.0 - dist / 26.0), mid = saturate(1.0 - dist / 75.0);

                // the surface: three sizes of dab, sliding over each other
                half4 a = SAMPLE_TEXTURE2D(_Ripples, sampler_Ripples, xz * 0.055 - wind * 0.011), b = SAMPLE_TEXTURE2D(_Ripples, sampler_Ripples, float2(xz.x * 0.94 - xz.y * 0.34, xz.x * 0.34 + xz.y * 0.94) * 0.17 - wind * 0.027 + a.ba * 0.02);
                half4 e = SAMPLE_TEXTURE2D(_Ripples, sampler_Ripples, xz * 0.43 - wind * 0.06 + b.ba * 0.03);
                half chop = _Look.w * (0.45h + 1.25h * gust);
                half2 slope = ((a.rg - 0.5h) * 0.050h + (b.rg - 0.5h) * 0.062h + (e.rg - 0.5h) * 0.045h * near0) * chop;

                // rain: dense and fine at your feet, a shimmer further out
                half3 rain = 0; half wet = _Look.z;
                UNITY_BRANCH if (wet > 0.01h)
                {
                    float t = _BTime.x * 0.95;
                    rain = Rain(xz * 0.21, t) + Rain(xz.yx * 0.31 + 0.37, t * 1.13 + 0.4) * wet; rain *= mid * mid;
                    rain += Rain(xz * 0.52 + 0.71, t * 1.21 + 0.8) * near0 * 0.8h * wet + Rain(xz * 0.10 + 0.19, t * 0.8 + 0.2) * 0.45h * saturate(1 - dist / 140.0);
                    slope += rain.xy * (0.04h + 0.06h * wet);
                }
                // things that fell in
                float2 ruv = (xz - _RippleArea.xy) * _RippleArea.z; half2 edge = saturate((0.5h - abs((half2)ruv - 0.5h)) * 12); half4 hit = SAMPLE_TEXTURE2D(_RippleMap, sampler_RippleMap, ruv) * (edge.x * edge.y);
                half2 wave = hit.rg - hit.ba; slope += wave * 0.34h;

                half3 n = normalize(half3(slope.x, 1, slope.y)); half tiltA = dot(slope, ahead), tiltS = dot(slope, side);
                float2 suv = i.sp.xy / i.sp.w; float focal = abs(UNITY_MATRIX_P._m11); half3 r = reflect(-v, n); r.y = abs(r.y) + 0.004; half3 refl;
                UNITY_BRANCH if (_Look.x > 0.5h)
                {   // tilt moves the picture up and down a lot, sideways only as much as you look down on it: that is why reflections hang in stripes
                    float3 m = float3(-v.x, v.y, -v.z); float2 off = float2(tiltS * sinG * focal * _ScreenParams.y / _ScreenParams.x, tiltA * focal) * 1.15, uv = float2(dot(_MirrorX.xyz, m), dot(_MirrorY.xyz, m)) / dot(_MirrorW.xyz, m) * 0.5 + 0.5;
                    half4 m0 = SAMPLE_TEXTURE2D(_MirrorTex, sampler_MirrorTex, uv + off), m1 = SAMPLE_TEXTURE2D(_MirrorTex, sampler_MirrorTex, uv + off * 1.9 + float2(0, 0.006));
                    refl = lerp(m0.rgb, m1.rgb, 0.42h);
                }
                else refl = Still(i.ws, r);

                // colour of the water itself: deep away from you, mud and weed at your feet
                half f = 1 - saturate(dot(v, n)); f = lerp(_Look2.x, 0.97h, f * f * (0.55h + 0.45h * f)); f *= 1 - gust * 0.10h * mid;
                float2 bed = xz - v.xz / max(sinG, 0.12) * 0.35; half mud = SAMPLE_TEXTURE2D(_BPaint, sampler_BPaint, bed * 0.16).r * 0.6h + SAMPLE_TEXTURE2D(_BPaint, sampler_BPaint, bed * 0.037).a * 0.6h;
                half3 body = lerp(_Deep.rgb, _Shallow.rgb, saturate(mud * _Look2.z * smoothstep(0.08h, 0.75h, sinG) * 1.5h)); body *= 0.86h + 0.28h * b.b;
                half3 tint = lerp(_Deep.rgb * 1.35h + 0.30h, 1.0h, saturate(0.35h + f * 0.65h));
                half3 c = lerp(body, refl * tint, f);

                // strokes of light towards the sun, sparks on rings
                half3 rg = normalize(reflect(-v, normalize(half3(slope.x * 3.2h, 1, slope.y * 3.2h)))); half sun = saturate(dot(rg, (half3)_SunDir.xyz));
                half glint = smoothstep(0.955h, 0.998h, sun) * smoothstep(0.42h, 0.78h, b.b * 0.5h + a.b * 0.5h + e.b * 0.12h) * _Look2.y;
                c += _SunGlow.rgb * glint + BSky(half3(-v.x, 0.3h, -v.z)) * ((saturate(dot(rain.xy, half2(-ahead)) - 0.10h) * 0.55h + rain.z * 0.6h) * (0.4h + 0.6h * wet)); c *= 1 - saturate(dot(rain.xy, half2(ahead)) - 0.10h) * 0.34h;
                c += (saturate(-tiltA * 5.0h - 0.10h) * 0.5h * near0) * _Foam.rgb * saturate(dot(hit, 1));

                // gusts tear the tops off
                half cap = smoothstep(0.545h, 0.68h, a.b * 0.35h + b.b * 0.45h + e.b * 0.2h * near0 + 0.1h * (1 - near0)) * saturate(gust * 1.5h - 0.45h) * saturate(_Look.w - 0.9h); c = lerp(c, _Foam.rgb, cap * 0.75h * saturate(1.2 - dist / 110.0));

                // foam where something stands in it, and things under the surface showing through
                half alpha = 1;
                UNITY_BRANCH if (_Look.y > 0.5h && dist < 70.0)
                {
                    float gap = LinearEyeDepth(SampleSceneDepth(suv), _ZBufferParams) - i.sp.w; float sink = gap * sinG * 1.0;       // metres below the surface along the look
                    half lace = SAMPLE_TEXTURE2D(_BPaint, sampler_BPaint, xz * 1.3 - wind * 0.03).r; half pulse = 0.5h + 0.5h * sin(gap * 16.0 - _BTime.x * 2.2 + lace * 4.0);
                    float aside = 0.07 * focal * _ScreenParams.y / (_ScreenParams.x * i.sp.w); float wide = min(abs(LinearEyeDepth(SampleSceneDepth(suv + float2(aside, 0)), _ZBufferParams) - i.sp.w), abs(LinearEyeDepth(SampleSceneDepth(suv - float2(aside, 0)), _ZBufferParams) - i.sp.w));      // a reed is not worth any foam
                    half foam = saturate((0.13 - gap) * 8.0) * step(-0.02, gap) * smoothstep(0.42h, 0.78h, lace * 0.85h + pulse * 0.34h); half ring = saturate((0.55 - gap) * 2.2) * step(0, gap) * smoothstep(0.72h, 0.98h, pulse) * 0.30h;
                    foam *= saturate(1.6 - wide * 2.2); ring *= saturate(1.4 - wide * 0.9); c = lerp(c, _Foam.rgb, saturate(foam * 0.60h + ring) * saturate(1.3 - dist / 60.0));
                    alpha = saturate(0.30h + f * 0.62h + sink * 3.4h + foam);
                }
                return half4(BFog(c, i.ws), alpha);
            }
            ENDHLSL
        }
    }
}
