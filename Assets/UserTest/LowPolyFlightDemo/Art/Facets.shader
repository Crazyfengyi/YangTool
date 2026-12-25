Shader "LowPolyFlight/Facets"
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
            #include "Packages/com.unity.render-pipelines.core/ShaderLibrary/Color.hlsl"
            struct Varyings { float4 position : SV_POSITION; half3 tint : COLOR; };
            Varyings Vert(float3 position : POSITION, float3 normal : NORMAL, half4 tint : COLOR)
            {
                Varyings o;
                o.position = TransformObjectToHClip(position);
                float3 n = TransformObjectToWorldNormal(normal);
                float light = saturate(dot(n, normalize(float3(-.6,.85,.48))));
                half3 shade = half3(.63,.72,.84) + light * half3(.48,.4,.3);
                o.tint = tint.rgb * lerp(1, shade, tint.a);
                return o;
            }
            half4 Frag(Varyings i) : SV_Target
            {
                #ifndef UNITY_COLORSPACE_GAMMA
                    i.tint = SRGBToLinear(i.tint);
                #endif
                return half4(i.tint,1);
            }
            ENDHLSL
        }
    }
}
