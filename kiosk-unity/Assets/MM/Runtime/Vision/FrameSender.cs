using System;
using System.Diagnostics;
using System.IO;
using System.Net;
using System.Net.Sockets;
using System.Threading.Tasks;
using UnityEngine;
using UnityEngine.Experimental.Rendering;
using UnityEngine.Rendering;
using Debug = UnityEngine.Debug;

namespace MM
{
    /// <summary>Reduce la imagen en GPU, la comprime a JPEG en otro hilo y la envÃ­a al nodo por UDP (gana el mÃ¡s reciente).</summary>
    public class FrameSender : MonoBehaviour
    {
        public int Sent { get; private set; }
        public int LastBytes { get; private set; }
        public float EncodeMs { get; private set; }
        public static string DumpPath; // si no es null, guarda el prÃ³ximo JPEG ahÃ­ (depuraciÃ³n)

        KioskConfig _cfg;
        CameraFeed _feed;
        VisionClient _vision;
        Material _mat;
        RenderTexture _rt;
        Texture2D _cpuTex;
        UdpClient _udp;
        int _inFlight;
        float _next;
        uint _frame;
        int _quality;

        public void Init(KioskConfig cfg, CameraFeed feed, VisionClient vision)
        {
            _cfg = cfg;
            _feed = feed;
            _vision = vision;
            _quality = cfg.jpegQuality;
            _mat = new Material(Shader.Find("MM/CameraFeed"));
            _udp = new UdpClient();
            Resize();
        }

        void Resize()
        {
            if (_rt != null) _rt.Release();
            _rt = new RenderTexture(_cfg.sendWidth, _cfg.sendHeight, 0, RenderTextureFormat.ARGB32) { name = "mm-send" };
            _rt.Create();
        }

        void Update()
        {
            if (_inFlight >= 2 || !_feed.HasFrame || Time.unscaledTime < _next) return;
            var ep = _vision.NodeEndpoint;
            if (ep == null) return;
            if (_rt.width != _cfg.sendWidth || _rt.height != _cfg.sendHeight) Resize();
            _next = Time.unscaledTime + 1f / Mathf.Max(1, _cfg.sendFps);

            // Misma vista que la pantalla, sin espejo. En OpenGL la lectura llega de abajo hacia arriba: se voltea.
            _feed.ApplyParams(_mat, false, !SystemInfo.graphicsUVStartsAtTop, (float)_rt.width / _rt.height);
            Graphics.Blit(_feed.Source, _rt, _mat);
            System.Threading.Interlocked.Increment(ref _inFlight);
            uint id = ++_frame;
            long t = VisionClient.NowMs;
            if (SystemInfo.supportsAsyncGPUReadback)
            {
                AsyncGPUReadback.Request(_rt, 0, TextureFormat.RGBA32, req =>
                {
                    if (req.hasError) { System.Threading.Interlocked.Decrement(ref _inFlight); return; }
                    Encode(req.GetData<byte>().ToArray(), id, t, ep);
                });
            }
            else
            {
                if (_cpuTex == null || _cpuTex.width != _rt.width || _cpuTex.height != _rt.height)
                    _cpuTex = new Texture2D(_rt.width, _rt.height, TextureFormat.RGBA32, false);
                var prev = RenderTexture.active;
                RenderTexture.active = _rt;
                _cpuTex.ReadPixels(new Rect(0, 0, _rt.width, _rt.height), 0, 0, false);
                RenderTexture.active = prev;
                Encode(_cpuTex.GetRawTextureData(), id, t, ep);
            }
        }

        void Encode(byte[] rgba, uint id, long t, IPEndPoint ep)
        {
            int w = _rt.width, h = _rt.height, q = _quality;
            byte flags = (byte)(_cfg.requestHands ? 1 : 0);
            Task.Run(() =>
            {
                try
                {
                    var sw = Stopwatch.StartNew();
                    var jpg = ImageConversion.EncodeArrayToJPG(rgba, GraphicsFormat.R8G8B8A8_UNorm, (uint)w, (uint)h, 0, q);
                    EncodeMs = (float)sw.Elapsed.TotalMilliseconds;
                    if (jpg.Length > 64000) { _quality = Math.Max(30, _quality - 10); return; }
                    using var ms = new MemoryStream(22 + jpg.Length);
                    using var bw = new BinaryWriter(ms);
                    bw.Write((byte)'M'); bw.Write((byte)'M'); bw.Write((byte)'F'); bw.Write((byte)'1');
                    bw.Write(id); bw.Write((ulong)t); bw.Write((ushort)w); bw.Write((ushort)h);
                    bw.Write((byte)0); bw.Write(flags); bw.Write(jpg);
                    var pkt = ms.ToArray();
                    _udp.Send(pkt, pkt.Length, ep);
                    LastBytes = jpg.Length;
                    Sent++;
                    if (DumpPath != null) { File.WriteAllBytes(DumpPath, jpg); DumpPath = null; }
                }
                catch (Exception e) { Debug.LogWarning($"[MM] envÃ­o: {e.Message}"); }
                finally { System.Threading.Interlocked.Decrement(ref _inFlight); }
            });
        }

        void OnDestroy()
        {
            _udp?.Close();
            if (_rt != null) _rt.Release();
        }
    }
}
