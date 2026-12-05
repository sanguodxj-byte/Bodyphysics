import os, sys, math
import numpy as np
from PIL import Image, ImageDraw
sys.path.insert(0, r"D:\rimmod\Bodyphysics\_calib_tools")
from calib_engine import (
    RACES, CS_PATH, GIF_DIR, find_dir_tex, parse_specs_from_cs,
    eval_south_half, eval_side_profile, smootherstep
)

# Race amplitude scales from RaceChestCatalog.cs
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
    "SnowLeopardFull": 0.92,
    "LinglanNatural": 0.68,
    "SmeltedLoongFull": 0.96,
    "AyaFull": 0.98,
    "AyaOutermFull": 1.04,
}

TARGET_BANDS = list(AMP_SCALES.keys())

def bilinear_sample(img_arr, x, y):
    H, W, C = img_arr.shape
    x0 = np.floor(x).astype(np.int32)
    y0 = np.floor(y).astype(np.int32)
    x1 = x0 + 1
    y1 = y0 + 1
    wx = (x - x0)[..., None]
    wy = (y - y0)[..., None]
    valid00 = (x0 >= 0) & (x0 < W) & (y0 >= 0) & (y0 < H)
    valid10 = (x1 >= 0) & (x1 < W) & (y0 >= 0) & (y0 < H)
    valid01 = (x0 >= 0) & (x0 < W) & (y1 >= 0) & (y1 < H)
    valid11 = (x1 >= 0) & (x1 < W) & (y1 >= 0) & (y1 < H)
    x0c = np.clip(x0, 0, W - 1)
    x1c = np.clip(x1, 0, W - 1)
    y0c = np.clip(y0, 0, H - 1)
    y1c = np.clip(y1, 0, H - 1)
    p00 = img_arr[y0c, x0c] * valid00[..., None]
    p10 = img_arr[y0c, x1c] * valid10[..., None]
    p01 = img_arr[y1c, x0c] * valid01[..., None]
    p11 = img_arr[y1c, x1c] * valid11[..., None]
    out = (p00 * (1 - wx) * (1 - wy) +
           p10 * wx * (1 - wy) +
           p01 * (1 - wx) * wy +
           p11 * wx * wy)
    return np.clip(out, 0, 255).astype(np.uint8)

def precompute_panel_data(img_path, spec, facing, out_size, u_range, v_range):
    src = Image.open(img_path).convert("RGBA")
    arr = np.array(src, dtype=np.float32)
    H, W, _ = arr.shape
    u0, u1 = u_range
    v0, v1 = v_range
    u = np.linspace(u0, u1, out_size, endpoint=False) + 0.5 * (u1 - u0) / out_size
    v = np.linspace(v1, v0, out_size, endpoint=False) - 0.5 * (v1 - v0) / out_size
    uu, vv = np.meshgrid(u, v)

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
    return {
        "arr": arr, "W": W, "H": H,
        "uu": uu, "vv": vv,
        "wLR": wLR, "wLT": wLT, "wRR": wRR, "wRT": wRT,
        "cleav": cleav, "pivL": pivL, "pivR": pivR,
        "facing": facing, "out_size": out_size,
    }

def render_deformed_frame(data, phase, amp_scale):
    # Natural walking viscoelastic bounce (exact phase-lagged root + tip + slight L/R asymmetry)
    # Use a clear, natural showcase amplitude (~1.25x walking) so motion is immediately visible in GIF
    a = max(0.55, amp_scale) * 0.0115 * 1.15
    # Root leads, tip lags by ~0.55 rad with 1.4x amplitude
    ly_r = math.sin(phase) * a * 0.65
    ly_t = math.sin(phase - 0.55) * a * 1.05
    lx_r = math.cos(phase * 0.5) * a * 0.28
    lx_t = math.cos(phase * 0.5 - 0.45) * a * 0.45

    ry_r = math.sin(phase + 0.22) * a * 0.65
    ry_t = math.sin(phase + 0.22 - 0.55) * a * 1.05
    rx_r = math.cos(phase * 0.5 + 0.20) * a * 0.28
    rx_t = math.cos(phase * 0.5 + 0.20 - 0.45) * a * 0.45

    # Exact DeformMihoChestZeroAlloc displacement in UV space
    uu, vv = data["uu"], data["vv"]
    wL = data["wLR"] + data["wLT"]
    wR = data["wRR"] + data["wRT"]

    du = (data["wLR"] * lx_r + data["wLT"] * lx_t + data["wRR"] * rx_r + data["wRT"] * rx_t) * data["cleav"]
    dv = (data["wLR"] * ly_r + data["wLT"] * ly_t + data["wRR"] * ry_r + data["wRT"] * ry_t)

    if data["facing"] == "south":
        # Subtle squash-and-stretch matching DeformMihoChestZeroAlloc
        sqL = ly_t * 6.5
        sqR = ry_t * 6.5
        du = du + ((uu - data["pivL"][0]) * (sqL * 0.14 * wL) + (uu - data["pivR"][0]) * (sqR * 0.14 * wR)) * data["cleav"]

    # Inverse warp: sample source texture at (uu - du, vv - dv)
    src_u = uu - du
    src_v = vv - dv
    sx = src_u * data["W"] - 0.5
    sy = (1.0 - src_v) * data["H"] - 0.5
    rgba = bilinear_sample(data["arr"], sx, sy)

    # Composite over clean dark studio background (36, 40, 48)
    bg = np.array([36, 40, 48], dtype=np.float32)
    alpha = rgba[..., 3:4].astype(np.float32) / 255.0
    rgb = rgba[..., :3].astype(np.float32) * alpha + bg * (1.0 - alpha)
    return Image.fromarray(np.clip(rgb, 0, 255).astype(np.uint8), "RGB")

def generate_race_gif(band, spec, n_frames=20, panel_size=220):
    info = RACES[band]
    ps = find_dir_tex(info["body"], "south")
    pe = find_dir_tex(info["body"], "east")
    amp = AMP_SCALES[band]

    d_south = precompute_panel_data(ps, spec, "south", panel_size, (0.22, 0.78), (0.26, 0.72))
    d_east  = precompute_panel_data(pe, spec, "east",  panel_size, (0.26, 0.86), (0.26, 0.72))

    pad = 8
    hh = 24
    W = panel_size * 2 + pad * 3
    H = panel_size + hh + pad * 2
    frames = []
    for fi in range(n_frames):
        phase = (fi / n_frames) * math.pi * 4.0  # 2 full bounce cycles per loop
        im_s = render_deformed_frame(d_south, phase, amp)
        im_e = render_deformed_frame(d_east, phase, amp)
        cv = Image.new("RGB", (W, H), (22, 25, 32))
        dr = ImageDraw.Draw(cv)
        dr.text((pad, 5), f"{info['label']} ({band})  |  South & East Calibrated Physics", fill=(235, 242, 255))
        cv.paste(im_s, (pad, hh))
        cv.paste(im_e, (pad * 2 + panel_size, hh))
        frames.append(cv)

    out_path = os.path.join(GIF_DIR, f"{info['label']}.gif")
    frames[0].save(
        out_path,
        save_all=True,
        append_images=frames[1:],
        duration=50,
        loop=0,
        optimize=True,
    )
    kb = os.path.getsize(out_path) / 1024.0
    print(f"GIF OK: {out_path} ({kb:.1f} KB)")
    return out_path

if __name__ == "__main__":
    specs = parse_specs_from_cs(CS_PATH)
    for band in TARGET_BANDS:
        generate_race_gif(band, specs[band])
    print("ALL 20 RACE GIFS GENERATED!")
