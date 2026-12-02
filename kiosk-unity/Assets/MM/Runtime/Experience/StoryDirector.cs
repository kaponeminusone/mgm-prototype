using System;
using System.Collections.Generic;
using UnityEngine;

namespace MM
{
    /// <summary>
    /// "Viaje a 1741": narración por fragmentos con voz y subtítulo completo, y un entorno que viaja hacia la cámara.
    /// Cada elemento nace al fondo (z lejano), avanza creciendo (escala ∝ 1/z) y se abre hacia los laterales hasta salir.
    /// La cámara nunca gira; la persona queda en el centro.
    /// </summary>
    public class StoryDirector : MonoBehaviour
    {
        public static readonly string[] Es =
        {
            "Año 1741. Una flota de casi doscientos barcos aparece frente a Cartagena de Indias.",
            "El almirante inglés Edward Vernon viene a conquistar la ciudad más fortificada del Caribe.",
            "Desde el Castillo de San Felipe, Blas de Lezo y la gente de Cartagena resisten durante semanas.",
            "Las murallas que hoy recorres fueron testigos de esa defensa.",
            "Hoy, tú también eres parte de su historia.",
        };
        public static readonly string[] En =
        {
            "1741. A fleet of almost two hundred ships appears off Cartagena de Indias.",
            "English admiral Edward Vernon comes to conquer the most fortified city in the Caribbean.",
            "From San Felipe Castle, Blas de Lezo and the people of Cartagena resist for weeks.",
            "The walls you walk today witnessed that defense.",
            "Today, you are also part of its history.",
        };

        public bool Playing { get; private set; }
        public int Index { get; private set; } = -1;
        public int Count => Es.Length;
        public string Text => Index < 0 ? "" : (_lang == "en" ? En : Es)[Mathf.Min(Index, Count - 1)];
        public event Action Finished;

        class Flyer
        {
            public Transform T; public SpriteRenderer R;
            public float X0, Y0, Z, Speed, H0, Spin, Rot, Age; public Color Tint;
        }

        const float K = 3.2f;       // "focal": a z = 1, un punto en x0 = 1 queda a K unidades del centro
        const float ZFar = 14f, ZNear = 0.9f;
        const float Size = 1.4f;    // escala global de los elementos que vuelan

        CartagenaFrame _frame;
        AudioSource _audio;
        Material _mat;
        Transform _dim;
        string _lang = "es";
        float _segT, _segLen, _spawnT;
        int _spawned;
        readonly List<Flyer> _flyers = new List<Flyer>();
        readonly Stack<Flyer> _pool = new Stack<Flyer>();

        public void Init(CartagenaFrame frame)
        {
            _frame = frame;
            _audio = gameObject.AddComponent<AudioSource>();
            _audio.playOnAwake = false;
            _mat = new Material(Shader.Find("MM/Sprite"));
            // velo oscuro sobre la cámara para la sensación de "espacio"
            var go = new GameObject("dim");
            go.transform.SetParent(transform, false);
            var r = go.AddComponent<SpriteRenderer>();
            r.sprite = _frame.Sprite("dot");
            r.sharedMaterial = _mat;
            r.color = new Color(0.03f, 0.05f, 0.12f, 0.55f);
            r.sortingOrder = -1000;
            go.transform.localPosition = new Vector3(0, 0, 0.2f);
            go.transform.localScale = new Vector3(40, 60, 1);
            _dim = go.transform;
            _dim.gameObject.SetActive(false);
        }

        public void Play(string lang)
        {
            _lang = lang;
            Playing = true;
            _dim.gameObject.SetActive(true);
            StartSegment(0);
        }

        public void Stop()
        {
            Playing = false;
            Index = -1;
            _audio.Stop();
            _dim.gameObject.SetActive(false);
            foreach (var f in _flyers) { f.T.gameObject.SetActive(false); _pool.Push(f); }
            _flyers.Clear();
        }

        void StartSegment(int i)
        {
            Index = i;
            _segT = 0;
            _spawnT = 0;
            _spawned = 0;
            var clip = Resources.Load<AudioClip>($"Audio/story1741_{_lang}_{i}");
            _segLen = clip != null ? clip.length + 0.9f : 6f;
            if (clip != null) { _audio.clip = clip; _audio.Play(); }
            Debug.Log($"[MM] historia {i + 1}/{Count}: {Text}");
        }

        // Qué vuela en cada fragmento: (sprite, alto base, cantidad, rango y0, tinte)
        static readonly (string s, float h, int n, float yMin, float yMax, Color c)[][] Script =
        {
            new[] { ("galleon", 1.6f, 5, -0.9f, -0.2f, Color.white), ("cloud", 1.2f, 4, 1.0f, 2.0f, Color.white), ("wave", 0.7f, 4, -1.8f, -1.3f, Color.white) },
            new[] { ("galleon", 1.8f, 4, -0.8f, -0.1f, Color.white), ("cloud", 1.3f, 5, -0.6f, 1.6f, new Color(0.65f, 0.65f, 0.7f)), ("scroll", 1.0f, 1, 0.8f, 1.2f, Color.white) },
            new[] { ("castle", 2.2f, 2, -1.2f, -0.6f, Color.white), ("cannon", 1.0f, 3, -1.4f, -0.8f, Color.white), ("cloud", 1.1f, 6, -0.4f, 1.8f, new Color(0.6f, 0.6f, 0.65f)) },
            new[] { ("castle", 2.4f, 2, -1.3f, -0.5f, Color.white), ("palm", 2.4f, 3, -0.4f, 0.8f, Color.white), ("flowers", 1.0f, 4, -0.2f, 1.6f, Color.white) },
            new[] { ("hat", 0.9f, 2, 0.6f, 1.6f, Color.white), ("drum", 1.0f, 2, -1.2f, -0.6f, Color.white), ("butterfly", 0.5f, 6, -1f, 2f, Color.white), ("arepa", 0.7f, 2, -0.5f, 0.8f, Color.white) },
        };

        void Update()
        {
            float dt = Time.deltaTime;
            if (Playing)
            {
                _segT += dt;
                var plan = Script[Mathf.Clamp(Index, 0, Script.Length - 1)];
                int total = 0;
                foreach (var p in plan) total += p.n;
                // repartir la aparición de elementos durante los primeros 70 % del fragmento
                _spawnT += dt;
                float every = _segLen * 0.7f / Mathf.Max(1, total);
                while (_spawned < total && _spawnT >= every * _spawned)
                {
                    int k = _spawned, idx = 0;
                    while (k >= plan[idx].n) { k -= plan[idx].n; idx++; }
                    var p = plan[idx];
                    Spawn(p.s, p.h, UnityEngine.Random.Range(p.yMin, p.yMax), p.c);
                    _spawned++;
                }
                if (_segT >= _segLen)
                {
                    if (Index + 1 < Count) StartSegment(Index + 1);
                    else { Playing = false; _frame.Burst(new Vector3(0, 2, -1.6f), 70); Finished?.Invoke(); }
                }
            }
            UpdateFlyers(dt);
        }

        void Spawn(string sprite, float h0, float y0, Color tint)
        {
            var f = _pool.Count > 0 ? _pool.Pop() : null;
            if (f == null)
            {
                var go = new GameObject("flyer");
                go.transform.SetParent(transform, false);
                var r = go.AddComponent<SpriteRenderer>();
                r.sharedMaterial = _mat;
                f = new Flyer { T = go.transform, R = r };
            }
            f.R.sprite = _frame.Sprite(sprite);
            f.R.flipX = UnityEngine.Random.value < 0.5f;
            float side = UnityEngine.Random.value < 0.5f ? -1f : 1f;
            f.X0 = side * UnityEngine.Random.Range(0.9f, 2.0f); // nunca justo al centro (la persona)
            f.Y0 = y0;
            f.Z = ZFar;
            f.Speed = UnityEngine.Random.Range(2.5f, 4f);
            f.H0 = h0;
            f.Spin = sprite == "butterfly" || sprite == "hat" ? UnityEngine.Random.Range(-30f, 30f) : 0f;
            f.Rot = UnityEngine.Random.Range(-6f, 6f);
            f.Age = 0;
            f.Tint = tint;
            f.T.gameObject.SetActive(true);
            _flyers.Add(f);
        }

        void UpdateFlyers(float dt)
        {
            for (int i = _flyers.Count - 1; i >= 0; i--)
            {
                var f = _flyers[i];
                f.Age += dt;
                // avanzar más rápido al acercarse (sensación de zoom)
                f.Z -= f.Speed * dt * Mathf.Lerp(0.6f, 1.6f, 1f - f.Z / ZFar);
                float s = K / Mathf.Max(f.Z, 0.05f);
                var pos = new Vector3(f.X0 * s, f.Y0 * s, -1.2f);
                bool off = f.Z < ZNear || Mathf.Abs(pos.x) > 12f || Mathf.Abs(pos.y) > 16f;
                if (off)
                {
                    f.T.gameObject.SetActive(false);
                    _flyers.RemoveAt(i);
                    _pool.Push(f);
                    continue;
                }
                f.T.localPosition = pos;
                float spriteH = f.R.sprite != null ? f.R.sprite.bounds.size.y : 1f;
                f.T.localScale = Vector3.one * (f.H0 * s * Size) / spriteH;
                f.Rot += f.Spin * dt;
                f.T.localEulerAngles = new Vector3(0, 0, f.Rot);
                float fadeIn = Mathf.Clamp01(f.Age / 1.2f);
                float fadeOut = Mathf.Clamp01((f.Z - ZNear) / 1.5f);
                var c = f.Tint; c.a = fadeIn * fadeOut;
                f.R.color = c;
                f.R.sortingOrder = (int)(-f.Z * 10f);
            }
        }
    }
}
