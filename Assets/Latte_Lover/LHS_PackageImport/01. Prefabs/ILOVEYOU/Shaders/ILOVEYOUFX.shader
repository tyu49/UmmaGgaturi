Shader "LatteLover/Particles/ILOVEYOU"
{
    Properties
    {
        [HDR] _Tint("Tint", Color)=(1,0.2,0.5,1)
        _MainTex("Sprite", 2D)="white"{}
        _Mode("Mode", Float)=0
        _Emission("Glow", Range(0,30))=3
        _Seed("Seed", Float)=0
        _Clock("Preview Clock", Float)=-1
        _FlowSpeed("Forward Flow", Float)=0.3
    }
    SubShader
    {
        Tags { "Queue"="Transparent" "RenderType"="Transparent" }
        Cull Off ZWrite Off
        Blend SrcAlpha One, One OneMinusSrcAlpha
        Pass
        {
            Tags { "LightMode"="SRPDefaultUnlit" }
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            struct A { float3 p:POSITION; float4 c:COLOR; float2 uv:TEXCOORD0; };
            struct V { float4 p:SV_POSITION; float4 c:COLOR; float2 uv:TEXCOORD0; };
            TEXTURE2D(_MainTex); SAMPLER(sampler_MainTex);
            CBUFFER_START(UnityPerMaterial)
            float4 _Tint; float _Mode,_Emission,_Seed,_Clock,_FlowSpeed;
            CBUFFER_END
            V vert(A i) { V o; o.p=TransformObjectToHClip(i.p); o.c=i.c; o.uv=i.uv; return o; }
            float hash(float2 p) { return frac(sin(dot(p,float2(127.1,311.7)))*43758.5453); }
            float noise(float2 p) { float2 k=floor(p),f=frac(p);f=f*f*(3-2*f);return lerp(lerp(hash(k),hash(k+float2(1,0)),f.x),lerp(hash(k+float2(0,1)),hash(k+1),f.x),f.y); }
            half4 frag(V i):SV_Target
            {
                float2 p=i.uv*2-1;
                float r=length(p), t=(_Clock<0?_Time.y:_Clock)+_Seed;
                float alpha=0,hot=0; float3 col=_Tint.rgb;
                if(_Mode<.5)
                {
                    alpha=exp(-r*r*12)+exp(-abs(p.x)*65-abs(p.y)*6)*.4+exp(-abs(p.y)*65-abs(p.x)*6)*.4;
                    hot=exp(-r*r*35);
                }
                else if(_Mode<1.5||(_Mode>7.5&&_Mode<8.5))
                {
                    half4 tex=SAMPLE_TEXTURE2D(_MainTex,sampler_MainTex,i.uv);
                    alpha=tex.a;col*=tex.rgb;
                }
                else if(_Mode<2.5)
                {
                    float2 q=abs((floor(p*22)+.5)/22);
                    float axes=max(step(q.x,.05)*step(q.y,.94),step(q.y,.05)*step(q.x,.94));
                    float diagonals=step(abs(q.x-q.y),.04)*step(max(q.x,q.y),.6);
                    float center=step(q.x+q.y,.3);
                    alpha=max(center,max(axes,diagonals));hot=center*.8;
                }
                else if(_Mode<3.5)
                {
                    float2 cell=floor(i.uv*float2(18,8)),f=frac(i.uv*float2(18,8));
                    float bits=step(.5,hash(cell+floor(t*13)))*step(f.x,.8)*step(f.y,.55);
                    alpha=bits*step(max(abs(p.x),abs(p.y)),.92);hot=bits*.15;
                }
                else if(_Mode<4.5)
                {
                    float edge=max(abs(p.x),abs(p.y));
                    float border=(1-smoothstep(.006,.016,abs(edge-.91)))*step(.23,hash(float2(floor(i.uv.y*30),floor(t*7))));
                    float bands=step(.85,frac((i.uv.x+i.uv.y)*15-t*.8));
                    float rows=step(.72,hash(float2(floor(i.uv.y*40),floor(t*9))));
                    float body=step(edge,.9)*(bands*.10+rows*.06);
                    alpha=(border*.55+body)*(.55+.45*sin(t*14));hot=border*.2;
                }
                else if(_Mode<5.5)
                {
                    float v=abs(p.y);float border=exp(-pow(v-.9,2)*1800);
                    float x=frac(i.uv.x*8-t*.7),arrow=step(abs(x-.6+abs(p.y)*.4),.055)*step(v,.7);
                    alpha=border*.55+step(v,.85)*(.045+arrow*.20);hot=border*.2;
                }
                else if(_Mode<6.5)
                {
                    float2 q=(floor(i.uv*float2(64,40))+.5)/float2(32,20)-1;
                    float edge=max(abs(q.x),abs(q.y));
                    float field=1-smoothstep(.77,.98,edge);
                    float bits=step(.75,hash(floor(i.uv*float2(36,23))+floor(t*8)));
                    float scan=step(.90,frac(i.uv.y*24-t*.8))*step(.45,hash(float2(floor(i.uv.y*24),floor(t*6))));
                    float filaments=exp(-pow(q.y-sin(q.x*12+t*2)*.24,2)*120)*.10;
                    float brokenEdge=(1-smoothstep(.009,.025,abs(edge-.85)))*step(.55,hash(float2(floor(i.uv.x*32),floor(t*7))));
                    alpha=(.07+bits*.18+scan*.15+filaments)*field+brokenEdge*.34;
                    hot=scan*.22+brokenEdge*.45;
                }
                else if(_Mode<7.5)
                {
                    float phase=frac(i.uv.x*2.2-t*_FlowSpeed);
                    float dash=(1-smoothstep(.28,.35,phase))*smoothstep(0,.04,phase);
                    alpha=dash*(1-smoothstep(.48,.7,abs(p.y)));
                    hot=pow(saturate(1-abs(p.y)),8)*.35;
                }
                else if(_Mode<9.5)
                {
                    float width=pow(saturate(1-p.y*p.y),2);
                    float n=noise(float2(i.uv.x*12-t*3,p.y*5));
                    float bend=sin(i.uv.x*15-t*8+n*4)*.2;
                    alpha=(n*.4+exp(-pow((p.y-bend)*13,2))*.65)*width*smoothstep(0,.08,i.uv.x)*(1-smoothstep(.7,1,i.uv.x));
                }
                else
                {
                    float n=noise(float2(i.uv.x*9-t*2,p.y*4+t*.2));
                    float bend=sin(i.uv.x*25-t*9+n*4)*.2;
                    float thin=exp(-pow((p.y-bend)*23,2));
                    float broad=exp(-pow((p.y+bend+.2)*9,2));
                    alpha=(thin*.65+broad*.4+n*.3)*pow(saturate(1-p.y*p.y),2)*smoothstep(0,.025,i.uv.x)*(1-smoothstep(.98,1,i.uv.x));hot=thin*.4;
                }
                return half4((col+hot*.55)*i.c.rgb*_Emission,saturate(alpha*_Tint.a*i.c.a));
            }
            ENDHLSL
        }
    }
}
