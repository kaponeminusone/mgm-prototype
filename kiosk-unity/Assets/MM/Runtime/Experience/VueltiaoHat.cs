using System;
using UnityEngine;

namespace MM
{
    /// <summary>
    /// Sombrero vueltiao en papercraft 3D (torno con anillos negros y crema, copa con franjas).
    /// Estados: exhibido (lo mueve la historia), lanzado (vuela en arco a la cabeza), puesto (sigue la cabeza y su
    /// inclinación), en la mano (sigue la muñeca), suelto (cae y queda flotando a un lado).
    /// Interacción por visión: llevar una muñeca a la cabeza un momento = quitárselo; con el sombrero en la mano,
    /// subir la mano por encima de la cabeza = ponérselo. Tocarlo en la pantalla también lo pone/quita.
    /// </summary>
    public class VueltiaoHat : MonoBehaviour
    {
        public enum St { Hidden, Showcase, Thrown, OnHead, Held, Loose }
        public St State { get; private set; } = St.Hidden;
        public int TimesPutOn { get; private set; }
        public event Action<St> OnChanged;

        VisionClient _vis;
        SkeletonOverlay _sk;
        KioskConfig _cfg;
        CartagenaFrame _frame;
        Transform _model;
        float _stT, _dwell, _spin;
        int _hand = -1;
        Vector3 _from, _vel;
        const float Z = -1.6f;   // delante de la persona y del marco

        public void Init(KioskConfig cfg, VisionClient vis, SkeletonOverlay sk, CartagenaFrame frame)
        {
            _cfg = cfg; _vis = vis; _sk = sk; _frame = frame;
            var ink = new Color(0.22f, 0.22f, 0.27f);
            var cream = new Color(0.98f, 0.93f, 0.80f);
            _model = new GameObject("vueltiao").transform;
            _model.SetParent(transform, false);
            // ala: anillos concéntricos alternos, con el borde algo caído
            var brim = new Vector2[9];
            for (int i = 0; i < brim.Length; i++)
            {
                float r = Mathf.Lerp(0.33f, 1f, i / (float)(brim.Length - 1));
                brim[i] = new Vector2(r, -0.06f * Mathf.Pow(Mathf.Max(0, r - 0.55f) / 0.45f, 2));
            }
            LowPoly.Part("brim", _model, LowPoly.Lathe(brim, new[] { ink, cream }, 18, new Vector3(0, -5, 0)), Vector3.zero, Vector3.zero);
            // copa: tronco de cono con franjas y tapa
            var crown = new Vector2[8];
            for (int i = 0; i < crown.Length; i++)
            {
                float t = i / (float)(crown.Length - 1);
                crown[i] = new Vector2(Mathf.Lerp(0.33f, 0.27f, t), t * 0.46f);
            }
            LowPoly.Part("crown", _model, LowPoly.Lathe(crown, new[] { cream, ink }, 18, new Vector3(0, 0.2f, 0)), Vector3.zero, Vector3.zero);
            LowPoly.Part("top", _model, LowPoly.Lathe(new[] { new Vector2(0.27f, 0.46f), new Vector2(0.14f, 0.50f), new Vector2(0.001f, 0.51f) },
                new[] { cream, cream }, 18, new Vector3(0, -5, 0)), Vector3.zero, Vector3.zero);
            Set(St.Hidden);
        }

        void Set(St s)
        {
            State = s;
            _stT = 0;
            _dwell = 0;
            gameObject.SetActive(s != St.Hidden);
            OnChanged?.Invoke(s);
        }

        public void Hide() => Set(St.Hidden);

        /// <summary>La historia lo muestra girando en el aire (posición y escala en mundo).</summary>
        public void Showcase(Vector3 pos, float size)
        {
            if (State != St.Showcase) Set(St.Showcase);
            transform.position = new Vector3(pos.x, pos.y, Z);
            transform.localScale = Vector3.one * size;
        }

        /// <summary>Lanza el sombrero desde donde esté (o desde arriba a la derecha) hacia la cabeza.</summary>
        public void Throw()
        {
            _from = State == St.Showcase ? transform.position : new Vector3(6f, 9f, Z);
            TimesPutOn = 0;
            Set(St.Thrown);
        }

        // ---------------- cuerpo ----------------
        bool Head(out Vector3 top, out float width, out float tilt)
        {
            top = Vector3.zero; width = 1; tilt = 0;
            var r = _vis.Latest;
            if (!_vis.Connected || r == null || !r.HasPose || r.Vis(7) < 0.3f || r.Vis(8) < 0.3f) return false;
            Vector3 eL = _sk.ToWorld(r.P(7)), eR = _sk.ToWorld(r.P(8));
            if (eL.x > eR.x) (eL, eR) = (eR, eL);
            width = Vector3.Distance(eL, eR);
            // de perfil las orejas casi se juntan: el ancho de la cabeza se estima también con los hombros
            if (r.Vis(11) > 0.3f && r.Vis(12) > 0.3f) width = Mathf.Max(width, Vector3.Distance(_sk.ToWorld(r.P(11)), _sk.ToWorld(r.P(12))) * 0.45f);
            var mid = (eL + eR) / 2;
            var d = (eR - eL).normalized;
            var up = new Vector3(-d.y, d.x, 0);
            if (up.y < 0) up = -up;
            top = mid + up * width * 0.42f;   // el ala se apoya a la altura de la frente; la copa cubre la cabeza
            tilt = Mathf.Atan2(d.y, d.x) * Mathf.Rad2Deg;
            return true;
        }

        bool Wrist(int i, out Vector3 p)
        {
            p = Vector3.zero;
            var r = _vis.Latest;
            if (!_vis.Connected || r == null || !r.HasPose || r.Vis(i) < 0.4f) return false;
            p = _sk.ToWorld(r.P(i));
            return true;
        }

        /// <summary>Toque en pantalla sobre el sombrero: alterna puesto/suelto.</summary>
        public bool TryTap(Vector3 world)
        {
            if (State != St.OnHead && State != St.Loose && State != St.Held) return false;
            if (Vector2.Distance(world, transform.position) > transform.localScale.x * 1.1f) return false;
            if (State == St.OnHead) { _vel = new Vector3(1.5f, 2f, 0); Set(St.Loose); }
            else PutOn();
            return true;
        }

        /// <summary>Quitar/poner por código (operador y pruebas), igual que tocarlo.</summary>
        public void Toggle()
        {
            if (State == St.OnHead) { _vel = new Vector3(1.5f, 2f, 0); Set(St.Loose); }
            else if (State == St.Loose || State == St.Held) PutOn();
        }

        void PutOn()
        {
            Set(St.OnHead);
            TimesPutOn++;
            _frame.Burst(transform.position, 25);
        }

        void Update()
        {
            float dt = Time.deltaTime;
            _stT += dt;
            _spin += dt * 50f;
            bool head = Head(out var top, out var hw, out var tilt);
            float size = head ? hw * 1.15f : 1.6f;          // ala de radio 1 → diámetro ≈ 2.3 anchos de cabeza (vueltiao real)
            var restRot = Quaternion.Euler(9f, 0, tilt);      // casi de frente: el ala se ve como elipse fina y la copa se lee

            switch (State)
            {
                case St.Showcase:
                    _model.localRotation = Quaternion.Euler(18f + Mathf.Sin(_stT * 1.3f) * 6f, _spin, Mathf.Sin(_stT) * 5f);
                    break;

                case St.Thrown:
                {
                    var target = head ? top : new Vector3(0, 3f, Z);
                    float k = Mathf.Clamp01(_stT / 1.1f);
                    var p = Vector3.Lerp(_from, target, k) + Vector3.up * Mathf.Sin(k * Mathf.PI) * 2.2f;
                    transform.position = new Vector3(p.x, p.y, Z);
                    transform.localScale = Vector3.Lerp(transform.localScale, Vector3.one * size, dt * 5f);
                    _model.localRotation = Quaternion.Euler(14f, _spin * 6f * (1 - k), tilt * k);
                    if (k >= 1) PutOn();
                    break;
                }

                case St.OnHead:
                    if (head)
                    {
                        transform.position = Vector3.Lerp(transform.position, new Vector3(top.x, top.y, Z), dt * 14f);
                        transform.localScale = Vector3.Lerp(transform.localScale, Vector3.one * size, dt * 8f);
                    }
                    _model.localRotation = Quaternion.Slerp(_model.localRotation, restRot, dt * 10f);
                    // quitárselo: una muñeca cerca de la cabeza durante 0.5 s
                    if (head && _stT > 1.5f)
                    {
                        int near = -1;
                        foreach (int w in new[] { 15, 16 })
                            if (Wrist(w, out var wp) && Vector2.Distance(wp, top) < hw * 1.1f) near = w;
                        _dwell = near >= 0 ? _dwell + dt : 0;
                        if (_dwell > 0.5f) { _hand = near; Set(St.Held); }
                    }
                    break;

                case St.Held:
                    if (Wrist(_hand, out var hp))
                    {
                        transform.position = Vector3.Lerp(transform.position, new Vector3(hp.x, hp.y + size * 0.15f, Z), dt * 14f);
                        _model.localRotation = Quaternion.Slerp(_model.localRotation, Quaternion.Euler(40f, 0, (hp.x - top.x) * 6f), dt * 6f);
                        // ponérselo: subir la mano por encima de la cabeza (tras 1 s en la mano)
                        if (head && _stT > 1f && hp.y > top.y - hw * 0.2f && Mathf.Abs(hp.x - top.x) < hw * 1.6f) PutOn();
                    }
                    else { _vel = Vector3.zero; Set(St.Loose); }
                    break;

                case St.Loose:
                {
                    // cae un poco y queda flotando junto al hombro, esperando a que lo tomen
                    // a un costado, fuera del cuerpo y a la altura del hombro (nunca delante de la cara)
                    var rest = new Vector3(3f, -2f, Z);
                    if (head)
                    {
                        float side = top.x > 0 ? -1f : 1f;
                        var r0 = _vis.Latest;
                        float shY = top.y - hw * 1.6f, shX = top.x + side * hw * 1.4f;
                        if (r0 != null && r0.HasPose && r0.Vis(11) > 0.4f && r0.Vis(12) > 0.4f)
                        {
                            Vector3 a = _sk.ToWorld(r0.P(11)), b = _sk.ToWorld(r0.P(12));
                            var outer = side * a.x > side * b.x ? a : b;
                            shX = outer.x; shY = outer.y;
                        }
                        float limit = _sk != null ? 4.6f : 4.6f;
                        rest = new Vector3(Mathf.Clamp(shX + side * size * 1.4f, -limit, limit), shY + size * 0.2f, Z);
                    }
                    var pos = transform.position + _vel * dt;
                    _vel = Vector3.Lerp(_vel, Vector3.zero, dt * 2f);
                    pos = Vector3.Lerp(pos, new Vector3(rest.x, rest.y + Mathf.Sin(_stT * 2f) * 0.1f, Z), dt * 2.5f);
                    transform.position = pos;
                    _model.localRotation = Quaternion.Euler(22f, _spin * 0.6f, Mathf.Sin(_stT * 1.7f) * 6f);
                    // tomarlo de nuevo con la mano
                    foreach (int w in new[] { 15, 16 })
                        if (_stT > 1f && Wrist(w, out var wp) && Vector2.Distance(wp, transform.position) < size * 0.8f) { _hand = w; Set(St.Held); break; }
                    break;
                }
            }
        }
    }
}
