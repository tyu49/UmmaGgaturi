Shader "LatteLover/Effects/InfectionZoneUI"
{
    Properties
    {
        [PerRendererData] _MainTex("Sprite",2D)="white"{}
        _Color("Tint",Color)=(1,1,1,1)
        _FillColor("Fill",Color)=(.47,.06,.75,.38)
        _BorderColor("Border",Color)=(.88,.38,1,.95)
        _Active("Active",Range(0,1))=0
        _Opacity("Opacity",Range(0,1))=1
        _NoiseTime("Time",Float)=0
        _PixelDensity("Pixels",Float)=80
        _BorderWidth("Border Width",Float)=.018
        _StencilComp("Stencil Comparison",Float)=8
        _Stencil("Stencil ID",Float)=0
        _StencilOp("Stencil Op",Float)=0
        _StencilWriteMask("Stencil Write Mask",Float)=255
        _StencilReadMask("Stencil Read Mask",Float)=255
        _ColorMask("Color Mask",Float)=15
    }
    SubShader
    {
        Tags{"Queue"="Transparent" "RenderType"="Transparent" "IgnoreProjector"="True" "CanUseSpriteAtlas"="True"}
        Stencil{Ref [_Stencil] Comp [_StencilComp] Pass [_StencilOp] ReadMask [_StencilReadMask] WriteMask [_StencilWriteMask]}
        Cull Off ZWrite Off ZTest [unity_GUIZTestMode]
        Blend SrcAlpha OneMinusSrcAlpha
        ColorMask [_ColorMask]
        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_local _ UNITY_UI_CLIP_RECT
            #include "UnityCG.cginc"
            #include "UnityUI.cginc"
            struct A{float4 p:POSITION;float4 color:COLOR;float2 uv:TEXCOORD0;};
            struct V{float4 p:SV_POSITION;float4 local:TEXCOORD1;float4 color:COLOR;float2 uv:TEXCOORD0;};
            float4 _Color,_FillColor,_BorderColor,_ClipRect;
            float _Active,_Opacity,_NoiseTime,_PixelDensity,_BorderWidth;
            V vert(A a){V v;v.local=a.p;v.p=UnityObjectToClipPos(a.p);v.color=a.color*_Color;v.uv=a.uv;return v;}
            float hash(float2 p){return frac(sin(dot(p,float2(127.1,311.7)))*43758.5453);}
            fixed4 frag(V i):SV_Target
            {
                float d=length(i.uv-.5),edge=max(fwidth(d),.002);
                float inside=1-smoothstep(.46-edge,.46+edge,d);
                float ring=1-smoothstep(_BorderWidth,_BorderWidth+edge,abs(d-.46));
                float2 cell=floor(i.uv*max(8,_PixelDensity));float frame=floor(_NoiseTime*8);
                float n=hash(cell+float2(frame,frame*3));
                float glitch=step(.90,n)*.24+step(.98,hash(float2(floor(cell.y/3),frame)))*.22;
                float fillAlpha=inside*_Active*_FillColor.a*(.72+n*.28);
                float pulse=.8+.2*sin(_NoiseTime*4);
                float alpha=max(fillAlpha,ring*_BorderColor.a*lerp(pulse,1,_Active))*_Opacity*i.color.a;
                #ifdef UNITY_UI_CLIP_RECT
                alpha*=UnityGet2DClipping(i.local.xy,_ClipRect);
                #endif
                return fixed4(lerp(lerp(_FillColor.rgb,_BorderColor.rgb,glitch),_BorderColor.rgb,ring)*i.color.rgb,alpha);
            }
            ENDCG
        }
    }
}
