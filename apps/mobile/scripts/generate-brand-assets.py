#!/usr/bin/env python3
"""Generates the placeholder Villora icon, adaptive icon, splash glyph and favicon.

Pure standard library (zlib + struct), so it needs no image tooling. The PNGs are committed; run this
only to regenerate them:  python3 apps/mobile/scripts/generate-brand-assets.py

These are provisional brand assets (the product name is provisional, ADR 0006). Replace them through a
design review before any store release. Colors come from .kiro/steering/ux-accessibility.md.
"""
import math
import os
import struct
import zlib

PRIMARY = (0x17, 0x6B, 0x45)
CREAM = (0xF7, 0xFB, 0xF4)
ACCENT = (0xEB, 0x89, 0x2F)

OUT = os.path.join(os.path.dirname(__file__), "..", "assets", "images")
SUB = 3  # 3x3 sub-samples per pixel for anti-aliasing


def write_png(path, size, pixels):
    """pixels: bytearray of RGBA, row-major."""
    raw = bytearray()
    stride = size * 4
    for y in range(size):
        raw.append(0)
        raw.extend(pixels[y * stride:(y + 1) * stride])

    def chunk(tag, data):
        body = tag + data
        return struct.pack(">I", len(data)) + body + struct.pack(">I", zlib.crc32(body) & 0xFFFFFFFF)

    png = b"\x89PNG\r\n\x1a\n"
    png += chunk(b"IHDR", struct.pack(">IIBBBBB", size, size, 8, 6, 0, 0, 0))
    png += chunk(b"IDAT", zlib.compress(bytes(raw), 9))
    png += chunk(b"IEND", b"")
    os.makedirs(os.path.dirname(path), exist_ok=True)
    with open(path, "wb") as f:
        f.write(png)


def seg_distance(px, py, ax, ay, bx, by):
    dx, dy = bx - ax, by - ay
    t = max(0.0, min(1.0, ((px - ax) * dx + (py - ay) * dy) / (dx * dx + dy * dy)))
    cx, cy = ax + t * dx, ay + t * dy
    return math.hypot(px - cx, py - cy)


def glyph_color(x, y, scale, v_color, sun_color):
    """Color of the logo at design-space point (x, y) in a 1024 grid, or None. Scale is about the center."""
    cx = cy = 512.0
    gx = (x - cx) / scale + cx
    gy = (y - cy) / scale + cy
    # Sun above the V.
    if math.hypot(gx - 512, gy - 300) <= 118:
        return sun_color
    # V: two thick round-capped strokes meeting at the bottom.
    half = 62
    if seg_distance(gx, gy, 262, 470, 512, 850) <= half or seg_distance(gx, gy, 762, 470, 512, 850) <= half:
        return v_color
    return None


def render(size, scale, background, v_color, sun_color):
    px = bytearray(size * size * 4)
    step = 1024.0 / size
    for j in range(size):
        for i in range(size):
            r = g = b = a = 0.0
            for sj in range(SUB):
                for si in range(SUB):
                    x = (i + (si + 0.5) / SUB) * step
                    y = (j + (sj + 0.5) / SUB) * step
                    color = glyph_color(x, y, scale, v_color, sun_color)
                    if color is not None:
                        r += color[0]; g += color[1]; b += color[2]; a += 255
                    elif background is not None:
                        r += background[0]; g += background[1]; b += background[2]; a += 255
            n = SUB * SUB
            alpha = a / n
            o = (j * size + i) * 4
            if alpha > 0:
                # Average premultiplied sums back to straight color.
                cover = a / 255.0
                px[o] = int(round(r / cover)); px[o + 1] = int(round(g / cover)); px[o + 2] = int(round(b / cover))
            px[o + 3] = int(round(alpha))
    return px


def main():
    # App icon: opaque, glyph on the primary color (iOS applies its own mask).
    write_png(os.path.join(OUT, "icon.png"), 1024, render(1024, 1.0, PRIMARY, CREAM, ACCENT))
    # Android adaptive foreground: transparent, glyph inside the 66% safe zone; background color in app.config.ts.
    write_png(os.path.join(OUT, "adaptive-icon.png"), 1024, render(1024, 0.62, None, CREAM, ACCENT))
    # Splash glyph: transparent, primary V on the cream splash background.
    write_png(os.path.join(OUT, "splash-icon.png"), 512, render(512, 0.9, None, PRIMARY, ACCENT))
    # Web favicon and PWA-size icon.
    write_png(os.path.join(OUT, "favicon.png"), 64, render(64, 1.0, PRIMARY, CREAM, ACCENT))
    print("wrote icon.png, adaptive-icon.png, splash-icon.png, favicon.png to", os.path.abspath(OUT))


if __name__ == "__main__":
    main()
