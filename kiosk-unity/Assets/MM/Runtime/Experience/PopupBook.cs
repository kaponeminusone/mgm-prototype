using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering.Universal;

namespace MM
{
    /// <summary>
    /// Libro pop-up para elegir la experiencia, en la parte inferior de la pantalla.
    /// - Páginas curvas que se hunden hacia el lomo, grosor del bloque de hojas y sombra suave bajo el libro.
    /// - Cada doble página es una experiencia: figuras de papel con bisagra en la base que se levantan con rebote.
    /// - Pasar página: las figuras se pliegan, la hoja (malla subdividida) gira sobre el lomo curvándose como papel
    ///   (el borde libre va rezagado) y al caer se levantan las nuevas.
    /// Gestos: deslizar a los lados = pasar página · tocar el libro = elegir.
    /// Cámara en perspectiva superpuesta (URP overlay) que solo ve la capa del libro.
    /// </summary>
    public class PopupBook : MonoBehaviour
    {
        public const int Layer = 9;
        public int Index { get; private set; }
        public int Count => Spreads.Length;
        public bool Visible { get; private set; }
        public event Action<int> OnChanged;
        public event Action<int> OnChoose;

        // figura: sprite, x (−3..3, lomo en 0), z (−1.1 frente .. 1.1 fondo), alto, balanceo.
        // Alto negativo = montada sobre la figura anterior (la blusa sobre la falda) y se pliega con ella.
        static readonly (string s, float x, float z, float h, float sway)[][] Spreads =
        {
            new[] { ("p_palm", -1.75f, 0.70f, 2.9f, 0.10f), ("p_palm", 1.85f, 0.75f, 2.6f, 0.10f), ("p_flowers", -0.95f, 0.35f, 1.4f, 0.06f),
                    ("p_drum", 0.55f, 0.30f, 1.75f, 0.03f), ("p_maracas", -0.35f, -0.25f, 1.25f, 0.08f), ("p_hat", 1.35f, -0.30f, 1.0f, 0.05f),
                    ("p_flowers", 2.2f, 0.1f, 1.1f, 0.06f), ("p_arepa", -1.7f, -0.45f, 0.75f, 0.02f) },
            new[] { ("p_cloud", -1.2f, 0.95f, 1.0f, 0.05f), ("p_cloud", 1.6f, 0.95f, 0.85f, 0.05f), ("p_castle", 0.65f, 0.55f, 1.9f, 0.0f),
                    ("p_galleon", -1.1f, 0.15f, 2.1f, 0.07f), ("p_cannon", 1.45f, -0.30f, 0.95f, 0.0f), ("p_cannon", -2.1f, -0.35f, 0.8f, 0.0f) },
            new[] { ("p_balcony", -1.45f, 0.70f, 2.3f, 0.0f), ("p_flowers", -2.15f, 0.30f, 1.2f, 0.06f), ("p_skirt", 0.45f, 0.20f, 1.5f, 0.04f),
                    ("p_blouse", 0f, -0.01f, -1.45f, 0.03f), ("p_headwrap", 1.75f, -0.15f, 0.95f, 0.06f), ("p_flowers", 2.15f, 0.65f, 1.3f, 0.06f),
                    ("p_heart", -0.55f, -0.35f, 0.6f, 0.05f) },
            new[] { ("p_palm", -2.0f, 0.75f, 2.8f, 0.10f), ("p_palm", 1.2f, 0.85f, 2.4f, 0.10f), ("p_flowers", -0.9f, 0.40f, 1.3f, 0.06f),
                    ("p_hat", 0.35f, 0.05f, 1.35f, 0.05f), ("p_flowers", 2.2f, 0.30f, 1.2f, 0.06f), ("p_butterfly", -1.5f, -0.25f, 0.55f, 0.12f),
                    ("p_heart", 1.5f, -0.40f, 0.55f, 0.05f) },
        };

        class Fig { public Transform T; public Material M; public float Delay; public bool Mounted; }

        const float PageW = 3.0f, PageD = 2.25f, Lift = 0.22f, Gutter = 0.38f;
        const int Cols = 16;
        Camera _cam;
        Transform _root, _turn;
        Mesh _turnMesh;
        Vector3[] _turnV;
        readonly List<Fig> _figs = new List<Fig>();
        readonly Dictionary<string, Texture2D> _tex = new Dictionary<string, Texture2D>();
        float _pop, _popTarget, _turnT = -1, _appear, _t;
        int _turnDir, _pending = -1;
        Vector2 _down, _lastPos; bool _pressing; float _downT;

        /// <summary>Altura de la página a una distancia u del lomo (0..1): se hunde en el lomo y se aplana hacia el borde.</summary>
        static float PageY(float u)
        {
            float k = Mathf.Clamp01(u / Gutter);
            return Lift * Mathf.Sin(k * Mathf.PI * 0.5f) - (u > Gutter ? (u - Gutter) * 0.06f : 0);
        }

        public void Init(Camera main)
        {
            _root = new GameObject("BookRoot").transform;
            _root.SetParent(transform, false);
            _root.localPosition = new Vector3(0, -100, 0);   // lejos del mundo 2D; solo lo ve la cámara del libro

            // cámara: lente estrecha desde lejos (poca distorsión), ~42° de elevación, el libro queda abajo en pantalla
            var cg = new GameObject("BookCam");
            cg.transform.SetParent(transform, false);
            _cam = cg.AddComponent<Camera>();
            _cam.cullingMask = 1 << Layer;
            _cam.fieldOfView = 33;
            _cam.nearClipPlane = 1f; _cam.farClipPlane = 60;
            float D = 18.5f, elev = 42f * Mathf.Deg2Rad;
            cg.transform.position = _root.position + new Vector3(0, D * Mathf.Sin(elev), -D * Mathf.Cos(elev));
            cg.transform.rotation = Quaternion.Euler(30.5f, 0, 0);
            var data = _cam.GetUniversalAdditionalCameraData();
            data.renderType = CameraRenderType.Overlay;
            data.renderShadows = false;
            main.GetUniversalAdditionalCameraData().cameraStack.Add(_cam);
            main.cullingMask &= ~(1 << Layer);

            // sombra suave bajo el libro, tapa con grosor, bloque de hojas y páginas curvas
            Flat("shadow", ShadowTex(), new Color(0.1f, 0.12f, 0.2f, 0.45f), new Vector3(-PageW - 0.9f, -0.32f, -PageD / 2 - 0.7f), new Vector2(PageW * 2 + 1.8f, PageD + 1.5f), 2970);
            var coverCol = new Color(0.96f, 0.62f, 0.56f);
            Flat("cover", null, coverCol, new Vector3(-PageW - 0.14f, -0.16f, -PageD / 2 - 0.14f), new Vector2(PageW * 2 + 0.28f, PageD + 0.28f), 2975);
            Edge("coverFront", coverCol * 0.85f, new Vector3(-PageW - 0.14f, -0.16f, -PageD / 2 - 0.14f), PageW * 2 + 0.28f, 0.1f, 2976);
            Edge("blockFront", new Color(0.93f, 0.9f, 0.84f), new Vector3(-PageW + 0.02f, -0.06f, -PageD / 2 + 0.01f), PageW * 2 - 0.04f, 0.1f, 2977);
            Page("pageL", "page_left", left: true, 2985);
            Page("pageR", "page_right", left: false, 2985);

            // hoja que gira: malla subdividida que se curva en cada cuadro
            _turn = new GameObject("turn").transform;
            _turn.SetParent(_root, false);
            _turnMesh = PageMesh(left: false, out _turnV);
            _turnMesh.MarkDynamic();
            _turn.gameObject.AddComponent<MeshFilter>().sharedMesh = _turnMesh;
            var tm = new Material(Shader.Find("MM/PaperLit")) { mainTexture = Tex("page_right"), renderQueue = 2995 };
            _turn.gameObject.AddComponent<MeshRenderer>().sharedMaterial = tm;
            _turn.gameObject.SetActive(false);

            // precargar todas las texturas para que el primer paso de página no se trabe (~280 ms en el HP)
            foreach (var sp in Spreads) foreach (var f in sp) Tex(f.s);
            BuildSpread(0);
            SetLayer(transform, Layer);
            _cam.enabled = false;
            gameObject.SetActive(false);
        }

        static Texture2D ShadowTex()
        {
            var t = new Texture2D(64, 64, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp };
            for (int y = 0; y < 64; y++)
                for (int x = 0; x < 64; x++)
                {
                    float dx = (x - 31.5f) / 32f, dy = (y - 31.5f) / 32f;
                    float a = Mathf.Clamp01(1 - Mathf.Sqrt(dx * dx * 0.9f + dy * dy * 1.1f));
                    t.SetPixel(x, y, new Color(1, 1, 1, a * a));
                }
            t.Apply();
            return t;
        }

        Texture2D Tex(string name)
        {
            if (name == null) return Texture2D.whiteTexture;
            if (!_tex.TryGetValue(name, out var t)) _tex[name] = t = Resources.Load<Texture2D>("Paper/" + name);
            return t;
        }

        Material Mat(Texture tex, Color tint, int queue)
        {
            return new Material(Shader.Find("MM/PaperLit")) { mainTexture = tex, color = tint, renderQueue = queue };
        }

        Transform MeshObj(string name, Mesh m, Material mat)
        {
            var go = new GameObject(name);
            go.transform.SetParent(_root, false);
            go.AddComponent<MeshFilter>().sharedMesh = m;
            go.AddComponent<MeshRenderer>().sharedMaterial = mat;
            return go.transform;
        }

        Transform Flat(string name, Texture tex, Color tint, Vector3 o, Vector2 size, int queue)
        {
            var m = new Mesh { name = name };
            m.vertices = new[] { o, o + new Vector3(size.x, 0, 0), o + new Vector3(0, 0, size.y), o + new Vector3(size.x, 0, size.y) };
            m.normals = new[] { Vector3.up, Vector3.up, Vector3.up, Vector3.up };
            m.uv = new[] { new Vector2(0, 0), new Vector2(1, 0), new Vector2(0, 1), new Vector2(1, 1) };
            m.triangles = new[] { 0, 2, 1, 1, 2, 3 };
            m.RecalculateBounds();
            return MeshObj(name, m, Mat(tex ?? Texture2D.whiteTexture, tint, queue));
        }

        /// <summary>Cara frontal vertical (grosor de la tapa o del bloque de hojas).</summary>
        void Edge(string name, Color c, Vector3 o, float w, float h, int queue)
        {
            var m = new Mesh { name = name };
            m.vertices = new[] { o, o + new Vector3(w, 0, 0), o + new Vector3(0, h, 0), o + new Vector3(w, h, 0) };
            m.normals = new[] { Vector3.back, Vector3.back, Vector3.back, Vector3.back };
            m.uv = new[] { new Vector2(0, 0), new Vector2(1, 0), new Vector2(0, 1), new Vector2(1, 1) };
            m.triangles = new[] { 0, 2, 1, 1, 2, 3 };
            m.RecalculateBounds();
            MeshObj(name, m, Mat(Texture2D.whiteTexture, c, queue));
        }

        /// <summary>Malla de página curva: Cols columnas desde el lomo hacia afuera.</summary>
        Mesh PageMesh(bool left, out Vector3[] verts)
        {
            var m = new Mesh();
            verts = new Vector3[(Cols + 1) * 2];
            var uv = new Vector2[verts.Length];
            var tri = new int[Cols * 6];
            for (int i = 0; i <= Cols; i++)
            {
                float u = i / (float)Cols;
                float x = (left ? -1 : 1) * u * PageW, y = PageY(u);
                verts[i * 2] = new Vector3(x, y, -PageD / 2);
                verts[i * 2 + 1] = new Vector3(x, y, PageD / 2);
                float uu = left ? 1 - u : u;
                uv[i * 2] = new Vector2(uu, 0); uv[i * 2 + 1] = new Vector2(uu, 1);
            }
            for (int i = 0; i < Cols; i++)
            {
                int a = i * 2;
                if (left) { tri[i * 6] = a; tri[i * 6 + 1] = a + 2; tri[i * 6 + 2] = a + 1; tri[i * 6 + 3] = a + 1; tri[i * 6 + 4] = a + 2; tri[i * 6 + 5] = a + 3; }
                else { tri[i * 6] = a; tri[i * 6 + 1] = a + 1; tri[i * 6 + 2] = a + 2; tri[i * 6 + 3] = a + 1; tri[i * 6 + 4] = a + 3; tri[i * 6 + 5] = a + 2; }
            }
            m.vertices = verts; m.uv = uv; m.triangles = tri;
            m.RecalculateNormals();
            m.RecalculateBounds();
            return m;
        }

        void Page(string name, string tex, bool left, int queue)
        {
            var m = PageMesh(left, out _);
            m.name = name;
            MeshObj(name, m, Mat(Tex(tex), Color.white, queue));
        }

        /// <summary>Figura de pie con la bisagra en la base (pivote abajo al centro), apoyada sobre la página curva.</summary>
        Fig Figure(string sprite, float x, float z, float h, float sway, int i)
        {
            var tex = Tex(sprite);
            float w = h * tex.width / (float)tex.height;
            var m = new Mesh { name = sprite };
            m.vertices = new[] { new Vector3(-w / 2, 0, 0), new Vector3(w / 2, 0, 0), new Vector3(-w / 2, h, 0), new Vector3(w / 2, h, 0) };
            m.normals = new[] { Vector3.back, Vector3.back, Vector3.back, Vector3.back };
            m.uv = new[] { new Vector2(0, 0), new Vector2(1, 0), new Vector2(0, 1), new Vector2(1, 1) };
            m.triangles = new[] { 0, 2, 1, 1, 2, 3 };
            m.RecalculateBounds();
            var mat = Mat(tex, Color.white, 3000 + Mathf.RoundToInt((1.5f - z) * 10));   // las del fondo primero
            mat.SetFloat("_Sway", sway);
            mat.SetFloat("_Phase", i * 1.7f);
            var t = MeshObj(sprite, m, mat);
            t.localPosition = new Vector3(x, PageY(Mathf.Abs(x) / PageW) + 0.01f, z);
            t.gameObject.layer = Layer;
            return new Fig { T = t, M = mat, Delay = i * 0.06f };
        }

        void BuildSpread(int idx)
        {
            foreach (var f in _figs) if (!f.Mounted) Destroy(f.T.gameObject);
            _figs.Clear();
            var sp = Spreads[idx];
            for (int i = 0; i < sp.Length; i++)
            {
                if (sp[i].h < 0 && _figs.Count > 0)
                {
                    var parent = _figs[_figs.Count - 1];
                    var child = Figure(sp[i].s, 0, 0, -sp[i].h, sp[i].sway, i);
                    float ph = parent.T.GetComponent<MeshFilter>().sharedMesh.bounds.max.y;
                    child.T.SetParent(parent.T, false);
                    child.T.localPosition = new Vector3(sp[i].x, ph * 0.86f, sp[i].z);
                    child.Mounted = true;
                    child.M.renderQueue = parent.M.renderQueue - 1;
                    _figs.Add(child);
                    continue;
                }
                _figs.Add(Figure(sp[i].s, sp[i].x, sp[i].z, sp[i].h, sp[i].sway, i));
            }
            Index = idx;
            _pop = 0;
            _popTarget = 1;
        }

        static void SetLayer(Transform t, int layer)
        {
            t.gameObject.layer = layer;
            foreach (Transform c in t) SetLayer(c, layer);
        }

        public void Show(int index = 0)
        {
            gameObject.SetActive(true);
            _cam.enabled = true;
            Visible = true;
            _appear = 0;
            _turnT = -1; _pending = -1;
            _turn.gameObject.SetActive(false);
            BuildSpread(Mathf.Clamp(index, 0, Count - 1));
            SetLayer(_root, Layer);
            OnChanged?.Invoke(Index);
        }

        public void Hide()
        {
            Visible = false;
            _popTarget = 0;
        }

        public void Turn(int dir)
        {
            if (_turnT >= 0 || !Visible) return;
            _turnDir = dir;
            _pending = (Index + dir + Count) % Count;
            _popTarget = 0;     // primero se pliegan las figuras
            _turnT = 0;
        }

        static float EaseOutBack(float x) { const float c1 = 1.6f, c3 = c1 + 1; return 1 + c3 * Mathf.Pow(x - 1, 3) + c1 * Mathf.Pow(x - 1, 2); }

        /// <summary>
        /// Curva la hoja que gira: avanzando desde el lomo, el ángulo de cada tramo baja (el borde libre va rezagado),
        /// así la hoja se ve doblada como papel y no como una tabla. p: 0 = sobre la página derecha, 1 = sobre la izquierda.
        /// </summary>
        void BendTurn(float p)
        {
            float baseA = p * Mathf.PI;                       // giro del tramo junto al lomo
            float curl = Mathf.Sin(p * Mathf.PI) * 1.25f;     // cuánto se rezaga el borde a mitad del giro
            float settle = Mathf.SmoothStep(0, 1, Mathf.Min(p, 1 - p) * 8f);   // 0 al reposar sobre una página
            float step = PageW / Cols;
            Vector2 pos = new Vector2(0, PageY(0));
            for (int i = 0; i <= Cols; i++)
            {
                if (i > 0)
                {
                    float u = (i - 0.5f) / Cols;
                    float a = baseA - curl * u;
                    // al empezar y al terminar, seguir la curva de la página donde reposa (no atravesarla)
                    float rest = Mathf.Atan2(PageY(u + 0.5f / Cols) - PageY(u - 0.5f / Cols), step);
                    float restA = p < 0.5f ? rest : Mathf.PI - rest;
                    a = Mathf.Lerp(restA, a, settle);
                    pos += new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * step;
                }
                float y = Mathf.Max(pos.y, 0.02f) + 0.012f;
                _turnV[i * 2] = new Vector3(pos.x, y, -PageD / 2);
                _turnV[i * 2 + 1] = new Vector3(pos.x, y, PageD / 2);
            }
            _turnMesh.vertices = _turnV;
            _turnMesh.RecalculateNormals();
            _turnMesh.RecalculateBounds();
        }

        void Update()
        {
            float dt = Time.deltaTime;
            _t += dt;
            HandleInput();

            // el libro sube desde abajo al aparecer y baja al ocultarse
            _appear = Mathf.MoveTowards(_appear, Visible ? 1 : 0, dt * (Visible ? 1.6f : 2.5f));
            if (!Visible && _appear <= 0) { _cam.enabled = false; gameObject.SetActive(false); return; }
            float a = Visible ? EaseOutBack(_appear) : _appear;
            _root.localPosition = new Vector3(0, -100 - (1 - a) * 7f, (1 - a) * -2f);
            _root.localRotation = Quaternion.Euler(0, Mathf.Sin(_t * 0.45f) * 1.0f, 0);

            // pasar página: pliegue (0–0.3 s) → giro curvo de la hoja (0.3–1.1 s) → figuras nuevas
            if (_turnT >= 0)
            {
                _turnT += dt;
                if (_turnT > 0.3f && _pending >= 0 && !_turn.gameObject.activeSelf)
                {
                    _turn.gameObject.SetActive(true);
                    foreach (var f in _figs) if (!f.Mounted) f.T.gameObject.SetActive(false);
                }
                if (_turn.gameObject.activeSelf)
                {
                    float k = Mathf.Clamp01((_turnT - 0.3f) / 0.8f);
                    float e = k * k * (3 - 2 * k);
                    BendTurn(_turnDir > 0 ? e : 1 - e);
                    if (k >= 1)
                    {
                        _turn.gameObject.SetActive(false);
                        BuildSpread(_pending);
                        SetLayer(_root, Layer);
                        _pending = -1;
                        _turnT = -1;
                        OnChanged?.Invoke(Index);
                    }
                }
            }

            // figuras: bisagra en X; 90° = acostada hacia el fondo, 0° = de pie (con rebote al subir)
            _pop = Mathf.MoveTowards(_pop, _popTarget, dt * (_popTarget > _pop ? 1.5f : 3.6f));
            for (int i = 0; i < _figs.Count; i++)
            {
                var f = _figs[i];
                if (f.Mounted) continue;
                float k = Mathf.Clamp01(_pop * 1.45f - f.Delay);
                float e = _popTarget > 0.5f ? EaseOutBack(k) : k;
                float idle = Mathf.Sin(_t * 1.1f + i) * 2.0f * k;
                f.T.localRotation = Quaternion.Euler((1 - e) * 90f + idle, Mathf.Sin(_t * 0.7f + i * 2) * 3f * k, 0);
            }
        }

        // ---------------- gestos (entrada clásica: es la que llega en el HP con X11) ----------------
        void HandleInput()
        {
            if (!Visible) return;
#if ENABLE_LEGACY_INPUT_MANAGER
            bool down = Input.GetMouseButton(0) || Input.touchCount > 0;
            Vector2 pos = Input.touchCount > 0 ? Input.GetTouch(0).position : (Vector2)Input.mousePosition;
            float zone = Screen.height * 0.40f;   // solo la franja del libro (abajo)
            if (down && !_pressing && pos.y < zone) { _pressing = true; _down = pos; _downT = Time.unscaledTime; }
            if (!down && _pressing)
            {
                _pressing = false;
                var d = _lastPos - _down;
                float min = Screen.width * 0.08f;
                if (Mathf.Abs(d.x) > min && Mathf.Abs(d.x) > Mathf.Abs(d.y)) Turn(d.x < 0 ? 1 : -1);
                else if (d.magnitude < min * 0.6f && Time.unscaledTime - _downT < 0.6f && _turnT < 0) OnChoose?.Invoke(Index);
            }
            if (down) _lastPos = pos;
#endif
        }
    }
}
