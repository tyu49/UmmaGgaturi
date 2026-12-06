Shader "LatteLover/UI/ILOVEYOUCorruption"
{
    Properties
    {
        [PerRendererData] _MainTex("Sprite Texture",2D)="white"{}
        _Color("Tint",Color)=(1,1,1,1)
        _Damage("Corruption",Range(0,1))=0
        _Seed("Seed",Float)=0
        _StencilComp("Stencil Comparison",Float)=8
        _Stencil("Stencil ID",Float)=0
        _StencilOp("Stencil Operation",Float)=0
        _StencilWriteMask("Stencil Write Mask",Float)=255
        _StencilReadMask("Stencil Read Mask",Float)=255
        _ColorMask("Color Mask",Float)=15
        [Toggle(UNITY_UI_ALPHACLIP)] _UseUIAlphaClip("Alpha Clip",Float)=0
    }
    SubShader
    {
        Tags { "Queue"="Transparent" "IgnoreProjector"="True" "RenderType"="Transparent" "PreviewType"="Plane" "CanUseSpriteAtlas"="True" }
        Stencil { Ref [_Stencil] Comp [_StencilComp] Pass [_StencilOp] ReadMask [_StencilReadMask] WriteMask [_StencilWriteMask] }
        Cull Off Lighting Off ZWrite Off ZTest [unity_GUIZTestMode]
        Blend SrcAlpha OneMinusSrcAlpha
        ColorMask [_ColorMask]
        Pass
        {
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_local _ UNITY_UI_CLIP_RECT
            #pragma multi_compile_local _ UNITY_UI_ALPHACLIP
            #include "UnityCG.cginc"
            #include "UnityUI.cginc"
            struct A { float4 p:POSITION;float4 c:COLOR;float2 uv:TEXCOORD0; };
            struct V { float4 p:SV_POSITION;float4 c:COLOR;float2 uv:TEXCOORD0;float4 world:TEXCOORD1; };
            sampler2D _MainTex;float4 _Color,_ClipRect,_TextureSampleAdd;float _Damage,_Seed;
            V vert(A i) { V o;o.world=i.p;o.p=UnityObjectToClipPos(i.p);o.uv=i.uv;o.c=i.c*_Color;return o; }
            float hash(float2 p){return frac(sin(dot(p,float2(127.1,311.7)))*43758.5453);}
            half4 frag(V i):SV_Target
            {
                float tick=floor(_Time.y*14)+_Seed,row=floor(i.uv.y*42);
                float tear=step(.77,hash(float2(row,tick)))*_Damage;
                float2 uv=i.uv+float2((hash(float2(row,tick+2))-.5)*tear*.1,0);
                half4 c=(tex2D(_MainTex,uv)+_TextureSampleAdd)*i.c;
                float red=tex2D(_MainTex,uv+float2(.013*_Damage,0)).r;
                c.rgb=lerp(c.rgb,float3(max(c.r,red),c.g*.35,c.b*.6),_Damage*.65);
                float bits=step(.91,hash(floor(i.uv*float2(70,35))+tick));
                c.rgb=lerp(c.rgb,float3(.96,.05,.26),bits*_Damage*.8);
                c.a*=1-tear*step(.65,hash(float2(row,tick+4)))*.75;
                #ifdef UNITY_UI_CLIP_RECT
                c.a*=UnityGet2DClipping(i.world.xy,_ClipRect);
                #endif
                #ifdef UNITY_UI_ALPHACLIP
                clip(c.a-.001);
                #endif
                return c;
            }
            ENDHLSL
        }
    }
}
