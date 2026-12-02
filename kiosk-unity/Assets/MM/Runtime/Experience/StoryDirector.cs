using System;
using System.Collections.Generic;
using UnityEngine;

namespace MM
{
    /// <summary>
    /// Narrador de historias por fragmentos (voz + subtítulo) con un entorno de papel que viaja hacia la cámara.
    /// Ritmo: en cada fragmento un elemento protagonista nace al fondo, llega frenando, casi se detiene a un lado de la
    /// persona mientras se narra lo suyo, y al terminar el texto pasa hacia la cámara. Los demás elementos vuelan lento.
    /// Cada fragmento puede pedir eventos (la iguana cae, se lanza el sombrero) y una distancia en el piso (marcas de olas).
    /// </summary>
    public class StoryDirector : MonoBehaviour
    {
        public class Seg
        {
            public string Es, En;
            public (string s, float h, int n, float yMin, float yMax)[] Ambient;
            public string Hero;           // sprite protagonista ("p_..."), "3d:hat" para el sombrero 3D, o null
            public float HeroH = 2.4f, HeroY = 2.6f;
            public int HeroSide = 1;      // −1 izquierda, 1 derecha
            public string Event;          // "iguana.drop" al inicio · "hat.throw" al terminar el texto
            public float Floor = 1.8f;    // distancia sugerida a la pantalla (m), para las marcas del piso
        }

        public class Story
        {
            public string Id, Audio;
            public Color Veil;
            public Seg[] Segs;
        }

        public static readonly Story Siege = new Story
        {
            Id = "1741", Audio = "story1741", Veil = new Color(0.03f, 0.05f, 0.12f, 0.55f),
            Segs = new[]
            {
                new Seg { Es = "Año 1741. Una flota de casi doscientos barcos aparece frente a Cartagena de Indias.",
                          En = "1741. A fleet of almost two hundred ships appears off Cartagena de Indias.",
                          Hero = "p_galleon", HeroH = 2.8f, HeroY = 1.6f, HeroSide = 1, Floor = 2.0f,
                          Ambient = new[] { ("p_galleon", 1.4f, 3, -0.9f, -0.2f), ("p_cloud", 1.2f, 3, 1.0f, 2.0f), ("wave", 0.7f, 3, -1.8f, -1.3f) } },
                new Seg { Es = "El almirante inglés Edward Vernon viene a conquistar la ciudad más fortificada del Caribe.",
                          En = "English admiral Edward Vernon comes to conquer the most fortified city in the Caribbean.",
                          Hero = "p_cannon", HeroH = 1.6f, HeroY = 0.6f, HeroSide = -1, Floor = 2.0f,
                          Ambient = new[] { ("p_galleon", 1.5f, 3, -0.8f, -0.1f), ("p_cloud", 1.3f, 4, -0.6f, 1.6f) } },
                new Seg { Es = "Desde el Castillo de San Felipe, Blas de Lezo y la gente de Cartagena resisten durante semanas.",
                          En = "From San Felipe Castle, Blas de Lezo and the people of Cartagena resist for weeks.",
                          Hero = "p_castle", HeroH = 2.4f, HeroY = 1.0f, HeroSide = 1, Floor = 1.6f,
                          Ambient = new[] { ("p_cannon", 1.0f, 2, -1.4f, -0.8f), ("p_cloud", 1.1f, 4, -0.4f, 1.8f) } },
                new Seg { Es = "Las murallas que hoy recorres fueron testigos de esa defensa.",
                          En = "The walls you walk today witnessed that defense.",
                          Hero = "p_balcony", HeroH = 2.6f, HeroY = 1.2f, HeroSide = -1, Floor = 1.6f,
                          Ambient = new[] { ("p_palm", 2.2f, 3, -0.4f, 0.8f), ("p_flowers", 1.0f, 3, -0.2f, 1.6f) } },
                new Seg { Es = "Hoy, tú también eres parte de su historia.",
                          En = "Today, you are also part of its history.",
                          Hero = "p_hat", HeroH = 1.4f, HeroY = 3.0f, HeroSide = 1, Floor = 1.8f,
                          Ambient = new[] { ("p_drum", 1.0f, 2, -1.2f, -0.6f), ("p_butterfly", 0.5f, 6, -1f, 2f), ("p_arepa", 0.7f, 2, -0.5f, 0.8f) } },
            }
        };

        public static readonly Story Iguanas = new Story
        {
            Id = "iguanas", Audio = "storyiguana", Veil = new Color(1f, 0.93f, 0.82f, 0.22f),
            Segs = new[]
            {
                new Seg { Es = "¡Cuidado arriba! En el Parque del Centenario de Cartagena viven muchísimas iguanas… y a veces caen de los árboles.",
                          En = "Look up! Lots of iguanas live in Cartagena's Centenario Park… and sometimes they fall from the trees.",
                          Event = "iguana.drop", Floor = 1.8f,
                          Ambient = new[] { ("p_palm", 2.4f, 3, -0.2f, 1.2f), ("p_flowers", 1.0f, 3, 0.4f, 1.8f) } },
                new Seg { Es = "Pasan el día tomando el sol en las ramas y bajan a comer hojas y flores. Son tranquilas: mírala, pero no la molestes.",
                          En = "They spend the day sunbathing on the branches and come down to eat leaves and flowers. They are calm: watch, but don't bother them.",
                          Hero = "p_flowers", HeroH = 1.8f, HeroY = 2.2f, HeroSide = 1, Floor = 1.8f,
                          Ambient = new[] { ("p_butterfly", 0.5f, 6, -0.5f, 2f), ("p_palm", 2.2f, 2, -0.2f, 1f) } },
                new Seg { Es = "Otro tesoro del Caribe colombiano es el sombrero vueltiao, tejido a mano por el pueblo zenú con fibra de caña flecha.",
                          En = "Another treasure of the Colombian Caribbean is the sombrero vueltiao, hand-woven by the Zenú people from caña flecha fiber.",
                          Hero = "3d:hat", HeroH = 2.4f, HeroY = 3.2f, HeroSide = 1, Floor = 1.6f,
                          Ambient = new[] { ("p_butterfly", 0.5f, 4, 0f, 2f), ("p_flowers", 1.0f, 2, 0.6f, 1.8f) } },
                new Seg { Es = "Entre más vueltas tiene su trenza, más fino es. ¡Atrápalo, es para ti!",
                          En = "The more turns its braid has, the finer it is. Catch it, it's for you!",
                          Event = "hat.throw", Floor = 1.6f,
                          Ambient = new[] { ("p_heart", 0.5f, 4, 0.5f, 2f), ("p_butterfly", 0.5f, 4, 0f, 2f) } },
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

        class Flyer
        {
            public Transform T; public SpriteRenderer R;
            public float X0, Y0, Z, Speed, H0, Spin, Rot, Age; public bool Hero, Leaving;
        }

        const float K = 3.2f;       // "focal": a z = K, un punto en x0 queda a x0 unidades del centro
        const float ZFar = 16f, ZNear = 0.9f, ZHold = 3.2f;
        const float Size = 1.4f;

        CartagenaFrame _frame;
        Companion _companion;
        VueltiaoHat _hat;
        VisionClient _vis;
        AudioSource _audio;
        Material _mat;
        SpriteRenderer _dim, _floor;
        string _lang = "es";
        float _segT, _segLen, _clipLen, _spawnT, _floorY = -12f, _hatK;
        int _spawned;
        bool _eventDone, _heroShown;
        Flyer _hero;
        readonly List<Flyer> _flyers = new List<Flyer>();
        readonly Stack<Flyer> _pool = new Stack<Flyer>();
        readonly Dictionary<string, Sprite> _sprites = new Dictionary<string, Sprite>();

        public void Init(CartagenaFrame frame, Companion companion, VueltiaoHat hat, VisionClient vis)
        {
            _frame = frame; _companion = companion; _hat = hat; _vis = vis;
            _audio = gameObject.AddComponent<AudioSource>();
            _audio.playOnAwake = false;
            _mat = new Material(Shader.Find("MM/Sprite"));
            // velo sobre la cámara (oscuro en 1741, cálido y suave en las iguanas)
            _dim = MakeRenderer("dim", Sprite("dot"), -1000);
            _dim.transform.localPosition = new Vector3(0, 0, 0.2f);
            _dim.transform.localScale = new Vector3(40, 60, 1);
            _dim.gameObject.SetActive(false);
            // marcas del piso: olas de papel que indican hasta dónde pararse
            _floor = MakeRenderer("floor", Sprite("waves"), 900);
            _floor.gameObject.SetActive(false);
        }

        SpriteRenderer MakeRenderer(string name, Sprite s, int order)
        {
            var go = new GameObject(name);
            go.transform.SetParent(transform, false);
            var r = go.AddComponent<SpriteRenderer>();
            r.sprite = s;
            r.sharedMaterial = _mat;
            r.sortingOrder = order;
            return r;
        }

        Sprite Sprite(string name)
        {
            if (_sprites.TryGetValue(name, out var s)) return s;
            s = name.StartsWith("p_") || name == "waves" ? Resources.Load<Sprite>("Paper/" + name) : _frame.Sprite(name);
            _sprites[name] = s;
            return s;
        }

        public void Play(Story story, string lang)
        {
            Current = story;
            _lang = lang;
            Playing = true;
            _dim.color = story.Veil;
            _dim.gameObject.SetActive(true);
            _floor.gameObject.SetActive(true);
            _floorY = -12f;
            StartSegment(0);
        }

        public void Stop()
        {
            Playing = false;
            Index = -1;
            _audio.Stop();
            _dim.gameObject.SetActive(false);
            _floor.gameObject.SetActive(false);
            foreach (var f in _flyers) { f.T.gameObject.SetActive(false); _pool.Push(f); }
            _flyers.Clear();
            _hero = null;
            if (_hat.State == VueltiaoHat.St.Showcase) _hat.Hide();
        }

        void StartSegment(int i)
        {
            Index = i;
            _segT = 0; _spawnT = 0; _spawned = 0;
            _eventDone = false; _heroShown = false; _hatK = 0;
            var clip = Resources.Load<AudioClip>($"Audio/{Current.Audio}_{_lang}_{i}");
            _clipLen = clip != null ? clip.length : 5f;
            // el fragmento dura lo que la voz + una pausa para que el protagonista se vaya
            _segLen = Mathf.Max(_clipLen + 1.6f, 4.5f);
            if (clip != null) { _audio.clip = clip; _audio.PlayDelayed(0.4f); }
            Debug.Log($"[MM] historia {Current.Id} {i + 1}/{Count}: {Text}");
            var seg = Current.Segs[i];
            if (seg.Event == "iguana.drop") _companion.DropIn();
        }

        void Update()
        {
            float dt = Time.deltaTime;
            if (Playing)
            {
                _segT += dt;
                var seg = Current.Segs[Mathf.Clamp(Index, 0, Count - 1)];

                // protagonista: aparece al inicio del fragmento
                if (!_heroShown && seg.Hero != null && _segT > 0.2f)
                {
                    _heroShown = true;
                    if (seg.Hero != "3d:hat") _hero = Spawn(seg.Hero, seg.HeroH, seg.HeroY, hero: true, side: seg.HeroSide);
                }
                if (seg.Hero == "3d:hat") UpdateHat3D(seg, dt);

                // ambiente: repartido en el 80 % del fragmento
                int total = 0;
                foreach (var p in seg.Ambient) total += p.n;
                _spawnT += dt;
                float every = _segLen * 0.8f / Mathf.Max(1, total);
                while (_spawned < total && _spawnT >= every * _spawned)
                {
                    int k = _spawned, idx = 0;
                    while (k >= seg.Ambient[idx].n) { k -= seg.Ambient[idx].n; idx++; }
                    var p = seg.Ambient[idx];
                    Spawn(p.s, p.h, UnityEngine.Random.Range(p.yMin, p.yMax), hero: false, side: 0);
                    _spawned++;
                }

                // al terminar el texto: el protagonista sigue su camino; el sombrero se lanza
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
            UpdateFlyers(dt);
            UpdateFloor(dt);
        }

        /// <summary>El sombrero 3D como protagonista: llega del fondo girando, se queda a un lado y luego espera el lanzamiento.</summary>
        void UpdateHat3D(Seg seg, float dt)
        {
            _hatK = Mathf.Clamp01(_hatK + dt / 2.6f);
            float e = 1 - Mathf.Pow(1 - _hatK, 3);
            float z = Mathf.Lerp(ZFar, ZHold, e);
            float s = K / z;
            var pos = new Vector3(seg.HeroSide * 3.0f * s, seg.HeroY * s + Mathf.Sin(_segT * 1.4f) * 0.12f, 0);
            _hat.Showcase(pos, seg.HeroH * s * 0.75f);
        }

        Flyer Spawn(string sprite, float h0, float y0, bool hero, int side)
        {
            var f = _pool.Count > 0 ? _pool.Pop() : null;
            if (f == null)
            {
                var r = MakeRenderer("flyer", null, 0);
                f = new Flyer { T = r.transform, R = r };
            }
            f.R.sprite = Sprite(sprite);
            f.R.flipX = !hero && UnityEngine.Random.value < 0.5f;
            float sd = side != 0 ? side : (UnityEngine.Random.value < 0.5f ? -1f : 1f);
            // protagonista: queda a un costado de la persona; ambiente: nunca justo al centro
            f.X0 = hero ? sd * 3.1f : sd * UnityEngine.Random.Range(2.0f, 3.2f);
            f.Y0 = y0;
            f.Z = ZFar;
            f.Speed = hero ? 0 : UnityEngine.Random.Range(1.6f, 2.6f);
            f.H0 = h0;
            f.Spin = sprite == "p_butterfly" || sprite == "p_heart" ? UnityEngine.Random.Range(-30f, 30f) : 0f;
            f.Rot = hero ? 0 : UnityEngine.Random.Range(-6f, 6f);
            f.Age = 0;
            f.Hero = hero; f.Leaving = false;
            f.T.gameObject.SetActive(true);
            _flyers.Add(f);
            return f;
        }

        void UpdateFlyers(float dt)
        {
            for (int i = _flyers.Count - 1; i >= 0; i--)
            {
                var f = _flyers[i];
                f.Age += dt;
                if (f.Hero && !f.Leaving)
                {
                    // llega frenando y casi se detiene en ZHold mientras se narra
                    float k = Mathf.Clamp01(f.Age / 2.8f);
                    f.Z = Mathf.Lerp(ZFar, ZHold, 1 - Mathf.Pow(1 - k, 3)) - Mathf.Max(0, f.Age - 2.8f) * 0.04f;
                }
                else if (f.Hero)
                {
                    f.Speed = Mathf.MoveTowards(f.Speed, 7f, dt * 6f);   // se va acelerando hacia la cámara
                    f.Z -= f.Speed * dt;
                    f.X0 += Mathf.Sign(f.X0) * dt * 0.8f;
                }
                else f.Z -= f.Speed * dt * Mathf.Lerp(0.7f, 1.5f, 1f - f.Z / ZFar);

                float s = K / Mathf.Max(f.Z, 0.05f);
                var pos = new Vector3(f.X0 * s, f.Y0 * s + (f.Hero ? Mathf.Sin(f.Age * 1.3f) * 0.08f : 0), -1.2f);
                bool off = f.Z < ZNear || Mathf.Abs(pos.x) > 12f || Mathf.Abs(pos.y) > 16f;
                if (off)
                {
                    f.T.gameObject.SetActive(false);
                    _flyers.RemoveAt(i);
                    _pool.Push(f);
                    if (f == _hero) _hero = null;
                    continue;
                }
                f.T.localPosition = pos;
                float spriteH = f.R.sprite != null ? f.R.sprite.bounds.size.y : 1f;
                f.T.localScale = Vector3.one * (f.H0 * s * Size) / spriteH;
                f.Rot += f.Spin * dt;
                f.T.localEulerAngles = new Vector3(0, 0, f.Rot + (f.Hero ? Mathf.Sin(f.Age * 0.9f) * 3f : 0));
                float fadeIn = Mathf.Clamp01(f.Age / 1.0f);
                float fadeOut = Mathf.Clamp01((f.Z - ZNear) / 1.2f);
                f.R.color = new Color(1, 1, 1, fadeIn * fadeOut);
                f.R.sortingOrder = (int)(-f.Z * 10f) + (f.Hero ? 5 : 0);
            }
        }

        /// <summary>Olas de papel abajo: su altura marca la distancia pedida; se tiñen de verde si la persona está ahí.</summary>
        void UpdateFloor(float dt)
        {
            if (!_floor.gameObject.activeSelf || _floor.sprite == null) return;
            float W = 10.8f;
            float sc = W / _floor.sprite.bounds.size.x * 1.08f;
            float h = _floor.sprite.bounds.size.y * sc;
            // franja baja: solo asoma la cresta. Más lejos = cresta más alta (los pies quedan detrás de ella)
            float top = Mathf.Lerp(1.0f, 2.4f, Mathf.InverseLerp(1.2f, 2.4f, FloorTarget));
            float target = Playing ? -9.6f + top - h * 0.5f : -9.6f - h;
            _floorY = Mathf.Lerp(_floorY, target, dt * 1.5f);
            _floor.transform.localScale = new Vector3(sc, sc, 1);
            _floor.transform.localPosition = new Vector3(Mathf.Sin(Time.time * 0.6f) * 0.12f, _floorY, -1.3f);
            var r = _vis.Latest;
            bool there = _vis.Connected && r != null && r.presence && r.dist_m > 0 && Mathf.Abs(r.dist_m - FloorTarget) < 0.35f;
            _floor.color = Color.Lerp(_floor.color, there ? new Color(0.85f, 1f, 0.88f, 1) : Color.white, dt * 3f);
        }
    }
}
