using UnityEngine;

namespace MM
{
    /// <summary>Dibuja el esqueleto de pose y las manos sobre la imagen (depuración y base de anclas N3).</summary>
    public class SkeletonOverlay : MonoBehaviour
    {
        static readonly int[] Edges =
        {
            11, 12, 11, 13, 13, 15, 12, 14, 14, 16, 11, 23, 12, 24, 23, 24,
            23, 25, 25, 27, 24, 26, 26, 28, 27, 31, 28, 32, 15, 19, 16, 20,
        };
        static readonly int[] HandEdges =
        {
            0, 1, 1, 2, 2, 3, 3, 4, 0, 5, 5, 6, 6, 7, 7, 8, 5, 9, 9, 10, 10, 11, 11, 12,
            9, 13, 13, 14, 14, 15, 15, 16, 13, 17, 0, 17, 17, 18, 18, 19, 19, 20,
        };

        KioskConfig _cfg;
        CameraFeed _feed;
        VisionClient _vis;
        Material _mat;
        LineRenderer[] _bones;
        LineRenderer _head;
        LineRenderer[] _hands;

        public void Init(KioskConfig cfg, CameraFeed feed, VisionClient vis)
        {
            _cfg = cfg;
            _feed = feed;
            _vis = vis;
            _mat = new Material(Shader.Find("MM/Line"));
            _bones = new LineRenderer[Edges.Length / 2];
            for (int i = 0; i < _bones.Length; i++) _bones[i] = MakeLine($"bone{i}", 0.09f, new Color(0.15f, 0.95f, 1f, 0.95f), 2);
            _head = MakeLine("head", 0.07f, new Color(1f, 0.35f, 0.65f, 0.95f), 33);
            _head.loop = true;
            _hands = new LineRenderer[2 * HandEdges.Length / 2];
            for (int i = 0; i < _hands.Length; i++) _hands[i] = MakeLine($"hand{i}", 0.04f, new Color(1f, 0.85f, 0.2f, 0.95f), 2);
        }

        LineRenderer MakeLine(string n, float width, Color c, int count)
        {
            var go = new GameObject(n);
            go.transform.SetParent(transform, false);
            var lr = go.AddComponent<LineRenderer>();
            lr.sharedMaterial = _mat;
            lr.useWorldSpace = true;
            lr.positionCount = count;
            lr.startWidth = lr.endWidth = width;
            lr.startColor = lr.endColor = c;
            lr.numCapVertices = 4;
            lr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            lr.receiveShadows = false;
            lr.enabled = false;
            return lr;
        }

        /// <summary>Convierte coordenadas normalizadas de la imagen enviada (origen arriba-izquierda) a mundo.</summary>
        public Vector3 ToWorld(Vector2 p)
        {
            float x = _cfg.mirror ? 1f - p.x : p.x;
            return new Vector3((x - 0.5f) * _feed.QuadW, (0.5f - p.y) * _feed.QuadH, 0.5f);
        }

        void LateUpdate()
        {
            var r = _vis.Latest;
            bool show = _cfg.showSkeleton && _vis.Connected && r != null && r.HasPose;
            foreach (var b in _bones) b.enabled = show;
            _head.enabled = show;
            int handLines = show ? r.HandCount * (HandEdges.Length / 2) : 0;
            for (int i = 0; i < _hands.Length; i++) _hands[i].enabled = i < handLines;
            if (!show) return;

            for (int i = 0; i < _bones.Length; i++)
            {
                int a = Edges[i * 2], b = Edges[i * 2 + 1];
                _bones[i].SetPosition(0, ToWorld(r.P(a)));
                _bones[i].SetPosition(1, ToWorld(r.P(b)));
                float v = Mathf.Min(r.Vis(a), r.Vis(b));
                var c = new Color(0.15f, 0.95f, 1f, v > 0.5f ? 0.95f : 0.25f);
                _bones[i].startColor = _bones[i].endColor = c;
            }
            // cabeza: círculo centrado en la nariz con radio según la distancia entre orejas
            Vector3 nose = ToWorld(r.P(0));
            float rad = Mathf.Max(0.25f, Vector3.Distance(ToWorld(r.P(7)), ToWorld(r.P(8))) * 0.65f);
            for (int i = 0; i < 33; i++)
            {
                float ang = i / 33f * Mathf.PI * 2f;
                _head.SetPosition(i, nose + new Vector3(Mathf.Cos(ang), Mathf.Sin(ang) * 1.15f, 0) * rad);
            }
            for (int hnd = 0; hnd < r.HandCount; hnd++)
            {
                for (int e = 0; e < HandEdges.Length / 2; e++)
                {
                    var lr = _hands[hnd * (HandEdges.Length / 2) + e];
                    lr.SetPosition(0, ToWorld(r.H(hnd, HandEdges[e * 2])));
                    lr.SetPosition(1, ToWorld(r.H(hnd, HandEdges[e * 2 + 1])));
                }
            }
        }
    }
}
