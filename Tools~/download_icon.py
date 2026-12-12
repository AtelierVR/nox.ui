#!/usr/bin/env python3
"""Download a Material Symbols Rounded icon as a 512px white PNG for the nox.ui bundle.

Style: FILL 1, wght 700, GRAD 200, opsz 48 (the rounded, filled, heavy look).

Usage:
    python download_icon.py                       # interactive search, then download
    python download_icon.py keep                  # search check, then download
    python download_icon.py keep -o my_icon.png   # custom output
    python download_icon.py -q arrow -y           # search and take the first match
    python download_icon.py keep -s 256           # other size

Dependencies: pip install pillow fonttools brotli freetype-py

The first run downloads the whole Material Symbols Rounded variable font (~5 MB) to
Tools~/.cache to build the icon search index; later runs reuse it (--refresh to update).
"""

import argparse
import io
import re
import sys
import time
import uuid
import urllib.request
from pathlib import Path

try:
    import freetype
    from PIL import Image, ImageFont, ImageDraw
    from fontTools.ttLib import TTFont
except ImportError as error:
    sys.exit(f"Missing dependency: {error}. Run: pip install pillow fonttools brotli freetype-py")

USER_AGENT = (
    "Mozilla/5.0 (Windows NT 10.0; Win64; x64) AppleWebKit/537.36 "
    "(KHTML, like Gecko) Chrome/126.0 Safari/537.36"
)

FAMILY = "Material Symbols Rounded"
AXES = "opsz,wght,FILL,GRAD@20..48,100..700,0..1,-50..200"
STYLE = {"FILL": 1, "GRAD": 200, "opsz": 48, "wght": 700}

TOOL_DIR = Path(__file__).resolve().parent
PACKAGE_DIR = TOOL_DIR.parent
DEFAULT_DIR = PACKAGE_DIR / "Assets" / "ui" / "icons"
CACHE_DIR = TOOL_DIR / ".cache"
CACHE_FONT = CACHE_DIR / "materialsymbolsrounded.ttf"
CACHE_MAX_AGE = 30 * 24 * 3600


def fetch(url, timeout=90):
    request = urllib.request.Request(url, headers={"User-Agent": USER_AGENT})
    with urllib.request.urlopen(request, timeout=timeout) as response:
        return response.read()


def font_url():
    css_url = (
        "https://fonts.googleapis.com/css2"
        f"?family={FAMILY.replace(' ', '+')}:{AXES}&display=block"
    )
    css = fetch(css_url, timeout=30).decode("utf-8")
    match = re.search(r"url\((https://[^)]+)\)", css)
    if not match:
        sys.exit("No font URL in the Google Fonts CSS answer.")
    return match.group(1)


def load_font(refresh=False):
    """Returns a TTFont of the variable font, downloading/caching it as TTF."""
    fresh = CACHE_FONT.exists() and time.time() - CACHE_FONT.stat().st_mtime < CACHE_MAX_AGE
    if refresh or not fresh:
        CACHE_DIR.mkdir(parents=True, exist_ok=True)
        print("Downloading the Material Symbols Rounded font (~5 MB)...")
        data = fetch(font_url())
        font = TTFont(io.BytesIO(data))
        font.flavor = None
        font.save(CACHE_FONT)

    return TTFont(CACHE_FONT)


def icon_names(font):
    return sorted(
        name
        for name in font.getGlyphOrder()
        if name != ".notdef" and "." not in name
    )


def normalize(name):
    return name.strip().lower().replace(" ", "_").replace("-", "_")


def search(names, query):
    query = normalize(query)
    if not query:
        return names[:40]
    return [name for name in names if query in name]


def choose(matches):
    if not matches:
        return None

    for index, name in enumerate(matches, 1):
        print(f"  {index:3}. {name}")

    answer = input("Choose (number or exact name): ").strip()
    if not answer:
        return None

    if answer.isdigit():
        index = int(answer)
        return matches[index - 1] if 0 < index <= len(matches) else None

    return normalize(answer)


def codepoint(font, name):
    glyph = name.replace(" ", "_").replace("-", "_")

    if glyph not in font.getGlyphOrder():
        return None

    for code, glyph_name in font.getBestCmap().items():
        if glyph_name == glyph and code >= 0xE000:
            return code

    for code, glyph_name in font.getBestCmap().items():
        if glyph_name == glyph:
            return code

    return None


def coordinates(font, fill=True):
    values = []

    for axis in font["fvar"].axes:
        value = STYLE.get(axis.axisTag, axis.defaultValue)
        value = max(axis.minValue, min(axis.maxValue, value))

        if axis.axisTag == "FILL" and not fill:
            value = axis.minValue

        values.append(value)

    return tuple(values)


def render_fill_glyph(font, name, size):
    """The .fill glyph is the real filled shape: the FILL axis interpolation leaves a hole."""
    face = freetype.Face(str(CACHE_FONT))
    index = face.get_name_index(f"{name}.fill".encode())

    if not index:
        return None

    face.set_char_size(size * 64)
    face.set_var_design_coords(coordinates(font, fill=False))
    face.load_glyph(index, freetype.FT_LOAD_RENDER | freetype.FT_LOAD_NO_HINTING)

    bitmap = face.glyph.bitmap
    if bitmap.width == 0 or bitmap.rows == 0:
        return None

    mask = Image.frombytes(
        "L", (bitmap.pitch, bitmap.rows), bytes(bitmap.buffer), "raw", "L"
    ).crop((0, 0, bitmap.width, bitmap.rows))

    white = Image.new("L", mask.size, 255)
    return Image.merge("RGBA", (white, white, white, mask))


def render(font, code, size):
    ttf = str(CACHE_FONT)
    face = ImageFont.truetype(ttf, size)

    if hasattr(face, "set_variation_by_axes"):
        face.set_variation_by_axes(list(coordinates(font)))

    canvas = Image.new("RGBA", (size * 2, size * 2), (0, 0, 0, 0))
    ImageDraw.Draw(canvas).text(
        (size // 2, size // 2), chr(code), font=face, fill=(255, 255, 255, 255)
    )

    bounds = canvas.getbbox()
    if bounds is None:
        sys.exit("The icon rendered empty (the glyph has no outline).")

    return canvas.crop(bounds)


def compose(icon, size):
    if icon.width > size or icon.height > size:
        icon.thumbnail((size, size), Image.LANCZOS)

    output = Image.new("RGBA", (size, size), (0, 0, 0, 0))
    output.paste(icon, ((size - icon.width) // 2, (size - icon.height) // 2), icon)

    return output


def write_meta(path):
    meta = Path(str(path) + ".meta")
    if meta.exists():
        return

    template = next(DEFAULT_DIR.glob("*.png.meta"), None)
    if template is None:
        return

    text = template.read_text(encoding="utf-8")
    text = re.sub(r"guid: [0-9a-f]{32}", f"guid: {uuid.uuid4().hex}", text, count=1)
    meta.write_text(text, encoding="utf-8")


def main():
    parser = argparse.ArgumentParser(description="Download a Material Symbols Rounded icon.")
    parser.add_argument("name", nargs="?", help="icon name (searched before download)")
    parser.add_argument("-o", "--output", help="output PNG (default: Assets/ui/icons/<name>.png)")
    parser.add_argument("-s", "--size", type=int, default=512, help="output size in px (default 512)")
    parser.add_argument("-q", "--query", help="search term used when no name is given")
    parser.add_argument("-y", "--yes", action="store_true", help="take the first match without asking")
    parser.add_argument("--refresh", action="store_true", help="re-download the icon index font")
    parser.add_argument("--no-meta", action="store_true", help="do not create the .meta file")
    args = parser.parse_args()

    font = load_font(args.refresh)
    names = icon_names(font)

    query = args.name or args.query

    if not query:
        query = input("Search icon: ")

    matches = search(names, query)

    if args.name and normalize(args.name) in names:
        name = normalize(args.name)
    elif matches and args.yes:
        name = matches[0]
    elif matches:
        print(f"{len(matches)} match(es) for '{query}':")
        name = choose(matches[:40])
    else:
        sys.exit(f"No icon matches '{query}'.")

    if name is None or name not in names:
        sys.exit("No icon selected.")

    code = codepoint(font, name)
    icon = render_fill_glyph(font, name, args.size)

    if icon is None:
        if code is None:
            sys.exit(f"'{name}' has no unicode mapping in the font.")

        icon = render(font, code, args.size)

    output = Path(args.output) if args.output else DEFAULT_DIR / f"{name}.png"
    output.parent.mkdir(parents=True, exist_ok=True)

    compose(icon, args.size).save(output, "PNG", optimize=True)

    if not args.no_meta:
        write_meta(output)

    print(f"Saved {args.size}x{args.size} icon '{name}' to {output}")


if __name__ == "__main__":
    main()
