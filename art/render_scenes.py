"""Escenas de bienvenida en papel recortado (variantes C1–C4) generadas por código.

Uso: uv run --with pillow --with numpy python art/render_scenes.py
Salida: kiosk-unity/Assets/MM/Resources/Paper/scene_*.png  y  art/scenes_sheet.png

Cada pieza se arma con compose(): capas de papel apiladas, cada una con su sombrita, bisel y grano (ver render_paper).
"""
import math
import random

import numpy as np
from PIL import Image, ImageDraw, ImageFilter

from render_paper import OUT, ROOT, blob, mask_from_polys, paper_layer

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


def compose(size, parts, shadow=(3, 5), blur=4, alpha=.28, bevel=3, seed=0):
    """Apila piezas de papel: (tipo, datos, color[, ancho]). Cada una proyecta sombra sobre lo que tiene debajo."""
    img = Image.new("RGBA", size, (0, 0, 0, 0))
    for i, p in enumerate(parts):
        kind, data, color = p[0], p[1], p[2]
        m = shape_mask(size, kind, data, p[3] if len(p) > 3 else 0)
        img = Image.alpha_composite(img, paper_layer(m, color, shadow=shadow, shadow_blur=blur, shadow_alpha=alpha, bevel=bevel, seed=seed + i))
    return img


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


# ---------------------------------------------------------------- C1 · arrecife
SEA = ["#DDF3F4", "#BFE6EA", "#9DD3DD", "#7FBFD2", "#6AA9C6"]
CORALS = ["#F7A99A", "#F6C4D8", "#FFD9A8", "#D9CCF2", "#F59FB0"]


def reef_layers(w=720, h=1280):
    """5 capas de mar con hueco orgánico, corales y algas que crecen desde abajo y los costados."""
    cx, cy = w * .5, h * .45
    out = []
    for i in range(5):
        rnd = random.Random(300 + i)
        k = 1.0 - i * .055
        hole = blob(cx, cy, w * .46 * k, h * .39 * k, seed=310 + i)
        m = mask_from_polys((w, h), cut_polys=[hole], full=True)
        # corales y algas del color de la capa, metidos en el hueco (papel calado)
        add = Image.new("L", (w * SS, h * SS), 0)
        d = ImageDraw.Draw(add)
        bottom = cy + h * .39 * k * .92
        for j in range(4 + i):
            x = rnd.uniform(.08, .92) * w
            if rnd.random() < .5:
                for seg, wd in coral_polys(rnd, x, bottom + rnd.uniform(0, 80), rnd.uniform(140, 260)):
                    (x0, y0), (x1, y1) = seg
                    d.line([(x0 * SS, y0 * SS), (x1 * SS, y1 * SS)], fill=255, width=int(wd * SS))
                    for (px, py) in seg:
                        r = wd * SS / 2
                        d.ellipse((px * SS - r, py * SS - r, px * SS + r, py * SS + r), fill=255)
            else:
                d.polygon([(px * SS, py * SS) for px, py in seaweed(x, bottom + 60, rnd.uniform(160, 300), rnd.uniform(0, 6))], fill=255)
        # algas desde los costados
        for side in (0, 1):
            for j in range(2):
                y = rnd.uniform(.35, .8) * h
                x = (w * .04) if side == 0 else (w * .96)
                pts = seaweed(0, 0, rnd.uniform(120, 200), rnd.uniform(0, 6), 22)
                ang = math.radians(70 if side == 0 else -70)
                pts = [(x + px * math.cos(ang) - py * math.sin(ang), y + px * math.sin(ang) + py * math.cos(ang)) for px, py in pts]
                d.polygon([(px * SS, py * SS) for px, py in pts], fill=255)
        add = add.resize((w, h), Image.LANCZOS)
        m = Image.fromarray(np.maximum(np.asarray(m), np.asarray(add)))
        out.append(paper_layer(m, SEA[i] if i % 2 == 0 else CORALS[i % len(CORALS)], shadow=(8 + i * 2, 12 + i * 2), shadow_blur=12 + i * 3, seed=320 + i))
    return out


def fish(kind):
    if kind == 0:   # pez redondo tropical a rayas
        w, h = 260, 200
        return compose((w, h), [
            ("poly", [(20, 100), (70, 40), (150, 30), (210, 100), (150, 170), (70, 160)], "#FFE08A"),
            ("poly", [(200, 100), (255, 45), (255, 155)], "#FFC66B"),
            ("poly", [(95, 38), (118, 36), (118, 164), (95, 162)], "#F59F7A"),
            ("poly", [(140, 34), (160, 38), (160, 162), (140, 166)], "#F59F7A"),
            ("ellipse", (52, 78, 76, 102), "#FFFFFF"), ("ellipse", (58, 84, 70, 96), "#3A3F58")], seed=1)
    if kind == 1:   # pez alargado azul
        w, h = 320, 130
        return compose((w, h), [
            ("poly", [(10, 65), (60, 25), (220, 30), (260, 65), (220, 100), (60, 105)], "#9CC9F0"),
            ("poly", [(250, 65), (315, 18), (300, 65), (315, 112)], "#7FB2E5"),
            ("poly", [(100, 28), (190, 30), (170, 8)], "#7FB2E5"),
            ("line", [(40, 70), (230, 70)], "#E4F2FF", 10),
            ("ellipse", (32, 50, 52, 70), "#FFFFFF"), ("ellipse", (37, 55, 47, 65), "#3A3F58")], seed=2)
    if kind == 2:   # pez ángel
        w, h = 220, 260
        return compose((w, h), [
            ("poly", [(20, 130), (110, 20), (150, 130), (110, 240)], "#D9CCF2"),
            ("poly", [(140, 130), (205, 70), (190, 130), (205, 190)], "#C1B1EC"),
            ("line", [(70, 70), (80, 190)], "#FFFFFF", 9), ("line", [(100, 50), (110, 210)], "#FFFFFF", 9),
            ("ellipse", (42, 112, 62, 132), "#FFFFFF"), ("ellipse", (47, 117, 57, 127), "#3A3F58")], seed=3)
    w, h = 180, 120     # pececito naranja
    return compose((w, h), [
        ("ellipse", (14, 24, 130, 96), "#FFB08A"),
        ("poly", [(120, 60), (175, 22), (175, 98)], "#FF9970"),
        ("ellipse", (32, 46, 50, 64), "#FFFFFF"), ("ellipse", (36, 50, 46, 60), "#3A3F58")], seed=4)


# ---------------------------------------------------------------- C2 · teatrino
def curtain(w=420, h=1280, color="#F2A1A8", seed=0):
    """Telón con pliegues: franjas verticales con borde inferior ondulado; sombreado de pliegue horneado."""
    folds = 7
    parts = []
    for i in range(folds):
        x0 = i * w / folds - 6
        x1 = (i + 1) * w / folds + 6
        shade = ["#F2A1A8", "#E88E98", "#F6B4BA"][i % 3] if color == "#F2A1A8" else color
        bottom = h - 20 - 25 * math.sin(i * 1.3)
        parts.append(("poly", [(x0, 0), (x1, 0), (x1, bottom - 30), ((x0 + x1) / 2, bottom), (x0, bottom - 30)], shade))
    return compose((w, h), parts, shadow=(6, 0), blur=8, alpha=.25, bevel=6, seed=seed)


def valance(w=1080, h=260):
    parts = [("poly", [(0, 0), (w, 0), (w, 120), (0, 120)], "#E07C88")]
    sc = []
    n = 9
    for i in range(n):
        cx = (i + .5) * w / n
        sc.append(blob(cx, 120, w / n * .55, 55, seed=i, waves=((3, .01),), n=60))
    parts.append(("polys", sc, "#E07C88"))
    parts.append(("line", [(0, 100), (w, 100)], "#FFD98A", 10))
    return compose((w, h), parts, shadow=(0, 10), blur=10, alpha=.3, bevel=6, seed=40)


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
    return compose((w, h), parts, shadow=(2, 6), blur=5, seed=50 + seed)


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
    return compose((w, h), parts, seed=60 + seed)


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
        ("poly", petal(cx, cy + 6, 60, 34, 180), "#FFE08A")], seed=70 + seed)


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
    return compose((w, h), parts, seed=80 + seed)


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
    return compose((w, h), parts, seed=90 + seed)


def leaf_fan(seed=0, color="#A7D7A3"):
    w, h = 360, 420
    rnd = random.Random(seed)
    leaves = [petal(180, 410, rnd.uniform(280, 380), rnd.uniform(70, 100), a) for a in (-50, -25, 0, 25, 50)]
    return compose((w, h), [("polys", leaves[::2], color), ("polys", leaves[1::2], "#8CC78E")], seed=100 + seed)


# ---------------------------------------------------------------- C4 · balcones
HOUSE = ["#FFD9A8", "#F6C4D8", "#BFE6EA", "#FFF0B8", "#D9CCF2", "#CDEFD9"]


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
        parts.append(("poly", [(wx, 160), (wx + 80, 160), (wx + 80, 300), (wx, 300)], "#6AA9C6"))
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
    parts.append(("polys", blooms, "#E86BB3"))
    return compose((w, h), parts, seed=110 + seed)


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
        ("poly", [(90, 130), (130, 130), (120, 150), (100, 150)], "#F7A99A")], seed=130)   # collar


def dog_tail():
    w, h = 120, 120
    return compose((w, h), [("line", [(10, 110), (40, 60), (90, 20)], "#E8B887", 22)], seed=131)


def main():
    made = {}
    for i, im in enumerate(reef_layers()):
        made[f"scene_reef_{i}"] = im
    for k in range(4):
        made[f"scene_fish_{k}"] = fish(k)
    made["scene_curtain"] = curtain()
    made["scene_valance"] = valance()
    made["scene_bunting_a"] = bunting(seed=0)
    made["scene_bunting_b"] = bunting(seed=3)
    for k, (c, hat) in enumerate([("#F7A99A", True), ("#A9DDDB", False), ("#FFE08A", True), ("#D9CCF2", False), ("#CDEFD9", True)]):
        made[f"scene_person_{k}"] = person(c, hat, seed=k)
    for k in range(2):
        made[f"scene_orchid_{k}"] = orchid(k)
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
