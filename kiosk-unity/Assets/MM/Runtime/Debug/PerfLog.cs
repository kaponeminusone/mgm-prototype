using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Profiling;

namespace MM
{
    /// <summary>
    /// Escribe en el log una línea de rendimiento cada N segundos (-mmStats N), para medir por SSH sin mirar la pantalla:
    /// fps medio, percentil 95 y peor cuadro, memoria, estado de la sesión y de la visión.
    /// </summary>
    public class PerfLog : MonoBehaviour
    {
        float _every, _t;
        VisionClient _vis;
        SessionFlow _session;
        readonly List<float> _dts = new List<float>(512);

        public void Init(float everySeconds, VisionClient vis, SessionFlow session)
        {
            _every = Mathf.Max(1f, everySeconds);
            _vis = vis;
            _session = session;
            Debug.Log($"[MM] stats cada {_every:0} s · {SystemInfo.graphicsDeviceName} · {SystemInfo.graphicsDeviceType} · " +
                      $"{SystemInfo.processorType} · {SystemInfo.systemMemorySize} MB · {Screen.width}×{Screen.height} · objetivo {Application.targetFrameRate} fps");
        }

        void Update()
        {
            float dt = Time.unscaledDeltaTime;
            _dts.Add(dt);
            _t += dt;
            if (_t < _every) return;

            float sum = 0, worst = 0;
            foreach (var d in _dts) { sum += d; worst = Mathf.Max(worst, d); }
            _dts.Sort();
            float p95 = _dts[Mathf.Clamp((int)(_dts.Count * 0.95f), 0, _dts.Count - 1)];
            float fps = _dts.Count / sum;
            long mono = Profiler.GetMonoUsedSizeLong() / (1024 * 1024);
            long total = Profiler.GetTotalAllocatedMemoryLong() / (1024 * 1024);
            string vis = _vis != null && _vis.Connected ? $"visión ok rtt {_vis.RttMs:0} ms" : "visión no";
            string st = _session != null ? $"{_session.State}/{_session.Experience}" : "-";
            Debug.Log($"[MM] stats fps {fps:0.0} · p95 {p95 * 1000f:0} ms · peor {worst * 1000f:0} ms · mem {total} MB (mono {mono}) · {st} · {vis}");
            _dts.Clear();
            _t = 0;
        }
    }
}
