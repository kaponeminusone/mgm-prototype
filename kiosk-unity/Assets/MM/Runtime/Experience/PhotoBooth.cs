using System;
using System.Collections;
using System.IO;
using UnityEngine;

namespace MM
{
    /// <summary>Cuenta regresiva 3-2-1, destello y captura. El compañero posa durante la cuenta.</summary>
    public class PhotoBooth : MonoBehaviour
    {
        public bool Running { get; private set; }
        public static string LastPhoto;
        public event Action<string> OnPhoto;
        /// <summary>Si la iguana entra a posar en la foto (solo en "Fiesta del Caribe").</summary>
        public bool WithCompanion { get; set; } = true;
        /// <summary>Obturador de pétalos (F2): si está, reemplaza el destello blanco.</summary>
        public PetalShutter Shutter { get; set; }

        Companion _companion;
        int _count;
        float _flash, _numT;
        GUIStyle _num;

        public void Init(Companion companion) { _companion = companion; }

        public void StartCountdown()
        {
            if (!Running) StartCoroutine(Run());
        }

        IEnumerator Run()
        {
            Running = true;
            if (WithCompanion && !_companion.Visible) _companion.Summon();
            _companion.Posing = true;
            for (_count = 3; _count >= 1; _count--)
            {
                _numT = 0;
                yield return new WaitForSecondsRealtime(1f);
            }
            _count = 0;
            var dir = Path.Combine(Application.persistentDataPath, "fotos");
            Directory.CreateDirectory(dir);
            LastPhoto = Path.Combine(dir, $"foto_{DateTime.Now:yyyyMMdd_HHmmss}.png");
            yield return new WaitForEndOfFrame();
            ScreenCapture.CaptureScreenshot(LastPhoto);
            Debug.Log($"[MM] foto: {LastPhoto}");
            if (Shutter != null) Shutter.Snap(); else _flash = 1f;   // la captura ya se pidió: los pétalos no salen en la foto
            float w0 = Time.realtimeSinceStartup;
            while (!File.Exists(LastPhoto) && Time.realtimeSinceStartup - w0 < 3f) yield return null;
            yield return new WaitForSecondsRealtime(1.2f);
            while (Shutter != null && Shutter.Busy) yield return null;   // que se vea completa la apertura y la miniatura
            OnPhoto?.Invoke(LastPhoto);
            _companion.Posing = false;
            Running = false;
        }

        void Update()
        {
            _flash = Mathf.MoveTowards(_flash, 0, Time.unscaledDeltaTime * 2.5f);
            _numT += Time.unscaledDeltaTime;
        }

        void OnGUI()
        {
            float s = Screen.height / 1920f;
            GUI.matrix = Matrix4x4.Scale(new Vector3(s, s, 1));
            float vw = Screen.width / s;
            if (Running && _count > 0)
            {
                _num ??= new GUIStyle(GUI.skin.label) { fontSize = 300, fontStyle = FontStyle.Bold, alignment = TextAnchor.MiddleCenter };
                float pulse = 1.25f - Mathf.Clamp01(_numT * 3f) * 0.25f;
                var m = GUI.matrix;
                GUIUtility.ScaleAroundPivot(new Vector2(pulse, pulse), new Vector2(vw / 2, 430));
                GUI.color = new Color(0, 0, 0, 0.35f);
                GUI.Label(new Rect(8, 230, vw, 400), _count.ToString(), _num);
                GUI.color = Color.white;
                GUI.Label(new Rect(0, 220, vw, 400), _count.ToString(), _num);
                GUI.matrix = m;
            }
            if (_flash > 0)
            {
                GUI.color = new Color(1, 1, 1, _flash);
                GUI.DrawTexture(new Rect(0, 0, vw, 1920), Texture2D.whiteTexture);
                GUI.color = Color.white;
            }
        }
    }
}
