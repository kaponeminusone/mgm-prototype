using System;
using System.Collections.Generic;
using UnityEngine;

namespace MM
{
    /// <summary>Utilidades comunes de las piezas de papel en el mundo (cámara ortográfica de 1080×1920).</summary>
    public abstract class PaperWidget : MonoBehaviour
    {
        protected CameraFeed Feed;
        protected Material Mat;
        protected float W => Feed.QuadW;
        protected float H => Feed.QuadH;
        /// <summary>px de la maqueta de la galería (270 de ancho) → unidades de mundo.</summary>
        protected float G => W / 270f;
        protected Vector3 Gal(float x, float y) => new Vector3((x - 135f) * G, (240f - y) * G, 0);

        public void Init(CameraFeed feed)
        {
            Feed = feed;
            Mat = new Material(Shader.Find("MM/Sprite"));
            Build();
            gameObject.SetActive(false);
        }

        protected abstract void Build();

        /// <summary>Sprite desde una textura de Resources/Paper con pivote propio.</summary>
        protected SpriteRenderer Piece(string tex, Vector2 pivot, int order, Transform parent = null, Rect? sub = null)
        {
            var t = Resources.Load<Texture2D>("Paper/" + tex);
            var go = new GameObject(tex);
            go.transform.SetParent(parent != null ? parent : transform, false);
            var r = go.AddComponent<SpriteRenderer>();
            var rect = sub ?? new Rect(0, 0, t.width, t.height);
            r.sprite = UnityEngine.Sprite.Create(t, rect, pivot, 100f);
            r.sharedMaterial = Mat;
            r.sortingOrder = order;
            return r;
        }

        protected static float ScaleForW(SpriteRenderer r, float w) => w / r.sprite.bounds.size.x;
        protected static float Smooth(float x) { x = Mathf.Clamp01(x); return x * x * (3 - 2 * x); }

        public static bool PressWorld(out Vector3 w)
        {
            w = Vector3.zero;
#if ENABLE_LEGACY_INPUT_MANAGER
            Vector3? sp = null;
            if (Input.GetMouseButtonDown(0)) sp = Input.mousePosition;
            for (int i = 0; i < Input.touchCount; i++) if (Input.GetTouch(i).phase == TouchPhase.Began) { sp = Input.GetTouch(i).position; break; }
            if (sp == null || Camera.main == null) return false;
            w = Camera.main.ScreenToWorldPoint(sp.Value);
            return true;
#else
            return false;
#endif
        }
    }

    // =====================================================================================================
    /// <summary>H1 · Banderines de idioma colgados de un cordel (como la galería). Se mecen; al tocar uno, se agranda
    /// con un vaivén y el otro se cae. Avisa el idioma elegido.</summary>
    public class LanguagePennants : PaperWidget
    {
        public event Action<string> OnPick;
        SpriteRenderer _cord;
        readonly Transform[] _pivot = new Transform[2];
        readonly SpriteRenderer[] _pen = new SpriteRenderer[2];
        float _t, _pickT = -1;
        int _picked = -1;
        Vector3 _fallV;

        protected override void Build()
        {
            _cord = Piece("ui_cord", new Vector2(0.5f, 0.5f), 1200);
            string[] tex = { "ui_pen_es", "ui_pen_en" };
            for (int i = 0; i < 2; i++)
            {
                _pivot[i] = new GameObject("pivote").transform;
                _pivot[i].SetParent(transform, false);
                // pivote arriba al centro (transform-origin: 50% 2px)
                _pen[i] = Piece(tex[i], new Vector2(0.5f, 1f - 56f / 528f), 1201, _pivot[i]);
            }
        }

        public void Show() { _t = 0; _pickT = -1; _picked = -1; gameObject.SetActive(true); }
        /// <summary>Elegir por código (operador / pruebas): 0 = ES, 1 = EN.</summary>
        public void Pick(int i) { if (_picked < 0 && gameObject.activeSelf) { _picked = i; _pickT = 0; _fallV = new Vector3(0, 2f, 0); } }
        public void Hide() => gameObject.SetActive(false);

        void Update()
        {
            float dt = Time.deltaTime;
            _t += dt;
            float cs = ScaleForW(_cord, W);
            _cord.transform.localScale = new Vector3(cs, cs, 1);
            _cord.transform.localPosition = Gal(135, 45) + new Vector3(0, 0, -2.5f);
            float[] left = { 36f, 160f };
            for (int i = 0; i < 2; i++)
            {
                float s = ScaleForW(_pen[i], 74f * G * 392f / 296f);   // la textura trae margen para la sombra
                _pen[i].transform.localScale = new Vector3(s, s, 1);
                var basePos = Gal(left[i] + 37f, 62f) + new Vector3(0, 0, -2.6f);
                float sway = Mathf.Sin((_t + i * 1.4f) / 2.8f * Mathf.PI) * 4f;
                float intro = Smooth(_t * 1.6f - i * 0.15f);
                if (_picked < 0)
                {
                    _pivot[i].localPosition = basePos + new Vector3(0, (1 - intro) * 6f, 0);
                    _pivot[i].localEulerAngles = new Vector3(0, 0, sway);
                    _pivot[i].localScale = Vector3.one;
                    _pen[i].color = Color.white;
                }
                else if (i == _picked)
                {
                    // @keyframes big: 0 → −18° ×1.08 → 12° ×1.12 → −5° → 0 ×1.12 y baja 6 px
                    float k = Mathf.Clamp01(_pickT / 1.2f);
                    float rot = k < .2f ? Mathf.Lerp(0, -18, k / .2f) : k < .45f ? Mathf.Lerp(-18, 12, (k - .2f) / .25f) : k < .7f ? Mathf.Lerp(12, -5, (k - .45f) / .25f) : Mathf.Lerp(-5, 0, (k - .7f) / .3f);
                    float sc = k < .2f ? Mathf.Lerp(1, 1.08f, k / .2f) : Mathf.Lerp(1.08f, 1.12f, Mathf.Clamp01((k - .2f) / .25f));
                    _pivot[i].localEulerAngles = new Vector3(0, 0, rot);
                    _pivot[i].localScale = Vector3.one * sc;
                    _pivot[i].localPosition = basePos - new Vector3(0, 6f * G * Mathf.Clamp01((k - .7f) / .3f), 0);
                }
                else
                {
                    // el otro se suelta del cordel y cae girando
                    _fallV += Vector3.down * 22f * dt;
                    _pivot[i].localPosition += _fallV * dt;
                    _pivot[i].localEulerAngles += new Vector3(0, 0, (i == 0 ? -1 : 1) * 160f * dt);
                    _pen[i].color = new Color(1, 1, 1, Mathf.Clamp01(1 - _pickT / 0.9f));
                }
            }
            if (_picked >= 0)
            {
                _pickT += dt;
                if (_pickT > 1.25f && _pickT - dt <= 1.25f) OnPick?.Invoke(_picked == 0 ? "es" : "en");
                return;
            }
            if (_t > 0.6f && PressWorld(out var w))
            {
                for (int i = 0; i < 2; i++)
                {
                    var b = _pen[i].bounds;
                    if (w.x > b.min.x && w.x < b.max.x && w.y > b.min.y && w.y < b.max.y) { _picked = i; _pickT = 0; _fallV = new Vector3(0, 2f, 0); break; }
                }
            }
        }
    }

    // =====================================================================================================
    /// <summary>F2 · Obturador de pétalos (como la galería): 8 pétalos de colores esperan afuera girados 22°; al capturar
    /// convergen al centro en 0.3 s (iris que se cierra), destello, y vuelven a abrirse con rebote en 0.9 s. Luego
    /// aparece la miniatura de la foto abajo a la derecha. Se dispara después de pedir la captura: no sale en la foto.</summary>
    public class PetalShutter : PaperWidget
    {
        static readonly string[] Cols = { "#F5A99F", "#FCE7A2", "#A8DADC", "#CDB8E8", "#FBD3DC", "#B9E3C6", "#FFC9A9", "#BFE6EA" };
        readonly SpriteRenderer[] _p = new SpriteRenderer[8];
        SpriteRenderer _flash, _thumb, _thumbBorder;
        Texture2D _thumbTex;
        float _t = -1;

        protected override void Build()
        {
            for (int i = 0; i < 8; i++)
            {
                _p[i] = Piece("ui_petal", new Vector2(0, 0.5f), 1500 + i);
                ColorUtility.TryParseHtmlString(Cols[i], out var c);
                _p[i].color = c;
            }
            var t = new Texture2D(4, 4); var px = new Color[16]; for (int i = 0; i < 16; i++) px[i] = Color.white; t.SetPixels(px); t.Apply();
            var white = UnityEngine.Sprite.Create(t, new Rect(0, 0, 4, 4), new Vector2(.5f, .5f), 4f);
            _flash = Solid("destello", white, 1510);
            _thumbBorder = Solid("marco", white, 1511);
            _thumb = Solid("miniatura", white, 1512);
        }

        SpriteRenderer Solid(string name, UnityEngine.Sprite s, int order)
        {
            var go = new GameObject(name); go.transform.SetParent(transform, false);
            var r = go.AddComponent<SpriteRenderer>();
            r.sprite = s; r.sharedMaterial = Mat; r.sortingOrder = order;
            return r;
        }

        public void Snap() { _t = 0; _thumb.enabled = _thumbBorder.enabled = false; gameObject.SetActive(true); }
        public bool Busy => _t >= 0;

        // cubic-bezier(.6,0,.9,.5): arranca lento y acelera (cierre); cubic-bezier(.3,1.25,.45,1): rebote (apertura)
        static float EaseIn(float x) { x = Mathf.Clamp01(x); return x * x * x; }
        static float Back(float x) { const float c1 = 1.3f, c3 = c1 + 1; x = Mathf.Clamp01(x); return 1 + c3 * Mathf.Pow(x - 1, 3) + c1 * Mathf.Pow(x - 1, 2); }

        void Update()
        {
            if (_t < 0) return;
            _t += Time.deltaTime;
            // estado: 1 = abierto (pétalos afuera, girados), 0 = cerrado (cubren todo)
            float open = _t < 0.3f ? 1 - EaseIn(_t / 0.3f) : _t < 0.6f ? 0 : Back((_t - 0.6f) / 0.9f);
            float len = 700f * G;                         // largo del pétalo: R = 700 px de maqueta
            for (int i = 0; i < 8; i++)
            {
                float a = -i * 45f;                       // en la galería el eje y va hacia abajo: en Unity se invierte el ángulo
                var dir = new Vector3(Mathf.Cos(a * Mathf.Deg2Rad), Mathf.Sin(a * Mathf.Deg2Rad), 0);
                float s = len / _p[i].sprite.bounds.size.x;
                _p[i].transform.localScale = new Vector3(s, s, 1);
                // abierto: translate(cos·340, sin·340) rotate(22deg) (horario en CSS = negativo en Unity)
                _p[i].transform.localPosition = dir * 340f * G * open + new Vector3(0, 0, -3f - i * 0.001f);
                _p[i].transform.localEulerAngles = new Vector3(0, 0, a - 22f * open);
            }
            // destello justo cuando se cierra (como .flash a los 1850 ms)
            float f = _t < 0.3f ? 0 : Mathf.Clamp01(1 - (_t - 0.3f) / 0.45f);
            _flash.transform.localScale = new Vector3(W * 1.2f, H * 1.2f, 1);
            _flash.transform.localPosition = new Vector3(0, 0, -3.1f);
            _flash.color = new Color(1, 1, 1, f * 0.85f);
            // miniatura (.shot): 48×70 px con borde blanco de 3 px, abajo a la derecha, aparece con rebote
            if (_t > 1.2f && _thumbTex == null && PhotoBooth.LastPhoto != null && System.IO.File.Exists(PhotoBooth.LastPhoto))
            {
                try
                {
                    _thumbTex = new Texture2D(2, 2);
                    _thumbTex.LoadImage(System.IO.File.ReadAllBytes(PhotoBooth.LastPhoto));
                    _thumb.sprite = UnityEngine.Sprite.Create(_thumbTex, new Rect(0, 0, _thumbTex.width, _thumbTex.height), new Vector2(1, 0), 100f);
                }
                catch { _thumbTex = null; }
            }
            if (_thumbTex != null)
            {
                float k = Back(Mathf.Clamp01((_t - 1.25f) / 0.5f));
                _thumb.enabled = _thumbBorder.enabled = true;
                float tw = 48f * G * k, th = 70f * G * k, b = 3f * G * k;
                var corner = new Vector3(W / 2 - 12f * G, -H / 2 + 12f * G, -3.2f);
                _thumb.transform.localScale = new Vector3(tw / _thumb.sprite.bounds.size.x, th / _thumb.sprite.bounds.size.y, 1);
                _thumb.transform.localPosition = corner - new Vector3(b, -b, 0.01f);
                _thumbBorder.transform.localScale = new Vector3(tw + 2 * b, th + 2 * b, 1);
                _thumbBorder.transform.localPosition = corner + new Vector3(-(tw + 2 * b) / 2, (th + 2 * b) / 2, 0);
            }
            if (_t > 2.6f) { _t = -1; _thumbTex = null; gameObject.SetActive(false); }
        }
    }

    // =====================================================================================================
    /// <summary>E3/H3 · Silueta guía: contorno punteado sutil donde pararse; si la persona está en el sitio y quieta,
    /// la silueta se colorea desde su línea guía hacia adentro hasta completarse.</summary>
    public class GuideSilhouette : PaperWidget
    {
        public float Progress { get; private set; }
        public bool Complete => Progress >= 1f;
        SpriteRenderer _ghost, _fill;
        Material _fillMat;
        float _t;

        protected override void Build()
        {
            _ghost = Piece("ui_ghost", new Vector2(.5f, .5f), 1100);
            _fill = Piece("ui_ghost_sdf", new Vector2(.5f, .5f), 1099);
            _fillMat = new Material(Shader.Find("MM/SilFill"));
            _fill.sharedMaterial = _fillMat;
        }

        public void Show() { Progress = 0; _t = 0; gameObject.SetActive(true); }
        public void Hide() => gameObject.SetActive(false);

        /// <summary>Avanza o retrocede el coloreado según si la persona está en el sitio y quieta.</summary>
        public void Feed01(bool inPlace, float dt)
        {
            Progress = Mathf.Clamp01(Progress + (inPlace ? dt / 1.8f : -dt / 2.5f));
        }

        void Update()
        {
            _t += Time.deltaTime;
            foreach (var r in new[] { _ghost, _fill })
            {
                r.transform.localScale = new Vector3(W / r.sprite.bounds.size.x, H / r.sprite.bounds.size.y, 1);
                r.transform.localPosition = new Vector3(0, 0, -1.9f);
            }
            var green = new Color(0.62f, 0.88f, 0.71f);
            _ghost.color = Color.Lerp(new Color(1, 1, 1, 0.85f), green, Smooth(Progress * 3f)) * new Color(1, 1, 1, 1 - Smooth((Progress - 0.85f) * 6f) * 0.6f);
            _fillMat.SetFloat("_Progress", Progress);
            _fillMat.SetColor("_Color", new Color(0.72f, 0.89f, 0.78f, 0.55f));
        }
    }

    // =====================================================================================================
    /// <summary>E4 · Transición acordeón: la tarjeta de la experiencia elegida se despliega en 4 franjas de papel
    /// (como un acordeón), se queda un momento y se vuelve a plegar hacia la izquierda dejando ver la escena.</summary>
    public class AccordionCard : PaperWidget
    {
        readonly SpriteRenderer[] _s = new SpriteRenderer[4];
        readonly Dictionary<string, Texture2D> _tex = new Dictionary<string, Texture2D>();
        float _t = -1;
        Action _onFold;
        bool _foldCalled;

        protected override void Build()
        {
            for (int i = 0; i < 4; i++)
            {
                var go = new GameObject("franja" + i);
                go.transform.SetParent(transform, false);
                _s[i] = go.AddComponent<SpriteRenderer>();
                _s[i].sharedMaterial = Mat;
                _s[i].sortingOrder = 1400 + i;
            }
        }

        public void Play(string key, string lang, Action onFold)
        {
            string name = $"ui_ccard_{key}_{lang}";
            if (!_tex.TryGetValue(name, out var t)) _tex[name] = t = Resources.Load<Texture2D>("Paper/" + name);
            float qw = t.width / 4f;
            for (int i = 0; i < 4; i++) _s[i].sprite = UnityEngine.Sprite.Create(t, new Rect(qw * i, 0, qw, t.height), new Vector2(0, .5f), 100f);
            _onFold = onFold; _foldCalled = false;
            _t = 0;
            gameObject.SetActive(true);
        }

        void Update()
        {
            if (_t < 0) return;
            _t += Time.deltaTime;
            // plegado (1) → abierto (0) en 0.9 s; abierto 1.3 s; vuelve a plegarse en 0.9 s
            float fold = _t < 0.1f ? 1 : _t < 1.0f ? 1 - Smooth((_t - 0.1f) / 0.9f) : _t < 2.3f ? 0 : Smooth((_t - 2.3f) / 0.9f);
            if (_t >= 2.3f && !_foldCalled) { _foldCalled = true; _onFold?.Invoke(); }
            float[] ang = { 84f, -168f, 168f, -168f };     // como .acc.fold de la galería (anidados)
            float cum = 0, x = -W / 2;
            float sw = W / 4f;
            for (int i = 0; i < 4; i++)
            {
                cum += ang[i] * fold;
                float c = Mathf.Cos(cum * Mathf.Deg2Rad);
                var r = _s[i];
                float sx = sw / r.sprite.bounds.size.x, sy = H / r.sprite.bounds.size.y;
                r.transform.localScale = new Vector3(sx * Mathf.Max(0.02f, Mathf.Abs(c)), sy, 1);
                r.transform.localPosition = new Vector3(x, 0, -2.8f);
                float shade = (i % 2 == 0 ? 0.18f : 0.4f) * fold;
                r.color = new Color(1 - shade * 0.6f, 1 - shade * 0.75f, 1 - shade * 0.7f, _t < 0.1f ? _t / 0.1f : 1);
                x += sw * Mathf.Abs(c);
            }
            if (_t > 3.3f) { _t = -1; gameObject.SetActive(false); }
        }
    }
}
