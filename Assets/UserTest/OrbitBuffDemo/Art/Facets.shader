Shader "YangTools/Orbit/Facets"
{
    SubShader
    {
        Tags { "RenderType"="Opaque" "RenderPipeline"="UniversalPipeline" }
        Pass
        {
            Cull Off
            ZWrite On
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            struct InData { float4 position : POSITION; half4 tint : COLOR; };
            struct OutData { float4 position : SV_POSITION; half4 tint : COLOR; };
            OutData Vert(InData input)
            {
                OutData output;
                output.position = TransformObjectToHClip(input.position.xyz);
                output.tint = input.tint;
                return output;
            }
            half4 Frag(OutData input) : SV_Target { return input.tint; }
            ENDHLSL
        }
    }
}
