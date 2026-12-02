// Papel en 3D (libro pop-up, figuras): textura con sombreado según el ángulo del papel respecto a una luz fija,
// reverso color papel, y balanceo de marioneta en el vértice (más fuerte arriba, cero en la bisagra de abajo).
// Barato: sin luces de Unity, sin sombras en tiempo real (las sombras suaves van horneadas en los PNG).
Shader "MM/PaperLit"
{
    Properties
    {
        _MainTex ("Texture", 2D) = "white" {}
        _Color ("Tint", Color) = (1,1,1,1)
        _Back ("Reverso", Color) = (0.96,0.93,0.87,1)
        _LightDir ("Hacia la luz", Vector) = (-0.35,0.8,-0.5,0)
        _Ambient ("Ambiente", Range(0,1)) = 0.68
        _Sway ("Balanceo", Float) = 0
        _SwaySpeed ("Velocidad", Float) = 1.4
        _Phase ("Fase", Float) = 0
        _Fade ("Fundido", Range(0,1)) = 1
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
            fixed4 _Color, _Back;
            float4 _LightDir;
            float _Ambient, _Sway, _SwaySpeed, _Phase, _Fade;
            struct a2v { float4 vertex : POSITION; float3 normal : NORMAL; float2 uv : TEXCOORD0; };
            struct v2f { float4 pos : SV_POSITION; float2 uv : TEXCOORD0; float3 n : TEXCOORD1; };
            v2f vert (a2v v)
            {
                v2f o;
                // marioneta: el papel se dobla hacia los lados, más arriba más (uv.y² desde la bisagra)
                float k = v.uv.y * v.uv.y;
                float t = _Time.y * _SwaySpeed + _Phase;
                v.vertex.x += sin(t) * _Sway * k;
                v.vertex.z += sin(t * 0.73 + 1.7) * _Sway * 0.5 * k;
                o.pos = UnityObjectToClipPos(v.vertex);
                o.uv = v.uv;
                o.n = UnityObjectToWorldNormal(v.normal);
                return o;
            }
            fixed4 frag (v2f i, fixed facing : VFACE) : SV_Target
            {
                float3 n = normalize(i.n) * (facing > 0 ? 1 : -1);
                float d = saturate(dot(n, normalize(_LightDir.xyz)));
                float shade = _Ambient + (1 - _Ambient) * d;
                fixed4 tex = tex2D(_MainTex, i.uv);
                fixed4 c = facing > 0 ? tex * _Color : fixed4(_Back.rgb, tex.a);
                c.rgb *= shade;
                c.a *= _Fade;
                return c;
            }
            ENDCG
        }
    }
}
