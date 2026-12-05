Shader "LatteLover/Particles/CombatEnergy"
{
    Properties
    {
        [HDR] _Tint("Tint",Color)=(1,1,1,1)
        _MainTex("Sprite",2D)="white"{}
        _Mode("Mode",Float)=0
        _Seed("Seed",Float)=0
        _Clock("Preview Clock",Float)=-1
        _Tileable("Seamless Horizontal",Float)=0
        _Emission("Glow Intensity",Range(0,40))=1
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
            TEXTURE2D(_MainTex);SAMPLER(sampler_MainTex);
            CBUFFER_START(UnityPerMaterial)
            float4 _Tint;float _Mode,_Seed,_Clock,_Tileable,_Emission;
            CBUFFER_END
            V vert(A a){V o;o.p=TransformObjectToHClip(a.p);o.c=a.c;o.uv=a.uv;return o;}
            float hash(float2 p){return frac(sin(dot(p,float2(127.1,311.7)))*43758.5453);}
            float noise(float2 p){float2 i=floor(p),f=frac(p);f=f*f*(3-2*f);return lerp(lerp(hash(i),hash(i+float2(1,0)),f.x),lerp(hash(i+float2(0,1)),hash(i+1),f.x),f.y);}
            half4 frag(V i):SV_Target
            {
                float2 p=i.uv*2-1;
                float r=length(p),a=atan2(p.y,p.x),t=(_Clock<0?_Time.y:_Clock)+_Seed;
                float alpha=0,hot=0,shade=1;
                if(_Mode<.5)
                {
                    float2 q=abs(p);float star=exp(-dot(q,q)*24)+exp(-q.x*45-q.y*5)*.38+exp(-q.y*45-q.x*5)*.38;
                    alpha=star+exp(-r*r*5)*.12;hot=exp(-r*r*40);
                }
                else if(_Mode<1.5)
                {
                    float2 q=(floor(i.uv*56)+.5)/28-1;float qr=length(q),qa=atan2(q.y,q.x);
                    float d=abs(qr-.84);
                    float gap=step(.43,hash(float2(floor(qa*17),floor(t*9))));
                    hot=step(d,.013);
                    alpha=(hot*.7+exp(-d*d*1600)*.12)*gap;
                }
                else if(_Mode<2.5)
                {
                    float wave=sin(i.uv.x*lerp(32,31.4159265,_Tileable)-t*17)*.035+sin(i.uv.x*lerp(59,56.548668,_Tileable)+t*12)*.018;
                    float d=abs(p.y-wave);
                    float ends=lerp(smoothstep(0,.035,i.uv.x)*(1-smoothstep(.96,1,i.uv.x)),1,_Tileable);
                    float flow=.5+.5*sin(i.uv.x*lerp(95,94.2477796,_Tileable)-t*30);
                    hot=exp(-d*d*180);
                    alpha=(hot*.95+exp(-d*d*15)*.25+exp(-pow(abs(p.y)-.66,2)*200)*flow*.3)*ends;
                }
                else if(_Mode<3.5)
                {
                    float2 q=abs(p);float edge=step(q.x,.92)*step(q.y,.65);
                    float rows=step(.15,hash(float2(floor(i.uv.y*4),floor(t*11))));
                    alpha=edge*rows;hot=step(q.y,.23)*.5;
                }
                else if(_Mode<4.5)
                {
                    float2 cell=floor(i.uv*float2(3,5)),f=frac(i.uv*float2(3,5));
                    float bit=step(.5,hash(cell+floor(t*5)));
                    float zero=(step(.1,f.x)*step(f.x,.85)*step(.15,f.y)*step(f.y,.85))*(1-step(.3,f.x)*step(f.x,.65)*step(.35,f.y)*step(f.y,.65));
                    float one=step(.4,f.x)*step(f.x,.6)*step(.15,f.y)*step(f.y,.85);
                    alpha=lerp(zero,one,bit);hot=alpha*.35;
                }
                else if(_Mode<5.5)
                {
                    float cross=max(step(abs(p.x),.17)*step(abs(p.y),.72),step(abs(p.y),.17)*step(abs(p.x),.72));
                    alpha=cross+exp(-r*r*7)*.15;hot=cross*.5;
                }
                else if(_Mode<6.5)
                {
                    half4 tex=SAMPLE_TEXTURE2D(_MainTex,sampler_MainTex,i.uv);
                    float lines=.72+.28*step(.2,frac(i.uv.y*32+t*2));
                    alpha=tex.a*lines;
                    hot=dot(tex.rgb,float3(.3,.6,.1))*.3;
                    shade=.08+.92*dot(tex.rgb,float3(.3,.6,.1));
                }
                else if(_Mode<7.5)
                {
                    float2 q=abs(p);float edge=abs(max(q.x,q.y)-.84);
                    float corners=step(.48,min(q.x,q.y));
                    float border=(1-smoothstep(.015,.035,edge))*corners;
                    float grid=(1-step(.04,frac(i.uv.x*16)))*(1-step(.04,frac(i.uv.y*16)));
                    float scan=1-smoothstep(.01,.035,abs(i.uv.y-frac(t*.45)));
                    alpha=(grid*.3+scan*.2)*step(max(q.x,q.y),.83)+border*.85;
                    hot=border*.4;
                }
                else if(_Mode<8.5)
                {
                    float2 q=(floor(i.uv*64)+.5)/32-1;float qr=length(q),qa=atan2(q.y,q.x);
                    float gate=step(.2,hash(float2(floor(qa*22),floor(t*12))));
                    float d=abs(qr-.77);hot=step(d,.018)*gate;
                    float outer=step(abs(qr-.85),.025)*step(.7,hash(float2(floor(qa*35),floor(t*6))));
                    alpha=hot*.8+outer*.55+exp(-d*d*800)*.12;
                }
                else if(_Mode<9.5)
                {
                    float2 q=abs(p);float frame=(1-smoothstep(.025,.045,abs(max(q.x,q.y)-.78)));
                    float cut=step(.3,hash(float2(floor(i.uv.y*11),floor(t*12))));
                    float cells=step(.75,hash(floor(i.uv*12)+floor(t*8)))*step(max(q.x,q.y),.7);
                    alpha=frame*cut*.7+cells*.3;hot=frame*.35;
                }
                else if(_Mode<10.5)
                {
                    float row=floor(i.uv.y*18),jitter=(hash(float2(row,floor(t*12)))-.5)*.1;
                    float2 uv=float2(i.uv.x+jitter,i.uv.y),cell=floor(uv*float2(24,18));
                    float2 f=frac(uv*float2(24,18));
                    float bits=step(.72,hash(cell+floor(t*8)))*step(f.x,.8)*step(f.y,.5);
                    float scan=(1-step(.025,frac(i.uv.y*18)))*step(.4,hash(float2(row,floor(t*5))));
                    alpha=(bits*.5+scan*.1)*(1-smoothstep(.7,.97,r));hot=bits*.2;
                }
                else if(_Mode<11.5)
                {
                    float cross=max(1-smoothstep(.11,.16,abs(p.x-p.y)),1-smoothstep(.11,.16,abs(p.x+p.y)))*step(max(abs(p.x),abs(p.y)),.67);
                    alpha=cross;hot=cross*.35;
                }
                else if(_Mode<12.5)
                {
                    float mark=step(abs(p.x),.14)*max(step(.03,p.y)*step(p.y,.72),step(abs(p.y+.48),.13));
                    alpha=mark;hot=mark*.35;
                }
                else if(_Mode<13.5)
                {
                    float n=noise(p*5+float2(t*.8,-t*1.2));
                    float edge=r+(n-.5)*.3;
                    alpha=(1-smoothstep(.35,.85,edge))*(.55+n*.45);
                    hot=exp(-r*r*5)*1.4;
                }
                else if(_Mode<14.5)
                {
                    float2 q=abs(p);float box=step(q.x,.86)*step(q.y,.72);
                    float frame=box*(1-step(q.x,.78)*step(q.y,.63));
                    float title=box*step(.43,p.y);
                    float cut=step(.22,hash(float2(floor(i.uv.y*9),floor(t*10))));
                    alpha=(frame*.7+title*.5+box*.08)*cut;hot=title*.15;
                }
                else if(_Mode<15.5)
                {
                    float row=floor(i.uv.y*8),jitter=(hash(float2(row,floor(t*16)))-.5)*.16;
                    float2 q=float2(p.x+jitter,p.y);float silhouette=step(abs(q.x),.88)*step(abs(q.y),.6-i.uv.x*.17);
                    float2 f=frac(i.uv*float2(12,8));float cells=step(.22,hash(floor(i.uv*float2(12,8))+floor(t*12)));
                    alpha=silhouette*cells*(.45+.55*step(f.y,.65));hot=silhouette*exp(-p.y*p.y*20)*.5;
                }
                else if(_Mode<16.5)
                {
                    float2 q=abs(p);float rail=exp(-pow(q.y-.67,2)*450);
                    float packets=step(.48,frac(i.uv.x*8-t*2))*step(q.y,.25);
                    float pins=step(.75,frac(i.uv.x*8))*step(.56,q.y)*step(q.y,.82);
                    float fill=step(q.y,.75);
                    alpha=rail*.7+packets*.45+pins*.18+fill*.08;hot=rail*.5+packets*.35;
                }
                else if(_Mode<17.5)
                {
                    float2 q=(floor(p*16)+.5)/16;
                    float2 c=abs(q);float radial=max(c.x,c.y);
                    float body=step(c.x+c.y,.78)*step(radial,.52);
                    float axis=max(step(c.x,.09)*step(c.y,.96),step(c.y,.09)*step(c.x,.96));
                    float diagonal=step(abs(c.x-c.y),.065)*step(radial,.7);
                    float fragments=step(.87,hash(floor(i.uv*16)+_Seed))*step(radial,.8);
                    float cut=step(.10,hash(float2(floor(i.uv.y*19),floor(t*18))));
                    alpha=max(body,max(axis,max(diagonal,fragments)))*cut;
                    hot=step(c.x+c.y,.37)*1.2;
                }
                else if(_Mode<18.5)
                {
                    float2 q=(floor(i.uv*14)+.5)/7-1;float2 c=abs(q);
                    float radius=max(max(c.x,c.y)*.88,(c.x+c.y)*.62);
                    float disc=step(radius,.8),core=step(radius,.34);
                    float notch=step(.12,hash(float2(floor(i.uv.y*12),floor(t*9))));
                    alpha=disc*(.78+.22*notch)+exp(-r*r*7)*.14;
                    hot=core*.85;
                }
                else if(_Mode<19.5)
                {
                    float width=saturate(1-abs(p.y));
                    float row=floor(i.uv.y*18),band=step(.17,hash(float2(row,floor(t*14))));
                    float filaments=pow(width,1.2)*(.6+.4*band);
                    float packets=step(.65,frac(i.uv.x*18-t*5))*step(abs(p.y),.35);
                    alpha=(filaments*.75+packets*.2)*smoothstep(0,.025,i.uv.x)*(1-smoothstep(.975,1,i.uv.x));
                    hot=pow(width,12)*.45;
                }
                else if(_Mode<20.5)
                {
                    float x=i.uv.x,y=p.y;
                    float n=noise(float2(x*8-t*2.1,y*3.3+t*.4));
                    float fine=noise(float2(x*19-t*4.2,y*7.5-t*.25));
                    float bend=sin(x*23-t*9+n*5)*.20+sin(x*39+t*5)*.055;
                    float f1=exp(-pow((y-bend-.16)*9,2));
                    float f2=exp(-pow((y+bend+.24)*12,2));
                    float f3=exp(-pow((y-bend*.6+.03)*22,2));
                    float veil=pow(saturate((n*.65+fine*.35-.25)*1.4),1.3);
                    float edge=pow(saturate(1-y*y),1.2);
                    alpha=(veil*.48+(f1*.5+f2*.34+f3*.32)*(.5+n*.5))*edge*smoothstep(0,.035,x)*(1-smoothstep(.965,1,x));
                    hot=f3*.35;
                }
                else if(_Mode<21.5)
                {
                    float warp=(noise(p*6+t*.6)-.5)*.035;
                    float front=smoothstep(-.35,.3,p.x);
                    float rim=exp(-pow(r-.65+warp,2)*700)*front;
                    float core=exp(-r*r*17);
                    alpha=core*.8+rim*.7+exp(-r*r*4)*.2;
                    hot=core*.7+rim*.45;
                }
                else if(_Mode<22.5)
                {
                    float q=abs(p.y);
                    float solid=1-smoothstep(.55,.82,q);
                    float rim=exp(-pow(q-.88,2)*900);
                    float packets=step(.65,frac(i.uv.x*42-t*13));
                    float ends=smoothstep(0,.008,i.uv.x)*(1-smoothstep(.992,1,i.uv.x));
                    alpha=(solid*.9+rim*(.25+packets*.2))*ends;
                    hot=pow(saturate(1-q),9)*.35;
                }
                else if(_Mode<23.5)
                {
                    float x=i.uv.x,y=p.y;
                    float n=noise(float2(x*6-t*2,y*3));
                    float bend=sin(x*10-t*6+n*4)*.18;
                    float filament=exp(-pow((y-bend)*10,2));
                    float wisps=pow(saturate(noise(float2(x*11-t*3,y*6))-.28),1.2)*2;
                    float lengthFade=smoothstep(0,.15,x)*(1-smoothstep(.5,1,x));
                    alpha=(filament*.6+wisps*.5)*pow(saturate(1-y*y),2)*lengthFade;
                    hot=filament*.25;
                }
                else if(_Mode<24.5)
                {
                    float2 q=(floor(p*24)+.5)/24,c=abs(q);
                    float axis=max(step(c.x,.045)*step(c.y,.92),step(c.y,.045)*step(c.x,.92));
                    float diagonal=step(abs(c.x-c.y),.04)*step(max(c.x,c.y),.55);
                    float center=step(max(c.x,c.y),.17);
                    float chips=step(.94,hash(floor(i.uv*20)+_Seed))*step(max(c.x,c.y),.7);
                    alpha=max(center,max(axis,max(diagonal,chips*.7)));hot=center*.9;
                }
                else
                {
                    float orb=1-smoothstep(.43,.69,r);
                    float rim=exp(-pow(r-.60,2)*400);
                    alpha=orb*.65+rim*.35+exp(-r*r*6)*.12;
                    hot=exp(-r*r*22)*.65;
                }
                return half4((_Tint.rgb+hot*.6)*i.c.rgb*shade*_Emission,saturate(alpha*_Tint.a*i.c.a));
            }
            ENDHLSL
        }
    }
}
