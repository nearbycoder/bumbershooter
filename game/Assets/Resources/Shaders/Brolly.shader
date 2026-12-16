// Every umbrella in the game. Shape and folding: Brolly.hlsl. The fourteen cloths: BrollyCloth.hlsl. Driven by World/BrollyLook.cs.
Shader "Bumber/Brolly"
{
    Properties
    {
        _Dome ("Dome: start slope, end slope, rib length, top", Vector) = (.1, .8, 1.1, .3)
        _Link ("Linkage: stretcher joint along the rib, stretcher length, half panel angle", Vector) = (.45, .4, .3927, 0)
        _Body ("Body: thinness, gloss, pulse", Vector) = (1, 0, 0, 0)
        [HideInInspector] _Src ("", Float) = 1 [HideInInspector] _Dst ("", Float) = 0 [HideInInspector] _ZW ("", Float) = 1
    }
    SubShader
    {
        Tags { "RenderPipeline" = "UniversalPipeline" "RenderType" = "Opaque" "Queue" = "Geometry" }
        Pass
        {
            Tags { "LightMode" = "UniversalForward" }
            Cull Off Blend [_Src] [_Dst] ZWrite [_ZW]
            HLSLPROGRAM
            #pragma target 3.5
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_instancing
            #pragma instancing_options assumeuniformscaling nolightprobe nolightmap nolodfade
            #pragma multi_compile_local_fragment K0 K1 K2 K3 K4 K5 K6 K7 K8 K9 K10 K11 K12 K13
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Bumber.hlsl"
            #include "Brolly.hlsl"
            ENDHLSL
        }
    }
}
