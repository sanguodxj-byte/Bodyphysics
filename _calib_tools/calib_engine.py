import os, re, sys, math, base64
import numpy as np
from PIL import Image, ImageDraw, ImageFont

CS_PATH = r"D:\rimmod\Bodyphysics\Source\RatkinMihoEarTailSway\MihoBreastTopology.cs"
OUT_DIR = r"D:\rimmod\Bodyphysics\_calib_tools\sheets"
GIF_DIR = r"D:\rimmod\Bodyphysics\GIFs\Normal"
os.makedirs(OUT_DIR, exist_ok=True)
os.makedirs(GIF_DIR, exist_ok=True)

# Exact body texture base paths (without _south.png / _east.png / _north.png)
RACES = {
    "MugirlFull": {
        "label": "Mugirl [BENCHMARK]",
        "body": r"D:\Steam\steamapps\common\RimWorld\Mods\HAR.MugirlRace\Textures\Mugirl\Bodies\Naked_Female",
    },
    "TailinFull": {
        "label": "Tailin",
        "body": r"D:\Steam\steamapps\workshop\content\294100\3579946307\Textures\Things\Tailin\bodys\Naked_Female",
    },
    "KorossaCompact": {
        "label": "Korossa",
        "body": r"D:\Steam\steamapps\workshop\content\294100\3429142659\Contents\Textures\Things\Pawn\KJWlike\Bodies\Fur\Naked_Female",
    },
    "DragonianLow": {
        "label": "Dragonian",
        "body": r"D:\Steam\steamapps\workshop\content\294100\2960593459\cont\Textures\Dragonian\Dragonianlike\Bodies\Naked_Thin",
    },
    "CinderFull": {
        "label": "Cinder",
        "body": r"D:\Steam\steamapps\workshop\content\294100\3421959154\Textures\Things\Pawn\Humanlike\Body\CinderNaked_Female",
    },
    "KiiroPetite": {
        "label": "Kiiro",
        "body": r"D:\Steam\steamapps\workshop\content\294100\2988200143\Textures\Kiiro\Body\Naked_Female",
    },
    "MihoBalanced": {
        "label": "Miho",
        "body": r"D:\Steam\steamapps\workshop\content\294100\2816826107\Cont\Textures\Miho\Body\Naked_Female",
    },
    "MiliraNatural": {
        "label": "Milira",
        "body": r"D:\Steam\steamapps\workshop\content\294100\3256974620\Content\Textures\Milira\Pawn\Body\Naked_Female",
    },
    "NivarianHigh": {
        "label": "Nivarian",
        "body": r"D:\Steam\steamapps\workshop\content\294100\3624805128\Content\Textures\Nivarian\Race\Bodies\F\NivarianBodies_Female",
    },
    "MaruPetite": {
        "label": "Maru",
        "body": r"D:\Steam\steamapps\workshop\content\294100\2817638066\Contents\Textures\marulike\Bodies\Naked_Female",
    },
    "MoyoBalanced": {
        "label": "Moyo",
        "body": r"D:\Steam\steamapps\workshop\content\294100\3251469618\Contents\Textures\Moyo\Body\Naked_Female",
    },
    "WolfeinPetite": {
        "label": "Wolfein",
        "body": r"D:\Steam\steamapps\workshop\content\294100\3473140562\Content\Textures\Wolfein\Body\Naked_Female",
    },
    "EponaNatural": {
        "label": "Epona",
        "body": r"D:\Steam\steamapps\workshop\content\294100\3514746737\Content\Textures\Things\Pawn\Alien_Epona\Bodies\Naked_Female",
    },
    "KurinBalanced": {
        "label": "Kurin",
        "body": r"D:\Steam\steamapps\workshop\content\294100\2326430787\Textures\Kurin\Body\A\Naked_Female",
    },
    "YuranCompact": {
        "label": "Yuran",
        "body": r"D:\Steam\steamapps\workshop\content\294100\2844129100\cont\Textures\Yuran\Yuranlike\Bodies\Naked_Thin",
    },
    "VigilFull": {
        "label": "Vigil",
        "body": r"D:\Steam\steamapps\workshop\content\294100\3473101740\Textures\VigilRace\Body\Naked_Female",
    },
    "MinchoMedium": {
        "label": "MinchoMedium",
        "body": r"D:\Steam\steamapps\workshop\content\294100\2477501851\Content\Textures\Mincho_Appearance\Mincho_Body\Naked_Mincho_Body_Medium_Mintchoco_Slime",
    },
    "MinchoLarge": {
        "label": "MinchoLarge",
        "body": r"D:\Steam\steamapps\workshop\content\294100\2477501851\Content\Textures\Mincho_Appearance\Mincho_Body\Naked_Mincho_Body_Large_Mintchoco_Humanlike",
    },
    "SnowLeopardFull": {
        "label": "SnowLeopard",
        "body": r"D:\Steam\steamapps\common\RimWorld\Mods\WhiteDoveLinQiyu\Textures\Things\Pawn\SnowLeopard\Bodies\Naked_SnowLeopard_LQY_SnowLeopard_BodyType",
    },
    "LinglanNatural": {
        "label": "Linglan",
        "body": r"D:\Steam\steamapps\common\RimWorld\Mods\Suzuran\Textures\Things\Pawn\Linglan\Bodies\Naked_Linglan_Body",
    },
    "SmeltedLoongFull": {
        "label": "SmeltedLoong",
        "body": r"D:\Steam\steamapps\workshop\content\294100\3578170180\Textures\Things\Pawn\Bodies\SmeltedLoongBodyBW",
    },
    "AyaFull": {
        "label": "AyaSilkiera",
        "body": r"D:\Steam\steamapps\workshop\content\294100\2233666290\Textures\HAR_SK\Bodies\Naked_Female",
    },
    "AyaOutermFull": {
        "label": "AyaOuterm",
        "body": r"D:\Steam\steamapps\workshop\content\294100\3675887482\Textures\HAR_OT\Bodies\Naked_Female",
    },
}

def find_dir_tex(base, suffix):
    for sfx in (f"_{suffix}.png", f"_{suffix.capitalize()}.png", f"_{suffix.upper()}.png"):
        p = base + sfx
        if os.path.isfile(p):
            return p
    return None

def parse_specs_from_cs(cs_path):
    """Read all chest envelope specs directly from Defs/BodyPhysicsPatchDefs/*.xml (pure XML source of truth)."""
    import glob
    import xml.etree.ElementTree as ET

    defs_dir = os.path.join(os.path.dirname(os.path.dirname(os.path.dirname(cs_path))), "Defs", "BodyPhysicsPatchDefs")
    specs = {}
    if os.path.isdir(defs_dir):
        for xp in sorted(glob.glob(os.path.join(defs_dir, "*.xml"))):
            rt = ET.parse(xp).getroot()
            for el in rt.findall("BodySoftPhysics.BodyPhysicsPatchDef"):
                env = el.find("chestEnvelope")
                if env is None:
                    continue
                d = {"sideBellyPush": 0.044, "hasNorthSilhouette": False}
                for ch in env:
                    val = (ch.text or "").strip()
                    if val.lower() == "true":
                        d[ch.tag] = True
                    elif val.lower() == "false":
                        d[ch.tag] = False
                    else:
                        d[ch.tag] = float(val)
                if "pivotSouthU" not in d or d["pivotSouthU"] < 0:
                    d["pivotSouthU"] = d["southUCenter"] * 0.60 + d["southUInner"] * 0.40
                if "pivotSouthV" not in d or d["pivotSouthV"] < 0:
                    d["pivotSouthV"] = d["southVCenter"] * 0.45 + d["southVTop"] * 0.55
                if "pivotSideU" not in d or d["pivotSideU"] < 0:
                    d["pivotSideU"] = min(1.0, max(0.0, d["sideWallU"] + 0.022))
                if "pivotSideV" not in d or d["pivotSideV"] < 0:
                    d["pivotSideV"] = d["sideVBot"] * 0.28 + d["sideVTop"] * 0.72
                preset = (el.findtext("presetBand") or "").strip()
                dn = (el.findtext("defName") or "").strip()
                if preset and preset not in specs:
                    specs[preset] = d
                if dn:
                    specs[dn] = d
    return specs

def smootherstep(edge0, edge1, x):
    denom = edge1 - edge0
    if isinstance(denom, (int, float)) and abs(denom) < 1e-6:
        return np.where(x >= edge1, 1.0, 0.0)
    t = np.clip((x - edge0) / denom, 0.0, 1.0)
    return t * t * t * (t * (t * 6.0 - 15.0) + 10.0)

def eval_south_half(spec, u_side, v):
    half_span_v = max(0.042, 0.5 * (spec["southVTop"] - spec["southVBot"]))
    half_span_u = max(0.052, 0.5 * (spec["southUInner"] - spec["southUOuter"]))

    dist_out = 0.5 - u_side
    outer_drop = half_span_v * 0.48 * smootherstep(0.055, max(0.105, 0.5 - spec["southUOuter"]), dist_out)
    top_limit = spec["southVTop"] - outer_drop
    v_top = smootherstep(top_limit, top_limit - half_span_v * 0.72, v)

    bot_limit = spec["southVBot"] - 0.010 * smootherstep(0.09, 0.15, dist_out)
    v_bot = smootherstep(bot_limit, bot_limit + half_span_v * 0.80, v)

    cleavage = smootherstep(spec["southUInner"], spec["southUInner"] - 0.042, u_side)
    outer_gate = smootherstep(spec["southUOuter"], spec["southUOuter"] + half_span_u * 0.62, u_side)

    du = (u_side - spec["southUCenter"]) / (half_span_u * 1.18)
    dv = (v - spec["southVCenter"]) / (half_span_v * 1.05)
    dome_raw = np.clip(1.0 - 0.40 * (du * du + dv * dv), 0.0, 1.0)

    w_total = dome_raw * v_top * v_bot * cleavage * outer_gate
    tip_ratio = 0.25 + 0.60 * smootherstep(spec["southVTop"] - 0.02, spec["southVCenter"] - 0.025, v) \
                             * smootherstep(spec["southUInner"] - 0.01, spec["southUCenter"] - 0.015, u_side)
    return w_total * (1.0 - tip_ratio), w_total * tip_ratio

def eval_side_profile(spec, tex_u, v):
    half_span_v = max(0.044, 0.5 * (spec["sideVTop"] - spec["sideVBot"]))
    curve_t = smootherstep(spec["sideVBot"] + 0.064, spec["sideVBot"] - 0.008, v)
    wall_u = spec["sideWallU"] + spec["sideBellyPush"] * np.power(curve_t, 1.30)
    front_gate = smootherstep(wall_u - 0.002, wall_u + 0.022, tex_u)

    detach_u = spec["sideWallU"] + spec["sideBellyPush"]
    underbust_v = spec["sideVBot"] - spec["sideUnderbustDrop"] * smootherstep(detach_u - 0.010, detach_u + 0.018, tex_u)
    v_bot = smootherstep(underbust_v - 0.004, underbust_v + half_span_v * 0.24, v)

    top_limit = spec["sideVTop"] - 0.036 * smootherstep(spec["sideWallU"] + 0.015, spec["sideTipU"] - 0.10, tex_u)
    v_top = smootherstep(top_limit, top_limit - half_span_v * 0.52, v)

    air_taper = smootherstep(spec["sideTipU"], spec["sideTipU"] - 0.065, tex_u)

    w_total = front_gate * v_bot * v_top * air_taper
    tip_ratio = 0.25 + 0.65 * smootherstep(wall_u + 0.008, wall_u + (spec["sideTipU"] - 0.07 - wall_u) * 0.62, tex_u) \
                             * smootherstep(spec["sideVTop"] - 0.025, spec["sideVBot"] + 0.015, v)
    return w_total * (1.0 - tip_ratio), w_total * tip_ratio

def eval_north_half(spec, u_side, v):
    if not spec.get("hasNorthSilhouette", False):
        z = np.zeros_like(u_side)
        return z, z
    is_wide = spec["southUOuter"] <= 0.335
    back_wall_u = 0.408 if is_wide else 0.436
    outer_air_u = (spec["southUOuter"] - 0.035) if is_wide else (spec["southUOuter"] + 0.010)

    back_wall = smootherstep(back_wall_u, back_wall_u - 0.032, u_side)
    outer_air = smootherstep(outer_air_u, outer_air_u + 0.045, u_side)
    v_top = smootherstep(spec["southVTop"] - 0.015, spec["southVCenter"] + 0.015, v)
    v_bot = smootherstep(spec["southVBot"] + 0.015, spec["southVCenter"] - 0.015, v)

    gain = 0.64 if is_wide else 0.50
    w_total = back_wall * outer_air * v_top * v_bot * gain
    return w_total * 0.45, w_total * 0.55

def eval_weights_grid(spec, facing, H, W):
    # u: 0..1 left to right; v: 1..0 top to bottom
    u = (np.arange(W, dtype=np.float32) + 0.5) / W
    v = 1.0 - (np.arange(H, dtype=np.float32) + 0.5) / H
    uu, vv = np.meshgrid(u, v)
    if facing == "south":
        wRR, wRT = eval_south_half(spec, uu, vv)
        wLR, wLT = eval_south_half(spec, 1.0 - uu, vv)
    elif facing == "north":
        wLR, wLT = eval_north_half(spec, uu, vv)
        wRR, wRT = eval_north_half(spec, 1.0 - uu, vv)
    else: # east
        sR, sT = eval_side_profile(spec, uu, vv)
        wRR, wRT = sR * 0.82, sT * 0.82
        wLR, wLT = sR * 0.18, sT * 0.18
    total = wLR + wLT + wRR + wRT
    scale = np.where(total > 1.0, 1.0 / np.maximum(total, 1e-6), 1.0)
    return wLR * scale, wLT * scale, wRR * scale, wRT * scale, np.minimum(total, 1.0)

def render_panel(img_path, spec, facing, out_size=300, u_range=(0.15, 0.90), v_range=(0.18, 0.78), overlay=True, flat_bg=False):
    # Create dark checker background
    panel = Image.new("RGBA", (out_size, out_size), (34, 38, 46, 255))
    if not img_path or not os.path.isfile(img_path):
        d = ImageDraw.Draw(panel)
        d.text((10, 10), "MISSING", fill=(255, 80, 80, 255))
        return panel

    src = Image.open(img_path).convert("RGBA")
    W, H = src.size
    # Crop UV window
    u0, u1 = u_range
    v0, v1 = v_range
    x0, x1 = int(round(u0 * W)), int(round(u1 * W))
    y0, y1 = int(round((1.0 - v1) * H)), int(round((1.0 - v0) * H))
    crop = src.crop((x0, y0, x1, y1)).resize((out_size, out_size), Image.Resampling.NEAREST if (x1-x0) < 128 else Image.Resampling.BILINEAR)

    if flat_bg:
        panel = Image.new("RGBA", (out_size, out_size), (42, 46, 54, 255))
    else:
        arr_bg = np.zeros((out_size, out_size, 4), dtype=np.uint8)
        yy, xx = np.indices((out_size, out_size))
        chk = ((xx // 12) + (yy // 12)) % 2
        arr_bg[chk == 0] = [44, 48, 56, 255]
        arr_bg[chk == 1] = [56, 62, 72, 255]
        panel = Image.fromarray(arr_bg, "RGBA")
    panel = Image.alpha_composite(panel, crop)

    if overlay:
        # Compute weights at out_size directly on the cropped UV range
        u = np.linspace(u0, u1, out_size, endpoint=False) + 0.5 * (u1 - u0) / out_size
        v = np.linspace(v1, v0, out_size, endpoint=False) - 0.5 * (v1 - v0) / out_size
        uu, vv = np.meshgrid(u, v)
        if facing == "south":
            wRR, wRT = eval_south_half(spec, uu, vv)
            wLR, wLT = eval_south_half(spec, 1.0 - uu, vv)
            w = np.minimum(wRR + wRT + wLR + wLT, 1.0)
        elif facing == "north":
            wLR, wLT = eval_north_half(spec, uu, vv)
            wRR, wRT = eval_north_half(spec, 1.0 - uu, vv)
            w = np.minimum(wRR + wRT + wLR + wLT, 1.0)
        else:
            sR, sT = eval_side_profile(spec, uu, vv)
            w = np.minimum(sR + sT, 1.0)

        # Heatmap overlay: cyan (low 0.03..0.3) -> yellow (0.3..0.6) -> red (0.6..1.0)
        ov = np.zeros((out_size, out_size, 4), dtype=np.uint8)
        m = w > 0.02
        # Color ramp
        r = np.clip((w - 0.25) / 0.45, 0, 1) * 255
        g = np.where(w < 0.5, np.clip(w / 0.35, 0, 1) * 255, np.clip((1.0 - w) / 0.5, 0, 1) * 255)
        b = np.clip((0.35 - w) / 0.35, 0, 1) * 255
        a = np.where(m, np.clip(45 + w * 135, 0, 180), 0)
        ov[..., 0] = r.astype(np.uint8)
        ov[..., 1] = g.astype(np.uint8)
        ov[..., 2] = b.astype(np.uint8)
        ov[..., 3] = a.astype(np.uint8)

        # Crisp contour lines at w=0.05 (bright green) and w=0.35 (bright white)
        for thresh, col in ((0.05, (0, 255, 120, 230)), (0.40, (255, 255, 255, 220))):
            mask = w >= thresh
            edge = mask & ~(
                np.roll(mask, 1, 0) & np.roll(mask, -1, 0) & np.roll(mask, 1, 1) & np.roll(mask, -1, 1)
            )
            ov[edge] = col

        panel = Image.alpha_composite(panel, Image.fromarray(ov, "RGBA"))

    # Draw UV grid lines every 0.05
    d = ImageDraw.Draw(panel)
    for gi in range(0, 21):
        gu = gi * 0.05
        if u0 <= gu <= u1:
            px = int(round((gu - u0) / (u1 - u0) * out_size))
            col = (255, 255, 255, 90) if (gi % 2 == 0) else (200, 200, 200, 45)
            d.line([(px, 0), (px, out_size)], fill=col, width=1)
            if gi % 2 == 0 and px < out_size - 24:
                d.text((px + 2, out_size - 13), f"{gu:.1f}", fill=(255, 255, 180, 230))
        gv = gi * 0.05
        if v0 <= gv <= v1:
            py = int(round((v1 - gv) / (v1 - v0) * out_size))
            col = (255, 255, 255, 90) if (gi % 2 == 0) else (200, 200, 200, 45)
            d.line([(0, py), (out_size, py)], fill=col, width=1)
            if gi % 2 == 0 and py > 10:
                d.text((2, py - 11), f"{gv:.1f}", fill=(180, 255, 255, 230))

    # Draw pivot marker if overlay
    if overlay:
        pivots = []
        if facing == "south":
            pivots = [(spec["pivotSouthU"], spec["pivotSouthV"]), (1.0 - spec["pivotSouthU"], spec["pivotSouthV"])]
        elif facing == "east":
            pivots = [(spec["pivotSideU"], spec["pivotSideV"])]
        for pu, pv in pivots:
            px = int(round((pu - u0) / (u1 - u0) * out_size))
            py = int(round((v1 - pv) / (v1 - v0) * out_size))
            d.line([(px - 5, py), (px + 5, py)], fill=(255, 0, 255, 255), width=2)
            d.line([(px, py - 5), (px, py + 5)], fill=(255, 0, 255, 255), width=2)

    return panel

def make_sheet(sheet_name, band_list, specs):
    cell = 280
    pad = 8
    header_h = 26
    cols = 4 # South clean, South overlay, East clean, East overlay (North only if needed or 5th col)
    cols = 5 # South clean, South overlay, East clean, East overlay, North overlay
    W_tot = cols * cell + (cols + 1) * pad
    H_tot = len(band_list) * (cell + header_h + pad) + pad
    canvas = Image.new("RGBA", (W_tot, H_tot), (20, 22, 28, 255))
    draw = ImageDraw.Draw(canvas)

    for ri, band in enumerate(band_list):
        info = RACES[band]
        spec = specs[band]
        y_top = pad + ri * (cell + header_h + pad)
        s_txt = (f"{info['label']} ({band}) | "
                 f"S: v=[{spec['southVBot']:.3f}..{spec['southVTop']:.3f}] u=[{spec['southUOuter']:.3f}..{spec['southUInner']:.3f}] | "
                 f"E: u=[{spec['sideWallU']:.3f}+{spec['sideBellyPush']:.3f}..{spec['sideTipU']:.3f}] v=[{spec['sideVBot']:.3f}-{spec['sideUnderbustDrop']:.3f}..{spec['sideVTop']:.3f}] | "
                 f"N={spec.get('hasNorthSilhouette', False)}")
        draw.text((pad, y_top + 5), s_txt, fill=(240, 245, 255, 255))

        p_south = find_dir_tex(info["body"], "south")
        p_east = find_dir_tex(info["body"], "east")
        p_north = find_dir_tex(info["body"], "north")

        panels = [
            render_panel(p_south, spec, "south", cell, (0.20, 0.80), (0.25, 0.75), overlay=False),
            render_panel(p_south, spec, "south", cell, (0.20, 0.80), (0.25, 0.75), overlay=True),
            render_panel(p_east,  spec, "east",  cell, (0.25, 0.92), (0.25, 0.75), overlay=False),
            render_panel(p_east,  spec, "east",  cell, (0.25, 0.92), (0.25, 0.75), overlay=True),
            render_panel(p_north, spec, "north", cell, (0.20, 0.80), (0.25, 0.75), overlay=True),
        ]
        for ci, pnl in enumerate(panels):
            x_left = pad + ci * (cell + pad)
            canvas.paste(pnl, (x_left, y_top + header_h))

    out_path = os.path.join(OUT_DIR, f"{sheet_name}.png")
    canvas.convert("RGB").save(out_path, optimize=True)
    print(f"Saved {out_path} ({W_tot}x{H_tot})")
    return out_path

if __name__ == "__main__":
    specs = parse_specs_from_cs(CS_PATH)
    print(f"Parsed {len(specs)} specs from C#")
    sheets = [
        ("sheet_0_bench", ["MugirlFull", "TailinFull", "KorossaCompact", "DragonianLow"]),
        ("sheet_1", ["CinderFull", "KiiroPetite", "MihoBalanced", "MiliraNatural"]),
        ("sheet_2", ["NivarianHigh", "MaruPetite", "MoyoBalanced", "WolfeinPetite"]),
        ("sheet_3", ["EponaNatural", "KurinBalanced", "YuranCompact", "VigilFull"]),
        ("sheet_4", ["MinchoMedium", "MinchoLarge", "SnowLeopardFull", "LinglanNatural", "SmeltedLoongFull"]),
    ]
    prefix = sys.argv[1] if len(sys.argv) > 1 else "pre"
    for name, bands in sheets:
        make_sheet(f"{prefix}_{name}", bands, specs)
