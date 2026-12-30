Shader "MageTower/Facets"
{
    Properties
    {
        _Tint ("Tint", Color) = (1,1,1,1)
        _Glow ("Glow", Color) = (0,0,0,0)
    }
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "RenderType"="Opaque" }
        Pass
        {
            Cull Off
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            CBUFFER_START(UnityPerMaterial)
            float4 _Tint, _Glow;
            CBUFFER_END
            struct V { float4 pos:SV_POSITION; float3 world:TEXCOORD0; float4 color:COLOR; };
            V Vert(float3 p:POSITION,float4 color:COLOR)
            {
                V o;
                o.pos=TransformObjectToHClip(p);
                o.world=TransformObjectToWorld(p);
                o.color=color;
                return o;
            }
            float hash(float2 p) { return frac(sin(dot(p,float2(127.1,311.7)))*43758.54); }
            float noise(float2 p)
            {
                float2 i=floor(p), f=frac(p);
                return lerp(lerp(hash(i),hash(i+float2(1,0)),f.x),lerp(hash(i+float2(0,1)),hash(i+1),f.x),f.y);
            }
            float3 ground(float2 p)
            {
                float2 a=float2(1,1.73205);
                float2 grid=p/1.42;
                float2 u=frac(grid/a)*a-a*.5;
                float2 v=frac(grid/a+.5)*a-a*.5;
                float2 h=dot(u,u)<dot(v,v)?u:v;
                float2 id=grid-h;
                float2 b=abs(h);
                float edge=.5-max(b.x,dot(b,float2(.5,.866025)));
                float tint=hash(round(id*float2(2,1.15470054)));
                float r=length(p);
                float3 base=lerp(float3(.035,.031,.065),float3(.105,.092,.155),tint*.73+.22*noise(p*2));
                base*=.63+.37*smoothstep(.009,.022,edge);
                base+=float3(.032,.031,.054)*(1-smoothstep(.003,.012,abs(edge-.025)))*saturate(h.y-h.x+.1);
                float crack=abs(noise(p*.27)+noise(p*.65)*.22+noise(p*2)*.062-.55);
                float width=smoothstep(4.2,8.5,r)*smoothstep(.27,.68,noise(p*.15+31));
                float hot=saturate(1-crack*14);
                float glow=width*(.33*hot*hot+1.4*saturate(1-crack*65));
                base=lerp(base,base*.24,saturate(width*hot*3));
                base+=glow*float3(1,.105+.07*sin(_Time.y+p.x*2),.008);
                base+=float3(.105,.008,.003)*width*exp2(-crack*10);
                base+=float3(.038,.004,.087)*saturate(1-abs(r-2)*.7);
                base*=1-.44*saturate((r-6)*.08);
                return base;
            }
            half4 Frag(V i):SV_Target
            {
                if(i.color.a < .01) return half4(sqrt(ground(i.world.xz)),1);
                float3 n=normalize(cross(ddy(i.world),ddx(i.world)));
                if(dot(n,UNITY_MATRIX_V[2].xyz)<0) n=-n;
                float diff=saturate(dot(n,normalize(float3(-.6,.84,-.38))));
                float rim=saturate(dot(n,normalize(float3(.4,.6,.9))));
                float3 light=float3(.31,.33,.54)+diff*float3(.98,.89,.79)+rim*float3(.39,.23,.56);
                float3 c=sqrt(i.color.rgb)*_Tint.rgb;
                if(i.color.a<.25) light=1;
                if(i.color.a>.3 && i.color.a<.8) light=.83+diff*.75+.12*sin(_Time.y*3+i.world.x);
                return half4(c*light+_Glow.rgb,1);
            }
            ENDHLSL
        }
    }
}
