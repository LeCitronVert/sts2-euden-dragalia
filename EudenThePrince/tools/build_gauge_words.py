"""Draws the words of the Overdrive Gauges, like Dragalia Lost's, and the icon of the Overdrive powers in the same style: the
enemies' are orange (Break: blue), the players' blue (Break: red). Also makes the players' Break icon, a red version of the
enemies'. Uses one of macOS's fonts.

Usage: python3 tools/build_gauge_words.py
"""
from pathlib import Path

from PIL import Image, ImageChops, ImageDraw, ImageFont, ImageOps

IMAGES = Path(__file__).resolve().parent.parent / "EudenThePrince" / "images"
FONT = ("/System/Library/Fonts/Avenir Next Condensed.ttc", 9)  # Heavy Italic
DRAW = 4  # Drawn that much bigger, then scaled down
CAP_HEIGHT = 42  # Of the capitals in the image, about twice their size on screen
OUTLINE = 7

# Word: (file, colours from the top of the letters to the bottom, outline)
WORDS = {
    "OVERDRIVE!": ("overdrive", ("fff4fa", "f6cfe6", "ffffff"), "682438"),
    "OD!": ("overdrive_short", ("fff4fa", "f6cfe6", "ffffff"), "682438"),  # On small enemies
    "BREAK!": ("break", ("f4fbff", "bfe2ff", "ffffff"), "1c3c78"),
}
PLAYER_WORDS = {
    "OD!": ("overdrive_player", ("f4fbff", "bfe2ff", "ffffff"), "1c3c78"),
    "BREAK!": ("break_player", ("fff6f4", "ffc9c2", "ffffff"), "7a1418"),
}

ICON_WORD = "OD!"
# More contrast than the gauge's: they're seen smaller
ICONS = {
    "enemy_overdrive_power": (("ffffff", "ffd9ee", "ff8fc4", "ffc4e0"), "682438"),
    "overdrive_power": (("ffffff", "d3ecff", "5aaeff", "b4dcff"), "163a80"),
}
RED_ICON = ("break_power", "player_break_power")  # From the first
ICON_SIZES = {"powers": 64, "powers/big": 256}
ICON_OUTLINE = 0.13  # Of the capitals' height
ICON_STRETCH = 1.3  # Taller letters, to fill the square


def rgb(color):
    return tuple(int(color[i:i + 2], 16) for i in (0, 2, 4))


def draw_word(word, colors, outline, cap_height, stroke):
    path, index = FONT
    probe = ImageFont.truetype(path, 1000, index=index).getbbox("E")
    font = ImageFont.truetype(path, round(cap_height * 1000 / (probe[3] - probe[1])), index=index)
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
    return image


def redden(image):
    """The same picture in shades of red. Its brightest parts stay light, and its dark background gets a little red."""
    tones = ImageOps.colorize(image.convert("L"), black="#1a0407", mid="#d3222a", white="#fff0ec", midpoint=120)
    tones.putalpha(image.getchannel("A"))
    return tones


def main():
    for word, (name, colors, outline) in [*WORDS.items(), *PLAYER_WORDS.items()]:
        image = draw_word(word, colors, outline, CAP_HEIGHT * DRAW, OUTLINE * DRAW)
        image = image.resize((image.width // DRAW, image.height // DRAW), Image.LANCZOS)
        image.save(IMAGES / "gauge" / f"{name}.png")
        print(name, image.size)

    for name, icon_colors in ICONS.items():
        word = draw_word(ICON_WORD, *icon_colors, 800, round(800 * ICON_OUTLINE))
        word = word.crop(word.getbbox())
        for folder, size in ICON_SIZES.items():
            width = size - 2 * round(size / 64)
            fitted = word.resize((width, round(word.height * width / word.width * ICON_STRETCH)), Image.LANCZOS)
            icon = Image.new("RGBA", (size, size))
            icon.paste(fitted, ((size - fitted.width) // 2, (size - fitted.height) // 2))
            icon.save(IMAGES / folder / f"{name}.png")
            print(folder, name, icon.size, fitted.size)

    source, name = RED_ICON
    for folder in ICON_SIZES:
        redden(Image.open(IMAGES / folder / f"{source}.png").convert("RGBA")).save(IMAGES / folder / f"{name}.png")


if __name__ == "__main__":
    main()
