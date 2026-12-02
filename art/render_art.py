"""Arte 2D del prototipo: ilustraciones planas escritas como SVG y exportadas a PNG con alfa.

Uso: uv run --with pymupdf python art/render_art.py
Salida: kiosk-unity/Assets/MM/Resources/Art/*.png  y  art/svg/*.svg
"""
from pathlib import Path

import fitz  # PyMuPDF

ROOT = Path(__file__).resolve().parent
OUT = ROOT.parent / "kiosk-unity" / "Assets" / "MM" / "Resources" / "Art"
SVG_DIR = ROOT / "svg"

# Paleta caribeña colonial
MAG, MAG2 = "#D6246E", "#B01858"
YEL, ORA, COR = "#F6C343", "#F28C28", "#F2665E"
TUR, COB, GRN, GRN2 = "#1FA6A0", "#2E5BA8", "#3E9B4F", "#2C7A3B"
WOOD, WOOD2, CREAM, INK = "#8A5A2B", "#6B4220", "#FFF4DC", "#1D1D1F"

ART = {}

# 1. Sombrero vueltiao: ala con anillos negros y crema, copa con franjas
rings = "".join(
    f'<ellipse cx="200" cy="190" rx="{190 - i * 16}" ry="{58 - i * 4.6}" fill="{INK if i % 2 == 0 else CREAM}"/>'
    for i in range(7))
crown_stripes = "".join(
    f'<path d="M{118 + i * 4},{150 - i * 16} Q200,{140 - i * 16 - 10} {282 - i * 4},{150 - i * 16}" '
    f'stroke="{INK if i % 2 == 0 else CREAM}" stroke-width="9" fill="none"/>' for i in range(6))
ART["hat"] = (400, 260, f'''
<ellipse cx="200" cy="200" rx="192" ry="58" fill="{INK}" opacity=".25"/>
{rings}
<path d="M112,170 Q112,40 200,34 Q288,40 288,170 Q200,196 112,170 Z" fill="{CREAM}"/>
{crown_stripes}
<path d="M112,170 Q200,196 288,170" stroke="{INK}" stroke-width="10" fill="none"/>
<path d="M150,60 Q170,48 190,46" stroke="#FFFFFF" stroke-width="6" opacity=".6" fill="none" stroke-linecap="round"/>
''')

# 2. Arepa de huevo
spots = "".join(f'<ellipse cx="{x}" cy="{y}" rx="{r}" ry="{r * .7}" fill="#C27A1C" opacity=".55"/>'
                for x, y, r in [(90, 90, 9), (150, 70, 7), (200, 100, 10), (120, 130, 8), (230, 140, 6), (70, 140, 6), (180, 150, 9)])
ART["arepa"] = (300, 220, f'''
<ellipse cx="150" cy="122" rx="140" ry="88" fill="#B86E14"/>
<ellipse cx="150" cy="112" rx="136" ry="84" fill="#F0B23C"/>
<ellipse cx="150" cy="104" rx="120" ry="70" fill="#F7C65A"/>
{spots}
<path d="M30,120 Q150,40 270,120 L270,140 Q150,70 30,140 Z" fill="#FFFFFF" opacity=".12"/>
<path d="M210,40 L280,95 L262,118 Q232,96 196,80 Z" fill="#FFF8E8"/>
<circle cx="240" cy="88" r="16" fill="{YEL}"/>
''')

# 3. Tambor alegre
zig = " ".join(f"{40 + i * 30},{110 if i % 2 == 0 else 290}" for i in range(7))
ART["drum"] = (260, 360, f'''
<ellipse cx="130" cy="335" rx="100" ry="18" fill="{INK}" opacity=".25"/>
<path d="M30,90 L45,310 Q130,340 215,310 L230,90 Z" fill="{WOOD}"/>
<path d="M30,90 L45,310 Q80,322 110,326 L100,98 Z" fill="{WOOD2}" opacity=".5"/>
<polyline points="{zig}" stroke="{COR}" stroke-width="9" fill="none" stroke-linejoin="round"/>
<path d="M30,110 Q130,140 230,110" stroke="{INK}" stroke-width="10" fill="none"/>
<path d="M44,290 Q130,318 216,290" stroke="{INK}" stroke-width="10" fill="none"/>
<ellipse cx="130" cy="90" rx="100" ry="30" fill="{CREAM}"/>
<ellipse cx="130" cy="90" rx="100" ry="30" stroke="{INK}" stroke-width="8" fill="none"/>
<ellipse cx="110" cy="84" rx="40" ry="10" fill="#FFFFFF" opacity=".5"/>
''')

# 4. Gaita (flauta con cabeza de cera y pluma)
holes = "".join(f'<circle cx="60" cy="{300 + i * 38}" r="6" fill="{INK}"/>' for i in range(5))
ART["gaita"] = (120, 520, f'''
<rect x="46" y="110" width="28" height="400" rx="12" fill="#5B3A1E"/>
<rect x="50" y="110" width="8" height="400" rx="4" fill="#8C5E35" opacity=".8"/>
{holes}
<path d="M38,120 Q60,70 82,120 Z" fill="{INK}"/>
<path d="M60,90 L58,10 Q76,30 66,92 Z" fill="#E9E1CF"/>
<path d="M60,90 L58,10" stroke="#9C8F78" stroke-width="2"/>
''')

# 5. Maracas cruzadas
def maraca(rot, color, band):
    return f'''<g transform="rotate({rot} 130 170)">
<rect x="122" y="160" width="16" height="130" rx="7" fill="{WOOD}"/>
<ellipse cx="130" cy="110" rx="52" ry="64" fill="{color}"/>
<path d="M82,104 Q130,124 178,104" stroke="{band}" stroke-width="10" fill="none"/>
<path d="M86,132 Q130,150 174,132" stroke="{CREAM}" stroke-width="7" fill="none"/>
<ellipse cx="112" cy="84" rx="14" ry="20" fill="#FFFFFF" opacity=".35"/></g>'''
ART["maracas"] = (260, 320, maraca(-22, COR, YEL) + maraca(22, TUR, MAG))

# 6. Buganvilla (racimo de brácteas)
import math, random
random.seed(7)
bracts = []
for i in range(26):
    cx, cy = 60 + random.random() * 240, 50 + random.random() * 190
    r = 16 + random.random() * 12
    col = random.choice([MAG, MAG, "#E3428A", MAG2])
    for k in range(3):
        a = k * 2.094 + random.random() * .5
        x, y = cx + math.cos(a) * r * .55, cy + math.sin(a) * r * .55
        bracts.append(f'<ellipse cx="{x:.1f}" cy="{y:.1f}" rx="{r * .62:.1f}" ry="{r * .42:.1f}" '
                      f'transform="rotate({math.degrees(a):.0f} {x:.1f} {y:.1f})" fill="{col}"/>')
    bracts.append(f'<circle cx="{cx:.1f}" cy="{cy:.1f}" r="3.2" fill="#FFF6D8"/>')
leaves = "".join(
    f'<path d="M{x},{y} q{dx / 2},-18 {dx},0 q-{dx / 2},18 -{dx},0 Z" fill="{GRN if i % 2 else GRN2}" '
    f'transform="rotate({ang} {x} {y})"/>'
    for i, (x, y, dx, ang) in enumerate([(40, 120, 70, -20), (300, 90, 60, 200), (180, 250, 70, 80),
                                          (60, 230, 60, 30), (290, 230, 60, 150), (170, 30, 60, -70)]))
ART["flowers"] = (360, 290, leaves + "".join(bracts))

# 7. Ponchera de palenquera con frutas
ART["bowl"] = (440, 330, f'''
<ellipse cx="220" cy="300" rx="190" ry="22" fill="{INK}" opacity=".22"/>
<ellipse cx="160" cy="150" rx="70" ry="44" fill="{GRN}" transform="rotate(-25 160 150)"/>
<path d="M150,128 Q200,60 280,96 Q240,110 200,150 Z" fill="{YEL}"/>
<path d="M170,140 Q230,80 300,112 Q260,124 220,160 Z" fill="#F9D86A"/>
<ellipse cx="300" cy="150" rx="62" ry="46" fill="{ORA}"/>
<ellipse cx="290" cy="138" rx="22" ry="12" fill="#FFFFFF" opacity=".3"/>
<circle cx="120" cy="170" r="44" fill="#7A4A2A"/><circle cx="120" cy="170" r="30" fill="#FFF8EE"/>
{"".join(f'<circle cx="{215 + (i % 4) * 16}" cy="{168 + (i // 4) * 14}" r="9" fill="#7B2D6B"/>' for i in range(8))}
<ellipse cx="350" cy="190" rx="40" ry="30" fill="{COR}"/>
<path d="M30,180 Q220,200 410,180 L380,270 Q220,300 60,270 Z" fill="#C9D3DA"/>
<path d="M30,180 Q220,200 410,180" stroke="#E9EEF2" stroke-width="10" fill="none"/>
<path d="M70,210 Q220,232 370,210" stroke="#AEB9C1" stroke-width="5" fill="none"/>
<path d="M80,200 L110,262" stroke="#FFFFFF" stroke-width="10" opacity=".5" stroke-linecap="round"/>
''')

# 8. Banderines (guirnalda superior)
flags = []
cols = [MAG, YEL, TUR, ORA, COB, COR, GRN]
for i in range(13):
    x0 = 10 + i * 82
    y0 = 40 + 30 * math.sin(i / 12 * math.pi)
    y1 = 40 + 30 * math.sin((i + .9) / 12 * math.pi)
    flags.append(f'<path d="M{x0},{y0:.1f} L{x0 + 74},{y1:.1f} L{x0 + 38},{(y0 + y1) / 2 + 92:.1f} Z" fill="{cols[i % 7]}"/>')
    flags.append(f'<path d="M{x0 + 12},{y0 + 8:.1f} L{x0 + 38},{(y0 + y1) / 2 + 60:.1f}" stroke="#FFFFFF" stroke-width="4" opacity=".35"/>')
ART["garland"] = (1080, 170, f'<path d="M0,36 Q540,100 1080,36" stroke="{INK}" stroke-width="4" fill="none"/>' + "".join(flags))

# 9. Esquina de balcón colonial con macetas
balusters = "".join(f'<rect x="{30 + i * 34}" y="300" width="16" height="140" rx="7" fill="{WOOD}"/>'
                    f'<ellipse cx="{38 + i * 34}" cy="370" rx="11" ry="16" fill="{WOOD2}"/>' for i in range(11))
ART["balcony"] = (420, 520, f'''
<rect x="0" y="0" width="420" height="60" fill="{WOOD2}"/>
<rect x="0" y="60" width="420" height="18" fill="{WOOD}"/>
<path d="M0,78 L420,78 L420,96 Q210,120 0,96 Z" fill="{WOOD2}" opacity=".6"/>
<rect x="10" y="280" width="410" height="26" rx="6" fill="{WOOD2}"/>
{balusters}
<rect x="10" y="436" width="410" height="30" rx="6" fill="{WOOD2}"/>
<path d="M30,466 L60,520 L360,520 L400,466 Z" fill="{WOOD}" opacity=".9"/>
<rect x="60" y="230" width="70" height="56" rx="8" fill="#C4552E"/>
<rect x="250" y="230" width="70" height="56" rx="8" fill="#C4552E"/>
''')

# 10. Mariposa amarilla (realismo mágico)
ART["butterfly"] = (140, 110, f'''
<path d="M70,55 Q20,0 8,30 Q0,60 66,62 Z" fill="{YEL}"/>
<path d="M70,55 Q120,0 132,30 Q140,60 74,62 Z" fill="{YEL}"/>
<path d="M68,62 Q30,100 40,104 Q60,108 70,66 Z" fill="#F2A93B"/>
<path d="M72,62 Q110,100 100,104 Q80,108 70,66 Z" fill="#F2A93B"/>
<circle cx="34" cy="34" r="6" fill="#FFF3C4"/><circle cx="106" cy="34" r="6" fill="#FFF3C4"/>
<rect x="66" y="40" width="8" height="48" rx="4" fill="{INK}"/>
<path d="M68,42 Q58,20 52,16 M72,42 Q82,20 88,16" stroke="{INK}" stroke-width="3" fill="none"/>
''')

# 11. Corazón (reacción a la caricia)
ART["heart"] = (100, 90, f'''
<path d="M50,84 C10,56 0,36 8,20 C16,4 40,2 50,22 C60,2 84,4 92,20 C100,36 90,56 50,84 Z" fill="{MAG}"/>
<ellipse cx="30" cy="28" rx="10" ry="7" fill="#FFFFFF" opacity=".5"/>
''')

# 12. Hoja de palma
fronds = "".join(
    f'<path d="M150,{40 + i * 34} q{-90 - i * 4},{20} {-120 - i * 6},{60 + i * 4} q{60},{-30} {120 + i * 6},{-50 - i * 4} Z" fill="{GRN if i % 2 else GRN2}"/>'
    f'<path d="M150,{40 + i * 34} q{90 + i * 4},{20} {120 + i * 6},{60 + i * 4} q{-60},{-30} {-120 - i * 6},{-50 - i * 4} Z" fill="{GRN2 if i % 2 else GRN}"/>'
    for i in range(11))
ART["palm"] = (300, 520, f'<path d="M150,20 L150,500" stroke="#6E8A3A" stroke-width="8"/>{fronds}')

# 13. Cuadrito blanco para confeti (se tiñe en Unity)
ART["dot"] = (32, 32, '<rect x="2" y="2" width="28" height="28" rx="6" fill="#FFFFFF"/>')


def main():
    OUT.mkdir(parents=True, exist_ok=True)
    SVG_DIR.mkdir(parents=True, exist_ok=True)
    for name, (w, h, body) in ART.items():
        svg = f'<svg xmlns="http://www.w3.org/2000/svg" width="{w}" height="{h}" viewBox="0 0 {w} {h}">{body}</svg>'
        (SVG_DIR / f"{name}.svg").write_text(svg, encoding="utf-8")
        doc = fitz.open(stream=svg.encode("utf-8"), filetype="svg")
        scale = 2.0 if max(w, h) < 600 else 1.0
        pix = doc[0].get_pixmap(matrix=fitz.Matrix(scale, scale), alpha=True)
        pix.save(OUT / f"{name}.png")
        print(f"{name:10s} {pix.width}x{pix.height}")
    # hoja de contacto para revisión
    sheet = fitz.open()
    page = sheet.new_page(width=1400, height=1000)
    page.draw_rect(page.rect, color=None, fill=(0.2, 0.25, 0.3))
    x, y, rowh = 20, 20, 0
    for name in ART:
        img = fitz.Pixmap(str(OUT / f"{name}.png"))
        s = min(300 / img.width, 300 / img.height, 1.0)
        w, h = img.width * s, img.height * s
        if x + w > 1380:
            x, y, rowh = 20, y + rowh + 20, 0
        page.insert_image(fitz.Rect(x, y, x + w, y + h), pixmap=img)
        x += w + 20
        rowh = max(rowh, h)
    sheet[0].get_pixmap().save(ROOT / "contact_sheet.png")


if __name__ == "__main__":
    main()
