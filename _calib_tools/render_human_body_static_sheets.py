"""
Static Manual-Calibration Sheet Renderer for High-Subscription Human Body Retexture Mods.
Strictly visual — ZERO auto-extraction (per AGENTS.md Rule 1).
Outputs zoomed South + East torso views with 0.05 UV grid and optional XML envelope overlay.
"""
import os
import sys
import xml.etree.ElementTree as ET
import numpy as np
from PIL import Image, ImageDraw, ImageFont

sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
import build_gifs as bg

OUT_DIR = os.path.join(os.path.dirname(os.path.abspath(__file__)), "_human_body_static")
XML_PATH = r"D:\rimmod\Bodyphysics\Defs\BodyPhysicsPatchDefs\HumanBodyMods.xml"
FONT_PATH = r"C:\Windows\Fonts\consola.ttf"

U_MIN, U_MAX = 0.22, 0.78
V_MIN, V_MAX = 0.22, 0.78
CELL_PX = 300

BODY_MODS = [
    ("NL_RealisticBody", "Nals.RealisticBody", r"D:\steam\steamapps\workshop\content\294100\2820615654\Textures\Things\Pawn\Humanlike\Bodies\Naked_Female"),
    ("NL_CompatibleBody2", "Nals.CompatibleBody2", r"D:\steam\steamapps\workshop\content\294100\1906148376\Textures\Things\Pawn\Humanlike\Bodies\Naked_Female"),
    ("BeautifulBodies", "mireia.bodies", r"D:\steam\steamapps\workshop\content\294100\2068281501\Textures\Things\Pawn\Humanlike\Bodies\Naked_Female"),
    ("ErinBodyRetexture", "Erin.Body.Texture", r"D:\steam\steamapps\workshop\content\294100\2662457442\Textures\Things\Pawn\Humanlike\Bodies\Naked_Female"),
    ("MalangBodies", "plaxen.MalangBodies", r"D:\steam\steamapps\workshop\content\294100\2838181007\Textures\Things\Pawn\Humanlike\Bodies\Naked_Female"),
    ("HoomanCuteReborn", "LanYv.HoomanCuteReborn", r"D:\steam\steamapps\workshop\content\294100\3366699008\Textures\Things\Pawn\Humanlike\Bodies\Naked_Female"),
]


def load_envelopes():
    envs = {}
    if not os.path.exists(XML_PATH):
        return envs
    rt = ET.parse(XML_PATH).getroot()
    for d in rt.findall("BodySoftPhysics.BodyPhysicsPatchDef"):
        dn = (d.findtext("defName") or "").strip()
        ce = d.find("chestEnvelope")
        if not dn or ce is None:
            continue
        def f(tag, default=0.0):
            t = ce.findtext(tag)
            return float(t) if t is not None else default
        envs[dn] = {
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
            "pivotSouthU": f("pivotSouthU", -1.0),
            "pivotSouthV": f("pivotSouthV", -1.0),
            "pivotSideU": f("pivotSideU", -1.0),
            "pivotSideV": f("pivotSideV", -1.0),
        }
    return envs


def uv_to_px(u, v):
    x = (u - U_MIN) / (U_MAX - U_MIN) * CELL_PX
    y = (V_MAX - v) / (V_MAX - V_MIN) * CELL_PX
    return x, y


def render_cell(png_path, facing, env, font_sm):
    rgba = np.array(Image.open(png_path).convert("RGBA"), dtype=np.float32)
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
            col = (95, 102, 118) if abs(val - 0.50) < 1e-4 else (65, 70, 82)
            dr.line([(x, 0), (x, CELL_PX)], fill=col, width=1)
            dr.text((x + 2, CELL_PX - 13), f"{val:.2f}", fill=(180, 188, 204), font=font_sm)
        if V_MIN < val < V_MAX:
            _, y = uv_to_px(U_MIN, val)
            col = (95, 102, 118) if abs(val - 0.50) < 1e-4 else (65, 70, 82)
            dr.line([(0, y), (CELL_PX, y)], fill=col, width=1)
            dr.text((2, y + 1), f"{val:.2f}", fill=(180, 188, 204), font=font_sm)

    if env is not None:
        if facing == "south":
            x0, y0 = uv_to_px(env["southUOuter"], env["southVTop"])
            x1, y1 = uv_to_px(env["southUInner"], env["southVBot"])
            dr.rectangle([x0, y0, x1, y1], outline=(0, 235, 255), width=2)
            rx0, ry0 = uv_to_px(1.0 - env["southUInner"], env["southVTop"])
            rx1, ry1 = uv_to_px(1.0 - env["southUOuter"], env["southVBot"])
            dr.rectangle([rx0, ry0, rx1, ry1], outline=(0, 235, 255), width=2)
            _, yc = uv_to_px(0.5, env["southVCenter"])
            dr.line([(x0, yc), (rx1, yc)], fill=(255, 215, 0), width=1)
            pu = env["pivotSouthU"] if env["pivotSouthU"] >= 0 else env["southUCenter"] * 0.6 + env["southUInner"] * 0.4
            pv = env["pivotSouthV"] if env["pivotSouthV"] >= 0 else env["southVCenter"] * 0.45 + env["southVTop"] * 0.55
            for p_u in (pu, 1.0 - pu):
                px, py = uv_to_px(p_u, pv)
                dr.ellipse([px - 4, py - 4, px + 4, py + 4], fill=(255, 60, 120), outline=(255, 255, 255))
        elif facing == "east":
            x0, y0 = uv_to_px(env["sideWallU"], env["sideVTop"])
            x1, y1 = uv_to_px(env["sideTipU"], env["sideVBot"])
            dr.rectangle([x0, y0, x1, y1], outline=(0, 235, 255), width=2)
            _, ydrop = uv_to_px(env["sideTipU"], env["sideVBot"] - env["sideUnderbustDrop"])
            xdet, _ = uv_to_px(env["sideWallU"] + env["sideBellyPush"], env["sideVBot"])
            dr.line([(xdet, ydrop), (x1, ydrop)], fill=(255, 160, 0), width=2)
            dr.line([(xdet, y0), (xdet, ydrop)], fill=(120, 255, 120), width=1)
            pu = env["pivotSideU"] if env["pivotSideU"] >= 0 else env["sideWallU"] + 0.022
            pv = env["pivotSideV"] if env["pivotSideV"] >= 0 else env["sideVBot"] * 0.28 + env["sideVTop"] * 0.72
            px, py = uv_to_px(pu, pv)
            dr.ellipse([px - 4, py - 4, px + 4, py + 4], fill=(255, 60, 120), outline=(255, 255, 255))

    return im


def main():
    os.makedirs(OUT_DIR, exist_ok=True)
    font_sm = ImageFont.truetype(FONT_PATH, 11)
    font_md = ImageFont.truetype(FONT_PATH, 14)
    envs = load_envelopes()

    for page_idx, group in enumerate([BODY_MODS[:3], BODY_MODS[3:]], start=1):
        pad = 12
        header_h = 26
        W_tot = pad * 3 + CELL_PX * 2
        H_tot = pad + len(group) * (header_h + CELL_PX + pad)
        sheet = Image.new("RGB", (W_tot, H_tot), (24, 26, 32))
        dr = ImageDraw.Draw(sheet)

        for row_idx, (tag, pkg, base_path) in enumerate(group):
            y_top = pad + row_idx * (header_h + CELL_PX + pad)
            def_name = f"BodyPhysics_HumanBody_{tag}"
            env = envs.get(def_name)
            dr.text((pad, y_top + 4), f"{tag} ({pkg})  [South | East]", fill=(230, 236, 245), font=font_md)
            for col_idx, facing in enumerate(("south", "east")):
                png_path = f"{base_path}_{facing}.png"
                cell = render_cell(png_path, facing, env, font_sm)
                sheet.paste(cell, (pad + col_idx * (CELL_PX + pad), y_top + header_h))

        out_path = os.path.join(OUT_DIR, f"human_bodies_p{page_idx}.jpg")
        sheet.save(out_path, quality=88)
        print(f"SAVED {out_path} ({os.path.getsize(out_path)} bytes)")


if __name__ == "__main__":
    main()
