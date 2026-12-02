"""Escenas de bienvenida en papel recortado (variantes C1–C4) generadas por código.

Uso: uv run --with pillow --with numpy python art/render_scenes.py
Salida: kiosk-unity/Assets/MM/Resources/Paper/scene_*.png  y  art/scenes_sheet.png

Cada pieza se arma con compose(): capas de papel apiladas, cada una con su sombrita, bisel y grano (ver render_paper).
"""
import math
import random

import numpy as np
from PIL import Image, ImageDraw, ImageFilter

from render_paper import OUT, ROOT, blob, mask_from_polys, paper_layer, flat, shadow_under, pad, SHADOW

SS = 3  # sobremuestreo para bordes suaves


# ---------------------------------------------------------------- utilidades de dibujo
def shape_mask(size, kind, data, width=0):
    w, h = size
    im = Image.new("L", (w * SS, h * SS), 0)
    d = ImageDraw.Draw(im)
    sc = lambda pts: [(x * SS, y * SS) for x, y in pts]
    if kind == "poly":
        d.polygon(sc(data), fill=255)
    elif kind == "ellipse":
        x0, y0, x1, y1 = data
        d.ellipse((x0 * SS, y0 * SS, x1 * SS, y1 * SS), fill=255)
    elif kind == "line":
        d.line(sc(data), fill=255, width=int(width * SS), joint="curve")
        r = width * SS / 2
        for x, y in sc(data):
            d.ellipse((x - r, y - r, x + r, y + r), fill=255)
    elif kind == "polys":
        for p in data:
            d.polygon(sc(p), fill=255)
    return im.resize((w, h), Image.LANCZOS)


def compose(size, parts, k=4.0, style="pl", tone="warm", outline=0.6, seed=0, **_):
    """Pieza como en la galería: partes planas con contorno blanco fino (stroke #fff) y UNA sombra CSS para toda
    la pieza (style de render_paper.SHADOW), escalada por k = px de textura por px de maqueta. Con margen para la sombra."""
    img = Image.new("RGBA", size, (0, 0, 0, 0))
    ow = max(1, int(round(outline * k)))
    for i, p in enumerate(parts):
        kind, data, color = p[0], p[1], p[2]
        m = shape_mask(size, kind, data, p[3] if len(p) > 3 else 0)
        if outline:
            dil = m.filter(ImageFilter.MaxFilter(ow * 2 + 1)).filter(ImageFilter.GaussianBlur(.7))
            img = Image.alpha_composite(img, flat(dil, "#FFFFFF", seed=seed + 50 + i, grain_amount=.012))
        img = Image.alpha_composite(img, flat(m, color, seed=seed + i))
    dy = max(d for d, _, _ in SHADOW[style])
    bl = max(b for _, b, _ in SHADOW[style])
    side = int(bl * k) + ow + 2
    img = pad(img, side, side, side, side + int(dy * k))
    return shadow_under(img, k, style, tone)


def bezier_path(cmds, steps=16):
    """Muestrea un path SVG sencillo con M y C absolutos: [(x,y), (c1,c2,p), ...]."""
    pts = [cmds[0]]
    for c1, c2, q in cmds[1:]:
        p0 = pts[-1]
        for i in range(1, steps + 1):
            t = i / steps
            x = (1 - t) ** 3 * p0[0] + 3 * (1 - t) ** 2 * t * c1[0] + 3 * (1 - t) * t * t * c2[0] + t ** 3 * q[0]
            y = (1 - t) ** 3 * p0[1] + 3 * (1 - t) ** 2 * t * c1[1] + 3 * (1 - t) * t * t * c2[1] + t ** 3 * q[1]
            pts.append((x, y))
    return pts


def petal(cx, cy, length, width, angle, n=24):
    """Pétalo/hoja en forma de gota orientada por 'angle' (grados, 0 = arriba)."""
    a = math.radians(angle)
    pts = []
    for i in range(n + 1):
        t = i / n * math.pi
        x = math.sin(t) * width / 2 * (1 - 0.35 * math.cos(t))
        y = -length * (1 - math.cos(t)) / 2
        pts.append((x, y))
    pts += [(-x, y) for x, y in reversed(pts)]
    return [(cx + x * math.cos(a) - y * math.sin(a), cy + x * math.sin(a) + y * math.cos(a)) for x, y in pts]


def branch(rnd, x, y, ang, length, depth, out, width):
    """Coral ramificado: segmentos que se dividen (para dibujar como líneas gruesas de punta redonda)."""
    x2 = x + math.sin(math.radians(ang)) * length
    y2 = y - math.cos(math.radians(ang)) * length
    out.append(([(x, y), (x2, y2)], width))
    if depth > 0:
        for da in (-rnd.uniform(18, 34), rnd.uniform(18, 34)):
            branch(rnd, x2, y2, ang + da, length * rnd.uniform(.62, .8), depth - 1, out, width * .74)


def coral_polys(rnd, x, base_y, height, depth=3):
    segs = []
    branch(rnd, x, base_y, rnd.uniform(-10, 10), height * .38, depth, segs, height * .1)
    return segs


def seaweed(x, base_y, height, phase, width=26):
    pts = []
    for i in range(30):
        t = i / 29
        pts.append((x + math.sin(t * 5 + phase) * 18 * t, base_y - t * height))
    left = [(px - width / 2 * (1 - t * .8), py) for (px, py), t in zip(pts, np.linspace(0, 1, 30))]
    right = [(px + width / 2 * (1 - t * .8), py) for (px, py), t in zip(pts, np.linspace(0, 1, 30))]
    return left + right[::-1]


# ---------------------------------------------------------------- C1 · arrecife (1:1 con la galería)
# [color, escala del hueco, lóbulos] de la capa más interna (0) a la del frente (4); maqueta 270×480, hueco 98×168 en (135,250)
REEF = [("#FFE3B8", 1.0, 6), ("#F7C6C0", 1.09, 7), ("#BFE6EA", 1.18, 6), ("#9FD6DE", 1.28, 8), ("#7FC3D3", 1.4, 7)]


def gallery_blob(cx, cy, rx, ry, amp, lobes, seed, steps=144):
    rnd = random.Random(seed)
    p1, p2 = rnd.random() * 6.283, rnd.random() * 6.283
    pts = []
    for i in range(steps):
        a = i / steps * 6.283
        k = 1 + amp * (0.7 * math.sin(p1 + a * lobes) + 0.3 * math.sin(p2 + a * (lobes * 2 + 1)))
        pts.append((cx + math.cos(a) * rx * k, cy + math.sin(a) * ry * k))
    return pts


def reef_layers(w=720, h=1280):
    """Capas del portal: papel plano con grano y drop-shadow(0 3px 2px) + (0 10px 12px) azul marino suave.
    reef_0 = frente (la más oscura, hueco más grande) ... reef_4 = la interna (durazno, hueco más chico)."""
    k = w / 270
    cx, cy = 135 * k, 250 * k
    out = []
    for i, (col, sc, lobes) in enumerate(REEF):
        hole = gallery_blob(cx, cy, 98 * k * sc, 168 * k * sc, .07, lobes, (i + 1) * 17)
        m = mask_from_polys((w, h), cut_polys=[hole], full=True)
        out.append(paper_layer(m, col, seed=320 + i, k=k, style="ring", tone="sea"))
    return out[::-1]


def fish(kind):
    """Pez low-poly de la galería (5 triángulos con contorno blanco); variantes de color."""
    pal = [("#F5A99F", "#FCE7A2", "#F7C98F", "#FFE3B8", "#FCD79A"),
           ("#9FD6DE", "#BFE6EA", "#8CCBD6", "#D7F0F2", "#A8DADC"),
           ("#CDB8E8", "#F6E3FF", "#DCCBF2", "#EBDDFA", "#D6C2EE"),
           ("#F6B5C6", "#FFE3B8", "#F9C6D3", "#FFF1D6", "#FBD3DC")][kind % 4]
    s = 7.0
    P = lambda pts: [(x * s, y * s) for x, y in pts]
    parts = [("poly", P([(0, 4), (10, 12), (0, 20)]), pal[0]), ("poly", P([(10, 12), (24, 2), (30, 12)]), pal[1]),
             ("poly", P([(10, 12), (30, 12), (24, 22)]), pal[2]), ("poly", P([(24, 2), (44, 12), (30, 12)]), pal[3]),
             ("poly", P([(30, 12), (44, 12), (24, 22)]), pal[4]),
             ("ellipse", (34.4 * s, 8.4 * s, 37.6 * s, 11.6 * s), "#2C3442")]
    return compose((int(44 * s), int(24 * s)), parts, k=s, style="piece", tone="sea", outline=.45)


def weed(color):
    """Alga de la galería (path en 30x140) con contorno blanco."""
    s = 4.0
    pts = bezier_path([(14, 140), ((-2, 104), (22, 82), (7, 52)), ((-1, 32), (11, 13), (15, 0)),
                       ((24, 20), (27, 40), (21, 61)), ((31, 86), (25, 112), (22, 140))])
    return compose((int(32 * s), int(140 * s)), [("poly", [((x + 1) * s, y * s) for x, y in pts], color)], k=s, style="piece", tone="sea", outline=.6)


def bubble(size=96):
    """Burbuja: aro blanco con brillo (como .bubl de la galería)."""
    im = Image.new("RGBA", (size * SS, size * SS), (0, 0, 0, 0))
    d = ImageDraw.Draw(im)
    r = size * SS / 2 - 4
    d.ellipse((4, 4, 4 + 2 * r, 4 + 2 * r), outline=(255, 255, 255, 220), width=int(size * SS * .06))
    d.ellipse((size * SS * .22, size * SS * .22, size * SS * .42, size * SS * .42), fill=(255, 255, 255, 190))
    return im.resize((size, size), Image.LANCZOS)


# ---------------------------------------------------------------- C2 · teatrino
def curtain(w=420, h=1280, color="#F2A1A8", seed=0):
    """Telón con pliegues: franjas verticales con borde inferior ondulado; sombreado de pliegue horneado."""
    folds = 7
    parts = []
    for i in range(folds):
        x0 = i * w / folds - 6
        x1 = (i + 1) * w / folds + 6
        shade = ["#EFA3B4", "#E896A8", "#F4B8C5"][i % 3] if color == "#F2A1A8" else color
        bottom = h - 20 - 25 * math.sin(i * 1.3)
        parts.append(("poly", [(x0, 0), (x1, 0), (x1, bottom - 30), ((x0 + x1) / 2, bottom), (x0, bottom - 30)], shade))
    return compose((w, h), parts, k=2.67, style="pl", tone="rose", outline=0, seed=seed)


def valance(w=1080, h=260):
    parts = [("poly", [(0, 0), (w, 0), (w, 120), (0, 120)], "#F5A99F")]
    sc = []
    n = 9
    for i in range(n):
        cx = (i + .5) * w / n
        sc.append(blob(cx, 120, w / n * .55, 55, seed=i, waves=((3, .01),), n=60))
    parts.append(("polys", sc, "#F5A99F"))
    parts.append(("line", [(0, 100), (w, 100)], "#FFD98A", 10))
    return compose((w, h), parts, k=4, style="pl", outline=0, seed=40)


def bunting(w=1080, h=200, seed=0):
    rnd = random.Random(seed)
    cols = ["#F7A99A", "#FFE08A", "#A9DDDB", "#D9CCF2", "#CDEFD9", "#F6C4D8"]
    pts = [(x, 30 + 50 * math.sin(x / w * math.pi)) for x in range(0, w + 1, 10)]
    parts = [("line", pts, "#7A6A5A", 4)]
    n = 13
    for i in range(n):
        x = (i + .5) * w / n
        y = 30 + 50 * math.sin(x / w * math.pi)
        parts.append(("poly", [(x - 34, y), (x + 34, y), (x, y + 95)], cols[(i + seed) % len(cols)]))
    return compose((w, h), parts, k=4, style="pl", outline=.4, seed=50 + seed)


def person(color, hat=False, seed=0):
    """Figurita de papel (silueta amable) para la escena del teatrino."""
    w, h = 200, 420
    skin = ["#E9B38F", "#C98E6B", "#F3CBA9", "#A8735A"][seed % 4]
    parts = [
        ("poly", [(50, 170), (150, 170), (175, 400), (25, 400)], color),       # cuerpo
        ("line", [(55, 190), (15, 290)], color, 34), ("line", [(145, 190), (185, 290)], color, 34),  # brazos arriba/abajo
        ("ellipse", (55, 60, 145, 160), skin),                                  # cabeza
    ]
    if hat:
        parts += [("ellipse", (20, 60, 180, 95), "#FFF4DC"), ("poly", [(65, 75), (135, 75), (125, 20), (75, 20)], "#FFF4DC"),
                  ("line", [(70, 40), (130, 40)], "#3A3F58", 8)]
    else:
        parts += [("ellipse", (50, 50, 150, 110), ["#3A3F58", "#5A4636", "#2E2A33"][seed % 3])]
    return compose((w, h), parts, k=5.6, style="pl", seed=60 + seed)


# ---------------------------------------------------------------- C3 · jardín
def orchid(seed=0):
    """Cattleya trianae (flor nacional de Colombia): 3 sépalos, 2 pétalos anchos y el labelo fucsia."""
    w, h = 300, 300
    cx, cy = 150, 150
    sep = [petal(cx, cy, 120, 46, a) for a in (0, 125, 235)]
    pet = [petal(cx, cy, 110, 80, a) for a in (60, 300)]
    return compose((w, h), [
        ("polys", sep, "#F3D3EE"), ("polys", pet, "#EAB8E6"),
        ("poly", petal(cx, cy + 6, 95, 70, 180), "#D9559B"),
        ("poly", petal(cx, cy + 6, 60, 34, 180), "#FFE08A")], k=7, style="pl", seed=70 + seed)


def heliconia(seed=0):
    """Heliconia: tallo con brácteas en zigzag rojas/amarillas y dos hojas largas."""
    w, h = 260, 620
    rnd = random.Random(seed)
    parts = [("poly", petal(130, 610, 520, 70, -18), "#8CCB8F"), ("poly", petal(130, 610, 480, 60, 20), "#7DBD84"),
             ("line", [(130, 610), (130, 140)], "#6FA86F", 12)]
    for i in range(6):
        y = 170 + i * 62
        side = 1 if i % 2 == 0 else -1
        parts.append(("poly", [(130, y), (130 + side * 105, y - 40), (130 + side * 20, y + 26)], "#F27A6A"))
        parts.append(("line", [(130 + side * 20, y + 20), (130 + side * 95, y - 34)], "#FFD06A", 7))
    return compose((w, h), parts, k=6, style="pl", seed=80 + seed)


def bougainvillea(seed=0):
    rnd = random.Random(seed)
    w, h = 300, 260
    parts = []
    for i in range(3):
        parts.append(("poly", petal(rnd.uniform(70, 230), rnd.uniform(150, 240), rnd.uniform(90, 130), 46, rnd.uniform(-60, 60)), "#9ED39F"))
    blooms = []
    for i in range(16):
        cx, cy, r = rnd.uniform(50, 250), rnd.uniform(40, 200), rnd.uniform(18, 28)
        blooms.append([(cx + r * math.cos(t), cy + r * math.sin(t)) for t in (0, 2.1, 4.2)])
    parts.append(("polys", blooms, "#E86BB3"))
    parts.append(("polys", [[(x + 5, y + 4) for x, y in b] for b in blooms[::3]], "#F6A6D3"))
    return compose((w, h), parts, k=7, style="pl", seed=90 + seed)


def leaf_fan(seed=0, color="#A7D7A3"):
    w, h = 360, 420
    rnd = random.Random(seed)
    leaves = [petal(180, 410, rnd.uniform(280, 380), rnd.uniform(70, 100), a) for a in (-50, -25, 0, 25, 50)]
    return compose((w, h), [("polys", leaves[::2], "#B5E3CB"), ("polys", leaves[1::2], "#9ED8B4")], k=6, style="pl", seed=100 + seed)


# ---------------------------------------------------------------- C3 · jardín (1:1 con la galería)
def ground_band(color, h_g, amp, n, seed, w_g=270):
    """Suelo de papel: banda con borde superior ondulado (layer() de la galería), a 4 px de textura por px de maqueta."""
    k = 4.0
    w, h = int(w_g * k), int(h_g * k)
    rnd = random.Random(seed)
    p1, p2 = rnd.random() * 6.28, rnd.random() * 6.28
    top = [(x, amp * k + amp * k * .9 * math.sin(x / w * n * 6.283 + p1) + amp * k * .3 * math.sin(x / w * n * 2.1 * 6.283 + p2))
           for x in range(0, w + 1, 6)]
    poly = top + [(w, h), (0, h)]
    return compose((w, h), [("poly", poly, color)], k=k, style="pl", outline=0, seed=seed)


def gallery_flower_head(cx, cy, size, color, center="#FCE7A2"):
    """flowerSVG de la galería: 5 pétalos elípticos rotados 72° + centro, en una caja de 40 px escalada a 'size'."""
    s = size / 40
    parts = []
    for i in range(5):
        a = math.radians(i * 72)
        pts = []
        for t in np.linspace(0, 2 * math.pi, 28):
            ex, ey = 20 + 7 * math.cos(t), 9 + 10 * math.sin(t)
            dx, dy = ex - 20, ey - 20
            pts.append((cx + (20 + dx * math.cos(a) - dy * math.sin(a) - 20) * s, cy + (20 + dx * math.sin(a) + dy * math.cos(a) - 20) * s))
        parts.append(("poly", pts, color))
    parts.append(("ellipse", (cx - 6 * s, cy - 6 * s, cx + 6 * s, cy + 6 * s), center))
    return parts


def stem_flower(head, color, w_g, h_g, seed=0):
    """Flor de la galería: tallo curvo (#8CCB9C), hoja (#B5E3CB) y cabeza; la cabeza puede ser 'daisy' u 'orchid'."""
    k = 4.0
    w, h = w_g * k, h_g * k
    cx = w / 2
    stem = bezier_path([(cx, h), ((cx - 6 * k, h * .6), (cx + 6 * k, h * .4), (cx, w * .7))])
    parts = [("line", stem, "#8CCB9C", 3 * k)]
    lx, ly = cx, h * .72
    leaf = bezier_path([(lx, ly), ((lx - 14 * k, ly - 4 * k), (lx - 20 * k, ly - 16 * k), (lx - 16 * k, ly - 24 * k)),
                        ((lx - 6 * k, ly - 22 * k), (lx, ly - 12 * k), (lx, ly))])
    parts.append(("poly", leaf, "#B5E3CB"))
    if head == "daisy":
        parts += gallery_flower_head(cx, w * .5, w, color)
    else:   # orquídea Cattleya en la punta del tallo
        cy = w * .5
        r = w * .5
        parts += [("polys", [petal(cx, cy, r * .95, r * .4, a) for a in (0, 125, 235)], "#F3D3EE"),
                  ("polys", [petal(cx, cy, r * .9, r * .62, a) for a in (60, 300)], color),
                  ("poly", petal(cx, cy + r * .05, r * .8, r * .55, 180), "#D9559B"),
                  ("poly", petal(cx, cy + r * .05, r * .5, r * .28, 180), "#FFE08A")]
    return compose((int(w), int(h)), parts, k=k, style="pl", outline=.3, seed=seed)


WING = [(30, 15), ((24, 3), (8, -1), (3, 6)), ((-1, 12), (6, 18), (30, 18)), ((14, 20), (6, 25), (9, 31)), ((12, 36), (25, 29), (30, 20))]


def butterfly(c1, c2):
    """bfly de la galería: dos alas (path WING en 30×34) con contorno blanco, dos lunares y el cuerpo."""
    k = 5.0
    wing = bezier_path(WING)
    left = [(x * k, (y + 1) * k) for x, y in wing]
    right = [((60 - x) * k, (y + 1) * k) for x, y in wing]
    parts = [("poly", left, c1), ("poly", right, c1),
             ("ellipse", (9 * k, 7 * k, 15 * k, 13 * k), c2), ("ellipse", (12.8 * k, 24.8 * k, 17.2 * k, 29.2 * k), c2),
             ("ellipse", (45 * k, 7 * k, 51 * k, 13 * k), c2), ("ellipse", (42.8 * k, 24.8 * k, 47.2 * k, 29.2 * k), c2),
             ("line", [(30 * k, 4 * k), (30 * k, 21 * k)], "#5B4A60", 3 * k)]
    return compose((int(60 * k), int(36 * k)), parts, k=k, style="piece", outline=.28, seed=200)


# ---------------------------------------------------------------- C4 · balcones
HOUSE = ["#FCD3BE", "#C6E6DC", "#F7E6C4", "#F6C4D8"]


def facade(seed=0):
    """Fachada colonial: muro de color, puerta en arco, ventanas con balcón de madera y buganvilla."""
    w, h = 420, 760
    rnd = random.Random(seed)
    wall = HOUSE[seed % len(HOUSE)]
    parts = [("poly", [(0, 40), (w, 40), (w, h), (0, h)], wall),
             ("poly", [(-10, 20), (w + 10, 20), (w + 10, 60), (-10, 60)], "#FFF8EC")]   # cornisa
    door = [(150, h), (150, 560)] + [(210 + 60 * math.cos(t), 560 - 60 * math.sin(t)) for t in np.linspace(math.pi, 0, 20)] + [(270, h)]
    parts.append(("poly", door, "#A9805E"))
    for wx in (70, 270):
        arch = [(wx, 300), (wx, 200)] + [(wx + 40 + 40 * math.cos(t), 200 - 40 * math.sin(t)) for t in np.linspace(math.pi, 0, 16)] + [(wx + 80, 300)]
        parts.append(("poly", [(x + (-8 if x < wx + 40 else 8), y + (8 if y > 250 else -8)) for x, y in arch], "#FFFFFF"))
        parts.append(("poly", arch, "#8FB6C9"))
        parts.append(("poly", [(wx - 8, 150), (wx + 88, 150), (wx + 88, 162), (wx - 8, 162)], "#FFF8EC"))
    # balcón de madera de lado a lado
    parts.append(("poly", [(30, 300), (390, 300), (390, 320), (30, 320)], "#8A5A2B"))
    parts.append(("poly", [(30, 230), (390, 230), (390, 240), (30, 240)], "#8A5A2B"))
    for x in range(40, 390, 22):
        parts.append(("line", [(x, 240), (x, 300)], "#9C6A38", 7))
    blooms = []
    for i in range(14):
        cx, cy, r = rnd.uniform(20, 160), rnd.uniform(200, 330), rnd.uniform(14, 22)
        blooms.append([(cx + r * math.cos(t), cy + r * math.sin(t)) for t in (0, 2.1, 4.2)])
    parts.append(("polys", blooms[::3], "#F4A3BE"))
    parts.append(("polys", blooms[1::3], "#F8BDD0"))
    parts.append(("polys", blooms[2::3], "#EE92B2"))
    return compose((w, h), parts, k=3.5, style="pl", outline=.4, seed=110 + seed)


def dog_body():
    """Perrito criollo de papel (de lado, mirando a la izquierda); la cola va aparte para menearla."""
    w, h = 340, 240
    return compose((w, h), [
        ("line", [(110, 170), (105, 230)], "#D9A273", 30), ("line", [(240, 170), (245, 230)], "#D9A273", 30),
        ("ellipse", (80, 90, 290, 190), "#E8B887"),
        ("line", [(150, 175), (148, 232)], "#E8B887", 30), ("line", [(270, 170), (275, 230)], "#E8B887", 30),
        ("ellipse", (20, 40, 140, 150), "#E8B887"),
        ("poly", [(40, 60), (70, 10), (95, 60)], "#C98E5E"),          # oreja
        ("ellipse", (5, 95, 60, 135), "#F3CFA8"), ("ellipse", (2, 100, 22, 118), "#3A3F58"),   # hocico y nariz
        ("ellipse", (60, 70, 80, 90), "#3A3F58"),
        ("poly", [(90, 130), (130, 130), (120, 150), (100, 150)], "#F7A99A")], k=6.4, style="pl", seed=130)   # collar


def dog_tail():
    w, h = 120, 120
    return compose((w, h), [("line", [(10, 110), (40, 60), (90, 20)], "#E8B887", 22)], k=6.4, style="pl", seed=131)


def main():
    made = {}
    for i, im in enumerate(reef_layers()):
        made[f"scene_reef_{i}"] = im
    for k in range(4):
        made[f"scene_fish_{k}"] = fish(k)
    for k, c in enumerate(["#B5E3CB", "#9FD6DE", "#F7C6C0"]):
        made[f"scene_weed_{k}"] = weed(c)
    made["scene_bubble"] = bubble()
    made["scene_curtain"] = curtain()
    made["scene_valance"] = valance()
    made["scene_bunting_a"] = bunting(seed=0)
    made["scene_bunting_b"] = bunting(seed=3)
    for k, (c, hat) in enumerate([("#F7A99A", True), ("#A9DDDB", False), ("#FFE08A", True), ("#D9CCF2", False), ("#CDEFD9", True)]):
        made[f"scene_person_{k}"] = person(c, hat, seed=k)
    for k in range(2):
        made[f"scene_orchid_{k}"] = orchid(k)
    # filas de teatro para el escenario 3D de las historias: olas de mar y pasto (franjas anchas con cresta)
    for k, (c, amp, n) in enumerate([("#BFE6EA", 9, 3), ("#9FD6DE", 10, 2.5), ("#7FC3D3", 8, 3.5), ("#A8DADC", 11, 2)]):
        made[f"scene_waverow_{k}"] = ground_band(c, 70, amp, n, 400 + k, w_g=420)
    for k, (c, amp, n) in enumerate([("#B5E3CB", 9, 3), ("#9ED8B4", 10, 2.5), ("#CDEFD9", 8, 3.5)]):
        made[f"scene_grassrow_{k}"] = ground_band(c, 70, amp, n, 420 + k, w_g=420)
    made["scene_sandrow"] = ground_band("#F7E6C4", 60, 6, 2, 430, w_g=420)
    made["scene_ground_back"] = ground_band("#B5E3CB", 120, 10, 2, 31, w_g=310)
    made["scene_ground_front"] = ground_band("#9ED8B4", 60, 8, 3, 32, w_g=310)
    F = [("daisy", "#F6B5C6", 54, 110), ("daisy", "#FCE7A2", 40, 74), ("orchid", "#EAB8E6", 46, 128), ("daisy", "#F5A99F", 40, 86),
         ("daisy", "#FFD3DF", 52, 118), ("daisy", "#A8DADC", 36, 70), ("orchid", "#F6C4E6", 44, 96), ("daisy", "#CDB8E8", 46, 100)]
    for i, (hd, col, fw, fh) in enumerate(F):
        made[f"scene_flower_{i}"] = stem_flower(hd, col, fw, fh, seed=150 + i)
    BF = [("#F6B5C6", "#FCE7A2"), ("#A8DADC", "#FFF1D6"), ("#CDB8E8", "#FBD3DC"), ("#FCE7A2", "#F5A99F"),
          ("#B9E3C6", "#FFF1D6"), ("#F5A99F", "#FCE7A2"), ("#FBD3DC", "#CDB8E8")]
    for i, (c1, c2) in enumerate(BF):
        made[f"scene_bfly_{i}"] = butterfly(c1, c2)
    made["scene_heliconia"] = heliconia()
    made["scene_bougain"] = bougainvillea()
    made["scene_leaves"] = leaf_fan()
    for k in range(4):
        made[f"scene_house_{k}"] = facade(k)
    made["scene_dog"] = dog_body()
    made["scene_dog_tail"] = dog_tail()
    for name, im in made.items():
        im.save(OUT / f"{name}.png", optimize=True)
        print(f"{name:18s} {im.width}x{im.height}")

    sheet = Image.new("RGBA", (1700, 1300), (70, 80, 95, 255))
    stack = Image.new("RGBA", (720, 1280), (120, 110, 100, 255))
    for i in range(4, -1, -1):
        stack = Image.alpha_composite(stack, made[f"scene_reef_{i}"])
    sheet.alpha_composite(stack.resize((360, 640)), (10, 10))
    x, y, rowh = 390, 10, 0
    for name, im in made.items():
        if name.startswith("scene_reef"):
            continue
        s = min(200 / im.width, 220 / im.height, 1)
        t = im.resize((max(1, int(im.width * s)), max(1, int(im.height * s))))
        if x + t.width > 1690:
            x, y, rowh = 390, y + rowh + 12, 0
        sheet.alpha_composite(t, (x, y))
        x += t.width + 12
        rowh = max(rowh, t.height)
    sheet.convert("RGB").save(ROOT / "scenes_sheet.png")
    print("hoja: art/scenes_sheet.png")


if __name__ == "__main__":
    main()
