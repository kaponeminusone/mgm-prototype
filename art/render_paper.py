"""Arte "papel recortado" (papercut / pop-up) para el kiosco, generado por código.

Uso: uv run --with pillow --with numpy python art/render_paper.py
Salida: kiosk-unity/Assets/MM/Resources/Paper/*.png  y  art/paper_sheet.png (hoja de revisión)

Todo el "efecto papel" se hornea en el PNG (sombra proyectada, bisel de luz, grano), así en la Intel HD 400
dibujarlo cuesta lo mismo que un sprite plano. Las piezas se animan en Unity (capas, bisagras, balanceo).
"""
import math
import random
from pathlib import Path

import numpy as np
from PIL import Image, ImageDraw, ImageFilter

ROOT = Path(__file__).resolve().parent
ART = ROOT.parent / "kiosk-unity" / "Assets" / "MM" / "Resources" / "Art"
OUT = ROOT.parent / "kiosk-unity" / "Assets" / "MM" / "Resources" / "Paper"

# Pasteles del Caribe (claro → profundo) + acentos
AQUA = ["#E4F6F3", "#C9ECE8", "#A9DDDB", "#8CCBD0", "#74B6C6"]
PEACH, CORAL, LILAC, BUTTER, MINT, CREAM, INK = "#FFD9C7", "#F7A99A", "#D9CCF2", "#FFF0B8", "#CDEFD9", "#FFF8EC", "#3A3F58"


def rgb(h):
    h = h.lstrip("#")
    return tuple(int(h[i:i + 2], 16) for i in (0, 2, 4))


def blob(cx, cy, rx, ry, seed, waves=((3, .05), (5, .035), (9, .015)), n=360):
    """Contorno orgánico: elipse con ondulaciones (bordes de papel cortado a mano)."""
    rnd = random.Random(seed)
    ph = [rnd.uniform(0, 6.28) for _ in waves]
    pts = []
    for i in range(n):
        t = i / n * 2 * math.pi
        k = 1 + sum(a * math.sin(f * t + p) for (f, a), p in zip(waves, ph))
        pts.append((cx + rx * k * math.cos(t), cy + ry * k * math.sin(t)))
    return pts


def grain(a, amount=0.035, seed=0):
    """Grano de papel: ruido fino + fibras horizontales suaves."""
    rs = np.random.RandomState(seed)
    h, w = a.shape[:2]
    n = rs.normal(0, 1, (h, w)).astype(np.float32)
    fib = np.array(Image.fromarray(((rs.normal(0, 1, (h // 4 + 1, w // 16 + 1)) * 40 + 128).clip(0, 255)).astype(np.uint8))
                   .resize((w, h), Image.BICUBIC), np.float32) / 128 - 1
    return 1 + amount * (0.7 * n + 0.6 * fib)


def paper_layer(shape_mask, color, shadow=(10, 14), shadow_blur=14, shadow_alpha=0.32, bevel=6, seed=0):
    """De una máscara (L, 0..255) a una capa de papel RGBA: sombra proyectada fuera de la forma, bisel y grano."""
    w, h = shape_mask.size
    m = np.asarray(shape_mask, np.float32) / 255
    # bisel: luz desde arriba-izquierda según el gradiente de la máscara suavizada
    soft = np.asarray(shape_mask.filter(ImageFilter.GaussianBlur(bevel)), np.float32) / 255
    gy, gx = np.gradient(soft)
    light = (-gx * 0.7 - gy * 0.7) * bevel * 2.2
    base = np.array(rgb(color), np.float32)[None, None, :] / 255
    col = base * grain(m, seed=seed)[..., None] * (1 + light[..., None] * 0.9)
    # sombra: máscara desplazada y difuminada, solo donde no hay papel
    sh = Image.new("L", (w, h), 0)
    sh.paste(shape_mask, shadow)
    sh = np.asarray(sh.filter(ImageFilter.GaussianBlur(shadow_blur)), np.float32) / 255 * shadow_alpha
    alpha = m + sh * (1 - m)
    shadow_rgb = np.array(rgb("#2A3550"), np.float32) / 255
    out_rgb = (col * m[..., None] + shadow_rgb * (sh * (1 - m))[..., None]) / np.maximum(alpha, 1e-4)[..., None]
    out = np.dstack([out_rgb.clip(0, 1), alpha.clip(0, 1)])
    return Image.fromarray((out * 255).astype(np.uint8), "RGBA")


def mask_from_polys(size, fill_polys=(), cut_polys=(), ss=3, full=False):
    w, h = size
    im = Image.new("L", (w * ss, h * ss), 255 if full else 0)
    d = ImageDraw.Draw(im)
    for poly in fill_polys:
        d.polygon([(x * ss, y * ss) for x, y in poly], fill=255)
    for poly in cut_polys:
        d.polygon([(x * ss, y * ss) for x, y in poly], fill=0)
    return im.resize((w, h), Image.LANCZOS)


def wave_band(w, y, amp, freq, seed, bottom, h):
    """Polígono de una banda con borde superior ondulado que baja hasta 'bottom'."""
    rnd = random.Random(seed)
    p1, p2 = rnd.uniform(0, 6.28), rnd.uniform(0, 6.28)
    top = [(x, y + amp * math.sin(x / w * freq * 6.28 + p1) + amp * .4 * math.sin(x / w * freq * 2.3 * 6.28 + p2))
           for x in range(0, w + 1, 8)]
    return top + [(w, bottom), (0, bottom)]


# ---------------------------------------------------------------- portal (pantalla de atracción)
def portal_layers(w=720, h=1280):
    """5 capas a pantalla completa con un hueco orgánico al centro donde se ve la persona.
    La capa 0 es la del frente (hueco más grande); la 4 la del fondo (hueco más chico)."""
    cx, cy = w * 0.5, h * 0.47
    colors = [AQUA[0], PEACH, AQUA[2], LILAC, AQUA[4]]
    out = []
    for i in range(5):
        k = 1.0 - i * 0.06
        hole = blob(cx, cy, w * 0.47 * k, h * 0.40 * k, seed=10 + i)
        cuts = [hole]
        # burbujas recortadas en algunas capas (detalle de papel calado)
        rnd = random.Random(50 + i)
        if i in (1, 3):
            for _ in range(5):
                bx, by = rnd.uniform(.08, .92) * w, rnd.choice([rnd.uniform(.03, .12), rnd.uniform(.85, .97)]) * h
                r = rnd.uniform(8, 20)
                cuts.append(blob(bx, by, r, r, seed=rnd.randint(0, 999), waves=((3, .02),), n=48))
        m = mask_from_polys((w, h), cut_polys=cuts, full=True)
        out.append(paper_layer(m, colors[i], shadow=(8 + i * 2, 12 + i * 2), shadow_blur=12 + i * 3, seed=i))
    return out


def bottom_waves(w=720, h=420):
    """Olas de papel para el borde inferior (3 bandas superpuestas en una sola imagen)."""
    img = Image.new("RGBA", (w, h), (0, 0, 0, 0))
    for j, (y, col) in enumerate([(h * .18, AQUA[1]), (h * .42, AQUA[3]), (h * .66, MINT)]):
        m = mask_from_polys((w, h), fill_polys=[wave_band(w, y, 18, 2.2 + j * .6, 70 + j, h, h)])
        img = Image.alpha_composite(img, paper_layer(m, col, shadow=(0, -10), shadow_blur=10, seed=70 + j))
    return img


# ---------------------------------------------------------------- nube, libro, tarjetas
def cloud_card(w=900, h=380):
    c = []
    for (x, y, r) in [(.22, .58, .20), (.38, .40, .26), (.58, .36, .28), (.76, .52, .22), (.5, .64, .30), (.30, .68, .18), (.70, .70, .18)]:
        c.append(blob(x * w, y * h, r * w * .62, r * h * 1.25, seed=int(x * 100), waves=((4, .02),), n=90))
    m = mask_from_polys((w, h), fill_polys=c)
    m = m.filter(ImageFilter.GaussianBlur(2)).point(lambda v: 255 if v > 127 else int(v * 2))
    return paper_layer(m, CREAM, shadow=(10, 16), shadow_blur=16, shadow_alpha=.25, bevel=10, seed=5)


def cloud_band(w=2160, h=460, color=CREAM, base=0.55, seed=0, shadow_alpha=.22):
    """Franja de nubes de papel que se repite sin costura en horizontal: arriba lleno, borde inferior en bollos."""
    rnd = random.Random(seed)
    polys = [[(-w, 0), (2 * w, 0), (2 * w, base * h), (-w, base * h)]]
    x = 0
    while x < w:
        r = rnd.uniform(.13, .24) * h
        cy = base * h + rnd.uniform(-.06, .10) * h
        for off in (-w, 0, w):
            polys.append(blob(x + off, cy, r * 1.25, r, seed=rnd.randint(0, 9999), waves=((3, .03),), n=70))
        x += r * rnd.uniform(1.3, 1.9)
    m = mask_from_polys((w, h), fill_polys=polys)
    return paper_layer(m, color, shadow=(0, 14), shadow_blur=14, shadow_alpha=shadow_alpha, bevel=8, seed=seed)


def book_page(w=760, h=560, color=CREAM, left=True):
    """Página del libro pop-up: papel crema con borde de color y sombra hacia el lomo."""
    m = mask_from_polys((w, h), fill_polys=[[(0, 0), (w, 0), (w, h), (0, h)]])
    img = paper_layer(m, color, shadow=(0, 0), shadow_blur=1, shadow_alpha=0, bevel=3, seed=11 if left else 12)
    a = np.asarray(img, np.float32) / 255
    x = np.linspace(0, 1, w)[None, :]
    spine = (x if not left else 1 - x)  # 0 en el lomo
    a[..., :3] *= (0.80 + 0.20 * np.clip(spine * 6, 0, 1) ** 0.6)[..., None]
    # filete pastel en el borde exterior
    edge = np.zeros((h, w), bool)
    b = 14
    edge[:b, :] = edge[-b:, :] = True
    if left: edge[:, :b] = True
    else: edge[:, -b:] = True
    a[edge, :3] = a[edge, :3] * 0 + np.array(rgb(CORAL)) / 255 * 0.95
    return Image.fromarray((a * 255).astype(np.uint8), "RGBA")


def paperize(name, border=10, color=None):
    """Convierte un PNG del arte plano en una pieza de papel recortado: borde blanco, bisel, grano y sombra."""
    src = Image.open(ART / f"{name}.png").convert("RGBA")
    pad = border * 4
    w, h = src.width + pad * 2, src.height + pad * 2
    canvas = Image.new("RGBA", (w, h), (0, 0, 0, 0))
    canvas.paste(src, (pad, pad), src)
    a = canvas.getchannel("A")
    dil = a.filter(ImageFilter.GaussianBlur(border * .55)).point(lambda v: 255 if v > 18 else 0).filter(ImageFilter.GaussianBlur(1.2))
    back = paper_layer(dil, color or "#FFFFFF", shadow=(6, 9), shadow_blur=9, shadow_alpha=.30, bevel=4, seed=hash(name) % 999)
    # el dibujo original con un poco de grano encima del papel blanco
    arr = np.asarray(canvas, np.float32) / 255
    arr[..., :3] *= grain(arr[..., 3], amount=0.025, seed=3)[..., None]
    front = Image.fromarray((arr.clip(0, 1) * 255).astype(np.uint8), "RGBA")
    return Image.alpha_composite(back, front)


def main():
    OUT.mkdir(parents=True, exist_ok=True)
    made = {}
    for i, im in enumerate(portal_layers()):
        made[f"portal_{i}"] = im
    made["waves"] = bottom_waves()
    made["cloud_card"] = cloud_card()
    made["cloud_band_back"] = cloud_band(color=LILAC, base=.62, seed=21, shadow_alpha=.15)
    made["cloud_band_front"] = cloud_band(color=CREAM, base=.50, seed=22)
    made["page_left"] = book_page(left=True)
    made["page_right"] = book_page(left=False)
    for n in ["castle", "galleon", "cannon", "cloud", "drum", "palm", "hat", "maracas", "flowers", "butterfly",
              "skirt", "blouse", "headwrap", "gaita", "arepa", "heart", "balcony"]:
        made[f"p_{n}"] = paperize(n)
    for name, im in made.items():
        im.save(OUT / f"{name}.png", optimize=True)
        print(f"{name:12s} {im.width}x{im.height}")

    # hoja de revisión sobre un fondo tipo cámara
    sheet = Image.new("RGBA", (1500, 1150), (70, 80, 95, 255))
    stack = Image.new("RGBA", (720, 1280), (120, 110, 100, 255))
    for i in range(4, -1, -1):
        stack = Image.alpha_composite(stack, made[f"portal_{i}"])
    stack = Image.alpha_composite(stack, Image.new("RGBA", stack.size, (0, 0, 0, 0)))
    sheet.alpha_composite(stack.resize((405, 720)), (20, 20))
    x, y, rowh = 450, 20, 0
    for name, im in made.items():
        if name.startswith("portal"):
            continue
        s = min(220 / im.width, 220 / im.height, 1)
        t = im.resize((max(1, int(im.width * s)), max(1, int(im.height * s))))
        if x + t.width > 1480:
            x, y, rowh = 450, y + rowh + 16, 0
        sheet.alpha_composite(t, (x, y))
        x += t.width + 16
        rowh = max(rowh, t.height)
    sheet.convert("RGB").save(ROOT / "paper_sheet.png")
    print("hoja: art/paper_sheet.png")


if __name__ == "__main__":
    main()
