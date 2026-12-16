// One half-card of the Stand's split-flap counter. Per instance: glyph index, blur, light. Colours and shape are made here, only the digits come from a texture.
Shader "Bumber/Flap"
{
    Properties { _MainTex ("Digits", 2D) = "black" {} _Flare ("Lamp flare", Float) = 0 }
    SubShader
    {
        Tags { "RenderPipeline" = "UniversalPipeline" "RenderType" = "Opaque" "Queue" = "AlphaTest" }
        Pass
        {
            Tags { "LightMode" = "UniversalForward" }
            Cull Off
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_instancing
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
            TEXTURE2D(_MainTex); SAMPLER(sampler_MainTex);
            CBUFFER_START(UnityPerMaterial) float4 _MainTex_ST; float _Flare; CBUFFER_END
            UNITY_INSTANCING_BUFFER_START(Props) UNITY_DEFINE_INSTANCED_PROP(float4, _Glyph) UNITY_INSTANCING_BUFFER_END(Props)
            struct A { float4 p : POSITION; float3 n : NORMAL; float2 uv : TEXCOORD0; UNITY_VERTEX_INPUT_INSTANCE_ID };
            struct V { float4 p : SV_POSITION; float2 uv : TEXCOORD0; float3 n : TEXCOORD1; nointerpolation float4 g : TEXCOORD2; };

            V vert (A i)
            {
                UNITY_SETUP_INSTANCE_ID(i); V o; o.p = TransformObjectToHClip(i.p.xyz); o.n = TransformObjectToWorldNormal(i.n); o.uv = i.uv; o.g = UNITY_ACCESS_INSTANCED_PROP(Props, _Glyph); return o;
            }

            half Digit (float index, float2 uv)
            {
                index = floor(index + .5); uv.y = clamp(uv.y, .02, .98);
                float2 cell = float2(fmod(index, 6), index < 6 ? 1 : 0); return SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, (cell + uv) / float2(6, 2)).r;
            }

            half4 frag (V i) : SV_Target
            {
                float2 uv = i.uv; float glyph = i.g.x, blur = i.g.y; half ink;
                if (blur > .01 && glyph < 10)
                {   // three passing digits smeared up and down
                    ink = 0; [unroll] for (int k = 0; k < 6; k++) { float s = k / 5. - .5; ink += Digit(fmod(glyph + k * 3, 10), uv + float2(0, s * .55 * blur)); } ink = lerp(Digit(glyph, uv), ink / 4.2, saturate(blur * 1.5));
                }
                else ink = Digit(glyph, uv);
                bool comma = glyph > 9.5 && glyph < 10.5;
                float2 q = (uv - .5) * float2(.56, 1); float2 d = abs(q) - float2(.28, .5) + .055; float edge = length(max(d, 0)) - .055;
                clip(comma ? ink - .35 : -edge);

                float seam = abs(uv.y - .5);
                half3 card = lerp(half3(.030, .036, .062), half3(.072, .084, .13), uv.y < .5 ? uv.y * 1.2 : uv.y * .9 + .1);
                card *= 1 - .6 * smoothstep(-.03, 0, edge); card = lerp(half3(.004, .004, .01), card, smoothstep(.006, .016, seam)); card += .05 * smoothstep(.03, .016, seam) * step(uv.y, .5);
                half sharp = blur > .01 ? ink : smoothstep(.3, .62, ink); half3 cream = half3(1, .86, .60);
                half3 c = comma ? cream : lerp(card, cream, sharp * smoothstep(.004, .014, seam));

                Light sun = GetMainLight(); half3 n = normalize(i.n); half3 light = sun.color * (saturate(dot(n, sun.direction)) * .55 + .18) + SampleSH(n) * .7;
                half3 own = half3(1, .82, .52) * (.34 + .9 * _Flare);                       // the two lamps over the board
                return half4(c * (light + own) * i.g.z, 1);
            }
            ENDHLSL
        }
    }
}
