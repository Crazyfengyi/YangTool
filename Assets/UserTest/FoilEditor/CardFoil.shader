Shader "YangTool/Card Foil"
{
    Properties
    {
        _MainTex ("卡图", 2D) = "white" {}
        _CardBackground ("卡牌背景色", Color) = (0, 0, 0, 0)
        _FoilMap ("RGB 闪膜图", 2D) = "black" {}
        _FoilLayers ("独立闪膜图层", 2DArray) = "" {}
        _LayerSettings ("图层参数", 2D) = "black" {}
        _LayerCount ("图层数量", Float) = 0
        _Intensity ("闪膜强度", Range(0, 3)) = 1
        _Sharpness ("反光锐度", Range(1, 64)) = 16
        _Rainbow ("彩虹强度", Range(0, 2)) = 0.8
        [HideInInspector] _Preview ("预览模式", Float) = 0
        [HideInInspector] _PreviewAngle ("预览角度", Vector) = (0, 0, 0, 0)
    }
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "RenderType"="Opaque" "Queue"="Geometry" }
        Pass
        {
            Tags { "LightMode"="UniversalForward" }
            Cull Off
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma target 3.5
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            TEXTURE2D(_MainTex); SAMPLER(sampler_MainTex);
            TEXTURE2D(_FoilMap); SAMPLER(sampler_FoilMap);
            TEXTURE2D_ARRAY(_FoilLayers); SAMPLER(sampler_FoilLayers);
            TEXTURE2D(_LayerSettings); SAMPLER(sampler_LayerSettings);
            CBUFFER_START(UnityPerMaterial)
                float4 _MainTex_ST;
                float4 _CardBackground;
                float4 _PreviewAngle;
                float _Preview, _Intensity, _Sharpness, _Rainbow, _LayerCount;
            CBUFFER_END
            struct Attributes { float4 positionOS : POSITION; float2 uv : TEXCOORD0; };
            struct Varyings { float4 positionCS : SV_POSITION; float2 uv : TEXCOORD0; float3 positionOS : TEXCOORD1; };
            Varyings vert(Attributes input)
            {
                Varyings output;
                output.positionCS = TransformObjectToHClip(input.positionOS.xyz);
                output.positionOS = input.positionOS.xyz;
                output.uv = input.uv;
                return output;
            }
            float3 CalculateShine(float3 foil, float2 angle, float2 uv, float intensity, float sharpness, float rainbow)
            {
                float2 target = (foil.gb - 0.5) * 1.6;
                float reflection = exp(-dot(angle - target, angle - target) * sharpness);
                float hue = (foil.g + foil.b) * 2.0 + angle.x * 1.3 - angle.y + uv.x * 0.3;
                float3 spectrum = 0.55 + 0.45 * cos(6.2831853 * (hue + float3(0, 0.667, 0.333)));
                return lerp(float3(1,1,1), spectrum, saturate(rainbow)) * foil.r * reflection * intensity;
            }
            half4 frag(Varyings input) : SV_Target
            {
                half4 baseColor = SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, input.uv);
                float alpha = baseColor.a + _CardBackground.a * (1 - baseColor.a);
                baseColor.rgb = (baseColor.rgb * baseColor.a + _CardBackground.rgb * _CardBackground.a * (1 - baseColor.a)) / max(alpha, 0.0001);
                baseColor.a = alpha;
                float3 cameraOS = TransformWorldToObject(GetCameraPositionWS());
                float3 direction = normalize(cameraOS - input.positionOS);
                float2 angle = direction.xy / max(abs(direction.z), 0.1);
                angle = lerp(angle, _PreviewAngle.xy, saturate(_Preview));
                float3 shine = 0;
                if (_LayerCount < 0.5)
                {
                    float3 foil = SAMPLE_TEXTURE2D(_FoilMap, sampler_FoilMap, input.uv).rgb;
                    shine = CalculateShine(foil, angle, input.uv, _Intensity, _Sharpness, _Rainbow);
                }
                else
                {
                    for (int layer = 0; layer < (int)_LayerCount; layer++)
                    {
                        float3 foil = SAMPLE_TEXTURE2D_ARRAY(_FoilLayers, sampler_FoilLayers, input.uv, layer).rgb;
                        float3 settings = SAMPLE_TEXTURE2D_LOD(_LayerSettings, sampler_LayerSettings, float2((layer + 0.5) / _LayerCount, 0.5), 0).rgb;
                        shine += CalculateShine(foil, angle, input.uv, _Intensity * settings.r, max(1, _Sharpness * settings.g), _Rainbow * settings.b);
                    }
                }
                return half4(saturate(baseColor.rgb + shine), baseColor.a);
            }
            ENDHLSL
        }
    }
}
