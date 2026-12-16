// Draws a navy ink line round a portrait on a clear background (UI/Portraits.cs).
Shader "Bumber/UiInk"
{
    Properties { _MainTex ("Portrait", 2D) = "black" {} _Ink ("Ink", Color) = (.11, .137, .314, 1) _Width ("Width, texels", Float) = 20 }
    SubShader
    {
        Cull Off ZWrite Off ZTest Always
        Pass
        {
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"
            sampler2D _MainTex; float4 _MainTex_TexelSize; half4 _Ink; float _Width;
            struct v2f { float4 pos : SV_POSITION; float2 uv : TEXCOORD0; };
            v2f vert (appdata_img v) { v2f o; o.pos = UnityObjectToClipPos(v.vertex); o.uv = v.texcoord; return o; }
            half4 frag (v2f i) : SV_Target
            {
                half4 c = tex2D(_MainTex, i.uv); half near = c.a; float2 w = _MainTex_TexelSize.xy * _Width;
                for (int k = 0; k < 24; k++) { float a = k * .2618; float2 d = float2(cos(a), sin(a)) * w; near = max(near, max(tex2D(_MainTex, i.uv + d).a, tex2D(_MainTex, i.uv + d * .5).a)); }
                return half4(lerp(_Ink.rgb, c.rgb, c.a), near);
            }
            ENDHLSL
        }
    }
}
