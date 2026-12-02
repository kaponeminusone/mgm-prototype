"""Panel “Mago de Oz”: página web (puerto 8090) que envía órdenes al kiosco por UDP 47803.

Se abre desde cualquier navegador de la red, incluido el celular: http://<ip-del-nodo>:8090
"""
import json
import socket
import threading
import time
from http.server import BaseHTTPRequestHandler, ThreadingHTTPServer
from urllib.parse import parse_qs, urlparse

PORT_HTTP = 8090
PORT_OPERATOR = 47803

PAGE = """<!doctype html><html lang="es"><head><meta charset="utf-8">
<meta name="viewport" content="width=device-width,initial-scale=1"><title>Mago de Oz · Magic Mirror</title>
<style>
body{margin:0;font:16px system-ui,sans-serif;background:#10161b;color:#e6edf2}
.w{max-width:560px;margin:0 auto;padding:18px}
h1{font-size:20px;margin:0 0 4px} p{color:#93a1ab;margin:0 0 14px;font-size:13px}
h2{font-size:12px;letter-spacing:.12em;text-transform:uppercase;color:#93a1ab;margin:18px 0 8px}
.g{display:grid;grid-template-columns:repeat(3,1fr);gap:8px}
button{padding:16px 6px;border:0;border-radius:12px;font:600 15px system-ui;color:#fff;background:#2a3640}
button:active{transform:scale(.97)} .m{background:#d6246e} .t{background:#1fa6a0} .y{background:#c99a1e}
#log{font:12px ui-monospace,monospace;color:#93a1ab;margin-top:14px;white-space:pre-line}
</style></head><body><div class="w">
<h1>Mago de Oz</h1><p>Kiosco: <b id="k">?</b> · las órdenes llegan como si fueran del sistema.</p>
<h2>Sesión</h2><div class="g">
<button class="m" onclick="c('next')">Siguiente ›</button><button onclick="c('back')">‹ Volver</button><button onclick="c('reset')">Reiniciar</button>
<button onclick="c('go.Attract')">Atracción</button><button onclick="c('go.Choose')">Elegir</button><button onclick="c('go.Live')">En vivo</button>
<button class="m" onclick="c('photo')">📸 Foto</button><button onclick="c('go.Survey')">Encuesta</button><button onclick="c('go.Goodbye')">Despedida</button>
</div>
<h2>Idioma · foto · encuesta</h2><div class="g">
<button class="m" onclick="c('lang.es')">Banderín ES</button><button class="t" onclick="c('lang.en')">Banderín EN</button><button class="m" onclick="c('photo.ok')">¡Me gusta! (foto)</button>
<button onclick="c('survey.1')">Cara 1</button><button onclick="c('survey.3')">Cara 3</button><button onclick="c('survey.4')">Cara 4</button>
</div>
<h2>Libro pop-up (pantalla Elegir)</h2><div class="g">
<button class="t" onclick="c('book.prev')">‹ Página</button><button class="m" onclick="c('book.choose')">Elegir</button><button class="t" onclick="c('book.next')">Página ›</button>
</div>
<h2>Experiencia (salta a En vivo)</h2><div class="g">
<button class="m" onclick="c('exp.Party')">Fiesta</button><button class="t" onclick="c('exp.Story')">Viaje a 1741</button><button class="y" onclick="c('exp.Outfit')">Traje de época</button>
<button class="t" onclick="c('exp.Iguana')">Iguanas y vueltiao</button><button class="y" onclick="c('hat.toggle')">Sombrero quitar/poner</button><button onclick="c('scene.next')">Otra bienvenida</button>
</div>
<h2>Compañero</h2><div class="g">
<button class="t" onclick="c('summon')">Llamar</button><button class="t" onclick="c('pet')">Acariciar</button><button onclick="c('dismiss')">Despedir</button>
</div>
<h2>Visión simulada</h2><div class="g">
<button class="y" onclick="e('presence.enter')">Persona entra</button><button class="y" onclick="e('presence.exit')">Persona sale</button><button class="y" onclick="e('zone.pose')">Zona pose</button>
</div>
<div id="log"></div></div>
<script>
const log=t=>{const l=document.getElementById('log');l.textContent=new Date().toLocaleTimeString()+' · '+t+'\\n'+l.textContent.slice(0,600)};
async function c(x){const r=await fetch('/cmd?c='+encodeURIComponent(x));log(x+' → '+(await r.text()))}
function e(x){c('ev:'+x)}
async function st(){try{const r=await fetch('/status');const j=await r.json();document.getElementById('k').textContent=j.kiosk||'sin kiosco'}catch(_){}}
st();setInterval(st,3000);
</script></body></html>"""


class Operator:
    def __init__(self, state: dict):
        self.state = state
        self.sock = socket.socket(socket.AF_INET, socket.SOCK_DGRAM)

    def send(self, cmd: str) -> str:
        ip = self.state.get("kiosk") or "127.0.0.1"
        if cmd.startswith("ev:"):
            payload = {"t": "op", "cmd": "ev." + cmd[3:]}
        else:
            payload = {"t": "op", "cmd": cmd}
        self.sock.sendto(json.dumps(payload).encode(), (ip, PORT_OPERATOR))
        return f"enviado a {ip}"

    def start(self):
        op = self

        class H(BaseHTTPRequestHandler):
            def log_message(self, *a):
                pass

            def _send(self, code, body, ctype="text/plain; charset=utf-8"):
                b = body.encode("utf-8")
                self.send_response(code)
                self.send_header("Content-Type", ctype)
                self.send_header("Content-Length", str(len(b)))
                self.end_headers()
                self.wfile.write(b)

            def do_GET(self):
                u = urlparse(self.path)
                if u.path == "/":
                    self._send(200, PAGE, "text/html; charset=utf-8")
                elif u.path == "/cmd":
                    c = parse_qs(u.query).get("c", [""])[0]
                    self._send(200, op.send(c) if c else "falta c")
                elif u.path == "/status":
                    self._send(200, json.dumps({"kiosk": op.state.get("kiosk"), "t": time.time()}), "application/json")
                else:
                    self._send(404, "no")

        # Si el puerto está ocupado (p. ej. otra app de Windows), prueba los siguientes; sin panel la visión sigue.
        srv = None
        for port in range(PORT_HTTP, PORT_HTTP + 10):
            try:
                srv = ThreadingHTTPServer(("0.0.0.0", port), H)
                break
            except OSError as e:
                print(f"[mmv] puerto {port} ocupado ({e.__class__.__name__}), pruebo el siguiente")
        if srv is None:
            print("[mmv] AVISO: panel Mago de Oz desactivado (sin puerto libre)")
            return
        threading.Thread(target=srv.serve_forever, daemon=True).start()
        print(f"[mmv] panel Mago de Oz en http://localhost:{srv.server_address[1]}")
