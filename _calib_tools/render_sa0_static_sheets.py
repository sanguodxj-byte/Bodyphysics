"""
Static Manual-Calibration Sheet Renderer for SA0 (SizedApparel) Races.
Strictly visual — ZERO auto-extraction (per AGENTS.md Rule 1).
Outputs 3-cup (C2 / C4 / C6) x 3-view (South / East / North) static calibration PNGs
with UV coordinate grid + current SizedApparelRaces.xml chestEnvelope wireframe overlay.
"""
import os
import sys
import xml.etree.ElementTree as ET
import numpy as np
from PIL import Image, ImageDraw, ImageFont

sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
import build_gifs as bg

OUT_DIR = os.path.join(os.path.dirname(os.path.abspath(__file__)), "_sa0_static_sheets")
SA0_XML = r"D:\rimmod\Bodyphysics\Defs\BodyPhysicsPatchDefs\SizedApparelRaces.xml"
CUPS = (2, 4, 6)
U_MIN, U_MAX = 0.20, 0.80
V_MIN, V_MAX = 0.18, 0.78
CELL_PX = 360
PAD_L, PAD_T = 44, 52
FONT_PATH = r"C:\Windows\Fonts\consola.ttf"


def load_xml_envelopes():
    """Load current chestEnvelope specs from SizedApparelRaces.xml keyed by presetBand -> list of (minCup, maxCup, env)."""
    envs = {}
    rt = ET.parse(SA0_XML).getroot()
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
        env = {
            "southVBot": f("southVBot"),
            "southVCenter": f("southVCenter"),
            "southVTop": f("southVTop"),
            "southUOuter": f("southUOuter"),
            "southUCenter": f("southUCenter"),
            "southUInner": f("southUInner"),
            "sideWallU": f("sideWallU"),
            "sideTipU": f("sideTipU"),
            "sideVBot": f("sideVBot"),
            "sideUnderbustDrop": f("sideUnderbustDrop"),
            "sideVTop": f("sideVTop"),
            "sideBellyPush": f("sideBellyPush", 0.044),
            "pivotSouthU": f("pivotSouthU"),
            "pivotSouthV": f("pivotSouthV"),
            "pivotSideU": f("pivotSideU"),
            "pivotSideV": f("pivotSideV"),
            "hasNorthSilhouette": (ce.findtext("hasNorthSilhouette") or "").strip().lower() == "true",
        }
        envs.setdefault(pb, []).append((min_c, max_c, env))
    return envs


def resolve_env_for_cup(envs, band, cup):
    tiers = envs.get(band) or []
    # Prefer cup-specific tier
    for lo, hi, env in tiers:
        if lo >= 0 or hi >= 0:
            if (lo < 0 or cup >= lo) and (hi < 0 or cup <= hi):
                return env
    # Fallback to unconstrained tier
    for lo, hi, env in tiers:
        if lo < 0 and hi < 0:
            return env
    return tiers[0][2] if tiers else None


def uv_to_px(u, v):
    x = (u - U_MIN) / (U_MAX - U_MIN) * CELL_PX
    y = (V_MAX - v) / (V_MAX - V_MIN) * CELL_PX
    return x, y


def render_torso_view(rgba, facing, env, font_sm):
    # Resample Body-UV RGBA onto zoomed torso window [U_MIN..U_MAX] x [V_MIN..V_MAX]
    H, W, _ = rgba.shape
    u_lin = np.linspace(U_MIN, U_MAX, CELL_PX, endpoint=False) + 0.5 * (U_MAX - U_MIN) / CELL_PX
    v_lin = np.linspace(V_MAX, V_MIN, CELL_PX, endpoint=False) - 0.5 * (V_MAX - V_MIN) / CELL_PX
    uu, vv = np.meshgrid(u_lin, v_lin)
    samp = bg.bilinear_sample(rgba, uu * W - 0.5, (1.0 - vv) * H - 0.5).astype(np.float32)
    bg_rgb = np.array([45.0, 49.0, 57.0], dtype=np.float32)
    a = samp[..., 3:4] / 255.0
    rgb = np.clip(samp[..., :3] * a + bg_rgb * (1.0 - a), 0, 255).astype(np.uint8)
    im = Image.fromarray(rgb, "RGB")
    dr = ImageDraw.Draw(im)

    # 0.05 UV grid
    for step in range(4, 17):
        val = step * 0.05
        if U_MIN < val < U_MAX:
            x, _ = uv_to_px(val, V_MIN)
            col = (80, 86, 98) if abs(val - 0.50) < 1e-4 else (60, 65, 76)
            dr.line([(x, 0), (x, CELL_PX)], fill=col, width=1)
            dr.text((x + 2, CELL_PX - 13), f"{val:.2f}", fill=(165, 172, 188), font=font_sm)
        if V_MIN < val < V_MAX:
            _, y = uv_to_px(U_MIN, val)
            col = (80, 86, 98) if abs(val - 0.50) < 1e-4 else (60, 65, 76)
            dr.line([(0, y), (CELL_PX, y)], fill=col, width=1)
            dr.text((2, y + 1), f"{val:.2f}", fill=(165, 172, 188), font=font_sm)

    if env is not None:
        if facing == "south":
            # Left breast box (uOuter..uInner) + mirrored right breast box
            x0, y0 = uv_to_px(env["southUOuter"], env["southVTop"])
            x1, y1 = uv_to_px(env["southUInner"], env["southVBot"])
            dr.rectangle([x0, y0, x1, y1], outline=(0, 235, 255), width=2)
            rx0, ry0 = uv_to_px(1.0 - env["southUInner"], env["southVTop"])
            rx1, ry1 = uv_to_px(1.0 - env["southUOuter"], env["southVBot"])
            dr.rectangle([rx0, ry0, rx1, ry1], outline=(0, 235, 255), width=2)
            # Center horizontal line
            _, yc = uv_to_px(0.5, env["southVCenter"])
            dr.line([(x0, yc), (rx1, yc)], fill=(255, 220, 60), width=1)
            # Pivot crosshairs
            for pu in (env["pivotSouthU"], 1.0 - env["pivotSouthU"]):
                px, py = uv_to_px(pu, env["pivotSouthV"])
                dr.line([(px - 6, py), (px + 6, py)], fill=(255, 70, 70), width=2)
                dr.line([(px, py - 6), (px, py + 6)], fill=(255, 70, 70), width=2)
        elif facing == "east":
            x0, y0 = uv_to_px(env["sideWallU"], env["sideVTop"])
            x1, y1 = uv_to_px(env["sideTipU"], env["sideVBot"])
            dr.rectangle([x0, y0, x1, y1], outline=(0, 235, 255), width=2)
            # Underbust drop line
            _, yu = uv_to_px(env["sideWallU"], env["sideVBot"] - env["sideUnderbustDrop"])
            dr.line([(x0, yu), (x1, yu)], fill=(255, 200, 50), width=1)
            # Pivot crosshair
            px, py = uv_to_px(env["pivotSideU"], env["pivotSideV"])
            dr.line([(px - 6, py), (px + 6, py)], fill=(255, 70, 70), width=2)
            dr.line([(px, py - 6), (px, py + 6)], fill=(255, 70, 70), width=2)
        elif facing == "north" and env.get("hasNorthSilhouette"):
            x0, y0 = uv_to_px(env["southUOuter"], env["southVTop"])
            x1, y1 = uv_to_px(env["southUInner"], env["southVBot"])
            dr.rectangle([x0, y0, x1, y1], outline=(0, 235, 255), width=1)
            rx0, ry0 = uv_to_px(1.0 - env["southUInner"], env["southVTop"])
            rx1, ry1 = uv_to_px(1.0 - env["southUOuter"], env["southVBot"])
            dr.rectangle([rx0, ry0, rx1, ry1], outline=(0, 235, 255), width=1)

    return im


def main():
    os.makedirs(OUT_DIR, exist_ok=True)
    font_hdr = ImageFont.truetype(FONT_PATH, 16)
    font_sm = ImageFont.truetype(FONT_PATH, 11)
    skels = bg._discover_sa0_skeletons()
    envs = load_xml_envelopes()

    # Deduplicate (key, race_key, body_type) preserving SA0_PANEL_SPECS order
    seen = set()
    entries = []
    for key, race_key, bt, _cup, _lbl in bg.SA0_PANEL_SPECS:
        if (key, race_key, bt) not in seen:
            seen.add((key, race_key, bt))
            entries.append((key, race_key, bt))

    print(f"Rendering static 3-cup x 3-view calibration sheets for {len(entries)} SA0 (race, bodyType) entries...")
    for key, race_key, bt in entries:
        body_pref = bg.SA0_BODY_PREFIX.get(key)
        if not body_pref:
            print(f"  [SKIP] no body_pref for {key}")
            continue
        band = bg.SA0_BAND_MAP.get(key, "")
        cds = bg.SA0_HAR_GEOM.get(race_key, (1.0,))[0]
        world_body = 1.5 * cds
        sk = skels.get((race_key, bt.lower())) or skels.get((race_key, "")) or {"south": (0, 0, 0), "east": (0, 0, 0)}

        body_imgs = {}
        for f in ("south", "east", "north"):
            p = f"{body_pref}_{f}.png"
            if os.path.isfile(p):
                body_imgs[f] = np.array(Image.open(p).convert("RGBA"), dtype=np.float32)

        sheet_w = PAD_L + 3 * CELL_PX + 16
        sheet_h = PAD_T + len(CUPS) * (CELL_PX + 24) + 12
        sheet = Image.new("RGB", (sheet_w, sheet_h), (30, 33, 40))
        dr = ImageDraw.Draw(sheet)
        hdr = f"{key} ({race_key} / {bt}) | Band={band} | cds={cds:.2f} | Skel S={tuple(round(v,3) for v in sk['south'])} E={tuple(round(v,3) for v in sk['east'])}"
        dr.text((12, 10), hdr, fill=(240, 244, 252), font=font_hdr)
        for ci, fname in enumerate(("SOUTH", "EAST", "NORTH")):
            dr.text((PAD_L + ci * CELL_PX + CELL_PX // 2 - 24, 34), fname, fill=(190, 200, 220), font=font_sm)

        for ri, cup in enumerate(CUPS):
            env = resolve_env_for_cup(envs, band, cup)
            bs, be = bg._discover_sa0_breasts(race_key, bt, cup)
            y_row = PAD_T + ri * (CELL_PX + 24)
            cup_lbl = f"C{cup} ({os.path.basename(bs) if bs else 'MISSING'})"
            dr.text((12, y_row + 2), cup_lbl, fill=(255, 225, 130), font=font_sm)

            sa_s = np.array(Image.open(bs).convert("RGBA"), dtype=np.float32) if bs else None
            sa_e = np.array(Image.open(be).convert("RGBA"), dtype=np.float32) if be else None

            for ci, f in enumerate(("south", "east", "north")):
                b_arr = body_imgs.get(f)
                if b_arr is None:
                    continue
                if f == "south" and sa_s is not None:
                    merged = bg._merge_body_and_sa0(b_arr, sa_s, sk["south"], world_body)
                elif f == "east" and sa_e is not None:
                    merged = bg._merge_body_and_sa0(b_arr, sa_e, sk["east"], world_body)
                else:
                    merged = b_arr
                cell = render_torso_view(merged, f, env, font_sm)
                sheet.paste(cell, (PAD_L + ci * CELL_PX, y_row + 18))

        out_p = os.path.join(OUT_DIR, f"{key}_static_calib.png")
        sheet.save(out_p, optimize=True)
        print(f"  [OK] {os.path.basename(out_p)} ({sheet_w}x{sheet_h})")


if __name__ == "__main__":
    main()
