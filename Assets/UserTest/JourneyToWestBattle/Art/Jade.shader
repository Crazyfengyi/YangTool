Shader "JourneyBattle/Jade"
{
    Properties
    {
        _MainTex ("图案", 2D) = "white" {}
        _Color ("颜色", Color) = (1,1,1,1)
        _Shape ("裁剪形状", Float) = 0
        _Crop ("图集区域", Vector) = (1,1,0,0)
    }
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "Queue"="Transparent" "RenderType"="Transparent" }
        Pass
        {
            Cull Off
            ZWrite Off
            Blend SrcAlpha OneMinusSrcAlpha
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            TEXTURE2D(_MainTex); SAMPLER(sampler_MainTex);
            CBUFFER_START(UnityPerMaterial)
                float4 _Color, _Crop;
                float _Shape;
            CBUFFER_END
            struct Output { float4 pos : SV_POSITION; float2 uv : TEXCOORD0; float3 normal : TEXCOORD1; };
            Output vert(float3 p:POSITION, float2 uv:TEXCOORD0, float3 n:NORMAL)
            {
                Output o;
                o.pos = TransformObjectToHClip(p);
                o.uv = uv;
                o.normal = TransformObjectToWorldNormal(n);
                return o;
            }
            half4 frag(Output i):SV_Target
            {
                float2 p = i.uv * 2 - 1;
                float d = length(p);
                half4 c = SAMPLE_TEXTURE2D(_MainTex,sampler_MainTex,i.uv*_Crop.xy+_Crop.zw) * _Color;
                if (_Shape == 1) c.a *= 1-smoothstep(0.96,1,d);
                if (_Shape == 2) c.a *= pow(saturate(1-d*d),2);
                if (_Shape == 3) c.a *= 1-smoothstep(0.018,0.063,abs(d-.9));
                if (_Shape == 4) c.a *= step(abs(p.y),.5-.5*p.x);
                if (_Shape == 5)
                {
                    float2 edge = abs(p)*float2(1,1.56)-float2(.725,1.219);
                    float border = length(max(edge,0))+min(max(edge.x,edge.y),0)-.092;
                    c.a *= .95*exp(-abs(border)*19);
                }
                if (_Shape == 6)
                {
                    c.rgb *= .88 + .12 * (1-dot(p,p));
                    c.rgb += .012 * (1+sin(i.uv.x*22 + _Time.y)) * smoothstep(.5,.95,abs(p.x));
                }
                if (_Shape == 7)
                {
                    float3 n = normalize(i.normal);
                    float direct = saturate(dot(n,normalize(float3(-.6,.8,-.45))));
                    float shine = pow(saturate(dot(n,normalize(float3(-.4,.53,-1)))),24);
                    c.rgb = lerp(float3(.09,.035,.008),float3(.98,.59,.15),direct) * i.uv.y + shine*.65;
                }
                return c;
            }
            ENDHLSL
        }
    }
}
