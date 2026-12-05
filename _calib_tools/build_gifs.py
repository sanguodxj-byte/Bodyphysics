"""Unified GIF builder for Body Soft Physics (Normal 2x3 & SA0 2x3).

Single source of truth for all showcase GIF generation. Standalone ad-hoc GIF scripts
are prohibited; add new Steam Workshop races to NORMAL_SHOWCASE_PARTS or SA0_PANEL_SPECS
and run:
    python _calib_tools/build_gifs.py normal
    python _calib_tools/build_gifs.py sa0
    python _calib_tools/build_gifs.py all
"""
import argparse
import math
import os
import re
import shutil
import subprocess
import sys
import xml.etree.ElementTree as ET

import numpy as np
from PIL import Image, ImageDraw, ImageFont

sys.path.insert(0, r"D:\rimmod\Bodyphysics\_calib_tools")
from calib_engine import (
    CS_PATH,
    RACES,
    eval_side_profile,
    eval_south_half,
    find_dir_tex,
    parse_specs_from_cs,
    smootherstep,
)

ROOT = r"D:\rimmod\Bodyphysics"
WORKSHOP_PREFIX = r"D:\Steam\steamapps\workshop\content\294100"
NORMAL_OUT_DIR = os.path.join(ROOT, "GIFs", "Normal")
SA0_OUT_DIR = os.path.join(ROOT, "GIFs", "SA0")
SA0_MODS_ROOT = os.path.join(ROOT, "_sa0_mods")
TMP_DIR = os.path.join(ROOT, "_calib_tools", "_tmp_build_gifs")

FONT_HDR = r"C:\Windows\Fonts\seguibl.ttf"
FONT_LBL = r"C:\Windows\Fonts\segoeuib.ttf"

# Pure slate background matching Showcase_Part1..4.gif
BG_RGB = np.array([45, 49, 57], dtype=np.float32)

# Exact Showcase_Part1..4.gif canvas, timing & 2x3 ratio (828x340, 34f @ 60ms = 16.6667fps, 4 smooth bounce cycles, <= 1980 KB)
CANVAS_W, CANVAS_H = 828, 340
CELL_W, CELL_H = 276, 170
SUB_W, SUB_H = 92, 170
# ONE uniform world-unit camera window for EVERY race (matches RimWorld camera & Showcase_Part1..4 pawn height!)
UNIFORM_V_MIN, UNIFORM_V_MAX = -0.16, 1.32
N_FRAMES = 34
FPS = 1000.0 / 60.0  # Exact 60ms/frame matching Showcase_Part1..4.gif
MAX_BYTES = 1980 * 1024  # Strictly < 2 MB

# Races already covered in Showcase_Part1..4.gif (deduplication guard)
EXISTING_PART1_TO_4_RACES = {
    "Ratkin", "Milira", "Miho", "Axolotl", "MoeLotl", "Kiiro", "Yuran", "Rabbie",
    "Dragonian", "Moyo", "Wolfein", "Maru", "Mincho", "Cinder", "Epona", "Mugirl",
    "Vigil", "Korossa", "Tailin", "Koelime", "Nivarian", "Monolyn", "Kurin", "Moosesian",
}

AMP_SCALES = {
    "TailinFull": 1.06,
    "KorossaCompact": 0.84,
    "DragonianLow": 1.02,
    "CinderFull": 1.04,
    "KiiroPetite": 0.48,
    "MihoBalanced": 0.92,
    "MiliraNatural": 0.75,
    "NivarianHigh": 0.92,
    "MaruPetite": 0.52,
    "MoyoBalanced": 0.72,
    "WolfeinPetite": 0.56,
    "EponaNatural": 0.84,
    "KurinBalanced": 0.88,
    "YuranCompact": 0.96,
    "VigilFull": 0.86,
    "MinchoMedium": 0.55,
    "MinchoLarge": 0.96,
    "SmeltedLoongFull": 0.96,
    "RavenFull": 0.94,
    "AyaFull": 0.98,
    "AyaOutermFull": 1.04,
}


# ---------------------------------------------------------------------------
# Shared image & deformation primitives
# ---------------------------------------------------------------------------
def bilinear_sample(img_arr, x, y):
    H, W, _ = img_arr.shape
    x0 = np.floor(x).astype(np.int32)
    y0 = np.floor(y).astype(np.int32)
    x1 = x0 + 1
    y1 = y0 + 1
    wx = (x - x0)[..., None]
    wy = (y - y0)[..., None]
    v00 = (x0 >= 0) & (x0 < W) & (y0 >= 0) & (y0 < H)
    v10 = (x1 >= 0) & (x1 < W) & (y0 >= 0) & (y0 < H)
    v01 = (x0 >= 0) & (x0 < W) & (y1 >= 0) & (y1 < H)
    v11 = (x1 >= 0) & (x1 < W) & (y1 >= 0) & (y1 < H)
    x0c = np.clip(x0, 0, W - 1)
    x1c = np.clip(x1, 0, W - 1)
    y0c = np.clip(y0, 0, H - 1)
    y1c = np.clip(y1, 0, H - 1)
    out = (
        img_arr[y0c, x0c] * v00[..., None] * (1 - wx) * (1 - wy)
        + img_arr[y0c, x1c] * v10[..., None] * wx * (1 - wy)
        + img_arr[y1c, x0c] * v01[..., None] * (1 - wx) * wy
        + img_arr[y1c, x1c] * v11[..., None] * wx * wy
    )
    return np.clip(out, 0, 255).astype(np.uint8)


def alpha_over(dst, src):
    sa = src[..., 3:4] / 255.0
    da = dst[..., 3:4] / 255.0
    out_a = sa + da * (1.0 - sa)
    safe_a = np.maximum(out_a, 1e-6)
    out_rgb = (src[..., :3] * sa + dst[..., :3] * da * (1.0 - sa)) / safe_a
    return np.clip(np.concatenate([out_rgb, out_a * 255.0], axis=-1), 0.0, 255.0)


def tint_rgba(arr, rgb_mult):
    out = arr.copy()
    out[..., 0] *= rgb_mult[0]
    out[..., 1] *= rgb_mult[1]
    out[..., 2] *= rgb_mult[2]
    return np.clip(out, 0.0, 255.0)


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


def sample_layer_static(arr, world_u, world_v, off_u=0.0, off_v=0.0, scale=1.0):
    H, W, _ = arr.shape
    tu = 0.5 + (world_u - (0.5 + off_u)) / scale
    tv = 0.5 + (world_v - (0.5 + off_v)) / scale
    return bilinear_sample(arr, tu * W - 0.5, (1.0 - tv) * H - 0.5).astype(np.float32)


def sample_layer_chest_deformed(arr, world_u, world_v, spec, facing, phase, amp_scale):
    H, W, _ = arr.shape
    uu, vv = world_u, world_v
    if facing == "south":
        wRR, wRT = eval_south_half(spec, uu, vv)
        wLR, wLT = eval_south_half(spec, 1.0 - uu, vv)
        cleav = 0.38 + 0.62 * smootherstep(0.002, 0.024, np.abs(uu - 0.5))
        pivR = (spec["pivotSouthU"], spec["pivotSouthV"])
        pivL = (1.0 - spec["pivotSouthU"], spec["pivotSouthV"])
    else:
        sR, sT = eval_side_profile(spec, uu, vv)
        wRR, wRT = sR * 0.82, sT * 0.82
        wLR, wLT = sR * 0.18, sT * 0.18
        cleav = np.ones_like(uu)
        pivR = (spec["pivotSideU"], spec["pivotSideV"])
        pivL = pivR

    tot = wLR + wLT + wRR + wRT
    sc = np.where(tot > 1.0, 1.0 / np.maximum(tot, 1e-6), 1.0)
    wLR, wLT, wRR, wRT = wLR * sc, wLT * sc, wRR * sc, wRT * sc

    a = max(0.55, amp_scale) * 0.0115 * 1.15
    ly_r = math.sin(phase) * a * 0.65
    ly_t = math.sin(phase - 0.55) * a * 1.05
    lx_r = math.cos(phase * 0.5) * a * 0.28
    lx_t = math.cos(phase * 0.5 - 0.45) * a * 0.45

    ry_r = math.sin(phase + 0.22) * a * 0.65
    ry_t = math.sin(phase + 0.22 - 0.55) * a * 1.05
    rx_r = math.cos(phase * 0.5 + 0.20) * a * 0.28
    rx_t = math.cos(phase * 0.5 + 0.20 - 0.45) * a * 0.45

    wL = wLR + wLT
    wR = wRR + wRT
    du = (wLR * lx_r + wLT * lx_t + wRR * rx_r + wRT * rx_t) * cleav
    dv = wLR * ly_r + wLT * ly_t + wRR * ry_r + wRT * ry_t

    if facing == "south":
        sqL = ly_t * 6.5
        sqR = ry_t * 6.5
        du = du + ((uu - pivL[0]) * (sqL * 0.14 * wL) + (uu - pivR[0]) * (sqR * 0.14 * wR)) * cleav

    return bilinear_sample(arr, (uu - du) * W - 0.5, (1.0 - (vv - dv)) * H - 0.5).astype(np.float32)


def sample_layer_appendage_deformed(
    arr, world_u, world_v, off_u, off_v, scale, root_uv, tip_uv, max_deg, phase, dual_sym=False, phase_off=0.0
):
    H, W, _ = arr.shape
    tu = 0.5 + (world_u - (0.5 + off_u)) / scale
    tv = 0.5 + (world_v - (0.5 + off_v)) / scale
    rx, ry = root_uv
    tx, ty = tip_uv
    dx_axis = tx - rx
    dy_axis = ty - ry
    axis_len = max(1e-4, math.hypot(dx_axis, dy_axis))
    ang_base = math.sin(phase + phase_off) * math.radians(max_deg)

    if dual_sym:
        is_right = tu > 0.5
        tL = np.clip(((tu - rx) * dx_axis + (tv - ry) * dy_axis) / (axis_len * axis_len), 0.0, 1.35)
        wL = np.power(np.clip(tL, 0.0, 1.0), 1.35)
        rxR, txR = 1.0 - rx, 1.0 - tx
        dxR = txR - rxR
        tR = np.clip(((tu - rxR) * dxR + (tv - ry) * dy_axis) / (axis_len * axis_len), 0.0, 1.35)
        wR = np.power(np.clip(tR, 0.0, 1.0), 1.35)

        aL = -ang_base * wL
        aR = +ang_base * wR
        cL, sL = np.cos(-aL), np.sin(-aL)
        uL = rx + cL * (tu - rx) - sL * (tv - ry)
        vL = ry + sL * (tu - rx) + cL * (tv - ry)
        cR, sR = np.cos(-aR), np.sin(-aR)
        uR = rxR + cR * (tu - rxR) - sR * (tv - ry)
        vR = ry + sR * (tu - rxR) + cR * (tv - ry)
        src_u = np.where(is_right, uR, uL)
        src_v = np.where(is_right, vR, vL)
    else:
        t = np.clip(((tu - rx) * dx_axis + (tv - ry) * dy_axis) / (axis_len * axis_len), 0.0, 1.35)
        w = np.power(np.clip(t, 0.0, 1.0), 1.35)
        ang = ang_base * w
        c, s = np.cos(-ang), np.sin(-ang)
        src_u = rx + c * (tu - rx) - s * (tv - ry)
        src_v = ry + s * (tu - rx) + c * (tv - ry)

    return bilinear_sample(arr, src_u * W - 0.5, (1.0 - src_v) * H - 0.5).astype(np.float32)


def encode_gif_under_limit(frame_dir, out_gif, fps=FPS, max_bytes=MAX_BYTES, target_width=None):
    pal = os.path.join(frame_dir, "_pal.png")
    if target_width is not None:
        candidates = [
            (target_width, 192, "bayer:bayer_scale=3"),
            (target_width, 160, "bayer:bayer_scale=2"),
            (target_width, 160, "none"),
            (target_width, 128, "none"),
            (target_width, 112, "none"),
            (target_width, 96,  "none"),
            (target_width, 80,  "none"),
            (target_width, 64,  "none"),
        ]
    else:
        # Try highest resolution + richest palette first, stepping down cleanly until strictly <= max_bytes (< 2 MB)
        candidates = [
            (1242, 160, "bayer:bayer_scale=4"),
            (1242, 128, "bayer:bayer_scale=5"),
            (1152, 160, "bayer:bayer_scale=4"),
            (1152, 128, "bayer:bayer_scale=5"),
            (1080, 160, "bayer:bayer_scale=4"),
            (1080, 128, "bayer:bayer_scale=5"),
            (996,  160, "bayer:bayer_scale=4"),
            (996,  128, "bayer:bayer_scale=5"),
            (912,  160, "bayer:bayer_scale=4"),
            (828,  192, "bayer:bayer_scale=4"),
            (828,  144, "none"),
            (828,  112, "none"),
        ]
    last_w, last_colors = target_width or 1242, 160
    for w_t, colors, dither in candidates:
        last_w, last_colors = w_t, colors
        vf_scale = f"scale={w_t}:-2:flags=lanczos"
        subprocess.run(
            [
                "ffmpeg", "-y", "-framerate", f"{fps:.4f}",
                "-i", os.path.join(frame_dir, "f_%03d.png"),
                "-vf", f"{vf_scale},palettegen=max_colors={colors}:stats_mode=diff",
                pal,
            ],
            check=True, stdout=subprocess.DEVNULL, stderr=subprocess.DEVNULL,
        )
        subprocess.run(
            [
                "ffmpeg", "-y", "-framerate", f"{fps:.4f}",
                "-i", os.path.join(frame_dir, "f_%03d.png"),
                "-i", pal,
                "-lavfi", f"{vf_scale}[x];[x][1:v]paletteuse=dither={dither}:diff_mode=rectangle",
                out_gif,
            ],
            check=True, stdout=subprocess.DEVNULL, stderr=subprocess.DEVNULL,
        )
        sz = os.path.getsize(out_gif)
        if sz <= max_bytes:
            return w_t, colors, sz
    return last_w, last_colors, os.path.getsize(out_gif)


# ---------------------------------------------------------------------------
# Guardrails: Deduplication
# ---------------------------------------------------------------------------
def assert_no_duplicate_races(parts_dict):
    seen = set(EXISTING_PART1_TO_4_RACES)
    for part_name, cfgs in parts_dict.items():
        for c in cfgs:
            lbl = c["label"]
            if lbl in seen:
                raise ValueError(f"[POLICY] Duplicate race '{lbl}' in {part_name} (already exists in another showcase part!)")
            seen.add(lbl)


# ---------------------------------------------------------------------------
# Normal 2x3 Full-Clothed Showcase Registry (100% XML Def-Verified Offsets & Scales)
# Vanilla Female headOffset = (0.10, 0.34) -> Body UV (+0.0667, +0.2267) on East, (0, +0.2267) on South/North.
# NY_SmeltedLoongBodyBase headOffset = (0.07, 0.42) -> Body UV (+0.0467, +0.2800) on East, (0, +0.2800) on South/North.
# Aya bodyAddons: alignWithHead=true, offset=(0,-0.33) -> (+0.0667, +0.0067) on East, (0, +0.0067) on South/North.
# ---------------------------------------------------------------------------
NORMAL_SHOWCASE_PARTS = {
    "Showcase_Part5": [
        {
            "label": "SmeltedLoong",
            "band": "SmeltedLoongFull",
            "body":    r"D:\Steam\steamapps\workshop\content\294100\3578170180\Textures\Things\Pawn\Bodies\SmeltedLoongBodyBW",
            "apparel": r"D:\Steam\steamapps\workshop\content\294100\3578170180\Textures\Things\Apparel\NY_LoongSkirtA\NY_LoongSkirtA",
            "head":    r"D:\Steam\steamapps\workshop\content\294100\3578170180\Textures\Things\Pawn\Heads\BlueWhite\SmeltedLoongHeadBW1",
            "hair":    r"D:\Steam\steamapps\workshop\content\294100\3578170180\Textures\Things\Pawn\Hairs\NY_LoongHair01",
            "head_off_v": 0.42 / 1.5,
            "east_head_off_u": 0.07 / 1.5,
            "back_addon": {
                "path": r"D:\Steam\steamapps\workshop\content\294100\3578170180\Textures\Things\Pawn\BodyAttachments\SmeltedLoongTailBW",
                "scale": 1.0,
                "align_head": False,
                "south": {"root": (0.495, 0.385), "tip": (0.155, 0.445), "deg": 8.5, "dual": False},
                "east":  {"root": (0.405, 0.445), "tip": (0.095, 0.145), "deg": 8.5, "dual": False},
                "north": {"root": (0.505, 0.385), "tip": (0.845, 0.445), "deg": 8.5, "dual": False},
            },
            "back_addon2": {
                "path": r"D:\Steam\steamapps\workshop\content\294100\3578170180\Textures\Things\Pawn\BodyAttachments\NY_PeregrineWings\NY_PeregrineWings",
                "scale": 2.0 / 1.5,  # XML <drawSize>2</drawSize> relative to 1.5 body mesh
                "align_head": False,
                "south": {"root": (0.415, 0.555), "tip": (0.055, 0.595), "deg": 6.5, "dual": True},
                "east":  {"root": (0.415, 0.555), "tip": (0.115, 0.665), "deg": 6.5, "dual": False},
                "north": {"root": (0.415, 0.555), "tip": (0.055, 0.595), "deg": 6.5, "dual": True},
            },
        },
        {
            "label": "Raven",
            "band": "RavenFull",
            "body":      r"D:\Steam\steamapps\workshop\content\294100\3781005562\1.6\1.1.1\Shared\Textures\Races\Raven\Body\RavenBody_Female",
            "apparel":   r"D:\Steam\steamapps\workshop\content\294100\3781005562\1.6\1.1.1\Shared\Textures\Items\Apparel\Raven\Daily\Clothing\Casual\RavenCasualA",
            "head":      r"D:\Steam\steamapps\workshop\content\294100\3781005562\1.6\1.1.1\Textures\Races\Raven\Head\Blank\RavenHead_Blank",
            "face":      r"D:\Steam\steamapps\workshop\content\294100\3781005562\1.6\1.1.1\Textures\Races\Raven\Head\Face\RavenFace",
            "hair":      r"D:\Steam\steamapps\workshop\content\294100\3781005562\1.6\1.1.1\Shared\Textures\Races\Raven\Hair\Standard\RavenHair_Standard1",
            "hair_back": r"D:\Steam\steamapps\workshop\content\294100\3781005562\1.6\1.1.1\Shared\Textures\Races\Raven\Hair\Standard\RavenHair_Standard_Back1",
            "hair_scale": 2.0,
            "hair_tint": (0.28, 0.29, 0.34),
            "head_off_v": 0.34 / 1.5,
            "east_head_off_u": 0.10 / 1.5,
            "back_addon": {
                "path": r"D:\Steam\steamapps\workshop\content\294100\3781005562\1.6\1.1.1\Shared\Textures\Races\Raven\Wing\RavenWing_LayerA",
                "scale": 1.0,  # XML <drawSize>1.0</drawSize>, alignWithHead=false
                "align_head": False,
                "south": {"root": (0.395, 0.505), "tip": (0.165, 0.165), "deg": 6.5, "dual": True},
                "east":  {"root": (0.440, 0.485), "tip": (0.195, 0.205), "deg": 6.5, "dual": False},
                "north": {"root": (0.395, 0.505), "tip": (0.165, 0.165), "deg": 6.5, "dual": True},
            },
            "front_addon": {
                "path": r"D:\Steam\steamapps\workshop\content\294100\3781005562\1.6\1.1.1\Shared\Textures\Races\Raven\Ear\RavenEar_Base",
                "scale": 1.0,  # XML <drawSize>1.0</drawSize>, alignWithHead=true, offset=(0,0)
                "align_head": True,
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
            "head_off_v": 0.34 / 1.5,
            "east_head_off_u": 0.10 / 1.5,
            "back_addon": {
                "path": r"D:\Steam\steamapps\workshop\content\294100\2233666290\Textures\HAR_SK\body_P\Tail\SKTail2",
                "tint": (0.96, 0.86, 0.90),
                "scale": 1.0,
                "align_head": True,
                "extra_v": -0.33 / 1.5,
                "south": {"root": (0.495, 0.420), "tip": (0.240, 0.300), "deg": 9.5, "dual": False},
                "east":  {"root": (0.435, 0.440), "tip": (0.115, 0.675), "deg": 9.5, "dual": False},
                "north": {"root": (0.505, 0.420), "tip": (0.760, 0.300), "deg": 9.5, "dual": False},
            },
            "front_addon": {
                "path": r"D:\Steam\steamapps\workshop\content\294100\2233666290\Textures\HAR_SK\body_P\Ear\SKEar1",
                "tint": (0.96, 0.86, 0.90),
                "scale": 1.0,
                "align_head": True,
                "extra_v": -0.33 / 1.5,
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
            "head_off_v": 0.34 / 1.5,
            "east_head_off_u": 0.10 / 1.5,
            "back_addon": {
                "path": r"D:\Steam\steamapps\workshop\content\294100\2233666290\Textures\HAR_SK\body_P\Tail_c\SKTail",
                "tint": (0.94, 0.84, 0.96),
                "scale": 1.0,
                "align_head": True,
                "extra_v": -0.33 / 1.5,
                "south": {"root": (0.500, 0.340), "tip": (0.500, 0.910), "deg": 8.0, "dual": False},
                "east":  {"root": (0.470, 0.430), "tip": (0.060, 0.780), "deg": 8.0, "dual": False},
                "north": {"root": (0.500, 0.310), "tip": (0.500, 0.880), "deg": 8.0, "dual": False},
            },
            "front_addon": {
                "path": r"D:\Steam\steamapps\workshop\content\294100\2233666290\Textures\HAR_SK\body_P\Ear_c\SKEar",
                "tint": (0.94, 0.84, 0.96),
                "scale": 1.0,
                "align_head": True,
                "extra_v": -0.33 / 1.5,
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
            "head_off_v": 0.34 / 1.5,
            "east_head_off_u": 0.10 / 1.5,
            "back_addon": {
                "path": r"D:\Steam\steamapps\workshop\content\294100\3477749439\Textures\HAR_ZC\body_P\Wing\Wing",
                "scale": 2.0,
                "align_head": True,
                "extra_v": -0.33 / 1.5,
                "south": {"root": (0.445, 0.640), "tip": (0.070, 0.450), "deg": 6.5, "dual": True},
                "east":  {"root": (0.465, 0.620), "tip": (0.065, 0.460), "deg": 6.5, "dual": False},
                "north": {"root": (0.445, 0.640), "tip": (0.070, 0.450), "deg": 6.5, "dual": True},
            },
            "front_addon": {
                "path": r"D:\Steam\steamapps\workshop\content\294100\3477749439\Textures\HAR_ZC\body_P\Horn\Horn",
                "scale": 2.0,
                "align_head": True,
                "extra_v": -0.33 / 1.5,
                "rigid": True,
            },
        },
        {
            "label": "AyaOuterm",
            "band": "AyaOutermFull",
            "body":    r"D:\Steam\steamapps\workshop\content\294100\3675887482\Textures\HAR_OT\Bodies\Naked_Female",
            "apparel": r"D:\Steam\steamapps\workshop\content\294100\3675887482\Textures\HAR_OT\Apparels\tops\A_T_a_Female",
            "head":    r"D:\Steam\steamapps\workshop\content\294100\3675887482\Textures\HAR_OT\Heads\A\Head_a",
            "hair":    r"D:\Steam\steamapps\workshop\content\294100\3675887482\Textures\HAR_OT\Hairs\HAR_OT_Hair_1",
            "hair_tint": (0.92, 0.94, 0.98),
            "head_off_v": 0.34 / 1.5,
            "east_head_off_u": 0.10 / 1.5,
            "back_addon": {
                "path": r"D:\Steam\steamapps\workshop\content\294100\3675887482\Textures\HAR_OT\body_P\Wing\OTWing",
                "scale": 2.0,
                "align_head": True,
                "extra_v": -0.33 / 1.5,
                "south": {"root": (0.455, 0.505), "tip": (0.265, 0.395), "deg": 7.0, "dual": True},
                "east":  {"root": (0.485, 0.500), "tip": (0.300, 0.400), "deg": 7.0, "dual": False},
                "north": {"root": (0.455, 0.505), "tip": (0.265, 0.395), "deg": 7.0, "dual": True},
            },
            "front_addon": {
                "path": r"D:\Steam\steamapps\workshop\content\294100\3675887482\Textures\HAR_OT\body_P\Horn\OTHorn",
                "scale": 2.0,
                "align_head": True,
                "extra_v": -0.33 / 1.5,
                "rigid": True,
            },
        },
    ],
}


def render_normal_sub_pawn(loaded_f, cfg, spec, facing, phase, wu, wv, return_rgba=False):
    amp = AMP_SCALES.get(cfg["band"], 0.94)
    # Exact Showcase_Part1..4.gif motion: pure smooth vertical sinusoidal bounce (~+-0.0095 UV, ZERO tilt!)
    bob_v = -math.sin(phase) * 0.0095
    wug = wu
    wvb = wv - bob_v

    head_off_u = cfg.get("east_head_off_u", 0.0) if facing == "east" else 0.0
    head_off_v = cfg.get("head_off_v", 0.0)
    hair_scale = cfg.get("hair_scale", 1.0)

    canvas = np.zeros((wu.shape[0], wu.shape[1], 4), dtype=np.float32)

    def draw_addon(key, meta):
        arr = loaded_f.get(key)
        if arr is None or meta is None:
            return
        # Exact HAR alignWithHead rule: if align_head=True, base is Head center; else Body center (0,0)
        base_u = head_off_u if meta.get("align_head", False) else 0.0
        base_v = head_off_v if meta.get("align_head", False) else 0.0
        off_u = base_u + meta.get("extra_u", 0.0)
        off_v = base_v + meta.get("extra_v", 0.0)
        if meta.get("rigid"):
            lay = sample_layer_static(arr, wug, wvb, off_u, off_v, meta.get("scale", 1.0))
        else:
            rig = meta.get(facing)
            if rig is None:
                lay = sample_layer_static(arr, wug, wvb, off_u, off_v, meta.get("scale", 1.0))
            else:
                lay = sample_layer_appendage_deformed(
                    arr, wug, wvb,
                    off_u, off_v,
                    meta.get("scale", 1.0),
                    rig["root"], rig["tip"], rig["deg"],
                    phase * 0.5, dual_sym=rig.get("dual", False),
                    phase_off=meta.get("phase_off", 0.55),
                )
        nonlocal canvas
        canvas = alpha_over(canvas, lay)

    if facing != "north":
        draw_addon("back_addon", cfg.get("back_addon"))
        draw_addon("back_addon2", cfg.get("back_addon2"))
        if loaded_f.get("hair_back") is not None:
            canvas = alpha_over(canvas, sample_layer_static(loaded_f["hair_back"], wug, wvb, head_off_u, head_off_v, hair_scale))

    if loaded_f.get("body") is not None:
        bl = (
            sample_layer_chest_deformed(loaded_f["body"], wug, wvb, spec, facing, phase, amp)
            if facing in ("south", "east")
            else sample_layer_static(loaded_f["body"], wug, wvb, 0.0, 0.0, 1.0)
        )
        canvas = alpha_over(canvas, bl)

    if loaded_f.get("apparel") is not None:
        al = (
            sample_layer_chest_deformed(loaded_f["apparel"], wug, wvb, spec, facing, phase, amp)
            if facing in ("south", "east")
            else sample_layer_static(loaded_f["apparel"], wug, wvb, 0.0, 0.0, 1.0)
        )
        canvas = alpha_over(canvas, al)

    if loaded_f.get("head") is not None:
        canvas = alpha_over(canvas, sample_layer_static(loaded_f["head"], wug, wvb, head_off_u, head_off_v, 1.0))
    if loaded_f.get("face") is not None:
        canvas = alpha_over(canvas, sample_layer_static(loaded_f["face"], wug, wvb, head_off_u, head_off_v, 1.0))
    if facing == "north" and loaded_f.get("hair_back") is not None:
        canvas = alpha_over(canvas, sample_layer_static(loaded_f["hair_back"], wug, wvb, head_off_u, head_off_v, hair_scale))
    if loaded_f.get("hair") is not None:
        canvas = alpha_over(canvas, sample_layer_static(loaded_f["hair"], wug, wvb, head_off_u, head_off_v, hair_scale))

    draw_addon("front_addon", cfg.get("front_addon"))

    if facing == "north":
        draw_addon("back_addon2", cfg.get("back_addon2"))
        draw_addon("back_addon", cfg.get("back_addon"))

    if return_rgba:
        return canvas
    alpha = canvas[..., 3:4] / 255.0
    rgb = canvas[..., :3] * alpha + BG_RGB * (1.0 - alpha)
    return Image.fromarray(np.clip(rgb, 0, 255).astype(np.uint8), "RGB")


def build_normal_parts(part_filter=None):
    os.makedirs(NORMAL_OUT_DIR, exist_ok=True)
    os.makedirs(TMP_DIR, exist_ok=True)
    assert_no_duplicate_races(NORMAL_SHOWCASE_PARTS)
    specs = parse_specs_from_cs(CS_PATH)

    for part_name, race_cfgs in NORMAL_SHOWCASE_PARTS.items():
        if part_filter and part_name != part_filter:
            continue

        fdir = os.path.join(TMP_DIR, f"{part_name}_{os.getpid()}")
        os.makedirs(fdir, exist_ok=True)

        # ONE uniform world-unit camera window shared by ALL 6 races -> identical pawn resolution/scale everywhere!
        v0, v1 = UNIFORM_V_MIN, UNIFORM_V_MAX
        v_span = v1 - v0
        # Render each facing on a wide buffer (1.6x SUB_W) so wide wings never clip, then composite cleanly onto CELL_W x CELL_H
        render_w = int(round(SUB_W * 1.6))
        u_span = v_span * (render_w / CELL_H)
        u0, u1 = 0.5 - 0.5 * u_span, 0.5 + 0.5 * u_span
        u_lin = np.linspace(u0, u1, render_w, endpoint=False) + 0.5 * (u1 - u0) / render_w
        v_lin = np.linspace(v1, v0, CELL_H, endpoint=False) - 0.5 * (v1 - v0) / CELL_H
        wu, wv = np.meshgrid(u_lin, v_lin)

        prepped = []
        for cfg in race_cfgs:
            loaded = {}
            for f in ("south", "east", "north"):
                d = {
                    "body": load_rgba_opt(cfg.get("body"), f),
                    "apparel": load_rgba_opt(cfg.get("apparel"), f),
                    "head": load_rgba_opt(cfg.get("head"), f),
                    "face": load_rgba_opt(cfg.get("face"), f),
                    "hair": load_rgba_opt(cfg.get("hair"), f, tint=cfg.get("hair_tint")),
                    "hair_back": load_rgba_opt(cfg.get("hair_back"), f, tint=cfg.get("hair_tint")),
                }
                for ak in ("back_addon", "back_addon2", "front_addon"):
                    am = cfg.get(ak)
                    if am:
                        d[ak] = load_rgba_opt(am["path"], f, tint=am.get("tint"))
                loaded[f] = d
            prepped.append((cfg, specs[cfg["band"]], loaded))

        n = len(prepped)
        if n == 6:
            slots = [(c * CELL_W, r * CELL_H) for r in range(2) for c in range(3)]
        elif n == 4:
            x_pad = (CANVAS_W - 2 * CELL_W) // 2
            slots = [(x_pad + c * CELL_W, r * CELL_H) for r in range(2) for c in range(2)]
        else:
            slots = [(c * CELL_W, r * CELL_H) for r in range(2) for c in range(3)][:n]

        # Exact Showcase_Part1..4 facing x-centers inside CELL_W (0.21, 0.50, 0.79)
        facing_x_centers = [int(round(CELL_W * 0.21)), CELL_W // 2, int(round(CELL_W * 0.79))]

        for fi in range(N_FRAMES):
            # 4 smooth vertical bounce cycles in 34 frames @ 60ms = exact Showcase_Part1..4.gif cadence!
            phase = (fi / N_FRAMES) * math.pi * 8.0
            full_arr = np.broadcast_to(BG_RGB, (CANVAS_H, CANVAS_W, 3)).copy()
            for idx, (cfg, spec, loaded) in enumerate(prepped):
                cx, cy = slots[idx]
                cell_rgba = np.zeros((CELL_H, CELL_W, 4), dtype=np.float32)
                for s_idx, f in enumerate(("south", "east", "north")):
                    sub_rgba = render_normal_sub_pawn(loaded[f], cfg, spec, f, phase + s_idx * 0.25, wu, wv, return_rgba=True)
                    x_dst0 = facing_x_centers[s_idx] - render_w // 2
                    x_src0 = max(0, -x_dst0)
                    x_dst_clamped0 = max(0, x_dst0)
                    x_dst_clamped1 = min(CELL_W, x_dst0 + render_w)
                    w_copy = x_dst_clamped1 - x_dst_clamped0
                    if w_copy > 0:
                        cell_rgba[:, x_dst_clamped0:x_dst_clamped1] = alpha_over(
                            cell_rgba[:, x_dst_clamped0:x_dst_clamped1],
                            sub_rgba[:, x_src0:x_src0 + w_copy],
                        )
                a = cell_rgba[..., 3:4] / 255.0
                full_arr[cy:cy + CELL_H, cx:cx + CELL_W] = cell_rgba[..., :3] * a + BG_RGB * (1.0 - a)
            Image.fromarray(np.clip(full_arr, 0, 255).astype(np.uint8), "RGB").save(os.path.join(fdir, f"f_{fi:03d}.png"))

        out_gif = os.path.join(NORMAL_OUT_DIR, f"{part_name}.gif")
        # Lock Normal showcase output to exact Showcase_Part1..4.gif resolution (828x340)
        w_out, colors, sz = encode_gif_under_limit(fdir, out_gif, fps=FPS, max_bytes=MAX_BYTES, target_width=828)
        im_out = Image.open(out_gif)
        print(f"[NORMAL] {out_gif}: {im_out.size[0]}x{im_out.size[1]} {N_FRAMES}f c={colors} {sz/1024:.1f} KB | {[c['label'] for c in race_cfgs]}")


# ---------------------------------------------------------------------------
# SA0 2x3 Full-Pawn Elastic Showcase (outputs flat to GIFs/SA0/)
# 100% unified with live C# MihoBreastTopology.cs via parse_specs_from_cs(CS_PATH)
# and sample_layer_chest_deformed() on merged Body+SA0 torso (ZERO divergence!)
# ---------------------------------------------------------------------------
HC_BODIES = os.path.join(SA0_MODS_ROOT, "A_SizedApparel HC（NEBULA体型混合版）", "Textures", "Things", "Pawn", "Humanlike", "Bodies")
HC_HUMAN_BREASTS = os.path.join(SA0_MODS_ROOT, "A_SizedApparel HC（NEBULA体型混合版）", "Textures", "SizedApparel", "BodyParts", "Human", "Breasts")
SAR_HUMAN_BREASTS = os.path.join(SA0_MODS_ROOT, "RJW-Sar0-本体核心", "Textures", "SizedApparel", "BodyParts", "Human", "Breasts")

SA0_HAR_GEOM = {
    "Human":           (1.00, 1.00,  0.00,  0.00),
    "Ratkin":          (0.90, 1.00, -0.06, -0.02),
    "Alien_Miho":      (1.00, 0.72, -0.04,  0.00),
    "Milira_Race":     (1.00, 1.00, -0.09,  0.05),
    "Kurin_Race":      (0.90, 1.00,  0.00, -0.07),
    "Yuran_Race":      (1.00, 1.00,  0.00,  0.00),
    "Dragonian_Race":  (1.00, 1.00, -0.08, -0.08),
    "Wolfein_Race":    (1.00, 0.75,  0.00, -0.04),
    "Maru":            (1.00, 1.00, -0.07, -0.06),
    "Mincho_ThingDef": (1.20, 0.90, -0.08,  0.20),
    "Alien_Cinder":    (1.00, 1.00, -0.04,  0.015),
    "Alien_Epona":     (1.40, 0.87,  0.00, -0.02),
    "Alien_Moyo":      (1.25, 1.25, -0.07, -0.09),
    "Alien_RedMoyo":   (1.25, 1.25, -0.07, -0.09),
    "Rabbie":          (1.00, 1.00,  0.00, -0.05),
    "Axolotl":         (1.00, 0.93,  0.00, -0.025),
    "Alien_Koelime":   (1.00, 1.00,  0.00,  0.109),
    "MNRace":          (1.00, 1.00,  0.00, -0.02),
}

SA0_VANILLA_HEAD_OFFSET = {
    "Female": (0.10, 0.34),
    "Thin":   (0.10, 0.34),
    "Hulk":   (0.08, 0.42),
    "Fat":    (0.08, 0.42),
    "Mincho_Body_Large_Mintchoco_Humanlike": (0.10, 0.34),
    "Mincho_Body_Large_Mintchoco_Slime":     (0.10, 0.34),
}

SA0_BODY_PREFIX = {
    "Human_Female": os.path.join(HC_BODIES, "Naked_Female"),
    "Human_Thin": os.path.join(HC_BODIES, "Naked_Thin"),
    "Human_Hulk": os.path.join(HC_BODIES, "Naked_Hulk"),
    "Human_Fat": os.path.join(HC_BODIES, "Naked_Fat"),
    "Ratkin_Thin": r"D:\Steam\steamapps\workshop\content\294100\1578693166\Contents\Textures\Things\Ratkin\Body\Thin\Naked_Thin",
    "Miho_Female": r"D:\Steam\steamapps\workshop\content\294100\2816826107\Cont\Textures\Miho\Body\Naked_Female",
    "Miho_Thin": r"D:\Steam\steamapps\workshop\content\294100\2816826107\Cont\Textures\Miho\Body\Naked_Thin",
    "Milira_Female": RACES["MiliraNatural"]["body"],
    "Kurin_Female": RACES["KurinBalanced"]["body"],
    "Yuran_Thin": RACES["YuranCompact"]["body"],
    "Dragonian_Thin": RACES["DragonianLow"]["body"],
    "Wolfein_Female": RACES["WolfeinPetite"]["body"],
    "Maru_Female": r"D:\Steam\steamapps\workshop\content\294100\2817638066\Contents\Textures\marulike\Bodies\Naked_Female",
    "Mincho_Humanlike": r"D:\Steam\steamapps\workshop\content\294100\2477501851\Content\Textures\Mincho_Appearance\Mincho_Body\Naked_Mincho_Body_Large_Mintchoco_Humanlike",
    "Mincho_Slime": r"D:\Steam\steamapps\workshop\content\294100\2477501851\Content\Textures\Mincho_Appearance\Mincho_Body\Naked_Mincho_Body_Large_Mintchoco_Slime",
    "Cinder_Female": RACES["CinderFull"]["body"],
    "Epona_Thin": RACES["EponaNatural"]["body"].replace("Naked_Female", "Naked_Thin"),
    "Moyo_Female": r"D:\Steam\steamapps\workshop\content\294100\3251469618\Contents\Textures\Moyo\Body\Naked_Female",
    "Moyo_Thin": r"D:\Steam\steamapps\workshop\content\294100\3251469618\Contents\Textures\Moyo\Body\Naked_Thin",
    "RedMoyo_Female": r"D:\Steam\steamapps\workshop\content\294100\3251469618\Contents\Textures\Moyo\Body\Naked_Female",
    "RedMoyo_Thin": r"D:\Steam\steamapps\workshop\content\294100\3251469618\Contents\Textures\Moyo\Body\Naked_Thin",
    "Rabbie_Thin": r"D:\Steam\steamapps\workshop\content\294100\1837246563\Textures\Rabbielike\Bodies\Naked_Thin",
    "Axolotl_Thin": r"D:\Steam\steamapps\workshop\content\294100\3292351432\Textures\Axolotl_bodies\bodies\Naked_Thin",
    "Koelime_Thin": r"D:\Steam\steamapps\workshop\content\294100\3586338158\Textures\Koelime\Bodys\Koelime_Body",
    "Monolyn_Thin": r"D:\Steam\steamapps\workshop\content\294100\3742031864\Common\Textures\Things\Races\Monolyn\Bodies\Naked_Thin",
}

SA0_HEAD_PREFIX = {
    "Human": r"D:\Steam\steamapps\workshop\content\294100\3051527562\Textures\Things\Pawn\Humanlike\Heads\Female\Female_Average_Normal",
    "Ratkin": r"D:\Steam\steamapps\workshop\content\294100\1578693166\Contents\Textures\Things\Ratkin\Head\RK_Texture_Head1",
    "Alien_Miho": r"D:\Steam\steamapps\workshop\content\294100\2816826107\Cont\Textures\Miho\Head\Head10",
    "Milira_Race": r"D:\Steam\steamapps\workshop\content\294100\3256974620\Content\Textures\Milian\Pawn\Head\MilianHeadN1",
    "Kurin_Race": r"D:\Steam\steamapps\workshop\content\294100\2326430787\Textures\Kurin\Face\Heads\Average_Normal",
    "Yuran_Race": r"D:\Steam\steamapps\workshop\content\294100\2844129100\cont\Textures\Yuran\Yuranlike\Heads\YR_headGH",
    "Dragonian_Race": r"D:\Steam\steamapps\workshop\content\294100\2960593459\cont\Textures\Dragonian\Dragonianlike\Heads\Female_DR_head1",
    "Wolfein_Race": r"D:\Steam\steamapps\workshop\content\294100\3473140562\Content\Textures\Wolfein\Heads\WolfeinHead10",
    "Maru": r"D:\Steam\steamapps\workshop\content\294100\2817638066\Contents\Textures\Legacy\marulike\Heads\Female_Average_Normal",
    "Mincho_ThingDef": r"D:\Steam\steamapps\workshop\content\294100\2477501851\Content\Textures\Mincho_Appearance\Mincho_Head\Mintchoco\Large\Head\Head0",
    "Alien_Cinder": r"D:\Steam\steamapps\workshop\content\294100\3421959154\Textures\Things\Pawn\Humanlike\Heads\CinderHead\CinderHead1",
    "Alien_Epona": r"D:\Steam\steamapps\workshop\content\294100\3514746737\Content\Textures\Things\Pawn\Alien_Epona\Heads\EponaHead1",
    "Alien_Moyo": r"D:\Steam\steamapps\workshop\content\294100\3251469618\Contents\Textures\Moyo\Head\MoyoHead1",
    "Alien_RedMoyo": r"D:\Steam\steamapps\workshop\content\294100\3251469618\Contents\Textures\Moyo\Head\MoyoHead1",
    "Rabbie": r"D:\Steam\steamapps\workshop\content\294100\1837246563\Textures\Rabbielike\Heads\Custom_10",
    "Axolotl": r"D:\Steam\steamapps\workshop\content\294100\3292351432\Textures\Axolotl_bodies\heads\Axolotl_HeadType_1",
    "Alien_Koelime": r"D:\Steam\steamapps\workshop\content\294100\3586338158\Textures\Koelime\Heads\Koelime_HeadType",
    "MNRace": r"D:\Steam\steamapps\workshop\content\294100\3742031864\Common\Textures\Facial\Things\Monolyn\Heads_Blank\Unisex\normal",
}

SA0_HAIR_PREFIX = {
    "Human": (r"D:\Steam\steamapps\workshop\content\294100\1578693166\1.6\Released\Contents\Textures\Hair\pony", (158, 108, 78)),
    "Ratkin": (r"D:\Steam\steamapps\workshop\content\294100\1578693166\1.6\Released\Contents\Textures\Hair\twin5", (215, 182, 126)),
    "Alien_Miho": (r"D:\Steam\steamapps\workshop\content\294100\2816826107\Cont\Textures\Miho\Addon\Hair\Hair19", (222, 168, 118)),
    "Milira_Race": (r"D:\Steam\steamapps\workshop\content\294100\3256974620\Content\Textures\Milian\Pawn\Hair\Milian_HairN1\MiliraHair10", (225, 228, 238)),
    "Kurin_Race": (r"D:\Steam\steamapps\workshop\content\294100\2326430787\Hair\DRNTF_Hair_05", (210, 128, 92)),
    "Yuran_Race": (r"D:\Steam\steamapps\workshop\content\294100\2844129100\cont\Textures\Yuran\Yuranlike\AddonHair\YR_hair1", (72, 78, 98)),
    "Dragonian_Race": (r"D:\Steam\steamapps\workshop\content\294100\2960593459\cont\Textures\Dragonian\Dragonianlike\AddonHairs\DR10", (196, 152, 128)),
    "Wolfein_Race": (r"D:\Steam\steamapps\workshop\content\294100\3473140562\Content\Textures\Wolfein\Hair\hair10", (175, 182, 196)),
    "Maru": (r"D:\Steam\steamapps\workshop\content\294100\2817638066\Contents\Textures\marulike\Hairs\addon\MRHair5", (198, 194, 206)),
    "Mincho_ThingDef": (r"D:\Steam\steamapps\workshop\content\294100\2477501851\Content\Textures\Mincho_Appearance\Mincho_Hair\BluePolarBear\Large\Upper\Upper0", (148, 214, 198)),
    "Alien_Cinder": (r"D:\Steam\steamapps\workshop\content\294100\3421959154\Textures\Things\Pawn\Humanlike\Hairs\Hair_Solemn", (96, 92, 108)),
    "Alien_Epona": (r"D:\Steam\steamapps\workshop\content\294100\3514746737\Content\Textures\Things\Pawn\Addons\Hair\HorseHair10", (184, 134, 96)),
    "Alien_Moyo": (r"D:\Steam\steamapps\workshop\content\294100\3251469618\Contents\Textures\Moyo\Hair\MoyoHair10", (128, 186, 214)),
    "Alien_RedMoyo": (r"D:\Steam\steamapps\workshop\content\294100\3251469618\Contents\Textures\Moyo\Hair\MoyoHair10", (206, 102, 108)),
    "Rabbie": (r"D:\Steam\steamapps\workshop\content\294100\1837246563\Textures\Rabbielike\Hairs\RBhair_A", (218, 206, 212)),
    "Axolotl": (r"D:\Steam\steamapps\workshop\content\294100\3292351432\Textures\Axolotl_bodies\hairs\base_hair2", (226, 178, 196)),
    "Alien_Koelime": (r"D:\Steam\steamapps\workshop\content\294100\3586338158\Textures\Koelime\Hairs\Koelime_Hair", (126, 196, 162)),
    "MNRace": (r"D:\Steam\steamapps\workshop\content\294100\3742031864\Common\Textures\Things\Races\Monolyn\Hairs\HairF\HairF3", (192, 178, 216)),
}

# Exact 1:1 mapping to static C# ChestBand names in MihoBreastTopology.cs
SA0_BAND_MAP = {
    "Human_Female": "SaHumanFemale",
    "Human_Thin": "SaHumanThin",
    "Human_Hulk": "SaHumanHulk",
    "Human_Fat": "SaHumanFat",
    "Ratkin_Thin": "SaRatkinThin",
    "Miho_Female": "SaMihoFemale",
    "Miho_Thin": "SaMihoFemale",
    "Milira_Female": "SaMiliraFemale",
    "Kurin_Female": "SaKurinFemale",
    "Yuran_Thin": "SaYuranThin",
    "Dragonian_Thin": "SaDragonianThin",
    "Wolfein_Female": "SaWolfeinFemale",
    "Maru_Female": "SaMaruFemale",
    "Mincho_Humanlike": "SaMinchoHumanlike",
    "Mincho_Slime": "SaMinchoSlime",
    "Cinder_Female": "SaCinderFemale",
    "Epona_Thin": "SaEponaThin",
    "Moyo_Female": "SaMoyoFemale",
    "Moyo_Thin": "SaMoyoFemale",
    "RedMoyo_Female": "SaMoyoFemale",
    "RedMoyo_Thin": "SaMoyoFemale",
    "Rabbie_Thin": "SaRabbieThin",
    "Axolotl_Thin": "SaAxolotlThin",
    "Koelime_Thin": "SaKoelimeThin",
    "Monolyn_Thin": "SaMonolynThin",
}

SA0_PANEL_SPECS = [
    ("Human_Female", "Human", "Female", 4, "Human - Female (C4)"),
    ("Human_Thin", "Human", "Thin", 4, "Human - Thin (C4)"),
    ("Human_Hulk", "Human", "Hulk", 4, "Human - Hulk (C4)"),
    ("Human_Fat", "Human", "Fat", 4, "Human - Fat (C4)"),
    ("Human_Female", "Human", "Female", 7, "Human - Female (C7)"),
    ("Human_Thin", "Human", "Thin", 6, "Human - Thin (C6)"),
    ("Ratkin_Thin", "Ratkin", "Thin", 4, "Ratkin - Thin"),
    ("Miho_Female", "Alien_Miho", "Female", 4, "Miho - Female"),
    ("Miho_Thin", "Alien_Miho", "Thin", 4, "Miho - Thin"),
    ("Milira_Female", "Milira_Race", "Female", 4, "Milira - Female"),
    ("Kurin_Female", "Kurin_Race", "Female", 4, "Kurin - Female"),
    ("Yuran_Thin", "Yuran_Race", "Thin", 4, "Yuran - Thin"),
    ("Dragonian_Thin", "Dragonian_Race", "Thin", 4, "Dragonian - Thin"),
    ("Wolfein_Female", "Wolfein_Race", "Female", 4, "Wolfein - Female"),
    ("Maru_Female", "Maru", "Female", 4, "Maru - Female"),
    ("Mincho_Humanlike", "Mincho_ThingDef", "Mincho_Body_Large_Mintchoco_Humanlike", 4, "Mincho - Humanlike"),
    ("Mincho_Slime", "Mincho_ThingDef", "Mincho_Body_Large_Mintchoco_Slime", 4, "Mincho - Slime"),
    ("Cinder_Female", "Alien_Cinder", "Female", 4, "Cinder - Female"),
    ("Epona_Thin", "Alien_Epona", "Thin", 4, "Epona - Thin"),
    ("Moyo_Female", "Alien_Moyo", "Female", 4, "Moyo - Female"),
    ("Moyo_Thin", "Alien_Moyo", "Thin", 4, "Moyo - Thin"),
    ("RedMoyo_Female", "Alien_RedMoyo", "Female", 4, "RedMoyo - Female"),
    ("RedMoyo_Thin", "Alien_RedMoyo", "Thin", 4, "RedMoyo - Thin"),
    ("Rabbie_Thin", "Rabbie", "Thin", 4, "Rabbie - Thin"),
    ("Axolotl_Thin", "Axolotl", "Thin", 4, "MoeLotl - Thin"),
    ("Koelime_Thin", "Alien_Koelime", "Thin", 4, "Koelime - Thin"),
    ("Monolyn_Thin", "MNRace", "Thin", 4, "Monolyn - Thin"),
    ("Ratkin_Thin", "Ratkin", "Thin", 6, "Ratkin - Thin (C6)"),
    ("Miho_Female", "Alien_Miho", "Female", 6, "Miho - Female (C6)"),
    ("Kurin_Female", "Kurin_Race", "Female", 6, "Kurin - Female (C6)"),
]


def _parse_vec3(s):
    if not s:
        return (0.0, 0.0, 0.0)
    nums = re.findall(r"[-+]?\d*\.?\d+", s)
    return (float(nums[0]), float(nums[1]), float(nums[2])) if len(nums) >= 3 else (0.0, 0.0, 0.0)


def _discover_sa0_skeletons():
    offsets = {}
    for dp, _, fs in os.walk(SA0_MODS_ROOT):
        for f in fs:
            if not f.endswith(".xml") or "skeleton" not in (dp + f).lower():
                continue
            try:
                rt = ET.parse(os.path.join(dp, f)).getroot()
                for sd in rt.findall(".//SizedApparel.SkeletonDef"):
                    dn = (sd.findtext("defName") or "").strip()
                    if not dn:
                        continue
                    for sk in sd.findall(".//skeletons/li"):
                        bt = (sk.findtext("bodyType") or "").strip()
                        for b in sk.findall(".//Bones/li"):
                            if (b.findtext("name") or "").strip().lower() == "breasts":
                                cand = {
                                    "south": _parse_vec3(b.findtext("south/InitialPosition")),
                                    "east": _parse_vec3(b.findtext("east/InitialPosition")),
                                }
                                offsets.setdefault((dn, bt.lower()), cand)
                                if (dn, "") not in offsets or bt.lower() == "female":
                                    offsets[(dn, "")] = cand
            except Exception:
                pass
    return offsets


def _discover_sa0_breasts(race_key, body_type, cup_pref):
    if race_key == "Human" and body_type:
        dirs = [HC_HUMAN_BREASTS, SAR_HUMAN_BREASTS] if body_type in ("Female", "Thin") else [SAR_HUMAN_BREASTS]
        for bdir in dirs:
            for c in (cup_pref, 4, 3, 5, 6):
                s = os.path.join(bdir, f"Breasts_{body_type}_{c}_south.png")
                e = os.path.join(bdir, f"Breasts_{body_type}_{c}_east.png")
                if os.path.isfile(s) and os.path.isfile(e):
                    return s, e
    for dp, _, fs in os.walk(SA0_MODS_ROOT):
        if "breasts" not in dp.lower() or "nipple" in dp.lower() or "overlay" in dp.lower():
            continue
        parts = dp.replace("\\", "/").split("/")
        rk = parts[-2] if parts[-1].lower() == "breasts" else parts[-1]
        if rk.lower() in ("female", "thin", "hulk", "fat", "average", "bodyparts"):
            rk = parts[-3]
        if rk != race_key:
            continue
        souths = [f for f in sorted(fs) if f.lower().endswith("_south.png") and "nipple" not in f.lower() and "overlay" not in f.lower() and "child" not in f.lower()]
        if not souths:
            continue
        bt_l = (body_type or "").lower()
        prefs = ([f"_{bt_l}_{cup_pref}_south.png", f"_{bt_l}_4_south.png"] if bt_l in ("female", "thin", "hulk", "fat") else []) + [
            f"_{cup_pref}_south.png", f"_female_{cup_pref}_south.png", f"_thin_{cup_pref}_south.png",
            "_female_4_south.png", "_4_south.png", "_thin_4_south.png", "_3_south.png", "_5_south.png",
        ]
        pick = next((f for pref in prefs for f in souths if f.lower().endswith(pref)), souths[0])
        east = re.sub(r"_south\.png$", "_east.png", pick, flags=re.I)
        if os.path.isfile(os.path.join(dp, east)):
            return os.path.join(dp, pick), os.path.join(dp, east)
    return None, None


def _load_tinted_hair_smart(path, tint_rgb):
    arr = np.array(Image.open(path).convert("RGBA"), dtype=np.float32)
    mask = arr[..., 3] > 20
    if np.any(mask):
        rgb = arr[mask, :3]
        sat = np.mean((np.max(rgb, axis=1) - np.min(rgb, axis=1)) / np.maximum(np.max(rgb, axis=1), 1.0))
        if sat < 0.14:
            arr = tint_rgba(arr, (tint_rgb[0] / 255.0, tint_rgb[1] / 255.0, tint_rgb[2] / 255.0))
    return arr


def _merge_body_and_sa0(body_arr, sa_arr, bone_xyz, world_body):
    """Merge Body + SA0 Breasts into ONE unified Body-UV RGBA texture (100% identical to non-SA0!)."""
    bH, bW, _ = body_arr.shape
    sH, sW, _ = sa_arr.shape
    u = (np.arange(bW, dtype=np.float32) + 0.5) / bW
    v = 1.0 - (np.arange(bH, dtype=np.float32) + 0.5) / bH
    uu, vv = np.meshgrid(u, v)
    off_u = bone_xyz[0] / world_body
    off_v = bone_xyz[2] / world_body
    sa_samp = bilinear_sample(sa_arr, (uu - off_u) * sW - 0.5, (1.0 - (vv - off_v)) * sH - 0.5).astype(np.float32)
    return alpha_over(body_arr, sa_samp)


def build_sa0_parts(part_filter=None):
    os.makedirs(SA0_OUT_DIR, exist_ok=True)
    os.makedirs(TMP_DIR, exist_ok=True)
    specs = parse_specs_from_cs(CS_PATH)
    skels = _discover_sa0_skeletons()
    valid = []
    for body_key, race_key, body_type, cup_pref, label in SA0_PANEL_SPECS:
        sa_s, sa_e = _discover_sa0_breasts(race_key, body_type, cup_pref)
        bp = SA0_BODY_PREFIX.get(body_key)
        b_s, b_e = (find_dir_tex(bp, "south"), find_dir_tex(bp, "east")) if bp else (None, None)
        hp = SA0_HEAD_PREFIX.get(race_key)
        h_s, h_e = (find_dir_tex(hp, "south"), find_dir_tex(hp, "east")) if hp else (None, None)
        hr_entry = SA0_HAIR_PREFIX.get(race_key, SA0_HAIR_PREFIX["Human"])
        hr_s, hr_e = find_dir_tex(hr_entry[0], "south"), find_dir_tex(hr_entry[0], "east")
        if not (sa_s and sa_e and b_s and b_e and h_s and h_e):
            continue
        sk = skels.get((race_key, (body_type or "").lower())) or skels.get((race_key, "")) or {"south": (0, 0, 0), "east": (0, 0, 0)}
        band_name = SA0_BAND_MAP[body_key]
        valid.append((label, race_key, body_type, specs[band_name], (sa_s, sa_e), (b_s, b_e), (h_s, h_e), (hr_s, hr_e), hr_entry[1], sk, 1.22 if cup_pref >= 6 else 1.00))

    CW, CH = 1920, 1080
    TOP_H, BOT_H, CELL_W_S, CELL_H_S, SUB_S = 84, 56, 612, 444, 296
    font_hdr = ImageFont.truetype(FONT_HDR, 36)
    font_lbl = ImageFont.truetype(FONT_LBL, 26)
    font_ftr = ImageFont.truetype(FONT_LBL, 22)

    chunks = [valid[i:i + 6] for i in range(0, len(valid), 6)]
    for part_idx, chunk in enumerate(chunks, 1):
        part_name = f"SA0_Showcase_Part{part_idx}"
        if part_filter and part_name != part_filter:
            continue
        fdir = os.path.join(ROOT, "_calib_tools", f"_tmp_sa0_{os.getpid()}", part_name)
        os.makedirs(fdir, exist_ok=True)

        prepped = []
        for label, race_key, body_type, spec, (sa_s, sa_e), (b_s, b_e), (h_s, h_e), (hr_s, hr_e), tint, sk, cup_scale in chunk:
            draw_size, head_draw_size, har_hx, har_hz = SA0_HAR_GEOM[race_key]
            v_hx, v_hz = SA0_VANILLA_HEAD_OFFSET.get(body_type, (0.10, 0.34))
            world_body = 1.5 * draw_size
            head_ratio = head_draw_size / draw_size

            entry = {}
            for f, sa_p, b_p, h_p, hr_p in (("south", sa_s, b_s, h_s, hr_s), ("east", sa_e, b_e, h_e, hr_e)):
                body_arr = np.array(Image.open(b_p).convert("RGBA"), dtype=np.float32)
                sa_arr = np.array(Image.open(sa_p).convert("RGBA"), dtype=np.float32)
                merged_torso = _merge_body_and_sa0(body_arr, sa_arr, sk[f], world_body)
                head_arr = np.array(Image.open(h_p).convert("RGBA"), dtype=np.float32)
                hair_arr = _load_tinted_hair_smart(hr_p, tint) if hr_p else None

                head_off_u = (v_hx + har_hx) / world_body if f == "east" else 0.0
                head_off_v = (v_hz + har_hz) / world_body

                mH, mW, _ = merged_torso.shape
                hH, _, _ = head_arr.shape
                bys, _ = np.where(merged_torso[..., 3] > 20)
                b_v_bot = 1.0 - bys.max() / mH if len(bys) else 0.08
                b_v_top = 1.0 - bys.min() / mH if len(bys) else 0.65
                hys, _ = np.where(head_arr[..., 3] > 20)
                v_max_all = max(b_v_top, (0.5 + head_off_v) + ((1.0 - hys.min() / hH) - 0.5) * head_ratio if len(hys) else 0.90)
                if hair_arr is not None:
                    hrH, _, _ = hair_arr.shape
                    hrys, _ = np.where(hair_arr[..., 3] > 20)
                    if len(hrys):
                        v_max_all = max(v_max_all, (0.5 + head_off_v) + ((1.0 - hrys.min() / hrH) - 0.5) * head_ratio)

                v_lo = max(-0.04, b_v_bot - 0.03)
                v_hi = min(1.35, v_max_all + 0.04)
                span = max(0.86, v_hi - v_lo)
                cy = 0.5 * (v_lo + v_hi)
                u0, u1 = 0.50 - span * 0.5, 0.50 + span * 0.5
                v0, v1 = cy - span * 0.5, cy + span * 0.5
                u_lin = np.linspace(u0, u1, SUB_S, endpoint=False) + 0.5 * (u1 - u0) / SUB_S
                v_lin = np.linspace(v1, v0, SUB_S, endpoint=False) - 0.5 * (v1 - v0) / SUB_S
                wu, wv = np.meshgrid(u_lin, v_lin)

                entry[f] = {
                    "merged": merged_torso,
                    "head": head_arr,
                    "hair": hair_arr,
                    "head_off_u": head_off_u,
                    "head_off_v": head_off_v,
                    "head_ratio": head_ratio,
                    "wu": wu,
                    "wv": wv,
                }
            prepped.append((label, spec, entry, cup_scale))

        for fi in range(N_FRAMES):
            phase = (fi / N_FRAMES) * math.pi * 4.0
            canvas = Image.new("RGB", (CW, CH), (38, 42, 50))
            d = ImageDraw.Draw(canvas)
            d.rectangle([0, 0, CW - 1, TOP_H - 1], fill=(28, 32, 40))
            d.line([(0, TOP_H - 1), (CW, TOP_H - 1)], fill=(92, 104, 122), width=3)
            hdr = f"SA0 UNIFIED MERGED-TORSO STATIC CALIBRATION  -  PART {part_idx} / {len(chunks)}"
            hb = d.textbbox((0, 0), hdr, font=font_hdr)
            d.text(((CW - (hb[2] - hb[0])) // 2, (TOP_H - (hb[3] - hb[1])) // 2 - hb[1]), hdr, font=font_hdr, fill=(232, 238, 246))

            gap_x = (CW - CELL_W_S * 3) // 4
            gap_y = (CH - TOP_H - BOT_H - CELL_H_S * 2) // 3
            for idx, (label, spec, entry, cup_scale) in enumerate(prepped):
                row, col = idx // 3, idx % 3
                x0 = gap_x + col * (CELL_W_S + gap_x)
                y0 = TOP_H + gap_y + row * (CELL_H_S + gap_y)
                d.rectangle([x0, y0, x0 + CELL_W_S - 1, y0 + CELL_H_S - 1], fill=(46, 50, 58), outline=(74, 82, 96), width=2)
                view_y = y0 + 56 + (CELL_H_S - 56 - SUB_S) // 2
                # Identical RimWorld walking gait as render_normal_sub_pawn (vertical hop-step + 2.8deg feet-pivot tilt)
                p_cell = phase + idx * 0.45
                stride = p_cell * 0.5
                bob_v = (abs(math.sin(stride)) - 0.5) * 0.022
                tilt_rad = math.sin(stride) * math.radians(2.8)
                ct, st = math.cos(-tilt_rad), math.sin(-tilt_rad)
                piv_u, piv_v = 0.50, 0.14

                for s_idx, f in enumerate(("south", "east")):
                    ef = entry[f]
                    du_p = ef["wu"] - piv_u
                    dv_p = (ef["wv"] - bob_v) - piv_v
                    wug = piv_u + ct * du_p - st * dv_p
                    wvb = piv_v + st * du_p + ct * dv_p

                    c_arr = sample_layer_chest_deformed(ef["merged"], wug, wvb, spec, f, p_cell, cup_scale)
                    c_arr = alpha_over(c_arr, sample_layer_static(ef["head"], wug, wvb, ef["head_off_u"], ef["head_off_v"], ef["head_ratio"]))
                    if ef["hair"] is not None:
                        c_arr = alpha_over(c_arr, sample_layer_static(ef["hair"], wug, wvb, ef["head_off_u"], ef["head_off_v"], ef["head_ratio"]))
                    a = c_arr[..., 3:4] / 255.0
                    rgb = c_arr[..., :3] * a + BG_RGB * (1.0 - a)
                    canvas.paste(Image.fromarray(np.clip(rgb, 0, 255).astype(np.uint8), "RGB"), (x0 + 8 + s_idx * (SUB_S + 4), view_y))
                d.rectangle([x0 + 2, y0 + 2, x0 + CELL_W_S - 3, y0 + 52], fill=(32, 36, 44))
                lb = d.textbbox((0, 0), label, font=font_lbl)
                d.text((x0 + (CELL_W_S - (lb[2] - lb[0])) // 2, y0 + (52 - (lb[3] - lb[1])) // 2 - lb[1]), label, font=font_lbl, fill=(224, 230, 240))

            d.rectangle([0, CH - BOT_H, CW - 1, CH - 1], fill=(28, 32, 40))
            d.line([(0, CH - BOT_H), (CW, CH - BOT_H)], fill=(92, 104, 122), width=3)
            ftr = "1920x1080 HD  |  UNIFIED BUILD_GIFS.PY  |  100% IDENTICAL C# STATIC CALIBRATION + WALKING GAIT"
            fb = d.textbbox((0, 0), ftr, font=font_ftr)
            d.text(((CW - (fb[2] - fb[0])) // 2, CH - BOT_H + (BOT_H - (fb[3] - fb[1])) // 2 - fb[1]), ftr, font=font_ftr, fill=(176, 186, 202))
            canvas.save(os.path.join(fdir, f"f_{fi:03d}.png"))

        out_gif = os.path.join(SA0_OUT_DIR, f"{part_name}.gif")
        pal = os.path.join(fdir, "_pal.png")
        subprocess.run(["ffmpeg", "-y", "-framerate", f"{FPS:.4f}", "-i", os.path.join(fdir, "f_%03d.png"), "-vf", "palettegen=max_colors=256:stats_mode=diff", pal], check=True, stdout=subprocess.DEVNULL, stderr=subprocess.DEVNULL)
        subprocess.run(["ffmpeg", "-y", "-framerate", f"{FPS:.4f}", "-i", os.path.join(fdir, "f_%03d.png"), "-i", pal, "-lavfi", "paletteuse=dither=sierra2_4a:diff_mode=rectangle", out_gif], check=True, stdout=subprocess.DEVNULL, stderr=subprocess.DEVNULL)
        im_out = Image.open(out_gif)
        print(f"[SA0] {out_gif}: {im_out.size[0]}x{im_out.size[1]} {N_FRAMES}f {os.path.getsize(out_gif)/1024:.1f} KB")


def main():
    parser = argparse.ArgumentParser(description="Unified GIF builder for Body Soft Physics (Normal & SA0).")
    parser.add_argument("mode", nargs="?", default="normal", choices=["normal", "sa0", "all"], help="Which GIF suite to build")
    parser.add_argument("--part", default=None, help="Optional specific part name (e.g. Showcase_Part5)")
    args = parser.parse_args()

    try:
        if args.mode in ("normal", "all"):
            build_normal_parts(part_filter=args.part)
        if args.mode in ("sa0", "all"):
            build_sa0_parts(part_filter=args.part)
    finally:
        shutil.rmtree(TMP_DIR, ignore_errors=True)
    print("UNIFIED_GIF_BUILD_DONE")


if __name__ == "__main__":
    main()
