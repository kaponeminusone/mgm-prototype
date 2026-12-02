using UnityEngine;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

namespace MM
{
    /// <summary>
    /// HUD de depuración (IMGUI) y atajos de teclado.
    /// F1 HUD · F3 franja de alcance · P perfil de pantalla · K esqueleto · H manos · M espejo · R rotar cámara · Esc salir
    /// </summary>
    public class DebugHud : MonoBehaviour
    {
        KioskConfig _cfg;
        CameraFeed _feed;
        VisionClient _vis;
        FrameSender _snd;
        float _dt = 0.033f, _worstDt;
        float _worstT;
        GUIStyle _st, _big;
        Texture2D _px;

        public void Init(KioskConfig cfg, CameraFeed feed, VisionClient vis, FrameSender snd)
        {
            _cfg = cfg; _feed = feed; _vis = vis; _snd = snd;
            _px = Texture2D.whiteTexture;
        }

        void Update()
        {
            float d = Time.unscaledDeltaTime;
            _dt = Mathf.Lerp(_dt, d, 0.05f);
            if (d > _worstDt || Time.unscaledTime - _worstT > 3f) { _worstDt = d; _worstT = Time.unscaledTime; }

            if (Pressed("f1")) _cfg.showHud = !_cfg.showHud;
            if (Pressed("f3")) _cfg.showReachBand = !_cfg.showReachBand;
            if (Pressed("p")) _cfg.activeProfile = (_cfg.activeProfile + 1) % _cfg.profiles.Length;
            if (Pressed("k")) _cfg.showSkeleton = !_cfg.showSkeleton;
            if (Pressed("h")) _cfg.requestHands = !_cfg.requestHands;
            if (Pressed("m")) _cfg.mirror = !_cfg.mirror;
            if (Pressed("r")) _cfg.cameraRotation = (_cfg.cameraRotation + 1) & 3;
            if (Pressed("escape")) Application.Quit();
        }

        public static bool Pressed(string key)
        {
#if ENABLE_LEGACY_INPUT_MANAGER
            // en Linux/X11 la entrada clásica es la que recibe teclado y táctil
            if (Input.GetKeyDown(key)) return true;
#endif
#if ENABLE_INPUT_SYSTEM
            var kb = Keyboard.current;
            if (kb == null) return false;
            switch (key)
            {
                case "f1": return kb.f1Key.wasPressedThisFrame;
                case "f3": return kb.f3Key.wasPressedThisFrame;
                case "p": return kb.pKey.wasPressedThisFrame;
                case "k": return kb.kKey.wasPressedThisFrame;
                case "h": return kb.hKey.wasPressedThisFrame;
                case "m": return kb.mKey.wasPressedThisFrame;
                case "r": return kb.rKey.wasPressedThisFrame;
                case "escape": return kb.escapeKey.wasPressedThisFrame;
                case "c": return kb.cKey.wasPressedThisFrame;
                case "a": return kb.aKey.wasPressedThisFrame;
                case "t": return kb.tKey.wasPressedThisFrame;
                case "f": return kb.fKey.wasPressedThisFrame;
                case "space": return kb.spaceKey.wasPressedThisFrame;
                case "n": return kb.nKey.wasPressedThisFrame;
                case "b": return kb.bKey.wasPressedThisFrame;
            }
            return false;
#else
            return false;
#endif
        }

        void OnGUI()
        {
            float s = Screen.height / 1920f;
            GUI.matrix = Matrix4x4.Scale(new Vector3(s, s, 1));
            float vw = Screen.width / s;
            _st ??= new GUIStyle(GUI.skin.label) { fontSize = 26, richText = true };
            _big ??= new GUIStyle(GUI.skin.label) { fontSize = 30, fontStyle = FontStyle.Bold, richText = true };

            if (_cfg.showReachBand) DrawReachBand(vw);
            if (!_cfg.showHud) return;

            var r = _vis.Latest;
            string vis = _vis.Connected
                ? $"<color=#4CE0B3>conectada</color> · {_vis.NodeName} · {_vis.ResultsPerSec:0} res/s · RTT {_vis.RttMs:0} ms · modelo {r.pm:0} ms"
                : $"<color=#FF7A7A>sin datos</color> · nodo {(_vis.NodeEndpoint != null ? _vis.NodeEndpoint.ToString() : "buscando…")}";
            string pres = r != null && _vis.Connected
                ? $"presencia {(r.presence ? "<b>sí</b>" : "no")} · zona <b>{r.zone}</b> · {(r.dist_m > 0 ? r.dist_m.ToString("0.00") + " m" : "—")} · manos {r.HandCount}"
                : "presencia —";
            var lines = new[]
            {
                $"<b>MAGIC MIRROR · kiosco</b>   {1f / _dt:0} fps · {_dt * 1000f:0.0} ms (peor {_worstDt * 1000f:0} ms)",
                $"cámara {_feed.SourceName} · {_feed.Resolution} · rot {_cfg.cameraRotation * 90}° · espejo {(_cfg.mirror ? "sí" : "no")}",
                $"envío {_cfg.sendWidth}×{_cfg.sendHeight} @ {_cfg.sendFps}/s · {_snd.LastBytes / 1024f:0.0} KB · JPEG {_snd.EncodeMs:0.0} ms",
                $"visión {vis}",
                pres,
                $"perfil {_cfg.Profile.name} · GPU {SystemInfo.graphicsDeviceName} ({SystemInfo.graphicsDeviceType})",
                "<color=#9AA5AD>F1 HUD · F3 franja · P perfil · K esqueleto · H manos · M espejo · R rotar</color>",
                "<color=#9AA5AD>C compañero · A acariciar · T foto · F marco · N/B sesión</color>",
            };
            float h = 20 + lines.Length * 38;
            GUI.color = new Color(0, 0, 0, 0.6f);
            GUI.DrawTexture(new Rect(20, 20, vw - 40, h), _px);
            GUI.color = Color.white;
            for (int i = 0; i < lines.Length; i++)
                GUI.Label(new Rect(36, 28 + i * 38, vw - 70, 40), lines[i], i == 0 ? _big : _st);
        }

        void DrawReachBand(float vw)
        {
            var p = _cfg.Profile;
            float H = p.HeightCm;
            float top = Mathf.Clamp((H - (p.reachMaxCm - p.bottomEdgeCm)) / H * 1920f, 0, 1920);
            float bot = Mathf.Clamp((H - (p.reachMinCm - p.bottomEdgeCm)) / H * 1920f, 0, 1920);
            GUI.color = new Color(1f, 0.25f, 0.55f, 0.22f);
            GUI.DrawTexture(new Rect(0, top, vw, bot - top), _px);
            GUI.color = new Color(1f, 0.35f, 0.65f, 0.9f);
            GUI.DrawTexture(new Rect(0, top, vw, 3), _px);
            GUI.DrawTexture(new Rect(0, bot - 3, vw, 3), _px);
            GUI.color = Color.white;
            GUI.Label(new Rect(30, bot - 46, vw, 40),
                $"<b>franja de alcance {p.reachMinCm / 100f:0.0}–{p.reachMaxCm / 100f:0.0} m</b> · {p.name} (borde inferior a {p.bottomEdgeCm:0} cm) · y {top:0}–{bot:0} px", _st);
        }
    }
}
