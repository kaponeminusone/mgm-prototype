using System.Collections.Generic;
using UnityEngine;

namespace MM
{
    /// <summary>
    /// Portal de papel recortado (pantalla de atracción): 5 capas con un hueco orgánico donde la persona se ve.
    /// Entran como escenografía de teatro, "respiran", y se desplazan con paralaje según dónde está la cabeza de la
    /// persona (las de adelante se mueven más). Al empezar la sesión se abren hacia afuera.
    /// Todo el efecto de papel (sombra, bisel, grano) está horneado en los PNG: el costo es el de 6 sprites.
    /// </summary>
    public class PaperPortal : MonoBehaviour
    {
        class Layer { public Transform T; public SpriteRenderer R; public float Depth, Phase; }

        public bool Visible { get; private set; }

        CameraFeed _feed;
        VisionClient _vis;
        KioskConfig _cfg;
        Material _mat;
        readonly List<Layer> _layers = new List<Layer>();
        readonly List<(Transform t, SpriteRenderer r, float phase, float speed, Vector2 home)> _flies = new List<(Transform, SpriteRenderer, float, float, Vector2)>();
        Transform _waves;
        float _t, _open = 1f, _openTarget = 1f, _px;
        const float Z = -0.4f;   // delante de la cámara (z=1), detrás del marco de la fiesta (z=-1)

        public void Init(KioskConfig cfg, CameraFeed feed, VisionClient vis)
        {
            _cfg = cfg; _feed = feed; _vis = vis;
            _mat = new Material(Shader.Find("MM/Sprite"));
            for (int i = 4; i >= 0; i--)   // de atrás hacia adelante
            {
                var r = MakeSprite($"portal_{i}", -i * 10);
                r.transform.localPosition = new Vector3(0, 0, Z - (4 - i) * 0.01f);
                _layers.Add(new Layer { T = r.transform, R = r, Depth = (5 - i) / 5f, Phase = i * 1.3f });
            }
            var w = MakeSprite("waves", 10);
            _waves = w.transform;
            for (int i = 0; i < 4; i++)
            {
                var b = MakeSprite("p_butterfly", 20);
                var home = new Vector2(Random.Range(-3.5f, 3.5f), Random.Range(-6f, 7f));
                _flies.Add((b.transform, b, Random.Range(0, 6.28f), Random.Range(0.6f, 1.1f), home));
            }
            gameObject.SetActive(false);
        }

        SpriteRenderer MakeSprite(string name, int order)
        {
            var go = new GameObject(name);
            go.transform.SetParent(transform, false);
            var r = go.AddComponent<SpriteRenderer>();
            r.sprite = Resources.Load<Sprite>("Paper/" + name);
            r.sharedMaterial = _mat;
            r.sortingOrder = 500 + order;
            return r;
        }

        /// <summary>Muestra el portal cerrándose sobre la persona (entrada teatral).</summary>
        public void Show()
        {
            if (!Visible) { _open = 1f; _t = 0; }
            Visible = true;
            _openTarget = 0f;
            gameObject.SetActive(true);
        }

        /// <summary>Abre el portal hacia afuera y lo oculta al terminar.</summary>
        public void Hide() { _openTarget = 1f; }

        static float EaseOutBack(float x) { const float c1 = 1.4f, c3 = c1 + 1; return 1 + c3 * Mathf.Pow(x - 1, 3) + c1 * Mathf.Pow(x - 1, 2); }

        void Update()
        {
            float dt = Time.deltaTime;
            _t += dt;
            _open = Mathf.MoveTowards(_open, _openTarget, dt * (_openTarget > _open ? 1.6f : 0.9f));
            if (_open >= 1f && _openTarget >= 1f) { Visible = false; gameObject.SetActive(false); return; }

            float W = _feed.QuadW, H = _feed.QuadH;
            // paralaje: la cabeza (nariz) de la persona mueve las capas al lado contrario
            var r = _vis.Latest;
            float target = 0;
            if (_vis.Connected && r != null && r.HasPose)
            {
                float x = r.P(0).x;
                target = (_cfg.mirror ? x - 0.5f : 0.5f - x) * -1f;
            }
            _px = Mathf.Lerp(_px, target, dt * 2.5f);

            for (int i = 0; i < _layers.Count; i++)
            {
                var L = _layers[i];
                // cada capa entra con su retraso (las del fondo primero) y sale al revés
                float delay = (1 - L.Depth) * 0.35f;
                float k = Mathf.Clamp01((1 - _open) * 1.35f - delay);
                float e = _openTarget < 0.5f ? EaseOutBack(k) : k;
                float sx = W / L.R.sprite.bounds.size.x, sy = H / L.R.sprite.bounds.size.y;
                float s = Mathf.Lerp(1.9f + L.Depth * 0.4f, 1.06f, e) * (1 + Mathf.Sin(_t * 0.8f + L.Phase) * 0.008f);
                L.T.localScale = new Vector3(sx * s, sy * s, 1);
                L.T.localPosition = new Vector3(_px * L.Depth * 0.45f, Mathf.Sin(_t * 0.6f + L.Phase) * 0.04f, L.T.localPosition.z);
                L.R.color = new Color(1, 1, 1, Mathf.Clamp01(e * 1.5f));
            }

            // olas abajo: suben al cerrar el portal y se mecen
            float we = Mathf.Clamp01((1 - _open) * 1.4f - 0.3f);
            float ws = W / _waves.GetComponent<SpriteRenderer>().sprite.bounds.size.x * 1.05f;
            _waves.localScale = new Vector3(ws, ws, 1);
            float wh = _waves.GetComponent<SpriteRenderer>().sprite.bounds.size.y * ws;
            _waves.localPosition = new Vector3(Mathf.Sin(_t * 0.7f) * 0.15f, -H / 2 + wh / 2 - (1 - we) * wh, Z - 0.06f);

            // mariposas de papel: vuelo en ocho, aleteo por escala
            foreach (var f in _flies)
            {
                float t = _t * f.speed + f.phase;
                var p = f.home + new Vector2(Mathf.Sin(t) * 1.6f, Mathf.Sin(t * 2f) * 0.7f);
                f.t.localPosition = new Vector3(p.x, p.y, Z - 0.08f);
                float flap = 0.35f + Mathf.Abs(Mathf.Sin(_t * 9f + f.phase)) * 0.65f;
                float bs = 0.9f / f.r.sprite.bounds.size.y;
                f.t.localScale = new Vector3(bs * flap * (Mathf.Cos(t) > 0 ? 1 : -1), bs, 1);
                f.r.color = new Color(1, 1, 1, we);
            }
        }
    }
}
