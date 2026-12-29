Shader "BlackHoleDemo/FruitBlast"
{
    
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "Queue"="Transparent+10" "RenderType"="Transparent" }
        Pass
        {
            Cull Off ZWrite Off ZTest LEqual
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
            float4 Frag(V i):SV_Target
            {
                float2 p=i.uv.xy;
                float r=length(p);
                float shape;
                if(i.uv.z<.5) shape=1-smoothstep(.78,1,r);
                else if(i.uv.z<1.5) shape=saturate(1-abs(r-.91)*12);
                else
                {
                    shape=1-smoothstep(.82,1,max(abs(p.y),abs(p.x)+.41*abs(p.y)));
                    i.tint.rgb*=.74+.42*step(p.y,p.x*.47);
                }
                return float4(i.tint.rgb,i.tint.a*shape);
            }
            ENDHLSL
        }
    }
}
