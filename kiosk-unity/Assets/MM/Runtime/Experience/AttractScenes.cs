using System.Collections.Generic;
using UnityEngine;

namespace MM
{
    /// <summary>
    /// Base de las escenas de bienvenida en papel (variantes C1–C4). Cada escena reacciona a la presencia de una
    /// persona (se abre, se anima) y al tocar la pantalla se dispersa desde el centro mientras la sesión avanza.
    /// Todo es sprite con el papel horneado: barato en la Intel HD 400.
    /// </summary>
    public abstract class AttractScene : MonoBehaviour
    {
        public bool Visible { get; private set; }
        public abstract string Name { get; }
        /// <summary>Ya se abrió (por presencia o por un toque) y se vio su animación de apertura.</summary>
        public bool Opened => Present > 0.95f;
        bool _engaged;
        /// <summary>Un toque antes de que alguien se acerque: la escena hace su apertura completa (como si llegara alguien).</summary>
        public void Engage() { _engaged = true; }

        protected CameraFeed Feed;
        protected VisionClient Vis;
        protected SkeletonOverlay Sk;
        protected CartagenaFrame Frame;
        protected KioskConfig Cfg;
        protected Material Mat;
        protected float T, Present, Leave, Activity;
        protected bool Leaving;
        protected float W => Feed.QuadW;
        protected float H => Feed.QuadH;
        protected const float Z = -0.4f;
        Vector3 _lastHead;

        public void Init(KioskConfig cfg, CameraFeed feed, VisionClient vis, SkeletonOverlay sk, CartagenaFrame frame)
        {
            Cfg = cfg; Feed = feed; Vis = vis; Sk = sk; Frame = frame;
            Mat = new Material(Shader.Find("MM/Sprite"));
            Build();
            gameObject.SetActive(false);
        }

        protected abstract void Build();
        protected abstract void Tick(float dt);
        protected virtual void OnShow() { }

        public void Show()
        {
            Visible = true; Leaving = false; Leave = 0; T = 0; Present = 0; Activity = 0; _engaged = false;
            gameObject.SetActive(true);
            OnShow();
        }

        /// <summary>Se dispersa (animación propia de la escena) y se oculta al terminar.</summary>
        public void Disperse() { if (Visible) Leaving = true; }

        public void HideNow() { Visible = false; gameObject.SetActive(false); }

        void Update()
        {
            float dt = Time.deltaTime;
            T += dt;
            bool here = _engaged || (Vis.Connected && Vis.Latest != null && Vis.Latest.presence);
            Present = Mathf.MoveTowards(Present, here ? 1 : 0, dt * (here ? 1.2f : 0.5f));
            // actividad: cuánto se mueve la persona (cabeza), sube con el movimiento y baja despacio
            if (Head(out var hp))
            {
                Activity = Mathf.Clamp01(Activity + Vector3.Distance(hp, _lastHead) * 0.12f - dt * 0.02f);
                _lastHead = hp;
            }
            else Activity = Mathf.Max(0, Activity - dt * 0.03f);
            if (Leaving)
            {
                Leave = Mathf.MoveTowards(Leave, 1, dt / 0.9f);
                if (Leave >= 1) { HideNow(); return; }
            }
            Tick(dt);
        }

        protected SpriteRenderer Sprite(string name, int order, Transform parent = null)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent != null ? parent : transform, false);
            var r = go.AddComponent<SpriteRenderer>();
            r.sprite = Resources.Load<Sprite>("Paper/" + name);
            r.sharedMaterial = Mat;
            r.sortingOrder = 500 + order;
            return r;
        }

        /// <summary>Escala uniforme para que el sprite mida 'h' unidades de alto.</summary>
        static UnityEngine.Sprite _solid;
        /// <summary>Cuadrado blanco sólido de 1×1 unidad (sin margen ni esquinas redondeadas).</summary>
        protected static UnityEngine.Sprite Solid
        {
            get
            {
                if (_solid != null) return _solid;
                var t = new Texture2D(4, 4, TextureFormat.RGBA32, false);
                var px = new Color32[16];
                for (int i = 0; i < 16; i++) px[i] = new Color32(255, 255, 255, 255);
                t.SetPixels32(px); t.Apply();
                return _solid = UnityEngine.Sprite.Create(t, new Rect(0, 0, 4, 4), new Vector2(0.5f, 0.5f), 4f);
            }
        }

        protected static float ScaleFor(SpriteRenderer r, float h) => r.sprite != null ? h / r.sprite.bounds.size.y : 1f;

        protected bool Head(out Vector3 p)
        {
            p = Vector3.zero;
            var r = Vis.Latest;
            if (!Vis.Connected || r == null || !r.HasPose || r.Vis(0) < 0.4f) return false;
            p = Sk.ToWorld(r.P(0));
            return true;
        }

        protected static float EaseOutBack(float x) { const float c1 = 1.5f, c3 = c1 + 1; return 1 + c3 * Mathf.Pow(x - 1, 3) + c1 * Mathf.Pow(x - 1, 2); }
        protected static float Smooth(float x) { x = Mathf.Clamp01(x); return x * x * (3 - 2 * x); }
    }

    // =====================================================================================================
    /// <summary>C1 · Arrecife (1:1 con la galería): 5 capas de papel (durazno → rosa → aguas) cerradas a 0.34 cuando
    /// no hay nadie y que se abren con rebote al acercarse alguien; vaivén de ±1.6°; peces low-poly que nadan encima
    /// (más rápido con alguien delante), algas que se mecen ±7° abajo y burbujas que suben. Al tocar, se dispersa.</summary>
    public class ReefScene : AttractScene
    {
        public override string Name => "arrecife";
        static readonly string[] RingHex = { "#7FC3D3", "#9FD6DE", "#BFE6EA", "#F7C6C0", "#FFE3B8" };   // reef_0 (frente) … reef_4
        class Layer { public Transform T; public SpriteRenderer R; public int I; public float Open; }
        class Fish { public Transform T; public SpriteRenderer R; public float Y, Speed, Phase, X; }
        readonly List<Layer> _layers = new List<Layer>();
        readonly List<Fish> _fish = new List<Fish>();
        readonly List<(Transform t, float x, float h, float phase)> _weeds = new List<(Transform, float, float, float)>();
        readonly List<(SpriteRenderer r, float x, float size, float dur, float phase)> _bubbles = new List<(SpriteRenderer, float, float, float, float)>();

        static Color Hex(string h) { ColorUtility.TryParseHtmlString(h, out var c); return c; }

        protected override void Build()
        {
            var dot = Solid;
            for (int i = 4; i >= 0; i--)   // de la interna (abajo) a la del frente (arriba)
            {
                var r = Sprite($"scene_reef_{i}", (4 - i) * 10);
                r.transform.localPosition = new Vector3(0, 0, Z - (4 - i) * 0.01f);
                // bordes del mismo color: al encogerse la capa (portal cerrado) siguen tapando la pantalla
                var b = r.sprite.bounds.size;
                var edges = new[] { new Vector4(-1, 0, 1, 3), new Vector4(1, 0, 1, 3), new Vector4(0, 1, 3, 1), new Vector4(0, -1, 3, 1) };
                foreach (var e in edges)
                {
                    var go = new GameObject("borde");
                    go.transform.SetParent(r.transform, false);
                    var br = go.AddComponent<SpriteRenderer>();
                    br.sprite = dot; br.sharedMaterial = Mat; br.color = Hex(RingHex[i]); br.sortingOrder = r.sortingOrder;
                    go.transform.localPosition = new Vector3(e.x * b.x * 0.99f, e.y * b.y * 0.99f, 0);
                    go.transform.localScale = new Vector3(b.x * e.z / dot.bounds.size.x, b.y * e.w / dot.bounds.size.y, 1);
                }
                _layers.Add(new Layer { T = r.transform, R = r, I = i == 0 ? 4 : 4 - i });
            }
            for (int k = 0; k < _layers.Count; k++) _layers[k].I = k;   // I: 0 = interna … 4 = frente (como la galería)
            var rnd = new System.Random(7);
            for (int i = 0; i < 7; i++)
            {
                var r = Sprite($"scene_fish_{i % 4}", 70);
                _fish.Add(new Fish { T = r.transform, R = r, Y = (float)(rnd.NextDouble() * 0.9 - 0.3), Speed = 0.8f + (float)rnd.NextDouble() * 0.6f,
                                     Phase = (float)rnd.NextDouble() * 6.28f, X = (float)(rnd.NextDouble() - 0.5) * 12f });
            }
            // algas abajo: las 4 de la galería y algunas más (más vegetación)
            var weeds = new[] { new Vector4(4, 130, 0, 0), new Vector4(26, 96, 1, 0), new Vector4(232, 120, 0, 1), new Vector4(212, 84, 2, 0),
                                new Vector4(60, 70, 2, 1), new Vector4(180, 100, 1, 0), new Vector4(110, 60, 0, 0), new Vector4(250, 90, 1, 1) };
            foreach (var wv in weeds)
            {
                var r = Sprite($"scene_weed_{(int)wv.z}", 60);
                r.flipX = wv.w > 0.5f;
                _weeds.Add((r.transform, wv.x, wv.y, (float)rnd.NextDouble() * 3.4f));
            }
            for (int i = 0; i < 9; i++)
            {
                var r = Sprite("scene_bubble", 65);
                _bubbles.Add((r, rnd.Next(10, 250), rnd.Next(6, 15), 5f + (float)rnd.NextDouble() * 3f, -i * 0.9f));
            }
        }

        protected override void OnShow() { foreach (var l in _layers) l.Open = 0; }

        // cubic-bezier(.3,1.2,.45,1) aproximado: sube con un poco de rebote
        static float Overshoot(float x) { x = Mathf.Clamp01(x); return 1 - Mathf.Pow(1 - x, 3) + Mathf.Sin(x * Mathf.PI) * 0.12f; }

        protected override void Tick(float dt)
        {
            float g = W / 270f;                                    // px de maqueta → unidades de mundo
            var center = new Vector3(0, (240f - 250f) * g, 0);     // origen de la galería: (135, 250) en 270×480
            bool open = Present > 0.5f && !Leaving;
            foreach (var l in _layers)
            {
                // abrir: primero el frente (retraso (4−i)·90 ms); cerrar: primero la interna (i·70 ms)
                float delay = open ? (4 - l.I) * 0.09f : l.I * 0.07f;
                if (T > delay) l.Open = Mathf.MoveTowards(l.Open, open ? 1 : 0, dt / 1.2f);
                float k = open ? Overshoot(l.Open) : Smooth(l.Open);
                float s = Mathf.Lerp(0.34f, 1f, k);
                float lv = Smooth(Leave * 1.4f - (4 - l.I) * 0.08f);
                s *= 1 + lv * 1.3f;
                float sx = W / l.R.sprite.bounds.size.x, sy = H / l.R.sprite.bounds.size.y;
                l.T.localScale = new Vector3(sx * s, sy * s, 1);
                var pos = center - center * s;                     // escalar alrededor del centro del hueco
                l.T.localPosition = new Vector3(pos.x, pos.y, l.T.localPosition.z);
                l.T.localEulerAngles = new Vector3(0, 0, Mathf.Sin((T + l.I * 1.3f) / 7f * Mathf.PI * 2f) * 1.6f);
                float a = 1 - lv;
                l.R.color = new Color(1, 1, 1, a);
                foreach (Transform c in l.T) { var br = c.GetComponent<SpriteRenderer>(); var col = br.color; col.a = a; br.color = col; }
            }
            // peces: cruzan en ~13 s (380 px de maqueta); con alguien delante nadan más rápido
            float speed = 380f * g / 13f * (1 + Present * 1.2f);
            foreach (var f in _fish)
            {
                f.X += f.Speed * speed * dt;
                if (f.X > W * 0.75f) { f.X = -W * 0.75f; f.Y = Random.Range(-0.3f, 0.6f); }
                float y = f.Y * H * 0.45f + Mathf.Sin(T * 1.2f + f.Phase) * 8f * g;
                var p = new Vector3(f.X, y, Z - 0.07f);
                if (Leaving) p += new Vector3(Mathf.Sign(p.x) * 10f, Mathf.Sign(p.y) * 4f, 0) * Leave;
                f.T.localPosition = p;
                float sc = ScaleFor(f.R, 24f * 1.5f * g);
                f.T.localScale = new Vector3(sc, sc, 1);
                f.R.color = new Color(1, 1, 1, Smooth(T) * (1 - Leave));
            }
            foreach (var (t, gx, gh, phase) in _weeds)
            {
                var r = t.GetComponent<SpriteRenderer>();
                float h = gh * g;
                float sc = ScaleFor(r, h) * (1 - Smooth(Leave * 1.5f));
                float ang = Mathf.Sin((T + phase) / 3.4f * Mathf.PI) * 7f;
                float a = ang * Mathf.Deg2Rad;
                var basePos = new Vector3((gx - 135f) * g, -H / 2 - 6f * g, Z - 0.06f);
                t.localPosition = basePos + new Vector3(-Mathf.Sin(a) * h * 0.5f, Mathf.Cos(a) * h * 0.5f, 0);
                t.localEulerAngles = new Vector3(0, 0, ang);
                t.localScale = new Vector3(sc, sc, 1);
            }
            foreach (var (r, bx, size, dur, phase) in _bubbles)
            {
                float k = ((T - phase) % dur) / dur;
                if (k < 0) k += 1;
                r.transform.localPosition = new Vector3((bx - 135f + 12f * k) * g, -H / 2 + 20f * g + k * 470f * g, Z - 0.065f);
                float sc = ScaleFor(r, size * g);
                r.transform.localScale = new Vector3(sc, sc, 1);
                r.color = new Color(1, 1, 1, (k < 0.1f ? k / 0.1f : 1 - (k - 0.1f) / 0.9f) * (1 - Leave));
            }
        }
    }

    // =====================================================================================================
    /// <summary>C2 · Teatrino: telón con dos hileras de banderines. Al acercarse alguien se abre el telón, suben
    /// figuritas de papel que se reúnen abajo como marionetas y sale confeti. Al tocar, se cierra el escenario.</summary>
    public class TheaterScene : AttractScene
    {
        public override string Name => "teatrino";
        SpriteRenderer _left, _right, _valance, _bunA, _bunB;
        readonly List<(SpriteRenderer r, float x, float delay)> _people = new List<(SpriteRenderer, float, float)>();
        float _openT;
        bool _burst;

        protected override void Build()
        {
            _left = Sprite("scene_curtain", 60);
            _right = Sprite("scene_curtain", 60);
            _right.flipX = true;
            _valance = Sprite("scene_valance", 80);
            _bunA = Sprite("scene_bunting_a", 70);
            _bunB = Sprite("scene_bunting_b", 69);
            float[] xs = { -3.6f, -1.9f, 2.0f, 3.7f, -0.2f };
            for (int i = 0; i < 5; i++) _people.Add((Sprite($"scene_person_{i}", 40 + i), xs[i], i * 0.15f));
        }

        protected override void OnShow() { _openT = 0; _burst = false; }

        protected override void Tick(float dt)
        {
            _openT = Mathf.MoveTowards(_openT, Present > 0.5f && !Leaving ? 1 : 0, dt * (Present > 0.5f ? 0.7f : 0.5f));
            float o = Smooth(_openT);
            if (o > 0.6f && !_burst) { _burst = true; Frame.Burst(new Vector3(0, 3f, -1.8f), 60); }
            if (o < 0.1f) _burst = false;

            // telones: cubren cada mitad; al abrir se recogen a los lados con un vaivén
            float ch = H * 1.02f, cs = ScaleFor(_left, ch);
            float halfW = _left.sprite.bounds.size.x * cs;
            float closedX = W * 0.25f, openX = W * 0.5f + halfW * 0.3f;
            float sway = Mathf.Sin(T * 1.3f) * 0.05f * (1 - o);
            float intro = Smooth(T * 1.2f);
            float x = Mathf.Lerp(closedX + halfW * 0.5f - W * 0.25f, openX, o);
            _left.transform.localScale = new Vector3(cs * (W * 0.52f / halfW) * Mathf.Lerp(1f, 0.7f, o), cs, 1);
            _right.transform.localScale = _left.transform.localScale;
            float lx = -Mathf.Lerp(W * 0.25f, W * 0.5f, o) - (1 - intro) * W * 0.5f;
            _left.transform.localPosition = new Vector3(lx + sway, 0, Z - 0.02f);
            _right.transform.localPosition = new Vector3(-lx - sway, 0, Z - 0.02f);
            _left.transform.localEulerAngles = new Vector3(0, 0, Mathf.Sin(T * 2f) * 0.6f * o);
            _right.transform.localEulerAngles = new Vector3(0, 0, -Mathf.Sin(T * 2f) * 0.6f * o);

            // cenefa y dos hileras de banderines arriba (suben al dispersarse)
            float lift = Smooth(Leave) * 4f;
            float vs = W / _valance.sprite.bounds.size.x;
            _valance.transform.localScale = new Vector3(vs, vs, 1);
            _valance.transform.localPosition = new Vector3(0, H / 2 - 2.4f - _valance.sprite.bounds.size.y * vs * 0.3f + lift + (1 - intro) * 3f, Z - 0.04f);
            float bs = W / _bunA.sprite.bounds.size.x * 1.02f;
            _bunA.transform.localScale = new Vector3(bs, bs, 1);
            _bunB.transform.localScale = new Vector3(bs, bs, 1);
            _bunA.transform.localPosition = new Vector3(Mathf.Sin(T) * 0.06f, H / 2 - 4.0f + lift, Z - 0.035f);
            _bunB.transform.localPosition = new Vector3(Mathf.Sin(T + 1) * 0.06f, H / 2 - 5.2f + lift, Z - 0.034f);

            // figuritas: suben desde abajo al abrir y se mecen como marionetas
            foreach (var (r, px, delay) in _people)
            {
                float k = Smooth((o - 0.3f) * 1.6f - delay) * (1 - Smooth(Leave * 1.3f));
                float s = ScaleFor(r, 3.0f);
                r.transform.localScale = new Vector3(s, s, 1);
                float y = -H / 2 + 1.7f - (1 - k) * 3.8f + Mathf.Abs(Mathf.Sin(T * 3f + px)) * 0.18f * k;
                r.transform.localPosition = new Vector3(px + Mathf.Sin(T * 0.9f + px) * 0.2f, y, Z - 0.01f);
                r.transform.localEulerAngles = new Vector3(0, 0, Mathf.Sin(T * 2.4f + px) * 6f);
            }
        }
    }

    // =====================================================================================================
    /// <summary>C3 · Jardín (como la galería): suelo de papel en dos bandas, flores con tallo que brotan del suelo como
    /// pop-up (escalonadas) y se mecen; con el movimiento de la persona brotan más. Las mariposas salen de entre las
    /// flores, vuelan hacia arriba y luego algunas giran en halo sobre la cabeza y otras revolotean a los lados.</summary>
    public class GardenScene : AttractScene
    {
        public override string Name => "jardín";
        class Flower { public SpriteRenderer R; public float X, H, Grow, Need, Delay, Phase; }
        class Bfly { public SpriteRenderer R; public Vector3 Start, Out, Pos; public float Dl, Dur, Phase; public bool Halo; }
        readonly List<Flower> _flowers = new List<Flower>();
        readonly List<Bfly> _bf = new List<Bfly>();
        SpriteRenderer _groundBack, _groundFront;
        float _openT = -1;

        protected override void Build()
        {
            _groundBack = Sprite("scene_ground_back", 10);
            _groundFront = Sprite("scene_ground_front", 40);
            // [x izquierda, ancho, alto] en px de maqueta (270×480). Las 6 primeras como la galería; el resto brota con la actividad.
            var spots = new[] { (8f, 54f, 110f), (56f, 40f, 74f), (96f, 46f, 128f), (150f, 40f, 86f), (190f, 52f, 118f), (232f, 36f, 70f),
                                (30f, 44f, 96f), (124f, 40f, 80f), (210f, 46f, 100f), (-4f, 40f, 70f), (76f, 36f, 64f), (170f, 38f, 90f),
                                (250f, 40f, 104f), (110f, 44f, 112f) };
            for (int i = 0; i < spots.Length; i++)
            {
                var (x, w, h) = spots[i];
                var r = Sprite($"scene_flower_{i % 8}", 20 + (i % 3));
                _flowers.Add(new Flower { R = r, X = x + w / 2, H = h, Need = i < 9 ? 0 : (i - 8) / 6f, Delay = (i % 6) * 0.11f, Phase = i * 0.6f });
            }
            for (int i = 0; i < 7; i++)
            {
                var r = Sprite($"scene_bfly_{i}", 60);
                var rnd = new System.Random(40 + i);
                _bf.Add(new Bfly
                {
                    R = r, Start = new Vector3(30 + i * 32, 360 + (i % 2) * 20, 0),
                    Out = new Vector3(rnd.Next(-60, 60), rnd.Next(-330, -220), 0),
                    Dl = i * 0.16f, Dur = 4f + (float)rnd.NextDouble() * 1.5f, Phase = i * 1.3f, Halo = i % 2 == 0,
                });
            }
        }

        protected override void OnShow() { _openT = -1; foreach (var f in _flowers) f.Grow = 0; }

        // px de maqueta (origen arriba-izquierda, 270×480) → mundo
        Vector3 G(float x, float y) { float g = W / 270f; return new Vector3((x - 135f) * g, (240f - y) * g, 0); }

        protected override void Tick(float dt)
        {
            float g = W / 270f;
            bool open = Present > 0.5f && !Leaving;
            if (open && _openT < 0) _openT = 0;
            if (_openT >= 0) _openT += dt;
            float lv = Smooth(Leave * 1.3f);

            // suelo: banda de atrás (alto 120) y de adelante (60), bajan al dispersarse
            foreach (var (r, hgt) in new[] { (_groundBack, 120f), (_groundFront, 60f) })
            {
                float s = 310f * g / r.sprite.bounds.size.x;
                r.transform.localScale = new Vector3(s, s, 1);
                float hh = r.sprite.bounds.size.y * s;
                float intro = Smooth(T * 1.5f);
                r.transform.localPosition = new Vector3(0, -H / 2 + hh / 2 - 12f * g - (1 - intro) * hh - lv * hh, Z - (hgt < 100 ? 0.03f : 0.01f));
            }

            // flores: brotan del suelo (escala vertical con rebote, como el rotateX de la galería) y se mecen desde la base
            float bloom = Mathf.Clamp01(Activity * 1.2f + Present * 0.15f);
            foreach (var f in _flowers)
            {
                bool want = open && bloom >= f.Need && _openT > f.Delay;
                f.Grow = Mathf.MoveTowards(f.Grow, want && !Leaving ? 1 : 0, dt / (want ? 0.7f : 0.35f));
                float k = f.Grow < 1 ? EaseOutBack(f.Grow) : 1;
                float h = f.H * g;
                float s = ScaleFor(f.R, h);
                f.R.transform.localScale = new Vector3(s, s * Mathf.Max(0.001f, k), 1);
                float ang = Mathf.Sin((T + f.Phase) / 3f * Mathf.PI) * 3f * k;
                float a = ang * Mathf.Deg2Rad;
                var b = G(f.X, 480f - 20f);
                b.y -= lv * h;
                f.R.transform.localPosition = new Vector3(b.x - Mathf.Sin(a) * h * k * 0.5f, b.y + Mathf.Cos(a) * h * k * 0.5f, Z - 0.02f);
                f.R.transform.localEulerAngles = new Vector3(0, 0, ang);
            }

            // mariposas: esperan entre las flores, salen volando hacia arriba y luego revolotean (halo sobre la cabeza o a los lados)
            bool head = Head(out var hp);
            foreach (var b in _bf)
            {
                float t = _openT - 1.3f - b.Dl;
                Vector3 target;
                float alpha;
                if (t < 0) { target = G(b.Start.x + 20, b.Start.y); alpha = 0; }
                else if (t < b.Dur)
                {
                    float k = 1 - Mathf.Pow(1 - t / b.Dur, 3);
                    target = G(b.Start.x + 20 + b.Out.x * k, b.Start.y + b.Out.y * k) + new Vector3(Mathf.Sin(t * 2.5f + b.Phase) * 0.4f, 0, 0);
                    alpha = Mathf.Clamp01(t * 3f);
                }
                else
                {
                    float u = T * 0.8f + b.Phase;
                    if (b.Halo && head)
                        target = hp + new Vector3(Mathf.Cos(u) * 1.7f, 1.5f + Mathf.Sin(u) * 0.45f, 0);         // halo sobre la cabeza
                    else
                    {
                        float side = b.Start.x < 135 ? -1 : 1;                                                  // a los lados, nunca en la cara
                        target = new Vector3(side * (W * 0.33f + Mathf.Sin(u) * 0.8f), Mathf.Sin(u * 0.7f) * 2.5f + 1f, 0);
                    }
                    alpha = 1;
                }
                if (Leaving) target += new Vector3(Mathf.Sign(target.x == 0 ? 1 : target.x) * Leave * 7f, Leave * 9f, 0);
                b.Pos = t < 0 ? target : Vector3.Lerp(b.Pos, target, dt * (t < b.Dur ? 8f : 2.5f));
                float flap = 0.35f + Mathf.Abs(Mathf.Sin(T * 13f + b.Phase)) * 0.65f;   // aleteo de .24 s
                float s = ScaleFor(b.R, 23f * g * 1.25f);
                b.R.transform.localScale = new Vector3(s * flap, s, 1);
                b.R.transform.localPosition = new Vector3(b.Pos.x, b.Pos.y, Z - 0.08f);
                b.R.transform.localEulerAngles = new Vector3(0, 0, Mathf.Sin(T * 2f + b.Phase) * 12f);
                b.R.color = new Color(1, 1, 1, alpha * (1 - Leave));
            }
        }
    }

    // =====================================================================================================
    /// <summary>C4 · Balcones: fachadas coloniales que se despliegan como pop-up a los lados, banderines entre ellas
    /// y un perrito criollo que pasea abajo y menea la cola (más rápido si hay alguien).</summary>
    public class BalconyScene : AttractScene
    {
        public override string Name => "balcones";
        readonly List<(SpriteRenderer r, float x, float h, float delay, bool left)> _houses = new List<(SpriteRenderer, float, float, float, bool)>();
        SpriteRenderer _bun, _dog, _tail;
        float _dogX = 4f, _dogDir = -1, _pause;

        protected override void Build()
        {
            _houses.Add((Sprite("scene_house_1", 20), -4.6f, 8.6f, 0.0f, true));
            _houses.Add((Sprite("scene_house_0", 30), -3.2f, 7.2f, 0.15f, true));
            _houses.Add((Sprite("scene_house_2", 20), 4.6f, 8.4f, 0.05f, false));
            _houses.Add((Sprite("scene_house_3", 30), 3.3f, 7.0f, 0.2f, false));
            _bun = Sprite("scene_bunting_b", 40);
            _dog = Sprite("scene_dog", 60);
            _tail = Sprite("scene_dog_tail", 59, _dog.transform);
        }

        protected override void Tick(float dt)
        {
            float present = Smooth(Present);
            foreach (var (r, x, h, delay, left) in _houses)
            {
                // pop-up: se levanta desde la base con rebote; al dispersarse se pliega
                float k = Mathf.Clamp01(T * 1.1f - delay);
                float up = (k < 1 ? EaseOutBack(k) : 1) * (1 - Smooth(Leave * 1.3f - delay));
                float s = ScaleFor(r, h);
                r.transform.localScale = new Vector3(s, s * Mathf.Max(0.001f, up), 1);
                // con alguien delante se abren un poco hacia los lados para dejar ver a la persona
                float dx = (left ? -1 : 1) * present * 0.6f;
                r.transform.localPosition = new Vector3(x + dx, -H / 2 + h * up * 0.5f, Z - 0.01f);
            }
            float bs = W / _bun.sprite.bounds.size.x;
            _bun.transform.localScale = new Vector3(bs, bs, 1);
            _bun.transform.localPosition = new Vector3(Mathf.Sin(T * 0.8f) * 0.06f, H / 2 - 3.9f + Smooth(Leave) * 4f, Z - 0.02f);

            // perrito: camina, se detiene a ratos; menea la cola
            _pause -= dt;
            if (_pause <= 0 && !Leaving)
            {
                _dogX += _dogDir * 1.1f * dt;
                if (Mathf.Abs(_dogX) > 3.6f) { _dogDir = -Mathf.Sign(_dogX); _pause = 1.5f; }
                if (Random.value < dt * 0.15f) _pause = 2f;
            }
            if (Leaving) _dogX += _dogDir * 6f * dt;
            float ds = ScaleFor(_dog, 1.5f);
            bool walking = _pause <= 0 || Leaving;
            _dog.flipX = _dogDir > 0;
            _dog.transform.localScale = new Vector3(ds, ds, 1);
            _dog.transform.localPosition = new Vector3(_dogX, -H / 2 + 0.9f + (walking ? Mathf.Abs(Mathf.Sin(T * 9f)) * 0.06f : 0), Z - 0.05f);
            _tail.flipX = _dog.flipX;
            var tb = _dog.sprite.bounds.size;
            _tail.transform.localPosition = new Vector3((_dogDir > 0 ? -1 : 1) * tb.x * 0.42f, tb.y * 0.18f, -0.001f);
            _tail.transform.localEulerAngles = new Vector3(0, 0, Mathf.Sin(T * (8f + present * 10f)) * 22f * (_dogDir > 0 ? -1 : 1));
        }
    }
}
