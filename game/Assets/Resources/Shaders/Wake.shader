// The wake of a frog in a hurry, one instance per jump (Wakes.cs). The mesh is a set of strips from 0 to 1 along the way:
// uv.x 0 = foam lying on the water, 1 = a curtain of spray on either side, 2 = a brush stroke in her colour that faces the camera.
// _A: start, age now.  _B: end, age she needs to get there.  _Look: spray, height of the arc, stroke width, sideways bow.  _Tint: her colour, seed. Ages count in lifetimes.
Shader "Bumber/Wake"
{
    SubShader
    {
        Tags { "RenderPipeline" = "UniversalPipeline" "RenderType" = "Transparent" "Queue" = "Transparent+40" "IgnoreProjector" = "True" }
        Pass
        {
            Tags { "LightMode" = "UniversalForward" }
            Blend One OneMinusSrcAlpha ZWrite Off Cull Off
            HLSLPROGRAM
            #pragma target 3.5
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_instancing
            #pragma instancing_options assumeuniformscaling nolightprobe nolightmap
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Bumber.hlsl"
            UNITY_INSTANCING_BUFFER_START(Props)
                UNITY_DEFINE_INSTANCED_PROP(float4, _A) UNITY_DEFINE_INSTANCED_PROP(float4, _B) UNITY_DEFINE_INSTANCED_PROP(float4, _Look) UNITY_DEFINE_INSTANCED_PROP(float4, _Tint)
            UNITY_INSTANCING_BUFFER_END(Props)
            struct I { float3 p : POSITION; float2 uv : TEXCOORD0; UNITY_VERTEX_INPUT_INSTANCE_ID };
            struct V { float4 p : SV_POSITION; float4 at : TEXCOORD0; float3 look : TEXCOORD1; half4 tint : COLOR; half3 day : TEXCOORD2; float4 air : TEXCOORD3; };

            V vert (I i)
            {
                UNITY_SETUP_INSTANCE_ID(i); V o; float4 a = UNITY_ACCESS_INSTANCED_PROP(Props, _A), b = UNITY_ACCESS_INSTANCED_PROP(Props, _B), k = UNITY_ACCESS_INSTANCED_PROP(Props, _Look), tint = UNITY_ACCESS_INSTANCED_PROP(Props, _Tint);
                float there = min(1, a.w / b.w), x = i.p.x * there, age = saturate(a.w - x * b.w); float3 way = b.xyz - a.xyz; float len = max(0.01, length(way)); float3 dir = way / len, side = float3(dir.z, 0, -dir.x);
                float arc = 4 * x * (1 - x), high = k.y * arc; float3 mid = a.xyz + way * x + side * (k.w * arc) + float3(0, high, 0);
                float hit = k.x * saturate(1.25 - high * 1.6) * (0.55 + 0.75 * exp(-x * len * 0.55)) * saturate((1 - age) * 4), across = i.p.y, up = i.p.z;        // hardest where she pushed off
                float3 ws; float dist = length(mid - _WorldSpaceCameraPos), far = 1 + max(0, dist - 10) * 0.02, wide = 0;
                if (i.uv.x < 0.5) { wide = (0.10 + 0.95 * age) * min(1, hit * 2) * far; ws = float3(mid.x, 0.035, mid.z) + side * (across * wide); }
                else if (i.uv.x < 1.5)
                {   // up fast, down slowly, leaning out all the while
                    float rise = sin(3.14159 * pow(age, 0.45)), tall = hit * rise * far; ws = float3(mid.x, 0.01 + up * tall * 1.25, mid.z) + side * (across * (0.05 + 0.30 * age + up * up * tall * (0.45 + 0.5 * age))) - dir * (up * tall * 0.55); wide = tall;
                }
                else { wide = k.z * far * sqrt(saturate(1 - age * 1.4)) * smoothstep(0, 0.12, x + 0.03); ws = mid + float3(0, 0.26, 0); ws += normalize(cross(dir, ws - _WorldSpaceCameraPos)) * (across * wide); }
                o.p = TransformWorldToHClip(ws); o.at = float4(x * len, across, up, age); o.look = float3(i.uv.x, tint.w * 17, saturate(wide * 12)); o.tint = half4(tint.rgb, saturate(i.uv.x < 1.5 ? dist * 0.8 - 0.6 : dist * 0.22 - 0.9));              // her colour only from afar: up close it would be a plank
                o.day = _AmbSky.rgb * 0.75h + _KeyLight.rgb * 0.55h + _Flash.rgb * 0.5h; o.air = float4(BSky(normalize(ws - _WorldSpaceCameraPos) * float3(1, 0.6, 1)), BAir(ws));
                return o;
            }

            half4 frag (V i) : SV_Target
            {
                half age = i.at.w, up = i.at.z, r = abs(i.at.y), a; half3 c, foam = half3(0.86, 0.93, 0.95) * i.day;
                if (i.look.x < 0.5)
                {
                    half4 n = SAMPLE_TEXTURE2D(_BPaint, sampler_BPaint, float2(i.at.x * 0.22 + i.look.y, i.at.y * 0.21)); half rail = smoothstep(0.45h, 0.8h, r) * smoothstep(1.0h, 0.9h, r), churn = (1 - r) * (1 - age * 2.2h);
                    a = smoothstep(0.50h, 0.66h, max(rail, churn) * 0.75h + (n.r - 0.5h) * 1.5h + 0.32h - age * 0.75h) * 0.9h; c = foam;
                }
                else if (i.look.x < 1.5)
                {
                    half clump = SAMPLE_TEXTURE2D(_BPaint, sampler_BPaint, float2(i.at.x * 0.21 + i.look.y, up * 0.17 + i.at.y * 0.31)).a - 0.5h, fleck = SAMPLE_TEXTURE2D(_BPaint, sampler_BPaint, float2(i.at.x * 0.55 - i.look.y + up * 0.25, up * 0.34 - age * 0.5 + i.at.y * 0.4)).r - 0.5h;
                    half body = clump * 1.5h + fleck * 1.5h + 0.95h - up * 0.80h - age * 0.95h;
                    a = smoothstep(0.34h, 0.48h, body); c = lerp(foam * lerp(half3(0.50, 0.64, 0.72), i.tint.rgb * 1.2h, 0.22h), foam * 1.06h, smoothstep(0.42h, 0.72h, body - up * 0.12h));
                }
                else
                {
                    half n = SAMPLE_TEXTURE2D(_BPaint, sampler_BPaint, float2(i.at.x * 0.07 + i.look.y, i.at.y * 0.19)).g - 0.5h; half body = (1 - r) * 1.5h + n * 1.6h - age * 1.5h;
                    a = smoothstep(0.02h, 0.2h, body); c = lerp(i.tint.rgb * (0.35h + 0.65h * i.day), 1.0h, smoothstep(0.75h, 1.15h, body + (1 - age) * 0.12h) * 0.85h);
                }
                a *= i.tint.a * i.look.z; return half4(lerp((half3)i.air.rgb, c, (half)i.air.w) * a, a);
            }
            ENDHLSL
        }
    }
}
