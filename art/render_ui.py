"""Piezas de interfaz en papel, 1:1 con la galería (docs/journal/galeria): banderines de idioma (H1), fichas de caras
(G1), pétalo del obturador (F2), tarjeta y pinza de la polaroid (F3), silueta guía con mapa de distancias (E3/H3) y
tarjetas del acordeón (E4).

Uso: uv run --with pillow --with numpy --with scipy python art/render_ui.py
Salida: kiosk-unity/Assets/MM/Resources/Paper/ui_*.png
"""
import math
from pathlib import Path

import numpy as np
from PIL import Image, ImageDraw, ImageFont, ImageFilter
from scipy import ndimage

from render_paper import OUT, ART, flat, shadow_under, pad, grain, mask_from_polys
from render_scenes import compose, bezier_path, shape_mask, SS

FONTS = Path(__file__).resolve().parent.parent / "kiosk-unity" / "Assets" / "MM" / "Resources" / "Fonts"
INK = "#2C3442"


def font(size, bold=True):
    return ImageFont.truetype(str(FONTS / ("Fredoka-SemiBold.ttf" if bold else "Fredoka-Medium.ttf")), int(size))


def text_center(img, cx, y, txt, f, color=INK, alpha=255):
    d = ImageDraw.Draw(img)
    w = d.textlength(txt, font=f)
    r, g, b = tuple(int(color.lstrip("#")[i:i + 2], 16) for i in (0, 2, 4))
    d.text((cx - w / 2, y), txt, font=f, fill=(r, g, b, alpha))


# ---------------------------------------------------------------- H1 · banderines de idioma
def pennant(color, big, small, k=4.0):
    """Banderín de la galería: M2,0 H72 V102 L37,80 L2,102 Z (74×104), contorno blanco 2 px, grano, texto."""
    pts = [(2, 0), (72, 0), (72, 102), (37, 80), (2, 102)]
    w, h = int(74 * k), int(104 * k)
    piece = Image.new("RGBA", (w, h), (0, 0, 0, 0))
    m = shape_mask((w, h), "poly", [(x * k, y * k) for x, y in pts])
    dil = m.filter(ImageFilter.MaxFilter(int(2 * k) | 1))
    piece = Image.alpha_composite(piece, flat(dil, "#FFFFFF", grain_amount=.01))
    piece = Image.alpha_composite(piece, flat(m, color, seed=3))
    text_center(piece, w / 2, 20 * k - 4 * k, big, font(24 * k))
    text_center(piece, w / 2, 50 * k, small, font(9 * k, bold=False), alpha=190)
    p = int(12 * k)
    return shadow_under(pad(piece, p, p, p, p + int(4 * k)), k, "piece", "warm")


def cord(k=4.0):
    """Cordel: M-5,48 Q135,82 275,48 en 270×90, trazo blanco 1.5 px al 90 %."""
    w, h = int(270 * k), int(90 * k)
    im = Image.new("RGBA", (w * 2, h * 2), (0, 0, 0, 0))
    d = ImageDraw.Draw(im)
    pts = []
    for i in range(61):
        t = i / 60
        x = (1 - t) ** 2 * -5 + 2 * (1 - t) * t * 135 + t * t * 275
        y = (1 - t) ** 2 * 48 + 2 * (1 - t) * t * 82 + t * t * 48
        pts.append((x * k * 2, y * k * 2))
    d.line(pts, fill=(255, 255, 255, 230), width=int(1.5 * k * 2), joint="curve")
    return im.resize((w, h), Image.LANCZOS)


# ---------------------------------------------------------------- G1 · fichas de caras
def face_chip(color, kind, k=4.0):
    """Ficha .chipf: círculo de papel de 50 px con la cara de faceSVG (24×24 escalada a 36 px)."""
    d0 = int(50 * k)
    m = shape_mask((d0, d0), "ellipse", (0, 0, d0, d0))
    chip = flat(m, color, seed=5 + kind)
    im = Image.new("RGBA", (d0 * SS, d0 * SS), (0, 0, 0, 0))
    d = ImageDraw.Draw(im)
    s = 36 * k / 24 * SS
    ox = oy = (d0 * SS - 24 * s) / 2
    P = lambda x, y: (ox + x * s, oy + y * s)
    lw = int(1.7 * s)
    ink = (44, 52, 66, 255)
    for cx in (9, 15):
        x, y = P(cx, 10.5)
        r = 1.2 * s
        d.ellipse((x - r, y - r, x + r, y + r), fill=ink)

    def quad(p0, c, p1, n=20):
        out = []
        for i in range(n + 1):
            t = i / n
            out.append(P((1 - t) ** 2 * p0[0] + 2 * (1 - t) * t * c[0] + t * t * p1[0], (1 - t) ** 2 * p0[1] + 2 * (1 - t) * t * c[1] + t * t * p1[1]))
        return out
    if kind == 0:
        d.line(quad((8, 17.2), (12, 13), (16, 17.2)), fill=ink, width=lw, joint="curve")
        d.line([P(7, 8.8), P(10, 7.6)], fill=ink, width=lw); d.line([P(17, 8.8), P(14, 7.6)], fill=ink, width=lw)
    elif kind == 1:
        d.line([P(8.5, 16), P(15.5, 16)], fill=ink, width=lw)
    elif kind == 2:
        d.line(quad((8, 14.5), (12, 18.3), (16, 14.5)), fill=ink, width=lw, joint="curve")
    else:
        d.polygon(quad((7.5, 13.5), (12, 20), (16.5, 13.5)), fill=ink)
    face = im.resize((d0, d0), Image.LANCZOS)
    chip = Image.alpha_composite(chip, face)
    p = int(10 * k)
    return shadow_under(pad(chip, p, p, p, p + int(7 * k)), k, "pl", "warm")


# ---------------------------------------------------------------- F2 · pétalo del obturador
def petal_tri():
    """Pétalo blanco con grano (se tiñe en Unity): triángulo con vértice en el centro y abertura de ±0.44 rad."""
    w, h = 1024, int(1024 * math.tan(.44)) * 2
    m = mask_from_polys((w, h), fill_polys=[[(0, h / 2), (w, 0), (w, h)]])
    return flat(m, "#FFFFFF", seed=9, grain_amount=.04)


# ---------------------------------------------------------------- F3 · tarjeta de papel y pinza
def card(size=256, radius=16, color="#FFFDF8"):
    """Tarjeta para 9-slice: papel con grano y la sombra de .paper (0 1px 1px, 0 7px 14px −5px)."""
    k = 4.0
    m = Image.new("L", (size * SS, size * SS), 0)
    ImageDraw.Draw(m).rounded_rectangle((0, 0, size * SS - 1, size * SS - 1), radius * SS, fill=255)
    m = m.resize((size, size), Image.LANCZOS)
    p = int(10 * k)
    return shadow_under(pad(flat(m, color, seed=21), p, p, p, p + int(7 * k)), k, "pl", "warm")


def clip(k=4.0):
    w, h = int(24 * k), int(30 * k)
    m = Image.new("L", (w * SS, h * SS), 0)
    ImageDraw.Draw(m).rounded_rectangle((0, 0, w * SS - 1, h * SS - 1), 4 * k * SS, fill=255)
    m = m.resize((w, h), Image.LANCZOS)
    p = int(6 * k)
    return shadow_under(pad(flat(m, "#F5A99F", seed=22), p, p, p, p + int(3 * k)), k, "piece", "warm")


# ---------------------------------------------------------------- E3/H3 · silueta guía
BODY = [(135, 132), ((114, 132), (101, 149), (101, 171)), ((101, 190), (110, 204), (123, 211)),
        ((123, 211), (123, 228), (123, 228)), ((90, 233), (62, 248), (52, 285)), ((52, 285), (40, 480), (40, 480)),
        ((40, 480), (230, 480), (230, 480)), ((230, 480), (218, 285), (218, 285)), ((208, 248), (180, 233), (147, 228)),
        ((147, 228), (147, 211), (147, 211)), ((160, 204), (169, 190), (169, 171)), ((169, 149), (156, 132), (135, 132))]


def silhouette(k=2.0):
    """Dos texturas de pantalla completa (270×480 escalado): contorno punteado blanco con relleno al 12 % (ghost) y
    mapa de distancias (R = 0 en el borde → 1 en lo más profundo; A = dentro) para que se coloree desde la línea guía."""
    w, h = int(270 * k), int(480 * k)
    pts = [(x * k, y * k) for x, y in bezier_path(BODY, steps=24)]
    m = shape_mask((w, h), "poly", pts)
    ghost = Image.new("RGBA", (w, h), (0, 0, 0, 0))
    fill = Image.new("RGBA", (w, h), (255, 255, 255, 31))
    ghost.paste(fill, (0, 0), m)
    big = Image.new("RGBA", (w * SS, h * SS), (0, 0, 0, 0))
    d = ImageDraw.Draw(big)
    # trazo punteado 7/6 px de maqueta, 2.5 px de ancho
    acc, on = 0.0, True
    dash, gap = 7 * k * SS, 6 * k * SS
    sp = [(x * SS, y * SS) for x, y in pts]
    for (x0, y0), (x1, y1) in zip(sp, sp[1:]):
        L = math.hypot(x1 - x0, y1 - y0)
        pos = 0.0
        while pos < L:
            seg = (dash if on else gap) - acc
            step = min(seg, L - pos)
            if on:
                a = (x0 + (x1 - x0) * pos / L, y0 + (y1 - y0) * pos / L)
                b = (x0 + (x1 - x0) * (pos + step) / L, y0 + (y1 - y0) * (pos + step) / L)
                d.line([a, b], fill=(255, 255, 255, 255), width=int(2.5 * k * SS))
            pos += step
            acc += step
            if acc >= (dash if on else gap) - 1e-6:
                acc, on = 0.0, not on
    ghost = Image.alpha_composite(ghost, big.resize((w, h), Image.LANCZOS))
    inside = np.asarray(m, np.float32) / 255 > .5
    dist = ndimage.distance_transform_edt(inside)
    dist = dist / max(dist.max(), 1)
    r = (np.sqrt(dist) * 255).astype(np.uint8)          # raíz: el relleno avanza más parejo hacia el centro
    sdf = np.dstack([r, r, r, (np.asarray(m)).astype(np.uint8)])
    return ghost, Image.fromarray(sdf, "RGBA")


# ---------------------------------------------------------------- E4 · tarjetas del acordeón
def wave_layer(w, h, color, amp, n, seed, k):
    import random
    rnd = random.Random(seed)
    p1 = rnd.random() * 6.28
    top = [(x, amp * k + amp * k * math.sin(x / w * n * 6.283 + p1)) for x in range(0, w + 1, 6)]
    return [("poly", top + [(w, h), (0, h)], color)]


def chapter_card(art_name, small, title, sky, layers, k=2.0):
    """Tarjeta de capítulo (.ccard): cielo, sol con halo, tres capas de paisaje y el arte; título arriba."""
    w, h = int(270 * k), int(480 * k)
    img = flat(Image.new("L", (w, h), 255), sky, seed=31)
    sun = Image.new("L", (w, h), 0)
    ImageDraw.Draw(sun).ellipse((86 * k, 186 * k, 184 * k, 284 * k), fill=255)
    halo = flat(sun, "#FFF1D6", seed=32); halo.putalpha(sun.point(lambda v: int(v * .35)))
    img = Image.alpha_composite(img, halo)
    sun2 = Image.new("L", (w, h), 0)
    ImageDraw.Draw(sun2).ellipse((96 * k, 196 * k, 174 * k, 274 * k), fill=255)
    img = Image.alpha_composite(img, flat(sun2, "#FFE3B8", seed=33))

    def band(color, hh, amp, n, seed):
        band_img = Image.new("RGBA", (w, int(hh * k)), (0, 0, 0, 0))
        m = shape_mask((w, int(hh * k)), "poly", wave_layer(w, int(hh * k), color, amp, n, seed, k)[0][1])
        layer = shadow_under(flat(m, color, seed=seed), k, "pl", "warm")
        full = Image.new("RGBA", (w, h), (0, 0, 0, 0))
        full.alpha_composite(layer, (0, h - int(hh * k)))
        return full
    img = Image.alpha_composite(img, band(layers[0], 160, 9, 2, 51))
    a = Image.open(ART / f"{art_name}.png").convert("RGBA")
    arr = np.asarray(a, np.float32) / 255
    lum = (arr[..., :3] @ np.array([.299, .587, .114], np.float32))[..., None]
    arr[..., :3] = np.clip((lum + (arr[..., :3] - lum) * .7) * 1.07, 0, 1)
    a = Image.fromarray((arr * 255).astype(np.uint8), "RGBA")
    aw = int(130 * k)
    a = a.resize((aw, int(a.height * aw / a.width)), Image.LANCZOS)
    img.alpha_composite(a, (int(70 * k), int(262 * k + 90 * k) - a.height))
    img = Image.alpha_composite(img, band(layers[1], 110, 8, 2.7, 52))
    img = Image.alpha_composite(img, band(layers[2], 60, 6, 3.2, 53))
    text_center(img, w / 2, 70 * k, small, font(12 * k, bold=False), alpha=200)
    text_center(img, w / 2, 90 * k, title, font(30 * k))
    return img


def main():
    made = {
        "ui_pen_es": pennant("#F5A99F", "ES", "Español"),
        "ui_pen_en": pennant("#A8DADC", "EN", "English"),
        "ui_cord": cord(),
        "ui_petal": petal_tri(),
        "ui_card": card(),
        "ui_clip": clip(),
    }
    for i, col in enumerate(["#F5A99F", "#FCE7A2", "#A8DADC", "#B9E3C6"]):
        made[f"ui_face_{i}"] = face_chip(col, i)
    ghost, sdf = silhouette()
    made["ui_ghost"] = ghost
    made["ui_ghost_sdf"] = sdf
    cards = {
        "party": ("drum", "Fiesta del Caribe", "Caribbean Party", "#FFE9D6", ("#F7C6C0", "#F5A99F", "#E99A8F")),
        "story": ("galleon", "Viaje a 1741", "Journey to 1741", "#DDF1F4", ("#BFE6EA", "#8FCAD3", "#7BB6D6")),
        "outfit": ("skirt", "Traje de época", "Period outfit", "#FBE7EF", ("#F6C4D8", "#E9A9C3", "#D98FB0")),
        "iguana": ("hat", "Iguanas y vueltiao", "Iguanas & vueltiao", "#E6F4E4", ("#B5E3CB", "#9ED8B4", "#86C995")),
    }
    for key, (art, es, en, sky, layers) in cards.items():
        made[f"ui_ccard_{key}_es"] = chapter_card(art, "Experiencia", es, sky, layers)
        made[f"ui_ccard_{key}_en"] = chapter_card(art, "Experience", en, sky, layers)
    for name, im in made.items():
        im.save(OUT / f"{name}.png", optimize=True)
        print(f"{name:20s} {im.width}x{im.height}")


if __name__ == "__main__":
    main()
