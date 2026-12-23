"""Cuts the icon of the MAUI game into the three layers of an Android icon."""
from collections import deque
from pathlib import Path

import numpy as np
from PIL import Image

HERE = Path(__file__).resolve().parent
SOURCE = HERE.parents[1] / "CombatFantasyGame" / "Resources" / "AppIcon" / "app_icon.png"
TARGET = HERE.parent / "Assets" / "Icon"

# A phone may cut the icon to any shape, but never inside a circle of 66/108 of its side.
SCALE = .64


def outside(pixels):
    """The white paper and the glow around the drawing, up to its black outline."""
    light = pixels.max(axis=2) > 150
    seen = np.zeros(light.shape, bool)
    queue = deque([(0, 0)])
    seen[0, 0] = True
    while queue:
        y, x = queue.popleft()
        for ny, nx in ((y - 1, x), (y + 1, x), (y, x - 1), (y, x + 1)):
            if 0 <= ny < light.shape[0] and 0 <= nx < light.shape[1] and light[ny, nx] and not seen[ny, nx]:
                seen[ny, nx] = True
                queue.append((ny, nx))
    return seen


def save(layer, name):
    """Writes the layer at its safe size, in the middle of an empty square."""
    drawing = Image.fromarray(layer.round().astype("uint8"))
    side = drawing.width
    small = drawing.resize((round(side * SCALE),) * 2, Image.LANCZOS)
    square = Image.new("RGBA", (side, side))
    square.paste(small, ((side - small.width) // 2,) * 2)
    square.save(TARGET / name)


def main():
    pixels = np.asarray(Image.open(SOURCE).convert("RGB")).astype(float)
    # Outside the drawing the white becomes transparency, so the glow keeps its soft edge.
    alpha = np.where(outside(pixels), 1 - pixels.min(axis=2) / 255, 1)
    alpha[alpha < .03] = 0
    safe = np.maximum(alpha, 1e-3)[..., None]
    colour = np.clip((pixels - 255 * (1 - safe)) / safe, 0, 255)
    save(np.dstack([colour, alpha * 255]), "android_foreground.png")

    # Themed icons (Android 13) paint this layer with one colour, so only the black lines are kept.
    lines = np.clip((130 - pixels.max(axis=2)) / 60, 0, 1)
    save(np.dstack([np.zeros_like(pixels), lines * 255]), "android_monochrome.png")
    Image.new("RGB", (432, 432), "white").save(TARGET / "android_background.png")


if __name__ == "__main__":
    main()
