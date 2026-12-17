"""Imports the art dropped in a folder (files named after the power, relic or card):
- powers: trimmed and fit into images/powers (64x64) and images/powers/big (256x256)
- relics: the same into images/relics (94x94, with a white outline made from its shape) and images/relics/big (256x256)
- cards: cropped into images/card_portraits (250x190) and images/card_portraits/big (1000x760)
- the pactstones (four of them on a dark grid): one is cut out for the energy icons and the energy counter

Usage: python3 tools/import_art.py <folder>
"""
import sys
from pathlib import Path

from PIL import Image, ImageChops, ImageDraw, ImageFilter

IMAGES = Path(__file__).resolve().parent.parent / "EudenThePrince" / "images"

# File: powers using it
POWERS = {
    "burn": ["burn"],
    "dragon_mastery": ["dragon_mastery"],
    "dragon_haste": ["dragon_haste"],
    "gauge_shredder": ["gauge_shredder"],
    "gauge_punisher": ["gauge_punisher"],
    "break": ["break", "player_break"],
    "shapeshifted": ["shapeshifted"],
    "life_shield": ["life_shield"],
    "paralysis": ["paralysis"],
    "limit_breaker": ["limit_breaker"],
    "force_strike_up": ["force_strike_up"],
    "burning_punisher": ["burning_punisher"],
    "poisoned_punisher": ["poisoned_punisher"],
    "affliction_punisher": ["affliction_punisher"],
    "paralysis_punisher": ["paralysed_punisher"],
    "daughter_of_chaos": ["daughter_of_chaos"],
    "dark_dementia": ["dark_dementia"],
    "heavens_binding": ["heavens_binding"],
    "pompom_pump": ["pom_pom_pump"],
    "alliance_trigger": ["alliance_trigger"],
    "blade_formation": ["blade_formation"],
    "skill_shift": ["skill_shift"],
    "charge": ["charges"],
    "vivifying_star": ["vivifying_star"],
    "angelic_declaration": ["angelic_declaration"],
    "new_form": ["new_form"],
}
RELICS = ["shining_pact", "brilliant_dragalia"]
# Card: where the middle of the crop is, from 0 (left) to 1 (right)
CARDS = {"dragon_and_tamer": 0.66, "give_me_your_wounded": 0.5, "flash_of_genius": 0.45}

PACTSTONES = "energy_pactstones"
PACTSTONE = (12, 327, 313, 627)  # The gold one, the Prince's color
BACKGROUND = (38, 38, 38)
STONE_OUTLINE = (38, 24, 20)
GLOW = (255, 205, 92)


def save(image, *path):
    path = IMAGES.joinpath(*path)
    path.parent.mkdir(parents=True, exist_ok=True)
    image.save(path)
    print(path.relative_to(IMAGES), image.size)


def fit(image, size, margin):
    """Trimmed, then centered in a square."""
    image = image.crop(image.getchannel("A").getbbox())
    inner = size - 2 * margin
    scale = inner / max(image.size)
    image = image.resize([max(1, round(side * scale)) for side in image.size], Image.LANCZOS)
    square = Image.new("RGBA", (size, size))
    square.paste(image, ((size - image.width) // 2, (size - image.height) // 2))
    return square


def grow(alpha, radius):
    """The shape, wider by that many pixels, with round corners."""
    big = alpha.resize((alpha.width * 2, alpha.height * 2), Image.LANCZOS)
    disc = Image.new("L", (radius * 4 + 1,) * 2)
    ImageDraw.Draw(disc).ellipse((0, 0, radius * 4, radius * 4), fill=255)
    out = big.copy()
    for y in range(disc.height):
        for x in range(disc.width):
            edge = disc.getpixel((x, y)) and not all(
                disc.getpixel((min(max(x + a, 0), disc.width - 1), min(max(y + b, 0), disc.height - 1)))
                for a, b in ((1, 0), (-1, 0), (0, 1), (0, -1)))
            if edge or x in (0, disc.width - 1) and disc.getpixel((x, y)):
                out = ImageChops.lighter(out, ImageChops.offset(big, x - 2 * radius, y - 2 * radius))
    return out.resize(alpha.size, Image.LANCZOS)


def crop_card(image, middle):
    width = min(image.width, round(image.height * 1000 / 760))
    height = min(image.height, round(width * 760 / 1000))
    left = round(min(max(image.width * middle - width / 2, 0), image.width - width))
    top = (image.height - height) // 2
    return image.crop((left, top, left + width, top + height))


def cut_pactstone(image):
    """Without its background: its edges are mixed with it, so what's left of it is removed from their color."""
    image = image.convert("RGB").crop(PACTSTONE)
    stone = Image.new("RGBA", image.size)
    for y in range(image.height):
        for x in range(image.width):
            color = image.getpixel((x, y))
            distance = max(abs(a - b) for a, b in zip(color, BACKGROUND))
            alpha = min(max((distance - 14) / 60, 0), 1)
            if alpha > 0:
                color = [min(max(round(b + (a - b) / alpha), 0), 255) for a, b in zip(color, BACKGROUND)]
                stone.putpixel((x, y), (*color, round(alpha * 255)))
    return stone.crop(stone.getchannel("A").point(lambda v: 255 if v > 60 else 0).getbbox())


def outlined(stone, size, width):
    """The stone in a square, with a dark outline like the game's energy icons. Drawn at four times the size."""
    big = fit(stone, size * 4, round(width * 4) + 2)
    alpha = big.getchannel("A")
    shape = grow(alpha, round(width * 4))
    image = Image.new("RGBA", big.size, (*STONE_OUTLINE, 0))
    image.putalpha(shape)
    image.alpha_composite(big)
    return image.resize((size, size), Image.LANCZOS)


def rays(size, count, inner, outer, width):
    """Soft rays from the center, that the counter turns behind the stone."""
    import math
    scale = 2
    mask = Image.new("L", (size * scale,) * 2)
    draw = ImageDraw.Draw(mask)
    middle = size * scale / 2
    for i in range(count):
        angle = math.tau * i / count
        length = outer if i % 2 == 0 else (inner + outer) / 2
        points = [(inner, -width), (length, 0), (inner, width), (0, 0)]
        draw.polygon([(middle + math.cos(angle + turn) * r * middle, middle + math.sin(angle + turn) * r * middle)
                      for r, turn in points], fill=255)
    mask = mask.filter(ImageFilter.GaussianBlur(size * scale / 90))
    image = Image.new("RGBA", mask.size, (*GLOW, 0))
    image.putalpha(mask)
    return image.resize((size, size), Image.LANCZOS)


def main():
    folder = Path(sys.argv[1]).expanduser()

    def load(name):
        path = folder / f"{name}.png"
        return Image.open(path).convert("RGBA") if path.exists() else None

    for name, powers in POWERS.items():
        if image := load(name):
            for power in powers:
                save(fit(image, 64, 1), "powers", f"{power}_power.png")
                save(fit(image, 256, 4), "powers", "big", f"{power}_power.png")

    for name in RELICS:
        if image := load(name):
            icon = fit(image, 94, 7)
            save(icon, "relics", f"{name}.png")
            save(fit(image, 256, 16), "relics", "big", f"{name}.png")
            outline = Image.new("RGBA", icon.size, (255, 255, 255, 0))
            outline.putalpha(grow(icon.getchannel("A"), 3))
            save(outline, "relics", f"{name}_outline.png")

    for name, middle in CARDS.items():
        if image := load(name):
            image = crop_card(image.convert("RGB"), middle)
            save(image.resize((1000, 760), Image.LANCZOS), "card_portraits", "big", f"{name}.png")
            save(image.resize((250, 190), Image.LANCZOS), "card_portraits", f"{name}.png")

    if image := load(PACTSTONES):
        stone = cut_pactstone(image)
        save(outlined(stone, 74, 2), "charui", "big_energy.png")
        save(outlined(stone, 24, 1), "charui", "text_energy.png")
        save(outlined(stone, 256, 5), "charui", "energy_counter.png")
        save(rays(256, 12, 0.5, 1.0, 0.16), "charui", "energy_counter_rays.png")
        save(rays(256, 8, 0.4, 0.86, 0.2), "charui", "energy_counter_rays_inner.png")


if __name__ == "__main__":
    main()
