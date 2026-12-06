Shader "TYU/UI/ILOVEYOU Warning Noise"
{
    Properties
    {
        [PerRendererData] _MainTex ("Sprite Texture", 2D) = "white" {}
        _Tint ("Noise Color", Color) = (1, 0.24, 0.34, 1)
        _DropoutTint ("Dark Streak Color", Color) = (0.09, 0.012, 0.034, 1)
        _Intensity ("Noise Intensity", Range(0, 1)) = 0.75
        _NoiseSpeed ("Noise Updates Per Second", Range(0, 30)) = 12

        _StencilComp ("Stencil Comparison", Float) = 8
        _Stencil ("Stencil ID", Float) = 0
        _StencilOp ("Stencil Operation", Float) = 0
        _StencilWriteMask ("Stencil Write Mask", Float) = 255
        _StencilReadMask ("Stencil Read Mask", Float) = 255
        _ColorMask ("Color Mask", Float) = 15
        [Toggle(UNITY_UI_ALPHACLIP)] _UseUIAlphaClip ("Use Alpha Clip", Float) = 0
    }

    SubShader
    {
        Tags { "Queue"="Transparent" "IgnoreProjector"="True" "RenderType"="Transparent" }

        Stencil
        {
            Ref [_Stencil]
            Comp [_StencilComp]
            Pass [_StencilOp]
            ReadMask [_StencilReadMask]
            WriteMask [_StencilWriteMask]
        }

        Cull Off
        Lighting Off
        ZWrite Off
        ZTest [unity_GUIZTestMode]
        Blend One OneMinusSrcAlpha
        ColorMask [_ColorMask]

        Pass
        {
            CGPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma multi_compile_local _ UNITY_UI_CLIP_RECT
            #pragma multi_compile_local _ UNITY_UI_ALPHACLIP
            #include "UnityCG.cginc"
            #include "UnityUI.cginc"

            struct Attributes
            {
                float4 position : POSITION;
                float2 uv : TEXCOORD0;
                fixed4 color : COLOR;
            };

            struct Varyings
            {
                float4 position : SV_POSITION;
                float2 uv : TEXCOORD0;
                float2 localPosition : TEXCOORD1;
                fixed4 color : COLOR;
            };

            sampler2D _MainTex;
            fixed4 _Tint;
            fixed4 _DropoutTint;
            float _Intensity;
            float _NoiseSpeed;
            float4 _ClipRect;

            Varyings Vert(Attributes input)
            {
                Varyings output;
                output.position = UnityObjectToClipPos(input.position);
                output.uv = input.uv;
                output.localPosition = input.position.xy;
                output.color = input.color;
                return output;
            }

            float Hash(float2 cell)
            {
                cell = frac(cell * float2(0.1031, 0.11369));
                cell += dot(cell, cell.yx + 33.33);
                return frac((cell.x + cell.y) * cell.x);
            }

            fixed4 Frag(Varyings input) : SV_Target
            {
                float tick = floor(_Time.y * _NoiseSpeed);
                float grain = Hash(floor(input.uv * float2(280, 54)) + tick * float2(13, 7));
                float scanline = step(0.72, frac(input.uv.y * 29));

                float row = floor(input.uv.y * 30);
                float streakStart = Hash(float2(row + 71, tick));
                float streakWidth = lerp(0.1, 0.55, Hash(float2(row + 19, tick)));
                float streak = step(0.84, Hash(float2(row, tick)))
                    * step(streakStart, input.uv.x)
                    * (1 - step(streakStart + streakWidth, input.uv.x));

                float movingLine = step(0.96, frac(input.uv.y - _Time.y * 0.8));
                float strength = (0.14 * grain * grain + 0.06 * scanline + 0.13 * movingLine + 0.27 * streak);
                fixed4 tint = lerp(_Tint, _DropoutTint, streak);
                fixed4 spriteSample = tex2D(_MainTex, input.uv);
                float alpha = min(strength * _Intensity, 0.4) * input.color.a * tint.a * spriteSample.a;

                #ifdef UNITY_UI_CLIP_RECT
                alpha *= UnityGet2DClipping(input.localPosition, _ClipRect);
                #endif

                #ifdef UNITY_UI_ALPHACLIP
                clip(alpha - 0.001);
                #endif

                return fixed4(tint.rgb * input.color.rgb * alpha, alpha);
            }
            ENDCG
        }
    }
}
