"""The sample day's pictures ([S-2056]): the Store wallpapers' illustrations, scaled and cropped to
16:9 JPEGs the pure SDK embeds (src/Themia.Sdk/Samples/Pictures/<slug>.jpg).

    python scripts/sample-pictures.py <folder of the wallpapers' PNGs> [--width 1600] [--quality 85]

The wallpapers are listed with their authors and licences in store/wallpapers.json; their files are
git-ignored (node store/wallpapers.mjs fetches them). Only those under the Unsplash License are made:
the catalogue in src/Themia.Sdk/Samples/SamplePictures.cs and THIRD-PARTY-NOTICES.md name the same ten.
"""

import argparse
import json
import pathlib
import sys

from PIL import Image

ROOT = pathlib.Path(__file__).resolve().parent.parent
OUT = ROOT / "src" / "Themia.Sdk" / "Samples" / "Pictures"
LICENCE = "Unsplash License"


def cover(image: Image.Image, width: int, height: int) -> Image.Image:
    """Scaled to fill width x height, its middle kept."""
    scale = max(width / image.width, height / image.height)
    w, h = round(image.width * scale), round(image.height * scale)
    scaled = image.resize((w, h), Image.LANCZOS)
    left, top = (w - width) // 2, (h - height) // 2
    return scaled.crop((left, top, left + width, top + height))


def main() -> int:
    parser = argparse.ArgumentParser(description=__doc__, formatter_class=argparse.RawDescriptionHelpFormatter)
    parser.add_argument("source", type=pathlib.Path, help="the folder holding <name>.png for each wallpaper")
    parser.add_argument("--width", type=int, default=1600)
    parser.add_argument("--quality", type=int, default=85)
    args = parser.parse_args()

    wallpapers = json.loads((ROOT / "store" / "wallpapers.json").read_text(encoding="utf-8"))["wallpapers"]
    chosen = [w for w in wallpapers if w["licence"] == LICENCE]
    width, height = args.width, args.width * 9 // 16
    OUT.mkdir(parents=True, exist_ok=True)

    total = 0
    for w in chosen:
        source = args.source / f"{w['name']}.png"
        if not source.is_file():
            print(f"missing: {source}", file=sys.stderr)
            return 1
        with Image.open(source) as image:
            picture = cover(image.convert("RGB"), width, height)
        target = OUT / f"{w['name']}.jpg"
        picture.save(target, "JPEG", quality=args.quality, optimize=True, progressive=False)
        size = target.stat().st_size
        total += size
        print(f"{target.name}: {width}x{height}, {size} bytes")

    print(f"{len(chosen)} pictures, {total} bytes")
    return 0


if __name__ == "__main__":
    sys.exit(main())
