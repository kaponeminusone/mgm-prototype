// Papercraft 3D: cada cara es una pieza de papel. Sombreado plano suave (luz envolvente, sombras pastel), tinte
// distinto por pieza (color de vértice), líneas de pliegue claras en las aristas (coordenadas baricéntricas en uv,
// máscara de aristas en uv2 para no marcar la diagonal de cada cuadrilátero) y grano de papel procedural.
// Opaco y barato: sin texturas ni luces de Unity.
Shader "MM/Papercraft"
{
    Properties
    {
        _LightDir ("Hacia la luz", Vector) = (-0.45, 0.8, -0.55, 0)
        _Tint ("Tinte", Color) = (1, 1, 1, 1)
        _Shadow ("Sombra (mín.)", Range(0, 1)) = 0.50
        _Fold ("Pliegue", Range(0, 1)) = 0.55
        _FoldWidth ("Ancho del pliegue (px)", Range(0.3, 3)) = 1.1
        _Grain ("Grano", Range(0, 0.15)) = 0.05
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
            fixed4 _Tint;
            float _Shadow, _Fold, _FoldWidth, _Grain;
            struct a2v { float4 vertex : POSITION; float3 normal : NORMAL; fixed4 color : COLOR; float2 uv : TEXCOORD0; float3 mask : TEXCOORD1; };
            struct v2f { float4 pos : SV_POSITION; fixed4 color : COLOR; float2 bary : TEXCOORD0; float3 mask : TEXCOORD1; float3 op : TEXCOORD2; float shade : TEXCOORD3; };
            v2f vert (a2v v)
            {
                v2f o;
                o.pos = UnityObjectToClipPos(v.vertex);
                float3 n = normalize(UnityObjectToWorldNormal(v.normal));
                float d = dot(n, normalize(_LightDir.xyz)) * 0.5 + 0.5;      // luz envolvente: sin negros
                float rim = pow(1 - saturate(abs(n.z)), 3) * 0.10;
                o.shade = lerp(_Shadow, 1.06, d) + rim;
                o.color = v.color * _Tint;
                o.bary = v.uv;
                o.mask = v.mask;
                o.op = v.vertex.xyz;
                return o;
            }
            float hash(float3 p) { return frac(sin(dot(p, float3(12.9898, 78.233, 37.719))) * 43758.5453); }
            fixed4 frag (v2f i) : SV_Target
            {
                fixed3 c = i.color.rgb * i.shade;
                // grano: ruido fino fijo al objeto (no "hierve" al moverse)
                float g = hash(floor(i.op * 220.0)) - 0.5;
                c *= 1 + g * _Grain;
                // pliegues: distancia a la arista más cercana en píxeles (fwidth) · aristas enmascaradas = sin línea
                float3 b = float3(i.bary.x, i.bary.y, 1 - i.bary.x - i.bary.y);
                b += (1 - i.mask) * 9;
                float3 px = b / max(fwidth(b), 1e-5);
                float e = min(px.x, min(px.y, px.z));
                float crease = 1 - smoothstep(0, _FoldWidth, e);
                c = lerp(c, c * 1.18 + 0.06, crease * _Fold);
                return fixed4(c, 1);
            }
            ENDCG
        }
    }
}
