"""Read-only, 100% parameter-driven GIF builder for Body Soft Physics (Normal 2x3 & SA0 2x3).

Zero hardcoded race definitions, paths, or showcase content. All inputs are supplied via
CLI arguments and external JSON config files (e.g. _calib_tools/gif_configs/*.json):

    python _calib_tools/build_gifs.py --mode normal --config _calib_tools/gif_configs/normal_part6_anthrosonae.json
    python _calib_tools/build_gifs.py --mode sa0    --config _calib_tools/gif_configs/sa0_default.json [--part SA0_Showcase_Part1]
"""
import argparse
from concurrent.futures import ThreadPoolExecutor
import json
import math
import os
import re
import shutil
import subprocess
import sys
import xml.etree.ElementTree as ET

import numpy as np
from PIL import Image, ImageDraw, ImageFont

SCRIPT_DIR = os.path.dirname(os.path.abspath(__file__))
REPO_ROOT = os.path.dirname(SCRIPT_DIR)
if SCRIPT_DIR not in sys.path:
    sys.path.insert(0, SCRIPT_DIR)

from calib_engine import (
    CS_PATH,
    eval_side_profile,
    eval_south_half,
    find_dir_tex,
    parse_specs_from_cs,
    smootherstep,
)

TMP_DIR = os.path.join(SCRIPT_DIR, "_tmp_build_gifs")
FONT_HDR = r"C:\Windows\Fonts\seguibl.ttf"
FONT_LBL = r"C:\Windows\Fonts\segoeuib.ttf"

# Unified Full HD 2x3 canvas (1920x788, 34f @ 60ms = 16.6667fps; compression is post-processing only)
BG_RGB = np.array([45, 49, 57], dtype=np.float32)
CANVAS_W, CANVAS_H = 1920, 788
CELL_W, CELL_H = 640, 394
SUB_W, SUB_H = 213, 394
UNIFORM_V_MIN, UNIFORM_V_MAX = -0.16, 1.32
N_FRAMES = 34
FPS = 1000.0 / 60.0
MAX_BYTES = 1980 * 1024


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


def encode_gif_full_hd(frame_dir, out_gif, fps=FPS):
    """Unified Full HD 256-color lossless-resolution GIF encoder (compression is strictly post-processing)."""
    pal = os.path.join(frame_dir, "_pal.png")
    subprocess.run(
        [
            "ffmpeg", "-y", "-framerate", f"{fps:.4f}",
            "-i", os.path.join(frame_dir, "f_%03d.png"),
            "-vf", "palettegen=max_colors=256:stats_mode=diff",
            pal,
        ],
        check=True, stdout=subprocess.DEVNULL, stderr=subprocess.DEVNULL,
    )
    subprocess.run(
        [
            "ffmpeg", "-y", "-framerate", f"{fps:.4f}",
            "-i", os.path.join(frame_dir, "f_%03d.png"),
            "-i", pal,
            "-lavfi", "paletteuse=dither=sierra2_4a:diff_mode=rectangle",
            out_gif,
        ],
        check=True, stdout=subprocess.DEVNULL, stderr=subprocess.DEVNULL,
    )
    return os.path.getsize(out_gif)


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
# Normal 2x3 Full-Pawn Renderer (100% config-driven)
# ---------------------------------------------------------------------------
def assert_no_duplicate_races(parts_dict, existing_races):
    seen = set(existing_races or ())
    for part_name, cfgs in parts_dict.items():
        for c in cfgs:
            lbl = c["label"]
            if lbl in seen:
                raise ValueError(f"[POLICY] Duplicate race '{lbl}' in {part_name}")
            seen.add(lbl)


def render_normal_sub_pawn(loaded_f, cfg, spec, facing, phase, wu, wv, amp_scale=0.94, return_rgba=False):
    bob_v = -math.sin(phase) * 0.0095
    wug = wu
    wvb = wv - bob_v

    head_off_u = cfg.get("east_head_off_u", 0.0) if facing == "east" else 0.0
    head_off_v = cfg.get("east_head_off_v", cfg.get("head_off_v", 0.0)) if facing == "east" else cfg.get("head_off_v", 0.0)
    body_scale = cfg.get("body_scale", 1.0)
    head_scale = cfg.get("head_scale", 1.0)
    hair_scale = cfg.get("hair_scale", head_scale)
    hair_off_v = head_off_v + cfg.get("hair_extra_v", 0.0)
    if body_scale != 1.0:
        wug_b = (wug - 0.5) / body_scale + 0.5
        wvb_b = (wvb - 0.5) / body_scale + 0.5
    else:
        wug_b, wvb_b = wug, wvb

    canvas = np.zeros((wu.shape[0], wu.shape[1], 4), dtype=np.float32)

    def draw_addon(key, meta):
        arr = loaded_f.get(key)
        if arr is None or meta is None:
            return
        base_u = head_off_u if meta.get("align_head", False) else 0.0
        base_v = head_off_v if meta.get("align_head", False) else 0.0
        f_off = meta.get(f"{facing}_off")
        off_u = base_u + (f_off[0] if f_off else meta.get("extra_u", 0.0))
        off_v = base_v + (f_off[1] if f_off else meta.get("extra_v", 0.0))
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
            sample_layer_chest_deformed(loaded_f["body"], wug_b, wvb_b, spec, facing, phase, amp_scale)
            if (spec is not None and facing in ("south", "east"))
            else sample_layer_static(loaded_f["body"], wug_b, wvb_b, 0.0, 0.0, 1.0)
        )
        canvas = alpha_over(canvas, bl)

    if loaded_f.get("apparel") is not None:
        al = (
            sample_layer_chest_deformed(loaded_f["apparel"], wug_b, wvb_b, spec, facing, phase, amp_scale)
            if (spec is not None and facing in ("south", "east"))
            else sample_layer_static(loaded_f["apparel"], wug_b, wvb_b, 0.0, 0.0, 1.0)
        )
        canvas = alpha_over(canvas, al)

    if loaded_f.get("head") is not None:
        canvas = alpha_over(canvas, sample_layer_static(loaded_f["head"], wug, wvb, head_off_u, head_off_v, head_scale))
    if loaded_f.get("face") is not None:
        canvas = alpha_over(canvas, sample_layer_static(loaded_f["face"], wug, wvb, head_off_u, head_off_v, head_scale))
    if facing == "north" and loaded_f.get("hair_back") is not None:
        canvas = alpha_over(canvas, sample_layer_static(loaded_f["hair_back"], wug, wvb, head_off_u, hair_off_v, hair_scale))
    if loaded_f.get("hair") is not None:
        canvas = alpha_over(canvas, sample_layer_static(loaded_f["hair"], wug, wvb, head_off_u, hair_off_v, hair_scale))

    draw_addon("front_addon", cfg.get("front_addon"))

    if facing == "north":
        draw_addon("back_addon2", cfg.get("back_addon2"))
        draw_addon("back_addon", cfg.get("back_addon"))

    if return_rgba:
        return canvas
    alpha = canvas[..., 3:4] / 255.0
    rgb = canvas[..., :3] * alpha + BG_RGB * (1.0 - alpha)
    return Image.fromarray(np.clip(rgb, 0, 255).astype(np.uint8), "RGB")


def build_normal_parts(config_data, out_dir_override=None, part_filter=None, workers=6):
    out_dir = out_dir_override or config_data.get("out_dir") or os.path.join(REPO_ROOT, "GIFs", "Normal")
    os.makedirs(out_dir, exist_ok=True)
    os.makedirs(TMP_DIR, exist_ok=True)

    parts_dict = config_data.get("parts") or {}
    amp_scales = config_data.get("amp_scales") or {}
    assert_no_duplicate_races(parts_dict, config_data.get("existing_races"))
    specs = parse_specs_from_cs(CS_PATH)

    for part_name, race_cfgs in parts_dict.items():
        if part_filter and part_name != part_filter:
            continue

        fdir = os.path.join(TMP_DIR, f"{part_name}_{os.getpid()}")
        os.makedirs(fdir, exist_ok=True)

        v0, v1 = UNIFORM_V_MIN, UNIFORM_V_MAX
        v_span = v1 - v0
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
                    "body": load_rgba_opt(cfg.get("body"), f, tint=cfg.get("body_tint")),
                    "apparel": load_rgba_opt(cfg.get("apparel"), f),
                    "head": load_rgba_opt(cfg.get("head"), f, tint=cfg.get("head_tint")),
                    "face": load_rgba_opt(cfg.get("face"), f),
                    "hair": load_rgba_opt(cfg.get("hair"), f, tint=cfg.get("hair_tint")),
                    "hair_back": load_rgba_opt(cfg.get("hair_back"), f, tint=cfg.get("hair_tint")),
                }
                for ak in ("back_addon", "back_addon2", "front_addon"):
                    am = cfg.get(ak)
                    if am:
                        d[ak] = load_rgba_opt(am["path"], f, tint=am.get("tint"))
                loaded[f] = d
            band_key = cfg.get("band")
            amp = cfg.get("amp_scale", amp_scales.get(band_key, 0.94))
            prepped.append((cfg, specs[band_key] if band_key else None, loaded, amp))

        n = len(prepped)
        if n == 6:
            slots = [(c * CELL_W, r * CELL_H) for r in range(2) for c in range(3)]
        elif n == 4:
            x_pad = (CANVAS_W - 2 * CELL_W) // 2
            slots = [(x_pad + c * CELL_W, r * CELL_H) for r in range(2) for c in range(2)]
        else:
            slots = [(c * CELL_W, r * CELL_H) for r in range(2) for c in range(3)][:n]

        facing_x_centers = [int(round(CELL_W * 0.21)), CELL_W // 2, int(round(CELL_W * 0.79))]

        def render_frame(fi):
            phase = (fi / N_FRAMES) * math.pi * 8.0
            full_arr = np.broadcast_to(BG_RGB, (CANVAS_H, CANVAS_W, 3)).copy()
            for idx, (cfg, spec, loaded, amp) in enumerate(prepped):
                cx, cy = slots[idx]
                cell_rgba = np.zeros((CELL_H, CELL_W, 4), dtype=np.float32)
                for s_idx, f in enumerate(("south", "east", "north")):
                    sub_rgba = render_normal_sub_pawn(
                        loaded[f], cfg, spec, f, phase + s_idx * 0.25, wu, wv, amp_scale=amp, return_rgba=True
                    )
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

        with ThreadPoolExecutor(max_workers=max(1, workers)) as ex:
            list(ex.map(render_frame, range(N_FRAMES)))

        out_gif = os.path.join(out_dir, f"{part_name}.gif")
        sz = encode_gif_full_hd(fdir, out_gif, fps=FPS)
        im_out = Image.open(out_gif)
        print(f"[NORMAL] {out_gif}: {im_out.size[0]}x{im_out.size[1]} {N_FRAMES}f 256c {sz/1024:.1f} KB | {[c['label'] for c in race_cfgs]}")


# ---------------------------------------------------------------------------
# SA0 2x3 Full-Pawn Renderer (100% config-driven)
# ---------------------------------------------------------------------------
def _parse_vec3(s):
    if not s:
        return (0.0, 0.0, 0.0)
    nums = re.findall(r"[-+]?\d*\.?\d+", s)
    return (float(nums[0]), float(nums[1]), float(nums[2])) if len(nums) >= 3 else (0.0, 0.0, 0.0)


def _discover_sa0_skeletons(sa0_mods_root):
    offsets = {}
    for dp, _, fs in os.walk(sa0_mods_root):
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


def _discover_sa0_breasts(sa0_mods_root, hc_human_breasts, sar_human_breasts, race_key, body_type, cup_pref):
    if race_key == "Human" and body_type:
        dirs = [d for d in (hc_human_breasts, sar_human_breasts) if d] if body_type in ("Female", "Thin") else [d for d in (sar_human_breasts,) if d]
        for bdir in dirs:
            for c in (cup_pref, 4, 3, 5, 6):
                s = os.path.join(bdir, f"Breasts_{body_type}_{c}_south.png")
                e = os.path.join(bdir, f"Breasts_{body_type}_{c}_east.png")
                if os.path.isfile(s) and os.path.isfile(e):
                    return s, e
    for dp, _, fs in os.walk(sa0_mods_root):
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
    bH, bW, _ = body_arr.shape
    sH, sW, _ = sa_arr.shape
    u = (np.arange(bW, dtype=np.float32) + 0.5) / bW
    v = 1.0 - (np.arange(bH, dtype=np.float32) + 0.5) / bH
    uu, vv = np.meshgrid(u, v)
    off_u = bone_xyz[0] / world_body
    off_v = bone_xyz[2] / world_body
    sa_samp = bilinear_sample(sa_arr, (uu - off_u) * sW - 0.5, (1.0 - (vv - off_v)) * sH - 0.5).astype(np.float32)
    return alpha_over(body_arr, sa_samp)


def load_sa0_specs_from_xml(xml_path):
    envs = {}
    rt = ET.parse(xml_path).getroot()
    for d in rt.findall("BodySoftPhysics.BodyPhysicsPatchDef"):
        pb = (d.findtext("presetBand") or "").strip()
        ce = d.find("chestEnvelope")
        if not pb or ce is None:
            continue
        min_c = int(d.findtext("minCupSeverity")) if d.findtext("minCupSeverity") is not None else -1
        max_c = int(d.findtext("maxCupSeverity")) if d.findtext("maxCupSeverity") is not None else -1

        def f(tag, default=0.0):
            t = ce.findtext(tag)
            return float(t) if t is not None else default

        spec = {
            "southVBot": f("southVBot"),
            "southVCenter": f("southVCenter"),
            "southVTop": f("southVTop"),
            "southUOuter": f("southUOuter"),
            "southUCenter": f("southUCenter"),
            "southUInner": f("southUInner", 0.500),
            "sideWallU": f("sideWallU"),
            "sideTipU": f("sideTipU"),
            "sideVBot": f("sideVBot"),
            "sideUnderbustDrop": f("sideUnderbustDrop"),
            "sideVTop": f("sideVTop"),
            "sideBellyPush": f("sideBellyPush", 0.035),
            "pivotSouthU": f("pivotSouthU"),
            "pivotSouthV": f("pivotSouthV"),
            "pivotSideU": f("pivotSideU"),
            "pivotSideV": f("pivotSideV"),
            "hasNorthSilhouette": (ce.findtext("hasNorthSilhouette") or "").strip().lower() == "true",
        }
        envs.setdefault(pb, []).append((min_c, max_c, spec))
    return envs


def resolve_sa0_spec(xml_envs, band_name, cup_pref):
    tiers = xml_envs.get(band_name) or []
    for lo, hi, spec in tiers:
        if lo >= 0 or hi >= 0:
            if (lo < 0 or cup_pref >= lo) and (hi < 0 or cup_pref <= hi):
                return spec
    for lo, hi, spec in tiers:
        if lo < 0 and hi < 0:
            return spec
    return tiers[0][2] if tiers else None


def build_sa0_parts(config_data, out_dir_override=None, part_filter=None, sa0_xml_override=None, workers=6):
    out_dir = out_dir_override or config_data.get("out_dir") or os.path.join(REPO_ROOT, "GIFs", "SA0")
    sa0_mods_root = config_data["sa0_mods_root"]
    sa0_xml_path = sa0_xml_override or config_data["sa0_xml_path"]
    hc_human_breasts = config_data.get("hc_human_breasts")
    sar_human_breasts = config_data.get("sar_human_breasts")
    cup_tiers = config_data.get("cup_tiers", [2, 4, 6])
    har_geom = config_data["har_geom"]
    vanilla_head_offset = config_data["vanilla_head_offset"]
    body_prefix = config_data["body_prefix"]
    head_prefix = config_data["head_prefix"]
    hair_prefix = config_data["hair_prefix"]
    band_map = config_data["band_map"]
    panel_specs = config_data["panel_specs"]

    os.makedirs(out_dir, exist_ok=True)
    os.makedirs(TMP_DIR, exist_ok=True)
    xml_envs = load_sa0_specs_from_xml(sa0_xml_path)
    skels = _discover_sa0_skeletons(sa0_mods_root)

    seen_entries = set()
    expanded_specs = []
    for body_key, race_key, body_type, _cup_pref, base_label in panel_specs:
        if (body_key, race_key, body_type) in seen_entries:
            continue
        seen_entries.add((body_key, race_key, body_type))
        clean_lbl = re.sub(r"\s*\(C\d+\)\s*$", "", base_label)
        for cup_tier in cup_tiers:
            expanded_specs.append((body_key, race_key, body_type, cup_tier, f"{clean_lbl} (C{cup_tier})"))

    default_hair = next(iter(hair_prefix.values()))
    valid = []
    for body_key, race_key, body_type, cup_pref, label in expanded_specs:
        sa_s, sa_e = _discover_sa0_breasts(sa0_mods_root, hc_human_breasts, sar_human_breasts, race_key, body_type, cup_pref)
        bp = body_prefix.get(body_key)
        b_s = find_dir_tex(bp, "south") if bp else None
        b_e = find_dir_tex(bp, "east") if bp else None
        b_n = find_dir_tex(bp, "north") if bp else None
        hp = head_prefix.get(race_key)
        h_s = find_dir_tex(hp, "south") if hp else None
        h_e = find_dir_tex(hp, "east") if hp else None
        h_n = find_dir_tex(hp, "north") if hp else None
        hr_entry = hair_prefix.get(race_key, default_hair)
        hr_s = find_dir_tex(hr_entry[0], "south")
        hr_e = find_dir_tex(hr_entry[0], "east")
        hr_n = find_dir_tex(hr_entry[0], "north")
        if not (sa_s and sa_e and b_s and b_e and h_s and h_e):
            continue
        sk = skels.get((race_key, (body_type or "").lower())) or skels.get((race_key, "")) or {"south": (0, 0, 0), "east": (0, 0, 0)}
        band_name = band_map[body_key]
        spec = resolve_sa0_spec(xml_envs, band_name, cup_pref)
        if spec is None:
            continue
        cup_amp = 0.72 if cup_pref <= 2 else (1.00 if cup_pref <= 4 else 1.24)
        valid.append((label, race_key, body_type, band_name, spec, (sa_s, sa_e), (b_s, b_e, b_n), (h_s, h_e, h_n), (hr_s, hr_e, hr_n), hr_entry[1], sk, cup_amp))

    CW, CH = 1920, 1080
    TOP_H, BOT_H, CELL_W_S, CELL_H_S, SUB_W_S, SUB_H_S = 84, 56, 612, 444, 196, 360
    font_hdr = ImageFont.truetype(FONT_HDR, 34)
    font_lbl = ImageFont.truetype(FONT_LBL, 24)
    font_ftr = ImageFont.truetype(FONT_LBL, 22)

    chunks = [valid[i:i + 6] for i in range(0, len(valid), 6)]
    for part_idx, chunk in enumerate(chunks, 1):
        part_name = f"SA0_Showcase_Part{part_idx}"
        if part_filter and part_name != part_filter:
            continue
        fdir = os.path.join(TMP_DIR, f"{part_name}_{os.getpid()}")
        os.makedirs(fdir, exist_ok=True)

        prepped = []
        for label, race_key, body_type, band_name, spec, (sa_s, sa_e), (b_s, b_e, b_n), (h_s, h_e, h_n), (hr_s, hr_e, hr_n), tint, sk, cup_scale in chunk:
            draw_size, head_draw_size, s_hx, s_hz, e_hx, e_hz, hr_s_dz, hr_e_dz = har_geom[race_key]
            v_hx, v_hz = vanilla_head_offset.get(body_type, (0.10, 0.34))
            world_body = 1.5 * draw_size
            head_ratio = head_draw_size / draw_size

            world_v_span = 1.62
            v_span = world_v_span / world_body
            u_span = v_span * (SUB_W_S / SUB_H_S)
            v_center = 0.50 + 0.04 / draw_size
            u0, u1 = 0.50 - u_span * 0.5, 0.50 + u_span * 0.5
            v0, v1 = v_center - v_span * 0.5, v_center + v_span * 0.5
            u_lin = np.linspace(u0, u1, SUB_W_S, endpoint=False) + 0.5 * (u1 - u0) / SUB_W_S
            v_lin = np.linspace(v1, v0, SUB_H_S, endpoint=False) - 0.5 * (v1 - v0) / SUB_H_S
            wu, wv = np.meshgrid(u_lin, v_lin)

            entry = {}
            view_inputs = (
                ("south", sa_s, b_s, h_s, hr_s),
                ("east", sa_e, b_e, h_e, hr_e),
                ("north", None, b_n or b_s, h_n or h_s, hr_n or hr_s),
            )
            for f, sa_p, b_p, h_p, hr_p in view_inputs:
                body_arr = np.array(Image.open(b_p).convert("RGBA"), dtype=np.float32)
                if sa_p is not None:
                    sa_arr = np.array(Image.open(sa_p).convert("RGBA"), dtype=np.float32)
                    merged_torso = _merge_body_and_sa0(body_arr, sa_arr, sk[f], world_body)
                else:
                    merged_torso = body_arr
                head_arr = np.array(Image.open(h_p).convert("RGBA"), dtype=np.float32)
                hair_arr = _load_tinted_hair_smart(hr_p, tint) if hr_p else None

                if f == "east":
                    head_off_u = (v_hx + e_hx) / world_body
                    head_off_v = (v_hz + e_hz) / world_body
                    hair_extra_v = hr_e_dz / world_body
                else:
                    head_off_u = s_hx / world_body
                    head_off_v = (v_hz + s_hz) / world_body
                    hair_extra_v = hr_s_dz / world_body

                entry[f] = {
                    "loaded": {"body": merged_torso, "head": head_arr, "hair": hair_arr},
                    "cfg": {
                        "band": band_name,
                        "east_head_off_u": head_off_u,
                        "head_off_v": head_off_v,
                        "head_scale": head_ratio,
                        "hair_scale": head_ratio,
                        "hair_extra_v": hair_extra_v,
                    },
                    "wu": wu,
                    "wv": wv,
                }
            prepped.append((label, spec, entry, cup_scale))

        gap_x = (CW - CELL_W_S * 3) // 4
        gap_y = (CH - TOP_H - BOT_H - CELL_H_S * 2) // 3
        hdr = f"SA0 3-CUP (C2/C4/C6) x 3-VIEW XML CALIBRATION  -  PART {part_idx} / {len(chunks)}"
        ftr = "1920x1080 HD  |  UNIFIED BUILD_GIFS.PY  |  100% XML 3-CUP x 3-VIEW STATIC CALIBRATION"

        def render_sa0_frame(fi):
            phase = (fi / N_FRAMES) * math.pi * 8.0
            canvas = Image.new("RGB", (CW, CH), (38, 42, 50))
            d = ImageDraw.Draw(canvas)
            d.rectangle([0, 0, CW - 1, TOP_H - 1], fill=(28, 32, 40))
            d.line([(0, TOP_H - 1), (CW, TOP_H - 1)], fill=(92, 104, 122), width=3)
            hb = d.textbbox((0, 0), hdr, font=font_hdr)
            d.text(((CW - (hb[2] - hb[0])) // 2, (TOP_H - (hb[3] - hb[1])) // 2 - hb[1]), hdr, font=font_hdr, fill=(232, 238, 246))

            for idx, (label, spec, entry, cup_scale) in enumerate(prepped):
                row, col = idx // 3, idx % 3
                x0 = gap_x + col * (CELL_W_S + gap_x)
                y0 = TOP_H + gap_y + row * (CELL_H_S + gap_y)
                d.rectangle([x0, y0, x0 + CELL_W_S - 1, y0 + CELL_H_S - 1], fill=(46, 50, 58), outline=(74, 82, 96), width=2)
                view_y = y0 + 54 + (CELL_H_S - 54 - SUB_H_S) // 2

                for s_idx, f in enumerate(("south", "east", "north")):
                    ef = entry[f]
                    sub_im = render_normal_sub_pawn(ef["loaded"], ef["cfg"], spec, f, phase + s_idx * 0.25, ef["wu"], ef["wv"], amp_scale=cup_scale)
                    canvas.paste(sub_im, (x0 + 6 + s_idx * (SUB_W_S + 6), view_y))
                d.rectangle([x0 + 2, y0 + 2, x0 + CELL_W_S - 3, y0 + 50], fill=(32, 36, 44))
                lb = d.textbbox((0, 0), label, font=font_lbl)
                d.text((x0 + (CELL_W_S - (lb[2] - lb[0])) // 2, y0 + (50 - (lb[3] - lb[1])) // 2 - lb[1]), label, font=font_lbl, fill=(224, 230, 240))

            d.rectangle([0, CH - BOT_H, CW - 1, CH - 1], fill=(28, 32, 40))
            d.line([(0, CH - BOT_H), (CW, CH - BOT_H)], fill=(92, 104, 122), width=3)
            fb = d.textbbox((0, 0), ftr, font=font_ftr)
            d.text(((CW - (fb[2] - fb[0])) // 2, CH - BOT_H + (BOT_H - (fb[3] - fb[1])) // 2 - fb[1]), ftr, font=font_ftr, fill=(176, 186, 202))
            canvas.save(os.path.join(fdir, f"f_{fi:03d}.png"))

        with ThreadPoolExecutor(max_workers=max(1, workers)) as ex:
            list(ex.map(render_sa0_frame, range(N_FRAMES)))

        out_gif = os.path.join(out_dir, f"{part_name}.gif")
        sz = encode_gif_full_hd(fdir, out_gif, fps=FPS)
        im_out = Image.open(out_gif)
        print(f"[SA0] {out_gif}: {im_out.size[0]}x{im_out.size[1]} {N_FRAMES}f 256c {sz/1024:.1f} KB")


def main():
    parser = argparse.ArgumentParser(description="Read-only parameter-driven GIF builder for Body Soft Physics.")
    parser.add_argument("--mode", required=True, choices=["normal", "sa0"], help="Showcase rendering mode")
    parser.add_argument("--config", required=True, help="Path to JSON showcase config file")
    parser.add_argument("--out-dir", default=None, help="Optional output directory override")
    parser.add_argument("--part", default=None, help="Optional specific part name filter")
    parser.add_argument("--sa0-xml", default=None, help="Optional SA0 XML path override (sa0 mode)")
    parser.add_argument("--workers", type=int, default=6, help="Parallel frame worker threads (default: 6)")
    args = parser.parse_args()

    with open(args.config, "r", encoding="utf-8") as fh:
        config_data = json.load(fh)

    try:
        if args.mode == "normal":
            build_normal_parts(config_data, out_dir_override=args.out_dir, part_filter=args.part, workers=args.workers)
        elif args.mode == "sa0":
            build_sa0_parts(
                config_data,
                out_dir_override=args.out_dir,
                part_filter=args.part,
                sa0_xml_override=args.sa0_xml,
                workers=args.workers,
            )
    finally:
        shutil.rmtree(TMP_DIR, ignore_errors=True)
    print("UNIFIED_GIF_BUILD_DONE")


if __name__ == "__main__":
    main()
