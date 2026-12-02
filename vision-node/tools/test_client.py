"""Simula al kiosco: envía una imagen como cuadros y muestra lo que devuelve el nodo.

Uso: uv run python tools/test_client.py [imagen] [--n 60] [--host 127.0.0.1]
"""
import argparse
import json
import socket
import sys
import time
from pathlib import Path

import cv2

sys.path.insert(0, str(Path(__file__).resolve().parents[1]))
from mmv.protocol import FLAG_HANDS, PORT_FRAMES, PORT_RESULTS, pack_frame  # noqa: E402


def main():
    ap = argparse.ArgumentParser()
    ap.add_argument("image", nargs="?", default=str(Path(__file__).resolve().parents[1] / "samples" / "person.jpg"))
    ap.add_argument("--n", type=int, default=60)
    ap.add_argument("--host", default="127.0.0.1")
    a = ap.parse_args()
    img = cv2.imread(a.image)
    h, w = img.shape[:2]
    # recorte vertical 9:16 como el kiosco
    nw = int(h * 9 / 16)
    x0 = (w - nw) // 2
    img = cv2.resize(img[:, x0:x0 + nw], (320, 568))
    ok, jpg = cv2.imencode(".jpg", img, [cv2.IMWRITE_JPEG_QUALITY, 75])
    jpeg = jpg.tobytes()
    tx = socket.socket(socket.AF_INET, socket.SOCK_DGRAM)
    rx = socket.socket(socket.AF_INET, socket.SOCK_DGRAM)
    rx.bind(("0.0.0.0", PORT_RESULTS))
    rx.settimeout(0.5)
    print(f"JPEG {len(jpeg)} bytes, {a.n} cuadros a {a.host}:{PORT_FRAMES}")
    sent = {}
    rtts, got = [], 0
    last = None
    for i in range(1, a.n + 1):
        t = int(time.time() * 1000)
        sent[i] = time.perf_counter()
        tx.sendto(pack_frame(i, t, 320, 568, 0, FLAG_HANDS, jpeg), (a.host, PORT_FRAMES))
        try:
            while True:
                data, _ = rx.recvfrom(65535)
                r = json.loads(data)
                got += 1
                rtts.append((time.perf_counter() - sent[r["f"]]) * 1000)
                last = r
                rx.settimeout(0.001)
        except socket.timeout:
            rx.settimeout(0.5)
        time.sleep(1 / 30)
    if not last:
        print("Sin respuesta del nodo. ¿Está corriendo `python -m mmv.server`?")
        return 1
    rtts.sort()
    print(f"respuestas {got}/{a.n}  RTT media {sum(rtts)/len(rtts):.1f} ms  p95 {rtts[int(len(rtts)*.95)-1]:.1f} ms")
    print(f"último: presencia={last['presence']} zona={last['zone']} dist={last['dist_m']} m "
          f"modelo={last['pm']} ms puntos={len(last['pose'])//4} manos={len(last['handedness'])} bytes={len(json.dumps(last))}")
    return 0


if __name__ == "__main__":
    sys.exit(main())
