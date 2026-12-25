Shader "LowPolyFlight/Shadow"
{
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "Queue"="Transparent-10" "RenderType"="Transparent" }
        Pass
        {
            Cull Off
            ZWrite Off
            Blend SrcAlpha OneMinusSrcAlpha
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            struct Varyings { float4 position : SV_POSITION; float2 plane : TEXCOORD0; };
            Varyings Vert(float3 position : POSITION)
            {
                Varyings o;
                float3 world = TransformObjectToWorld(position) + float3(.5,0,-.45);
                o.position = TransformWorldToHClip(world);
                o.plane = position.xz * float2(4.5,3.5);
                return o;
            }
            half4 Frag(Varyings i) : SV_Target
            {
                float2 p = i.plane;
                float wing = max(abs(p.x)-3.36,abs(p.y-.4)-.4);
                float tail = max(abs(p.x)-1.08,abs(p.y+2.18)-.16);
                float body = max(abs(p.x)-.35,abs(p.y+.25)-1.96);
                float opacity = 1-smoothstep(-.32,.68,min(body,min(wing,tail)));
                return half4(.01,.14,.22,.26*opacity);
            }
            ENDHLSL
        }
    }
}
