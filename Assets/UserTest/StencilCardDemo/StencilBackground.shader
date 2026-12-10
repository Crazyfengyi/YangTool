Shader "Demo/StencilBackground"
{
    Properties { _Color ("Color", Color) = (0.01, 0.015, 0.05, 1) }
    SubShader
    {
        Tags { "Queue"="Geometry+1" "RenderType"="Opaque" }
        Pass
        {
            Tags { "LightMode"="UniversalForward" }
            Cull Off
            ZWrite Off
            Stencil { Ref 1 Comp Equal Pass Keep }
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"
            float4 _Color;
            float4 vert(float4 vertex : POSITION) : SV_POSITION { return UnityObjectToClipPos(vertex); }
            half4 frag() : SV_Target { return _Color; }
            ENDHLSL
        }
    }
}
