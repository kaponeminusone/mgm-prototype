// Low-poly con sombreado plano por vértice: color de vértice × (ambiente + difusa) + borde. Muy barato.
Shader "MM/FlatLit"
{
    Properties
    {
        _LightDir ("Light dir", Vector) = (-0.45, 0.8, -0.55, 0)
        _Ambient ("Ambient", Range(0, 1)) = 0.5
        _Tint ("Tint", Color) = (1, 1, 1, 1)
    }
    SubShader
    {
        Tags { "RenderType" = "Opaque" "Queue" = "Geometry+10" }
        ZWrite On
        Cull Off
        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"
            float4 _LightDir;
            float _Ambient;
            fixed4 _Tint;
            struct a2v { float4 vertex : POSITION; float3 normal : NORMAL; fixed4 color : COLOR; };
            struct v2f { float4 pos : SV_POSITION; fixed4 color : COLOR; };
            v2f vert (a2v v)
            {
                v2f o;
                o.pos = UnityObjectToClipPos(v.vertex);
                float3 n = normalize(UnityObjectToWorldNormal(v.normal));
                float d = saturate(dot(n, normalize(_LightDir.xyz)));
                float rim = pow(1 - saturate(abs(n.z)), 3) * 0.18;
                o.color = fixed4(v.color.rgb * _Tint.rgb * (_Ambient + (1 - _Ambient) * d) + rim, 1);
                return o;
            }
            fixed4 frag (v2f i) : SV_Target { return i.color; }
            ENDCG
        }
    }
}
