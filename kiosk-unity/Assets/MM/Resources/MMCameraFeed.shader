// Muestra (o copia) la imagen de la cámara: recorte "cover", rotación en pasos de 90°, espejo y volteos.
Shader "MM/CameraFeed"
{
    Properties
    {
        _MainTex ("Texture", 2D) = "black" {}
        _Crop ("Crop (x, y, w, h)", Vector) = (0, 0, 1, 1)
        _Rot ("Rotation steps", Float) = 0
        _Mirror ("Mirror", Float) = 1
        _FlipSrc ("Flip source V", Float) = 0
        _FlipOut ("Flip output V", Float) = 0
    }
    SubShader
    {
        Tags { "RenderType" = "Opaque" "Queue" = "Geometry" }
        ZWrite Off
        Cull Off
        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"

            sampler2D _MainTex;
            float4 _Crop;
            float _Rot, _Mirror, _FlipSrc, _FlipOut;

            struct v2f { float4 pos : SV_POSITION; float2 uv : TEXCOORD0; };

            v2f vert (appdata_img v)
            {
                v2f o;
                o.pos = UnityObjectToClipPos(v.vertex);
                o.uv = v.texcoord;
                return o;
            }

            fixed4 frag (v2f i) : SV_Target
            {
                float2 q = i.uv;
                if (_FlipOut > 0.5) q.y = 1 - q.y;
                if (_Mirror > 0.5) q.x = 1 - q.x;
                float2 r = _Crop.xy + q * _Crop.zw;   // coordenadas en la imagen ya enderezada
                float2 s = r;
                int rot = (int)round(_Rot);
                if (rot == 1) s = float2(1 - r.y, r.x);
                else if (rot == 2) s = float2(1 - r.x, 1 - r.y);
                else if (rot == 3) s = float2(r.y, 1 - r.x);
                if (_FlipSrc > 0.5) s.y = 1 - s.y;
                return fixed4(tex2D(_MainTex, s).rgb, 1);
            }
            ENDCG
        }
    }
}
