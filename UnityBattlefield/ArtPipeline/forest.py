"""Builds the panoramic forest from the backdrop painted behind the earth elf portrait.

usage: python forest.py     (run cutouts.py first: the elf sprite says which pixels to rebuild)
"""
from pathlib import Path

import numpy as np
from PIL import Image, ImageDraw, ImageFilter

from cutouts import SOURCE, TARGET, blur

OUT = TARGET.parent / "Forest"
W, H = 2560, 1280
rng = np.random.default_rng(11)


def fill(image, hole):
    """Fills the hole with the surrounding colours, coarse to fine."""
    weight = (~hole).astype(np.float32)
    result = None
    for r in (70, 34, 16, 8, 4):
        d = blur(weight, r)[..., None]
        e = blur(image * weight[..., None], r) / np.maximum(d, 1e-6)
        k = np.clip(d * 5, 0, 1)
        result = e if result is None else result * (1 - k) + e * k
    soft = blur(hole.astype(np.float32), 5)[..., None]
    soft = np.where(hole[..., None], 1, soft)
    return image * (1 - soft) + result * soft


def smoothstep(lo, hi, x):
    t = np.clip((x - lo) / (hi - lo), 0, 1)
    return t * t * (3 - 2 * t)


def noise(shape, radius):
    n = blur(rng.standard_normal(shape).astype(np.float32), radius)
    return (n - n.mean()) / n.std()


def clearing():
    """The portrait without the elf, with misty trunks standing where she was."""
    size = (900, 1350)
    art = np.asarray(Image.open(SOURCE / "elf_earth.png").convert("RGB").resize(size, Image.LANCZOS)).astype(np.float32) / 255
    elf = np.asarray(Image.open(TARGET / "elf_earth.png").resize(size, Image.BILINEAR))[..., 3].astype(np.float32) / 255
    return fill(art, blur(elf, 6) > .02), blur((blur(elf, 6) > .02).astype(np.float32), 14)


def trunks(count, width, softness, shape):
    """Distant trunks: tapered, slightly bent and lost in the mist."""
    h, w = shape
    im = Image.new("L", (w, h), 0)
    d = ImageDraw.Draw(im)
    for i in range(count):
        x = (i + .5 + rng.uniform(-.3, .3)) * w / count
        half, lean, bend = width * rng.uniform(.6, 1.3) / 2, rng.uniform(-45, 45), rng.uniform(4, 16)
        left, right = [], []
        for t in np.linspace(0, 1, 30):
            c = x + lean * t + bend * np.sin(t * 5 + i)
            r = half * (1 + 1.2 * np.exp(-t * 18)) * (1 - .3 * t)
            left.append((c - r, h * (1 - t)))
            right.append((c + r, h * (1 - t)))
        d.polygon(left + right[::-1], fill=255)
    return np.asarray(im.filter(ImageFilter.GaussianBlur(softness))).astype(np.float32) / 255


def main():
    OUT.mkdir(parents=True, exist_ok=True)
    horizon = 850
    yy, xx = np.mgrid[0:H, 0:W].astype(np.float32)
    plate, rebuilt = clearing()
    ph, pw = plate.shape[:2]
    top = 140  # first painted row shown, so the painted forest floor meets the horizon

    # Three overlapping copies of the painting; each one differs in light and in its distant trunks.
    scene = np.zeros((H, W, 3), np.float32)
    weight = np.zeros((H, W, 1), np.float32)
    overlap = 46
    for i, light in enumerate((.86, 1.06, .90)):
        part = plate.copy()
        far = trunks(9, 24, 6, (ph, pw))
        near = trunks(4, 46, 3.2, (ph, pw))
        mist = part.mean(-1, keepdims=True) * np.array([.62, .78, .42])
        for m, k in ((far, .30), (near, .50)):
            m = (m * rebuilt * k)[..., None]
            part = part * (1 - m) + mist * .62 * m
        part = part * light * (1 + .035 * noise((ph, pw), 3)[..., None] * rebuilt[..., None])
        x0 = i * (pw - overlap) - 24
        gx = np.arange(pw, dtype=np.float32)
        a = smoothstep(0, overlap, gx + (overlap if i == 0 else 0)) * smoothstep(0, overlap, pw - gx + (overlap if i == 2 else 0))
        s0, s1 = max(0, x0), min(W, x0 + pw)
        rows = min(H, ph - top)
        a = np.maximum(a[s0 - x0:s1 - x0], 1e-3)[None, :, None]
        scene[:rows, s0:s1] += part[top:top + rows, s0 - x0:s1 - x0] * a
        weight[:rows, s0:s1] += a
    scene = scene / np.maximum(weight, 1e-3)

    glow = np.exp(-(((xx - W * .5) / 820) ** 2 + ((yy - 470) / 330) ** 2))[..., None]
    scene = scene * (.92 + .75 * glow) + np.array([.055, .07, .022]) * glow

    # Ground: worn path between mossy banks.
    depth = np.clip((yy - horizon) / (H - horizon), 0, 1)
    persp = 1 / (.18 + depth)
    grain = noise((H, W), 1) * .45 + noise((H, W), 3) * .4 + noise((H, W), 14) * .5
    u = (xx - W / 2) * persp / 3
    ripple = np.sin(u * .11 + 9 * depth) * .3 + noise((H, W), 40)
    moss = np.array([.165, .205, .07]) * (1 + .22 * grain[..., None])
    dirt = np.array([.315, .25, .135]) * (1 + .13 * grain[..., None])
    path = smoothstep(.16, .36, depth + .055 * ripple) * (1 - smoothstep(.66, .90, depth + .055 * ripple))
    ground = moss * (1 - path[..., None]) + dirt * path[..., None]
    ground *= (.72 + .62 * np.exp(-(((xx - W / 2) / 980) ** 2 + ((depth - .42) / .5) ** 2)))[..., None]
    edge = smoothstep(horizon - 18, horizon + 46, yy + 9 * noise((H, W), 9))[..., None]
    scene = scene * (1 - edge) + ground * edge

    # Grass tufts and stones, back to front.
    tufts = Image.new("RGBA", (W, H), (0, 0, 0, 0))
    d = ImageDraw.Draw(tufts)
    spots = [(rng.uniform(0, W), rng.uniform(horizon + 4, horizon + 78)) for _ in range(330)] + \
            [(rng.uniform(0, W), rng.uniform(H - 100, H + 20)) for _ in range(260)] + \
            [(rng.uniform(0, W), rng.uniform(horizon + 80, H - 100)) for _ in range(26)]
    for x, y in sorted(spots, key=lambda p: p[1]):
        size = 15 + 46 * (y - horizon) / (H - horizon)
        for _ in range(9):
            tone = rng.uniform(.65, 1.3)
            tip = x + rng.uniform(-1, 1) * size * .7
            root = x + rng.uniform(-.35, .35) * size
            k = size * .055 + .8
            d.polygon([(root - k, y), (tip, y - size * rng.uniform(.6, 1.15)), (root + k, y)],
                      fill=(int(52 * tone), int(67 * tone), int(22 * tone), 235))
    t = np.asarray(tufts.filter(ImageFilter.GaussianBlur(.8))).astype(np.float32) / 255
    scene = scene * (1 - t[..., 3:]) + t[..., :3] * t[..., 3:]

    pebbles = Image.new("RGBA", (W, H), (0, 0, 0, 0))
    d = ImageDraw.Draw(pebbles)
    for _ in range(240):
        x, y = rng.uniform(0, W), rng.uniform(horizon + 95, H - 110)
        r = rng.uniform(1.5, 5) * (.6 + (y - horizon) / (H - horizon))
        tone = rng.uniform(.7, 1.25)
        d.ellipse([x - r * 1.7, y - r * .5, x + r * 1.7, y + r * 1.2], fill=(30, 24, 13, 150))
        d.ellipse([x - r * 1.6, y - r, x + r * 1.6, y + r * .7], fill=(int(80 * tone), int(67 * tone), int(43 * tone), 215))
    t = np.asarray(pebbles.filter(ImageFilter.GaussianBlur(.7))).astype(np.float32) / 255
    scene = scene * (1 - t[..., 3:]) + t[..., :3] * t[..., 3:]

    # Light shafts falling from the canopy, plus a gentle vignette.
    shafts = np.zeros((H, W), np.float32)
    for cx, wd, k in ((900, 60, .8), (1130, 95, 1), (1420, 70, .8), (1650, 45, .6)):
        shafts += k * np.exp(-(((xx - cx + (yy - 200) * .34) / (wd + yy * .05)) ** 2))
    shafts *= (1 - smoothstep(560, 1060, yy)) * .085
    scene = scene + shafts[..., None] * np.array([1, .98, .62])
    vignette = 1 - .34 * smoothstep(.55, 1.15, np.hypot((xx - W / 2) / (W / 2), (yy - H * .52) / (H * .72)))
    scene = scene * vignette[..., None] * (1 + .022 * noise((H, W), 1)[..., None])
    Image.fromarray((np.clip(scene * 1.12, 0, 1) * 255).astype(np.uint8)).save(OUT / "forest_back.jpg", quality=93)

    # Foreground: dark out-of-focus ferns that slide faster than the camera.
    front = Image.new("RGBA", (W, 420), (0, 0, 0, 0))
    d = ImageDraw.Draw(front)
    for x in np.concatenate([rng.uniform(-60, 620, 26), rng.uniform(W - 620, W + 60, 26), rng.uniform(500, W - 500, 9)]):
        middle = 500 < x < W - 500
        for _ in range(8):
            ln = rng.uniform(70, 130) if middle else rng.uniform(140, 330)
            ang = rng.uniform(-.75, .75)
            tone = rng.uniform(.6, 1.2)
            color = (int(17 * tone), int(30 * tone), int(12 * tone), 255)
            for i in range(18):
                q = i / 18
                px, py = x + np.sin(ang * (.4 + q)) * ln * q, 430 - np.cos(ang * (.4 + q)) * ln * q
                leaf = 26 * (1 - q) + 3
                for s in (-1, 1):
                    d.polygon([(px, py), (px + s * leaf, py - leaf * .55), (px + s * leaf * .35, py - leaf * .75)], fill=color)
    front.filter(ImageFilter.GaussianBlur(2.6)).save(OUT / "forest_front.png", optimize=True)
    print("forest ok")


if __name__ == "__main__":
    main()
