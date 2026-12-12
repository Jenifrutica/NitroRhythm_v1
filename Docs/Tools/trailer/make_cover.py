#!/usr/bin/env python3
"""
Portada y cartel de NitroRhythm: compone el logo (Orbitron con brillo neón), el eslogan y los
créditos sobre los renders del juego hechos por GameplayEvidenceCapture.CaptureKeyArt.

  python3 make_cover.py <carpeta_keyart> <carpeta_salida>
"""
import sys
from pathlib import Path

from PIL import Image, ImageDraw, ImageFilter, ImageFont

SRC = Path(sys.argv[1])
OUT = Path(sys.argv[2])
ROOT = Path(__file__).resolve().parents[3]
ORBITRON = str(ROOT / "Assets" / "Fonts" / "Orbitron.ttf")
RAJDHANI = str(ROOT / "Assets" / "Fonts" / "Rajdhani-Bold.ttf")
CYAN, PINK, GOLD = (51, 204, 255), (255, 77, 191), (255, 199, 38)


def gradient(size, top_alpha, bottom_alpha, start=0.0):
    w, h = size
    g = Image.new("L", (1, h))
    for y in range(h):
        t = max(0.0, (y / h - start) / max(1e-6, 1 - start))
        g.putpixel((0, y), int(top_alpha + (bottom_alpha - top_alpha) * t))
    return g.resize((w, h))


def glow_text(base, xy, text, font, color, spacing=0, glow=18, anchor="mm"):
    layer = Image.new("RGBA", base.size, (0, 0, 0, 0))
    d = ImageDraw.Draw(layer)
    d.text(xy, text, font=font, fill=color + (255,), anchor=anchor, spacing=spacing)
    halo = layer.filter(ImageFilter.GaussianBlur(glow))
    base.alpha_composite(halo)
    base.alpha_composite(halo)
    base.alpha_composite(layer)


def spaced(text, n=1):
    return (" " * n).join(text)


def remove_sky_streaks(img):
    """Thin vertical markers in the sky (beat lines seen edge-on): blend them with their neighbours."""
    import numpy as np
    a = np.asarray(img).astype(np.float32)
    h = a.shape[0]
    sky = a[: int(h * 0.55)]
    lum = sky[..., :3].mean(axis=2)
    side = (np.roll(lum, 8, axis=1) + np.roll(lum, -8, axis=1)) / 2
    score = np.abs(lum - side).mean(axis=0)
    cols = np.where(score > score.mean() + 6 * score.std())[0]
    for c in cols:
        lo, hi = max(0, c - 8), min(a.shape[1] - 1, c + 8)
        for x in range(max(0, c - 3), min(a.shape[1], c + 4)):
            k = (x - lo) / max(1, hi - lo)
            a[: int(h * 0.55), x] = a[: int(h * 0.55), lo] * (1 - k) + a[: int(h * 0.55), hi] * k
    return Image.fromarray(a.clip(0, 255).astype("uint8"), img.mode)


def compose(name, out_name, logo_y, logo_size, tag_y, foot_y, layout):
    img = remove_sky_streaks(Image.open(SRC / name).convert("RGBA"))
    w, h = img.size
    # Darken top and bottom for the type, keep the karts bright in the middle.
    shade = Image.new("RGBA", img.size, (4, 2, 14, 0))
    shade.putalpha(gradient(img.size, 0, 215, start=0.55))
    img.alpha_composite(shade)
    top = Image.new("RGBA", img.size, (4, 2, 14, 0))
    top.putalpha(gradient(img.size, 0, 170, start=0.0).transpose(Image.FLIP_TOP_BOTTOM).point(lambda v: v if v > 0 else 0))
    top.putalpha(top.getchannel("A").point(lambda v: max(0, v - 60)))
    img.alpha_composite(top)
    if layout == "tall":
        img.alpha_composite(Image.new("RGBA", img.size, (4, 2, 14, 60)))

    title = ImageFont.truetype(ORBITRON, logo_size)
    glow_text(img, (w // 2, logo_y), spaced("NITRO"), title, CYAN, glow=int(logo_size * 0.12))
    glow_text(img, (w // 2, logo_y + int(logo_size * 1.05)), spaced("RHYTHM"), title, PINK, glow=int(logo_size * 0.12))

    tag = ImageFont.truetype(RAJDHANI, int(logo_size * 0.30))
    glow_text(img, (w // 2, tag_y), "CARRERAS AL RITMO DE TU MÚSICA", tag, (255, 255, 255), glow=8)
    plat = ImageFont.truetype(RAJDHANI, int(logo_size * 0.22))
    glow_text(img, (w // 2, tag_y + int(logo_size * 0.42)), "WINDOWS  ·  LINUX  ·  MACOS  ·  WEB", plat, GOLD, glow=6)
    foot = ImageFont.truetype(RAJDHANI, int(logo_size * 0.16))
    d = ImageDraw.Draw(img)
    d.text((w // 2, foot_y), "Jenifer Daniela Urbano Córdoba  ·  SENA  ·  Desarrollo de Videojuegos y Entornos Interactivos",
           font=foot, fill=(185, 192, 214, 255), anchor="mm")

    OUT.mkdir(parents=True, exist_ok=True)
    rgb = img.convert("RGB")
    rgb.save(OUT / f"{out_name}.png", optimize=True)
    rgb.resize((w // 2, h // 2), Image.LANCZOS).save(OUT / f"{out_name}_web.jpg", quality=90)
    print("OK", OUT / f"{out_name}.png", rgb.size)


compose("keyart_5_wide.jpg", "NitroRhythm_portada", logo_y=300, logo_size=240, tag_y=1820, foot_y=2085, layout="wide")
compose("keyart_5_tall.jpg", "NitroRhythm_cartel", logo_y=520, logo_size=300, tag_y=3330, foot_y=3730, layout="tall")
