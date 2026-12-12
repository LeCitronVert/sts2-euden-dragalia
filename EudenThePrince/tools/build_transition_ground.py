"""Draws the meadow the Prince runs on in his start-of-run transition (AdventureTransition.cs), in the colors of the character
select background: images/transition/ground.png, as wide as the screen.

Usage: python3 tools/build_transition_ground.py (needs Pillow and numpy)
"""
from pathlib import Path

import numpy as np
from PIL import Image, ImageDraw

OUT = Path(__file__).resolve().parent.parent / "EudenThePrince" / "images" / "transition" / "ground.png"
WIDTH, HEIGHT = 1920, 420
EDGE = 22  # Average height of the grass' edge, from the top
SCALE = 2  # Drawn larger, then reduced
LIGHT, MIDDLE, DARK = (np.array(c, float) for c in ((196, 214, 92), (132, 182, 74), (58, 122, 58)))


def blotches(random, width, height, cells_x, cells_y):
    """Soft noise, from 0 to 1."""
    small = Image.fromarray((random.random((cells_y, cells_x)) * 255).astype(np.uint8))
    return np.asarray(small.resize((width, height), Image.BICUBIC)) / 255


def main():
    random = np.random.default_rng(7)
    w, h, edge = WIDTH * SCALE, HEIGHT * SCALE, EDGE * SCALE
    x = np.arange(w) / SCALE
    top = edge + SCALE * (5 * np.sin(x / 170) + 3 * np.sin(x / 67 + 1))

    depth = np.clip((np.arange(h)[:, None] - top) / (h - edge), 0, 1)
    shade = np.clip(depth * 1.9 + 0.5 * (blotches(random, w, h, 26, 9) - 0.5) + 0.22 * (blotches(random, w, h, 90, 40) - 0.5), 0, 1)
    shade = (np.round(shade * 9) / 9 * 0.5 + shade * 0.5)[..., None]  # Brush strokes
    color = np.where(shade < 0.5, LIGHT + (MIDDLE - LIGHT) * shade * 2, MIDDLE + (DARK - MIDDLE) * (shade * 2 - 1))
    alpha = (np.arange(h)[:, None] >= top) * 255.0
    image = Image.fromarray(np.dstack([color, alpha]).astype(np.uint8), "RGBA")

    draw = ImageDraw.Draw(image)
    for _ in range(1500):  # Blades along the edge
        at = random.integers(0, w)
        size, lean = random.uniform(5, 15) * SCALE, random.uniform(-5, 5) * SCALE
        tint = LIGHT + (MIDDLE - LIGHT) * random.uniform(0, 0.9)
        base = top[at] + 4 * SCALE
        draw.polygon([(at - 2 * SCALE, base), (at + 2 * SCALE, base), (at + lean, base - size)], fill=(*tint.astype(int), 255))
    for _ in range(420):  # Tufts and flowers, larger closer
        at, near = random.integers(0, w), random.uniform(0.04, 0.9)
        y, size = edge + near * (h - edge), (4 + 9 * near) * SCALE
        if random.random() < 0.3:
            r = size * 0.22
            draw.ellipse((at - r, y - r, at + r, y + r), fill=(250, 250, 235, 255))
            continue
        tint = tuple((MIDDLE + (DARK - MIDDLE) * min(near * 1.5, 1) * 1.1).clip(0, 255).astype(int))
        for lean in (-0.6, 0, 0.6):
            draw.polygon([(at + (lean - 0.15) * size, y), (at + (lean + 0.15) * size, y), (at + lean * 1.7 * size, y - size)], fill=(*tint, 255))

    OUT.parent.mkdir(parents=True, exist_ok=True)
    image.resize((WIDTH, HEIGHT), Image.LANCZOS).save(OUT)
    print(OUT)


if __name__ == "__main__":
    main()
