import os
import sys
import re
import math
import shutil
import subprocess
import xml.etree.ElementTree as ET
import numpy as np
from PIL import Image, ImageDraw, ImageFont

sys.path.insert(0, r"D:\rimmod\Bodyphysics\_calib_tools")
from calib_engine import RACES, find_dir_tex, eval_south_half, eval_side_profile, smootherstep

SA_ROOT = r"D:\rimmod\Bodyphysics\_sa0_mods"
OUT_DIR = r"D:\rimmod\Bodyphysics\SA0_Preview_GIFs"
TMP_DIR = r"D:\rimmod\Bodyphysics\_calib_tools\_tmp_all_sa0"

FONT_HDR = r"C:\Windows\Fonts\seguibl.ttf"
FONT_LBL = r"C:\Windows\Fonts\segoeuib.ttf"

# Exact ChestBand.SizedApparelIsolated spec from MihoBreastTopology.cs (v1.3.1 elastic soft-body!)
SA_ELASTIC_SPEC = {
    "southVBot": 0.200, "southVCenter": 0.400, "southVTop": 0.625,
    "southUOuter": 0.240, "southUCenter": 0.420, "southUInner": 0.510,
    "sideWallU": 0.500, "sideTipU": 0.730, "sideVBot": 0.200, "sideUnderbustDrop": 0.045, "sideVTop": 0.625,
    "pivotSouthU": 0.440, "pivotSouthV": 0.575, "pivotSideU": 0.500, "pivotSideV": 0.575,
    "sideBellyPush": 0.035,
}

# Only races with REAL matching body textures on disk (zero mismatched bodies!)
BODY_MAP = {
    "Alien_Miho": "MihoBalanced",
    "Milira_Race": "MiliraNatural",
    "Kurin_Race": "KurinBalanced",
    "Yuran_Race": "YuranCompact",
    "Yuran_Race_Miko_BlackSnake": "YuranCompact",
    "Dragonian_Race": "DragonianLow",
    "Wolfein_Race": "WolfeinPetite",
    "Maru": "MaruPetite",
    "Mincho_ThingDef": "MinchoLarge",
    "Alien_Cinder": "CinderFull",
    "Alien_Epona": "EponaNatural",
    "Alien_Moyo": "MoyoBalanced",
    "Alien_RedMoyo": "MoyoBalanced",
}

DIRECT_BODY_PREFIX = {
    "Human": r"D:\rimmod\Bodyphysics\_sa0_mods\A_SizedApparel HC（NEBULA体型混合版）\Textures\Things\Pawn\Humanlike\Bodies\Naked_Female",
    "Ratkin": r"D:\Steam\steamapps\workshop\content\294100\1578693166\Contents\Textures\Things\Ratkin\Body\Thin\Naked_Thin",
    "Rabbie": r"D:\Steam\steamapps\workshop\content\294100\1837246563\Textures\Rabbielike\Bodies\Naked_Female",
    "Axolotl": r"D:\Steam\steamapps\workshop\content\294100\3292351432\Textures\Axolotl_bodies\bodies\Naked_Thin",
    "Alien_Koelime": r"D:\Steam\steamapps\workshop\content\294100\3586338158\Textures\Koelime\Bodys\Koelime_Body",
    "MNRace": r"D:\Steam\steamapps\workshop\content\294100\3742031864\Common\Textures\Things\Races\Monolyn\Bodies\Naked_Thin",
}

DISPLAY_NAMES = {
    "Human": "Human (SA0)",
    "Ratkin": "Ratkin (SA0)",
    "Alien_Miho": "Miho (SA0)",
    "Milira_Race": "Milira (SA0)",
    "Kurin_Race": "Kurin (SA0)",
    "Yuran_Race": "Yuran (SA0)",
    "Dragonian_Race": "Dragonian (SA0)",
    "Wolfein_Race": "Wolfein (SA0)",
    "Maru": "Maru (SA0)",
    "Mincho_ThingDef": "Mincho (SA0)",
    "Alien_Cinder": "Cinder (SA0)",
    "Alien_Epona": "Epona (SA0)",
    "Alien_Moyo": "Moyo (SA0)",
    "Alien_RedMoyo": "RedMoyo (SA0)",
    "Rabbie": "Rabbie (SA0)",
    "Axolotl": "MoeLotl (SA0)",
    "Alien_Koelime": "Koelime (SA0)",
    "MNRace": "Monolyn (SA0)",
}


def parse_vec3(s):
    if not s:
        return (0.0, 0.0, 0.0)
    nums = re.findall(r"[-+]?\d*\.?\d+", s)
    if len(nums) >= 3:
        return (float(nums[0]), float(nums[1]), float(nums[2]))
    return (0.0, 0.0, 0.0)


def discover_skeleton_offsets():
    """Parse SA0 SkeletonDef XMLs to get exact Breasts bone InitialPosition (south/east) per race."""
    offsets = {}  # race_def -> {"south": (x,y,z), "east": (x,y,z)}
    for dp, _, fs in os.walk(SA_ROOT):
        for f in fs:
            if not f.endswith(".xml") or "skeleton" not in (dp + f).lower():
                continue
            try:
                tree = ET.parse(os.path.join(dp, f))
                root = tree.getroot()
                for sd in root.findall(".//SizedApparel.SkeletonDef"):
                    dn = (sd.findtext("defName") or "").strip()
                    if not dn:
                        continue
                    best = None
                    for sk in sd.findall(".//skeletons/li"):
                        bt = (sk.findtext("bodyType") or "").strip().lower()
                        if bt in ("female", "thin", ""):
                            for b in sk.findall(".//Bones/li"):
                                if (b.findtext("name") or "").strip().lower() == "breasts":
                                    s_pos = parse_vec3(b.findtext("south/InitialPosition"))
                                    e_pos = parse_vec3(b.findtext("east/InitialPosition"))
                                    cand = {"south": s_pos, "east": e_pos}
                                    if bt == "female" or best is None:
                                        best = cand
                    if best is not None and dn not in offsets:
                        offsets[dn] = best
            except Exception:
                pass
    return offsets


def discover_sa0_breasts():
    found = {}
    for dp, _, fs in os.walk(SA_ROOT):
        if "breasts" not in dp.lower() or "nipple" in dp.lower() or "overlay" in dp.lower():
            continue
        souths = [f for f in fs if f.lower().endswith("_south.png") and "nipple" not in f.lower() and "overlay" not in f.lower() and "child" not in f.lower()]
        if not souths:
            continue
        pick = None
        for pref in ["_female_4_south.png", "_4_south.png", "_thin_4_south.png", "_female_3_south.png", "_3_south.png", "_5_south.png"]:
            for f in sorted(souths):
                if f.lower().endswith(pref):
                    pick = f
                    break
            if pick:
                break
        if not pick:
            pick = sorted(souths)[0]
        east = re.sub(r"_south\.png$", "_east.png", pick, flags=re.I)
        if not os.path.isfile(os.path.join(dp, east)):
            continue
        parts = dp.replace("\\", "/").split("/")
        race_key = parts[-2] if parts[-1].lower() == "breasts" else parts[-1]
        if race_key.lower() in ("female", "thin", "hulk", "fat", "average", "bodyparts"):
            race_key = parts[-3]
        if race_key not in found:
            found[race_key] = (os.path.join(dp, pick), os.path.join(dp, east))
    return found


def find_body_tex(race_key, facing):
    ckey = BODY_MAP.get(race_key)
    if ckey and ckey in RACES:
        p = find_dir_tex(RACES[ckey]["body"], facing)
        if p and os.path.isfile(p):
            return p
    dp = DIRECT_BODY_PREFIX.get(race_key)
    if dp:
        cand = f"{dp}_{facing}.png"
        if os.path.isfile(cand):
            return cand
        cand2 = cand.replace("Naked_Female", "Naked_Thin")
        if os.path.isfile(cand2):
            return cand2
    return None


def bilinear_sample(img_arr, x, y):
    H, W, _ = img_arr.shape
    x0 = np.floor(x).astype(np.int32)
    y0 = np.floor(y).astype(np.int32)
    x1, y1 = x0 + 1, y0 + 1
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


def eval_sa_elastic_weights(uu, vv, facing):
    """Exact elastic root-anchored soft-body weights matching MihoBreastTopology.cs v1.3.1."""
    if facing == "south":
        wRR, wRT = eval_south_half(SA_ELASTIC_SPEC, uu, vv)
        wLR, wLT = eval_south_half(SA_ELASTIC_SPEC, 1.0 - uu, vv)
        cleav = 0.42 + 0.58 * smootherstep(0.002, 0.024, np.abs(uu - 0.5))
    else:
        sR, sT = eval_side_profile(SA_ELASTIC_SPEC, uu, vv)
        wRR, wRT = sR * 0.82, sT * 0.82
        wLR, wLT = sR * 0.18, sT * 0.18
        cleav = np.ones_like(uu)
    tot = wLR + wLT + wRR + wRT
    sc = np.where(tot > 1.0, 1.0 / np.maximum(tot, 1e-6), 1.0)
    return wLR * sc, wLT * sc, wRR * sc, wRT * sc, cleav


def prep_layer(sa_tex_path, body_tex_path, facing, bone_xyz, out_size):
    sa_arr = np.array(Image.open(sa_tex_path).convert("RGBA"), dtype=np.float32)
    b_arr = np.array(Image.open(body_tex_path).convert("RGBA"), dtype=np.float32)
    H, W, _ = sa_arr.shape
    bH, bW, _ = b_arr.shape

    # Bone offset in RimWorld world units -> UV units (1 body plane = 1.5 world units)
    off_u = bone_xyz[0] / 1.5
    off_v = bone_xyz[2] / 1.5

    # Frame full body cleanly
    bys, bxs = np.where(b_arr[:, :, 3] > 20)
    if len(bxs) > 0:
        cx = 0.5 * (bxs.min() + bxs.max()) / bW
        cy = 1.0 - 0.5 * (bys.min() + bys.max()) / bH
        span = max(0.56, max((bxs.max() - bxs.min()) / bW, (bys.max() - bys.min()) / bH) * 1.15)
    else:
        cx, cy, span = 0.5, 0.45, 0.70

    span = min(1.0, span)
    u0 = max(0.0, min(1.0 - span, cx - span * 0.5))
    u1 = u0 + span
    v0 = max(0.0, min(1.0 - span, cy - span * 0.5))
    v1 = v0 + span

    u = np.linspace(u0, u1, out_size, endpoint=False) + 0.5 * (u1 - u0) / out_size
    v = np.linspace(v1, v0, out_size, endpoint=False) - 0.5 * (v1 - v0) / out_size
    uu, vv = np.meshgrid(u, v)

    body_crop = bilinear_sample(b_arr, uu * bW - 0.5, (1.0 - vv) * bH - 0.5)
    # SA texture UV shifted by SkeletonDef bone InitialPosition
    sa_u = uu - off_u
    sa_v = vv - off_v
    wLR, wLT, wRR, wRT, cleav = eval_sa_elastic_weights(sa_u, sa_v, facing)
    return {
        "sa_arr": sa_arr, "W": W, "H": H,
        "sa_u": sa_u, "sa_v": sa_v,
        "wLR": wLR, "wLT": wLT, "wRR": wRR, "wRT": wRT, "cleav": cleav,
        "body_crop": body_crop,
    }


def render_sa_elastic_cell(data, phase):
    # Elastic root-anchored soft-body bounce (exact match to non-SA0 MihoBreastTopology!)
    a = 1.00 * 0.0125 * 1.20
    ly_r = math.sin(phase) * a * 0.65
    ly_t = math.sin(phase - 0.55) * a * 1.05
    lx_r = math.cos(phase * 0.5) * a * 0.28
    lx_t = math.cos(phase * 0.5 - 0.45) * a * 0.45
    ry_r = math.sin(phase + 0.22) * a * 0.65
    ry_t = math.sin(phase + 0.22 - 0.55) * a * 1.05
    rx_r = math.cos(phase * 0.5 + 0.20) * a * 0.28
    rx_t = math.cos(phase * 0.5 + 0.20 - 0.45) * a * 0.45

    du = (data["wLR"] * lx_r + data["wLT"] * lx_t + data["wRR"] * rx_r + data["wRT"] * rx_t) * data["cleav"]
    dv = (data["wLR"] * ly_r + data["wLT"] * ly_t + data["wRR"] * ry_r + data["wRT"] * ry_t)

    sa_def = bilinear_sample(
        data["sa_arr"],
        (data["sa_u"] - du) * data["W"] - 0.5,
        (1.0 - (data["sa_v"] - dv)) * data["H"] - 0.5,
    )

    bg = np.full((sa_def.shape[0], sa_def.shape[1], 3), (46, 50, 58), dtype=np.float32)
    b = data["body_crop"].astype(np.float32)
    ba = b[:, :, 3:4] / 255.0
    comp = b[:, :, :3] * ba + bg * (1.0 - ba)
    s = sa_def.astype(np.float32)
    sa_a = s[:, :, 3:4] / 255.0
    comp = s[:, :, :3] * sa_a + comp * (1.0 - sa_a)
    return Image.fromarray(np.clip(comp, 0, 255).astype(np.uint8), mode="RGB")


def main():
    os.makedirs(OUT_DIR, exist_ok=True)
    # Remove old parts 4..6 that used mismatched generic bodies
    for old_f in os.listdir(OUT_DIR):
        if old_f.endswith(".gif"):
            os.remove(os.path.join(OUT_DIR, old_f))
    shutil.rmtree(TMP_DIR, ignore_errors=True)
    os.makedirs(TMP_DIR, exist_ok=True)

    discovered = discover_sa0_breasts()
    skels = discover_skeleton_offsets()

    valid = []
    for rk in DISPLAY_NAMES.keys():
        if rk not in discovered:
            continue
        b_s = find_body_tex(rk, "south")
        b_e = find_body_tex(rk, "east")
        if not (b_s and b_e):
            continue
        valid.append((rk, discovered[rk], (b_s, b_e), skels.get(rk, {"south": (0, 0, 0), "east": (0, 0, 0)})))

    print(f"Matched {len(valid)} SA0 races with exact real bodies + SkeletonDef bone offsets.")

    CW, CH = 640, 360
    TOP_H, BOT_H = 38, 26
    CELL_W, CELL_H, SUB = 204, 138, 98
    font_hdr = ImageFont.truetype(FONT_HDR, 16)
    font_lbl = ImageFont.truetype(FONT_LBL, 12)
    font_ftr = ImageFont.truetype(FONT_LBL, 11)

    chunks = [valid[i:i + 6] for i in range(0, len(valid), 6)]
    for part_idx, chunk in enumerate(chunks, 1):
        fdir = os.path.join(TMP_DIR, f"part{part_idx}")
        os.makedirs(fdir, exist_ok=True)
        panels = []
        for rk, (sa_s, sa_e), (b_s, b_e), sk in chunk:
            panels.append((
                DISPLAY_NAMES[rk],
                prep_layer(sa_s, b_s, "south", sk["south"], SUB),
                prep_layer(sa_e, b_e, "east", sk["east"], SUB),
            ))

        for fi in range(20):
            phase = 2.0 * math.pi * fi / 20
            canvas = Image.new("RGB", (CW, CH), (38, 42, 50))
            d = ImageDraw.Draw(canvas)
            d.rectangle([0, 0, CW - 1, TOP_H - 1], fill=(28, 32, 40))
            d.line([(0, TOP_H - 1), (CW, TOP_H - 1)], fill=(92, 104, 122), width=2)
            hdr = f"SIZED APPAREL (SA0) ELASTIC PHYSICS  •  PART {part_idx} / {len(chunks)}"
            hb = d.textbbox((0, 0), hdr, font=font_hdr)
            d.text(((CW - (hb[2] - hb[0])) // 2, (TOP_H - (hb[3] - hb[1])) // 2 - hb[1]), hdr, font=font_hdr, fill=(232, 238, 246))

            gap_x = (CW - CELL_W * 3) // 4
            gap_y = (CH - TOP_H - BOT_H - CELL_H * 2) // 3
            for idx, (label, d_s, d_e) in enumerate(panels):
                row, col = idx // 3, idx % 3
                x0 = gap_x + col * (CELL_W + gap_x)
                y0 = TOP_H + gap_y + row * (CELL_H + gap_y)
                d.rectangle([x0, y0, x0 + CELL_W - 1, y0 + CELL_H - 1], fill=(46, 50, 58), outline=(74, 82, 96), width=1)
                canvas.paste(render_sa_elastic_cell(d_s, phase), (x0 + 3, y0 + 24))
                canvas.paste(render_sa_elastic_cell(d_e, phase), (x0 + 3 + SUB + 2, y0 + 24))
                d.rectangle([x0 + 1, y0 + 1, x0 + CELL_W - 2, y0 + 21], fill=(32, 36, 44))
                lb = d.textbbox((0, 0), label, font=font_lbl)
                d.text((x0 + (CELL_W - (lb[2] - lb[0])) // 2, y0 + 4 - lb[1]), label, font=font_lbl, fill=(224, 230, 240))

            d.rectangle([0, CH - BOT_H, CW - 1, CH - 1], fill=(28, 32, 40))
            d.line([(0, CH - BOT_H), (CW, CH - BOT_H)], fill=(92, 104, 122), width=2)
            ftr = "ROOT-ANCHORED ELASTIC SOFT-BODY  •  FLAT Y=0 (NO DEPTH CLIP)  •  UNIFIED SA0 SPACE"
            fb = d.textbbox((0, 0), ftr, font=font_ftr)
            d.text(((CW - (fb[2] - fb[0])) // 2, CH - BOT_H + (BOT_H - (fb[3] - fb[1])) // 2 - fb[1]), ftr, font=font_ftr, fill=(176, 186, 202))
            canvas.save(os.path.join(fdir, f"f_{fi:03d}.png"))

        out_gif = os.path.join(OUT_DIR, f"SA0_Showcase_Part{part_idx}.gif")
        pal = os.path.join(fdir, "_pal.png")
        subprocess.run(["ffmpeg", "-y", "-framerate", "12", "-i", os.path.join(fdir, "f_%03d.png"), "-vf", "palettegen=max_colors=128:stats_mode=diff", pal], check=True, stdout=subprocess.DEVNULL, stderr=subprocess.DEVNULL)
        subprocess.run(["ffmpeg", "-y", "-framerate", "12", "-i", os.path.join(fdir, "f_%03d.png"), "-i", pal, "-lavfi", "paletteuse=dither=bayer:bayer_scale=5:diff_mode=rectangle", out_gif], check=True, stdout=subprocess.DEVNULL, stderr=subprocess.DEVNULL)
        print(f"SAVED {out_gif}: {os.path.getsize(out_gif)/1024:.1f} KB | races={[DISPLAY_NAMES[r[0]] for r in chunk]}")

    shutil.rmtree(TMP_DIR, ignore_errors=True)
    print("ALL_DONE")


if __name__ == "__main__":
    main()
