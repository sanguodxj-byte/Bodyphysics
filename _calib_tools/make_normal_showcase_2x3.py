import os, sys, math, shutil, subprocess
import numpy as np
from PIL import Image
sys.path.insert(0, r"D:\rimmod\Bodyphysics\_calib_tools")
from calib_engine import CS_PATH, find_dir_tex, parse_specs_from_cs
from generate_gifs import AMP_SCALES
from make_aya_preview_gifs import (
    alpha_over, tint_rgba, sample_layer_static,
    sample_layer_chest_deformed, sample_layer_appendage_deformed
)

OUT_DIR = r"D:\rimmod\Bodyphysics\GIFs\Normal"
TMP_DIR = r"D:\rimmod\Bodyphysics\_calib_tools\_tmp_showcase_2x3"
BG_RGB = np.array([45, 49, 57], dtype=np.float32)

# Exact Showcase_Part1..4.gif geometry: 828x340, 2 rows x 3 cols (276x170/cell), 3 facings (South, East, North) per cell, 34 frames @ 60ms
CANVAS_W, CANVAS_H = 828, 340
CELL_W, CELL_H = 276, 170
SUB_W, SUB_H = 92, 170
N_FRAMES = 34
FPS = 1000.0 / 60.0  # 16.6667 fps (60ms per frame)
MAX_BYTES = 1900 * 1024  # Strictly < 2 MB


def load_rgba_opt(base_path, facing, tint=None):
    if not base_path:
        return None
    p = find_dir_tex(base_path, facing)
    if not p or not os.path.isfile(p):
        return None
    arr = np.array(Image.open(p).convert("RGBA"), dtype=np.float32)
    if tint is not None:
        arr = tint_rgba(arr, tint)
    return arr


def render_sub_pawn(loaded_f, cfg, spec, facing, phase, wu, wv):
    amp = AMP_SCALES.get(cfg["band"], 0.94)
    bob_v = math.sin(phase) * 0.004
    wvb = wv - bob_v

    head_off_u = cfg.get("east_head_off_u", 0.0) if facing == "east" else 0.0
    head_off_v = cfg.get("head_off_v", 0.0)
    addon_off_u = cfg.get("east_addon_off_u", 0.0) if facing == "east" else 0.0
    addon_off_v = cfg.get("addon_off_v", 0.0)

    canvas = np.zeros((SUB_H, SUB_W, 4), dtype=np.float32)

    def draw_addon(key, meta):
        arr = loaded_f.get(key)
        if arr is None or meta is None:
            return
        if meta.get("rigid"):
            lay = sample_layer_static(arr, wu, wvb, addon_off_u, addon_off_v, meta.get("scale", 1.0))
        else:
            rig = meta.get(facing)
            if rig is None:
                lay = sample_layer_static(arr, wu, wvb, addon_off_u, addon_off_v, meta.get("scale", 1.0))
            else:
                lay = sample_layer_appendage_deformed(
                    arr, wu, wvb,
                    addon_off_u + meta.get("extra_u", 0.0),
                    addon_off_v + meta.get("extra_v", 0.0),
                    meta.get("scale", 1.0),
                    rig["root"], rig["tip"], rig["deg"],
                    phase * 0.5, dual_sym=rig.get("dual", False),
                    phase_off=meta.get("phase_off", 0.4)
                )
        nonlocal canvas
        canvas = alpha_over(canvas, lay)

    # Order for South/East: back_addon -> back_addon2 -> body -> apparel -> head -> face -> hair -> front_addon
    # Order for North: body -> apparel -> head -> hair -> front_addon -> back_addon (tail/wings drawn on top of back!)
    if facing != "north":
        draw_addon("back_addon", cfg.get("back_addon"))
        draw_addon("back_addon2", cfg.get("back_addon2"))

    # Body & Apparel (chest deformed on South & East; clean static on North)
    if loaded_f.get("body") is not None:
        if facing in ("south", "east"):
            bl = sample_layer_chest_deformed(loaded_f["body"], wu, wvb, spec, facing, phase, amp)
        else:
            bl = sample_layer_static(loaded_f["body"], wu, wvb, 0.0, 0.0, 1.0)
        canvas = alpha_over(canvas, bl)

    if loaded_f.get("apparel") is not None:
        if facing in ("south", "east"):
            al = sample_layer_chest_deformed(loaded_f["apparel"], wu, wvb, spec, facing, phase, amp)
        else:
            al = sample_layer_static(loaded_f["apparel"], wu, wvb, 0.0, 0.0, 1.0)
        canvas = alpha_over(canvas, al)

    if loaded_f.get("head") is not None:
        hl = sample_layer_static(loaded_f["head"], wu, wvb, head_off_u, head_off_v, 1.0)
        canvas = alpha_over(canvas, hl)

    if loaded_f.get("face") is not None:
        fl = sample_layer_static(loaded_f["face"], wu, wvb, head_off_u, head_off_v, 1.0)
        canvas = alpha_over(canvas, fl)

    if loaded_f.get("hair") is not None:
        hrl = sample_layer_static(loaded_f["hair"], wu, wvb, head_off_u, head_off_v, 1.0)
        canvas = alpha_over(canvas, hrl)

    draw_addon("front_addon", cfg.get("front_addon"))

    if facing == "north":
        draw_addon("back_addon2", cfg.get("back_addon2"))
        draw_addon("back_addon", cfg.get("back_addon"))

    alpha = canvas[..., 3:4] / 255.0
    rgb = canvas[..., :3] * alpha + BG_RGB * (1.0 - alpha)
    return Image.fromarray(np.clip(rgb, 0, 255).astype(np.uint8), "RGB")


def encode_under_2mb(frame_dir, out_gif):
    pal = os.path.join(frame_dir, "_pal.png")
    for colors, bayer in [(256, 3), (192, 4), (160, 5), (128, 5)]:
        subprocess.run([
            "ffmpeg", "-y", "-framerate", f"{FPS:.4f}",
            "-i", os.path.join(frame_dir, "f_%03d.png"),
            "-vf", f"palettegen=max_colors={colors}:stats_mode=diff",
            pal
        ], check=True, stdout=subprocess.DEVNULL, stderr=subprocess.DEVNULL)
        subprocess.run([
            "ffmpeg", "-y", "-framerate", f"{FPS:.4f}",
            "-i", os.path.join(frame_dir, "f_%03d.png"),
            "-i", pal,
            "-lavfi", f"[0:v][1:v]paletteuse=dither=bayer:bayer_scale={bayer}:diff_mode=rectangle",
            out_gif
        ], check=True, stdout=subprocess.DEVNULL, stderr=subprocess.DEVNULL)
        sz = os.path.getsize(out_gif)
        if sz <= MAX_BYTES:
            return colors, sz
    return colors, os.path.getsize(out_gif)


def build_part(part_name, race_cfgs, specs):
    fdir = os.path.join(TMP_DIR, part_name)
    shutil.rmtree(fdir, ignore_errors=True)
    os.makedirs(fdir, exist_ok=True)

    # Preload textures and grids per race
    prepped = []
    for cfg in race_cfgs:
        u0, u1 = cfg.get("u_range", (0.04, 0.96))
        v0, v1 = cfg.get("v_range", (0.02, 1.08))
        # Preserve aspect ratio of SUB_W x SUB_H (92x170)
        u_span = u1 - u0
        v_span = v1 - v0
        target_ratio = SUB_W / SUB_H
        if (u_span / v_span) < target_ratio:
            new_u_span = v_span * target_ratio
            uc = 0.5 * (u0 + u1)
            u0, u1 = uc - 0.5 * new_u_span, uc + 0.5 * new_u_span
        else:
            new_v_span = u_span / target_ratio
            vc = 0.5 * (v0 + v1)
            v0, v1 = vc - 0.5 * new_v_span, vc + 0.5 * new_v_span

        u_lin = np.linspace(u0, u1, SUB_W, endpoint=False) + 0.5 * (u1 - u0) / SUB_W
        v_lin = np.linspace(v1, v0, SUB_H, endpoint=False) - 0.5 * (v1 - v0) / SUB_H
        wu, wv = np.meshgrid(u_lin, v_lin)

        loaded = {}
        for f in ("south", "east", "north"):
            d = {
                "body": load_rgba_opt(cfg.get("body"), f),
                "apparel": load_rgba_opt(cfg.get("apparel"), f),
                "head": load_rgba_opt(cfg.get("head"), f),
                "face": load_rgba_opt(cfg.get("face"), f),
                "hair": load_rgba_opt(cfg.get("hair"), f, tint=cfg.get("hair_tint")),
            }
            for ak in ("back_addon", "back_addon2", "front_addon"):
                am = cfg.get(ak)
                if am:
                    d[ak] = load_rgba_opt(am["path"], f, tint=am.get("tint"))
            loaded[f] = d
        prepped.append((cfg, specs[cfg["band"]], loaded, wu, wv))

    # Placement slots (6 items -> standard 2x3; 4 items -> centered 2x2 like Showcase_Part4.gif)
    n = len(prepped)
    if n == 6:
        slots = [(c * CELL_W, r * CELL_H) for r in range(2) for c in range(3)]
    elif n == 4:
        x_pad = (CANVAS_W - 2 * CELL_W) // 2
        slots = [(x_pad + c * CELL_W, r * CELL_H) for r in range(2) for c in range(2)]
    else:
        slots = [(c * CELL_W, r * CELL_H) for r in range(2) for c in range(3)][:n]

    for fi in range(N_FRAMES):
        phase = (fi / N_FRAMES) * math.pi * 4.0
        canvas = Image.new("RGB", (CANVAS_W, CANVAS_H), tuple(int(x) for x in BG_RGB))
        for idx, (cfg, spec, loaded, wu, wv) in enumerate(prepped):
            cx, cy = slots[idx]
            for s_idx, f in enumerate(("south", "east", "north")):
                sub_im = render_sub_pawn(loaded[f], cfg, spec, f, phase + idx * 0.45, wu, wv)
                canvas.paste(sub_im, (cx + s_idx * SUB_W, cy))
        canvas.save(os.path.join(fdir, f"f_{fi:03d}.png"))

    out_gif = os.path.join(OUT_DIR, f"{part_name}.gif")
    colors, sz = encode_under_2mb(fdir, out_gif)
    print(f"SAVED {out_gif}: {CANVAS_W}x{CANVAS_H} {N_FRAMES}f c={colors} {sz/1024:.1f} KB | races={[c['label'] for c in race_cfgs]}")


def main():
    os.makedirs(OUT_DIR, exist_ok=True)
    os.makedirs(TMP_DIR, exist_ok=True)
    specs = parse_specs_from_cs(CS_PATH)
    AMP_SCALES["RavenFull"] = 0.94

    # Part 5 (2x3 = 6 distinct new races, ZERO overlap with Showcase_Part1..4.gif)
    part5 = [
        {
            "label": "SnowLeopard",
            "band": "SnowLeopardFull",
            "body":    r"D:\Steam\steamapps\common\RimWorld\Mods\WhiteDoveLinQiyu\Textures\Things\Pawn\SnowLeopard\Bodies\Naked_SnowLeopard_LQY_SnowLeopard_BodyType",
            "apparel": r"D:\Steam\steamapps\common\RimWorld\Mods\WhiteDoveLinQiyu\Textures\Things\Pawn\SnowLeopard\Apparel\UNUniform\UNUniform_LQY_SnowLeopard_BodyType",
            "head":    r"D:\Steam\steamapps\common\RimWorld\Mods\WhiteDoveLinQiyu\Textures\Things\Pawn\SnowLeopard\Heads\SnowLeopard_Head",
            "hair":    r"D:\Steam\steamapps\common\RimWorld\Mods\WhiteDoveLinQiyu\Textures\Things\Pawn\SnowLeopard\Hairs\LinQiyu_Hair",
            "head_off_v": 0.0,
            "u_range": (0.14, 0.86),
            "v_range": (0.04, 0.98),
            "back_addon": {
                "path": r"D:\Steam\steamapps\common\RimWorld\Mods\WhiteDoveLinQiyu\Textures\Things\Pawn\SnowLeopard\Addons\Tail\Tail",
                "scale": 1.0,
                "south": {"root": (0.340, 0.280), "tip": (0.195, 0.495), "deg": 9.0, "dual": False},
                "east":  {"root": (0.505, 0.345), "tip": (0.185, 0.415), "deg": 9.0, "dual": False},
                "north": {"root": (0.585, 0.315), "tip": (0.805, 0.555), "deg": 9.0, "dual": False},
            },
        },
        {
            "label": "Linglan",
            "band": "LinglanNatural",
            "body":    r"D:\Steam\steamapps\common\RimWorld\Mods\Suzuran\Textures\Things\Pawn\Linglan\Bodies\Naked_Linglan_Body",
            "apparel": r"D:\Steam\steamapps\common\RimWorld\Mods\Suzuran\Textures\Things\Pawn\Linglan\Apparel\Coat\Linglan_Coat_Linglan_Body",
            "head":    r"D:\Steam\steamapps\common\RimWorld\Mods\Suzuran\Textures\Things\Pawn\Linglan\Heads\Linglan_Head",
            "hair":    r"D:\Steam\steamapps\common\RimWorld\Mods\Suzuran\Textures\Things\Pawn\Linglan\Hairs\Linglan_Hair",
            "head_off_v": 0.0,
            "u_range": (0.14, 0.86),
            "v_range": (0.00, 1.00),
            "back_addon": {
                "path": r"D:\Steam\steamapps\common\RimWorld\Mods\Suzuran\Textures\Things\Pawn\Linglan\Tails\Linglan_Tail",
                "scale": 1.0,
                "south": {"root": (0.545, 0.355), "tip": (0.285, 0.675), "deg": 9.0, "dual": False},
                "east":  {"root": (0.495, 0.405), "tip": (0.215, 0.655), "deg": 9.0, "dual": False},
                "north": {"root": (0.565, 0.305), "tip": (0.645, 0.665), "deg": 9.0, "dual": False},
            },
        },
        {
            "label": "SmeltedLoong",
            "band": "SmeltedLoongFull",
            "body":    r"D:\Steam\steamapps\workshop\content\294100\3578170180\Textures\Things\Pawn\Bodies\SmeltedLoongBodyBW",
            "apparel": r"D:\Steam\steamapps\workshop\content\294100\3578170180\Textures\Things\Apparel\NY_LoongSkirtA\NY_LoongSkirtA",
            "head":    r"D:\Steam\steamapps\workshop\content\294100\3578170180\Textures\Things\Pawn\Heads\BlueWhite\SmeltedLoongHeadBW1",
            "hair":    r"D:\Steam\steamapps\workshop\content\294100\3578170180\Textures\Things\Pawn\Hairs\NY_LoongHair01",
            "head_off_v": 0.255,
            "east_head_off_u": 0.035,
            "u_range": (0.06, 0.94),
            "v_range": (-0.04, 1.00),
            "back_addon": {
                "path": r"D:\Steam\steamapps\workshop\content\294100\3578170180\Textures\Things\Pawn\BodyAttachments\SmeltedLoongTailBW",
                "scale": 1.0,
                "south": {"root": (0.495, 0.385), "tip": (0.155, 0.445), "deg": 8.5, "dual": False},
                "east":  {"root": (0.405, 0.445), "tip": (0.095, 0.145), "deg": 8.5, "dual": False},
                "north": {"root": (0.505, 0.385), "tip": (0.845, 0.445), "deg": 8.5, "dual": False},
            },
            "back_addon2": {
                "path": r"D:\Steam\steamapps\workshop\content\294100\3578170180\Textures\Things\Pawn\BodyAttachments\NY_PeregrineWings\NY_PeregrineWings",
                "scale": 1.15,
                "south": {"root": (0.415, 0.555), "tip": (0.055, 0.595), "deg": 6.5, "dual": True},
                "east":  {"root": (0.415, 0.555), "tip": (0.115, 0.665), "deg": 6.5, "dual": False},
                "north": {"root": (0.415, 0.555), "tip": (0.055, 0.595), "deg": 6.5, "dual": True},
            },
        },
        {
            "label": "Raven",
            "band": "RavenFull",
            "body":    r"D:\Steam\steamapps\workshop\content\294100\3781005562\1.6\1.1.1\Shared\Textures\Races\Raven\Body\RavenBody_Female",
            "apparel": r"D:\Steam\steamapps\workshop\content\294100\3781005562\1.6\1.1.1\Shared\Textures\Items\Apparel\Raven\Daily\Clothing\Casual\RavenCasualA",
            "head":    r"D:\Steam\steamapps\workshop\content\294100\3781005562\1.6\1.1.1\Textures\Races\Raven\Head\Blank\RavenHead_Blank",
            "face":    r"D:\Steam\steamapps\workshop\content\294100\3781005562\1.6\1.1.1\Textures\Races\Raven\Head\Face\RavenFace",
            "hair":    r"D:\Steam\steamapps\workshop\content\294100\3781005562\1.6\1.1.1\Shared\Textures\Races\Raven\Hair\Standard\RavenHair_Standard1",
            "hair_tint": (0.28, 0.29, 0.34),
            "head_off_v": 0.240,
            "east_head_off_u": 0.030,
            "u_range": (0.08, 0.92),
            "v_range": (0.02, 1.02),
            "back_addon": {
                "path": r"D:\Steam\steamapps\workshop\content\294100\3781005562\1.6\1.1.1\Shared\Textures\Races\Raven\Wing\RavenWing_LayerA",
                "scale": 1.10,
                "south": {"root": (0.395, 0.505), "tip": (0.165, 0.165), "deg": 6.5, "dual": True},
                "east":  {"root": (0.440, 0.485), "tip": (0.195, 0.205), "deg": 6.5, "dual": False},
                "north": {"root": (0.395, 0.505), "tip": (0.165, 0.165), "deg": 6.5, "dual": True},
            },
            "front_addon": {
                "path": r"D:\Steam\steamapps\workshop\content\294100\3781005562\1.6\1.1.1\Shared\Textures\Races\Raven\Ear\RavenEar_Base",
                "scale": 1.0,
                "extra_v": 0.240,
                "south": {"root": (0.372, 0.485), "tip": (0.205, 0.355), "deg": 8.0, "dual": True},
                "east":  {"root": (0.480, 0.500), "tip": (0.402, 0.315), "deg": 8.0, "dual": False},
                "north": {"root": (0.372, 0.485), "tip": (0.205, 0.355), "deg": 8.0, "dual": True},
            },
        },
        {
            "label": "AyaSilkiera",
            "band": "AyaFull",
            "body":    r"D:\Steam\steamapps\workshop\content\294100\2233666290\Textures\HAR_SK\Bodies\Naked_Female",
            "apparel": r"D:\Steam\steamapps\workshop\content\294100\2233666290\Textures\HAR_SK\Apparels\tops\SK_AT_a_Female",
            "head":    r"D:\Steam\steamapps\workshop\content\294100\2233666290\Textures\HAR_SK\Heads\A\SK_H_a",
            "hair":    r"D:\Steam\steamapps\workshop\content\294100\2233666290\Textures\HAR_SK\Hairs\HAR_SK_Hair_1",
            "hair_tint": (0.96, 0.86, 0.90),
            "head_off_v": 0.227,
            "east_head_off_u": 0.055,
            "addon_off_v": 0.007,
            "east_addon_off_u": 0.020,
            "u_range": (0.04, 0.96),
            "v_range": (0.06, 1.08),
            "back_addon": {
                "path": r"D:\Steam\steamapps\workshop\content\294100\2233666290\Textures\HAR_SK\body_P\Tail\SKTail2",
                "tint": (0.96, 0.86, 0.90),
                "scale": 1.0,
                "south": {"root": (0.495, 0.420), "tip": (0.240, 0.300), "deg": 9.5, "dual": False},
                "east":  {"root": (0.435, 0.440), "tip": (0.115, 0.675), "deg": 9.5, "dual": False},
                "north": {"root": (0.505, 0.420), "tip": (0.760, 0.300), "deg": 9.5, "dual": False},
            },
            "front_addon": {
                "path": r"D:\Steam\steamapps\workshop\content\294100\2233666290\Textures\HAR_SK\body_P\Ear\SKEar1",
                "tint": (0.96, 0.86, 0.90),
                "scale": 1.0,
                "south": {"root": (0.445, 0.850), "tip": (0.345, 0.965), "deg": 8.5, "dual": True},
                "east":  {"root": (0.520, 0.835), "tip": (0.435, 0.960), "deg": 8.5, "dual": False},
                "north": {"root": (0.445, 0.850), "tip": (0.345, 0.965), "deg": 8.5, "dual": True},
            },
        },
        {
            "label": "AyaZoichor",
            "band": "AyaFull",
            "body":    r"D:\Steam\steamapps\workshop\content\294100\3477749439\Textures\HAR_ZC\Bodies\Naked_Female",
            "apparel": r"D:\Steam\steamapps\workshop\content\294100\3477749439\Textures\HAR_ZC\Apparels\tops\Tops_a_Female",
            "head":    r"D:\Steam\steamapps\workshop\content\294100\3477749439\Textures\HAR_ZC\Heads\A\ZC_H_a",
            "hair":    r"D:\Steam\steamapps\workshop\content\294100\3477749439\Textures\HAR_ZC\Hairs\HAR_ZC_Hair_1",
            "hair_tint": (0.88, 0.90, 0.96),
            "head_off_v": 0.227,
            "east_head_off_u": 0.055,
            "addon_off_v": 0.007,
            "east_addon_off_u": 0.015,
            "u_range": (-0.28, 1.28),
            "v_range": (-0.02, 1.24),
            "back_addon": {
                "path": r"D:\Steam\steamapps\workshop\content\294100\3477749439\Textures\HAR_ZC\body_P\Wing\Wing",
                "scale": 2.0,
                "south": {"root": (0.445, 0.640), "tip": (0.070, 0.450), "deg": 6.5, "dual": True},
                "east":  {"root": (0.465, 0.620), "tip": (0.065, 0.460), "deg": 6.5, "dual": False},
                "north": {"root": (0.445, 0.640), "tip": (0.070, 0.450), "deg": 6.5, "dual": True},
            },
            "front_addon": {
                "path": r"D:\Steam\steamapps\workshop\content\294100\3477749439\Textures\HAR_ZC\body_P\Horn\Horn",
                "scale": 2.0,
                "rigid": True,
            },
        },
    ]

    # Part 6 (centered 2x2 like Showcase_Part4.gif: remaining Aya Outerm + Silkiera Quality/Vixenmalice + Outerm Lv9 Evolved)
    part6 = [
        {
            "label": "AyaOuterm",
            "band": "AyaOutermFull",
            "body":    r"D:\Steam\steamapps\workshop\content\294100\3675887482\Textures\HAR_OT\Bodies\Naked_Female",
            "apparel": r"D:\Steam\steamapps\workshop\content\294100\3675887482\Textures\HAR_OT\Apparels\tops\A_T_a_Female",
            "head":    r"D:\Steam\steamapps\workshop\content\294100\3675887482\Textures\HAR_OT\Heads\A\Head_a",
            "hair":    r"D:\Steam\steamapps\workshop\content\294100\3675887482\Textures\HAR_OT\Hairs\HAR_OT_Hair_1",
            "hair_tint": (0.92, 0.94, 0.98),
            "head_off_v": 0.227,
            "east_head_off_u": 0.065,
            "addon_off_v": 0.007,
            "east_addon_off_u": 0.025,
            "u_range": (-0.06, 1.06),
            "v_range": (0.04, 1.12),
            "back_addon": {
                "path": r"D:\Steam\steamapps\workshop\content\294100\3675887482\Textures\HAR_OT\body_P\Wing\OTWing",
                "scale": 2.0,
                "south": {"root": (0.455, 0.505), "tip": (0.265, 0.395), "deg": 7.0, "dual": True},
                "east":  {"root": (0.485, 0.500), "tip": (0.300, 0.400), "deg": 7.0, "dual": False},
                "north": {"root": (0.455, 0.505), "tip": (0.265, 0.395), "deg": 7.0, "dual": True},
            },
            "front_addon": {
                "path": r"D:\Steam\steamapps\workshop\content\294100\3675887482\Textures\HAR_OT\body_P\Horn\OTHorn",
                "scale": 2.0,
                "rigid": True,
            },
        },
        {
            "label": "AyaOuterm_Lv9",
            "band": "AyaOutermFull",
            "body":    r"D:\Steam\steamapps\workshop\content\294100\3675887482\Textures\HAR_OT\Bodies\Naked_Female",
            "apparel": r"D:\Steam\steamapps\workshop\content\294100\3675887482\Textures\HAR_OT\Apparels\tops\A_T_b_Female",
            "head":    r"D:\Steam\steamapps\workshop\content\294100\3675887482\Textures\HAR_OT\Heads\A\Head_b",
            "hair":    r"D:\Steam\steamapps\workshop\content\294100\3675887482\Textures\HAR_OT\Hairs\HAR_OT_Hair_2",
            "hair_tint": (0.86, 0.88, 0.96),
            "head_off_v": 0.227,
            "east_head_off_u": 0.065,
            "addon_off_v": 0.007,
            "east_addon_off_u": 0.025,
            "u_range": (-0.22, 1.22),
            "v_range": (0.00, 1.24),
            "back_addon": {
                "path": r"D:\Steam\steamapps\workshop\content\294100\3675887482\Textures\HAR_OT\body_P\Wing\OTWing_z",
                "scale": 2.0,
                "south": {"root": (0.450, 0.580), "tip": (0.150, 0.380), "deg": 6.5, "dual": True},
                "east":  {"root": (0.485, 0.580), "tip": (0.180, 0.420), "deg": 6.5, "dual": False},
                "north": {"root": (0.450, 0.580), "tip": (0.150, 0.380), "deg": 6.5, "dual": True},
            },
            "front_addon": {
                "path": r"D:\Steam\steamapps\workshop\content\294100\3675887482\Textures\HAR_OT\body_P\Horn\OTHorn_z",
                "scale": 2.0,
                "rigid": True,
            },
        },
        {
            "label": "AyaSilkiera_Quality",
            "band": "AyaFull",
            "body":    r"D:\Steam\steamapps\workshop\content\294100\2233666290\Textures\HAR_SK\Bodies\Naked_Female",
            "apparel": r"D:\Steam\steamapps\workshop\content\294100\2233666290\Textures\HAR_SK\Apparels\tops\SK_AT_b_Female",
            "head":    r"D:\Steam\steamapps\workshop\content\294100\2233666290\Textures\HAR_SK\Heads\A\SK_H_b",
            "hair":    r"D:\Steam\steamapps\workshop\content\294100\2233666290\Textures\HAR_SK\Hairs\HAR_SK_Hair_2",
            "hair_tint": (0.98, 0.90, 0.80),
            "head_off_v": 0.227,
            "east_head_off_u": 0.055,
            "addon_off_v": 0.007,
            "east_addon_off_u": 0.020,
            "u_range": (0.00, 1.00),
            "v_range": (0.04, 1.08),
            "back_addon": {
                "path": r"D:\Steam\steamapps\workshop\content\294100\2233666290\Textures\HAR_SK\body_P\Tail_b\SKTail",
                "tint": (0.98, 0.90, 0.80),
                "scale": 1.0,
                "south": {"root": (0.495, 0.415), "tip": (0.845, 0.910), "deg": 9.0, "dual": False},
                "east":  {"root": (0.455, 0.465), "tip": (0.065, 0.915), "deg": 9.0, "dual": False},
                "north": {"root": (0.495, 0.430), "tip": (0.155, 0.910), "deg": 9.0, "dual": False},
            },
            "front_addon": {
                "path": r"D:\Steam\steamapps\workshop\content\294100\2233666290\Textures\HAR_SK\body_P\Ear\SKEar2",
                "tint": (0.98, 0.90, 0.80),
                "scale": 1.0,
                "south": {"root": (0.445, 0.850), "tip": (0.345, 0.965), "deg": 8.5, "dual": True},
                "east":  {"root": (0.520, 0.835), "tip": (0.435, 0.960), "deg": 8.5, "dual": False},
                "north": {"root": (0.445, 0.850), "tip": (0.345, 0.965), "deg": 8.5, "dual": True},
            },
        },
        {
            "label": "AyaSilkiera_Vixenmalice",
            "band": "AyaFull",
            "body":    r"D:\Steam\steamapps\workshop\content\294100\2233666290\Textures\HAR_SK\Bodies\Naked_Female",
            "apparel": r"D:\Steam\steamapps\workshop\content\294100\2233666290\Textures\HAR_SK\Apparels\tops\SK_AT_c_Female",
            "head":    r"D:\Steam\steamapps\workshop\content\294100\2233666290\Textures\HAR_SK\Heads\A\SK_H_c",
            "hair":    r"D:\Steam\steamapps\workshop\content\294100\2233666290\Textures\HAR_SK\Hairs\HAR_SK_Hair_3",
            "hair_tint": (0.94, 0.84, 0.96),
            "head_off_v": 0.227,
            "east_head_off_u": 0.055,
            "addon_off_v": 0.007,
            "east_addon_off_u": 0.020,
            "u_range": (0.00, 1.00),
            "v_range": (0.04, 1.08),
            "back_addon": {
                "path": r"D:\Steam\steamapps\workshop\content\294100\2233666290\Textures\HAR_SK\body_P\Tail_c\SKTail",
                "tint": (0.94, 0.84, 0.96),
                "scale": 1.0,
                "south": {"root": (0.500, 0.340), "tip": (0.500, 0.910), "deg": 8.0, "dual": False},
                "east":  {"root": (0.470, 0.430), "tip": (0.060, 0.780), "deg": 8.0, "dual": False},
                "north": {"root": (0.500, 0.310), "tip": (0.500, 0.880), "deg": 8.0, "dual": False},
            },
            "front_addon": {
                "path": r"D:\Steam\steamapps\workshop\content\294100\2233666290\Textures\HAR_SK\body_P\Ear_c\SKEar",
                "tint": (0.94, 0.84, 0.96),
                "scale": 1.0,
                "south": {"root": (0.445, 0.850), "tip": (0.345, 0.965), "deg": 8.5, "dual": True},
                "east":  {"root": (0.520, 0.835), "tip": (0.435, 0.960), "deg": 8.5, "dual": False},
                "north": {"root": (0.445, 0.850), "tip": (0.345, 0.965), "deg": 8.5, "dual": True},
            },
        },
    ]

    build_part("Showcase_Part5", part5, specs)
    build_part("Showcase_Part6", part6, specs)
    shutil.rmtree(TMP_DIR, ignore_errors=True)
    print("ALL_2X3_SHOWCASE_DONE")


if __name__ == "__main__":
    main()
