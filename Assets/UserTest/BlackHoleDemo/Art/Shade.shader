Shader "BlackHoleDemo/Shade"
{
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "Queue"="Transparent" }
        Pass
        {
            Cull Off
            ZWrite Off
            Blend SrcAlpha OneMinusSrcAlpha
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            float4 _Hole;
            struct V { float4 pos:SV_POSITION; float3 uv:TEXCOORD0; float2 p:TEXCOORD1; };
            V Vert(float3 p:POSITION, float3 uv:TEXCOORD0)
            {
                V o;
                o.pos=TransformObjectToHClip(p);
                o.p=TransformObjectToWorld(p).xz;
                o.uv=uv;
                return o;
            }
            float4 Frag(V i):SV_Target
            {
                float r=length(i.uv.xy);
                float a=(1-smoothstep(.22,1,r))*.48*i.uv.z;
                return float4(.026,.017,.001,a*smoothstep(.11,.16,distance(i.p,_Hole.xy)-_Hole.z));
            }
            ENDHLSL
        }
    }
}
