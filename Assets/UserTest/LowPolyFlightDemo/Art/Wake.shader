Shader "LowPolyFlight/Wake"
{
    Properties
    {
        _Opacity ("Opacity", Range(0,1)) = .85
        [PerRendererData] _Plume ("Exhaust core", Range(0,1)) = 0
    }
    SubShader
    {
        Tags { "Queue"="Transparent" "RenderType"="Transparent" "RenderPipeline"="UniversalPipeline" }
        Pass
        {
            Blend SrcAlpha OneMinusSrcAlpha
            ZWrite Off
            Cull Off
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            CBUFFER_START(UnityPerMaterial)
                float _Opacity;
                float _Plume;
            CBUFFER_END
            struct Varyings { float4 position : SV_POSITION; float2 uv : TEXCOORD0; };
            Varyings Vert(float3 position : POSITION, float2 uv : TEXCOORD0)
            {
                Varyings o;
                o.position = TransformObjectToHClip(position);
                o.uv = uv;
                return o;
            }
            half4 Frag(Varyings i) : SV_Target
            {
                // 仅主机尾气启用亮芯  翼尖与导弹继续使用原有白色渐隐
                if (_Plume > 0)
                {
                    float t = 1 - i.uv.y;
                    float radius = abs(i.uv.x * 2 - 1);
                    float span = min(.62 + 2.2 * t, 1.12 - t);
                    float halo = 1 - smoothstep(.38 * span, span, radius);
                    float core = 1 - smoothstep(.12, .45, radius + t * .58);
                    half3 rim = lerp(half3(.45,.91,1), half3(.02,.45,1), _Plume);
                    half3 color = lerp(rim, half3(.92,1,1), core);
                    float fade = 1 - smoothstep(.05, 1, t);
                    return half4(color, halo * fade * _Opacity * (.53 + .47 * _Plume));
                }
                float a = saturate(1.0 - i.uv.x);
                float edge = saturate((.5-abs(i.uv.y-.5))*5);
                return half4(1,1,1,edge*a*_Opacity);
            }
            ENDHLSL
        }
    }
}
