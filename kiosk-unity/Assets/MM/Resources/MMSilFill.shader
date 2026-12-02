// Relleno de la silueta guía (H3): la textura trae en R la distancia al borde (0 en la línea guía → 1 en lo más
// profundo) y en A el interior. Se pinta lo que está a menos de _Progress del borde: se colorea desde la línea hacia adentro.
Shader "MM/SilFill"
{
    Properties
    {
        [PerRendererData] _MainTex ("Distancias", 2D) = "black" {}
        _Color ("Color", Color) = (0.72, 0.89, 0.78, 0.55)
        _Progress ("Avance", Range(0, 1)) = 0
    }
    SubShader
    {
        Tags { "Queue" = "Transparent" "RenderType" = "Transparent" "IgnoreProjector" = "True" }
        Blend SrcAlpha OneMinusSrcAlpha
        ZWrite Off
        Cull Off
        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"
            sampler2D _MainTex;
            fixed4 _Color;
            float _Progress;
            struct a2v { float4 vertex : POSITION; float2 uv : TEXCOORD0; fixed4 color : COLOR; };
            struct v2f { float4 pos : SV_POSITION; float2 uv : TEXCOORD0; fixed4 color : COLOR; };
            v2f vert (a2v v) { v2f o; o.pos = UnityObjectToClipPos(v.vertex); o.uv = v.uv; o.color = v.color; return o; }
            fixed4 frag (v2f i) : SV_Target
            {
                fixed4 t = tex2D(_MainTex, i.uv);
                float edge = 1 - smoothstep(_Progress - 0.04, _Progress, t.r);
                float a = t.a * edge * step(0.001, _Progress);
                return fixed4(_Color.rgb, _Color.a * a * i.color.a);
            }
            ENDCG
        }
    }
}
