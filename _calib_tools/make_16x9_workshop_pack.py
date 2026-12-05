import os
import shutil
import subprocess
from PIL import Image, ImageDraw, ImageFont

ROOT = r"D:\rimmod\Bodyphysics"
OUT_GAL = os.path.join(ROOT, "_workshop_gallery_1mb")
TMP_DIR = os.path.join(ROOT, "_calib_tools", "_tmp_16x9")

FONT_BOLD = r"C:\Windows\Fonts\segoeuib.ttf"
FONT_BLK = r"C:\Windows\Fonts\seguibl.ttf"
SLATE_BG = (46, 50, 58)
BAR_BG = (30, 34, 42)
DIVIDER = (92, 104, 122)
TEXT_MAIN = (232, 238, 246)
TEXT_SUB = (176, 186, 202)


def encode_gif_under_limit(frame_dir, fps_in, out_path, max_bytes=960 * 1024, configs=None):
    if configs is None:
        configs = [
            (640, 10, 128, 5),
            (576, 10, 128, 5),
            (512, 10, 128, 5),
            (512, 9, 112, 5),
            (480, 8, 96, 5),
        ]
    pal = os.path.join(frame_dir, "_pal.png")
    for w_t, fps_t, colors, bayer in configs:
        h_t = int(round(w_t * 9 / 16))
        h_t = h_t + (h_t % 2)
        vf = f"fps={fps_t},scale={w_t}:{h_t}:flags=lanczos"
        subprocess.run([
            "ffmpeg", "-y", "-framerate", f"{fps_in:.4f}",
            "-i", os.path.join(frame_dir, "f_%03d.png"),
            "-vf", f"{vf},palettegen=max_colors={colors}:stats_mode=diff",
            pal
        ], check=True, stdout=subprocess.DEVNULL, stderr=subprocess.DEVNULL)
        subprocess.run([
            "ffmpeg", "-y", "-framerate", f"{fps_in:.4f}",
            "-i", os.path.join(frame_dir, "f_%03d.png"),
            "-i", pal,
            "-lavfi", f"{vf}[x];[x][1:v]paletteuse=dither=bayer:bayer_scale={bayer}:diff_mode=rectangle",
            out_path
        ], check=True, stdout=subprocess.DEVNULL, stderr=subprocess.DEVNULL)
        sz = os.path.getsize(out_path)
        if sz <= max_bytes:
            return w_t, h_t, fps_t, colors, sz
    sz = os.path.getsize(out_path)
    return w_t, h_t, fps_t, colors, sz


def draw_centered_text(draw, text, cx, cy, font, fill):
    bbox = draw.textbbox((0, 0), text, font=font)
    tw = bbox[2] - bbox[0]
    th = bbox[3] - bbox[1]
    draw.text((cx - tw // 2 - bbox[0], cy - th // 2 - bbox[1]), text, font=font, fill=fill)


def build_cover_16x9():
    src_path = os.path.join(ROOT, "Cover_Physics.gif")
    out_ws = os.path.join(ROOT, "Cover_Physics_Workshop.gif")
    out_png = os.path.join(ROOT, "About", "Preview.png")

    src = Image.open(src_path)
    w, h = src.size  # 706x362
    target_h = 398   # 706x398 = 1.774 (16:9)
    fps_in = 1000.0 / src.info.get("duration", 70)

    fdir = os.path.join(TMP_DIR, "cover")
    shutil.rmtree(fdir, ignore_errors=True)
    os.makedirs(fdir, exist_ok=True)

    font_foot = ImageFont.truetype(FONT_BOLD, 16)
    bar_y0 = h  # 362..397 (36px footer strip)

    frame0 = None
    for i in range(src.n_frames):
        src.seek(i)
        fr = src.convert("RGB")
        canvas = Image.new("RGB", (w, target_h), BAR_BG)
        canvas.paste(fr, (0, 0))
        d = ImageDraw.Draw(canvas)
        d.line([(0, bar_y0), (w, bar_y0)], fill=DIVIDER, width=2)
        draw_centered_text(
            d,
            "RIMWORLD 1.7   •   23+ ALIEN RACES & BIOTECH   •   REAL-TIME SOFT PHYSICS",
            w // 2,
            bar_y0 + (target_h - bar_y0) // 2,
            font_foot,
            TEXT_MAIN,
        )
        if i == 0:
            frame0 = canvas.copy()
        canvas.save(os.path.join(fdir, f"f_{i:03d}.png"))

    # Update About/Preview.png to exact 640x360 (16:9)
    frame0.resize((640, 360), Image.LANCZOS).save(out_png, optimize=True)
    print(f"Preview.png: 640x360, {os.path.getsize(out_png)/1024:.1f} KB")

    w_t, h_t, fps_t, c, sz = encode_gif_under_limit(
        fdir, fps_in, out_ws, max_bytes=965 * 1024,
        configs=[(576, 11, 144, 5), (544, 10, 128, 5), (512, 10, 128, 5), (480, 10, 112, 5)]
    )
    print(f"Cover_Physics_Workshop.gif: {w_t}x{h_t} (ratio={w_t/h_t:.3f}), fps={fps_t}, c={c}, {sz/1024:.1f} KB")


def build_gallery_card_16x9(src_path, out_name, header_text, footer_text, bg_rgb=SLATE_BG):
    src = Image.open(src_path)
    fps_in = 1000.0 / max(10, src.info.get("duration", 70))

    CW, CH = 640, 360
    TOP_H = 42
    BOT_H = 34
    INNER_H = CH - TOP_H - BOT_H  # 284 px

    # Fit source width to CW (keeping aspect ratio) and center vertically in inner area
    sw, sh = src.size
    scale = min(CW / sw, INNER_H / sh)
    nw = int(round(sw * scale))
    nh = int(round(sh * scale))
    px = (CW - nw) // 2
    py = TOP_H + (INNER_H - nh) // 2

    fdir = os.path.join(TMP_DIR, os.path.splitext(out_name)[0])
    shutil.rmtree(fdir, ignore_errors=True)
    os.makedirs(fdir, exist_ok=True)

    font_hdr = ImageFont.truetype(FONT_BLK, 18)
    font_ftr = ImageFont.truetype(FONT_BOLD, 14)

    for i in range(src.n_frames):
        src.seek(i)
        fr = src.convert("RGB").resize((nw, nh), Image.LANCZOS)
        canvas = Image.new("RGB", (CW, CH), bg_rgb)
        d = ImageDraw.Draw(canvas)
        # Header bar
        d.rectangle([0, 0, CW - 1, TOP_H - 1], fill=BAR_BG)
        d.line([(0, TOP_H - 1), (CW, TOP_H - 1)], fill=DIVIDER, width=2)
        draw_centered_text(d, header_text, CW // 2, TOP_H // 2, font_hdr, TEXT_MAIN)
        # Content frame
        canvas.paste(fr, (px, py))
        # Subtle frame lines around content if narrower/shorter than inner box
        if py > TOP_H + 2:
            d.line([(px, py - 1), (px + nw, py - 1)], fill=(66, 72, 84), width=1)
            d.line([(px, py + nh), (px + nw, py + nh)], fill=(66, 72, 84), width=1)
        # Footer bar
        d.rectangle([0, CH - BOT_H, CW - 1, CH - 1], fill=BAR_BG)
        d.line([(0, CH - BOT_H), (CW, CH - BOT_H)], fill=DIVIDER, width=2)
        draw_centered_text(d, footer_text, CW // 2, CH - BOT_H // 2, font_ftr, TEXT_SUB)
        canvas.save(os.path.join(fdir, f"f_{i:03d}.png"))

    out_path = os.path.join(OUT_GAL, out_name)
    w_t, h_t, fps_t, c, sz = encode_gif_under_limit(
        fdir, fps_in, out_path, max_bytes=950 * 1024,
        configs=[(640, 10, 128, 5), (576, 10, 128, 5), (512, 10, 128, 5), (512, 9, 112, 5)]
    )
    print(f"{out_name}: {w_t}x{h_t} (ratio={w_t/h_t:.3f}), fps={fps_t}, c={c}, {sz/1024:.1f} KB")


def main():
    os.makedirs(OUT_GAL, exist_ok=True)
    os.makedirs(TMP_DIR, exist_ok=True)

    build_cover_16x9()

    gal_specs = [
        (os.path.join(ROOT, "_workshop_gallery", "02_Showcase_Part1.gif"), "02_Showcase_Part1.gif",
         "MULTI-RACE SHOWCASE  •  PART 1 / 4", "PROPORTIONED CHEST & APPAREL DYNAMICS  •  PER-RACE CALIBRATED"),
        (os.path.join(ROOT, "_workshop_gallery", "03_Showcase_Part2.gif"), "03_Showcase_Part2.gif",
         "MULTI-RACE SHOWCASE  •  PART 2 / 4", "PROPORTIONED CHEST & APPAREL DYNAMICS  •  PER-RACE CALIBRATED"),
        (os.path.join(ROOT, "_workshop_gallery", "04_Showcase_Part3.gif"), "04_Showcase_Part3.gif",
         "MULTI-RACE SHOWCASE  •  PART 3 / 4", "PROPORTIONED CHEST & APPAREL DYNAMICS  •  PER-RACE CALIBRATED"),
        (os.path.join(ROOT, "_workshop_gallery", "05_Showcase_Part4.gif"), "05_Showcase_Part4.gif",
         "MULTI-RACE SHOWCASE  •  PART 4 / 4", "PROPORTIONED CHEST & APPAREL DYNAMICS  •  PER-RACE CALIBRATED"),
        (os.path.join(ROOT, "Wind_EW_vs_NS_Compare.gif"), "06_Wind_EW_vs_NS_Compare.gif",
         "WIND & INERTIA APPENDAGE SWAY", "EAST-WEST WIND  vs  NORTH-SOUTH WIND  •  EARS, TAILS, WINGS & AHOGE"),
    ]
    for src_p, out_n, hdr, ftr in gal_specs:
        build_gallery_card_16x9(src_p, out_n, hdr, ftr)

    shutil.rmtree(TMP_DIR, ignore_errors=True)
    print("ALL 16:9 WORKSHOP ASSETS READY")


if __name__ == "__main__":
    main()
