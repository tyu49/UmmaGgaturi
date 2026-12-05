Shader "LatteLover/Effects/InfectionZone"
{
    Properties
    {
        [PerRendererData] _MainTex("Sprite",2D)="white"{}
        _FillColor("Fill",Color)=(0.47,0.06,0.75,0.38)
        _BorderColor("Border",Color)=(0.88,0.38,1,0.95)
        _Active("Active Fill",Range(0,1))=0
        _Opacity("Opacity",Range(0,1))=1
        _NoiseTime("Noise Time",Float)=0
        _PixelDensity("Pixel Density",Float)=80
        _BorderWidth("Border Width",Range(0.005,0.1))=0.018
    }
    SubShader
    {
        Tags { "Queue"="Transparent" "RenderType"="Transparent" "RenderPipeline"="UniversalPipeline" }
        Cull Off ZWrite Off Blend SrcAlpha OneMinusSrcAlpha
        Pass
        {
            Tags { "LightMode"="Universal2D" }
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            struct Attributes { float3 positionOS:POSITION;float2 uv:TEXCOORD0; };
            struct Varyings { float4 positionCS:SV_POSITION;float2 uv:TEXCOORD0; };
            CBUFFER_START(UnityPerMaterial)
            float4 _FillColor,_BorderColor;
            float _Active,_Opacity,_NoiseTime,_PixelDensity,_BorderWidth;
            CBUFFER_END
            Varyings vert(Attributes v){Varyings o;o.positionCS=TransformObjectToHClip(v.positionOS);o.uv=v.uv;return o;}
            float hash(float2 p){return frac(sin(dot(p,float2(127.1,311.7)))*43758.5453);}
            half4 frag(Varyings i):SV_Target
            {
                float2 p=i.uv-.5;
                float d=length(p),edge=max(fwidth(d),.002);
                float inside=1-smoothstep(.46-edge,.46+edge,d);
                float ring=(1-smoothstep(_BorderWidth,_BorderWidth+edge,abs(d-.46)));
                float2 cell=floor(i.uv*max(8,_PixelDensity));
                float frame=floor(_NoiseTime*8);
                float noise=hash(cell+float2(frame,frame*3));
                float glitch=step(.90,noise)*.24+step(.98,hash(float2(floor(cell.y/3),frame)))*.22;
                float fillAlpha=inside*_Active*_FillColor.a*(.72+noise*.28);
                float pulse=.8+.2*sin(_NoiseTime*4);
                float borderAlpha=ring*_BorderColor.a*lerp(pulse,1,_Active);
                float3 fill=lerp(_FillColor.rgb,_BorderColor.rgb,glitch);
                return half4(lerp(fill,_BorderColor.rgb,saturate(ring)),saturate(max(fillAlpha,borderAlpha))*_Opacity);
            }
            ENDHLSL
        }
        // Forward renderer fallback for the same prefab outside a 2D Renderer.
        Pass
        {
            Tags { "LightMode"="SRPDefaultUnlit" }
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            struct A{float3 p:POSITION;float2 uv:TEXCOORD0;};struct V{float4 p:SV_POSITION;float2 uv:TEXCOORD0;};
            CBUFFER_START(UnityPerMaterial)
            float4 _FillColor,_BorderColor;float _Active,_Opacity,_NoiseTime,_PixelDensity,_BorderWidth;
            CBUFFER_END
            V vert(A a){V v;v.p=TransformObjectToHClip(a.p);v.uv=a.uv;return v;}
            half4 frag(V v):SV_Target
            {
                float d=length(v.uv-.5),e=max(fwidth(d),.002);
                float ring=1-smoothstep(_BorderWidth,_BorderWidth+e,abs(d-.46));
                float inside=1-smoothstep(.46-e,.46+e,d);
                float n=frac(sin(dot(floor(v.uv*_PixelDensity)+floor(_NoiseTime*8),float2(127.1,311.7)))*43758.5453);
                return half4(lerp(_FillColor.rgb,_BorderColor.rgb,ring),max(inside*_Active*_FillColor.a*(.7+n*.3),ring*_BorderColor.a)*_Opacity);
            }
            ENDHLSL
        }
    }
}
