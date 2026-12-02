using System.Collections.Generic;
using UnityEngine;

namespace MM
{
    /// <summary>
    /// Generador de mallas low-poly con estilo papercraft: caras separadas (sombreado plano), color por vértice con un
    /// tinte distinto por pieza de papel, coordenadas baricéntricas en uv y máscara de aristas en uv2 para que el shader
    /// MM/Papercraft dibuje los pliegues (pero no la diagonal que parte cada cuadrilátero en dos triángulos).
    /// </summary>
    public static class LowPoly
    {
        static Material _mat;
        // se dibuja después de los sprites (cola 3100): la iguana y el sombrero quedan delante de olas y adornos
        public static Material Mat => _mat != null ? _mat : (_mat = new Material(Shader.Find("MM/Papercraft")) { renderQueue = 3100 });

        /// <summary>Variación leve de color por pieza: papeles de distintos pliegos.</summary>
        static Color Jitter(Color c, int seed)
        {
            uint h = (uint)(seed * 2654435761u);
            float a = ((h & 0xFF) / 255f - 0.5f) * 0.12f;
            float b = (((h >> 8) & 0xFF) / 255f - 0.5f) * 0.035f;
            return new Color(Mathf.Clamp01(c.r + a + b), Mathf.Clamp01(c.g + a), Mathf.Clamp01(c.b + a - b), c.a);
        }

        /// <summary>Elipsoide facetado. Las piezas bajo y=bellyY usan el color del vientre.</summary>
        public static Mesh Ellipsoid(Vector3 r, int seg, int rings, Color top, Color belly, float bellyY = -0.15f)
        {
            var pts = new Vector3[(rings + 1) * (seg + 1)];
            for (int i = 0; i <= rings; i++)
            {
                float th = (float)i / rings * Mathf.PI;
                for (int j = 0; j <= seg; j++)
                {
                    float ph = (float)j / seg * Mathf.PI * 2f;
                    pts[i * (seg + 1) + j] = new Vector3(Mathf.Sin(th) * Mathf.Cos(ph) * r.x, Mathf.Cos(th) * r.y, Mathf.Sin(th) * Mathf.Sin(ph) * r.z);
                }
            }
            var b = new Builder();
            for (int i = 0; i < rings; i++)
                for (int j = 0; j < seg; j++)
                {
                    Vector3 a = pts[i * (seg + 1) + j], c = pts[(i + 1) * (seg + 1) + j], d = pts[(i + 1) * (seg + 1) + j + 1], e = pts[i * (seg + 1) + j + 1];
                    float cy = (a.y + c.y + d.y + e.y) / 4f / Mathf.Max(0.0001f, r.y);
                    var col = Jitter(cy < bellyY ? belly : top, i * 131 + j * 17 + seg);
                    // la diagonal a–d es interna a la pieza: sin pliegue (máscara 0 en la arista opuesta a c y a e)
                    b.Tri(a, c, d, col, Vector3.zero, new Vector3(1, 0, 1));
                    b.Tri(a, d, e, col, Vector3.zero, new Vector3(1, 1, 0));
                }
            return b.Build("ellipsoid");
        }

        /// <summary>Cono facetado con la punta en +Y.</summary>
        public static Mesh Cone(float radius, float height, int seg, Color c)
        {
            var b = new Builder();
            var apex = new Vector3(0, height, 0);
            var center = new Vector3(0, height * 0.3f, 0);
            for (int j = 0; j < seg; j++)
            {
                float a0 = (float)j / seg * Mathf.PI * 2f, a1 = (float)(j + 1) / seg * Mathf.PI * 2f;
                var p0 = new Vector3(Mathf.Cos(a0) * radius, 0, Mathf.Sin(a0) * radius);
                var p1 = new Vector3(Mathf.Cos(a1) * radius, 0, Mathf.Sin(a1) * radius);
                b.Tri(p0, apex, p1, Jitter(c, j * 7 + seg), center, Vector3.one);
                b.Tri(p0, p1, Vector3.zero, c * 0.8f, center, Vector3.one);
            }
            return b.Build("cone");
        }

        /// <summary>
        /// Superficie de revolución (torno): un perfil de puntos (radio, altura) girado sobre Y en "seg" caras.
        /// Cada tramo del perfil es una banda con su color (p. ej. los anillos del sombrero vueltiao).
        /// </summary>
        public static Mesh Lathe(Vector2[] profile, Color[] bandColors, int seg, Vector3 center)
        {
            var b = new Builder();
            for (int k = 0; k < profile.Length - 1; k++)
            {
                var col = bandColors[k % bandColors.Length];
                for (int j = 0; j < seg; j++)
                {
                    float a0 = (float)j / seg * Mathf.PI * 2f, a1 = (float)(j + 1) / seg * Mathf.PI * 2f;
                    Vector3 P(Vector2 p, float a) => new Vector3(Mathf.Cos(a) * p.x, p.y, Mathf.Sin(a) * p.x);
                    Vector3 a = P(profile[k], a0), c = P(profile[k + 1], a0), d = P(profile[k + 1], a1), e = P(profile[k], a1);
                    var cj = Jitter(col, k * 31 + j * 7);
                    b.Tri(a, c, d, cj, center, new Vector3(1, 0, 1));
                    b.Tri(a, d, e, cj, center, new Vector3(1, 1, 0));
                }
            }
            return b.Build("lathe");
        }

        public static Transform Pivot(string name, Transform parent, Vector3 localPos)
        {
            var t = new GameObject(name).transform;
            t.SetParent(parent, false);
            t.localPosition = localPos;
            return t;
        }

        public static Transform Part(string name, Transform parent, Mesh mesh, Vector3 localPos, Vector3 localEuler)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.localPosition = localPos;
            go.transform.localEulerAngles = localEuler;
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            var mr = go.AddComponent<MeshRenderer>();
            mr.sharedMaterial = Mat;
            mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            mr.receiveShadows = false;
            return go.transform;
        }

        class Builder
        {
            readonly List<Vector3> _v = new List<Vector3>();
            readonly List<Vector3> _n = new List<Vector3>();
            readonly List<Color> _c = new List<Color>();
            readonly List<Vector2> _uv = new List<Vector2>();
            readonly List<Vector3> _mask = new List<Vector3>();
            readonly List<int> _t = new List<int>();

            /// <summary>mask: 1 = dibujar el pliegue en la arista opuesta al 1.er/2.º/3.er vértice.</summary>
            public void Tri(Vector3 a, Vector3 b, Vector3 c, Color col, Vector3 center, Vector3 mask)
            {
                var n = Vector3.Cross(b - a, c - a);
                if (n.sqrMagnitude < 1e-12f) return;
                n.Normalize();
                if (Vector3.Dot(n, (a + b + c) / 3f - center) < 0) { (b, c) = (c, b); n = -n; mask = new Vector3(mask.x, mask.z, mask.y); }
                int i = _v.Count;
                _v.Add(a); _v.Add(b); _v.Add(c);
                _n.Add(n); _n.Add(n); _n.Add(n);
                _c.Add(col); _c.Add(col); _c.Add(col);
                _uv.Add(new Vector2(1, 0)); _uv.Add(new Vector2(0, 1)); _uv.Add(new Vector2(0, 0));
                _mask.Add(mask); _mask.Add(mask); _mask.Add(mask);
                _t.Add(i); _t.Add(i + 1); _t.Add(i + 2);
            }

            public Mesh Build(string name)
            {
                var m = new Mesh { name = name };
                m.SetVertices(_v);
                m.SetNormals(_n);
                m.SetColors(_c);
                m.SetUVs(0, _uv);
                m.SetUVs(1, _mask);
                m.SetTriangles(_t, 0);
                m.RecalculateBounds();
                return m;
            }
        }
    }
}
