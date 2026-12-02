using System.Collections.Generic;
using UnityEngine;

namespace MM
{
    /// <summary>
    /// N2 · Marco animado de Cartagena alrededor de la cámara: elementos que entran con rebote, flotan y se mecen;
    /// mariposas amarillas; confeti al levantar la mano; corazones para el compañero.
    /// </summary>
    public class CartagenaFrame : MonoBehaviour
    {
        class Deco
        {
            public Transform T; public SpriteRenderer R;
            public Vector3 Pos; public float Rot, Scale, Phase, Bob, Sway, Delay;
        }

        class Particle
        {
            public Transform T; public SpriteRenderer R;
            public Vector3 V; public float Spin, Life, MaxLife, Size; public bool Gravity;
        }

        static readonly Color[] Palette =
        {
            new Color(0.84f, 0.14f, 0.43f), new Color(0.96f, 0.76f, 0.26f), new Color(0.12f, 0.65f, 0.63f),
            new Color(0.95f, 0.55f, 0.16f), new Color(0.18f, 0.36f, 0.66f), new Color(0.95f, 0.40f, 0.37f),
        };

        public bool Visible { get; private set; } = true;
        const float Z = -1f;

        KioskConfig _cfg;
        VisionClient _vis;
        SkeletonOverlay _sk;
        Material _mat;
        readonly List<Deco> _decos = new List<Deco>();
        readonly List<Transform> _flies = new List<Transform>();
        readonly List<Particle> _parts = new List<Particle>();
        readonly Stack<Particle> _pool = new Stack<Particle>();
        readonly Dictionary<string, Sprite> _sprites = new Dictionary<string, Sprite>();
        float _t, _cooldown;

        public void Init(KioskConfig cfg, VisionClient vis, SkeletonOverlay sk)
        {
            _cfg = cfg; _vis = vis; _sk = sk;
            _mat = new Material(Shader.Find("MM/Sprite"));
            // (sprite, x, y, rotación, alto en unidades, voltear, balanceo, mecida, retraso)
            Add("garland", 0f, 8.95f, 0, 1.75f, false, 0.06f, 1.2f, 0.0f);
            Add("hat", 0.1f, 7.55f, -6, 1.25f, false, 0.12f, 5f, 0.5f);
            Add("flowers", -4.5f, 8.15f, -12, 2.6f, false, 0.08f, 3f, 0.2f);
            Add("flowers", 4.5f, 8.0f, 10, 2.5f, true, 0.08f, 3f, 0.3f);
            Add("palm", -5.5f, 3.6f, -24, 5.6f, false, 0.05f, 4f, 0.4f);
            Add("palm", 5.6f, 1.2f, 22, 5.0f, true, 0.05f, 4f, 0.5f);
            Add("flowers", -5.05f, -0.9f, 80, 1.7f, false, 0.06f, 3f, 0.6f);
            Add("gaita", 4.75f, -3.0f, 14, 4.0f, false, 0.10f, 4f, 0.7f);
            Add("maracas", -4.45f, -3.9f, -14, 2.0f, false, 0.14f, 8f, 0.8f);
            Add("arepa", -4.55f, -6.35f, 10, 1.25f, false, 0.10f, 4f, 0.9f);
            Add("bowl", -3.5f, -8.45f, 0, 2.3f, false, 0.05f, 1.5f, 1.0f);
            Add("drum", 4.2f, -8.1f, 0, 2.7f, false, 0.05f, 1.5f, 1.1f);
            for (int i = 0; i < 5; i++)
            {
                var f = MakeSprite("butterfly", "fly" + i, 0.9f);
                f.position = new Vector3(0, 0, Z - 0.5f);
                _flies.Add(f);
            }
        }

        public Sprite Sprite(string name)
        {
            if (!_sprites.TryGetValue(name, out var s)) _sprites[name] = s = Resources.Load<Sprite>("Art/" + name);
            return s;
        }

        Transform MakeSprite(string sprite, string name, float height)
        {
            var go = new GameObject(name);
            go.transform.SetParent(transform, false);
            var r = go.AddComponent<SpriteRenderer>();
            r.sprite = Sprite(sprite);
            r.sharedMaterial = _mat;
            if (r.sprite != null) go.transform.localScale = Vector3.one * (height / r.sprite.bounds.size.y);
            return go.transform;
        }

        void Add(string sprite, float x, float y, float rot, float height, bool flip, float bob, float sway, float delay)
        {
            var t = MakeSprite(sprite, sprite, height);
            var r = t.GetComponent<SpriteRenderer>();
            r.flipX = flip;
            _decos.Add(new Deco
            {
                T = t, R = r, Pos = new Vector3(x, y, Z), Rot = rot, Scale = t.localScale.x,
                Phase = Random.value * 6.28f, Bob = bob, Sway = sway, Delay = delay,
            });
        }

        public void SetVisible(bool v)
        {
            Visible = v;
            gameObject.SetActive(v);
            if (v) _t = 0;
        }

        static float EaseOutBack(float x)
        {
            const float c1 = 1.70158f, c3 = c1 + 1;
            return 1 + c3 * Mathf.Pow(x - 1, 3) + c1 * Mathf.Pow(x - 1, 2);
        }

        void Update()
        {
            float dt = Time.deltaTime;
            _t += dt;
            foreach (var d in _decos)
            {
                float e = EaseOutBack(Mathf.Clamp01((_t - d.Delay) / 0.7f));
                d.T.localScale = Vector3.one * d.Scale * Mathf.Max(0, e);
                d.T.localPosition = d.Pos + new Vector3(0, Mathf.Sin(_t * 1.3f + d.Phase) * d.Bob, 0);
                d.T.localEulerAngles = new Vector3(0, 0, d.Rot + Mathf.Sin(_t * 0.9f + d.Phase) * d.Sway);
            }
            // Mariposas: trayectorias de Lissajous por los bordes, aleteo con escala X
            for (int i = 0; i < _flies.Count; i++)
            {
                float k = _t * (0.18f + i * 0.03f) + i * 1.7f;
                float x = Mathf.Sin(k * 2.1f) * 4.4f;
                float y = Mathf.Sin(k * 1.3f + i) * 7.6f;
                if (Mathf.Abs(x) < 2.8f && Mathf.Abs(y) < 5f) x = Mathf.Sign(x == 0 ? 1 : x) * 2.8f; // evitar el centro (persona)
                var f = _flies[i];
                var prev = f.localPosition;
                var next = Vector3.Lerp(prev, new Vector3(x, y, Z - 0.5f), dt * 1.5f);
                f.localPosition = next;
                float flap = 0.25f + 0.75f * Mathf.Abs(Mathf.Sin(_t * 13f + i));
                float s = f.localScale.y;
                f.localScale = new Vector3(s * flap, s, 1);
                f.localEulerAngles = new Vector3(0, 0, Mathf.Clamp((next.x - prev.x) * -600f, -25, 25));
            }
            // Confeti al levantar la mano (muñeca por encima de la nariz)
            _cooldown -= dt;
            var r = _vis.Latest;
            if (_cooldown <= 0 && _vis.Connected && r != null && r.HasPose)
            {
                for (int w = 15; w <= 16; w++)
                {
                    if (r.Vis(w) > 0.6f && r.P(w).y < r.P(0).y - 0.03f)
                    {
                        Burst(_sk.ToWorld(r.P(w)) + new Vector3(0, 0.3f, Z - 0.6f - _sk.ToWorld(r.P(w)).z), 45);
                        _cooldown = 2.5f;
                        break;
                    }
                }
            }
            UpdateParticles(dt);
        }

        Particle Get(string sprite)
        {
            var p = _pool.Count > 0 ? _pool.Pop() : null;
            if (p == null)
            {
                var t = MakeSprite(sprite, "p", 0.2f);
                p = new Particle { T = t, R = t.GetComponent<SpriteRenderer>() };
            }
            p.R.sprite = Sprite(sprite);
            p.T.gameObject.SetActive(true);
            _parts.Add(p);
            return p;
        }

        public void Burst(Vector3 pos, int n)
        {
            for (int i = 0; i < n; i++)
            {
                var p = Get("dot");
                p.T.position = pos;
                float a = Random.Range(0f, Mathf.PI * 2f), sp = Random.Range(3f, 8f);
                p.V = new Vector3(Mathf.Cos(a) * sp, Mathf.Abs(Mathf.Sin(a)) * sp + 2f, 0);
                p.Spin = Random.Range(-540f, 540f);
                p.MaxLife = p.Life = Random.Range(1.4f, 2.4f);
                p.Size = Random.Range(0.12f, 0.24f);
                p.Gravity = true;
                p.R.color = Palette[Random.Range(0, Palette.Length)];
                p.T.localScale = new Vector3(p.Size / 0.32f, p.Size / 0.32f * Random.Range(0.4f, 1f), 1);
            }
        }

        public void Hearts(Vector3 pos, int n)
        {
            for (int i = 0; i < n; i++)
            {
                var p = Get("heart");
                p.T.position = pos + new Vector3(Random.Range(-0.3f, 0.3f), 0, -0.5f);
                p.V = new Vector3(Random.Range(-0.6f, 0.6f), Random.Range(1.6f, 2.6f), 0);
                p.Spin = Random.Range(-40f, 40f);
                p.MaxLife = p.Life = Random.Range(1.0f, 1.6f);
                p.Size = Random.Range(0.35f, 0.6f);
                p.Gravity = false;
                p.R.color = Color.white;
                p.T.localScale = Vector3.one * (p.Size / 0.9f);
            }
        }

        void UpdateParticles(float dt)
        {
            for (int i = _parts.Count - 1; i >= 0; i--)
            {
                var p = _parts[i];
                p.Life -= dt;
                if (p.Life <= 0)
                {
                    p.T.gameObject.SetActive(false);
                    _parts.RemoveAt(i);
                    _pool.Push(p);
                    continue;
                }
                if (p.Gravity) p.V += Vector3.down * 9f * dt;
                p.V *= 1f - dt * 0.6f;
                p.T.position += p.V * dt;
                p.T.Rotate(0, 0, p.Spin * dt);
                var c = p.R.color;
                c.a = Mathf.Clamp01(p.Life / (p.MaxLife * 0.4f));
                p.R.color = c;
            }
        }
    }
}
