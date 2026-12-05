import os, sys, math
import numpy as np
from PIL import Image, ImageDraw
sys.path.insert(0, r"D:\rimmod\Bodyphysics\_calib_tools")
from calib_engine import CS_PATH, GIF_DIR, find_dir_tex, parse_specs_from_cs, eval_south_half, eval_side_profile, smootherstep
from generate_gifs import AMP_SCALES, bilinear_sample


def alpha_over(dst, src):
    """Composite RGBA float32 src over RGBA float32 dst."""
    sa = src[..., 3:4] / 255.0
    da = dst[..., 3:4] / 255.0
    out_a = sa + da * (1.0 - sa)
    safe_a = np.maximum(out_a, 1e-6)
    out_rgb = (src[..., :3] * sa + dst[..., :3] * da * (1.0 - sa)) / safe_a
    out = np.concatenate([out_rgb, out_a * 255.0], axis=-1)
    return np.clip(out, 0.0, 255.0)


def tint_rgba(arr, rgb_mult):
    out = arr.copy()
    out[..., 0] *= rgb_mult[0]
    out[..., 1] *= rgb_mult[1]
    out[..., 2] *= rgb_mult[2]
    return np.clip(out, 0.0, 255.0)


def sample_layer_static(arr, world_u, world_v, off_u=0.0, off_v=0.0, scale=1.0):
    """Sample an RGBA texture placed at world center (0.5+off_u, 0.5+off_v) with size=scale."""
    H, W, _ = arr.shape
    tu = 0.5 + (world_u - (0.5 + off_u)) / scale
    tv = 0.5 + (world_v - (0.5 + off_v)) / scale
    sx = tu * W - 0.5
    sy = (1.0 - tv) * H - 0.5
    return bilinear_sample(arr, sx, sy).astype(np.float32)


def sample_layer_chest_deformed(arr, world_u, world_v, spec, facing, phase, amp_scale):
    """Deform body or apparel layer in Body UV space using exact MihoBreastTopology weights."""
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
    dv = (wLR * ly_r + wLT * ly_t + wRR * ry_r + wRT * ry_t)

    if facing == "south":
        sqL = ly_t * 6.5
        sqR = ry_t * 6.5
        du = du + ((uu - pivL[0]) * (sqL * 0.14 * wL) + (uu - pivR[0]) * (sqR * 0.14 * wR)) * cleav

    src_u = uu - du
    src_v = vv - dv
    sx = src_u * W - 0.5
    sy = (1.0 - src_v) * H - 0.5
    return bilinear_sample(arr, sx, sy).astype(np.float32)


def sample_layer_appendage_deformed(arr, world_u, world_v, off_u, off_v, scale, root_uv, tip_uv, max_deg, phase, dual_sym=False, phase_off=0.0):
    """Smooth root->tip angular bend matching SoftAppendageTopology."""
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
        # Left half uses (rx, ry)->(tx, ty), right half mirrors across u=0.5
        is_right = tu > 0.5
        # Left side progress
        tL = np.clip(((tu - rx) * dx_axis + (tv - ry) * dy_axis) / (axis_len * axis_len), 0.0, 1.35)
        wL = np.power(np.clip(tL, 0.0, 1.0), 1.35)
        # Right side mirrored axis
        rxR, txR = 1.0 - rx, 1.0 - tx
        dxR = txR - rxR
        tR = np.clip(((tu - rxR) * dxR + (tv - ry) * dy_axis) / (axis_len * axis_len), 0.0, 1.35)
        wR = np.power(np.clip(tR, 0.0, 1.0), 1.35)

        # Opposite symmetric flap
        aL = -ang_base * wL
        aR = +ang_base * wR

        # Inverse rotate around respective root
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

    sx = src_u * W - 0.5
    sy = (1.0 - src_v) * H - 0.5
    return bilinear_sample(arr, sx, sy).astype(np.float32)


def load_rgba(base_path, facing, tint=None):
    p = find_dir_tex(base_path, facing)
    arr = np.array(Image.open(p).convert("RGBA"), dtype=np.float32)
    if tint is not None:
        arr = tint_rgba(arr, tint)
    return arr


def render_full_pawn_gif(cfg, spec):
    label = cfg["label"]
    band = cfg["band"]
    amp = AMP_SCALES[band]

    n_frames = 20
    panel_w, panel_h = 280, 340
    pad = 10
    hh = 28
    W = panel_w * 2 + pad * 3
    H = panel_h + hh + pad * 2

    # Full pawn view in Body UV space: covers feet (v~0.08) to ears/horns/wings (v~1.12)
    u_rng = cfg.get("u_range", (-0.15, 1.15))
    v_rng = cfg.get("v_range", (0.04, 1.18))
    u_lin = np.linspace(u_rng[0], u_rng[1], panel_w, endpoint=False) + 0.5 * (u_rng[1] - u_rng[0]) / panel_w
    v_lin = np.linspace(v_rng[1], v_rng[0], panel_h, endpoint=False) - 0.5 * (v_rng[1] - v_rng[0]) / panel_h
    wu, wv = np.meshgrid(u_lin, v_lin)

    # Preload both facings
    loaded = {}
    for f in ("south", "east"):
        d = {}
        d["body"] = load_rgba(cfg["body"], f)
        d["apparel"] = load_rgba(cfg["apparel"], f)
        d["head"] = load_rgba(cfg["head"], f)
        d["hair"] = load_rgba(cfg["hair"], f, tint=cfg["hair_tint"])
        if cfg.get("back_addon"):
            ba = cfg["back_addon"]
            d["back_addon"] = load_rgba(ba["path"], f, tint=ba.get("tint"))
        if cfg.get("front_addon"):
            fa = cfg["front_addon"]
            d["front_addon"] = load_rgba(fa["path"], f, tint=fa.get("tint"))
        loaded[f] = d

    bg_rgb = np.array([32, 36, 44], dtype=np.float32)
    frames = []

    for fi in range(n_frames):
        phase = (fi / n_frames) * math.pi * 4.0
        cv = Image.new("RGB", (W, H), (20, 23, 30))
        dr = ImageDraw.Draw(cv)
        dr.text((pad, 7), f"{label} ({band})  |  Full Clothed Pawn (South & East)", fill=(235, 242, 255))

        for idx, f in enumerate(("south", "east")):
            d = loaded[f]
            # Subtle walking bob for liveliness
            bob_v = math.sin(phase) * 0.005
            wvb = wv - bob_v

            # RimWorld head offset: (0, +0.227) south, (+0.045, +0.227) east
            head_off_u = 0.0 if f == "south" else cfg.get("east_head_off_u", 0.050)
            head_off_v = 0.227
            addon_off_u = 0.0 if f == "south" else cfg.get("east_addon_off_u", 0.015)
            addon_off_v = 0.007

            canvas = np.zeros((panel_h, panel_w, 4), dtype=np.float32)

            # 1. Back addon (Tail / Wings)
            if cfg.get("back_addon"):
                ba = cfg["back_addon"]
                rig = ba[f]
                layer = sample_layer_appendage_deformed(
                    d["back_addon"], wu, wvb,
                    addon_off_u, addon_off_v, ba["scale"],
                    rig["root"], rig["tip"], rig["deg"],
                    phase * 0.5, dual_sym=rig.get("dual", False), phase_off=0.4
                )
                canvas = alpha_over(canvas, layer)

            # 2. Body (chest deformed)
            body_l = sample_layer_chest_deformed(d["body"], wu, wvb, spec, f, phase, amp)
            canvas = alpha_over(canvas, body_l)

            # 3. Apparel (chest deformed with exact same topology!)
            app_l = sample_layer_chest_deformed(d["apparel"], wu, wvb, spec, f, phase, amp)
            canvas = alpha_over(canvas, app_l)

            # 4. Head
            head_l = sample_layer_static(d["head"], wu, wvb, head_off_u, head_off_v, 1.0)
            canvas = alpha_over(canvas, head_l)

            # 5. Hair
            hair_l = sample_layer_static(d["hair"], wu, wvb, head_off_u, head_off_v, 1.0)
            canvas = alpha_over(canvas, hair_l)

            # 6. Front addon (Ears with physics / Horns rigid)
            if cfg.get("front_addon"):
                fa = cfg["front_addon"]
                if fa.get("rigid"):
                    fl = sample_layer_static(d["front_addon"], wu, wvb, addon_off_u, addon_off_v, fa["scale"])
                else:
                    rig = fa[f]
                    fl = sample_layer_appendage_deformed(
                        d["front_addon"], wu, wvb,
                        addon_off_u, addon_off_v, fa["scale"],
                        rig["root"], rig["tip"], rig["deg"],
                        phase * 0.5, dual_sym=rig.get("dual", False), phase_off=0.8
                    )
                canvas = alpha_over(canvas, fl)

            alpha = canvas[..., 3:4] / 255.0
            rgb = canvas[..., :3] * alpha + bg_rgb * (1.0 - alpha)
            im_panel = Image.fromarray(np.clip(rgb, 0, 255).astype(np.uint8), "RGB")
            cv.paste(im_panel, (pad + idx * (panel_w + pad), hh))

        frames.append(cv)

    out_path = os.path.join(GIF_DIR, f"{label}.gif")
    frames[0].save(out_path, save_all=True, append_images=frames[1:], duration=55, loop=0, optimize=True)
    kb = os.path.getsize(out_path) / 1024.0
    print(f"FULL PAWN GIF OK: {out_path} ({W}x{H}, {n_frames}f, {kb:.1f} KB)")


if __name__ == "__main__":
    specs = parse_specs_from_cs(CS_PATH)

    configs = [
        {
            "label": "AyaSilkiera",
            "band": "AyaFull",
            "body":    r"D:\Steam\steamapps\workshop\content\294100\2233666290\Textures\HAR_SK\Bodies\Naked_Female",
            "apparel": r"D:\Steam\steamapps\workshop\content\294100\2233666290\Textures\HAR_SK\Apparels\tops\SK_AT_a_Female",
            "head":    r"D:\Steam\steamapps\workshop\content\294100\2233666290\Textures\HAR_SK\Heads\A\SK_H_a",
            "hair":    r"D:\Steam\steamapps\workshop\content\294100\2233666290\Textures\HAR_SK\Hairs\HAR_SK_Hair_1",
            "hair_tint": (0.96, 0.86, 0.90),
            "east_head_off_u": 0.055,
            "east_addon_off_u": 0.020,
            "u_range": (0.00, 1.00),
            "v_range": (0.08, 1.06),
            "back_addon": {
                "path": r"D:\Steam\steamapps\workshop\content\294100\2233666290\Textures\HAR_SK\body_P\Tail\SKTail2",
                "tint": (0.96, 0.86, 0.90),
                "scale": 1.0,
                "south": {"root": (0.495, 0.420), "tip": (0.240, 0.300), "deg": 9.5, "dual": False},
                "east":  {"root": (0.435, 0.440), "tip": (0.115, 0.675), "deg": 9.5, "dual": False},
            },
            "front_addon": {
                "path": r"D:\Steam\steamapps\workshop\content\294100\2233666290\Textures\HAR_SK\body_P\Ear\SKEar1",
                "tint": (0.96, 0.86, 0.90),
                "scale": 1.0,
                "south": {"root": (0.445, 0.850), "tip": (0.345, 0.965), "deg": 8.5, "dual": True},
                "east":  {"root": (0.520, 0.835), "tip": (0.435, 0.960), "deg": 8.5, "dual": False},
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
            "east_head_off_u": 0.055,
            "east_addon_off_u": 0.015,
            "u_range": (-0.38, 1.38),
            "v_range": (0.00, 1.24),
            "back_addon": {
                "path": r"D:\Steam\steamapps\workshop\content\294100\3477749439\Textures\HAR_ZC\body_P\Wing\Wing",
                "scale": 2.0,
                "south": {"root": (0.445, 0.640), "tip": (0.070, 0.450), "deg": 6.5, "dual": True},
                "east":  {"root": (0.465, 0.620), "tip": (0.065, 0.460), "deg": 6.5, "dual": False},
            },
            "front_addon": {
                "path": r"D:\Steam\steamapps\workshop\content\294100\3477749439\Textures\HAR_ZC\body_P\Horn\Horn",
                "scale": 2.0,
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
            "east_head_off_u": 0.065,
            "east_addon_off_u": 0.025,
            "u_range": (-0.12, 1.12),
            "v_range": (0.05, 1.12),
            "back_addon": {
                "path": r"D:\Steam\steamapps\workshop\content\294100\3675887482\Textures\HAR_OT\body_P\Wing\OTWing",
                "scale": 2.0,
                "south": {"root": (0.455, 0.505), "tip": (0.265, 0.395), "deg": 7.0, "dual": True},
                "east":  {"root": (0.485, 0.500), "tip": (0.300, 0.400), "deg": 7.0, "dual": False},
            },
            "front_addon": {
                "path": r"D:\Steam\steamapps\workshop\content\294100\3675887482\Textures\HAR_OT\body_P\Horn\OTHorn",
                "scale": 2.0,
                "rigid": True,
            },
        },
    ]

    for cfg in configs:
        render_full_pawn_gif(cfg, specs[cfg["band"]])
