// Painted quads: splashes, steam, snaps, trails, popups. One mesh (World/Quads.cs), atlas from art/fx_atlas.py.
// tint: linear colour, a = opacity.  ext: x = shape index, y = wear 0..1 (paint rubs off), z = ink (-1 steam: soft all through and half sky, 0 coloured, 1 navy; below -1.2 water), w = glow (0 lit by the weather, 1 its own light, 2 and no mist either)
Shader "Bumber/Fx"
{
    Properties { [NoScaleOffset] _MainTex ("Atlas", 2D) = "gray" {} }
    SubShader
    {
        Tags { "RenderPipeline" = "UniversalPipeline" "RenderType" = "Transparent" "Queue" = "Transparent+50" "IgnoreProjector" = "True" }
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
            TEXTURE2D(_MainTex); SAMPLER(sampler_MainTex);
            struct A { float3 p : POSITION; float4 tint : COLOR; float4 ext : TEXCOORD0; };
            struct V { float4 p : SV_POSITION; float4 uvw : TEXCOORD0; half4 tint : COLOR; half3 dark : TEXCOORD1; half3 hot : TEXCOORD2; float4 air : TEXCOORD3; };
            V vert (A i)
            {
                V o; float4 tint = float4(i.tint.rgb * i.tint.rgb, i.tint.a); float k = floor(i.ext.x * 255 + 0.5), corner = fmod(k, 4);
                float4 ext = float4(floor(k * 0.25), i.ext.y, i.ext.z * 4 - 2, i.ext.w * 2); float2 at = float2(fmod(corner, 2), floor(corner * 0.5));
                float3 ws = i.p; o.p = TransformWorldToHClip(ws);
                float s = ext.x, small = step(15.5, s), n = lerp(4, 8, small); s -= small * 16; float2 cell = float2(fmod(s, n), floor(s / n)); float2 uv = clamp(at, 0.006, 0.994);
                half steam = step(-1.2, ext.z) * step(ext.z, -0.95); o.uvw = float4((cell.x + uv.x) / n, 1 - small * 0.75 - (cell.y + 1 - uv.y) / n, ext.y, steam);
                half3 day = _AmbSky.rgb * 0.75h + _KeyLight.rgb * 0.55h + _Flash.rgb * 0.5h; half3 light = lerp(day, 1, saturate((half)ext.w));
                o.tint = half4(tint.rgb * light, tint.a); o.dark = lerp(tint.rgb * lerp(half3(0.34, 0.36, 0.52), half3(0.70, 0.72, 0.82), saturate(-(half)ext.z)) * light, half3(0.012, 0.017, 0.05), saturate((half)ext.z)); o.hot = lerp(tint.rgb, 1, 0.72h) * light;
                half wet = step(ext.z, -1.2); half3 sky = BSky(normalize((ws - _WorldSpaceCameraPos) * float3(1, 0, 1)) + float3(0, 0.5, 0));      // water is the colour of the sky it throws back
                o.tint.rgb = lerp(o.tint.rgb, sky * 0.92h + 0.06h * light, wet * 0.72h); o.dark = lerp(o.dark, sky * half3(0.50, 0.58, 0.68), wet * 0.85h); o.hot = lerp(o.hot, lerp(sky, light, 0.75h) * 1.08h, wet);
                o.tint.rgb = lerp(o.tint.rgb, sky, steam * 0.6h); o.dark = lerp(o.dark, sky * 0.9h, steam * 0.8h); o.hot = lerp(o.hot, o.tint.rgb * 1.1h, steam);
                float air = BAir(ws); o.air = float4(BSky(normalize(ws - _WorldSpaceCameraPos) * float3(1, 0.6, 1)), lerp(air, 1, saturate(ext.w * 0.5)));
                return o;
            }
            half4 frag (V i) : SV_Target
            {
                half3 t = SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, i.uvw.xy).rgb;
                half gone = saturate((i.uvw.z * 1.3h - t.b) * 5.0h), cut = 0.5h + gone * 0.52h, w = max(fwidth(t.r) * 0.8h, 0.02h), a = smoothstep(cut - w, cut + w, t.r), mist = smoothstep(0.25h, 1.0h, t.r) * saturate(1 - i.uvw.z); a = lerp(a, mist, (half)i.uvw.w) * i.tint.a;
                half3 c = t.g < 0.5h ? lerp(i.dark, i.tint.rgb, t.g * 2.0h) : lerp(i.tint.rgb, i.hot, t.g * 2.0h - 1.0h);
                return half4(lerp((half3)i.air.rgb, c, (half)i.air.w) * a, a);
            }
            ENDHLSL
        }
    }
}
