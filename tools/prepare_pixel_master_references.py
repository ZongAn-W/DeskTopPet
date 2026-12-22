"""Prepares the two user-supplied character references for pixel-master generation.

The source photos sit on a flat green screen. This script keys out that screen, removes the green
spill from the edge pixels, crops around the character and writes three files per reference under
the git-ignored ``art-source/pixel-pet`` directory:

  reference-front.png / reference-side.png           transparent cutouts for image-to-image tools
  reference-front-on-neutral.png / ...-side...       opaque version for tools that drop alpha
  reference-front-checker.png / ...-side...          visual cutout QA on a checkerboard

It also writes a 20-colour palette proposal sampled from the opaque pixels of the front reference.
Nothing under 照片帧/ is modified. Requires Pillow and numpy.
"""

from __future__ import annotations

from pathlib import Path

import numpy as np
from PIL import Image, ImageDraw

ROOT = Path(__file__).resolve().parent.parent
SOURCE = ROOT / "照片帧"
OUTPUT = ROOT / "art-source" / "pixel-pet"

# (source, output stem, upper/lower green-excess thresholds for the alpha ramp)
REFERENCES = [
    ("be9401626c1f643e521a103ecbe20993.jpg", "reference-front", 34.0, 8.0),
    ("9月30日 (3).png", "reference-side", 32.0, 8.0),
]


def key_green(image: Image.Image, upper: float, lower: float) -> Image.Image:
    rgb = np.asarray(image.convert("RGB")).astype(np.float32)
    red, green, blue = rgb[..., 0], rgb[..., 1], rgb[..., 2]
    # The screen is strongly green compared with both red and blue. Clothing, hair and skin are not.
    excess = green - np.maximum(red, blue)
    alpha = np.clip((upper - excess) / (upper - lower), 0.0, 1.0)
    # Edge pixels are a mix of character and screen; remove the green contribution there.
    spill = np.clip(excess, 0.0, None)
    despilled = green - np.where(alpha > 0, spill * (1 - alpha * 0.5), 0)
    despilled = np.minimum(despilled, np.maximum(red, blue) + 6 * alpha)
    rgba = np.stack([red, despilled, blue, alpha * 255.0], axis=-1).clip(0, 255).astype(np.uint8)
    return Image.fromarray(rgba, "RGBA")


def checker(size: tuple[int, int], tile: int = 24) -> Image.Image:
    result = Image.new("RGBA", size, (205, 203, 212, 255))
    draw = ImageDraw.Draw(result)
    for y in range(0, size[1], tile):
        for x in range(0, size[0], tile):
            if ((x // tile) + (y // tile)) % 2 == 0:
                draw.rectangle((x, y, x + tile - 1, y + tile - 1), fill=(238, 236, 244, 255))
    return result


def palette_proposal(reference: Image.Image, output: Path, colors: int = 20) -> list[str]:
    pixels = np.asarray(reference.convert("RGBA"))
    opaque = pixels[pixels[..., 3] > 250][:, :3].astype(np.uint8)
    strip = Image.fromarray(opaque.reshape(1, -1, 3), "RGB")
    quantized = strip.quantize(colors=colors, method=Image.Quantize.MEDIANCUT, kmeans=3)
    palette = quantized.getpalette() or []
    ordered = sorted(quantized.getcolors() or [], reverse=True)
    hexes: list[str] = []
    swatch = Image.new("RGB", (64 * len(ordered), 90), (255, 255, 255))
    draw = ImageDraw.Draw(swatch)
    for index, (_, palette_index) in enumerate(ordered):
        rgb = tuple(palette[palette_index * 3:palette_index * 3 + 3])
        hexes.append("#%02X%02X%02X" % rgb)
        draw.rectangle((index * 64, 0, index * 64 + 63, 63), fill=rgb)
        draw.text((index * 64 + 3, 68), hexes[-1][1:], fill=(20, 20, 20))
        draw.text((index * 64 + 3, 79), f"{index + 1:02d}", fill=(90, 90, 90))
    swatch.save(output)
    return hexes


def main() -> None:
    OUTPUT.mkdir(parents=True, exist_ok=True)
    for filename, stem, upper, lower in REFERENCES:
        source = Image.open(SOURCE / filename)
        keyed = key_green(source, upper, lower)
        bbox = keyed.getchannel("A").point(lambda value: 255 if value > 16 else 0).getbbox()
        if bbox is None:
            raise ValueError(f"No character found after keying {filename}")
        pad = 28
        box = (
            max(0, bbox[0] - pad), max(0, bbox[1] - pad),
            min(keyed.width, bbox[2] + pad), min(keyed.height, bbox[3] + pad),
        )
        cropped = keyed.crop(box)
        cropped.save(OUTPUT / f"{stem}.png")
        neutral = Image.new("RGBA", cropped.size, (224, 222, 229, 255))
        Image.alpha_composite(neutral, cropped).convert("RGB").save(OUTPUT / f"{stem}-on-neutral.png")
        Image.alpha_composite(checker(cropped.size), cropped).convert("RGB").save(OUTPUT / f"{stem}-checker.png")
        print(f"{stem}: {source.size} -> crop {box} -> {cropped.size}")

    front = Image.open(OUTPUT / "reference-front.png")
    hexes = palette_proposal(front, OUTPUT / "palette-proposal.png")
    print("Palette proposal:", ", ".join(hexes))


if __name__ == "__main__":
    main()
