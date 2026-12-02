using System;
using System.IO;
using System.Net;
using System.Net.Sockets;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading;
using UnityEngine;

namespace MM
{
    /// <summary>
    /// Servidor de fotos en el propio kiosco (HTTP, puerto 8095) para que el QR sea real: el celular, en la misma red,
    /// abre /p/&lt;foto&gt; (página con la foto, botón de descargar y de compartir) o /f/&lt;foto&gt; (la imagen).
    /// Solo sirve archivos foto_*.png de la carpeta de fotos; borra los de más de 24 h al iniciar.
    /// </summary>
    public class PhotoServer : MonoBehaviour
    {
        public const int Port = 8095;
        public static PhotoServer Instance { get; private set; }
        public string BaseUrl { get; private set; }
        public bool Running { get; private set; }

        static readonly Regex Valid = new Regex(@"^foto_[0-9_]+\.png$");
        HttpListener _http;
        Thread _thread;
        string _dir;

        void Awake()
        {
            Instance = this;
            _dir = Path.Combine(Application.persistentDataPath, "fotos");
            Directory.CreateDirectory(_dir);
            Cleanup();
            BaseUrl = $"http://{LocalIp()}:{Port}";
            foreach (var prefix in new[] { $"http://*:{Port}/", $"http://+:{Port}/", $"http://localhost:{Port}/" })
            {
                try
                {
                    _http = new HttpListener();
                    _http.Prefixes.Add(prefix);
                    _http.Start();
                    Running = true;
                    Debug.Log($"[MM] servidor de fotos en {BaseUrl} ({prefix})");
                    break;
                }
                catch (Exception e) { Debug.LogWarning($"[MM] servidor de fotos: no pude abrir {prefix}: {e.Message}"); _http = null; }
            }
            if (!Running) return;
            _thread = new Thread(Loop) { IsBackground = true, Name = "mm-fotos" };
            _thread.Start();
        }

        /// <summary>URL de la página de descarga para una foto guardada.</summary>
        public string UrlFor(string photoPath) => $"{BaseUrl}/p/{Path.GetFileName(photoPath)}";

        void Cleanup()
        {
            try
            {
                foreach (var f in Directory.GetFiles(_dir, "foto_*.png"))
                    if ((DateTime.Now - File.GetCreationTime(f)).TotalHours > 24) File.Delete(f);
            }
            catch (Exception e) { Debug.LogWarning($"[MM] limpieza de fotos: {e.Message}"); }
        }

        static string LocalIp()
        {
            try
            {
                using var s = new Socket(AddressFamily.InterNetwork, SocketType.Dgram, ProtocolType.Udp);
                s.Connect("8.8.8.8", 53);
                return ((IPEndPoint)s.LocalEndPoint).Address.ToString();
            }
            catch { return "127.0.0.1"; }
        }

        void Loop()
        {
            while (_http != null && _http.IsListening)
            {
                HttpListenerContext ctx;
                try { ctx = _http.GetContext(); }
                catch { break; }
                try { Handle(ctx); }
                catch (Exception e) { Debug.LogWarning($"[MM] servidor de fotos: {e.Message}"); }
                finally { try { ctx.Response.OutputStream.Close(); } catch { } }
            }
        }

        void Handle(HttpListenerContext ctx)
        {
            var path = ctx.Request.Url.AbsolutePath;
            var res = ctx.Response;
            string name = path.Length > 3 ? Uri.UnescapeDataString(path.Substring(3)) : "";
            string file = Path.Combine(_dir, name);
            if (path.StartsWith("/f/") && Valid.IsMatch(name) && File.Exists(file))
            {
                var bytes = File.ReadAllBytes(file);
                res.ContentType = "image/png";
                res.AddHeader("Content-Disposition", $"inline; filename=\"espejo-magico-{name}\"");
                res.ContentLength64 = bytes.Length;
                res.OutputStream.Write(bytes, 0, bytes.Length);
                return;
            }
            if (path.StartsWith("/p/") && Valid.IsMatch(name) && File.Exists(file))
            {
                var html = Page(name);
                var bytes = Encoding.UTF8.GetBytes(html);
                res.ContentType = "text/html; charset=utf-8";
                res.ContentLength64 = bytes.Length;
                res.OutputStream.Write(bytes, 0, bytes.Length);
                return;
            }
            res.StatusCode = 404;
            var nf = Encoding.UTF8.GetBytes("No encontrada (las fotos se borran a las 24 h).");
            res.OutputStream.Write(nf, 0, nf.Length);
        }

        static string Page(string name) => @"<!doctype html><html lang=""es""><head><meta charset=""utf-8""><meta name=""viewport"" content=""width=device-width,initial-scale=1"">
<title>Tu foto · Espejo Mágico</title><style>
body{margin:0;background:#FFF5EC;font:16px/1.4 system-ui,sans-serif;color:#2C3442;display:flex;flex-direction:column;align-items:center;padding:18px}
.card{background:#FFFDF8;border-radius:14px;padding:14px;box-shadow:0 2px 2px rgba(86,56,36,.18),0 12px 24px -8px rgba(86,56,36,.3);max-width:440px;width:100%;box-sizing:border-box}
.h{display:flex;align-items:center;gap:10px;margin-bottom:10px}.av{width:40px;height:40px;border-radius:50%;background:#F5A99F;border:3px solid #fff}
b{font-weight:700}img{width:100%;border-radius:8px;display:block}.row{display:flex;gap:10px;margin-top:14px}
a,button{flex:1;text-align:center;padding:14px;border-radius:999px;border:0;font:700 16px system-ui;color:#2C3442;text-decoration:none;background:#CDEED8}
button{background:#F6D7E0}small{opacity:.6;margin-top:12px;text-align:center}</style></head><body>
<div class=""card""><div class=""h""><div class=""av""></div><div><b>espejomagico</b><br><span style=""opacity:.7"">Cartagena de Indias</span></div></div>
<img src=""/f/" + name + @""" alt=""Tu foto en el Espejo Mágico"">
<div class=""row""><a href=""/f/" + name + @""" download=""espejo-magico.png"">Descargar</a><button id=""sh"">Compartir</button></div></div>
<small>#EspejoMágico #Cartagena · la foto se borra en 24 horas</small>
<script>
document.getElementById('sh').onclick=async()=>{try{const r=await fetch('/f/" + name + @"');const b=await r.blob();const f=new File([b],'espejo-magico.png',{type:'image/png'});
if(navigator.canShare&&navigator.canShare({files:[f]}))await navigator.share({files:[f],title:'Espejo Mágico',text:'#EspejoMágico #Cartagena'});else location.href='/f/" + name + @"';}catch(e){}};
</script></body></html>";

        void OnDestroy()
        {
            try { _http?.Stop(); _http?.Close(); } catch { }
            _http = null;
        }
    }
}
