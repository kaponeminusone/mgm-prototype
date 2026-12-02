using UnityEngine;

namespace MM
{
    /// <summary>
    /// "Traje de época": piezas 2D (blusa, falda, mangas, pañuelo) en mallas de 6×6 que se deforman con los puntos del cuerpo.
    /// Cada pieza se define por 4 esquinas calculadas desde la pose y se interpola bilinealmente para que se estire sin quebrarse.
    /// </summary>
    public class Garment : MonoBehaviour
    {
        const int N = 6;

        class Piece
        {
            public Mesh M; public Transform T; public Vector3[] V; public Vector3[] Target; public bool Init;
        }

        public bool Active { get; private set; }

        VisionClient _vis;
        SkeletonOverlay _sk;
        CartagenaFrame _frame;
        Piece _skirt, _blouse, _sleeveL, _sleeveR, _head;

        public void Init(VisionClient vis, SkeletonOverlay sk, CartagenaFrame frame)
        {
            _vis = vis; _sk = sk; _frame = frame;
            _skirt = Make("skirt", 0.05f);
            _blouse = Make("blouse", 0.0f);
            _sleeveL = Make("sleeve", -0.05f);
            _sleeveR = Make("sleeve", -0.06f);
            _head = Make("headwrap", -0.1f);
            SetActive(false);
        }

        public void SetActive(bool on)
        {
            Active = on;
            gameObject.SetActive(on);
            foreach (var p in new[] { _skirt, _blouse, _sleeveL, _sleeveR, _head }) p.Init = false;
        }

        Piece Make(string sprite, float z)
        {
            var go = new GameObject(sprite);
            go.transform.SetParent(transform, false);
            go.transform.localPosition = new Vector3(0, 0, z);
            var mat = new Material(Shader.Find("MM/SpriteMesh"));
            var spr = _frame.Sprite(sprite);
            if (spr != null) mat.mainTexture = spr.texture;
            go.AddComponent<MeshRenderer>().sharedMaterial = mat;
            var m = new Mesh { name = sprite };
            var v = new Vector3[(N + 1) * (N + 1)];
            var uv = new Vector2[v.Length];
            var col = new Color[v.Length];
            var tri = new int[N * N * 6];
            int t = 0;
            for (int y = 0; y <= N; y++)
                for (int x = 0; x <= N; x++)
                {
                    uv[y * (N + 1) + x] = new Vector2((float)x / N, 1f - (float)y / N);
                    col[y * (N + 1) + x] = Color.white;
                }
            for (int y = 0; y < N; y++)
                for (int x = 0; x < N; x++)
                {
                    int i = y * (N + 1) + x;
                    tri[t++] = i; tri[t++] = i + 1; tri[t++] = i + N + 1;
                    tri[t++] = i + 1; tri[t++] = i + N + 2; tri[t++] = i + N + 1;
                }
            m.vertices = v; m.uv = uv; m.colors = col; m.triangles = tri;
            m.MarkDynamic();
            go.AddComponent<MeshFilter>().sharedMesh = m;
            return new Piece { M = m, T = go.transform, V = v, Target = new Vector3[4] };
        }

        /// <summary>Asigna esquinas (arriba-izq, arriba-der, abajo-izq, abajo-der) suavizadas y rellena la malla.</summary>
        void Fit(Piece p, Vector3 tl, Vector3 tr, Vector3 bl, Vector3 br)
        {
            var c = new[] { tl, tr, bl, br };
            float k = p.Init ? Mathf.Clamp01(Time.deltaTime * 14f) : 1f;
            for (int i = 0; i < 4; i++) p.Target[i] = Vector3.Lerp(p.Target[i], new Vector3(c[i].x, c[i].y, 0), k);
            p.Init = true;
            for (int y = 0; y <= N; y++)
            {
                float fy = (float)y / N;
                Vector3 l = Vector3.Lerp(p.Target[0], p.Target[2], fy), r = Vector3.Lerp(p.Target[1], p.Target[3], fy);
                for (int x = 0; x <= N; x++) p.V[y * (N + 1) + x] = Vector3.Lerp(l, r, (float)x / N);
            }
            p.M.vertices = p.V;
            p.M.RecalculateBounds();
        }

        static Vector3 Perp(Vector3 d) => new Vector3(-d.y, d.x, 0).normalized;

        void Limb(Piece p, Vector3 a, Vector3 b, float wTop, float wBot)
        {
            var d = b - a;
            b += d * 0.15f;
            var n = Perp(d);
            // la manga se dibuja de arriba (hombro) a abajo (codo)
            Fit(p, a - n * wTop / 2, a + n * wTop / 2, b - n * wBot / 2, b + n * wBot / 2);
        }

        void LateUpdate()
        {
            var r = _vis.Latest;
            bool ok = _vis.Connected && r != null && r.HasPose && r.Vis(11) > 0.5f && r.Vis(12) > 0.5f;
            foreach (var p in new[] { _skirt, _blouse, _sleeveL, _sleeveR, _head }) p.T.gameObject.SetActive(ok);
            if (!ok) return;
            Vector3 W(int i) => _sk.ToWorld(r.P(i));

            Vector3 sL = W(11), sR = W(12), hL = W(23), hR = W(24);
            if (sL.x > sR.x) { (sL, sR) = (sR, sL); (hL, hR) = (hR, hL); }
            float sw = Vector3.Distance(sL, sR);
            var up = Vector3.up;
            var sC = (sL + sR) / 2; var hC = (hL + hR) / 2;
            float hw = Mathf.Max(Vector3.Distance(hL, hR), sw * 0.7f);

            // blusa: hombros ensanchados y algo más arriba; abajo a la altura de la cadera
            Vector3 sDir = (sR - sL).normalized;
            Fit(_blouse, sC - sDir * sw * 0.68f + up * sw * 0.18f, sC + sDir * sw * 0.68f + up * sw * 0.18f,
                hC - sDir * hw * 0.62f + up * sw * 0.05f, hC + sDir * hw * 0.62f + up * sw * 0.05f);

            // falda: de la cadera hasta los tobillos (o rodillas), con vuelo
            Vector3 bottom;
            bool ankles = r.Vis(27) > 0.4f || r.Vis(28) > 0.4f;
            if (ankles) bottom = (W(27) + W(28)) / 2;
            else if (r.Vis(25) > 0.4f || r.Vis(26) > 0.4f) bottom = (W(25) + W(26)) / 2 + (((W(25) + W(26)) / 2) - hC) * 0.9f;
            else bottom = hC - up * sw * 2.2f;
            bottom.y = Mathf.Min(bottom.y, hC.y - sw * 1.2f);
            float flare = Mathf.Max(hw * 2.3f, ankles ? Mathf.Abs(W(27).x - W(28).x) * 1.25f : 0f);
            Fit(_skirt, hC - sDir * hw * 0.7f + up * sw * 0.12f, hC + sDir * hw * 0.7f + up * sw * 0.12f,
                new Vector3(bottom.x - flare / 2, bottom.y - sw * 0.08f, 0), new Vector3(bottom.x + flare / 2, bottom.y - sw * 0.08f, 0));

            // mangas: hombro → codo
            Vector3 eL = W(13), eR = W(14);
            if (eL.x > eR.x && r.Vis(13) > 0.4f && r.Vis(14) > 0.4f) (eL, eR) = (eR, eL);
            var shL = sL + (sL - sC).normalized * sw * 0.05f;
            var shR = sR + (sR - sC).normalized * sw * 0.05f;
            Limb(_sleeveL, shL, Vector3.Distance(eL, sL) < Vector3.Distance(eL, sR) ? eL : eR, sw * 0.48f, sw * 0.40f);
            Limb(_sleeveR, shR, Vector3.Distance(eR, sR) < Vector3.Distance(eR, sL) ? eR : eL, sw * 0.48f, sw * 0.40f);

            // pañuelo: centrado entre orejas, encima de la cabeza, rotado con la inclinación
            Vector3 earL = W(7), earR = W(8);
            if (earL.x > earR.x) (earL, earR) = (earR, earL);
            float ew = Mathf.Max(Vector3.Distance(earL, earR), sw * 0.35f);
            Vector3 ed = (earR - earL).normalized, eu = new Vector3(-ed.y, ed.x, 0);
            if (eu.y < 0) eu = -eu;
            Vector3 hc = (earL + earR) / 2 + eu * ew * 0.55f;
            float w = ew * 2.1f, h = w * 0.72f;
            Fit(_head, hc - ed * w / 2 + eu * h / 2, hc + ed * w / 2 + eu * h / 2, hc - ed * w / 2 - eu * h / 2, hc + ed * w / 2 - eu * h / 2);
        }
    }
}
