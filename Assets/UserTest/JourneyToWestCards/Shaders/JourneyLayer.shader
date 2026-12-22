Shader "YangTool/Journey/Layer"
{
    Properties
    {
        _MainTex ("图层", 2D) = "white" {}
        _FoilMap ("RGB 闪膜", 2D) = "black" {}
        _Color ("颜色", Color) = (1,1,1,1)
        _Intensity ("闪膜强度", Range(0,3)) = 0
        _Sharpness ("锐度", Range(1,64)) = 22
        _Rainbow ("彩虹强度", Range(0,1)) = 0.27
        _FoilEnabled ("显示闪膜", Float) = 1
        _Ref ("窗口编号", Float) = 0
        [Enum(UnityEngine.Rendering.CompareFunction)] _Comp ("模板比较", Float) = 8
        [Enum(UnityEngine.Rendering.StencilOp)] _Op ("模板写入", Float) = 0
        [Enum(Off,0,RGBA,15)] _Channels ("颜色写入", Float) = 15
        _Cutoff ("裁切阈值", Range(0,1)) = 0.001
        _Ripple ("飘动幅度", Float) = 0
    }
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "Queue"="Transparent" "RenderType"="Transparent" }
        Pass
        {
            Cull Back
            ZWrite Off
            Blend SrcAlpha OneMinusSrcAlpha, One OneMinusSrcAlpha
            ColorMask [_Channels]
            Stencil
            {
                Ref [_Ref]
                ReadMask 15
                WriteMask 15
                Comp [_Comp]
                Pass [_Op]
            }

            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            TEXTURE2D(_MainTex); SAMPLER(sampler_MainTex);
            TEXTURE2D(_FoilMap); SAMPLER(sampler_FoilMap);
            CBUFFER_START(UnityPerMaterial)
                float4 _MainTex_ST, _Color;
                float _Intensity, _Sharpness, _Rainbow, _FoilEnabled, _Cutoff, _Ripple;
            CBUFFER_END
            struct Attributes { float4 positionOS : POSITION; float2 uv : TEXCOORD0; };
            struct Varyings { float4 positionCS : SV_POSITION; float2 uv : TEXCOORD0; float3 view : TEXCOORD1; };

            Varyings vert(Attributes v)
            {
                Varyings o;
                o.positionCS = TransformObjectToHClip(v.positionOS.xyz);
                o.uv = v.uv;
                // 去掉平面宽高缩放对观察角度的影响
                float3 eye = GetCameraPositionWS() - TransformObjectToWorld(v.positionOS.xyz);
                o.view = float3(dot(eye,TransformObjectToWorldDir(float3(1,0,0))),
                                dot(eye,TransformObjectToWorldDir(float3(0,1,0))),
                                dot(eye,TransformObjectToWorldDir(float3(0,0,-1))));
                return o;
            }

            half4 frag(Varyings i) : SV_Target
            {
                float2 uv = i.uv;
                uv.y += _Ripple * sin(uv.x * 7 + _Time.y * 1.8) * sin(uv.y * 3.14159);
                half4 color = SAMPLE_TEXTURE2D(_MainTex,sampler_MainTex,TRANSFORM_TEX(uv,_MainTex)) * _Color;
                clip(color.a - _Cutoff);
                if (_Intensity * _FoilEnabled > 0)
                {
                    // 沿用 Card Foil 的红通道强度和绿蓝通道反光角度
                    float3 foil = SAMPLE_TEXTURE2D(_FoilMap,sampler_FoilMap,uv).rgb;
                    float2 angle = i.view.xy / max(abs(i.view.z),0.001);
                    float2 delta = angle - (foil.gb - 0.5) * 1.6;
                    float reflection = exp(-dot(delta,delta) * _Sharpness);
                    float hue = (foil.g + foil.b) * 2 + angle.x * 1.3 - angle.y + uv.x * 0.3;
                    float3 spectrum = 0.55 + 0.45 * cos(6.2831853 * (hue + float3(0,0.667,0.333)));
                    color.rgb += lerp(float3(1,0.82,0.49),spectrum,_Rainbow) * foil.r * reflection * _Intensity;
                }
                return color;
            }
            ENDHLSL
        }
    }
}
