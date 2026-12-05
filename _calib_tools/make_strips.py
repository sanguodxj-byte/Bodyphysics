import os, sys, io, base64
import numpy as np
from PIL import Image, ImageDraw
sys.path.insert(0, r"D:\rimmod\Bodyphysics\_calib_tools")
from calib_engine import RACES, CS_PATH, find_dir_tex, parse_specs_from_cs, render_panel

specs = parse_specs_from_cs(CS_PATH)

# 1. Generate compact 4-col WebP strips (2-3 races per strip, ~28KB base64 each)
STRIP_DIR = r"D:\rimmod\Bodyphysics\_calib_tools\strips"
os.makedirs(STRIP_DIR, exist_ok=True)

groups = [
    ("g0", ["MugirlFull", "TailinFull", "KorossaCompact"]),
    ("g1", ["DragonianLow", "CinderFull", "KiiroPetite"]),
    ("g2", ["MihoBalanced", "MiliraNatural", "NivarianHigh"]),
    ("g3", ["MaruPetite", "MoyoBalanced", "WolfeinPetite"]),
    ("g4", ["EponaNatural", "KurinBalanced", "YuranCompact"]),
    ("g5", ["VigilFull", "MinchoMedium", "MinchoLarge"]),
    ("g6", ["SnowLeopardFull", "LinglanNatural", "SmeltedLoongFull"]),
]

def build_strips(prefix="pre"):
    for gname, bands in groups:
        cell = 176
        pad = 4
        hh = 18
        W = 4 * cell + 5 * pad
        H = len(bands) * (cell + hh + pad) + pad
        cv = Image.new("RGBA", (W, H), (20, 22, 28, 255))
        dr = ImageDraw.Draw(cv)
        for ri, band in enumerate(bands):
            info = RACES[band]
            spec = specs[band]
            yt = pad + ri * (cell + hh + pad)
            dr.text((pad, yt + 2), f"{info['label']} ({band})", fill=(245, 248, 255, 255))
            ps = find_dir_tex(info["body"], "south")
            pe = find_dir_tex(info["body"], "east")
            pnls = [
                render_panel(ps, spec, "south", cell, (0.22, 0.78), (0.28, 0.72), overlay=False, flat_bg=True),
                render_panel(ps, spec, "south", cell, (0.22, 0.78), (0.28, 0.72), overlay=True, flat_bg=True),
                render_panel(pe, spec, "east",  cell, (0.28, 0.88), (0.28, 0.72), overlay=False, flat_bg=True),
                render_panel(pe, spec, "east",  cell, (0.28, 0.88), (0.28, 0.72), overlay=True, flat_bg=True),
            ]
            for ci, p in enumerate(pnls):
                cv.paste(p, (pad + ci * (cell + pad), yt + hh))
        outp = os.path.join(STRIP_DIR, f"{prefix}_{gname}.webp")
        cv.convert("RGB").save(outp, "WEBP", quality=72)
        b64len = len(base64.b64encode(open(outp, "rb").read()))
        print(f"{outp} b64={b64len}")

if __name__ == "__main__":
    pref = sys.argv[1] if len(sys.argv) > 1 else "pre"
    build_strips(pref)
