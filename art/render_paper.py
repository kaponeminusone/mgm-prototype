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


# Sombras como en la galería (CSS drop-shadow, medidas en px de la maqueta de 270 px de ancho):
# (desplazamiento y, desenfoque CSS, opacidad). El desenfoque CSS equivale a una gaussiana de sigma = blur/2.
SHADOW = {
    "ring":  [(3, 2, .22), (10, 12, .18)],   # capas del portal (C1)
    "pl":    [(2, 1.5, .20), (8, 9, .15)],   # capas y figuras de papel
    "piece": [(4, 4, .26)],                  # arte recortado
    "cloud": [(8, 12, .24)],                 # nubes
}
TONE = {"warm": (86, 56, 36), "sea": (40, 60, 80), "rose": (86, 40, 50)}


def shadow_under(rgba, k, style="pl", tone="warm"):
    """Pone debajo de una imagen RGBA las sombras de 'style' (escaladas por k = px de textura por px de maqueta)."""
    a = rgba.getchannel("A")
    w, h = rgba.size
    total = np.zeros((h, w), np.float32)
    for dy, blur, op in SHADOW[style]:
        sh = Image.new("L", (w, h), 0)
        sh.paste(a, (0, int(round(dy * k))))
        sigma = max(0.5, blur / 2 * k)
        arr = np.asarray(sh.filter(ImageFilter.GaussianBlur(sigma)), np.float32) / 255 * op
        total = 1 - (1 - total) * (1 - arr)
    col = np.array(TONE[tone], np.float32) / 255
    shadow = np.dstack([np.broadcast_to(col, (h, w, 3)), total])
    sh_img = Image.fromarray((shadow * 255).astype(np.uint8), "RGBA")
    return Image.alpha_composite(sh_img, rgba)


def flat(shape_mask, color, seed=0, grain_amount=0.035):
    """Papel plano: color + grano fino (sin bisel ni brillos, como la galería)."""
    m = np.asarray(shape_mask, np.float32) / 255
    base = np.array(rgb(color), np.float32)[None, None, :] / 255
    col = base * grain(m, amount=grain_amount, seed=seed)[..., None]
    return Image.fromarray((np.dstack([col.clip(0, 1), m]) * 255).astype(np.uint8), "RGBA")


def paper_layer(shape_mask, color, shadow=None, shadow_blur=None, shadow_alpha=None, bevel=None, seed=0,
                k=2.67, style="pl", tone="warm"):
    """Capa de papel al estilo de la galería: plana con grano y sombras CSS escaladas (los demás args se ignoran)."""
    img = flat(shape_mask, color, seed=seed)
    return shadow_under(img, k, style, tone) if style else img


def pad(img, left, top, right, bottom):
    out = Image.new("RGBA", (img.width + left + right, img.height + top + bottom), (0, 0, 0, 0))
    out.paste(img, (left, top))
    return out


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
        out.append(paper_layer(m, colors[i], seed=i, k=2.67, style="ring", tone="sea"))
    return out


def bottom_waves(w=720, h=420):
    """Olas de papel para el borde inferior (3 bandas superpuestas en una sola imagen)."""
    img = Image.new("RGBA", (w, h), (0, 0, 0, 0))
    for j, (y, col) in enumerate([(h * .18, AQUA[1]), (h * .42, AQUA[3]), (h * .66, MINT)]):
        m = mask_from_polys((w, h), fill_polys=[wave_band(w, y, 18, 2.2 + j * .6, 70 + j, h, h)])
        img = Image.alpha_composite(img, paper_layer(m, col, seed=70 + j, k=2.67, style="pl", tone="sea"))
    return img


# ---------------------------------------------------------------- nube, libro, tarjetas
def cloud_card(w=900, h=380):
    c = []
    for (x, y, r) in [(.22, .58, .20), (.38, .40, .26), (.58, .36, .28), (.76, .52, .22), (.5, .64, .30), (.30, .68, .18), (.70, .70, .18)]:
        c.append(blob(x * w, y * h, r * w * .62, r * h * 1.25, seed=int(x * 100), waves=((4, .02),), n=90))
    m = mask_from_polys((w, h), fill_polys=c)
    m = m.filter(ImageFilter.GaussianBlur(2)).point(lambda v: 255 if v > 127 else int(v * 2))
    return paper_layer(m, "#FFFDF8", seed=5, k=4, style="cloud")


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
    return paper_layer(m, color, seed=seed, k=4, style="cloud")


def book_page(w=760, h=560, color=CREAM, left=True):
    """Página del libro: degradado de la galería hacia el lomo (#FFFCF6 → #FFF7EC al 78 % → #E9DBC6) y grano."""
    x = np.linspace(0, 1, w)[None, :]
    t = 1 - x if left else x            # 0 en el borde exterior, 1 en el lomo
    t = 1 - t if not left else t
    t = (1 - x) if not left else x      # distancia al borde exterior: 0 afuera, 1 en el lomo
    c0, c1, c2 = (np.array(rgb(c), np.float32) / 255 for c in ("#FFFCF6", "#FFF7EC", "#E9DBC6"))
    tt = np.repeat(t, h, axis=0)[..., None]
    col = np.where(tt < .78, c0 + (c1 - c0) * (tt / .78), c1 + (c2 - c1) * ((tt - .78) / .22))
    col = col * grain(np.ones((h, w), np.float32), amount=.03, seed=11 if left else 12)[..., None]
    return Image.fromarray((np.dstack([col.clip(0, 1), np.ones((h, w), np.float32)]) * 255).astype(np.uint8), "RGBA")


def paperize(name, k=4.0):
    """Pieza recortada como en la galería: arte con saturate(.7) brightness(1.07), contorno blanco de 1.3 px de
    maqueta y drop-shadow(0 4px 4px rgba(86,56,36,.26)), todo escalado por k."""
    src = Image.open(ART / f"{name}.png").convert("RGBA")
    arr = np.asarray(src, np.float32) / 255
    lum = (arr[..., :3] @ np.array([.299, .587, .114], np.float32))[..., None]
    arr[..., :3] = np.clip((lum + (arr[..., :3] - lum) * .7) * 1.07, 0, 1)
    arr[..., :3] *= grain(arr[..., 3], amount=.025, seed=3)[..., None]
    art = Image.fromarray((arr.clip(0, 1) * 255).astype(np.uint8), "RGBA")
    p = int(4 * k + 3 * 2 * k) + 4
    art = pad(art, p, p, p, p + int(4 * k))
    a = art.getchannel("A")
    ring = int(round(1.3 * k))
    dil = a.filter(ImageFilter.MaxFilter(ring * 2 + 1)).filter(ImageFilter.GaussianBlur(.8))
    white = flat(dil, "#FFFFFF", seed=7, grain_amount=.015)
    piece = Image.alpha_composite(white, art)
    return shadow_under(piece, k, "piece", "warm")


def main():
    OUT.mkdir(parents=True, exist_ok=True)
    made = {}
    for i, im in enumerate(portal_layers()):
        made[f"portal_{i}"] = im
    made["waves"] = bottom_waves()
    made["cloud_card"] = cloud_card()
    made["cloud_band_back"] = cloud_band(color=LILAC, base=.62, seed=21, shadow_alpha=.15)
    made["cloud_band_front"] = cloud_band(color="#FFFDF8", base=.50, seed=22)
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
