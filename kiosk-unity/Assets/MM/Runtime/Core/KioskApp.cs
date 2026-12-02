using System;
using System.Collections;
using System.IO;
using UnityEngine;

namespace MM
{
    /// <summary>
    /// Arranque del kiosco. Crea los subsistemas y procesa argumentos de línea de comandos:
    ///   -mmImage &lt;ruta&gt;   usar una imagen fija como cámara
    ///   -mmNode &lt;ip&gt;      IP fija del nodo de visión
    ///   -mmProfile &lt;n&gt;    perfil de pantalla
    ///   -mmReach           mostrar franja de alcance
    ///   -mmShot &lt;ruta&gt;    captura de pantalla tras -mmShotDelay s (por defecto 8)
    ///   -mmDump &lt;ruta&gt;    guardar el primer JPEG enviado al nodo
    ///   -mmQuit            salir después de la captura
    /// </summary>
    public class KioskApp : MonoBehaviour
    {
        public static KioskConfig Config { get; private set; }
        public static VisionClient Vision { get; private set; }
        public static CameraFeed Feed { get; private set; }

        string _shotPath;
        float _shotDelay = 8f;
        bool _quitAfterShot;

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
            new GameObject("Skeleton").AddComponent<SkeletonOverlay>().Init(Config, Feed, Vision);
            gameObject.AddComponent<DebugHud>().Init(Config, Feed, Vision, sender);
            Vision.OnEvent += e => Debug.Log($"[MM] evento: {e}");
            Debug.Log($"[MM] kiosco listo · {SystemInfo.graphicsDeviceName} · {SystemInfo.graphicsDeviceType} · {Screen.width}×{Screen.height}");
        }

        void ParseArgs()
        {
            var a = Environment.GetCommandLineArgs();
            for (int i = 0; i < a.Length; i++)
            {
                string Next() => i + 1 < a.Length ? a[++i] : "";
                switch (a[i])
                {
                    case "-mmImage": Config.cameraSource = "image:" + Next(); break;
                    case "-mmNode": Config.nodeHost = Next(); break;
                    case "-mmProfile": int.TryParse(Next(), out Config.activeProfile); break;
                    case "-mmReach": Config.showReachBand = true; break;
                    case "-mmShot": _shotPath = Next(); break;
                    case "-mmShotDelay": float.TryParse(Next(), System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out _shotDelay); break;
                    case "-mmDump": FrameSender.DumpPath = Next(); break;
                    case "-mmQuit": _quitAfterShot = true; break;
                }
            }
        }

        IEnumerator Start()
        {
            if (string.IsNullOrEmpty(_shotPath)) yield break;
            yield return new WaitForSecondsRealtime(_shotDelay);
            ScreenCapture.CaptureScreenshot(_shotPath);
            Debug.Log($"[MM] captura: {_shotPath}");
            float t = Time.realtimeSinceStartup;
            while (!File.Exists(_shotPath) && Time.realtimeSinceStartup - t < 5f) yield return null;
            yield return new WaitForSecondsRealtime(0.5f);
            if (_quitAfterShot) Application.Quit();
        }
    }
}
