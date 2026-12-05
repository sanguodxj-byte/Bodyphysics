import os, sys
import numpy as np
from PIL import Image
sys.path.insert(0, r"D:\rimmod\Bodyphysics\_calib_tools")
from calib_engine import RACES, CS_PATH, find_dir_tex, parse_specs_from_cs

specs = parse_specs_from_cs(CS_PATH)

def sample_east_curve(path):
    img = Image.open(path).convert("RGBA")
    arr = np.array(img)
    H, W, _ = arr.shape
    a = arr[..., 3] > 20
    # Build u_front(v) at 0.01 steps from 0.64 down to 0.34
    pts = []
    for vi in range(64, 33, -2):
        v = vi / 100.0
        y = int(round((1.0 - v) * H))
        y = max(0, min(H - 1, y))
        xs = np.where(a[y])[0]
        if len(xs):
            pts.append((v, (xs[0] + 0.5) / W, (xs[-1] + 0.5) / W))
        else:
            pts.append((v, 0.5, 0.5))
    return pts, (W, H)

def sample_south_curve(path):
    img = Image.open(path).convert("RGBA")
    arr = np.array(img)
    H, W, _ = arr.shape
    a = arr[..., 3] > 20
    # Compute luminance for internal outline detection
    lum = 0.299 * arr[..., 0] + 0.587 * arr[..., 1] + 0.114 * arr[..., 2]
    pts = []
    for vi in range(64, 33, -2):
        v = vi / 100.0
        y = int(round((1.0 - v) * H))
        y = max(0, min(H - 1, y))
        xs = np.where(a[y])[0]
        if len(xs):
            ul = (xs[0] + 0.5) / W
            ur = (xs[-1] + 0.5) / W
            # Count dark internal pixels (excluding 3px from outer silhouette)
            inner = xs[3:-3] if len(xs) > 8 else xs
            dark_cnt = int(np.sum(lum[y, inner] < 130)) if len(inner) else 0
            pts.append((v, ul, ur, dark_cnt))
        else:
            pts.append((v, 0.5, 0.5, 0))
    return pts

def check_north_bust(path, v_center):
    if not path or not os.path.isfile(path):
        return (0.0, 0.0, 0.0)
    img = Image.open(path).convert("RGBA")
    arr = np.array(img)
    H, W, _ = arr.shape
    a = arr[..., 3] > 20
    def width_at(v):
        y = max(0, min(H - 1, int(round((1.0 - v) * H))))
        xs = np.where(a[y])[0]
        return ((xs[-1] - xs[0]) / W) if len(xs) else 0.0
    w_mid = width_at(v_center)
    w_low = width_at(max(0.25, v_center - 0.07))
    w_hi  = width_at(min(0.75, v_center + 0.07))
    return (round(w_mid, 3), round(w_low, 3), round(w_hi, 3))

for band, info in RACES.items():
    pe = find_dir_tex(info["body"], "east")
    ps = find_dir_tex(info["body"], "south")
    pn = find_dir_tex(info["body"], "north")
    ec, sz = sample_east_curve(pe)
    sc = sample_south_curve(ps)
    # Find east peak
    peak = max(ec, key=lambda x: x[2])
    nb = check_north_bust(pn, peak[0])
    print(f"\n=== {band} (sz={sz}, N_widths mid/low/hi={nb}) ===")
    print("  v    | E_back E_front | S_uL   S_uR  dark")
    for (v, eb, ef), (_, sl, sr, dk) in zip(ec, sc):
        mark = " <-- PEAK" if abs(v - peak[0]) < 0.005 else ""
        # ASCII bar for E_front protrusion past 0.50
        bar = "#" * max(0, int(round((ef - 0.50) * 100)))
        print(f"  {v:.2f} | {eb:.3f}  {ef:.3f}  | {sl:.3f}  {sr:.3f}  {dk:3d}  {bar}{mark}")
