using System.IO;
using UnityEngine;

namespace MM
{
    /// <summary>Fuente de imagen (webcam o imagen fija) dibujada a pantalla completa, en vertical y en espejo.</summary>
    public class CameraFeed : MonoBehaviour
    {
        public Texture Source { get; private set; }
        public float QuadW { get; private set; }
        public float QuadH { get; private set; }
        public string SourceName { get; private set; } = "—";
        public bool HasFrame => Source != null && Source.width > 16;

        KioskConfig _cfg;
        Camera _cam;
        WebCamTexture _wct;
        Material _mat;
        Transform _quad;

        public void Init(KioskConfig cfg, Camera cam)
        {
            _cfg = cfg;
            _cam = cam;
            _mat = new Material(Shader.Find("MM/CameraFeed"));
            var go = GameObject.CreatePrimitive(PrimitiveType.Quad);
            Destroy(go.GetComponent<Collider>());
            go.name = "CameraFeedQuad";
            go.transform.SetParent(transform, false);
            go.GetComponent<MeshRenderer>().sharedMaterial = _mat;
            _quad = go.transform;
            StartSource();
        }

        public void Restart()
        {
            if (_wct != null) { _wct.Stop(); Destroy(_wct); _wct = null; }
            StartSource();
        }

        void StartSource()
        {
            var src = string.IsNullOrEmpty(_cfg.cameraSource) ? "webcam" : _cfg.cameraSource;
            if (src.StartsWith("image:"))
            {
                var path = src.Substring(6);
                var tex = new Texture2D(2, 2);
                if (File.Exists(path) && tex.LoadImage(File.ReadAllBytes(path)))
                {
                    Source = tex;
                    SourceName = "imagen " + Path.GetFileName(path);
                }
                else Debug.LogWarning($"[MM] no se pudo cargar {path}");
            }
            else
            {
                var devs = WebCamTexture.devices;
                foreach (var d in devs) Debug.Log($"[MM] cámara disponible: {d.name}");
                if (devs.Length == 0) { Debug.LogWarning("[MM] no hay cámaras"); SourceName = "sin cámara"; return; }
                var name = src.StartsWith("webcam:") ? src.Substring(7) : devs[0].name;
                _wct = new WebCamTexture(name, _cfg.cameraWidth, _cfg.cameraHeight, _cfg.cameraFps);
                _wct.Play();
                Source = _wct;
                SourceName = name;
            }
            _mat.mainTexture = Source;
        }

        void LateUpdate()
        {
            QuadH = _cam.orthographicSize * 2f;
            QuadW = QuadH * _cam.aspect;
            _quad.localScale = new Vector3(QuadW, QuadH, 1f);
            _quad.localPosition = new Vector3(0, 0, 1f);
            if (HasFrame) ApplyParams(_mat, _cfg.mirror, false, QuadW / QuadH);
        }

        public string Resolution => HasFrame ? $"{Source.width}×{Source.height}" : "—";

        /// <summary>Ventana de recorte (x, y, w, h) en la imagen enderezada para llenar el aspecto pedido.</summary>
        public Vector4 ComputeCrop(float displayAspect)
        {
            float sw = Source.width, sh = Source.height;
            bool odd = (_cfg.cameraRotation & 1) == 1;
            float ar = odd ? sh / sw : sw / sh;
            Vector4 c;
            if (ar > displayAspect) { float zw = displayAspect / ar; c = new Vector4((1 - zw) / 2, 0, zw, 1); }
            else { float zh = ar / displayAspect; c = new Vector4(0, (1 - zh) / 2, 1, zh); }
            float zoom = Mathf.Max(1f, _cfg.cameraZoom);
            float nw = c.z / zoom, nh = c.w / zoom;
            c.x += (c.z - nw) / 2; c.y += (c.w - nh) / 2; c.z = nw; c.w = nh;
            return c;
        }

        public void ApplyParams(Material m, bool mirror, bool flipOut, float displayAspect)
        {
            m.mainTexture = Source;
            m.SetVector("_Crop", ComputeCrop(displayAspect));
            m.SetFloat("_Rot", _cfg.cameraRotation & 3);
            m.SetFloat("_Mirror", mirror ? 1 : 0);
            m.SetFloat("_FlipSrc", _wct != null && _wct.videoVerticallyMirrored ? 1 : 0);
            m.SetFloat("_FlipOut", flipOut ? 1 : 0);
        }

        void OnDestroy()
        {
            if (_wct != null) _wct.Stop();
        }
    }
}
