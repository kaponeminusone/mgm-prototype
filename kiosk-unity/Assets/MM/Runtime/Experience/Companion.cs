using UnityEngine;

namespace MM
{
    /// <summary>
    /// Compañero 3D low-poly (iguana del Parque del Centenario), construido y animado por código.
    /// Entra caminando hasta quedar al lado de la persona, la mira, mueve la cabeza como las iguanas,
    /// reacciona a la caricia (mano sobre su cabeza) y posa durante la foto.
    /// </summary>
    public class Companion : MonoBehaviour
    {
        enum St { Hidden, Entering, Idle, Pet, Leaving, Falling }

        public bool Visible => _st != St.Hidden;
        public bool Posing { get; set; }
        /// <summary>Si entra sola al detectar a una persona (la sesión lo permite solo en "Fiesta del Caribe").</summary>
        public bool AutoSummon { get; set; } = true;
        /// <summary>Altura del piso en mundo (en las historias sube para quedar sobre las olas y encima de los subtítulos).</summary>
        public float FloorY { get => _floorY; set => _floorY = value; }

        St _st = St.Hidden;
        float _stT;
        KioskConfig _cfg;
        VisionClient _vis;
        SkeletonOverlay _sk;
        CartagenaFrame _frame;
        CameraFeed _feed;

        Transform _root, _body, _torso, _head, _dewlap, _eyeL, _eyeR;
        Transform[] _legs = new Transform[4];
        Transform[] _tail = new Transform[9];

        float _x, _targetX, _floorY = -8.2f, _scale = 1.7f, _personX;
        int _dir = 1;
        float _walk, _walkPhase, _blinkT = 2f, _bobT = 3f, _petHold, _petCool, _absentT, _poseW, _yaw = 25f;
        bool _hasPerson;
        float _dropY, _dropV;
        int _bounces;

        public void Init(KioskConfig cfg, VisionClient vis, SkeletonOverlay sk, CartagenaFrame frame, CameraFeed feed)
        {
            _cfg = cfg; _vis = vis; _sk = sk; _frame = frame; _feed = feed;
            Build();
            _root.gameObject.SetActive(false);
            _vis.OnEvent += e => { if (e == "presence.enter" && AutoSummon) Summon(); };
        }

        // ---------------- construcción ----------------
        void Build()
        {
            // paleta pastel de papel (papercraft): salvia, crema, coral, mantequilla
            var green = new Color(0.55f, 0.80f, 0.58f);
            var belly = new Color(0.96f, 0.93f, 0.78f);
            var dark = new Color(0.40f, 0.66f, 0.50f);
            var orange = new Color(0.98f, 0.64f, 0.52f);
            var crest = new Color(0.99f, 0.86f, 0.52f);
            var white = new Color(0.99f, 0.98f, 0.95f);
            var black = new Color(0.22f, 0.24f, 0.33f);

            _root = new GameObject("Iguana").transform;
            _root.SetParent(transform, false);
            _body = LowPoly.Pivot("body", _root, new Vector3(0, 0.42f, 0));
            _torso = LowPoly.Part("torso", _body, LowPoly.Ellipsoid(new Vector3(0.62f, 0.26f, 0.30f), 8, 5, green, belly), Vector3.zero, Vector3.zero);

            _head = LowPoly.Pivot("head", _body, new Vector3(0.58f, 0.10f, 0));
            LowPoly.Part("neck", _head, LowPoly.Ellipsoid(new Vector3(0.18f, 0.17f, 0.18f), 6, 4, green, belly), new Vector3(0.02f, 0, 0), Vector3.zero);
            LowPoly.Part("skull", _head, LowPoly.Ellipsoid(new Vector3(0.28f, 0.18f, 0.19f), 7, 4, green, belly), new Vector3(0.20f, 0.05f, 0), new Vector3(0, 0, -8));
            LowPoly.Part("snout", _head, LowPoly.Ellipsoid(new Vector3(0.16f, 0.10f, 0.13f), 6, 4, green, belly), new Vector3(0.42f, 0.0f, 0), new Vector3(0, 0, -4));
            foreach (var z in new[] { 0.16f, -0.16f })
            {
                LowPoly.Part("cheek", _head, LowPoly.Ellipsoid(new Vector3(0.07f, 0.07f, 0.03f), 7, 4, new Color(0.98f, 0.78f, 0.72f), new Color(0.98f, 0.78f, 0.72f)), new Vector3(0.12f, -0.03f, z), Vector3.zero);
                var eye = LowPoly.Pivot("eye", _head, new Vector3(0.28f, 0.13f, z * 0.92f));
                LowPoly.Part("white", eye, LowPoly.Ellipsoid(new Vector3(0.075f, 0.075f, 0.06f), 8, 5, white, white), Vector3.zero, Vector3.zero);
                LowPoly.Part("pupil", eye, LowPoly.Ellipsoid(new Vector3(0.04f, 0.045f, 0.03f), 6, 4, black, black), new Vector3(0.03f, 0.005f, z > 0 ? 0.045f : -0.045f), Vector3.zero);
                if (z > 0) _eyeL = eye; else _eyeR = eye;
            }
            _dewlap = LowPoly.Part("dewlap", _head, LowPoly.Cone(0.14f, 0.30f, 6, orange), new Vector3(0.20f, -0.10f, 0), new Vector3(0, 0, 180));
            _dewlap.localScale = new Vector3(1f, 1f, 0.25f);
            for (int i = 0; i < 3; i++)
                LowPoly.Part("hcrest", _head, LowPoly.Cone(0.04f, 0.10f, 5, crest), new Vector3(0.10f - i * 0.09f, 0.21f - i * 0.02f, 0), new Vector3(0, 0, 18));
            for (int i = 0; i < 10; i++)
            {
                float x = 0.50f - i * 0.11f;
                float h = 0.13f + (i < 4 ? 0.05f : 0f) - i * 0.006f;
                LowPoly.Part("crest", _body, LowPoly.Cone(0.05f, h, 5, crest), new Vector3(x, 0.235f - Mathf.Abs(x) * 0.08f, 0), new Vector3(0, 0, 14));
            }

            var legPos = new[] { new Vector3(0.36f, -0.10f, 0.25f), new Vector3(0.36f, -0.10f, -0.25f), new Vector3(-0.38f, -0.10f, 0.25f), new Vector3(-0.38f, -0.10f, -0.25f) };
            for (int i = 0; i < 4; i++)
            {
                var leg = LowPoly.Pivot("leg" + i, _body, legPos[i]);
                LowPoly.Part("upper", leg, LowPoly.Ellipsoid(new Vector3(0.075f, 0.17f, 0.075f), 5, 3, green, green), new Vector3(0, -0.13f, 0), Vector3.zero);
                LowPoly.Part("foot", leg, LowPoly.Ellipsoid(new Vector3(0.12f, 0.04f, 0.085f), 6, 3, dark, dark), new Vector3(0.06f, -0.29f, 0), Vector3.zero);
                _legs[i] = leg;
            }

            Transform parent = _body;
            var pos = new Vector3(-0.56f, 0.02f, 0);
            for (int i = 0; i < _tail.Length; i++)
            {
                float len = 0.25f * (1f - i * 0.045f);
                float rad = 0.17f * (1f - i / 10.5f);
                var seg = LowPoly.Pivot("tail" + i, parent, pos);
                LowPoly.Part("t", seg, LowPoly.Ellipsoid(new Vector3(len * 0.62f, rad, rad), 6, 3, i % 2 == 0 ? green : dark, belly), new Vector3(-len * 0.5f, 0, 0), Vector3.zero);
                _tail[i] = seg;
                parent = seg;
                pos = new Vector3(-len * 0.92f, 0, 0);
            }
        }

        // ---------------- control ----------------
        public void Summon()
        {
            if (_st != St.Hidden && _st != St.Leaving) return;
            ReadPerson();
            ChooseTarget();
            float edge = _feed.QuadW / 2f + 3.5f * _scale;
            _x = _targetX < _personX ? -edge : edge;
            _root.gameObject.SetActive(true);
            Set(St.Entering);
        }

        public void Dismiss()
        {
            if (_st != St.Hidden && _st != St.Leaving) Debug.Log($"[MM] iguana se va (estado {_st})");
            if (_st == St.Hidden || _st == St.Leaving) return;
            float edge = _feed.QuadW / 2f + 3.5f * _scale;
            _targetX = _x < 0 ? -edge : edge;
            Set(St.Leaving);
        }

        /// <summary>Entrada sorpresa: cae desde arriba junto a la persona, rebota y se queda (historia de las iguanas).</summary>
        public void DropIn()
        {
            ReadPerson();
            ChooseTarget();
            _x = _targetX;
            _dropY = 16f; _dropV = 0; _bounces = 0;
            _root.gameObject.SetActive(true);
            Set(St.Falling);
            Debug.Log($"[MM] iguana cae en x={_x:0.0} (persona {_personX:0.0}, escala {_scale:0.00})");
        }

        public void Toggle() { if (Visible && _st != St.Leaving) Dismiss(); else Summon(); }

        public void Pet()
        {
            if (!Visible || _st == St.Entering || _st == St.Leaving) return;
            Set(St.Pet);
            _petCool = 3.5f;
            _frame.Hearts(HeadWorld, 5);
        }

        void Set(St s) { _st = s; _stT = 0; }

        Vector3 HeadWorld => _head.position + _head.TransformVector(new Vector3(0.2f, 0.1f, 0));

        void ReadPerson()
        {
            var r = _vis.Latest;
            _hasPerson = _vis.Connected && r != null && r.HasPose;
            if (!_hasPerson) return;
            Vector3 ls = _sk.ToWorld(r.P(11)), rs = _sk.ToWorld(r.P(12));
            float shoulder = Vector3.Distance(ls, rs);
            float px = (ls.x + rs.x) / 2f;
            // piso: el punto visible más bajo de tobillos, talones y pies; si no se ven, se estima desde la cadera
            float floor = float.MaxValue;
            for (int i = 27; i <= 32; i++)
                if (r.Vis(i) > 0.4f) floor = Mathf.Min(floor, _sk.ToWorld(r.P(i)).y);
            if (floor == float.MaxValue)
            {
                float hipY = (_sk.ToWorld(r.P(23)).y + _sk.ToWorld(r.P(24)).y) / 2f;
                floor = hipY - Mathf.Abs((ls.y + rs.y) / 2f - hipY) * 1.9f;
            }
            floor = Mathf.Clamp(floor, -_feed.QuadH / 2f + 0.4f, 0f);
            float k = _st == St.Hidden ? 1f : Time.deltaTime * 3f;
            _personX = Mathf.Lerp(_personX, px, k);
            _floorY = Mathf.Lerp(_floorY, floor, k);
            _scale = Mathf.Lerp(_scale, Mathf.Clamp(shoulder * 0.85f, 0.8f, 3.2f), k);
        }

        void ChooseTarget()
        {
            float half = _feed.QuadW / 2f;
            float gap = _scale * 1.25f;
            float left = _personX - gap, right = _personX + gap;
            bool goLeft = !_hasPerson || _personX > 0;
            _targetX = goLeft ? left : right;
            _targetX = Mathf.Clamp(_targetX, -half + _scale * 0.9f, half - _scale * 0.9f);
            if (!_hasPerson) _targetX = -half * 0.35f;
        }

        void Update()
        {
            float dt = Time.deltaTime;
            _stT += dt;
            _petCool -= dt;
            if (_st == St.Hidden) return;
            ReadPerson();

            // ausencia prolongada → se va
            _absentT = _hasPerson || !_vis.Connected ? 0 : _absentT + dt;
            if (_absentT > 5f && _st != St.Leaving && !Posing) Dismiss();

            if (_st == St.Idle && _hasPerson)
            {
                float old = _targetX;
                ChooseTarget();
                if (Mathf.Abs(_targetX - _x) < 0.6f * _scale) _targetX = old; // no perseguir pequeños movimientos
            }

            // caminar hacia el objetivo
            float speed = 2.4f * _scale;
            float dx = _targetX - _x;
            bool moving = Mathf.Abs(dx) > 0.05f && _st != St.Pet && _st != St.Falling && !Posing;
            if (_st == St.Falling)
            {
                _dropV -= 34f * dt;
                _dropY += _dropV * dt;
                if (_dropY <= 0)
                {
                    _dropY = 0;
                    if (_dropV < -5f && _bounces < 2) { _dropV = -_dropV * 0.32f; _bounces++; _frame.Burst(new Vector3(_x, _floorY + 0.3f, -2.5f), 18); }
                    else { _dropV = 0; Set(St.Idle); _petCool = 1f; _frame.Hearts(HeadWorld, 3); }
                }
            }
            if (moving)
            {
                _x += Mathf.Sign(dx) * Mathf.Min(Mathf.Abs(dx), speed * dt);
                _dir = dx > 0 ? 1 : -1;
            }
            else if (_hasPerson && _st != St.Leaving)
            {
                _dir = _personX > _x ? 1 : -1; // mirar hacia la persona
            }
            if (_st == St.Entering && !moving) Set(St.Idle);
            if (_st == St.Leaving && !moving) { _root.gameObject.SetActive(false); Set(St.Hidden); return; }
            if (_st == St.Pet && _stT > 2.4f) Set(St.Idle);

            // caricia: un punto de la mano sobre la cabeza durante 0,25 s
            if (_st == St.Idle && _petCool <= 0 && HandNearHead()) { _petHold += dt; if (_petHold > 0.25f) Pet(); }
            else _petHold = 0;

            Animate(dt, moving);
        }

        bool HandNearHead()
        {
            var r = _vis.Latest;
            if (!_vis.Connected || r == null || !r.HasPose) return false;
            Vector3 h = HeadWorld;
            float rad = 0.55f * _scale;
            if (r.HandCount > 0)
            {
                for (int k = 0; k < r.HandCount; k++)
                    foreach (int i in new[] { 4, 8, 12, 16, 20, 9 })
                        if (Vector2.Distance(_sk.ToWorld(r.H(k, i)), h) < rad) return true;
                return false;
            }
            for (int i = 15; i <= 22; i++)
                if (r.Vis(i) > 0.5f && Vector2.Distance(_sk.ToWorld(r.P(i)), h) < rad) return true;
            return false;
        }

        // ---------------- animación ----------------
        void Animate(float dt, bool moving)
        {
            float t = Time.time;
            _walk = Mathf.MoveTowards(_walk, moving ? 1f : 0f, dt * 5f);
            _walkPhase += dt * 10f * _walk;
            _poseW = Mathf.MoveTowards(_poseW, Posing ? 1f : 0f, dt * 3f);
            bool pet = _st == St.Pet;

            float targetYaw = _dir > 0 ? Mathf.Lerp(25f, 62f, _poseW) : Mathf.Lerp(155f, 118f, _poseW);
            _yaw = Mathf.LerpAngle(_yaw, targetYaw, dt * 6f);
            float tumble = _st == St.Falling && _bounces == 0 ? Mathf.Sin(_stT * 7f) * 25f : 0f;
            _root.SetPositionAndRotation(new Vector3(_x, _floorY + _dropY * _scale, -2f), Quaternion.Euler(0, _yaw, tumble));
            _root.localScale = Vector3.one * _scale;

            // cuerpo: rebote al caminar, respiración, salto feliz, erguirse al posar
            float hop = pet ? Mathf.Abs(Mathf.Sin(_stT * 9f)) * 0.12f * Mathf.Clamp01(2.4f - _stT) : 0f;
            _body.localPosition = new Vector3(0, 0.42f + Mathf.Abs(Mathf.Sin(_walkPhase)) * 0.035f * _walk + hop + _poseW * 0.18f, 0);
            float wiggle = pet ? Mathf.Sin(_stT * 22f) * 6f * Mathf.Clamp01(2.4f - _stT) : 0f;
            _body.localEulerAngles = new Vector3(Mathf.Sin(_walkPhase) * 4f * _walk + wiggle, 0, _poseW * 32f);
            _torso.localScale = new Vector3(1, 1 + Mathf.Sin(t * 2.2f) * 0.025f, 1);

            // patas alternadas; al posar, la delantera derecha saluda
            float sw = Mathf.Sin(_walkPhase) * 38f * _walk;
            _legs[0].localEulerAngles = new Vector3(0, 0, sw - _poseW * 40f);
            _legs[1].localEulerAngles = new Vector3(0, 0, -sw + _poseW * (-70f + Mathf.Sin(t * 9f) * 35f));
            _legs[2].localEulerAngles = new Vector3(0, 0, -sw - _poseW * 30f);
            _legs[3].localEulerAngles = new Vector3(0, 0, sw - _poseW * 30f);

            // cabeza: cabeceo típico de iguana cada pocos segundos; mira a la cámara al posar
            _bobT -= dt;
            float bob = 0;
            if (_bobT < 0) { float k = -_bobT; bob = Mathf.Sin(k * 18f) * 14f * Mathf.Clamp01(1f - k / 0.9f); if (k > 0.9f) _bobT = Random.Range(2.5f, 5f); }
            _head.localEulerAngles = new Vector3(0, _poseW * -10f, bob - _poseW * 26f + (pet ? 12f : 0f));
            _dewlap.localScale = new Vector3(1f, 1f + (bob != 0 ? 0.35f : 0f) + (pet ? 0.3f : 0f), 0.25f);

            // ojos: parpadeo y ojos felices
            _blinkT -= dt;
            float eyeY = 1f;
            if (_blinkT < 0) { eyeY = 0.12f; if (_blinkT < -0.12f) _blinkT = Random.Range(2.5f, 5f); }
            if (pet) eyeY = 0.18f;
            _eyeL.localScale = _eyeR.localScale = new Vector3(1, eyeY, 1);

            // cola: onda; caída inicial hacia el piso
            for (int i = 0; i < _tail.Length; i++)
            {
                float baseZ = i == 0 ? -20f : (i == 1 ? 6f : 2.2f);
                float wave = Mathf.Sin(t * (2.2f + _walk * 4f) - i * 0.7f) * (5f + 9f * _walk + (pet ? 10f : 0f));
                _tail[i].localEulerAngles = new Vector3(0, wave, baseZ + Mathf.Sin(t * 1.6f - i * 0.5f) * 2f - _poseW * (i == 0 ? -14f : 0f));
            }
        }
    }
}
