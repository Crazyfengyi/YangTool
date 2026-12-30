Shader "BlackHoleDemo/Sight"
{
    
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "Queue"="Transparent+5" "RenderType"="Transparent" }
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
                float2 p=(i.uv.xy-.5)*2.45;
                float r=length(p);
                float a=atan2(p.y,p.x);
                float fringe=abs(r-1);
                float segment=smoothstep(.06,.12,abs(sin(6*a)));
                float tick=min(abs(p.x),abs(p.y));
                float crosshair=(1-smoothstep(.021,.037,tick))*step(.72,r)*step(r,1.14);
                float ring=max(crosshair,(1-smoothstep(.018,.033,fringe))*segment);
                float outline=(1-smoothstep(.035,.063,fringe))*segment;
                float center=1-smoothstep(.038,.06,r);
                float3 color=lerp(float3(.54,.023,.01),float3(1,.94,.28),ring);
                float shadow=(1-smoothstep(.1,.67,length(p*float2(.83,1.2))))*.53;
                color=lerp(color,float3(.025,.009,.01),saturate(shadow*5));
                return float4(lerp(color,1,center),max(max(max(ring,outline),center),shadow+.075*step(r,1)));
            }
            ENDHLSL
        }
    }
}
