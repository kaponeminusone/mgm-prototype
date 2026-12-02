"""Protocolo UDP v1 (ver contracts/ y la sección 7 del plan).

Kiosco -> nodo (47801): cabecera binaria + JPEG
  magic  4s  b"MMF1"
  frame  I   número de cuadro
  t_ms   Q   marca de tiempo del kiosco (ms)
  w, h   HH  tamaño del JPEG
  rot    B   rotación a aplicar (0, 1, 2, 3 = x90° horario)
  flags  B   bit0 = pedir manos, bit1 = pedir máscara
Nodo -> kiosco (47802): JSON utf-8 (t = "vis")
Nodo -> difusión (47800): JSON utf-8 (t = "hello") cada 1 s
"""
import struct

FRAME_MAGIC = b"MMF1"
FRAME_HDR = struct.Struct("<4sIQHHBB")  # 22 bytes

PORT_HELLO = 47800
PORT_FRAMES = 47801
PORT_RESULTS = 47802

FLAG_HANDS = 1
FLAG_MASK = 2


def pack_frame(frame_id: int, t_ms: int, w: int, h: int, rot: int, flags: int, jpeg: bytes) -> bytes:
    return FRAME_HDR.pack(FRAME_MAGIC, frame_id, t_ms, w, h, rot, flags) + jpeg


def unpack_frame(data: bytes):
    if len(data) < FRAME_HDR.size:
        return None
    magic, frame_id, t_ms, w, h, rot, flags = FRAME_HDR.unpack_from(data)
    if magic != FRAME_MAGIC:
        return None
    return frame_id, t_ms, w, h, rot, flags, data[FRAME_HDR.size:]
