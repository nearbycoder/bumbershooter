// The Wellington and the hands that hold it: the same paint as Bumber/Toon, plus live reflections of the sky that slide over brass and copper.
Shader "Bumber/FxHero"
{
    Properties { _KeyA ("Key A", Color) = (1,.4,.5,1) _KeyB ("Key B", Color) = (.4,.8,.5,1) _KeyC ("Key C", Color) = (.3,.5,.9,1) _Metal ("Metal", Range(0,1)) = 1 }
    SubShader
    {
        Tags { "RenderPipeline" = "UniversalPipeline" "RenderType" = "Opaque" "Queue" = "Geometry-10" }
        Pass
        {
            Tags { "LightMode" = "UniversalForward" }
            HLSLPROGRAM
            #pragma target 3.5
            #pragma vertex vert
            #pragma fragment frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Bumber.hlsl"
            CBUFFER_START(UnityPerMaterial) half4 _KeyA, _KeyB, _KeyC; half _Metal; CBUFFER_END
            struct A { float4 p : POSITION; float3 n : NORMAL; half4 c : COLOR; };
            struct V { float4 p : SV_POSITION; float3 ws : TEXCOORD0; half3 n : TEXCOORD1; float3 os : TEXCOORD2; half4 c : COLOR; half metal : TEXCOORD3; };
            V vert (A i)
            {
                V o; o.ws = TransformObjectToWorld(i.p.xyz); o.p = TransformWorldToHClip(o.ws); o.n = TransformObjectToWorldNormal(i.n); o.os = i.p.xyz; o.c = BKeys(i.c, _KeyA.rgb, _KeyB.rgb, _KeyC.rgb);
                // brass and copper are the only bright, saturated, warm paints on it
                half hi = max(i.c.r, i.c.g), sat = (hi - i.c.b) / max(hi, 0.01h); o.metal = _Metal * smoothstep(0.62h, 0.82h, i.c.r) * smoothstep(0.25h, 0.5h, sat) * step(0.25h, i.c.g); return o;
            }
            half4 frag (V i) : SV_Target
            {
                half3 n = normalize(i.n), v = normalize(_WorldSpaceCameraPos - i.ws); half brush = BBrush(i.os * 2.2);
                half3 c = BShade(i.c.rgb, n, v, i.ws + float3(0, 2, 0), i.c.a, 1, brush, 0.5h);
                half3 r = reflect(-v, n); half up = smoothstep(-0.25h, 0.35h, r.y + (brush - 0.5h) * 0.25h);
                half3 env = lerp(_AmbGround.rgb * 0.6h, BSky(r) * 1.15h, up); env = lerp(dot(env, half3(0.3h, 0.55h, 0.15h)) * half3(1.12h, 1.0h, 0.84h), env, 0.35h); half glint = smoothstep(0.86h, 0.95h, dot(r, (half3)_KeyDir.xyz) + (brush - 0.5h) * 0.07h);
                half3 shine = i.c.rgb * env * 1.35h + (_KeyLight.rgb * 0.8h + 0.15h) * glint; half f = 1 - saturate(dot(n, v));
                c = lerp(c, shine, i.metal * i.c.a * (0.30h + 0.35h * f)); c += (_KeyLight.rgb * 0.7h + 0.1h) * (glint * i.metal * 0.55h);
                // oilskin and rubber get a small soft highlight
                c += _KeyLight.rgb * ((1 - i.metal) * 0.10h * smoothstep(0.80h, 0.96h, dot(r, (half3)_KeyDir.xyz)));
                return half4(c, 1);
            }
            ENDHLSL
        }
    }
}
