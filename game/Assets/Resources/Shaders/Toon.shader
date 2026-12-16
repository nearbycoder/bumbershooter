// The one material for every painted model. Vertex colour = albedo (sRGB), alpha = ambient occlusion, key colours are swapped (docs/DESIGN.md).
Shader "Bumber/Toon"
{
    Properties
    {
        _KeyA ("Key A", Color) = (1,.4,.5,1) _KeyB ("Key B", Color) = (.4,.8,.5,1) _KeyC ("Key C", Color) = (.3,.5,.9,1)
        _Color ("Tint", Color) = (1,1,1,1)
        _Glow ("Glow", Float) = 0
        _Wet ("Wetness", Range(0,1)) = 1
        _Sway ("Cloth sway", Float) = 0
        _Leaf ("Leaves: light through, trees that bend", Float) = 0
        [Enum(UnityEngine.Rendering.CullMode)] _Cull ("Cull", Float) = 2
    }
    SubShader
    {
        Tags { "RenderPipeline" = "UniversalPipeline" "RenderType" = "Opaque" "Queue" = "Geometry" }
        HLSLINCLUDE
        #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
        #include "Bumber.hlsl"

        // Instanced draws may pass _KeyA, _KeyB, _KeyC as linear Vector4 arrays in a MaterialPropertyBlock.
        #if defined(UNITY_INSTANCING_ENABLED)
            CBUFFER_START(UnityPerMaterial) half4 _Color; half _Glow, _Wet, _Sway, _Leaf, _Cull; CBUFFER_END
            UNITY_INSTANCING_BUFFER_START(Keys)
                UNITY_DEFINE_INSTANCED_PROP(half4, _KeyA) UNITY_DEFINE_INSTANCED_PROP(half4, _KeyB) UNITY_DEFINE_INSTANCED_PROP(half4, _KeyC)
            UNITY_INSTANCING_BUFFER_END(Keys)
            #define KEY(name) UNITY_ACCESS_INSTANCED_PROP(Keys, name).rgb
        #else
            CBUFFER_START(UnityPerMaterial) half4 _Color; half _Glow, _Wet, _Sway, _Leaf, _Cull; half4 _KeyA, _KeyB, _KeyC; CBUFFER_END
            #define KEY(name) name.rgb
        #endif

        // World/Troupe.cs: one mesh, many moving parts. q = flicker seed, glow, sway, number of the part; _Bones = three rows of each part's matrix.
        #if defined(_PUPPET)
            CBUFFER_START(Puppet) float4 _Bones[192]; CBUFFER_END
            float3x4 Bone(float4 q) { int i = (int)(q.w + 0.5) * 3; return float3x4(_Bones[i], _Bones[i + 1], _Bones[i + 2]); }
            float3 World(float3 os, float4 q) { return mul(Bone(q), float4(os, 1)); }
            float3 WorldNormal(float3 n, float4 q) { float3x3 m = (float3x3)Bone(q), t = transpose(m); return normalize(mul(m, n / max(float3(dot(t[0], t[0]), dot(t[1], t[1]), dot(t[2], t[2])), 1e-6)) + float3(0, 1e-6, 0)); }
            #define SWAY(q) q.z
            #define GLOW(q) (_Glow * q.y)
        #else
            float3 World(float3 os, float4 q) { return TransformObjectToWorld(os); }
            float3 WorldNormal(float3 n, float4 q) { return TransformObjectToWorldNormal(n); }
            #define SWAY(q) _Sway
            #define GLOW(q) _Glow
        #endif

        // Cloth hangs from its own origin: the further from it, the more the wind takes it.
        float3 Placed(float3 os, float4 q)
        {
            float3 p = World(os, q); float sway = SWAY(q);
            UNITY_BRANCH if (sway > 0)
            {
                float3 o = World(float3(0, 0, 0), q); float3 from = p - o; float far = saturate(length(from) * 0.8), g = BGust(o.xz) * 0.8 + 0.25, t = _BTime.x;
                float wave = sin(t * 5.1 + dot(from, float3(2.1, 3.3, 1.7)) + o.x) * 0.22 + sin(t * 2.3 + o.z + from.y * 2.0) * 0.3;
                p.xz += (_BWind.xy * (0.45 + wave) + float2(-_BWind.y, _BWind.x) * wave * 0.5) * (far * far * g * sway); p.y += far * far * g * 0.18 * sway;
            }
            UNITY_BRANCH if (_Leaf > 0)
            {
                float h = max(0, p.y - 0.8) * 0.16, g = BGust(p.xz); float2 d = _BWind.xy * ((0.16 + 0.5 * g) * h * h) + sin(_BTime.x * float2(1.7, 2.1) + p.zx * 0.9 + p.y * 1.3) * (0.02 + 0.07 * g) * h; p.xz += d * _Leaf;
            }
            return p;
        }
        ENDHLSL

        Pass
        {
            Tags { "LightMode" = "UniversalForward" }
            Cull [_Cull]
            HLSLPROGRAM
            #pragma target 3.5
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_instancing
            #pragma multi_compile_local_vertex _ _PUPPET
            #pragma multi_compile_fragment _ _MAIN_LIGHT_SHADOWS
            struct A { float4 p : POSITION; float3 n : NORMAL; half4 c : COLOR; float4 q : TEXCOORD1; UNITY_VERTEX_INPUT_INSTANCE_ID };      // seed: glued lamps and windows carry their own flicker
            struct V { float4 p : SV_POSITION; float3 ws : TEXCOORD0; half3 n : TEXCOORD1; float3 os : TEXCOORD2; half4 c : COLOR; half glow : TEXCOORD3; };
            V vert (A i)
            {
                UNITY_SETUP_INSTANCE_ID(i);
                V o; o.ws = Placed(i.p.xyz, i.q); o.p = TransformWorldToHClip(o.ws); o.n = WorldNormal(i.n, i.q); o.os = i.p.xyz;
                o.c = BKeys(i.c, KEY(_KeyA), KEY(_KeyB), KEY(_KeyC)); o.c.rgb *= _Color.rgb;
                float3 at = TransformObjectToWorld(float3(0, 0, 0)); float s = frac(dot(at, float3(0.137, 0.71, 0.319)) + i.q.x) * 40.0;
                o.glow = GLOW(i.q) * (0.86 + 0.10 * sin(_BTime.x * 3.1 + s) + 0.08 * sin(_BTime.x * 11.3 + s * 3.0) * sin(_BTime.x * 1.7 + s));
                return o;
            }
            half4 frag (V i, bool front : SV_IsFrontFace) : SV_Target
            {
                half3 n = normalize(i.n); n = front ? n : -n;
                half3 v = normalize(_WorldSpaceCameraPos - i.ws); half brush = BBrush(i.os);
                half3 c = BShade(i.c.rgb, n, v, i.ws, i.c.a, BShadow(i.ws), brush, _Wet);
                UNITY_BRANCH if (_Leaf > 0) c += i.c.rgb * _SunGlow.rgb * (BThrough(v, (half3)_SunDir.xyz) * 1.3h * i.c.a) + i.c.rgb * _KeyLight.rgb * (saturate(-dot(n, (half3)_KeyDir.xyz)) * 0.35h * i.c.a);
                UNITY_BRANCH if (i.glow > 0.01h)
                {   // lamplight keeps its amber however bright it gets
                    half3 a = i.c.rgb; half top = max(a.r, max(a.g, a.b)) + 0.02h; c += a * (a / top) * (i.glow * (0.75h + 0.5h * brush)); half m = max(c.r, max(c.g, c.b)); c *= m > 1 ? (1 + (m - 1) * 0.3h) / m : 1;
                }
                return half4(BFog(c, i.ws), 1);
            }
            ENDHLSL
        }
        Pass
        {
            Tags { "LightMode" = "ShadowCaster" }
            ColorMask 0 Cull [_Cull]
            HLSLPROGRAM
            #pragma target 3.5
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_instancing
            #pragma multi_compile_local_vertex _ _PUPPET
            float3 _LightDirection;
            struct A { float4 p : POSITION; float3 n : NORMAL; float4 q : TEXCOORD1; UNITY_VERTEX_INPUT_INSTANCE_ID };
            float4 vert (A i) : SV_POSITION { UNITY_SETUP_INSTANCE_ID(i); return ApplyShadowClamping(TransformWorldToHClip(ApplyShadowBias(Placed(i.p.xyz, i.q), WorldNormal(i.n, i.q), _LightDirection))); }
            half4 frag () : SV_Target { return 0; }
            ENDHLSL
        }
        Pass
        {
            Tags { "LightMode" = "DepthOnly" }
            ColorMask R Cull [_Cull]
            HLSLPROGRAM
            #pragma target 3.5
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_instancing
            #pragma multi_compile_local_vertex _ _PUPPET
            struct A { float4 p : POSITION; float4 q : TEXCOORD1; UNITY_VERTEX_INPUT_INSTANCE_ID };
            struct V { float4 p : SV_POSITION; };
            V vert (A i) { UNITY_SETUP_INSTANCE_ID(i); V o; o.p = TransformWorldToHClip(Placed(i.p.xyz, i.q)); return o; }
            half4 frag (V i) : SV_Target { return i.p.z; }
            ENDHLSL
        }
    }
}
