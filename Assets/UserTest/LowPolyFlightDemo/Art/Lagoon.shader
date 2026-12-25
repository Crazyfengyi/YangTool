Shader "LowPolyFlight/Lagoon"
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
            struct Varyings { float4 position : SV_POSITION; float2 uv : TEXCOORD0; float2 world : TEXCOORD1; };
            Varyings Vert(float3 position : POSITION)
            {
                Varyings o;
                o.position = TransformObjectToHClip(position);
                o.uv = position.xz;
                o.world = TransformObjectToWorld(position).xz - .73 * _WorldSpaceCameraPos.xz;
                return o;
            }
            half4 Frag(Varyings i) : SV_Target
            {
                half3 water = lerp(half3(.24,.77,.86), half3(.54,.93,.81), saturate(.55 + .45*i.uv.y));
                float2 p = i.world;
                water += .015 * sin(.33*p.x + .28*p.y) + .011 * sin(.7*p.y - .26*p.x);
                float2 cell = p * float2(.28,.36);
                float2 id = floor(cell);
                float h = frac(sin(dot(id,float2(21.8,43.9))) * 3698.4);
                float2 q = frac(cell) - .22 - .56 * float2(h,frac(11*h));
                q.y += .017 * sin(_Time.y + h*30);
                float sparkle = saturate(1-abs(q.x)*7-abs(q.y)*64);
                water += sparkle * (.06 + .23 * pow(saturate(sin(h*99+_Time.y*2)),3));
                #ifndef UNITY_COLORSPACE_GAMMA
                    water = SRGBToLinear(water);
                #endif
                return half4(water,1);
            }
            ENDHLSL
        }
    }
}
