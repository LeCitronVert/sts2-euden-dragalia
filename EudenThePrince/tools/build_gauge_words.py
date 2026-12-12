"""Draws the words of the enemies' Overdrive Gauge, like Dragalia Lost's. Uses one of macOS's fonts.

Usage: python3 tools/build_gauge_words.py
"""
from pathlib import Path

from PIL import Image, ImageChops, ImageDraw, ImageFont, ImageOps

OUT = Path(__file__).resolve().parent.parent / "EudenThePrince" / "images" / "gauge"
FONT = ("/System/Library/Fonts/Avenir Next Condensed.ttc", 9)  # Heavy Italic
DRAW = 4  # Drawn that much bigger, then scaled down
CAP_HEIGHT = 42  # Of the capitals in the image, about twice their size on screen
OUTLINE = 7

# Word: (file, colours from the top of the letters to the bottom, outline)
WORDS = {
    "OVERDRIVE!": ("overdrive", ("fff4fa", "f6cfe6", "ffffff"), "682438"),
    "BREAK!": ("break", ("f4fbff", "bfe2ff", "ffffff"), "1c3c78"),
}


def rgb(color):
    return tuple(int(color[i:i + 2], 16) for i in (0, 2, 4))


def main():
    path, index = FONT
    probe = ImageFont.truetype(path, 1000, index=index).getbbox("E")
    font = ImageFont.truetype(path, round(CAP_HEIGHT * DRAW * 1000 / (probe[3] - probe[1])), index=index)
    for word, (name, colors, outline) in WORDS.items():
        stroke = OUTLINE * DRAW
        left, top, right, bottom = font.getbbox(word, stroke_width=stroke)
        size, at = (right - left, bottom - top), (-left, -top)

        letters = Image.new("L", size)
        ImageDraw.Draw(letters).text(at, word, font=font, fill=255)
        _, first, _, last = letters.getbbox()
        gradient = Image.new("RGB", size)
        draw = ImageDraw.Draw(gradient)
        for y in range(size[1]):
            part = min(max((y - first) / (last - first), 0), 1) * (len(colors) - 1)
            i = min(int(part), len(colors) - 2)
            draw.line([(0, y), (size[0], y)],
                      tuple(round(a + (b - a) * (part - i)) for a, b in zip(rgb(colors[i]), rgb(colors[i + 1]))))

        shape = Image.new("L", size)
        ImageDraw.Draw(shape).text(at, word, font=font, fill=255, stroke_width=stroke, stroke_fill=255)
        # The outline also fills the holes it leaves inside the letters
        outside = ImageOps.expand(shape.point(lambda v: 255 if v else 0), border=1, fill=0)
        ImageDraw.floodfill(outside, (0, 0), 128)
        holes = ImageOps.crop(outside, border=1).point(lambda v: 255 if v == 0 else 0)
        shape = ImageChops.lighter(shape, holes)

        image = Image.new("RGB", size, rgb(outline))
        image.paste(gradient, mask=letters)
        image.putalpha(shape)
        image = image.resize((size[0] // DRAW, size[1] // DRAW), Image.LANCZOS)
        image.save(OUT / f"{name}.png")
        print(name, image.size)


if __name__ == "__main__":
    main()
