Shader "BlackHoleDemo/Choice"
{
    Properties { _Mode ("Mode",Float)=0 [PerRendererData] _MainTex ("Texture",2D)="white"{} }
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
            float _Mode;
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
                    float shade=.79-.71*smoothstep(.09,.6,uv.y)+.58*smoothstep(.74,1,uv.y);
                    return float4(.014,.01,.085,shade);
                }
                float ratio=fwidth(uv.y)/max(fwidth(uv.x),.00001);
                float2 p=(uv*2-1)*float2(ratio,1);
                float d=box(p-float2(0,.035),float2(ratio-.05,.889),.37);
                float3 dark=float3(.035,.018,.145);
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
                    float2 arrow=p-float2(ratio-.69,.035);
                    col=lerp(col,1,cut(box(float2(arrow.x+abs(arrow.y)-.10,arrow.y),float2(.083,.244),.066)));
                }
                if(_Mode==1)
                {
                    float2 spark=float2(abs(p.x)-ratio+.57,p.y-.035);
                    col=lerp(col,float3(1,.77,.055),cut(abs(spark.x)*1.45+abs(spark.y)-.26));
                }
                col=lerp(dark,col,cut(d));
                float outer=box(p+float2(0,.017),float2(ratio-.007,.979),.416);
                return float4(col,cut(outer));
            }
            ENDHLSL
        }
    }
}
