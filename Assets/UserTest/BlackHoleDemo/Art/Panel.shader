Shader "BlackHoleDemo/Panel"
{
    Properties
    {
        _Mode ("Style",Float)=0
        _Ratio ("Ratio",Float)=1
        [PerRendererData] _MainTex ("Texture",2D)="white"{}
    }
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "Queue"="Transparent" }
        Pass
        {
            Cull Off ZWrite Off ZTest Always
            Blend SrcAlpha OneMinusSrcAlpha
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            float _Mode, _Ratio;
            struct V { float4 pos:SV_POSITION; float2 uv:TEXCOORD0; };
            V Vert(float3 p:POSITION,float2 uv:TEXCOORD0)
            {
                V o;
                o.pos=TransformObjectToHClip(p);
                o.uv=uv;
                return o;
            }
            float box(float2 p,float2 b,float r)
            {
                float2 q=abs(p)-b+r;
                return min(max(q.x,q.y),0)+length(max(0,q))-r;
            }
            float mask(float d) { return 1-smoothstep(-.014,.014,d); }
            float4 Frag(V i):SV_Target
            {
                float2 p=(i.uv-.5)*2;
                if(_Mode==3)
                {
                    // 按屏幕像素计算提示条的半圆端点，缩放时保留平滑的单层边缘。
                    float2 halfSize=.5/max(fwidth(i.uv),.00001);
                    float2 pixel=p*halfSize;
                    pixel.x=max(abs(pixel.x)-max(halfSize.x-halfSize.y,0),0);
                    float radius=halfSize.y-max(1,halfSize.y*.06);
                    float coverage=1-smoothstep(-.75,.75,length(pixel)-radius);
                    return float4(.022,.018,.068,.82*coverage);
                }
                p.x*=_Ratio;
                float d=box(p-float2(0,.04),float2(_Ratio-.05,.9),_Mode<2 || _Mode>4.5?.29:.77);
                float alpha=mask(d-.04);
                float3 col=lerp(float3(.09,.058,.34),float3(.30,.26,.88),i.uv.y);
                if(_Mode==2) col=float3(.022,.018,.068);
                if(_Mode==4) col=lerp(float3(.97,.20,.005),float3(1,.60,.018),i.uv.y);
                if(_Mode==5) col=float3(.094,.064,.33);
                col=lerp(float3(.028,.014,.096),col,mask(d));
                col+=.32*mask(abs(d+.043)-.011)*saturate(p.y+.5);
                if(_Mode<2)
                {
                    float2 uv=(p-float2(0,.315))/.43;
                    col=lerp(col,float3(.04,.02,.19),mask(length(uv*float2(.9,2.9)+float2(0,1.96))-.91));
                    if(_Mode<.5)
                    {
                        uv.y/= .80;
                        float r=length(uv);
                        float a=atan2(uv.y,uv.x);
                        float t=(r-.7)/.34;
                        float h=sqrt(saturate(1-t*t));
                        float3 c=lerp(float3(.85,.22,.008),float3(1,.09,.34),mask(1-h-.5-uv.y*.33+.09*sin(a*12)));
                        c*=.67+.42*h+.22*uv.y;
                        float2 s=frac(float2(a*2,t*1.32)+.5)-.5;
                        c=lerp(c,lerp(float3(1,.88,.1),float3(.2,.94,1),step(0,sin(a*6))),mask(length(s*float2(1,.37))-.085)*step(.65,h));
                        col=lerp(col,c,mask(abs(r-.7)-.34));
                    }
                    else
                    {
                        float r=length(uv);
                        float z=sqrt(saturate(1-r*r));
                        float band=sin(atan2(uv.x,z)*11+sin(uv.y*15)*.29+uv.y*1.6);
                        float3 c=lerp(float3(.014,.18,.013),float3(.42,.79,.012),smoothstep(-.35,.22,band));
                        c*=.42+.48*z+.29*uv.y-.24*uv.x;
                        c+=.6*pow(saturate(dot(float3(uv,z),normalize(float3(-.44,.51,.8)))),38);
                        col=lerp(col,c,mask(r-.96));
                    }
                }
                return float4(col,alpha);
            }
            ENDHLSL
        }
    }
}
