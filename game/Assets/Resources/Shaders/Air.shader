// Soft see-through things: mist sheets, shimmer in the updraughts, swirls on the water, lamp halos, shafts of light, lightning.
// Vertex colour alpha is the shape, the paint texture breaks it up, uv1 is a corner offset for things that face the camera.
Shader "Bumber/Air"
{
    Properties
    {
        _Tint ("Tint, linear", Vector) = (1,1,1,1)
        _Paint ("Tile xy, scroll zw", Vector) = (1,1,0,0)
        _Blend ("Additive, broken up by paint, round, fogged", Vector) = (0,1,0,1)
        _Turn ("Fades where it turns its side to you", Float) = 0
    }
    SubShader
    {
        Tags { "RenderPipeline" = "UniversalPipeline" "RenderType" = "Transparent" "Queue" = "Transparent" }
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
            CBUFFER_START(UnityPerMaterial) half4 _Tint; float4 _Paint; half4 _Blend; half _Turn; CBUFFER_END
            struct A { float3 p : POSITION; float2 uv : TEXCOORD0; float2 corner : TEXCOORD1; half4 c : COLOR; };
            struct V { float4 p : SV_POSITION; float2 uv : TEXCOORD0; half4 c : COLOR; float3 ws : TEXCOORD1; };
            V vert (A i)
            {
                V o; o.ws = TransformObjectToWorld(i.p); o.ws += UNITY_MATRIX_V[0].xyz * i.corner.x + UNITY_MATRIX_V[1].xyz * i.corner.y; o.p = TransformWorldToHClip(o.ws); o.uv = i.uv; o.c = i.c; return o;
            }
            half4 frag (V i) : SV_Target
            {
                half a = i.c.a * _Tint.a; float2 q = i.uv * _Paint.xy + _Paint.zw * _BTime.x;
                half2 paint = SAMPLE_TEXTURE2D(_BPaint, sampler_BPaint, q).ra; half other = SAMPLE_TEXTURE2D(_BPaint, sampler_BPaint, q * 0.5 + float2(0.31, 0.17) - _Paint.zw * _BTime.x * 0.4).a;
                half broken = smoothstep(0.28h, 0.85h, paint.y * 0.55h + other * 0.5h + (paint.x - 0.5h) * 0.22h); a *= lerp(1, broken, _Blend.y);
                half2 r = (half2)i.uv * 2 - 1; half disc = saturate(1 - dot(r, r)); a *= lerp(1, disc * disc * disc, _Blend.z);
                UNITY_BRANCH if (_Turn > 0) { half t = abs(dot(normalize(cross(ddx(i.ws), ddy(i.ws))), normalize(_WorldSpaceCameraPos - i.ws))); a *= smoothstep(0.15h, 0.85h, t); }
                half3 c = i.c.rgb * _Tint.rgb; half air = BAir(i.ws); c = lerp(c, lerp(BSky(normalize(i.ws - _WorldSpaceCameraPos)), c, air), _Blend.w * (1 - _Blend.x)); a *= lerp(1, air, _Blend.w * _Blend.x);
                return half4(c * a, a * (1 - _Blend.x));
            }
            ENDHLSL
        }
    }
}
