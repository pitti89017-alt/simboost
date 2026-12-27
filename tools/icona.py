"""Disegna l'icona di SimBoost (le tre strisce del logo). Serve Pillow: python3 tools/icona.py"""
from pathlib import Path
from PIL import Image, ImageDraw

SIZES = [16, 20, 24, 32, 40, 48, 64, 128, 256]
BACK, EDGE, RED = (20, 22, 27, 255), (58, 62, 72, 255), (255, 59, 48)


def draw(size):
    scale = 8
    s = size * scale
    image = Image.new("RGBA", (s, s))
    ImageDraw.Draw(image).rounded_rectangle(
        [0, 0, s - 1, s - 1], radius=s * 0.22, fill=BACK,
        outline=EDGE, width=max(scale, s // 64))
    # Tre strisce inclinate, sempre più sbiadite. Sotto i 24 px sono più piene, per non impastarsi.
    small = size < 24
    width, gap = (0.19, 0.07) if small else (0.16, 0.08)
    top, bottom, slant = (0.18, 0.82, 0.17) if small else (0.22, 0.78, 0.17)
    x = (1 - (3 * width + 2 * gap + slant)) / 2
    for alpha in (255, 180, 115):
        layer = Image.new("RGBA", (s, s))
        points = [(x + slant, top), (x + slant + width, top), (x + width, bottom), (x, bottom)]
        ImageDraw.Draw(layer).polygon([(a * s, b * s) for a, b in points], fill=(*RED, alpha))
        image = Image.alpha_composite(image, layer)
        x += width + gap
    return image.resize((size, size), Image.LANCZOS)


images = [draw(size) for size in SIZES]
target = Path(__file__).parent.parent / "src/SimBoost.App/Assets/simboost.ico"
images[-1].save(target, sizes=[(n, n) for n in SIZES], append_images=images[:-1])
print(target)
