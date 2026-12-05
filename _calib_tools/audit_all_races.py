import os, sys, json
import numpy as np
from PIL import Image
sys.path.insert(0, r"D:\rimmod\Bodyphysics\_calib_tools")
from calib_engine import RACES, CS_PATH, find_dir_tex, parse_specs_from_cs, eval_south_half, eval_side_profile, eval_north_half

specs = parse_specs_from_cs(CS_PATH)

def analyze_east(img_path, spec):
    img = Image.open(img_path).convert("RGBA")
    arr = np.array(img)
    H, W, _ = arr.shape
    alpha = arr[..., 3] > 20
    # Compute u_front(v) and u_back(v) for each row
    vs = 1.0 - (np.arange(H) + 0.5) / H
    u_front = np.full(H, np.nan)
    u_back = np.full(H, np.nan)
    for y in range(H):
        xs = np.where(alpha[y])[0]
        if len(xs) > 0:
            u_back[y] = (xs[0] + 0.5) / W
            u_front[y] = (xs[-1] + 0.5) / W

    # Focus on torso v in [0.28, 0.70]
    mask_v = (vs >= 0.28) & (vs <= 0.70) & ~np.isnan(u_front)
    if not np.any(mask_v):
        return {"error": "empty"}

    # Sample profile every 0.02 in v from 0.66 down to 0.30
    profile = []
    for gv in np.arange(0.66, 0.29, -0.02):
        y = int(round((1.0 - gv) * H))
        if 0 <= y < H and not np.isnan(u_front[y]):
            profile.append((round(gv, 2), round(float(u_back[y]), 3), round(float(u_front[y]), 3)))

    # Find peak front protrusion in v=[0.36, 0.64]
    chest_mask = (vs >= 0.36) & (vs <= 0.64) & ~np.isnan(u_front)
    if np.any(chest_mask):
        idxs = np.where(chest_mask)[0]
        peak_i = idxs[np.argmax(u_front[idxs])]
        peak_v = float(vs[peak_i])
        peak_u = float(u_front[peak_i])
    else:
        peak_v, peak_u = 0.5, 0.6

    # Belly/waist front u just below peak (v in [peak_v - 0.12, peak_v - 0.04])
    belly_mask = (vs >= max(0.28, peak_v - 0.14)) & (vs <= peak_v - 0.04) & ~np.isnan(u_front)
    belly_u = float(np.min(u_front[belly_mask])) if np.any(belly_mask) else peak_u - 0.03
    # Neck/upper chest front u above peak (v in [peak_v + 0.05, peak_v + 0.14])
    neck_mask = (vs >= peak_v + 0.05) & (vs <= min(0.72, peak_v + 0.14)) & ~np.isnan(u_front)
    neck_u = float(np.min(u_front[neck_mask])) if np.any(neck_mask) else peak_u - 0.04

    # Check current spec coverage on East:
    # 1) Weight at peak front pixel (peak_u, peak_v)
    wR, wT = eval_side_profile(spec, np.array([peak_u]), np.array([peak_v]))
    w_at_peak = float(wR[0] + wT[0])
    # 2) Check max weight in belly region (v < peak_v - 0.06, opaque pixels)
    u_grid = (np.arange(W) + 0.5) / W
    v_grid = 1.0 - (np.arange(H) + 0.5) / H
    uu, vv = np.meshgrid(u_grid, v_grid)
    sR, sT = eval_side_profile(spec, uu, vv)
    w_map = np.minimum(sR + sT, 1.0)
    # Center of mass of weight on opaque pixels
    opaque_w = w_map * alpha
    tot_w = float(opaque_w.sum())
    if tot_w > 1e-5:
        cm_u = float((opaque_w * uu).sum() / tot_w)
        cm_v = float((opaque_w * vv).sum() / tot_w)
        # Active opaque bbox (w > 0.15)
        act = alpha & (w_map > 0.15)
        if np.any(act):
            au_min, au_max = float(uu[act].min()), float(uu[act].max())
            av_min, av_max = float(vv[act].min()), float(vv[act].max())
        else:
            au_min = au_max = av_min = av_max = 0.0
    else:
        cm_u = cm_v = au_min = au_max = av_min = av_max = 0.0

    return {
        "size": [W, H],
        "peak_u": round(peak_u, 3),
        "peak_v": round(peak_v, 3),
        "belly_u": round(belly_u, 3),
        "neck_u": round(neck_u, 3),
        "protrusion": round(peak_u - belly_u, 3),
        "w_at_peak": round(w_at_peak, 3),
        "act_u": [round(au_min, 3), round(au_max, 3)],
        "act_v": [round(av_min, 3), round(av_max, 3)],
        "spec_sideTipU": spec["sideTipU"],
        "spec_sideWallU": spec["sideWallU"],
        "spec_sideV": [spec["sideVBot"], spec["sideVTop"]],
        "profile": profile,
    }

def analyze_south(img_path, spec):
    img = Image.open(img_path).convert("RGBA")
    arr = np.array(img)
    H, W, _ = arr.shape
    alpha = arr[..., 3] > 20
    vs = 1.0 - (np.arange(H) + 0.5) / H
    u_left = np.full(H, np.nan)
    u_right = np.full(H, np.nan)
    for y in range(H):
        xs = np.where(alpha[y])[0]
        if len(xs) > 0:
            u_left[y] = (xs[0] + 0.5) / W
            u_right[y] = (xs[-1] + 0.5) / W

    # Torso width profile v=0.64 down to 0.34
    profile = []
    for gv in np.arange(0.64, 0.33, -0.02):
        y = int(round((1.0 - gv) * H))
        if 0 <= y < H and not np.isnan(u_left[y]):
            profile.append((round(gv, 2), round(float(u_left[y]), 3), round(float(u_right[y]), 3)))

    # Overall non-empty v range
    ys = np.where(alpha.any(axis=1))[0]
    v_top_body = float(vs[ys[0]]) if len(ys) else 0
    v_bot_body = float(vs[ys[-1]]) if len(ys) else 0

    # Check active weight bbox on opaque pixels
    u_grid = (np.arange(W) + 0.5) / W
    v_grid = 1.0 - (np.arange(H) + 0.5) / H
    uu, vv = np.meshgrid(u_grid, v_grid)
    wRR, wRT = eval_south_half(spec, uu, vv)
    wLR, wLT = eval_south_half(spec, 1.0 - uu, vv)
    w_map = np.minimum(wRR + wRT + wLR + wLT, 1.0)
    act = alpha & (w_map > 0.15)
    # Check if active region extends past torso into empty air or stays well inside
    w_air_ratio = float((w_map * (~alpha)).sum() / max(w_map.sum(), 1e-6))
    return {
        "size": [W, H],
        "body_v": [round(v_bot_body, 3), round(v_top_body, 3)],
        "w_air_ratio": round(w_air_ratio, 3),
        "spec_southV": [spec["southVBot"], spec["southVTop"]],
        "spec_southUOuter": spec["southUOuter"],
        "profile": profile,
    }

for band, info in RACES.items():
    spec = specs[band]
    ps = find_dir_tex(info["body"], "south")
    pe = find_dir_tex(info["body"], "east")
    s_res = analyze_south(ps, spec) if ps else {}
    e_res = analyze_east(pe, spec) if pe else {}
    flag = ""
    if e_res and "peak_u" in e_res:
        # Check potential misalignment
        if e_res["w_at_peak"] < 0.25:
            flag += " [LOW_W_AT_EAST_PEAK!]"
        if e_res["peak_u"] > spec["sideTipU"] - 0.025:
            flag += " [EAST_TIP_CLIPPED!]"
        if e_res["peak_v"] > spec["sideVTop"] - 0.025 or e_res["peak_v"] < spec["sideVBot"] + 0.01:
            flag += " [EAST_V_SHIFT!]"
        if spec["sideWallU"] + spec["sideBellyPush"] < e_res["belly_u"] - 0.025:
            flag += " [BELLY_JIGGLE_RISK!]"
        if abs(e_res["peak_v"] - spec["southVCenter"]) > 0.035:
            flag += " [SOUTH_V_MISMATCH!]"
    print(f"{band:18s} | S_body_v={s_res.get('body_v')} spec_S_v={s_res.get('spec_southV')} uOut={spec['southUOuter']:.3f} | "
          f"E_peak=({e_res.get('peak_u')},{e_res.get('peak_v')}) belly={e_res.get('belly_u')} prot={e_res.get('protrusion')} wPeak={e_res.get('w_at_peak')} spec_E_u=[{spec['sideWallU']:.3f}+{spec['sideBellyPush']:.3f}..{spec['sideTipU']:.3f}] v=[{spec['sideVBot']:.3f}..{spec['sideVTop']:.3f}]{flag}")
