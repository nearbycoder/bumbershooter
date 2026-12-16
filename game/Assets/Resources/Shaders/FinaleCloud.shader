// The cloud sea of the ending: sculpted clouds standing in a flat one, gold where the sun reaches them, lilac in the folds, all melting into one another at the foot.
Shader "Bumber/FinaleCloud"
{
    Properties
    {
        _Lit ("Lit, linear", Vector) = (1,.95,.8,1) _Body ("Body, linear", Vector) = (1,.8,.7,1) _Shade ("Shade, linear", Vector) = (.6,.5,.75,1)
        _Sea ("Level, depth of the melt, puff, flat", Vector) = (0,4,.12,0)
    }
    SubShader
    {
        Tags { "RenderPipeline" = "UniversalPipeline" "RenderType" = "Opaque" "Queue" = "Geometry+10" }
        Pass
        {
            Tags { "LightMode" = "UniversalForward" }
            HLSLPROGRAM
            #pragma target 3.5
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_instancing
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Bumber.hlsl"
            CBUFFER_START(UnityPerMaterial) half4 _Lit, _Body, _Shade; float4 _Sea; CBUFFER_END
            struct A { float4 p : POSITION; float3 n : NORMAL; half4 c : COLOR; UNITY_VERTEX_INPUT_INSTANCE_ID };
            struct V { float4 p : SV_POSITION; float3 ws : TEXCOORD0; half3 n : TEXCOORD1; half ao : TEXCOORD2; };
            V vert (A i)
            {
                UNITY_SETUP_INSTANCE_ID(i);
                V o; o.ws = TransformObjectToWorld(i.p.xyz); o.n = TransformObjectToWorldNormal(i.n); o.ao = i.c.a;
                o.ws += o.n * (sin(_BTime.x * 0.35 + dot(o.ws, float3(0.11, 0.17, 0.13))) * _Sea.z); o.p = TransformWorldToHClip(o.ws); return o;
            }
            half4 frag (V i) : SV_Target
            {
                half3 n = normalize(i.n); half3 v = normalize(_WorldSpaceCameraPos - i.ws); half brush = BBrush(i.ws * 0.22), soft = SAMPLE_TEXTURE2D(_BPaint, sampler_BPaint, i.ws.xz * 0.011).a;
                n = normalize(lerp(n, half3((brush - 0.5h) * 0.5h, 1, (soft - 0.5h) * 0.9h), _Sea.w));
                half d = dot(n, (half3)_KeyDir.xyz) * 0.5h + 0.5h + (brush - 0.5h) * 0.09h, up = saturate(n.y * 0.5h + 0.5h);
                half3 c = lerp(_Shade.rgb, _Body.rgb, smoothstep(0.26h, 0.56h, d * 0.75h + up * 0.25h)); c = lerp(c, _Lit.rgb, smoothstep(0.56h, 0.86h, d)); c *= lerp(0.86h, 1.0h, i.ao);
                half through = saturate(dot(-v, (half3)_SunDir.xyz)); half edge = 1 - saturate(dot(n, v)); c += _SunGlow.rgb * (through * through * through * edge * edge * 0.8h);      // light leaks round the edges towards the sun
                half3 flat_ = lerp(_Shade.rgb, _Body.rgb, 0.45h + 0.5h * soft) * 0.97h; c = lerp(flat_, c, smoothstep(0.0h, 1.0h, saturate((i.ws.y - _Sea.x) / _Sea.y + (brush - 0.5h) * 0.25h + _Sea.w)));
                return half4(BFog(c, i.ws), 1);
            }
            ENDHLSL
        }
        Pass
        {
            Tags { "LightMode" = "DepthOnly" }
            ColorMask R
            HLSLPROGRAM
            #pragma target 3.5
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_instancing
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            struct A { float4 p : POSITION; UNITY_VERTEX_INPUT_INSTANCE_ID };
            struct V { float4 p : SV_POSITION; };
            V vert (A i) { UNITY_SETUP_INSTANCE_ID(i); V o; o.p = TransformObjectToHClip(i.p.xyz); return o; }
            half4 frag (V i) : SV_Target { return i.p.z; }
            ENDHLSL
        }
    }
}
