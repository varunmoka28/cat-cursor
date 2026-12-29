#!/usr/bin/env python3
"""Derive high-contrast white-tiger art from the verified orange assets.

The app only needs the generated PNGs. This small, dependency-light tool keeps
the derivation reproducible without changing alpha, frame geometry, or the
action-atlas layout. It uses ImageMagick only for lossless RGBA decode/encode.
"""

from __future__ import annotations

import subprocess
import sys
from pathlib import Path


def dimensions(path: Path) -> tuple[int, int]:
    value = subprocess.check_output(
        ["magick", "identify", "-format", "%w %h", str(path)], text=True
    ).strip()
    width, height = (int(v) for v in value.split())
    return width, height


def rgba_bytes(path: Path) -> bytes:
    return subprocess.check_output(["magick", str(path), "-depth", "8", "rgba:-"])


def write_png(path: Path, width: int, height: int, data: bytearray) -> None:
    subprocess.run(
        [
            "magick",
            "-size", f"{width}x{height}",
            "-depth", "8",
            "rgba:-",
            "-type", "TrueColorAlpha",
            "-define", "png:color-type=6",
            str(path),
        ],
        input=bytes(data),
        check=True,
    )


def edge_ring(alpha: bytearray, width: int, height: int, radius: int) -> bytearray:
    """Return an inward ring while leaving the original alpha untouched."""

    count = width * height
    inside = bytearray(1 if a >= 128 else 0 for a in alpha)
    ring = bytearray(count)
    frontier = bytearray(count)

    def has_outside_neighbor(index: int) -> bool:
        y, x = divmod(index, width)
        for dy in (-1, 0, 1):
            yy = y + dy
            if yy < 0 or yy >= height:
                return True
            row = yy * width
            for dx in (-1, 0, 1):
                xx = x + dx
                if xx < 0 or xx >= width:
                    return True
                if not inside[row + xx]:
                    return True
        return False

    for index, value in enumerate(inside):
        if value and has_outside_neighbor(index):
            frontier[index] = 1
            ring[index] = 1

    for _ in range(1, radius):
        next_frontier = bytearray(count)
        for index, value in enumerate(frontier):
            if not value:
                continue
            y, x = divmod(index, width)
            for dy in (-1, 0, 1):
                yy = y + dy
                if yy < 0 or yy >= height:
                    continue
                row = yy * width
                for dx in (-1, 0, 1):
                    xx = x + dx
                    if xx < 0 or xx >= width:
                        continue
                    neighbor = row + xx
                    if inside[neighbor] and not ring[neighbor]:
                        ring[neighbor] = 1
                        next_frontier[neighbor] = 1
        frontier = next_frontier
    return ring


def white_tiger(source: Path, destination: Path, ring_radius: int) -> None:
    width, height = dimensions(source)
    source_data = rgba_bytes(source)
    expected = width * height * 4
    if len(source_data) != expected:
        raise RuntimeError(f"unexpected RGBA byte count for {source}: {len(source_data)}")

    alpha = bytearray(source_data[index + 3] for index in range(0, expected, 4))
    ring = edge_ring(alpha, width, height, ring_radius)
    output = bytearray(expected)

    for pixel in range(width * height):
        source_index = pixel * 4
        r, g, b, a = source_data[source_index : source_index + 4]
        output[source_index + 3] = a
        if a == 0:
            # Avoid transparent RGB leaking through Metal's linear filtering.
            continue

        if a < 128 or ring[pixel]:
            value = 4
        else:
            luminance = (0.299 * r + 0.587 * g + 0.114 * b) / 255.0
            # A high-key contrast curve keeps the coat white while pushing
            # stripes, pupils, nose, mouth lines, and the original outline to
            # black. The low end is deliberately steeper for the small action
            # frames, where gray stripes otherwise lose their definition.
            position = max(0.0, min(1.0, (luminance - 0.23) / 0.27))
            value = round(255.0 * position * position * (3.0 - 2.0 * position))
            value = max(8, min(255, value))

        # A neutral white/black palette is intentional. Keeping the channels
        # equal makes this a clearly monochrome white tiger instead of another
        # muddy gray colour variant.
        output[source_index] = value
        output[source_index + 1] = value
        output[source_index + 2] = value

    destination.parent.mkdir(parents=True, exist_ok=True)
    write_png(destination, width, height, output)


def main() -> int:
    root = Path(__file__).resolve().parents[1]
    assets = root / "Assets" / "Tiger"
    white_tiger(assets / "tiger-hero.png", assets / "tiger-hero-black.png", 7)
    white_tiger(assets / "tiger-actions.png", assets / "tiger-actions-black.png", 3)
    return 0


if __name__ == "__main__":
    raise SystemExit(main())
