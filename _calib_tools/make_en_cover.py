import os
import math
import shutil
import subprocess
import numpy as np
from PIL import Image, ImageDraw, ImageFont, ImageFilter

ROOT = r"D:\rimmod\Bodyphysics"
ORIG_GIF = os.path.join(ROOT, "Cover_Physics.gif")
BAK_GIF = os.path.join(ROOT, "Cover_Physics_CN_bak.gif")
OUT_GIF = os.path.join(ROOT, "Cover_Physics.gif")
OUT_WS_GIF = os.path.join(ROOT, "Cover_Physics_Workshop.gif")
OUT_PNG = os.path.join(ROOT, "About", "Preview.png")
TEMP_FRAMES_DIR = os.path.join(ROOT, "_calib_tools", "_cover_frames_tmp")

FONT_PATH = r"C:\Windows\Fonts\seguibl.ttf"
BG_RGB = (46, 50, 58)

# Clean static title box verified earlier: x=136..550, y=10..88 (zero moving pixels)
ERASE_BOX = (136, 10, 550, 88)


def dilate_mask(mask_arr, radius):
    """Smooth circular dilation of a float [0..1] alpha mask."""
    # Use PIL MaxFilter iteratively or exact circular kernel via numpy
    h, w = mask_arr.shape
    r = int(round(radius))
    ys, xs = np.ogrid[-r:r + 1, -r:r + 1]
    circle = (xs * xs + ys * ys) <= (radius * radius)
    # Fast binary-ish max dilation over offsets
    out = np.zeros_like(mask_arr)
    padded = np.pad(mask_arr, r, mode="constant", constant_values=0.0)
    # Sample perimeter + a few interior rings (equivalent for solid shapes, much faster)
    dy_idx, dx_idx = np.where(circle)
    for dy, dx in zip(dy_idx, dx_idx):
        # Only need offsets where distance >= radius - 1.5 or center (since glyphs are solid)
        dist2 = (dy - r) ** 2 + (dx - r) ** 2
        if dist2 >= max(0.0, (radius - 1.8) ** 2) or dist2 == 0:
            shifted = padded[dy:dy + h, dx:dx + w]
            np.maximum(out, shifted, out=out)
    return out


def draw_four_point_star(draw, cx, cy, r_outer, r_inner, fill, angle_deg=0):
    pts = []
    for i in range(8):
        ang = math.radians(angle_deg + i * 45)
        r = r_outer if i % 2 == 0 else r_inner
        pts.append((cx + r * math.cos(ang), cy + r * math.sin(ang)))
    draw.polygon(pts, fill=fill)


def render_cartoon_rimworld_title(box_w, box_h, scale=4):
    """Render 'BODY SOFT PHYSICS' in RimWorld silver-white metallic font + thick black cartoon outline."""
    W = box_w * scale
    H = box_h * scale

    # Step 1: Render individual characters with playful cartoon wave, slight tilt, and larger capitals
    text = "BODY SOFT PHYSICS"
    base_size = int(35 * scale)
    cap_size = int(41 * scale)
    font_base = ImageFont.truetype(FONT_PATH, base_size)
    font_cap = ImageFont.truetype(FONT_PATH, cap_size)

    word_starts = {0, 5, 10}  # B, S, P slightly larger for comic punch
    tilts = [-3.2, 1.8, -1.5, 2.6, 0.0, -2.8, 2.0, -1.8, 2.4, 0.0, -3.0, 1.6, -2.2, 2.5, -1.6, 2.2, -2.6]
    y_waves = [-2.0, 1.5, -1.0, 2.0, 0.0, -2.0, 1.5, -1.2, 1.8, 0.0, -2.2, 1.4, -1.5, 1.8, -1.0, 1.6, -1.8]

    glyphs = []
    total_w = 0
    for idx, ch in enumerate(text):
        if ch == " ":
            adv = int(11 * scale)
            glyphs.append((None, adv, 0, 0))
            total_w += adv
            continue
        f = font_cap if idx in word_starts else font_base
        bbox = f.getbbox(ch)
        gw = bbox[2] - bbox[0]
        gh = bbox[3] - bbox[1]
        pad = int(12 * scale)
        gimg = Image.new("L", (gw + pad * 2, gh + pad * 2), 0)
        gd = ImageDraw.Draw(gimg)
        gd.text((pad - bbox[0], pad - bbox[1]), ch, font=f, fill=255)
        gimg = gimg.rotate(tilts[idx % len(tilts)], resample=Image.BICUBIC, expand=True)
        # Tighten horizontal advance for chunky cartoon kerning
        adv = gw + int(1.2 * scale)
        glyphs.append((gimg, adv, y_waves[idx % len(y_waves)] * scale, idx in word_starts))
        total_w += adv

    # Auto-scale horizontally if slightly wider than safe area (leave room for outlines + sparkles)
    safe_w = int((box_w - 42) * scale)
    x_scale = min(1.0, safe_w / max(1, total_w))

    # Composite glyph alpha mask onto full supersampled canvas
    text_mask = Image.new("L", (W, H), 0)
    cur_x = (W - int(total_w * x_scale)) // 2
    center_y = H // 2 - int(1 * scale)

    for gimg, adv, y_off, is_cap in glyphs:
        if gimg is None:
            cur_x += int(adv * x_scale)
            continue
        if x_scale < 0.999:
            nw = max(1, int(round(gimg.width * x_scale)))
            gimg = gimg.resize((nw, gimg.height), Image.LANCZOS)
        # Paste centered vertically with cartoon wave
        gx = cur_x + int((adv * x_scale - gimg.width) / 2)
        gy = int(center_y - gimg.height / 2 + y_off - (1.5 * scale if is_cap else 0))
        # Alpha-max composite so overlapping cartoon letters merge seamlessly
        tmp = Image.new("L", (W, H), 0)
        tmp.paste(gimg, (gx, gy))
        text_mask = Image.fromarray(np.maximum(np.array(text_mask), np.array(tmp)))
        cur_x += int(adv * x_scale)

    # Add two subtle cartoon 4-point sparkles flanking the title (left & right)
    sparkle_mask = Image.new("L", (W, H), 0)
    sd = ImageDraw.Draw(sparkle_mask)
    left_x = max(int(12 * scale), (W - int(total_w * x_scale)) // 2 - int(14 * scale))
    right_x = min(W - int(12 * scale), (W + int(total_w * x_scale)) // 2 + int(14 * scale))
    draw_four_point_star(sd, left_x, int(center_y - 10 * scale), 7.5 * scale, 2.2 * scale, 255, angle_deg=-8)
    draw_four_point_star(sd, right_x, int(center_y + 9 * scale), 7.0 * scale, 2.0 * scale, 255, angle_deg=10)

    combined_mask = np.maximum(np.array(text_mask), np.array(sparkle_mask)).astype(np.float32) / 255.0

    # Step 2: Build RimWorld metallic silver-white vertical gradient fill
    ys = np.where(combined_mask > 0.1)[0]
    y_min, y_max = int(ys.min()), int(ys.max())
    t = np.clip((np.arange(H, dtype=np.float32) - y_min) / max(1, (y_max - y_min)), 0.0, 1.0)

    # Multi-stop RimWorld silver-white metallic gradient:
    # 0.00: (255, 255, 255) pure bright white-silver highlight
    # 0.30: (242, 246, 252) crisp silver-white
    # 0.52: (214, 222, 234) cool silver midtone
    # 0.78: (164, 176, 194) metallic steel lower tone
    # 1.00: (196, 206, 220) subtle bottom rim bounce
    stops_t = np.array([0.0, 0.28, 0.52, 0.78, 1.0], dtype=np.float32)
    stops_r = np.array([255, 242, 214, 164, 198], dtype=np.float32)
    stops_g = np.array([255, 246, 223, 176, 208], dtype=np.float32)
    stops_b = np.array([255, 252, 236, 196, 222], dtype=np.float32)

    grad_r = np.interp(t, stops_t, stops_r)[:, None]
    grad_g = np.interp(t, stops_t, stops_g)[:, None]
    grad_b = np.interp(t, stops_t, stops_b)[:, None]
    fill_rgb = np.stack([
        np.broadcast_to(grad_r, (H, W)),
        np.broadcast_to(grad_g, (H, W)),
        np.broadcast_to(grad_b, (H, W)),
    ], axis=-1).copy()

    # Subtle top-edge inner specular highlight (RimWorld carved-metal bevel feel)
    shifted_down = np.zeros_like(combined_mask)
    sh_px = int(2.2 * scale)
    shifted_down[sh_px:, :] = combined_mask[:-sh_px, :]
    top_bevel = np.clip(combined_mask - shifted_down, 0.0, 1.0)
    fill_rgb = np.clip(fill_rgb + top_bevel[..., None] * 35.0, 0, 255)

    # Step 3: Thick smooth black cartoon outline (5.0 px @ 1x = 20 px @ 4x)
    outline_r = 5.0 * scale
    outline_mask = dilate_mask(combined_mask, outline_r)

    # Step 4: Hard comic drop shadow (+3.5px X, +4.5px Y)
    shadow_mask = np.zeros_like(outline_mask)
    dx, dy = int(3.5 * scale), int(4.5 * scale)
    shadow_mask[dy:, dx:] = outline_mask[:-dy, :-dx]

    # Step 5: Composite RGBA: shadow -> thick black outline -> silver-white metallic fill
    out_rgb = np.zeros((H, W, 3), dtype=np.float32)
    out_a = np.zeros((H, W), dtype=np.float32)

    def blend_layer(layer_rgb, layer_a):
        nonlocal out_rgb, out_a
        inv = 1.0 - layer_a
        new_a = layer_a + out_a * inv
        safe_a = np.maximum(new_a, 1e-6)
        out_rgb = (layer_rgb * layer_a[..., None] + out_rgb * (out_a * inv)[..., None]) / safe_a[..., None]
        out_a = new_a

    # Shadow layer (deep near-black, 78% opacity)
    blend_layer(np.array([4.0, 6.0, 10.0], dtype=np.float32), shadow_mask * 0.78)
    # Thick black outline layer
    blend_layer(np.array([8.0, 10.0, 15.0], dtype=np.float32), outline_mask)
    # Metallic silver-white text fill
    blend_layer(fill_rgb, combined_mask)

    rgba = np.dstack([
        np.clip(out_rgb, 0, 255).astype(np.uint8),
        np.clip(out_a * 255.0, 0, 255).astype(np.uint8),
    ])
    img_hi = Image.fromarray(rgba, mode="RGBA")
    return img_hi.resize((box_w, box_h), Image.LANCZOS)


def main():
    if not os.path.exists(BAK_GIF):
        shutil.copy2(ORIG_GIF, BAK_GIF)
        print(f"Backed up original Chinese cover to {BAK_GIF}")

    src = Image.open(BAK_GIF)
    n_frames = src.n_frames
    duration = src.info.get("duration", 70)
    W, H = src.size
    print(f"Source GIF: {W}x{H}, {n_frames} frames, duration={duration}ms")

    x0, y0, x1, y1 = ERASE_BOX
    title_img = render_cartoon_rimworld_title(x1 - x0, y1 - y0, scale=4)

    os.makedirs(TEMP_FRAMES_DIR, exist_ok=True)
    # Clean any previous frames
    for fn in os.listdir(TEMP_FRAMES_DIR):
        if fn.endswith(".png"):
            os.remove(os.path.join(TEMP_FRAMES_DIR, fn))

    frame0_rgb = None
    for i in range(n_frames):
        src.seek(i)
        fr = src.convert("RGBA")
        # Erase old Chinese title cleanly with flat background color
        draw = ImageDraw.Draw(fr)
        draw.rectangle([x0, y0, x1 - 1, y1 - 1], fill=BG_RGB + (255,))
        # Composite new English RimWorld-silver cartoon title
        fr.alpha_composite(title_img, dest=(x0, y0))
        rgb = fr.convert("RGB")
        if i == 0:
            frame0_rgb = rgb.copy()
        rgb.save(os.path.join(TEMP_FRAMES_DIR, f"f_{i:03d}.png"))

    # 1. Save new About/Preview.png (640x329)
    preview_png = frame0_rgb.resize((640, 329), Image.LANCZOS)
    preview_png.save(OUT_PNG, optimize=True)
    print(f"Saved {OUT_PNG}: {os.path.getsize(OUT_PNG):,} bytes")

    # 2. Build full-res Cover_Physics.gif via ffmpeg two-pass palettegen
    fps_orig = 1000.0 / duration
    pal_full = os.path.join(TEMP_FRAMES_DIR, "pal_full.png")
    subprocess.run([
        "ffmpeg", "-y", "-framerate", f"{fps_orig:.4f}",
        "-i", os.path.join(TEMP_FRAMES_DIR, "f_%03d.png"),
        "-vf", "palettegen=max_colors=256:stats_mode=diff",
        pal_full
    ], check=True, stdout=subprocess.DEVNULL, stderr=subprocess.DEVNULL)
    subprocess.run([
        "ffmpeg", "-y", "-framerate", f"{fps_orig:.4f}",
        "-i", os.path.join(TEMP_FRAMES_DIR, "f_%03d.png"),
        "-i", pal_full,
        "-lavfi", "paletteuse=dither=bayer:bayer_scale=4:diff_mode=rectangle",
        OUT_GIF
    ], check=True, stdout=subprocess.DEVNULL, stderr=subprocess.DEVNULL)
    print(f"Saved {OUT_GIF}: {os.path.getsize(OUT_GIF):,} bytes")

    # 3. Build Steam Workshop < 1 MB cover (Cover_Physics_Workshop.gif)
    # Try high quality first, step down gently if > 980 KB
    configs = [
        (560, 12, 160, 5),
        (540, 11, 144, 5),
        (528, 10, 128, 5),
        (500, 10, 112, 5),
    ]
    pal_ws = os.path.join(TEMP_FRAMES_DIR, "pal_ws.png")
    for w_target, fps_t, colors, bayer in configs:
        vf_base = f"fps={fps_t},scale={w_target}:-1:flags=lanczos"
        subprocess.run([
            "ffmpeg", "-y", "-framerate", f"{fps_orig:.4f}",
            "-i", os.path.join(TEMP_FRAMES_DIR, "f_%03d.png"),
            "-vf", f"{vf_base},palettegen=max_colors={colors}:stats_mode=diff",
            pal_ws
        ], check=True, stdout=subprocess.DEVNULL, stderr=subprocess.DEVNULL)
        subprocess.run([
            "ffmpeg", "-y", "-framerate", f"{fps_orig:.4f}",
            "-i", os.path.join(TEMP_FRAMES_DIR, "f_%03d.png"),
            "-i", pal_ws,
            "-lavfi", f"{vf_base}[x];[x][1:v]paletteuse=dither=bayer:bayer_scale={bayer}:diff_mode=rectangle",
            OUT_WS_GIF
        ], check=True, stdout=subprocess.DEVNULL, stderr=subprocess.DEVNULL)
        sz = os.path.getsize(OUT_WS_GIF)
        print(f"Workshop GIF attempt w={w_target} fps={fps_t} colors={colors}: {sz:,} bytes ({sz/1024:.1f} KB)")
        if sz <= 980 * 1024:
            break

    # Cleanup temp frames
    shutil.rmtree(TEMP_FRAMES_DIR, ignore_errors=True)
    print("DONE")


if __name__ == "__main__":
    main()
