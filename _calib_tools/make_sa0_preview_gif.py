import os
import sys
import math
import shutil
import subprocess
import numpy as np
from PIL import Image, ImageDraw, ImageFont

sys.path.insert(0, r"D:\rimmod\Bodyphysics\_calib_tools")
from calib_engine import RACES, find_dir_tex, eval_south_half, eval_side_profile, smootherstep

SA_ROOT = r"D:\rimmod\Bodyphysics\_sa0_mods\Multiple-Races-SA0-Patch-main\Commons"
OUT_GIF = r"D:\rimmod\Bodyphysics\Preview_SA0_Compat.gif"
TMP_DIR = r"D:\rimmod\Bodyphysics\_calib_tools\_tmp_sa0_gif"

FONT_HDR = r"C:\Windows\Fonts\seguibl.ttf"
FONT_LBL = r"C:\Windows\Fonts\segoeuib.ttf"

# Exact ChestBand.SizedApparelIsolated spec from MihoBreastTopology.cs
SA_SPEC = {
    "southVBot": 0.140, "southVCenter": 0.440, "southVTop": 0.820,
    "southUOuter": 0.080, "southUCenter": 0.340, "southUInner": 0.502,
    "sideWallU": 0.360, "sideTipU": 0.860, "sideVBot": 0.160, "sideUnderbustDrop": 0.060, "sideVTop": 0.820,
    "pivotSouthU": 0.440, "pivotSouthV": 0.620, "pivotSideU": 0.420, "pivotSideV": 0.620,
    "sideBellyPush": 0.060,
}

# 6 SA0 races: (display_label, sa_rel_dir, calib_race_key)
TARGETS = [
    ("Miho (SA0 Size 4)", "Miho/Textures/SizedApparel/BodyParts/Alien_Miho/Breasts/Breasts_4", "MihoBalanced"),
    ("Milira (SA0 Size 4)", "Milira/Textures/SizedApparel/BodyParts/Milira_Race/Breasts/Breasts_4", "MiliraNatural"),
    ("Kurin (SA0 Size 4)", "Kurin/Textures/SizedApparel/BodyParts/Kurin_Race/Breasts/Breasts_4", "KurinBalanced"),
    ("Yuran (SA0 Size 4)", "Yuran/Textures/SizedApparel/BodyParts/Yuran_Race/Breasts/Breasts_4", "YuranCompact"),
    ("Dragonian (SA0 Size 4)", "Dragonian/Textures/SizedApparel/BodyParts/Dragonian_Race/Breasts/Breasts_4", "DragonianLow"),
    ("Wolfein (SA0 Size 4)", "Wolfein/Textures/SizedApparel/BodyParts/Wolfein_Race/Breasts/Breasts_4", "WolfeinPetite"),
]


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
    x0c, x1c = np.clip(x0, 0, W - 1), np.clip(x1, 0, W - 1)
    y0c, y1c = np.clip(y0, 0, H - 1), np.clip(y1, 0, H - 1)
    out = (img_arr[y0c, x0c] * v00[..., None] * (1 - wx) * (1 - wy) +
           img_arr[y0c, x1c] * v10[..., None] * wx * (1 - wy) +
           img_arr[y1c, x0c] * v01[..., None] * (1 - wx) * wy +
           img_arr[y1c, x1c] * v11[..., None] * wx * wy)
    return np.clip(out, 0, 255).astype(np.uint8)


def find_body_tex(calib_key, facing):
    for r in RACES:
        if r[0] == calib_key:
            p = find_dir_tex(r[2], facing)
            if p and os.path.isfile(p):
                return p
    return None


def prep_layer(sa_tex_path, body_tex_path, facing, out_size):
    sa_img = Image.open(sa_tex_path).convert("RGBA")
    sa_arr = np.array(sa_img, dtype=np.float32)
    H, W, _ = sa_arr.shape

    # Crop around chest/upper torso (centered on SA breast bbox + generous margin)
    ys, xs = np.where(sa_arr[:, :, 3] > 20)
    if len(xs) > 0:
        cx = 0.5 * (xs.min() + xs.max()) / W
        cy = 1.0 - 0.5 * (ys.min() + ys.max()) / H
        span = max(0.38, max((xs.max() - xs.min()) / W, (ys.max() - ys.min()) / H) * 2.2)
    else:
        cx, cy, span = 0.5, 0.5, 0.45
    u0, u1 = max(0.0, cx - span * 0.5), min(1.0, cx + span * 0.5)
    v0, v1 = max(0.0, cy - span * 0.5), min(1.0, cy + span * 0.5)

    u = np.linspace(u0, u1, out_size, endpoint=False) + 0.5 * (u1 - u0) / out_size
    v = np.linspace(v1, v0, out_size, endpoint=False) - 0.5 * (v1 - v0) / out_size
    uu, vv = np.meshgrid(u, v)

    # Sample static base body (un-deformed! proves zero base-body ghosting)
    if body_tex_path and os.path.isfile(body_tex_path):
        b_arr = np.array(Image.open(body_tex_path).convert("RGBA"), dtype=np.float32)
        bH, bW, _ = b_arr.shape
        body_crop = bilinear_sample(b_arr, uu * bW - 0.5, (1.0 - vv) * bH - 0.5)
    else:
        body_crop = np.zeros((out_size, out_size, 4), dtype=np.uint8)

    if facing == "south":
        wRR, wRT = eval_south_half(SA_SPEC, uu, vv)
        wLR, wLT = eval_south_half(SA_SPEC, 1.0 - uu, vv)
        cleav = 0.38 + 0.62 * smootherstep(0.002, 0.024, np.abs(uu - 0.5))
    else:
        sR, sT = eval_side_profile(SA_SPEC, uu, vv)
        wRR, wRT = sR * 0.82, sT * 0.82
        wLR, wLT = sR * 0.18, sT * 0.18
        cleav = np.ones_like(uu)

    tot = wLR + wLT + wRR + wRT
    sc = np.where(tot > 1.0, 1.0 / np.maximum(tot, 1e-6), 1.0)
    return {
        "sa_arr": sa_arr, "W": W, "H": H, "uu": uu, "vv": vv,
        "wLR": wLR * sc, "wLT": wLT * sc, "wRR": wRR * sc, "wRT": wRT * sc,
        "cleav": cleav, "body_crop": body_crop, "facing": facing,
    }


def render_sa_cell(data, phase):
    # Exact v1.3 SA0 pure world-space matrix translation (zero mesh distortion, zero tearing, zero depth shift)
    a = 1.00 * 0.0125 * 1.15
    ly_r = math.sin(phase) * a * 0.65
    ly_t = math.sin(phase - 0.55) * a * 1.05
    lx_r = math.cos(phase * 0.5) * a * 0.28
    lx_t = math.cos(phase * 0.5 - 0.45) * a * 0.45

    ry_r = math.sin(phase + 0.22) * a * 0.65
    ry_t = math.sin(phase + 0.22 - 0.55) * a * 1.05
    rx_r = math.cos(phase * 0.5 + 0.20) * a * 0.28
    rx_t = math.cos(phase * 0.5 + 0.20 - 0.45) * a * 0.45

    # Unified world-space translation identical to HarmonyPatch_EarTailRenderTree v1.3
    du = 0.175 * (lx_r + rx_r) + 0.325 * (lx_t + rx_t)
    dv = 0.175 * (ly_r + ry_r) + 0.325 * (ly_t + ry_t)

    src_u = data["uu"] - du
    src_v = data["vv"] - dv
    sa_def = bilinear_sample(data["sa_arr"], src_u * data["W"] - 0.5, (1.0 - src_v) * data["H"] - 0.5)

    # Alpha-composite translated SA breast over static base body on dark slate bg
    bg = np.full((sa_def.shape[0], sa_def.shape[1], 3), (46, 50, 58), dtype=np.float32)
    b = data["body_crop"].astype(np.float32)
    ba = b[:, :, 3:4] / 255.0
    comp = b[:, :, :3] * ba + bg * (1.0 - ba)
    s = sa_def.astype(np.float32)
    sa_a = s[:, :, 3:4] / 255.0
    comp = s[:, :, :3] * sa_a + comp * (1.0 - sa_a)
    return Image.fromarray(np.clip(comp, 0, 255).astype(np.uint8), mode="RGB")


def main():
    os.makedirs(TMP_DIR, exist_ok=True)
    for fn in os.listdir(TMP_DIR):
        if fn.endswith(".png"):
            os.remove(os.path.join(TMP_DIR, fn))

    CW, CH = 640, 360
    TOP_H = 38
    BOT_H = 26
    CELL_W = 204
    CELL_H = 138
    SUB = 98  # 98x98 South + 98x98 East side by side inside each 204x138 card

    panels = []
    for label, sa_rel, ckey in TARGETS:
        sa_s = os.path.join(SA_ROOT, sa_rel + "_south.png")
        sa_e = os.path.join(SA_ROOT, sa_rel + "_east.png")
        b_s = find_body_tex(ckey, "south")
        b_e = find_body_tex(ckey, "east")
        panels.append((label, prep_layer(sa_s, b_s, "south", SUB), prep_layer(sa_e, b_e, "east", SUB)))

    font_hdr = ImageFont.truetype(FONT_HDR, 16)
    font_lbl = ImageFont.truetype(FONT_LBL, 12)
    font_ftr = ImageFont.truetype(FONT_LBL, 11)

    n_frames = 20
    for fi in range(n_frames):
        phase = 2.0 * math.pi * fi / n_frames
        canvas = Image.new("RGB", (CW, CH), (38, 42, 50))
        d = ImageDraw.Draw(canvas)

        # Header
        d.rectangle([0, 0, CW - 1, TOP_H - 1], fill=(28, 32, 40))
        d.line([(0, TOP_H - 1), (CW, TOP_H - 1)], fill=(92, 104, 122), width=2)
        hdr = "SIZED APPAREL (SA0) v1.3  •  MATRIX-LOCKED LAYER PHYSICS"
        hb = d.textbbox((0, 0), hdr, font=font_hdr)
        d.text(((CW - (hb[2] - hb[0])) // 2, (TOP_H - (hb[3] - hb[1])) // 2 - hb[1]), hdr, font=font_hdr, fill=(232, 238, 246))

        # 2x3 Grid
        gap_x = (CW - CELL_W * 3) // 4
        gap_y = (CH - TOP_H - BOT_H - CELL_H * 2) // 3
        for idx, (label, d_s, d_e) in enumerate(panels):
            row, col = idx // 3, idx % 3
            x0 = gap_x + col * (CELL_W + gap_x)
            y0 = TOP_H + gap_y + row * (CELL_H + gap_y)
            d.rectangle([x0, y0, x0 + CELL_W - 1, y0 + CELL_H - 1], fill=(46, 50, 58), outline=(74, 82, 96), width=1)
            img_s = render_sa_cell(d_s, phase)
            img_e = render_sa_cell(d_e, phase)
            canvas.paste(img_s, (x0 + 3, y0 + 24))
            canvas.paste(img_e, (x0 + 3 + SUB + 2, y0 + 24))
            # Card title bar
            d.rectangle([x0 + 1, y0 + 1, x0 + CELL_W - 2, y0 + 21], fill=(32, 36, 44))
            lb = d.textbbox((0, 0), label, font=font_lbl)
            d.text((x0 + (CELL_W - (lb[2] - lb[0])) // 2, y0 + 4 - lb[1]), label, font=font_lbl, fill=(224, 230, 240))

        # Footer
        d.rectangle([0, CH - BOT_H, CW - 1, CH - 1], fill=(28, 32, 40))
        d.line([(0, CH - BOT_H), (CW, CH - BOT_H)], fill=(92, 104, 122), width=2)
        ftr = "BASE BODY LOCKED (NO DOUBLE-CHEST)  •  AUTO CUP-SIZE SCALING  •  ALL SA0 RACES SUPPORTED"
        fb = d.textbbox((0, 0), ftr, font=font_ftr)
        d.text(((CW - (fb[2] - fb[0])) // 2, CH - BOT_H + (BOT_H - (fb[3] - fb[1])) // 2 - fb[1]), ftr, font=font_ftr, fill=(176, 186, 202))

        canvas.save(os.path.join(TMP_DIR, f"f_{fi:03d}.png"))

    pal = os.path.join(TMP_DIR, "_pal.png")
    subprocess.run([
        "ffmpeg", "-y", "-framerate", "12",
        "-i", os.path.join(TMP_DIR, "f_%03d.png"),
        "-vf", "palettegen=max_colors=128:stats_mode=diff",
        pal
    ], check=True, stdout=subprocess.DEVNULL, stderr=subprocess.DEVNULL)
    subprocess.run([
        "ffmpeg", "-y", "-framerate", "12",
        "-i", os.path.join(TMP_DIR, "f_%03d.png"),
        "-i", pal,
        "-lavfi", "paletteuse=dither=bayer:bayer_scale=5:diff_mode=rectangle",
        OUT_GIF
    ], check=True, stdout=subprocess.DEVNULL, stderr=subprocess.DEVNULL)

    sz = os.path.getsize(OUT_GIF)
    print(f"SAVED {OUT_GIF}: {CW}x{CH} (16:9), {sz/1024:.1f} KB")
    shutil.rmtree(TMP_DIR, ignore_errors=True)


if __name__ == "__main__":
    main()
