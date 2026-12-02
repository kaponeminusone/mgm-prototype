using System;
using System.IO;
using UnityEngine;

namespace MM
{
    [Serializable]
    public class ScreenProfile
    {
        public string name = "TV 75";
        public float diagonalIn = 75f;
        public float bottomEdgeCm = 30f;   // altura del borde inferior de la pantalla sobre el piso
        public float reachMinCm = 90f;     // franja de alcance cómodo
        public float reachMaxCm = 140f;

        public float HeightCm => diagonalIn * 0.87157f * 2.54f; // alto en vertical (16:9)
    }

    /// <summary>Configuración del kiosco. Se lee de kiosk.json junto al ejecutable o, si no existe, de StreamingAssets.</summary>
    [Serializable]
    public class KioskConfig
    {
        [Header("Cámara")]
        public string cameraSource = "webcam";   // "webcam", "webcam:<nombre>", "image:<ruta>"
        public int cameraWidth = 1280;
        public int cameraHeight = 720;
        public int cameraFps = 30;
        public int cameraRotation = 0;           // 0..3 = x90° horario para enderezar la imagen
        public bool mirror = true;
        public float cameraZoom = 1f;

        [Header("Nodo de visión")]
        public string nodeHost = "auto";         // "auto" = descubrimiento por difusión; o una IP
        public int sendWidth = 320;
        public int sendHeight = 568;
        public int sendFps = 20;
        public int jpegQuality = 70;
        public bool requestHands = true;

        [Header("Pantalla")]
        public int targetFps = 30;
        public int activeProfile = 0;
        public ScreenProfile[] profiles =
        {
            new ScreenProfile(),
            new ScreenProfile { name = "Proto 15.6", diagonalIn = 15.6f, bottomEdgeCm = 103f },
            new ScreenProfile { name = "TV 55", diagonalIn = 55f, bottomEdgeCm = 50f },
        };

        [Header("Depuración")]
        public bool showHud = true;
        public bool showReachBand = false;
        public bool showSkeleton = true;
        public int attractScene = -1;            // escena de bienvenida fija (0 arrecife, 1 teatrino, 2 jardín, 3 balcones); -1 = rotar

        public ScreenProfile Profile => profiles[Mathf.Clamp(activeProfile, 0, profiles.Length - 1)];

        public static string ExternalPath => Path.Combine(Path.GetDirectoryName(Application.dataPath) ?? ".", "kiosk.json");
        public static string BundledPath => Path.Combine(Application.streamingAssetsPath, "kiosk.json");

        public static KioskConfig Load()
        {
            foreach (var p in new[] { ExternalPath, BundledPath })
            {
                if (!File.Exists(p)) continue;
                try
                {
                    var c = JsonUtility.FromJson<KioskConfig>(File.ReadAllText(p));
                    Debug.Log($"[MM] config: {p}");
                    return c;
                }
                catch (Exception e)
                {
                    Debug.LogWarning($"[MM] config inválida {p}: {e.Message}");
                }
            }
            Debug.Log("[MM] config por defecto");
            return new KioskConfig();
        }

        public string ToJson() => JsonUtility.ToJson(this, true);
    }
}
