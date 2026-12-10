Shader "Demo/StencilModel"
{
    Properties { _Color ("Color", Color) = (0.05, 0.8, 1, 1) }
    SubShader
    {
        Tags { "Queue"="Geometry+10" "RenderType"="Opaque" }
        Pass
        {
            Tags { "LightMode"="UniversalForward" }
            Stencil { Ref 1 Comp Equal Pass Keep }
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"
            float4 _Color;
            struct appdata { float4 vertex : POSITION; float3 normal : NORMAL; };
            struct v2f { float4 vertex : SV_POSITION; float3 normal : TEXCOORD0; };
            v2f vert(appdata v) { v2f o; o.vertex = UnityObjectToClipPos(v.vertex); o.normal = UnityObjectToWorldNormal(v.normal); return o; }
            half4 frag(v2f i) : SV_Target { float light = 0.35 + 0.65 * saturate(dot(normalize(i.normal), normalize(float3(-0.4, 0.8, -0.6)))); return half4(_Color.rgb * light, 1); }
            ENDHLSL
        }
    }
}
