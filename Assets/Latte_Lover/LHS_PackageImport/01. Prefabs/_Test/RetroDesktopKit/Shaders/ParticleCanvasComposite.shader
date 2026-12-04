Shader "LatteLover/UI/ParticleCanvasComposite"
{
    Properties
    {
        [PerRendererData] _MainTex("Particle Render",2D)="black"{}
        _StencilComp("Stencil Comparison",Float)=8
        _Stencil("Stencil ID",Float)=0
        _StencilOp("Stencil Op",Float)=0
        _StencilWriteMask("Write Mask",Float)=255
        _StencilReadMask("Read Mask",Float)=255
        _ColorMask("Color Mask",Float)=15
    }
    SubShader
    {
        Tags{"Queue"="Transparent" "RenderType"="Transparent" "IgnoreProjector"="True"}
        Stencil{Ref [_Stencil] Comp [_StencilComp] Pass [_StencilOp] ReadMask [_StencilReadMask] WriteMask [_StencilWriteMask]}
        Cull Off ZWrite Off ZTest [unity_GUIZTestMode]
        Blend One One
        ColorMask [_ColorMask]
        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_local _ UNITY_UI_CLIP_RECT
            #include "UnityCG.cginc"
            #include "UnityUI.cginc"
            struct A{float4 p:POSITION;float4 c:COLOR;float2 uv:TEXCOORD0;};struct V{float4 p:SV_POSITION;float4 local:TEXCOORD1;float4 c:COLOR;float2 uv:TEXCOORD0;};
            sampler2D _MainTex;float4 _ClipRect;
            V vert(A a){V v;v.local=a.p;v.p=UnityObjectToClipPos(a.p);v.c=a.c;v.uv=a.uv;return v;}
            fixed4 frag(V i):SV_Target
            {
                float4 c=tex2D(_MainTex,i.uv);c.rgb*=i.c.rgb;
                float opacity=i.c.a;
                #ifdef UNITY_UI_CLIP_RECT
                opacity*=UnityGet2DClipping(i.local.xy,_ClipRect);
                #endif
                return float4(c.rgb*opacity,0);
            }
            ENDCG
        }
    }
}
