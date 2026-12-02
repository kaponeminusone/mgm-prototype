using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering.Universal;

namespace MM
{
    /// <summary>
    /// Narrador de historias por fragmentos (voz + subtítulo) sobre un escenario de papel en 3D.
    /// - Cámara en perspectiva superpuesta (como el libro): las piezas de papel avanzan hacia la cámara por los costados
    ///   y salen del cuadro por los lados (como caminar entre un bosque de papel), sin desvanecerse en el centro.
    /// - Ritmo: el protagonista de cada fragmento llega frenando, se detiene a un lado de la persona mientras se narra
    ///   lo suyo y luego sigue su camino.
    /// - Filas de olas (o arena, pasto) en el piso como en un teatro de papel; una silueta invisible de la persona,
    ///   armada con su esqueleto y puesta a su distancia real, escribe profundidad: las filas de detrás quedan tapadas
    ///   por su cuerpo y las de delante le cubren las piernas. Al avanzar, las olas pasan de detrás a delante.
    /// - La fila "de pararse aquí" (distancia pedida por el fragmento) se tiñe de verde cuando la persona está ahí.
    /// </summary>
    public class StoryDirector : MonoBehaviour
    {
        public class Seg
        {
            public string Es, En;
            public (string s, float h, int n, float yMin, float yMax)[] Ambient;
            public string Hero;           // textura protagonista ("p_..."), "3d:hat" para el sombrero 3D, o null
            public float HeroH = 2.4f, HeroY = 2.6f;
            public int HeroSide = 1;      // −1 izquierda, 1 derecha
            public string Event;          // "iguana.drop" al inicio · "hat.throw" al terminar el texto
            public float Floor = 1.8f;    // distancia sugerida a la pantalla (m)
            public string Rows = "sea";   // filas del piso: "sea", "sand", "grass"
        }

        public class Story
        {
            public string Id, Audio;
            public Color Veil;
            public Seg[] Segs;
        }

        public static readonly Story Siege = new Story
        {
            Id = "1741", Audio = "story1741", Veil = new Color(0.03f, 0.05f, 0.12f, 0.45f),
            Segs = new[]
            {
                new Seg { Es = "Año 1741. Una flota de casi doscientos barcos aparece frente a Cartagena de Indias.",
                          En = "1741. A fleet of almost two hundred ships appears off Cartagena de Indias.",
                          Hero = "p_galleon", HeroH = 1.5f, HeroY = 0.4f, HeroSide = 1, Floor = 2.0f, Rows = "sea",
                          Ambient = new[] { ("p_galleon", 0.9f, 4, 0.1f, 0.5f), ("p_cloud", 0.8f, 4, 2.2f, 3.2f) } },
                new Seg { Es = "El almirante inglés Edward Vernon viene a conquistar la ciudad más fortificada del Caribe.",
                          En = "English admiral Edward Vernon comes to conquer the most fortified city in the Caribbean.",
                          Hero = "p_cannon", HeroH = 0.8f, HeroY = 0.3f, HeroSide = -1, Floor = 2.0f, Rows = "sea",
                          Ambient = new[] { ("p_galleon", 0.9f, 3, 0.1f, 0.5f), ("p_cloud", 0.9f, 5, 2.0f, 3.2f) } },
                new Seg { Es = "Desde el Castillo de San Felipe, Blas de Lezo y la gente de Cartagena resisten durante semanas.",
                          En = "From San Felipe Castle, Blas de Lezo and the people of Cartagena resist for weeks.",
                          Hero = "p_castle", HeroH = 1.4f, HeroY = 0f, HeroSide = 1, Floor = 1.6f, Rows = "sand",
                          Ambient = new[] { ("p_cannon", 0.6f, 3, 0f, 0.2f), ("p_cloud", 0.8f, 4, 2.2f, 3.2f), ("p_palm", 1.6f, 4, 0f, 0f) } },
                new Seg { Es = "Las murallas que hoy recorres fueron testigos de esa defensa.",
                          En = "The walls you walk today witnessed that defense.",
                          Hero = "p_balcony", HeroH = 1.5f, HeroY = 0f, HeroSide = -1, Floor = 1.6f, Rows = "sand",
                          Ambient = new[] { ("p_palm", 1.7f, 5, 0f, 0f), ("p_flowers", 0.6f, 4, 0f, 0.3f) } },
                new Seg { Es = "Hoy, tú también eres parte de su historia.",
                          En = "Today, you are also part of its history.",
                          Hero = "p_hat", HeroH = 0.8f, HeroY = 1.9f, HeroSide = 1, Floor = 1.8f, Rows = "grass",
                          Ambient = new[] { ("p_drum", 0.6f, 2, 0f, 0f), ("p_butterfly", 0.3f, 7, 1f, 2.6f), ("p_flowers", 0.6f, 4, 0f, 0.2f) } },
            }
        };

        public static readonly Story Iguanas = new Story
        {
            Id = "iguanas", Audio = "storyiguana", Veil = new Color(1f, 0.93f, 0.82f, 0.18f),
            Segs = new[]
            {
                new Seg { Es = "¡Cuidado arriba! En el Parque del Centenario de Cartagena viven muchísimas iguanas… y a veces caen de los árboles.",
                          En = "Look up! Lots of iguanas live in Cartagena's Centenario Park… and sometimes they fall from the trees.",
                          Event = "iguana.drop", Floor = 1.8f, Rows = "grass",
                          Ambient = new[] { ("p_palm", 1.8f, 5, 0f, 0f), ("p_flowers", 0.6f, 4, 0f, 0.3f) } },
                new Seg { Es = "Pasan el día tomando el sol en las ramas y bajan a comer hojas y flores. Son tranquilas: mírala, pero no la molestes.",
                          En = "They spend the day sunbathing on the branches and come down to eat leaves and flowers. They are calm: watch, but don't bother them.",
                          Hero = "p_flowers", HeroH = 0.9f, HeroY = 0.2f, HeroSide = 1, Floor = 1.8f, Rows = "grass",
                          Ambient = new[] { ("p_butterfly", 0.3f, 7, 1f, 2.6f), ("p_palm", 1.7f, 3, 0f, 0f) } },
                new Seg { Es = "Otro tesoro del Caribe colombiano es el sombrero vueltiao, tejido a mano por el pueblo zenú con fibra de caña flecha.",
                          En = "Another treasure of the Colombian Caribbean is the sombrero vueltiao, hand-woven by the Zenú people from caña flecha fiber.",
                          Hero = "3d:hat", HeroH = 2.4f, HeroY = 3.2f, HeroSide = 1, Floor = 1.6f, Rows = "grass",
                          Ambient = new[] { ("p_butterfly", 0.3f, 5, 1f, 2.6f), ("p_flowers", 0.6f, 3, 0f, 0.3f) } },
                new Seg { Es = "Entre más vueltas tiene su trenza, más fino es. ¡Atrápalo, es para ti!",
                          En = "The more turns its braid has, the finer it is. Catch it, it's for you!",
                          Event = "hat.throw", Floor = 1.6f, Rows = "grass",
                          Ambient = new[] { ("p_heart", 0.3f, 5, 1.2f, 2.6f), ("p_butterfly", 0.3f, 5, 1f, 2.6f) } },
            }
        };

        public bool Playing { get; private set; }
        public int Index { get; private set; } = -1;
        public Story Current { get; private set; } = Siege;
        public int Count => Current.Segs.Length;
        public string Text => Index < 0 ? "" : (_lang == "en" ? Current.Segs[Mathf.Min(Index, Count - 1)].En : Current.Segs[Mathf.Min(Index, Count - 1)].Es);
        public bool Speaking => _audio != null && _audio.isPlaying;
        public float FloorTarget => Index >= 0 ? Current.Segs[Mathf.Min(Index, Count - 1)].Floor : 1.8f;
        public event Action Finished;

        public const int Layer = 10;
        const float ZFar = 20f, CamY = 1.45f;

        class Card { public Transform T; public MeshRenderer R; public MaterialPropertyBlock B; public float X, Y, Z, Speed, H, Age, Spin, Rot; public bool Hero, Leaving; }
        class Row { public Transform T; public MeshRenderer R; public MaterialPropertyBlock B; public float Z, Phase, Dir; public string Kind; public int Var; }

        CartagenaFrame _frame;
        Companion _companion;
        VueltiaoHat _hat;
        VisionClient _vis;
        SkeletonOverlay _sk;
        AudioSource _audio;
        SpriteRenderer _dim;
        Camera _cam;
        Transform _root;
        Mesh _quad, _occMesh;
        MeshRenderer _occ;
        readonly Dictionary<string, Material> _mats = new Dictionary<string, Material>();
        readonly List<Card> _cards = new List<Card>();
        readonly Stack<Card> _pool = new Stack<Card>();
        readonly List<Row> _rows = new List<Row>();
        Row _standRow;
        string _lang = "es";
        float _segT, _segLen, _clipLen, _spawnT, _hatK, _floorY = 0f, _personZ = 1.8f, _stageFade;
        int _spawned;
        bool _eventDone, _heroShown;
        Card _hero;

        public void Init(CartagenaFrame frame, Companion companion, VueltiaoHat hat, VisionClient vis, SkeletonOverlay sk)
        {
            _frame = frame; _companion = companion; _hat = hat; _vis = vis; _sk = sk;
            _audio = gameObject.AddComponent<AudioSource>();
            _audio.playOnAwake = false;
            // velo sobre la cámara (oscuro en 1741, cálido y suave en las iguanas) en la cámara ortográfica principal
            var dimGo = new GameObject("dim");
            dimGo.transform.SetParent(transform, false);
            _dim = dimGo.AddComponent<SpriteRenderer>();
            _dim.sprite = _frame.Sprite("dot");
            _dim.sharedMaterial = new Material(Shader.Find("MM/Sprite"));
            _dim.sortingOrder = -1000;
            dimGo.transform.localPosition = new Vector3(0, 0, 0.2f);
            dimGo.transform.localScale = new Vector3(40, 60, 1);
            dimGo.SetActive(false);

            // escenario 3D: raíz lejos del mundo 2D y cámara en perspectiva superpuesta que solo ve su capa
            _root = new GameObject("Escenario").transform;
            _root.SetParent(transform, false);
            _root.position = new Vector3(0, -200, 0);
            var cg = new GameObject("CamaraHistoria");
            cg.transform.SetParent(_root, false);
            cg.transform.localPosition = new Vector3(0, CamY, 0);
            cg.transform.localRotation = Quaternion.Euler(4f, 0, 0);
            _cam = cg.AddComponent<Camera>();
            _cam.cullingMask = 1 << Layer;
            _cam.fieldOfView = 52;
            _cam.nearClipPlane = 0.3f; _cam.farClipPlane = 60;
            var data = _cam.GetUniversalAdditionalCameraData();
            data.renderType = CameraRenderType.Overlay;
            data.renderShadows = false;
            Camera.main.GetUniversalAdditionalCameraData().cameraStack.Add(_cam);
            Camera.main.cullingMask &= ~(1 << Layer);
            _cam.enabled = false;

            _quad = new Mesh { name = "carta" };
            _quad.vertices = new[] { new Vector3(-.5f, 0, 0), new Vector3(.5f, 0, 0), new Vector3(-.5f, 1, 0), new Vector3(.5f, 1, 0) };
            _quad.normals = new[] { Vector3.back, Vector3.back, Vector3.back, Vector3.back };
            _quad.uv = new[] { new Vector2(0, 0), new Vector2(1, 0), new Vector2(0, 1), new Vector2(1, 1) };
            _quad.triangles = new[] { 0, 2, 1, 1, 2, 3 };
            _quad.RecalculateBounds();

            // silueta invisible de la persona (solo profundidad)
            var og = new GameObject("SiluetaOcultadora");
            og.transform.SetParent(_root, false);
            og.layer = Layer;
            _occMesh = new Mesh { name = "silueta" };
            _occMesh.MarkDynamic();
            og.AddComponent<MeshFilter>().sharedMesh = _occMesh;
            _occ = og.AddComponent<MeshRenderer>();
            _occ.sharedMaterial = new Material(Shader.Find("MM/DepthOnly"));

            // filas del piso (se reciclan desde el fondo)
            for (int i = 0; i < 9; i++) _rows.Add(NewRow(i));
            _standRow = NewRow(99);
            _root.gameObject.SetActive(false);
        }

        Material MatFor(string tex)
        {
            if (_mats.TryGetValue(tex, out var m)) return m;
            var t = Resources.Load<Texture2D>("Paper/" + tex);
            m = new Material(Shader.Find("MM/PaperLit")) { mainTexture = t };
            m.SetFloat("_Ambient", 0.9f);
            _mats[tex] = m;
            return m;
        }

        (Transform, MeshRenderer) NewCardObject(string name)
        {
            var go = new GameObject(name);
            go.transform.SetParent(_root, false);
            go.layer = Layer;
            go.AddComponent<MeshFilter>().sharedMesh = _quad;
            var r = go.AddComponent<MeshRenderer>();
            return (go.transform, r);
        }

        Row NewRow(int i)
        {
            var (t, r) = NewCardObject("fila");
            return new Row { T = t, R = r, B = new MaterialPropertyBlock(), Z = 1.0f + i * 1.25f, Phase = i * 1.7f, Dir = i % 2 == 0 ? 1 : -1, Var = i };
        }

        public void Play(Story story, string lang)
        {
            Current = story;
            _lang = lang;
            Playing = true;
            _dim.color = story.Veil;
            _dim.gameObject.SetActive(true);
            _root.gameObject.SetActive(true);
            _cam.enabled = true;
            _stageFade = 0;
            for (int i = 0; i < _rows.Count; i++) _rows[i].Z = 1.0f + i * 1.25f;
            StartSegment(0);
        }

        public void Stop()
        {
            Playing = false;
            Index = -1;
            _audio.Stop();
            _dim.gameObject.SetActive(false);
            foreach (var c in _cards) { c.T.gameObject.SetActive(false); _pool.Push(c); }
            _cards.Clear();
            _hero = null;
            _root.gameObject.SetActive(false);
            _cam.enabled = false;
            if (_hat.State == VueltiaoHat.St.Showcase) _hat.Hide();
        }

        void StartSegment(int i)
        {
            Index = i;
            _segT = 0; _spawnT = 0; _spawned = 0;
            _eventDone = false; _heroShown = false; _hatK = 0;
            var clip = Resources.Load<AudioClip>($"Audio/{Current.Audio}_{_lang}_{i}");
            _clipLen = clip != null ? clip.length : 5f;
            _segLen = Mathf.Max(_clipLen + 1.8f, 5f);
            if (clip != null) { _audio.clip = clip; _audio.PlayDelayed(0.4f); }
            Debug.Log($"[MM] historia {Current.Id} {i + 1}/{Count}: {Text}");
            if (Current.Segs[i].Event == "iguana.drop") _companion.DropIn();
        }

        void Update()
        {
            float dt = Time.deltaTime;
            if (!_root.gameObject.activeSelf) return;
            _stageFade = Mathf.MoveTowards(_stageFade, 1, dt * 1.5f);
            if (Playing)
            {
                _segT += dt;
                var seg = Current.Segs[Mathf.Clamp(Index, 0, Count - 1)];
                if (!_heroShown && seg.Hero != null && _segT > 0.2f)
                {
                    _heroShown = true;
                    if (seg.Hero != "3d:hat") _hero = Spawn(seg.Hero, seg.HeroH, seg.HeroY, hero: true, side: seg.HeroSide);
                }
                if (seg.Hero == "3d:hat") UpdateHat3D(seg, dt);
                int total = 0;
                foreach (var p in seg.Ambient) total += p.n;
                _spawnT += dt;
                float every = _segLen * 0.85f / Mathf.Max(1, total);
                while (_spawned < total && _spawnT >= every * _spawned)
                {
                    int k = _spawned, idx = 0;
                    while (k >= seg.Ambient[idx].n) { k -= seg.Ambient[idx].n; idx++; }
                    var p = seg.Ambient[idx];
                    Spawn(p.s, p.h, UnityEngine.Random.Range(p.yMin, p.yMax), hero: false, side: 0);
                    _spawned++;
                }
                if (!_eventDone && _segT > _clipLen + 0.5f)
                {
                    _eventDone = true;
                    if (_hero != null) _hero.Leaving = true;
                    if (seg.Event == "hat.throw") _hat.Throw();
                }
                if (_segT >= _segLen)
                {
                    if (Index + 1 < Count) StartSegment(Index + 1);
                    else { Playing = false; _frame.Burst(new Vector3(0, 2, -1.6f), 60); Finished?.Invoke(); }
                }
            }
            UpdatePerson(dt);
            UpdateRows(dt);
            UpdateCards(dt);
        }

        // ---------------- persona: distancia, piso y silueta ocultadora ----------------
        bool StagePoint(Vector2 imgPoint, float z, out Vector3 local)
        {
            local = Vector3.zero;
            var world = _sk.ToWorld(imgPoint);
            var sp = Camera.main.WorldToScreenPoint(world);
            var ray = _cam.ScreenPointToRay(sp);
            var plane = new Plane(-_root.forward, _root.TransformPoint(new Vector3(0, 0, z)));
            if (!plane.Raycast(ray, out float d)) return false;
            local = _root.InverseTransformPoint(ray.GetPoint(d));
            return true;
        }

        void UpdatePerson(float dt)
        {
            var r = _vis.Latest;
            bool ok = _vis.Connected && r != null && r.HasPose && r.Vis(11) > 0.4f && r.Vis(12) > 0.4f;
            _occ.enabled = ok;
            if (!ok) return;
            float dist = r.dist_m > 0 ? Mathf.Clamp(r.dist_m, 1.0f, 3.5f) : 1.8f;
            _personZ = Mathf.Lerp(_personZ, dist, dt * 3f);
            // piso: donde caen los tobillos a la distancia de la persona
            int ankle = r.Vis(27) > r.Vis(28) ? 27 : 28;
            if (r.Vis(ankle) > 0.3f && StagePoint(r.P(ankle), _personZ, out var a)) _floorY = Mathf.Lerp(_floorY, a.y - 0.05f, dt * 2f);

            // silueta: torso, cabeza y extremidades como franjas con grosor, en el plano z = distancia
            var verts = new List<Vector3>();
            var tris = new List<int>();
            Vector3 P(int i) { StagePoint(r.P(i), _personZ, out var v); return v; }
            float sw = Vector3.Distance(P(11), P(12));
            void Quad(Vector3 a0, Vector3 a1, Vector3 a2, Vector3 a3)
            {
                int b = verts.Count;
                verts.Add(a0); verts.Add(a1); verts.Add(a2); verts.Add(a3);
                tris.AddRange(new[] { b, b + 1, b + 2, b, b + 2, b + 3 });
            }
            void Limb(int i, int j, float w)
            {
                if (r.Vis(i) < 0.3f || r.Vis(j) < 0.3f) return;
                var a0 = P(i); var a1 = P(j);
                var n = Vector3.Cross(a1 - a0, Vector3.forward).normalized * w * 0.5f;
                var ext = (a1 - a0).normalized * w * 0.3f;
                Quad(a0 - ext + n, a1 + ext + n, a1 + ext - n, a0 - ext - n);
            }
            var hipL = P(23); var hipR = P(24);
            Quad(P(11), P(12), hipR, hipL);
            Limb(11, 13, sw * .32f); Limb(13, 15, sw * .28f); Limb(12, 14, sw * .32f); Limb(14, 16, sw * .28f);
            Limb(23, 25, sw * .42f); Limb(25, 27, sw * .36f); Limb(24, 26, sw * .42f); Limb(26, 28, sw * .36f);
            Limb(11, 23, sw * .3f); Limb(12, 24, sw * .3f);
            // cabeza y cuello
            var nose = P(0);
            float hr = Mathf.Max(sw * 0.36f, 0.1f);
            int c0 = verts.Count;
            verts.Add(nose);
            for (int k = 0; k <= 12; k++) { float t = k / 12f * Mathf.PI * 2; verts.Add(nose + new Vector3(Mathf.Cos(t) * hr, Mathf.Sin(t) * hr * 1.2f + hr * 0.2f, 0)); }
            for (int k = 1; k <= 12; k++) tris.AddRange(new[] { c0, c0 + k, c0 + k + 1 });
            var neckTop = nose - new Vector3(0, hr * 0.6f, 0);
            Quad(neckTop + Vector3.left * hr * 0.5f, neckTop + Vector3.right * hr * 0.5f, (P(11) + P(12)) / 2 + Vector3.right * hr * 0.6f, (P(11) + P(12)) / 2 + Vector3.left * hr * 0.6f);
            _occMesh.Clear();
            _occMesh.SetVertices(verts);
            _occMesh.SetTriangles(tris, 0);
            _occMesh.RecalculateBounds();
        }

        // ---------------- filas del piso: olas/arena/pasto que se mecen y avanzan ----------------
        string RowTex(string kind, int v)
        {
            switch (kind)
            {
                case "sand": return v % 3 == 0 ? "scene_sandrow" : $"scene_waverow_{v % 4}";
                case "grass": return $"scene_grassrow_{v % 3}";
                default: return $"scene_waverow_{v % 4}";
            }
        }

        void UpdateRows(float dt)
        {
            string kind = Index >= 0 ? Current.Segs[Mathf.Min(Index, Count - 1)].Rows : "sea";
            float speed = Playing ? 0.55f : 0.15f;
            float t = Time.time;
            foreach (var row in _rows)
            {
                row.Z -= speed * dt;
                if (row.Z < 0.7f) { row.Z += _rows.Count * 1.25f; row.Kind = null; }
                if (row.Kind != kind) { row.Kind = kind; row.R.sharedMaterial = MatFor(RowTex(kind, row.Var)); }
                PlaceRow(row, row.Z, t, 1f);
            }
            // fila "párate aquí": arena clara a la distancia pedida; se tiñe de verde si la persona está ahí
            if (_standRow.R.sharedMaterial == null) _standRow.R.sharedMaterial = MatFor("scene_sandrow");
            var rr = _vis.Latest;
            bool there = _vis.Connected && rr != null && rr.presence && rr.dist_m > 0 && Mathf.Abs(rr.dist_m - FloorTarget) < 0.35f;
            PlaceRow(_standRow, FloorTarget + 0.15f, t, 0.75f, there ? new Color(0.78f, 0.95f, 0.82f, 1) : new Color(1, 1, 1, 0.85f));
        }

        void PlaceRow(Row row, float z, float t, float hScale, Color? tint = null)
        {
            // alto real constante (~45 cm, algo más al fondo como mar de fondo): las filas cercanas tapan las piernas;
            // ancho = lo que se ve a esa distancia + margen para el vaivén (sin achicar la ola más de lo que mide)
            float halfW = Mathf.Tan(_cam.fieldOfView * 0.5f * Mathf.Deg2Rad) * _cam.aspect * z;
            var tex = row.R.sharedMaterial != null ? row.R.sharedMaterial.mainTexture : null;
            float aspect = tex != null ? (float)tex.width / tex.height : 4.5f;
            float h = 0.42f * hScale * (1 + z * 0.07f);
            float w = Mathf.Max(halfW * 2.5f, h * aspect);
            row.T.localPosition = new Vector3(Mathf.Sin(t * 0.7f + row.Phase) * 0.15f * row.Dir * z * 0.3f, _floorY - h * 0.25f, z);
            row.T.localScale = new Vector3(w, h, 1);
            float far = Mathf.Clamp01((ZFar - z) / 3f);
            row.B.SetColor("_Color", (tint ?? Color.white) * new Color(1, 1, 1, far * _stageFade));
            row.R.SetPropertyBlock(row.B);
        }

        // ---------------- piezas que viajan hacia la cámara ----------------
        Card Spawn(string tex, float h, float y, bool hero, int side)
        {
            var c = _pool.Count > 0 ? _pool.Pop() : null;
            if (c == null)
            {
                var (t, r) = NewCardObject("pieza");
                c = new Card { T = t, R = r, B = new MaterialPropertyBlock() };
            }
            c.R.sharedMaterial = MatFor(tex);
            float sd = side != 0 ? side : (UnityEngine.Random.value < 0.5f ? -1f : 1f);
            // a los costados: a medio camino ya están fuera del centro y al acercarse salen del cuadro por los lados
            c.X = hero ? sd * 1.05f : sd * UnityEngine.Random.Range(1.5f, 3.6f);
            c.Y = y; c.Z = ZFar; c.H = h; c.Age = 0;
            c.Speed = hero ? 0 : UnityEngine.Random.Range(2.6f, 3.6f);
            c.Spin = tex == "p_butterfly" || tex == "p_heart" ? UnityEngine.Random.Range(-40f, 40f) : 0f;
            c.Rot = 0;
            c.Hero = hero; c.Leaving = false;
            var texObj = c.R.sharedMaterial.mainTexture;
            float aspect = texObj != null ? (float)texObj.width / texObj.height : 1;
            c.T.localScale = new Vector3(h * aspect, h, 1);
            c.B.SetFloat("_Sway", tex == "p_palm" ? 0.06f : tex == "p_flowers" ? 0.04f : 0);
            c.B.SetFloat("_Phase", UnityEngine.Random.value * 6f);
            c.T.gameObject.SetActive(true);
            _cards.Add(c);
            return c;
        }

        void UpdateCards(float dt)
        {
            const float holdZ = 3.6f;
            for (int i = _cards.Count - 1; i >= 0; i--)
            {
                var c = _cards[i];
                c.Age += dt;
                if (c.Hero && !c.Leaving)
                {
                    float k = Mathf.Clamp01(c.Age / 3f);
                    c.Z = Mathf.Lerp(ZFar, holdZ, 1 - Mathf.Pow(1 - k, 3)) - Mathf.Max(0, c.Age - 3f) * 0.05f;
                }
                else if (c.Hero)
                {
                    c.Speed = Mathf.MoveTowards(c.Speed, 5f, dt * 4f);
                    c.Z -= c.Speed * dt;
                    c.X += Mathf.Sign(c.X) * dt * 0.9f;
                }
                else c.Z -= c.Speed * dt;
                float halfW = Mathf.Tan(_cam.fieldOfView * 0.5f * Mathf.Deg2Rad) * _cam.aspect * c.Z;
                bool gone = c.Z < 0.6f || Mathf.Abs(c.X) - c.T.localScale.x * 0.5f > halfW * 1.15f;
                if (gone) { c.T.gameObject.SetActive(false); _cards.RemoveAt(i); _pool.Push(c); if (c == _hero) _hero = null; continue; }
                c.Rot += c.Spin * dt;
                bool flying = c.Spin != 0;
                float bob = flying ? Mathf.Sin(c.Age * 3f) * 0.15f : c.Hero ? Mathf.Sin(c.Age * 1.3f) * 0.04f : 0;
                c.T.localPosition = new Vector3(c.X, _floorY + c.Y + bob, c.Z);
                // las piezas miran a la cámara (un poco giradas hacia el centro, como decorados de teatro)
                c.T.localRotation = Quaternion.Euler(0, -Mathf.Sign(c.X) * 12f, c.Rot);
                float fadeIn = Mathf.Clamp01(c.Age / 0.8f) * Mathf.Clamp01((ZFar - c.Z + 0.5f) / 2f);
                c.B.SetColor("_Color", new Color(1, 1, 1, fadeIn * _stageFade));
                c.R.SetPropertyBlock(c.B);
            }
        }

        /// <summary>El sombrero 3D como protagonista: llega del fondo girando, se queda a un lado y luego espera el lanzamiento.</summary>
        void UpdateHat3D(Seg seg, float dt)
        {
            const float K = 3.2f;
            _hatK = Mathf.Clamp01(_hatK + dt / 2.6f);
            float e = 1 - Mathf.Pow(1 - _hatK, 3);
            float z = Mathf.Lerp(16f, 3.2f, e);
            float s = K / z;
            var pos = new Vector3(seg.HeroSide * 3.0f * s, seg.HeroY * s + Mathf.Sin(_segT * 1.4f) * 0.12f, 0);
            _hat.Showcase(pos, seg.HeroH * s * 0.75f);
        }
    }
}
