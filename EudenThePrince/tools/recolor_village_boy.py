"""Makes the New Form's model: Dragalia Lost's Village Boy (c120019_01) in the Prince's colours, into models/new_form.
Each part of his texture keeps its shading: its brightness picks a colour between a few of the Prince's, from dark to light.

Usage: python3 tools/recolor_village_boy.py [--source <dl-model>/public/fbx/c120019_01]
"""
import argparse
import shutil
from pathlib import Path

from PIL import Image, ImageChops, ImageDraw, ImageFilter

NAME = "c120019_01"
OUT = Path(__file__).resolve().parent.parent / "EudenThePrince" / "models" / "new_form"

# Brightness: colour
RED = {0: "1c0206", 60: "5e0510", 110: "a81424", 150: "d0303f", 200: "f06a70"}
WHITE = {0: "3a343c", 90: "8d8690", 170: "d2ccd4", 225: "f6f3f6", 255: "ffffff"}
BLACK = {0: "0c0b0e", 50: "1f1d22", 100: "3a373e", 160: "66616a"}
BLOND = {0: "7a4a10", 45: "b87c1c", 80: "dca636", 115: "efc850", 150: "fbe07a", 185: "fff3b8"}
EYES = {0: "06130f", 60: "0f5a4c", 110: "22a07c", 160: "7fe0b0", 230: "f4fffa", 255: "ffffff"}
SKIN = {0: "120808", 45: "3a2018", 110: "b87468", 155: "d99684", 185: "eeb9a2", 215: "fad8c2", 255: "ffeee0"}
FRINGE = {0: "5a3818", 80: "c48a4c", 115: "dea86c", 160: "eec39a", 200: "fad8c2"}

# The face and its other expressions, each 256 px wide
FACES = [(512, 256)] + [(x, y) for y in (512, 768) for x in (0, 256, 512, 768)]
# His irises in those with open eyes: both ellipses, and where the eyelids cut them
IRISES = {
    (0, 512): ([(61, 119, 81, 147), (139, 119, 159, 147)], 0),
    (512, 256): ([(60, 117, 81, 149), (140, 117, 161, 149)], 0),
    (0, 768): ([(60, 117, 81, 149), (140, 117, 161, 149)], 0),
    (512, 512): ([(60, 121, 81, 150), (140, 121, 161, 150)], 136),
    (512, 768): ([(60, 121, 81, 150), (140, 121, 161, 150)], 136),
}
# In each face
FRINGE_BOX = (0, 40, 240, 160)


def ramp(stops: dict[int, str]) -> list[int]:
    """The red, then the green, then the blue for each brightness."""
    points = [(at, [int(color[i:i + 2], 16) for i in (0, 2, 4)]) for at, color in sorted(stops.items())]
    points.append((256, points[-1][1]))
    table = []
    for channel in range(3):
        for (start, low), (end, high) in zip(points, points[1:]):
            table += [round(low[channel] + (high[channel] - low[channel]) * (v - start) / (end - start)) for v in range(start, end)]
    return table


def mask_of(part: Image.Image, hue=(0, 360), saturation=(0.0, 1.0)) -> Image.Image:
    h, s, _ = part.convert("HSV").split()
    in_hue = h.point([255 if hue[0] <= v * 360 / 255 <= hue[1] else 0 for v in range(256)])
    in_saturation = s.point([255 if saturation[0] <= v / 255 <= saturation[1] else 0 for v in range(256)])
    return ImageChops.multiply(in_hue, in_saturation)


def recolor(image: Image.Image, box, stops, blur=0.6, **colors) -> None:
    """Only the box's pixels in this range of hues (degrees) and saturations."""
    part = image.crop(box)
    mask = mask_of(part, **colors).filter(ImageFilter.GaussianBlur(blur))
    grey = part.convert("L")
    image.paste(Image.merge("RGB", [grey] * 3).point(ramp(stops)), box[:2], mask)


def main() -> None:
    parser = argparse.ArgumentParser(description=__doc__.splitlines()[0])
    parser.add_argument("--source", type=Path, default=Path.home() / "dl-model" / "public" / "fbx" / NAME)
    source = parser.parse_args().source
    image = Image.open(source / f"{NAME}.png").convert("RGB")

    recolor(image, (0, 0, 512, 512), RED, hue=(70, 170), saturation=(0.2, 1.0))
    # Sleeves and collar, without their stitches
    for box in [(93, 155, 219, 356), (450, 300, 512, 512)]:
        recolor(image, box, WHITE, saturation=(0.0, 0.5))
    recolor(image, (0, 416, 341, 512), BLACK)
    recolor(image, (81, 358, 312, 416), BLACK)
    recolor(image, (512, 0, 768, 256), BLOND)
    # Arms and neck
    for box in [(222, 160, 448, 351), (768, 0, 896, 42)]:
        recolor(image, box, SKIN, hue=(8, 40), saturation=(0.15, 0.75))

    for x, y in FACES:
        face = image.crop((x, y, x + 256, y + 256))
        original = face.copy()
        recolor(face, (0, 0, 256, 256), SKIN, hue=(8, 40), saturation=(0.08, 0.75))
        # The hair's shadow on the forehead: the redder, darker part of the skin
        box = FRINGE_BOX
        part = original.crop(box)
        shade = ImageChops.multiply(
            mask_of(part, hue=(8, 30), saturation=(0.45, 0.8)),
            part.convert("L").point([max(0, min(255, (165 - v) * 8)) for v in range(256)])).filter(ImageFilter.GaussianBlur(1.5))
        face.paste(Image.merge("RGB", [part.convert("L")] * 3).point(ramp(FRINGE)), box[:2], shade)
        if (x, y) in IRISES:
            ellipses, top = IRISES[x, y]
            iris = Image.new("L", face.size)
            draw = ImageDraw.Draw(iris)
            for ellipse in ellipses:
                draw.ellipse(ellipse, fill=255)
            draw.rectangle((0, 0, 255, top), fill=0)
            face.paste(Image.merge("RGB", [original.convert("L")] * 3).point(ramp(EYES)), (0, 0), iris.filter(ImageFilter.GaussianBlur(0.6)))
        image.paste(face, (x, y))

    OUT.mkdir(parents=True, exist_ok=True)
    shutil.copyfile(source / f"{NAME}.fbx", OUT / f"{NAME}.fbx")
    image.save(OUT / f"{NAME}.png")


if __name__ == "__main__":
    main()
