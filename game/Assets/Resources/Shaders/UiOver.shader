// Lays the interface over a captured frame (Ui.Photograph). The interface was rendered on black and on white, so what
// shows through is known exactly: frame * (white - black) + black.
Shader "Bumber/UiOver"
{
    Properties { _MainTex ("On black", 2D) = "black" {} _White ("On white", 2D) = "white" {} }
    HLSLINCLUDE
    #include "UnityCG.cginc"
    sampler2D _MainTex, _White;
    struct v2f { float4 pos : SV_POSITION; float2 uv : TEXCOORD0; };
    v2f vert (appdata_img v) { v2f o; o.pos = UnityObjectToClipPos(v.vertex); o.uv = v.texcoord; return o; }
    ENDHLSL
    SubShader
    {
        Cull Off ZWrite Off ZTest Always
        Pass { Blend DstColor Zero
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            half4 frag (v2f i) : SV_Target { return half4(saturate(tex2D(_White, i.uv).rgb - tex2D(_MainTex, i.uv).rgb), 1); }
            ENDHLSL }
        Pass { Blend One One
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            half4 frag (v2f i) : SV_Target { return half4(tex2D(_MainTex, i.uv).rgb, 0); }
            ENDHLSL }
    }
}
