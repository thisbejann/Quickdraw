"""Rebuilds the Wheel's three font files from the Google Fonts variable fonts.

WPF can't use variable fonts, so each style is a static instance, trimmed to Latin to keep the .exe small.
Other scripts fall back to a system font. Needs `pip install fonttools`.

    python -I tools/make-fonts.py <folder with archivo.ttf and figtree.ttf>

The sources are ofl/archivo/Archivo[wdth,wght].ttf and ofl/figtree/Figtree[wght].ttf in github.com/google/fonts.
"""

import sys
from pathlib import Path

from fontTools.subset import Options, Subsetter
from fontTools.ttLib import TTFont
from fontTools.varLib.instancer import instantiateVariableFont

# Latin with its accents (Vietnamese too), punctuation, currency, letterlike symbols, arrows and the minus sign.
UNICODES = [
    *range(0x20, 0x7F), *range(0xA0, 0x250), *range(0x2B0, 0x370), *range(0x1E00, 0x1F00),
    *range(0x2000, 0x2070), *range(0x20A0, 0x20D0), *range(0x2100, 0x2150), *range(0x2190, 0x2200), 0x2212,
]

# (source, axes, file, family, style, weight, tracking in font units of 1000 per em).
# WPF has no letter spacing, so the name's tighter fit is part of its font.
FONTS = [
    ("archivo.ttf", {"wdth": 118, "wght": 800}, "QuickdrawName.ttf", "Quickdraw Name", "Regular", 800, -22),
    ("figtree.ttf", {"wght": 500}, "QuickdrawText-Medium.ttf", "Quickdraw Text", "Regular", 500, 0),
    ("figtree.ttf", {"wght": 600}, "QuickdrawText-SemiBold.ttf", "Quickdraw Text", "SemiBold", 600, 0),
]


def rename(font, family, style):
    names = font["name"]
    # Keep copyright and licence; replace everything that names the family or a variable instance.
    names.names = [n for n in names.names if n.nameID in (0, 5, 13, 14)]
    full = family if style == "Regular" else f"{family} {style}"
    legacy_family = family if style == "Regular" else full
    for name_id, value in ((1, legacy_family), (2, "Regular"), (3, full), (4, full),
                           (6, full.replace(" ", "")), (16, family), (17, style)):
        names.setName(value, name_id, 3, 1, 0x409)


def main(sources):
    out = Path(__file__).resolve().parent.parent / "src" / "Quickdraw.App" / "Fonts"
    out.mkdir(exist_ok=True)
    for source, axes, file, family, style, weight, tracking in FONTS:
        font = instantiateVariableFont(TTFont(Path(sources) / source), axes)
        options = Options()
        options.hinting = False
        options.layout_features = ["kern", "liga", "calt", "ccmp", "locl", "mark", "mkmk", "tnum"]
        options.name_IDs = ["*"]
        options.drop_tables += ["STAT"]
        subsetter = Subsetter(options)
        subsetter.populate(unicodes=UNICODES)
        subsetter.subset(font)
        rename(font, family, style)
        advances = font["hmtx"].metrics
        for glyph, (advance, bearing) in advances.items():
            # Combining marks have no advance and must keep none.
            if advance:
                advances[glyph] = (advance + tracking, bearing)
        font["OS/2"].usWeightClass = weight
        font["OS/2"].usWidthClass = 5
        font.save(out / file)
        metrics = font["OS/2"]
        print(f"{file}: {(out / file).stat().st_size:,} bytes, cap height {metrics.sCapHeight / font['head'].unitsPerEm:.4f}")


if __name__ == "__main__":
    main(sys.argv[1])
