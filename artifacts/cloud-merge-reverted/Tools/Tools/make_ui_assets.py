#!/usr/bin/env python3
"""Bakes the HUD's textures into real PNG assets.

The HUD used to rasterise every icon and panel at runtime from float masks, which
meant 32 px pictograms with flat white fills and square-cornered boxes. This script
draws the same pictogram language at 16x and downsamples it, so the shipped art is
anti-aliased, bevelled and fully transparent where it should be.

Run:  python3 Tools/make_ui_assets.py
"""

import hashlib
import math
import os

import numpy as np
from PIL import Image, ImageDraw, ImageFilter

HERE = os.path.dirname(os.path.abspath(__file__))
ROOT = os.path.dirname(HERE)
OUT = os.path.join(ROOT, "Assets", "Resources", "Ui")
META_TEMPLATE = os.path.join(ROOT, "Assets", "screenshots", "mountain-map.png.meta")

DESIGN = 64.0
SUPERSAMPLE = 8          # 512 px master for a 64 unit design grid


# ---------------------------------------------------------------------------
# Icon canvas: y grows upward like the C# mask, so the coordinates below are a
# direct transcription of the old Draw* methods.
# ---------------------------------------------------------------------------

class IconCanvas:
    def __init__(self):
        self.size = int(DESIGN * SUPERSAMPLE)
        self.img = Image.new("L", (self.size, self.size), 0)
        self.draw = ImageDraw.Draw(self.img)
        self.k = self.size / DESIGN

    def _x(self, x):
        return x * self.k

    def _y(self, y):
        return (DESIGN - y) * self.k

    def rect(self, x, y, w, h, v=255):
        x0, y0 = self._x(x), self._y(y + h)
        x1, y1 = self._x(x + w), self._y(y)
        self.draw.rectangle([x0, y0, max(x0, x1 - 1), max(y0, y1 - 1)], fill=v)

    def circle(self, cx, cy, r, v=255):
        x, y = self._x(cx), self._y(cy)
        rr = r * self.k
        self.draw.ellipse([x - rr, y - rr, x + rr, y + rr], fill=v)

    def ring(self, cx, cy, r, w, v=255):
        x, y = self._x(cx), self._y(cy)
        rr = r * self.k
        self.draw.ellipse([x - rr, y - rr, x + rr, y + rr], outline=v,
                          width=max(1, int(round(w * self.k))))

    def line(self, x0, y0, x1, y1, w, v=255):
        a = (self._x(x0), self._y(y0))
        b = (self._x(x1), self._y(y1))
        width = max(1, int(round(w * self.k)))
        self.draw.line([a, b], fill=v, width=width, joint="curve")
        # Round caps, matching the distance-field renderer the runtime used.
        r = width * 0.5
        for p in (a, b):
            self.draw.ellipse([p[0] - r, p[1] - r, p[0] + r, p[1] + r], fill=v)

    def poly(self, points, v=255):
        self.draw.polygon([(self._x(x), self._y(y)) for x, y in points], fill=v)

    def erase_rect(self, x, y, w, h):
        self.rect(x, y, w, h, 0)

    def erase_circle(self, cx, cy, r):
        self.circle(cx, cy, r, 0)


# ---------------------------------------------------------------------------
# The pictograms. Coordinates are the 64-unit grid the old renderer used.
# ---------------------------------------------------------------------------

def tri(c, cx, cy, half, v=255):
    c.poly([(cx - half * 0.75, cy - half), (cx - half * 0.75, cy + half), (cx + half, cy)], v)


def i_resort(c):
    # A lodge under one big pitched roof, with a door and two lit windows cut out.
    c.poly([(4, 32), (32, 56), (60, 32), (60, 38), (32, 62), (4, 38)])
    c.rect(10, 8, 44, 26)
    c.rect(44, 46, 7, 10)
    c.erase_rect(28, 8, 8, 14)
    c.erase_rect(16, 18, 8, 8)
    c.erase_rect(40, 18, 8, 8)


def i_mountain(c):
    c.poly([(4, 14), (24, 50), (44, 14)])
    c.poly([(32, 14), (46, 40), (60, 14)])
    c.rect(4, 10, 56, 4)


def i_hammer(c):
    # Handle running up-right into a head drawn as a bar across the top of it.
    c.line(18, 6, 38, 40, 7)
    c.poly([(31, 33), (45, 47), (57, 35), (43, 21)])
    c.erase_circle(50, 28, 4)


def i_coins(c):
    # A stack of coins read edge-on is far clearer at 16 px than overlapping rings.
    for cy in (16, 30, 44):
        c.circle(32, cy, 17, 0)
    for cy in (14, 28, 42):
        c.poly([(15, cy), (49, cy), (49, cy + 5), (32, cy + 12), (15, cy + 5)])
    c.poly([(15, 42), (32, 54), (49, 42), (49, 47), (32, 59), (15, 47)])
    c.erase_rect(24, 26, 16, 3)


def i_coin(c):
    # Solid disc with the dollar sign cut out of it, so it stays legible when tinted.
    c.circle(32, 32, 23)
    c.erase_rect(29, 14, 6, 38)
    c.erase_rect(19, 34, 26, 5)
    c.erase_rect(19, 25, 26, 5)


def i_chart(c):
    c.line(8, 10, 8, 54, 4)
    c.line(8, 10, 56, 10, 4)
    c.line(14, 22, 26, 32, 4)
    c.line(26, 32, 36, 24, 4)
    c.line(36, 24, 52, 44, 4)
    c.circle(52, 44, 4.5)


def i_flask(c):
    # Conical flask with a wide lip, a flat base and two bubbles in the liquid.
    c.rect(26, 36, 12, 20)
    c.rect(20, 54, 24, 5)
    c.poly([(16, 10), (48, 10), (38, 36), (26, 36)])
    c.rect(12, 6, 40, 5)
    c.erase_circle(28, 22, 3.4)
    c.erase_circle(37, 27, 2.4)


def i_lift(c):
    # Tower, cross arm and a chair hanging off it.
    c.line(12, 6, 12, 52, 5)
    c.line(12, 48, 40, 48, 4)
    c.line(38, 48, 38, 34, 3)
    c.rect(28, 26, 20, 7)
    c.line(48, 48, 56, 48, 3)
    c.circle(12, 53, 3.4)


def i_run(c):
    c.line(38, 56, 26, 40, 10)
    c.line(26, 40, 40, 24, 10)
    c.line(40, 24, 24, 8, 10)


def i_snow(c):
    c.line(32, 8, 32, 56, 4)
    c.line(11, 20, 53, 44, 4)
    c.line(11, 44, 53, 20, 4)
    c.line(32, 52, 40, 58, 3)
    c.line(32, 52, 24, 58, 3)
    c.line(32, 12, 40, 6, 3)
    c.line(32, 12, 24, 6, 3)


def i_moon(c):
    # Crescent, cut out of a disc, with one companion star.
    c.circle(30, 34, 22)
    c.erase_circle(42, 41, 20)
    c.circle(50, 52, 3.2)
    c.circle(56, 40, 2.0)


def i_food(c):
    c.rect(17, 8, 5, 48)
    c.rect(11, 38, 4, 18)
    c.rect(23, 38, 4, 18)
    c.rect(11, 52, 16, 4)
    c.poly([(38, 8), (44, 8), (52, 34), (44, 56), (38, 52)])


def i_bed(c):
    c.rect(8, 42, 6, 14)
    c.rect(8, 20, 48, 8)
    c.rect(8, 8, 5, 16)
    c.rect(51, 8, 5, 16)
    c.rect(15, 28, 14, 8)
    c.rect(31, 28, 22, 8)


def i_lamp(c):
    c.rect(30, 6, 5, 34)
    c.rect(22, 4, 21, 4)
    c.poly([(20, 40), (45, 40), (39, 54), (26, 54)])
    c.line(16, 58, 12, 62, 3)
    c.line(32, 58, 32, 63, 3)
    c.line(49, 58, 53, 62, 3)


def i_groomer(c):
    c.rect(16, 24, 28, 18)
    c.rect(26, 38, 14, 10)
    c.circle(22, 20, 5)
    c.circle(38, 20, 5)
    c.line(12, 14, 50, 14, 5)


def i_ticket(c):
    # Body with the two clip notches bitten out of the ends and a perforation line.
    c.rect(8, 18, 48, 28)
    c.erase_circle(8, 32, 6.5)
    c.erase_circle(56, 32, 6.5)
    c.erase_rect(36, 36, 2.5, 9)
    c.erase_rect(36, 20, 2.5, 9)
    c.erase_rect(14, 36, 12, 3)


def i_staff(c):
    c.circle(24, 40, 8)
    c.circle(42, 44, 6.5)
    c.poly([(10, 14), (38, 14), (34, 30), (14, 30)])
    c.poly([(32, 16), (52, 16), (50, 36), (34, 36)])


def i_play(c):
    tri(c, 22, 20, 26)


def i_pause(c):
    c.rect(20, 14, 8, 36)
    c.rect(36, 14, 8, 36)


def i_fast(c):
    tri(c, 26, 32, 16)
    tri(c, 44, 32, 16)


def i_next(c):
    tri(c, 26, 32, 18)
    c.rect(44, 14, 7, 36)


def i_plus(c):
    c.rect(28, 12, 8, 40)
    c.rect(12, 28, 40, 8)


def i_minus(c):
    c.rect(12, 28, 40, 8)


def i_close(c):
    c.line(18, 18, 46, 46, 8)
    c.line(18, 46, 46, 18, 8)


def i_down(c):
    c.line(14, 40, 32, 22, 7)
    c.line(32, 22, 50, 40, 7)


def i_up(c):
    c.line(14, 24, 32, 42, 7)
    c.line(32, 42, 50, 24, 7)


def i_ski(c):
    c.line(18, 8, 30, 56, 6)
    c.line(34, 8, 46, 56, 6)


def i_house(c):
    c.poly([(10, 32), (32, 54), (54, 32)])
    c.rect(16, 8, 32, 25)
    c.rect(28, 8, 8, 14)


def i_star(c):
    pts = []
    for i in range(10):
        angle = -math.pi * 0.5 + i * math.pi / 5.0
        radius = 26.0 if i % 2 == 0 else 11.0
        pts.append((32 + math.cos(angle) * radius, 32 + math.sin(angle) * radius))
    c.poly(pts)


def i_warning(c):
    c.poly([(32, 56), (58, 10), (6, 10)])
    c.erase_rect(29, 22, 6, 22)
    c.erase_circle(32, 17, 3.4)


def i_check(c):
    c.line(12, 32, 26, 18, 7)
    c.line(26, 18, 52, 46, 7)


def i_calendar(c):
    c.rect(10, 10, 44, 38)
    c.rect(16, 46, 6, 10)
    c.rect(42, 46, 6, 10)
    c.erase_rect(15, 38, 34, 4)
    c.erase_rect(21, 22, 6, 6)
    c.erase_rect(31, 22, 6, 6)


def i_bolt(c):
    c.poly([(36, 58), (18, 32), (30, 32), (26, 6), (46, 36), (34, 36)])


ICONS = {
    "Resort": i_resort,
    "Build": i_hammer,
    "Finance": i_coins,
    "Stocks": i_chart,
    "Research": i_flask,
    "Mountain": i_mountain,
    "Lift": i_lift,
    "Run": i_run,
    "Snow": i_snow,
    "Groomer": i_groomer,
    "Coin": i_coin,
    "Chart": i_chart,
    "Flask": i_flask,
    "Ticket": i_ticket,
    "Staff": i_staff,
    "Play": i_play,
    "Pause": i_pause,
    "Fast": i_fast,
    "Next": i_next,
    "Plus": i_plus,
    "Minus": i_minus,
    "Close": i_close,
    "Down": i_down,
    "Up": i_up,
    "Ski": i_ski,
    "House": i_house,
    "Star": i_star,
    "Warning": i_warning,
    "Check": i_check,
    "Calendar": i_calendar,
    "Bolt": i_bolt,
    "Hammer": i_hammer,
    "Moon": i_moon,
    "Food": i_food,
    "Bed": i_bed,
    "Lamp": i_lamp,
}


def bevel(rgb_rows):
    """Brighten toward the top so tinted icons read as lit metal, not flat decals."""
    h = rgb_rows.shape[0]
    t = np.linspace(1.0, 0.78, h)[:, None, None]
    return np.clip(rgb_rows * t, 0, 255)


def render_icon(draw_fn, size):
    c = IconCanvas()
    draw_fn(c)
    master = c.img
    # Pre-multiply a vertical light into the colour, then resize both channels together.
    alpha = master.resize((size, size), Image.LANCZOS)
    lum = Image.new("L", (size, size), 255)
    rows = np.asarray(lum, dtype=np.float32)
    shade = bevel(rows[:, :, None].repeat(3, axis=2))
    out = np.zeros((size, size, 4), dtype=np.uint8)
    out[:, :, 0] = shade[:, :, 0].astype(np.uint8)
    out[:, :, 1] = shade[:, :, 1].astype(np.uint8)
    out[:, :, 2] = shade[:, :, 2].astype(np.uint8)
    a = np.asarray(alpha, dtype=np.float32) / 255.0
    if size <= 16:
        # Thin strokes fade at 16 px; a mild gamma lift keeps them readable.
        a = np.clip(np.power(a, 0.72) * 1.06, 0.0, 1.0)
    else:
        a = np.clip(a * 1.02, 0.0, 1.0)
    out[:, :, 3] = (a * 255).astype(np.uint8)
    out[a < 0.004] = 0
    return Image.fromarray(out, "RGBA")


# ---------------------------------------------------------------------------
# Chrome: 9-sliced panels, buttons, tabs, chips, scrollbars, toasts.
# ---------------------------------------------------------------------------

SS = 4


def _rounded_mask(size, radius):
    m = Image.new("L", (size * SS, size * SS), 0)
    ImageDraw.Draw(m).rounded_rectangle([0, 0, size * SS - 1, size * SS - 1],
                                        radius=max(0, int(radius * SS)), fill=255)
    return m


def chrome(size, radius, top_rgba, bottom_rgba, border_rgba=(0, 0, 0, 0), border=1,
           sheen=0, inner_shadow=0, stripe=None, flat=False):
    w = size * SS
    img = Image.new("RGBA", (w, w), (0, 0, 0, 0))
    outer = _rounded_mask(size, radius)
    d = ImageDraw.Draw(img)

    if border_rgba[3] > 0:
        d.rounded_rectangle([0, 0, w - 1, w - 1], radius=int(radius * SS), fill=border_rgba)

    inset = int(border * SS)
    iw = w - inset * 2
    if iw <= 0:
        iw = w
        inset = 0
    ys = np.linspace(0.0, 1.0, iw)[:, None]
    grad = np.zeros((iw, iw, 4), dtype=np.float32)
    for ch in range(4):
        grad[:, :, ch] = top_rgba[ch] * (1 - ys) + bottom_rgba[ch] * ys
    if flat:
        for ch in range(4):
            grad[:, :, ch] = top_rgba[ch]
    if inner_shadow > 0:
        shadow = np.exp(-ys * (8.0 * inner_shadow))
        for ch in range(3):
            grad[:, :, ch] *= (1.0 - 0.55 * inner_shadow * (1.0 - shadow))
    inner = Image.fromarray(np.clip(grad, 0, 255).astype(np.uint8), "RGBA")
    imask = Image.new("L", (iw, iw), 0)
    ImageDraw.Draw(imask).rounded_rectangle([0, 0, iw - 1, iw - 1],
                                            radius=max(0, int(radius - border) * SS), fill=255)
    img.paste(inner, (inset, inset), imask)

    if sheen > 0 and inset > 0:
        line = Image.new("RGBA", (iw, max(1, int(1.4 * SS))), (255, 255, 255, int(255 * sheen)))
        img.paste(line, (inset + int(3 * SS), inset + int(0.8 * SS)), imask.crop(
            (0, 0, iw, max(1, int(1.4 * SS)))))

    if stripe is not None:
        sw = int(6 * SS)
        s = Image.new("RGBA", (sw, w), (0, 0, 0, 0))
        sd = ImageDraw.Draw(s)
        sd.rectangle([0, 0, sw - 1, w - 1], fill=stripe)
        img.paste(s, (0, 0), outer.crop((0, 0, sw, w)))

    # Clip everything back to the rounded silhouette so corners stay clean.
    out = Image.new("RGBA", (w, w), (0, 0, 0, 0))
    out.paste(img, (0, 0), outer)
    return out.resize((size, size), Image.LANCZOS)


def bar(width, height, radius, top_rgba, bottom_rgba, border_rgba=(0, 0, 0, 0)):
    w, h = width * SS, height * SS
    img = Image.new("RGBA", (w, h), (0, 0, 0, 0))
    mask = Image.new("L", (w, h), 0)
    ImageDraw.Draw(mask).rounded_rectangle([0, 0, w - 1, h - 1], radius=int(radius * SS), fill=255)
    ys = np.linspace(0.0, 1.0, h)[:, None]
    grad = np.zeros((h, w, 4), dtype=np.float32)
    for ch in range(4):
        grad[:, :, ch] = top_rgba[ch] * (1 - ys) + bottom_rgba[ch] * ys
    img.paste(Image.fromarray(np.clip(grad, 0, 255).astype(np.uint8), "RGBA"), (0, 0), mask)
    if border_rgba[3] > 0:
        ImageDraw.Draw(img).rounded_rectangle([0, 0, w - 1, h - 1], radius=int(radius * SS),
                                              outline=border_rgba, width=SS)
    return img.resize((width, height), Image.LANCZOS)


def disc(size, fill_top, fill_bottom, ring, ring_width, glow=0.0, hollow=False):
    """Anti-aliased research-node disc: radial fill, a bright rim and an optional halo."""
    w = size * SS
    img = Image.new("RGBA", (w, w), (0, 0, 0, 0))
    cx = cy = (w - 1) / 2.0
    edge = w * 0.5 - SS
    inner = edge - ring_width * SS
    y, x = np.mgrid[0:w, 0:w]
    d = np.sqrt((x - cx) ** 2 + (y - cy) ** 2)
    out = np.zeros((w, w, 4), dtype=np.float32)
    t = np.linspace(0.0, 1.0, w)[:, None]
    for ch in range(4):
        body = fill_top[ch] * (1 - t) + fill_bottom[ch] * t
        out[:, :, ch] = body
    # Rim, anti-aliased over one supersampled pixel.
    ring_alpha = np.clip((edge - d) + 0.5, 0, 1) - np.clip((inner - d) + 0.5, 0, 1)
    for ch in range(3):
        out[:, :, ch] = out[:, :, ch] * (1 - ring_alpha) + ring[ch] * ring_alpha
    out[:, :, 3] = np.clip((edge - d) + 0.5, 0, 1) * 255
    if hollow:
        cut = np.clip((inner - d) + 0.5, 0, 1)
        out[:, :, 3] *= (1 - cut)
        if glow > 0:
            halo = np.clip(1.0 - np.abs(d - (inner + ring_width * SS * 0.5)) / (ring_width * SS * 3.0), 0, 1)
            for ch in range(3):
                out[:, :, ch] *= 1.0
            out[:, :, 3] = np.clip(out[:, :, 3] + halo * glow * (1 - cut) * 255, 0, 255)
    elif glow > 0:
        rim = np.clip(1.0 - np.abs(d - inner) / (ring_width * SS * 2.0), 0, 1) * glow
        out[:, :, 3] = np.clip(out[:, :, 3] + rim * (1 - np.clip((inner - d) + 0.5, 0, 1)) * 120, 0, 255)
    # Clip hard outside the disc.
    out[:, :, 3] *= np.clip((edge + 0.5 - d), 0, 1)
    return Image.fromarray(np.clip(out, 0, 255).astype(np.uint8), "RGBA").resize((size, size), Image.LANCZOS)


def radial(size, inner_rgba, outer_rgba, power=2.0):
    y, x = np.mgrid[0:size, 0:size]
    cx = cy = (size - 1) / 2.0
    d = np.sqrt((x - cx) ** 2 + (y - cy) ** 2) / (size * 0.5)
    d = np.clip(d, 0, 1) ** power
    out = np.zeros((size, size, 4), dtype=np.float32)
    for ch in range(4):
        out[:, :, ch] = inner_rgba[ch] * (1 - d) + outer_rgba[ch] * d
    return Image.fromarray(np.clip(out, 0, 255).astype(np.uint8), "RGBA")


# ---------------------------------------------------------------------------
# .meta generation, cloned from the meta file Unity already wrote for this project
# ---------------------------------------------------------------------------

_meta_template = None


def write_meta(path, size):
    global _meta_template
    if _meta_template is None:
        with open(META_TEMPLATE, "r", encoding="utf-8") as fh:
            _meta_template = fh.read()
    text = _meta_template
    guid = hashlib.md5(os.path.relpath(path, ROOT).encode("utf-8")).hexdigest()
    lines = []
    for line in text.splitlines():
        stripped = line.strip()
        if stripped.startswith("guid:"):
            lines.append("guid: " + guid)
        elif stripped.startswith("enableMipMap:"):
            lines.append("    enableMipMap: 0")
        elif stripped.startswith("alphaIsTransparency:"):
            lines.append("  alphaIsTransparency: 1")
        elif stripped.startswith("wrapU:") or stripped.startswith("wrapV:") or stripped.startswith("wrapW:"):
            indent = line[:len(line) - len(line.lstrip())]
            lines.append(indent + stripped.split(":")[0] + ": 1")
        elif stripped.startswith("maxTextureSize:"):
            indent = line[:len(line) - len(line.lstrip())]
            lines.append(indent + "maxTextureSize: 256")
        elif stripped.startswith("nPOTScale:"):
            lines.append("  nPOTScale: 0")
        else:
            lines.append(line)
    with open(path + ".meta", "w", encoding="utf-8") as fh:
        fh.write("\n".join(lines) + "\n")


def save(img, relative_name):
    path = os.path.join(OUT, relative_name + ".png")
    os.makedirs(os.path.dirname(path), exist_ok=True)
    img.save(path, optimize=True)
    write_meta(path, img.width)
    return path


def main():
    os.makedirs(os.path.join(OUT, "Icons"), exist_ok=True)
    os.makedirs(os.path.join(OUT, "Icons", "Small"), exist_ok=True)
    count = 0

    for name, fn in ICONS.items():
        save(render_icon(fn, 32), os.path.join("Icons", name))
        save(render_icon(fn, 16), os.path.join("Icons", "Small", name))
        count += 2

    # Frosted slate panel with a hairline border and a single top sheen.
    save(chrome(128, 20, (21, 28, 38, 246), (11, 15, 21, 250),
                border_rgba=(122, 152, 188, 46), border=1, sheen=0.09), "panel")
    save(chrome(128, 14, (30, 38, 51, 236), (22, 29, 40, 238),
                border_rgba=(96, 120, 150, 40), border=1, sheen=0.06), "card")
    save(chrome(128, 9, (46, 62, 84, 255), (34, 47, 64, 255),
                border_rgba=(128, 158, 194, 78), border=1, sheen=0.18), "button")
    save(chrome(128, 9, (60, 80, 106, 255), (43, 59, 79, 255),
                border_rgba=(150, 182, 220, 96), border=1, sheen=0.24), "button-hover")
    save(chrome(128, 9, (28, 39, 54, 255), (38, 52, 70, 255),
                border_rgba=(110, 140, 176, 60), border=1, inner_shadow=1.0), "button-active")
    save(chrome(128, 9, (247, 178, 88, 255), (214, 138, 48, 255),
                border_rgba=(255, 214, 156, 120), border=1, sheen=0.30), "button-amber")
    save(chrome(128, 9, (255, 194, 108, 255), (226, 152, 60, 255),
                border_rgba=(255, 226, 176, 150), border=1, sheen=0.36), "button-amber-hover")
    save(chrome(128, 9, (38, 50, 68, 240), (30, 40, 55, 240),
                border_rgba=(104, 130, 164, 50), border=1, sheen=0.10), "tab")
    save(chrome(128, 9, (247, 178, 88, 255), (219, 145, 52, 255),
                border_rgba=(255, 226, 176, 140), border=1, sheen=0.28), "tab-active")
    save(chrome(128, 9, (34, 45, 61, 232), (26, 35, 47, 232),
                border_rgba=(92, 116, 146, 44), border=1), "chip")
    save(chrome(128, 10, (14, 19, 26, 252), (9, 13, 18, 252),
                border_rgba=(120, 148, 182, 60), border=1, sheen=0.05), "tip")
    save(chrome(128, 9, (33, 44, 60, 236), (24, 33, 45, 236),
                border_rgba=(100, 126, 158, 54), border=1, sheen=0.08), "iconbutton")
    save(chrome(128, 9, (247, 178, 88, 255), (216, 140, 50, 255),
                border_rgba=(255, 222, 168, 140), border=1, sheen=0.26), "iconbutton-active")
    save(chrome(128, 9, (20, 26, 35, 190), (14, 19, 26, 190),
                border_rgba=(76, 96, 122, 30), border=1), "iconbutton-muted")
    save(chrome(128, 8, (13, 18, 24, 255), (16, 22, 30, 255),
                border_rgba=(112, 138, 170, 64), border=1, inner_shadow=0.8), "textfield")
    save(chrome(128, 8, (18, 25, 34, 255), (22, 30, 40, 255),
                border_rgba=(238, 170, 82, 170), border=1, sheen=0.10), "textfield-focus")
    save(chrome(128, 10, (10, 14, 19, 226), (8, 11, 15, 226),
                border_rgba=(96, 122, 152, 62), border=1), "minimap")
    save(chrome(128, 11, (20, 26, 34, 244), (14, 19, 25, 244),
                border_rgba=(112, 140, 176, 54), border=1, stripe=(72, 200, 128, 255)), "toast-ok")
    save(chrome(128, 11, (20, 26, 34, 244), (14, 19, 25, 244),
                border_rgba=(112, 140, 176, 54), border=1, stripe=(242, 168, 62, 255)), "toast-warn")
    save(chrome(128, 11, (20, 26, 34, 244), (14, 19, 25, 244),
                border_rgba=(112, 140, 176, 54), border=1, stripe=(226, 96, 88, 255)), "toast-bad")
    save(chrome(128, 11, (20, 26, 34, 244), (14, 19, 25, 244),
                border_rgba=(112, 140, 176, 54), border=1, stripe=(150, 172, 200, 255)), "toast-info")

    # Research tree nodes: owned, affordable, locked, and the selection halo.
    save(disc(128, (46, 122, 74, 250), (28, 86, 52, 250), (126, 232, 152, 255), 2.2, glow=0.35), "tech-owned")
    save(disc(128, (54, 68, 88, 250), (36, 47, 62, 250), (242, 186, 78, 255), 2.2, glow=0.5), "tech-ready")
    save(disc(128, (30, 36, 46, 244), (20, 25, 33, 244), (92, 106, 124, 255), 2.0), "tech-locked")
    save(disc(128, (0, 0, 0, 0), (0, 0, 0, 0), (250, 202, 96, 255), 2.6, glow=0.9, hollow=True), "tech-ring")

    save(bar(16, 64, 8, (12, 16, 22, 190), (10, 13, 18, 190)), "scrollbar")
    save(bar(16, 64, 8, (86, 108, 136, 255), (62, 80, 104, 255), (140, 168, 200, 70)), "scrollbar-thumb")
    save(bar(16, 64, 8, (110, 134, 166, 255), (80, 100, 128, 255), (168, 196, 226, 90)), "scrollbar-thumb-hover")
    save(bar(16, 64, 8, (64, 84, 110, 255), (48, 64, 84, 255), (120, 148, 180, 60)), "scrollbar-thumb-active")
    save(bar(8, 128, 0, (17, 22, 30, 246), (8, 11, 16, 250)), "topbar")
    save(radial(128, (255, 255, 255, 150), (255, 255, 255, 0), 2.2), "glow")
    save(radial(256, (0, 0, 0, 0), (0, 0, 0, 150), 1.6), "vignette")

    count = 0
    for base, _dirs, files in os.walk(OUT):
        count += sum(1 for f in files if f.endswith(".png"))
    print("wrote", count, "assets to", OUT)

    # Contact sheet for eyeballing the set without a Unity editor.
    sheet = Image.new("RGBA", (8 * 76, ((len(ICONS) + 7) // 8) * 76), (16, 21, 29, 255))
    for index, (name, fn) in enumerate(ICONS.items()):
        icon = render_icon(fn, 32).resize((64, 64), Image.NEAREST)
        x = (index % 8) * 76 + 6
        y = (index // 8) * 76 + 6
        sheet.alpha_composite(icon, (x, y))
        small = render_icon(fn, 16)
        sheet.alpha_composite(small, (x + 46, y + 46))
    sheet_path = os.path.join(HERE, "ui-icons.png")
    sheet.convert("RGB").save(sheet_path)

    # Chrome sheet: samples at their native size against the in-game slate.
    chrome_list = ["panel", "card", "button", "button-hover", "button-active", "button-amber",
                   "tab", "tab-active", "chip", "tip", "iconbutton", "iconbutton-active",
                   "textfield", "textfield-focus", "minimap", "toast-ok", "toast-warn", "toast-bad"]
    cell_w, cell_h = 150, 84
    chrome_sheet = Image.new("RGBA", (cell_w * 6, cell_h * 3), (26, 44, 68, 255))
    for index, name in enumerate(chrome_list):
        art = Image.open(os.path.join(OUT, name + ".png")).convert("RGBA")
        art = art.resize((80, 56), Image.LANCZOS)
        x = (index % 6) * cell_w + 34
        y = (index // 6) * cell_h + 14
        chrome_sheet.alpha_composite(art, (x, y))
    chrome_path = os.path.join(HERE, "ui-chrome.png")
    chrome_sheet.convert("RGB").save(chrome_path)
    print("contact sheets", sheet_path, chrome_path)


if __name__ == "__main__":
    main()
