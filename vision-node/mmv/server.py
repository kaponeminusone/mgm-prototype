"""Nodo de visión: recibe cuadros por UDP, corre MediaPipe y devuelve resultados.

Uso:
  uv run python -m mmv.server                 # espera cuadros del kiosco (47801)
  uv run python -m mmv.server --pose full --hands
  uv run python -m mmv.server --source image:samples/person.jpg --kiosk 127.0.0.1   # prueba sin kiosco
"""
import argparse
import json
import socket
import threading
import time
from pathlib import Path

import cv2
import numpy as np

from .operator import Operator
from .pipeline import Pipeline
from .protocol import FLAG_HANDS, PORT_FRAMES, PORT_HELLO, PORT_RESULTS, unpack_frame

ROOT = Path(__file__).resolve().parents[1]


class Latest:
    """Ranura de un solo elemento: gana el más reciente."""

    def __init__(self):
        self._item = None
        self._cv = threading.Condition()

    def put(self, item):
        with self._cv:
            self._item = item
            self._cv.notify()

    def take(self, timeout=1.0):
        with self._cv:
            if self._item is None:
                self._cv.wait(timeout)
            item, self._item = self._item, None
            return item


def beacon(stop: threading.Event, name: str):
    s = socket.socket(socket.AF_INET, socket.SOCK_DGRAM)
    s.setsockopt(socket.SOL_SOCKET, socket.SO_BROADCAST, 1)
    msg = json.dumps({"t": "hello", "node": name, "port": PORT_FRAMES, "v": 1}).encode()
    while not stop.is_set():
        for target in ("255.255.255.255", "127.0.0.1"):
            try:
                s.sendto(msg, (target, PORT_HELLO))
            except OSError:
                pass
        stop.wait(1.0)


def receiver(sock: socket.socket, slot: Latest, stats: dict, stop: threading.Event):
    while not stop.is_set():
        try:
            data, addr = sock.recvfrom(65535)
        except socket.timeout:
            continue
        except OSError:
            continue
        fr = unpack_frame(data)
        if fr is None:
            continue
        stats["rx"] += 1
        slot.put((addr, fr))


def main():
    ap = argparse.ArgumentParser()
    ap.add_argument("--pose", default="lite", choices=["lite", "full"])
    ap.add_argument("--hands", action="store_true", help="manos siempre (si no, solo si el kiosco las pide)")
    ap.add_argument("--hfov", type=float, default=43.0, help="FOV horizontal de la imagen recibida (grados)")
    ap.add_argument("--source", default="kiosk", help="kiosk | image:<ruta> | webcam:<n>")
    ap.add_argument("--kiosk", default=None, help="IP del kiosco para --source image/webcam")
    ap.add_argument("--show", action="store_true", help="ventana de depuración")
    a = ap.parse_args()

    pipe = Pipeline(ROOT / "models", a.pose, a.hfov)
    out = socket.socket(socket.AF_INET, socket.SOCK_DGRAM)
    stop = threading.Event()
    threading.Thread(target=beacon, args=(stop, socket.gethostname()), daemon=True).start()
    stats = {"rx": 0, "tx": 0, "t0": time.time(), "pm": 0.0}
    shared = {"kiosk": a.kiosk}
    Operator(shared).start()

    def handle(rgb, addr_ip, frame_id, t_ms, want_hands):
        res = pipe.process(rgb, want_hands or a.hands)
        res["f"] = frame_id
        res["tc"] = t_ms
        out.sendto(json.dumps(res, separators=(",", ":")).encode(), (addr_ip, PORT_RESULTS))
        stats["tx"] += 1
        stats["pm"] = 0.9 * stats["pm"] + 0.1 * res["pm"]
        return res

    def report():
        dt = time.time() - stats["t0"]
        if dt >= 2:
            print(f"[mmv] rx {stats['rx']/dt:4.1f}/s  tx {stats['tx']/dt:4.1f}/s  modelo {stats['pm']:5.1f} ms")
            stats.update(rx=0, tx=0, t0=time.time())

    print(f"[mmv] pose={a.pose} manos={'siempre' if a.hands else 'a pedido'} fuente={a.source}")
    try:
        if a.source == "kiosk":
            sock = socket.socket(socket.AF_INET, socket.SOCK_DGRAM)
            sock.setsockopt(socket.SOL_SOCKET, socket.SO_RCVBUF, 1 << 20)
            sock.bind(("0.0.0.0", PORT_FRAMES))
            sock.settimeout(0.5)
            slot = Latest()
            threading.Thread(target=receiver, args=(sock, slot, stats, stop), daemon=True).start()
            print(f"[mmv] escuchando cuadros en UDP {PORT_FRAMES}, resultados a :{PORT_RESULTS}")
            while True:
                item = slot.take()
                report()
                if item is None:
                    continue
                (ip, _), (frame_id, t_ms, w, h, rot, flags, jpeg) = item
                shared["kiosk"] = ip
                bgr = cv2.imdecode(np.frombuffer(jpeg, np.uint8), cv2.IMREAD_COLOR)
                if bgr is None:
                    continue
                if rot:
                    bgr = cv2.rotate(bgr, [None, cv2.ROTATE_90_CLOCKWISE, cv2.ROTATE_180,
                                           cv2.ROTATE_90_COUNTERCLOCKWISE][rot & 3])
                res = handle(cv2.cvtColor(bgr, cv2.COLOR_BGR2RGB), ip, frame_id, t_ms, bool(flags & FLAG_HANDS))
                if a.show:
                    show(bgr, res)
        else:
            kind, _, arg = a.source.partition(":")
            cap = cv2.VideoCapture(int(arg)) if kind == "webcam" else None
            still = cv2.imread(arg) if kind == "image" else None
            frame_id = 0
            while True:
                bgr = still.copy() if still is not None else cap.read()[1]
                if bgr is None:
                    break
                frame_id += 1
                res = handle(cv2.cvtColor(bgr, cv2.COLOR_BGR2RGB), a.kiosk or "127.0.0.1", frame_id,
                             int(time.time() * 1000), True)
                stats["rx"] += 1
                report()
                if a.show:
                    show(bgr, res)
                time.sleep(1 / 30)
    except KeyboardInterrupt:
        pass
    finally:
        stop.set()


EDGES = [(11, 12), (11, 13), (13, 15), (12, 14), (14, 16), (11, 23), (12, 24), (23, 24),
         (23, 25), (25, 27), (24, 26), (26, 28), (0, 11), (0, 12)]


def show(bgr, res):
    h, w = bgr.shape[:2]
    p = res["pose"]
    if p:
        pts = [(int(p[i * 4] * w), int(p[i * 4 + 1] * h)) for i in range(33)]
        for i, j in EDGES:
            cv2.line(bgr, pts[i], pts[j], (0, 220, 255), 2)
    cv2.putText(bgr, f"{res['zone']} {res['dist_m']} m  {res['pm']} ms", (10, 24),
                cv2.FONT_HERSHEY_SIMPLEX, 0.7, (255, 255, 255), 2)
    cv2.imshow("vision-node", bgr)
    cv2.waitKey(1)


if __name__ == "__main__":
    main()
