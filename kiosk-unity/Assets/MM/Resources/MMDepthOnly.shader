// Solo profundidad: la silueta aproximada de la persona (armada con el esqueleto) se escribe en el z-buffer del
// escenario 3D de la historia, a la distancia real de la persona. Lo que está detrás queda tapado por su cuerpo;
// lo que está delante se dibuja encima. No pinta color.
Shader "MM/DepthOnly"
{
    SubShader
    {
        Tags { "Queue" = "Geometry-10" "RenderType" = "Opaque" }
        ColorMask 0
        ZWrite On
        Cull Off
        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"
            float4 vert (float4 v : POSITION) : SV_POSITION { return UnityObjectToClipPos(v); }
            fixed4 frag () : SV_Target { return 0; }
            ENDCG
        }
    }
}
