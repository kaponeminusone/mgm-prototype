using System;
using UnityEngine;
using UnityEngine.UIElements;

namespace MM
{
    /// <summary>Icono vectorial dibujado con Painter2D (la fuente no trae estos símbolos).</summary>
    public class IconElement : VisualElement
    {
        readonly string _kind;
        readonly Color _color;
        readonly float _width;

        public IconElement(string kind, float size, Color color, float width = 0.11f)
        {
            _kind = kind; _color = color; _width = width;
            style.width = size; style.height = size;
            pickingMode = PickingMode.Ignore;
            generateVisualContent += Draw;
        }

        void Draw(MeshGenerationContext ctx)
        {
            var p = ctx.painter2D;
            float s = contentRect.width;
            p.strokeColor = _color; p.fillColor = _color;
            p.lineWidth = s * _width;
            p.lineCap = LineCap.Round; p.lineJoin = LineJoin.Round;
            Vector2 P(float x, float y) => new Vector2(x * s, y * s);
            p.BeginPath();
            switch (_kind)
            {
                case "check": p.MoveTo(P(.2f, .52f)); p.LineTo(P(.42f, .72f)); p.LineTo(P(.8f, .3f)); p.Stroke(); break;
                case "x": p.MoveTo(P(.26f, .26f)); p.LineTo(P(.74f, .74f)); p.MoveTo(P(.74f, .26f)); p.LineTo(P(.26f, .74f)); p.Stroke(); break;
                case "redo":
                    p.Arc(P(.5f, .52f), s * .28f, Angle.Degrees(-40), Angle.Degrees(250)); p.Stroke();
                    p.BeginPath(); p.MoveTo(P(.62f, .14f)); p.LineTo(P(.74f, .3f)); p.LineTo(P(.55f, .34f)); p.Stroke(); break;
                case "heart":
                    p.MoveTo(P(.5f, .84f));
                    p.BezierCurveTo(P(.1f, .58f), P(.06f, .26f), P(.3f, .2f));
                    p.BezierCurveTo(P(.42f, .17f), P(.5f, .27f), P(.5f, .33f));
                    p.BezierCurveTo(P(.5f, .27f), P(.58f, .17f), P(.7f, .2f));
                    p.BezierCurveTo(P(.94f, .26f), P(.9f, .58f), P(.5f, .84f));
                    p.ClosePath(); p.Fill(); break;
                case "comment":
                    p.MoveTo(P(.18f, .28f)); p.LineTo(P(.82f, .28f)); p.LineTo(P(.82f, .66f)); p.LineTo(P(.44f, .66f)); p.LineTo(P(.26f, .8f)); p.LineTo(P(.28f, .66f)); p.LineTo(P(.18f, .66f)); p.ClosePath(); p.Stroke(); break;
                case "camera":
                    p.MoveTo(P(.14f, .34f)); p.LineTo(P(.34f, .34f)); p.LineTo(P(.4f, .24f)); p.LineTo(P(.6f, .24f)); p.LineTo(P(.66f, .34f));
                    p.LineTo(P(.86f, .34f)); p.LineTo(P(.86f, .78f)); p.LineTo(P(.14f, .78f)); p.ClosePath(); p.Stroke();
                    p.BeginPath(); p.Arc(P(.5f, .56f), s * .13f, Angle.Degrees(0), Angle.Degrees(360)); p.Stroke(); break;
                case "share":
                    p.MoveTo(P(.16f, .5f)); p.LineTo(P(.84f, .2f)); p.LineTo(P(.6f, .84f)); p.LineTo(P(.48f, .56f)); p.ClosePath(); p.Stroke(); break;
            }
        }
    }

    /// <summary>
    /// Botón de mantener presionado (B1) con anillo de progreso. No es un Button: la sesión le pasa cada cuadro si el
    /// dedo está encima (funciona igual con el táctil de Linux, que no llega a UI Toolkit).
    /// </summary>
    public class HoldButton : VisualElement
    {
        public float Progress { get; private set; }
        public bool Done { get; private set; }
        readonly float _duration;
        readonly Action _onDone;
        float _pop;

        public HoldButton(string icon, Color bg, float size, float duration, Action onDone, Color? iconColor = null)
        {
            _duration = duration; _onDone = onDone;
            style.position = Position.Absolute;
            style.width = size; style.height = size;
            style.alignItems = Align.Center; style.justifyContent = Justify.Center;
            style.backgroundColor = bg;
            style.borderTopLeftRadius = style.borderTopRightRadius = style.borderBottomLeftRadius = style.borderBottomRightRadius = size / 2;
            style.borderTopWidth = 3; style.borderLeftWidth = style.borderRightWidth = 2; style.borderBottomWidth = 2;
            style.borderTopColor = new Color(1, 1, 1, 0.95f);
            style.borderLeftColor = style.borderRightColor = style.borderBottomColor = new Color(1, 1, 1, 0.55f);
            Add(new IconElement(icon, size * 0.46f, iconColor ?? new Color(0.17f, 0.2f, 0.26f)));
            generateVisualContent += DrawRing;
        }

        void DrawRing(MeshGenerationContext ctx)
        {
            float s = contentRect.width;
            var p = ctx.painter2D;
            p.lineWidth = s * 0.07f; p.lineCap = LineCap.Round;
            p.strokeColor = new Color(1, 1, 1, 0.35f);
            p.BeginPath(); p.Arc(new Vector2(s / 2, s / 2), s * 0.43f, Angle.Degrees(0), Angle.Degrees(360)); p.Stroke();
            if (Progress <= 0) return;
            p.strokeColor = Done ? new Color(0.18f, 0.56f, 0.38f) : Color.white;
            p.BeginPath(); p.Arc(new Vector2(s / 2, s / 2), s * 0.43f, Angle.Degrees(-90), Angle.Degrees(-90 + 360 * Progress)); p.Stroke();
        }

        public void Tick(bool pressed, float dt)
        {
            if (!Done)
            {
                Progress = pressed ? Progress + dt / _duration : Mathf.Max(0, Progress - dt * 3f);
                if (Progress >= 1) { Progress = 1; Done = true; _pop = 1; _onDone?.Invoke(); }
            }
            _pop = Mathf.MoveTowards(_pop, 0, dt * 3f);
            float sc = Done ? 1 + 0.08f * _pop : pressed ? 0.93f : 1f;
            style.scale = new Scale(Vector3.one * sc);
            MarkDirtyRepaint();
        }
    }

    /// <summary>Código QR real (QrEncoder) dibujado con Painter2D sobre fondo blanco con zona de silencio.</summary>
    public class QrElement : VisualElement
    {
        readonly bool[,] _m;
        public QrElement(string text, float size)
        {
            _m = QrEncoder.Encode(text);
            pickingMode = PickingMode.Ignore;
            style.width = size; style.height = size;
            style.backgroundColor = Color.white;
            style.borderTopLeftRadius = style.borderTopRightRadius = style.borderBottomLeftRadius = style.borderBottomRightRadius = size * 0.04f;
            generateVisualContent += Draw;
        }

        void Draw(MeshGenerationContext ctx)
        {
            int n = _m.GetLength(0);
            float cell = contentRect.width / (n + 6), off = cell * 3;
            var p = ctx.painter2D;
            p.fillColor = new Color(0.17f, 0.2f, 0.26f);
            p.BeginPath();
            for (int y = 0; y < n; y++)
                for (int x = 0; x < n; x++)
                {
                    if (!_m[y, x]) continue;
                    float x0 = off + x * cell, y0 = off + y * cell;
                    p.MoveTo(new Vector2(x0, y0)); p.LineTo(new Vector2(x0 + cell + .3f, y0)); p.LineTo(new Vector2(x0 + cell + .3f, y0 + cell + .3f)); p.LineTo(new Vector2(x0, y0 + cell + .3f)); p.ClosePath();
                }
            p.Fill();
        }
    }

    /// <summary>Cordel curvo de lado a lado (la polaroid cuelga de él).</summary>
    public class CordElement : VisualElement
    {
        public CordElement()
        {
            pickingMode = PickingMode.Ignore;
            style.position = Position.Absolute;
            style.left = 0; style.right = 0; style.top = 0; style.height = 260;
            generateVisualContent += ctx =>
            {
                var p = ctx.painter2D;
                float w = contentRect.width, k = w / 270f;
                p.strokeColor = new Color(1, 1, 1, 0.85f);
                p.lineWidth = 1.5f * k;
                p.BeginPath();
                p.MoveTo(new Vector2(-5 * k, 40 * k));
                p.QuadraticCurveTo(new Vector2(135 * k, 62 * k), new Vector2(275 * k, 40 * k));
                p.Stroke();
            };
        }
    }
}
