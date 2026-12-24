Shader "BirdFlockDemo/Alpine"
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

            struct Varyings
            {
                float4 position : SV_POSITION;
                float3 world : TEXCOORD0;
                half4 tint : COLOR;
            };

            Varyings Vert(float3 position : POSITION, float3 normal : NORMAL, half4 tint : COLOR)
            {
                Varyings o;
                o.world = TransformObjectToWorld(position);
                o.position = TransformWorldToHClip(o.world);
                float3 n = TransformObjectToWorldNormal(normal);
                half light = saturate(dot(n, normalize(float3(-.65, .88, -.42))));
                half3 shade = half3(.63,.69,.81) + .11 * n.y + light * half3(.38,.34,.25);
                o.tint = half4(tint.rgb * lerp(1, shade, tint.a), tint.a);
                return o;
            }

            half4 Frag(Varyings i) : SV_Target
            {
                float3 ray = i.world - _WorldSpaceCameraPos;
                float d = length(ray);
                half3 horizon = half3(.81,.92,.97);
                half3 sky = lerp(horizon, half3(.23,.64,.94), smoothstep(-.085,.135,ray.y/d));
                half3 rgb = lerp(i.tint.rgb, horizon, smoothstep(24,140,d)*.88);
                if (d > 185) rgb = sky;
                #ifndef UNITY_COLORSPACE_GAMMA
                    rgb = SRGBToLinear(rgb);
                #endif
                return half4(rgb,1);
            }
            ENDHLSL
        }
    }
}
