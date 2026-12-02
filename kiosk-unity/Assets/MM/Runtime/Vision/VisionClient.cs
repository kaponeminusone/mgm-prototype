using System;
using System.Diagnostics;
using System.Net;
using System.Net.Sockets;
using System.Text;
using System.Threading;
using UnityEngine;
using Debug = UnityEngine.Debug;

namespace MM
{
    [Serializable]
    public class VisionResult
    {
        public string t;
        public int f;          // número de cuadro del kiosco
        public long tc;        // marca de tiempo del kiosco al enviar (ms)
        public float pm;       // ms de modelo en el nodo
        public int w, h;
        public bool presence;
        public string zone;    // none | near | mid | pose | far
        public float dist_m;
        public float[] pose;   // 33 × (x, y, z, visibilidad), normalizados a la imagen enviada
        public float[] hands;  // n × 21 × (x, y, z)
        public string[] handedness;
        public string[] ev;

        public bool HasPose => presence && pose != null && pose.Length >= 132;
        public Vector2 P(int i) => new Vector2(pose[i * 4], pose[i * 4 + 1]);
        public float Vis(int i) => pose[i * 4 + 3];
        public int HandCount => hands == null ? 0 : hands.Length / 63;
        public Vector2 H(int hand, int i) => new Vector2(hands[hand * 63 + i * 3], hands[hand * 63 + i * 3 + 1]);
    }

    [Serializable]
    class HelloMsg { public string t; public string node; public int port; }

    /// <summary>Recibe resultados del nodo (UDP 47802) y descubre el nodo por difusión (UDP 47800).</summary>
    public class VisionClient : MonoBehaviour
    {
        public const int PortHello = 47800, PortFrames = 47801, PortResults = 47802, PortOperator = 47803;
        public static long NowMs => (long)(Stopwatch.GetTimestamp() * 1000.0 / Stopwatch.Frequency);

        public IPEndPoint NodeEndpoint { get; private set; }
        public string NodeName { get; private set; } = "";
        public VisionResult Latest { get; private set; }
        public bool Connected => Latest != null && Time.unscaledTime - _lastRx < 1f;
        public float RttMs { get; private set; }
        public float ResultsPerSec { get; private set; }
        public event Action<string> OnEvent;

        KioskConfig _cfg;
        UdpClient _rx, _hello, _op;
        readonly System.Collections.Generic.Queue<string> _ops = new System.Collections.Generic.Queue<string>();
        volatile bool _run;
        readonly object _lock = new object();
        VisionResult _pending;
        string _helloIp, _helloName;
        int _helloPort;
        float _lastRx = -10f, _rateT;
        int _count;

        public void Init(KioskConfig cfg)
        {
            _cfg = cfg;
            if (cfg.nodeHost != "auto" && IPAddress.TryParse(cfg.nodeHost, out var ip))
                NodeEndpoint = new IPEndPoint(ip, PortFrames);
            _run = true;
            _rx = Bind(PortResults);
            _hello = Bind(PortHello);
            new Thread(() => Loop(_rx, OnResult)) { IsBackground = true, Name = "mm-vision-rx" }.Start();
            new Thread(() => Loop(_hello, OnHello)) { IsBackground = true, Name = "mm-vision-hello" }.Start();
            _op = Bind(PortOperator);
            new Thread(() => Loop(_op, OnOp)) { IsBackground = true, Name = "mm-operator" }.Start();
        }

        /// <summary>
        /// Envía al nodo desde el socket del saludo (puerto 47800). Si hay NAT entre ambos (p. ej. un módem USB),
        /// el NAT solo deja pasar lo que vuelve al puerto al que el nodo escribió, así que los cuadros deben salir de aquí.
        /// </summary>
        public void SendToNode(byte[] pkt, IPEndPoint ep)
        {
            try { _hello?.Send(pkt, pkt.Length, ep); }
            catch (Exception e) { Debug.LogWarning($"[MM] envío al nodo falló: {e.Message}"); }
        }

        static UdpClient Bind(int port)
        {
            var u = new UdpClient();
            u.Client.SetSocketOption(SocketOptionLevel.Socket, SocketOptionName.ReuseAddress, true);
            u.Client.Bind(new IPEndPoint(IPAddress.Any, port));
            return u;
        }

        void Loop(UdpClient u, Action<byte[], IPEndPoint> handler)
        {
            var ep = new IPEndPoint(IPAddress.Any, 0);
            while (_run)
            {
                try { handler(u.Receive(ref ep), ep); }
                catch (ObjectDisposedException) { break; }
                catch (SocketException) { if (!_run) break; }
                catch (Exception e) { Debug.LogWarning($"[MM] visión: {e.Message}"); }
            }
        }

        void OnResult(byte[] data, IPEndPoint ep)
        {
            var r = JsonUtility.FromJson<VisionResult>(Encoding.UTF8.GetString(data));
            if (r == null || r.t != "vis") return;
            lock (_lock) { if (_pending == null || r.f >= _pending.f) _pending = r; }
        }

        void OnHello(byte[] data, IPEndPoint ep)
        {
            var s = Encoding.UTF8.GetString(data);
            if (!s.Contains("\"hello\"")) return;
            var h = JsonUtility.FromJson<HelloMsg>(s);
            // se responde al puerto de origen del saludo: sin NAT es 47801; con NAT es el que asignó el NAT
            lock (_lock) { _helloIp = ep.Address.ToString(); _helloPort = ep.Port > 0 ? ep.Port : (h != null && h.port > 0 ? h.port : PortFrames); _helloName = h?.node; }
        }

        void Update()
        {
            DrainOps();
            VisionResult r; string hip, hname; int hport;
            lock (_lock) { r = _pending; _pending = null; hip = _helloIp; hname = _helloName; hport = _helloPort; }

            if (_cfg.nodeHost == "auto")
            {
                bool stale = Time.unscaledTime - _lastRx > 2f;
                bool loop = NodeEndpoint != null && IPAddress.IsLoopback(NodeEndpoint.Address);
                bool differs = NodeEndpoint == null || NodeEndpoint.Address.ToString() != hip || NodeEndpoint.Port != hport;
                if (hip != null && differs && (NodeEndpoint == null || loop || stale))
                {
                    NodeEndpoint = new IPEndPoint(IPAddress.Parse(hip), hport);
                    NodeName = hname ?? hip;
                    Debug.Log($"[MM] nodo de visión: {NodeName} ({hip}:{hport})");
                }
                if (NodeEndpoint == null && Time.unscaledTime > 3f)
                    NodeEndpoint = new IPEndPoint(IPAddress.Loopback, PortFrames);
            }

            if (r != null && (Latest == null || r.f > Latest.f || r.f + 1000 < Latest.f))
            {
                float rtt = NowMs - r.tc;
                RttMs = RttMs <= 0 ? rtt : Mathf.Lerp(RttMs, rtt, 0.2f);
                Latest = r;
                _lastRx = Time.unscaledTime;
                _count++;
                if (r.ev != null) foreach (var e in r.ev) OnEvent?.Invoke(e);
            }
            if (Time.unscaledTime - _rateT >= 1f)
            {
                ResultsPerSec = _count / (Time.unscaledTime - _rateT);
                _count = 0;
                _rateT = Time.unscaledTime;
            }
        }

        [Serializable] class OpMsg { public string t; public string cmd; }

        void OnOp(byte[] data, IPEndPoint ep)
        {
            var m = JsonUtility.FromJson<OpMsg>(Encoding.UTF8.GetString(data));
            if (m == null || string.IsNullOrEmpty(m.cmd)) return;
            lock (_ops) _ops.Enqueue(m.cmd);
        }

        void DrainOps()
        {
            while (true)
            {
                string cmd;
                lock (_ops) { if (_ops.Count == 0) break; cmd = _ops.Dequeue(); }
                Debug.Log($"[MM] operador: {cmd}");
                OnEvent?.Invoke(cmd.StartsWith("ev.") ? cmd.Substring(3) : "op." + cmd);
            }
        }

        void OnDestroy()
        {
            _run = false;
            _rx?.Close();
            _hello?.Close();
            _op?.Close();
        }
    }
}
