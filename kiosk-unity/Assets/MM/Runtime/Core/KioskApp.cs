using System;
using System.Collections;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using UnityEngine;

namespace MM
{
    /// <summary>
    /// Arranque del kiosco. Crea los subsistemas y procesa argumentos de línea de comandos:
    ///   -mmImage &lt;ruta&gt;      usar una imagen fija como cámara
    ///   -mmNode &lt;ip&gt;         IP fija del nodo de visión
    ///   -mmProfile &lt;n&gt;       perfil de pantalla
    ///   -mmReach / -mmNoHud / -mmNoSkeleton / -mmNoFrame
    ///   -mmShot &lt;ruta&gt; [-mmShotDelay s]   una captura
    ///   -mmShots "t:ruta;t:ruta"           varias capturas
    ///   -mmAt "t:accion;..."               acciones programadas: summon, pet, photo, dismiss
    ///                                      y órdenes de sesión (next, go.Live, exp.Story, exp.Outfit…)
    ///   -mmDump &lt;ruta&gt;       guardar el primer JPEG enviado al nodo
    ///   -mmQuit               salir después de la última captura
    ///   -mmStats &lt;s&gt;          línea de rendimiento en el log cada s segundos
    /// </summary>
    public class KioskApp : MonoBehaviour
    {
        public static KioskConfig Config { get; private set; }
        public static VisionClient Vision { get; private set; }
        public static CameraFeed Feed { get; private set; }

        CartagenaFrame _frame;
        Companion _companion;
        PhotoBooth _photo;
        SessionFlow _session;
        readonly List<(float t, string path)> _shots = new List<(float, string)>();
        readonly List<(float t, string action)> _actions = new List<(float, string)>();
        bool _quitAfterShot, _noFrame, _hideFeed;
        float _statsEvery;
        bool _inputDebug;

        void Awake()
        {
            Config = KioskConfig.Load();
            ParseArgs();
            Application.targetFrameRate = Config.targetFps;
            QualitySettings.vSyncCount = 0;
            Application.runInBackground = true;

            var cam = Camera.main;
            if (cam == null) cam = new GameObject("Main Camera") { tag = "MainCamera" }.AddComponent<Camera>();
            cam.orthographic = true;
            cam.orthographicSize = 9.6f;
            cam.transform.SetPositionAndRotation(new Vector3(0, 0, -10), Quaternion.identity);
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = Color.black;
            cam.nearClipPlane = 0.01f;
            cam.farClipPlane = 100f;

            Vision = gameObject.AddComponent<VisionClient>();
            Vision.Init(Config);
            Feed = new GameObject("CameraFeed").AddComponent<CameraFeed>();
            Feed.Init(Config, cam);
            var sender = gameObject.AddComponent<FrameSender>();
            sender.Init(Config, Feed, Vision);
            var sk = new GameObject("Skeleton").AddComponent<SkeletonOverlay>();
            sk.Init(Config, Feed, Vision);
            _frame = new GameObject("CartagenaFrame").AddComponent<CartagenaFrame>();
            _frame.Init(Config, Vision, sk);
            if (_noFrame) _frame.SetVisible(false);
            _companion = new GameObject("Companion").AddComponent<Companion>();
            _companion.Init(Config, Vision, sk, _frame, Feed);
            _photo = gameObject.AddComponent<PhotoBooth>();
            _photo.Init(_companion);
            var hat = new GameObject("Vueltiao").AddComponent<VueltiaoHat>();
            hat.Init(Config, Vision, sk, _frame);
            var story = new GameObject("Story").AddComponent<StoryDirector>();
            story.Init(_frame, _companion, hat, Vision, sk);
            var garment = new GameObject("Garment").AddComponent<Garment>();
            garment.Init(Vision, sk, _frame);
            var portal = new GameObject("PaperPortal").AddComponent<PaperPortal>();
            portal.Init(Config, Feed, Vision);
            var book = new GameObject("PopupBook").AddComponent<PopupBook>();
            book.Init(cam);
            var scenes = new AttractScene[]
            {
                new GameObject("Scene-Reef").AddComponent<ReefScene>(), new GameObject("Scene-Theater").AddComponent<TheaterScene>(),
                new GameObject("Scene-Garden").AddComponent<GardenScene>(), new GameObject("Scene-Balcony").AddComponent<BalconyScene>(),
            };
            foreach (var sc in scenes) sc.Init(Config, Feed, Vision, sk, _frame);
            gameObject.AddComponent<PhotoServer>();
            _session = new GameObject("Session").AddComponent<SessionFlow>();
            _session.Init(Config, Vision, _companion, _photo, _frame, story, garment, portal, book, hat, scenes);
            if (_noFrame) _session.SetFrameAllowed(false);
            if (_hideFeed) Feed.SetFeedVisible(false);
            _session.Skeleton = sk;
            gameObject.AddComponent<DebugHud>().Init(Config, Feed, Vision, sender);
            if (_statsEvery > 0) gameObject.AddComponent<PerfLog>().Init(_statsEvery, Vision, _session);
            if (_inputDebug) { gameObject.AddComponent<InputProbe>(); SessionFlow.InputDebug = true; }
            Vision.OnEvent += e => Debug.Log($"[MM] evento: {e}");
            Debug.Log($"[MM] kiosco listo · {SystemInfo.graphicsDeviceName} · {SystemInfo.graphicsDeviceType} · {Screen.width}×{Screen.height}");
        }

        void Update()
        {
            if (DebugHud.Pressed("c")) _companion.Toggle();
            if (DebugHud.Pressed("a")) _companion.Pet();
            if (DebugHud.Pressed("t") || DebugHud.Pressed("space")) _photo.StartCountdown();
            if (DebugHud.Pressed("f")) _frame.SetVisible(!_frame.Visible);
        }

        void Do(string action)
        {
            Debug.Log($"[MM] acción programada: {action}");
            switch (action)
            {
                case "summon": _companion.Summon(); break;
                case "dismiss": _companion.Dismiss(); break;
                case "pet": _companion.Pet(); break;
                case "photo": _photo.StartCountdown(); break;
                default: _session.Operator(action); break;
            }
        }

        void ParseArgs()
        {
            var a = Environment.GetCommandLineArgs();
            float shotDelay = 8f;
            string shot = null;
            for (int i = 0; i < a.Length; i++)
            {
                string Next() => i + 1 < a.Length ? a[++i] : "";
                switch (a[i])
                {
                    case "-mmImage": Config.cameraSource = "image:" + Next(); break;
                    case "-mmNode": Config.nodeHost = Next(); break;
                    case "-mmProfile": int.TryParse(Next(), out Config.activeProfile); break;
                    case "-mmReach": Config.showReachBand = true; break;
                    case "-mmNoHud": Config.showHud = false; break;
                    case "-mmNoSkeleton": Config.showSkeleton = false; break;
                    case "-mmNoFrame": _noFrame = true; break;
                    case "-mmHideFeed": _hideFeed = true; break;
                    case "-mmShot": shot = Next(); break;
                    case "-mmShotDelay": float.TryParse(Next(), NumberStyles.Float, CultureInfo.InvariantCulture, out shotDelay); break;
                    case "-mmShots": ParseList(Next(), _shots); break;
                    case "-mmAt": ParseList(Next(), _actions); break;
                    case "-mmDump": FrameSender.DumpPath = Next(); break;
                    case "-mmQuit": _quitAfterShot = true; break;
                    case "-mmInputDebug": _inputDebug = true; break;
                    case "-mmStats": float.TryParse(Next(), NumberStyles.Float, CultureInfo.InvariantCulture, out _statsEvery); break;
                }
            }
            if (shot != null) _shots.Add((shotDelay, shot));
        }

        static void ParseList(string s, List<(float, string)> list)
        {
            foreach (var item in s.Split(';'))
            {
                int k = item.IndexOf(':');
                if (k <= 0) continue;
                if (float.TryParse(item.Substring(0, k), NumberStyles.Float, CultureInfo.InvariantCulture, out var t))
                    list.Add((t, item.Substring(k + 1)));
            }
            list.Sort((x, y) => x.Item1.CompareTo(y.Item1));
        }

        IEnumerator Start()
        {
            foreach (var (t, act) in _actions) StartCoroutine(At(t, () => Do(act)));
            if (_shots.Count == 0) yield break;
            float start = Time.realtimeSinceStartup;
            foreach (var (t, path) in _shots)
            {
                while (Time.realtimeSinceStartup - start < t) yield return null;
                ScreenCapture.CaptureScreenshot(path);
                Debug.Log($"[MM] captura: {path}");
                float w = Time.realtimeSinceStartup;
                while (!File.Exists(path) && Time.realtimeSinceStartup - w < 5f) yield return null;
            }
            yield return new WaitForSecondsRealtime(0.5f);
            if (_quitAfterShot) Application.Quit();
        }

        static IEnumerator At(float t, Action a)
        {
            yield return new WaitForSecondsRealtime(t);
            a();
        }
    }
}
