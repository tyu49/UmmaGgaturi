Shader "LatteLover/Particles/InfectionEnergy"
{
    Properties
    {
        [HDR] _Tint("Energy Color",Color)=(1,.2,3,1)
        _Mode("Surface / Arc / Mote / Glitch",Float)=0
        _Opacity("Opacity",Range(0,1))=1
        _EffectTime("Effect Clock",Float)=0
        _Seed("Flow Seed",Float)=0
    }
    SubShader
    {
        Tags{"Queue"="Transparent" "RenderType"="Transparent" "IgnoreProjector"="True"}
        Cull Off ZWrite Off
        Blend SrcAlpha One, One OneMinusSrcAlpha
        Pass
        {
            Tags{"LightMode"="SRPDefaultUnlit"}
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            struct A{float3 p:POSITION;float4 c:COLOR;float2 uv:TEXCOORD0;};
            struct V{float4 p:SV_POSITION;float4 c:COLOR;float2 uv:TEXCOORD0;};
            CBUFFER_START(UnityPerMaterial)
            float4 _Tint;float _Mode,_Opacity,_EffectTime,_Seed;
            CBUFFER_END
            V vert(A a){V v;v.p=TransformObjectToHClip(a.p);v.c=a.c;v.uv=a.uv;return v;}
            float hash(float2 p){return frac(sin(dot(p,float2(127.1,311.7)))*43758.5453);}
            float noise(float2 p)
            {
                float2 i=floor(p),f=frac(p);f=f*f*(3-2*f);
                return lerp(lerp(hash(i),hash(i+float2(1,0)),f.x),lerp(hash(i+float2(0,1)),hash(i+1),f.x),f.y);
            }
            float fbm(float2 p){return noise(p)*.55+noise(p*2.1+7)*.28+noise(p*4.3-3)*.17;}
            half4 frag(V i):SV_Target
            {
                float2 p=i.uv*2-1;float r=length(p),t=_EffectTime+_Seed;
                float a=atan2(p.y,p.x);float alpha=0,core=0;
                if(_Mode<.5)
                {
                    float twist=a+t*.55+r*4;
                    float2 q=float2(cos(twist),sin(twist))*r;
                    float n=fbm(q*4+float2(t*.18,-t*.12));
                    float bands=.5+.5*sin(a*3-r*19+t*1.7+n*6);
                    float veins=pow(saturate(bands),9)*smoothstep(.25,.8,n);
                    float rim=1-smoothstep(.75,1.03,r+noise(q*9+t*.2)*.09);
                    float hole=smoothstep(.03,.22,r);
                    alpha=(n*.10+veins*.65)*rim*hole;
                    core=veins*.3;
                }
                else if(_Mode<1.5)
                {
                    float wobble=(noise(p*9+t*.2)-.5)*.009;
                    float d=abs(r-.94+wobble);
                    float segments=smoothstep(.18,.55,noise(float2(a*5+t*.35,_Seed)));
                    float hot=exp(-d*d*120000);
                    float halo=exp(-d*d*1600)*.18;
                    alpha=(hot+halo)*segments*(1-smoothstep(1.03,1.1,r));core=hot*.7;
                }
                else if(_Mode<2.5)
                {
                    float dotCore=exp(-r*r*32),halo=exp(-r*r*5)*.22;
                    alpha=dotCore+halo;core=dotCore;
                }
                else if(_Mode<3.5)
                {
                    float box=(1-smoothstep(.65,1,abs(p.x)))*(1-smoothstep(.5,1,abs(p.y)));
                    float cut=step(.2,hash(float2(floor(i.uv.y*5),floor(t*9)+_Seed)));
                    alpha=box*cut;core=box*.35;
                }
                else
                {
                    alpha=pow(saturate(1-abs(p.y)),2)*sqrt(saturate(1-i.uv.x));
                    core=pow(saturate(1-abs(p.y)),8)*.3;
                }
                float3 color=(_Tint.rgb+core*1.3)*i.c.rgb;
                return half4(color,saturate(alpha*_Tint.a*i.c.a*_Opacity));
            }
            ENDHLSL
        }
    }
}
