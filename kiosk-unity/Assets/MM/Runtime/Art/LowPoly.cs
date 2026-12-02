using System.Collections.Generic;
using UnityEngine;

namespace MM
{
    /// <summary>Generador de mallas low-poly con sombreado plano y color por vértice.</summary>
    public static class LowPoly
    {
        static Material _mat;
        public static Material Mat => _mat != null ? _mat : (_mat = new Material(Shader.Find("MM/FlatLit")));

        /// <summary>Elipsoide facetado. Los triángulos bajo y=bellyY usan el color del vientre.</summary>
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
                    var col = cy < bellyY ? belly : top;
                    b.Tri(a, c, d, col, Vector3.zero);
                    b.Tri(a, d, e, col, Vector3.zero);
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
                b.Tri(p0, apex, p1, c, center);
                b.Tri(p0, p1, Vector3.zero, c * 0.8f, center);
            }
            return b.Build("cone");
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
            readonly List<int> _t = new List<int>();

            public void Tri(Vector3 a, Vector3 b, Vector3 c, Color col, Vector3 center)
            {
                var n = Vector3.Cross(b - a, c - a);
                if (n.sqrMagnitude < 1e-12f) return;
                n.Normalize();
                if (Vector3.Dot(n, (a + b + c) / 3f - center) < 0) { (b, c) = (c, b); n = -n; }
                int i = _v.Count;
                _v.Add(a); _v.Add(b); _v.Add(c);
                _n.Add(n); _n.Add(n); _n.Add(n);
                _c.Add(col); _c.Add(col); _c.Add(col);
                _t.Add(i); _t.Add(i + 1); _t.Add(i + 2);
            }

            public Mesh Build(string name)
            {
                var m = new Mesh { name = name };
                m.SetVertices(_v);
                m.SetNormals(_n);
                m.SetColors(_c);
                m.SetTriangles(_t, 0);
                m.RecalculateBounds();
                return m;
            }
        }
    }
}
