Shader "Custom/RepeatedAlphaFallback"
{
    Properties
    {
        _VisibleLength ("Visible Length", Float) = 0.15
        _InvisibleLength ("Invisible Length", Float) = 0.10
    }
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "Queue"="Transparent" "RenderType"="Transparent" }
        Pass
        {
            Tags { "LightMode"="SRPDefaultUnlit" }
            Blend SrcAlpha OneMinusSrcAlpha
            ZWrite Off
            Cull Off
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            CBUFFER_START(UnityPerMaterial)
                float _VisibleLength;
                float _InvisibleLength;
            CBUFFER_END
            struct Attributes { float4 positionOS : POSITION; float2 uv : TEXCOORD0; };
            struct Varyings { float4 positionCS : SV_POSITION; float2 uv : TEXCOORD0; };
            Varyings vert(Attributes IN)
            {
                Varyings OUT;
                OUT.positionCS = TransformObjectToHClip(IN.positionOS.xyz);
                OUT.uv = IN.uv;
                return OUT;
            }
            half4 frag(Varyings IN) : SV_Target
            {
                float v = max(_VisibleLength, 0.0);
                float g = max(_InvisibleLength, 0.0);
                float period = max(v + g, 0.000001);
                float phase = frac(IN.uv.x / period) * period;
                float a = v <= 0.0 ? 0.0 : (g <= 0.0 ? 1.0 : (phase < v ? 1.0 : 0.0));
                return half4(1, 1, 1, a);
            }
            ENDHLSL
        }
    }
}
