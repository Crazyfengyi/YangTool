Shader "BlackHoleDemo/Meadow"
{
    Properties
    {
        _Hole ("Hole", Vector) = (0,-10.8,0.375,0)
        _HalfSize ("Field half size", Vector) = (9.5,13,0,0)
        _Pulse ("Pulse", Float) = 0
        _Grass ("Theme", Color) = (.3,.6,.03,1)
        _Garden ("Garden", Float) = 5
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
            float4 _Hole;
            float4 _HalfSize;
            float _Pulse;
            float4 _Grass;
            float _Garden;
            struct V { float4 pos:SV_POSITION; float2 p:TEXCOORD0; };
            V Vert(float3 p:POSITION)
            {
                V o;
                o.pos=TransformObjectToHClip(p);
                o.p=TransformObjectToWorld(p).xz;
                return o;
            }
            float hash(float2 p) { return frac(52.982*frac(dot(p,float2(.06711,.00584)))); }
            float4 Frag(V i):SV_Target
            {
                float2 p=i.p;
                float2 offset=p-_Hole.xy;
                float r=length(offset);
                float d=r-_Hole.z;
                float aa=max(.003,fwidth(d));
                float edge=max(abs(p.x)-_HalfSize.x,abs(p.y)-_HalfSize.y);
                float3 lawn=lerp(float3(.18,.42,.008),float3(.35,.68,.012),
                    saturate(.72-.24*abs(p.x)/_HalfSize.x+.13*sin(p.x*1.3+p.y*.75)+.07*cos(p.y*2.3-p.x)));
                float2 cell=p*1.7;
                float seed=hash(floor(cell));
                if(_Garden<4.5)
                {
                    lawn=_Grass.rgb*(.78+.36*lawn.g+.035*sin(p.x*2+p.y));
                    float2 tile=frac(p*.53)-.5;
                    float radius=length(tile);
                    float pick=hash(floor(p*.53));
                    if(_Garden<.5)
                    {
                        float petals=.078+.022*cos(5*atan2(tile.y,tile.x));
                        lawn=lerp(lawn,float3(1,.99,.64),step(.62,pick)*(1-smoothstep(petals-.012,petals+.012,radius)));
                        lawn=lerp(lawn,float3(1,.48,.01),step(.62,pick)*(1-smoothstep(.019,.033,radius)));
                    }
                    else if(_Garden<1.5) lawn+=.068*(1-smoothstep(.015,.033,abs(radius-.128)));
                    else if(_Garden<2.5) lawn+=.064*sin((p.x+p.y)*2.3);
                    else if(_Garden<3.5) lawn+=.062*step(.5,frac((floor(p.x*.75)+floor(p.y*.75))*.5));
                    else lawn*=.83+.19*smoothstep(-.35,.25,sin(p.x*2.6+.62*sin(p.y*2)));
                }
                float2 q=frac(cell)-.5;
                q.x=abs(q.x)-max(.0,.46*q.y);
                float sprout=1-smoothstep(.018,.045,length(float2(q.x,(q.y-.04)*.38)));
                lawn+=step(.81,seed)*sprout*float3(.15,.16,.021);
                lawn*=1-.22*smoothstep(-.15,.16,edge);
                lawn+=float3(.18,.22,.035)*(1-smoothstep(.02,.05,abs(edge-.14)));
                lawn+=float3(.40,.42,.01)*exp(-max(0,d-.09)*8)*(.55+_Pulse);
                float a=frac(atan2(offset.x,-offset.y)/6.2831853+.5);
                float3 gold=lerp(float3(.6,.86,.05),float3(1,.56,.007),step(a,_Hole.w));
                float3 c=lerp(gold,lawn,smoothstep(.135-aa,.135+aa,d));
                c=lerp(float3(.075,.029,.006),c,smoothstep(.09-aa,.09+aa,d));
                c=lerp(float3(1,.97,.84),c,smoothstep(.073-aa,.073+aa,d));
                c=lerp(float3(.005,.002,.008),c,smoothstep(-aa,aa,d));
                clip(d+.025);
                return float4(c,1);
            }
            ENDHLSL
        }
    }
}
