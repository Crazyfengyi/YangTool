Shader "BlackHoleDemo/Glaze"
{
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
            struct Vertex { float4 pos:SV_POSITION; float3 n:TEXCOORD0; float4 color:COLOR; };
            Vertex Vert(float3 p:POSITION, float3 n:NORMAL, float4 c:COLOR)
            {
                Vertex o;
                o.pos=TransformObjectToHClip(p);
                o.n=TransformObjectToWorldNormal(n);
                o.color=c;
                return o;
            }
            float4 Frag(Vertex i):SV_Target
            {
                float3 n=normalize(i.n);
                float3 v=normalize(UNITY_MATRIX_V[2].xyz);
                float3 l=normalize(float3(-.54,.86,-.32));
                float ndl=dot(n,l);
                float spec=saturate(dot(n,normalize(v+l)));
                float3 col=i.color.rgb*(.48+.24*n.y+.46*saturate(ndl)+.12*ndl);
                col+=float3(1,.92,.72)*(.42*pow(spec,65)+.085*pow(spec,9))*i.color.a;
                col+=.13*pow(1-saturate(dot(n,v)),3)*saturate(n.y+.35);
                return float4(col,1);
            }
            ENDHLSL
        }
    }
}
