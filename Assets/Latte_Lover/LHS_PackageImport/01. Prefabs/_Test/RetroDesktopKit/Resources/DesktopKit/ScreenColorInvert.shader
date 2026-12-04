Shader "LatteLover/Effects/ScreenColorInvert"
{
    Properties
    {
        [PerRendererData] _MainTex ("Sprite Texture", 2D) = "white" {}
        _Amount ("Inversion Amount", Range(0,1)) = 0
    }
    SubShader
    {
        Tags { "Queue"="Overlay" "RenderType"="Transparent" "IgnoreProjector"="True" "CanUseSpriteAtlas"="True" }
        Pass
        {
            Cull Off ZWrite Off ZTest Always
            // out = amount * (1 - destination) + destination * (1 - amount).
            // Blending against the final target also includes Screen Space Overlay UI.
            Blend OneMinusDstColor OneMinusSrcAlpha
            ColorMask RGB
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"
            float _Amount;
            float4 vert(float4 p : POSITION) : SV_POSITION { return UnityObjectToClipPos(p); }
            float4 frag() : SV_Target { float a=saturate(_Amount);return float4(a,a,a,a); }
            ENDCG
        }
    }
}
