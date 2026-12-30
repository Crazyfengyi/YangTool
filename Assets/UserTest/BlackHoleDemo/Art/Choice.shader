Shader "BlackHoleDemo/Choice"
{
    Properties
    {
        _Mode ("Mode",Float)=0
        _Progress ("Destruction",Float)=-1
        _Done ("Completed", Float)=0
        _Page ("Selected", Float)=0
        _Locked ("Locked", Float)=0
        [PerRendererData] _MainTex ("Texture",2D)="white"{}
    }
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "Queue"="Transparent" "RenderType"="Transparent" }
        Pass
        {
            Cull Off ZWrite Off ZTest Always
            Blend SrcAlpha OneMinusSrcAlpha
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            struct V { float4 pos:SV_POSITION; float3 uv:TEXCOORD0; float4 tint:COLOR; };
            V Vert(float3 p:POSITION,float3 uv:TEXCOORD0,float4 color:COLOR)
            {
                V o;
                o.pos=TransformObjectToHClip(p);
                o.uv=uv;
                o.tint=color;
                return o;
            }
            float _Mode, _Progress, _Done, _Page, _Locked;
            float cut(float d) { return 1-smoothstep(-.013,.013,d); }
            float box(float2 p, float2 size, float corner)
            {
                float2 q=abs(p)-size+corner;
                return length(max(q,0))+min(max(q.x,q.y),0)-corner;
            }
            float4 Frag(V i):SV_Target
            {
                float2 uv=i.uv.xy;
                if(_Mode==0)
                {
                    float shade=.78*(1-smoothstep(.02,.33,uv.y))+.43*smoothstep(.76,1,uv.y);
                    return float4(.02,.016,.115,shade);
                }
                float ratio=fwidth(uv.y)/max(fwidth(uv.x),.00001);
                float2 p=(uv*2-1)*float2(ratio,1);
                float d=box(p-float2(0,.035),float2(ratio-.05,.889),.37);
                float3 dark=float3(.035,.018,.145);
                if(_Mode==6)
                {
                    float slot=floor(uv.x*6);
                    float2 dotPos=float2((frac(uv.x*6)-.5)*ratio/3,p.y);
                    float radius=length(dotPos);
                    float active=1-step(.5,abs(slot-_Page));
                    float3 dotCol=slot<_Done ? float3(.14,1,.52) : float3(.46,.45,.74);
                    dotCol=lerp(dotCol,float3(1,.65,.012),active);
                    float3 c=lerp(dark,dotCol,cut(radius-.43-.19*active));
                    c+=.43*cut(length(dotPos-float2(-.12,.18))-.12);
                    return float4(c,cut(radius-.55-.22*active));
                }
                if(_Mode>=7)
                {
                    bool play=_Mode==10;
                    bool arrow=_Mode==7 || _Mode==8;
                    float h=uv.y;
                    float3 bg=lerp(float3(.092,.029,.35),float3(.31,.13,.85),h);
                    if(play) bg=_Locked>0 ? lerp(.09,.36,h)*float3(.9,.86,1.3) : lerp(float3(.97,.105,.003),float3(1,.66,.014),h);
                    if(_Mode==9) bg=lerp(float3(.035,.02,.15),float3(.11,.076,.29),h);
                    if(_Mode==11) bg=lerp(float3(.048,.011,.24),float3(.32,.062,.62),h);
                    float face=box(p-float2(0,.092),float2(ratio-.078,.824),.81);
                    float outline=box(p,float2(ratio-.018,.98),.97);
                    bg+=float3(.23,.25,.18)*cut(abs(face+.068)-.022)*h;
                    bg=lerp(bg,play ? float3(1,.84,.23) : float3(.68,.57,1),cut(abs(face)-.037));
                    float3 ink=lerp(play ? float3(.45,.046,.012) : dark,bg,cut(face-.024));
                    if(arrow)
                    {
                        float2 a=float2(p.x*(_Mode==7?-1:1),p.y-.08);
                        ink=lerp(ink,1,cut(box(float2(a.x+abs(a.y)*.83-.15,a.y),float2(.14,.405),.09)));
                    }
                    if(play)
                    {
                        float2 a=p-float2(1.03-ratio,.09);
                        float f=max(-a.x-.19,abs(a.y)+.64*a.x-.26);
                        if(_Locked>0) f=min(box(a+float2(0,.12),float2(.28,.225),.052),max(abs(length(a-float2(0,.11))-.18)-.047,-a.y));
                        ink=lerp(ink,float3(1,.995,.79),cut(f));
                    }
                    return float4(ink,cut(outline));
                }
                float3 col=lerp(float3(.06,.036,.24),float3(.17,.11,.56),uv.y);
                if(_Mode==2) col=lerp(float3(.125,.052,.73),float3(.37,.27,1),uv.y);
                if(_Mode==3) col=lerp(float3(.91,.061,.007),float3(1,.45,.022),uv.y);
                if(_Mode==5) col=lerp(float3(.12,.07,.45),float3(.36,.21,.9),uv.y);
                col+=.12*cut(abs(d+.056)-.014)*uv.y;
                if(_Mode==2 || _Mode==3)
                {
                    float2 q=p-float2(1.12-ratio,.04);
                    col=lerp(col,dark,.4*cut(length(q)-.725));
                    col+=.28*cut(abs(length(q)-.72)-.014);
                    if(_Mode==2)
                    {
                        q.y=(q.y+.08)*1.62;
                        q.y-=q.x*.45;
                        float r=length(q);
                        col=lerp(col,float3(1,.78,.08),cut(r-.574));
                        col=lerp(col,float3(.992,.97,1),cut(r-.52));
                        col=lerp(col,float3(.014,.008,.046),cut(r-.44));
                        col+=float3(.6,.37,.16)*cut(abs(r-.665)-.017);
                    }
                    else
                    {
                        q=mul(float2x2(.82,-.572,.572,.82),q);
                        float wing=box(q-float2(0,.09-abs(q.x)*.32),float2(.56,.133-abs(q.x)*.08),.046);
                        float fuselage=box(q,float2(.092,.555),.09);
                        float tail=box(q+float2(0,.413),float2(.231,.065),.042);
                        col=lerp(col,float3(1,.974,.79),cut(min(wing,min(tail,fuselage))));
                    }
                    col=lerp(col,float3(1,.88,.33),cut(abs(d+.028)-.028)*saturate((i.tint.a-.8)*5));
                    col*=i.tint.a;
                }
                if(_Mode==1)
                {
                    col=lerp(float3(.17,.019,.48),float3(.48,.093,.83),uv.y);
                    col=lerp(col,float3(1,.66,.065),cut(abs(d+.042)-.038));
                    float2 spark=float2(abs(p.x)-ratio+.57,p.y-.035);
                    col=lerp(col,float3(1,.77,.055),cut(abs(spark.x)*1.45+abs(spark.y)-.26));
                }
                if (_Progress >= 0)
                {
                    float2 bar=float2(p.x,p.y+.62);
                    float edge=ratio-.32;
                    float track=cut(box(bar,float2(edge,.078),.072));
                    float fill=1-smoothstep(-.012,.012,bar.x-lerp(-edge,edge,_Progress));
                    col=lerp(col,lerp(float3(.024,.018,.095),float3(.12,1,.46),fill),track);
                }
                col=lerp(dark,col,cut(d));
                float outer=box(p+float2(0,.017),float2(ratio-.007,.979),.416);
                return float4(col,cut(outer));
            }
            ENDHLSL
        }
    }
}
