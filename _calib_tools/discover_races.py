import os, xml.etree.ElementTree as ET

roots = [
    r"D:\Steam\steamapps\common\RimWorld\Mods",
    r"D:\Steam\steamapps\workshop\content\294100",
]

# Search all mods for known race keywords in About.xml OR directory structure
keywords = [
    "moosesian", "korossa", "dragonian", "miho", "milira", "nivarian",
    "maru", "moyo", "wolfein", "epona", "yuran", "mincho", "tailin",
    "cinder", "kiiro", "kurin", "vigil", "mugirl", "linqiyu", "suzuran", "linglan", "smelted"
]

results = {k: [] for k in keywords}

for root in roots:
    if not os.path.isdir(root):
        continue
    for entry in os.listdir(root):
        p = os.path.join(root, entry)
        if not os.path.isdir(p):
            continue
        about_xml = os.path.join(p, "About", "About.xml")
        name, pkg, desc = entry, "", ""
        if os.path.isfile(about_xml):
            try:
                tree = ET.parse(about_xml)
                r = tree.getroot()
                name = r.findtext("name") or entry
                pkg = r.findtext("packageId") or ""
            except Exception:
                pass
        hay = f"{entry} | {name} | {pkg}".lower()
        for k in keywords:
            if k in hay:
                # check if it has any .png under p
                png_sample = []
                for dirpath, dirnames, filenames in os.walk(p):
                    # skip .git
                    if ".git" in dirpath:
                        continue
                    for fn in filenames:
                        fl = fn.lower()
                        if fl.endswith(".png") and ("naked" in fl or "body" in fl or "body" in dirpath.lower()) and "south" in fl:
                            png_sample.append(os.path.relpath(os.path.join(dirpath, fn), p))
                            if len(png_sample) >= 5:
                                break
                    if len(png_sample) >= 5:
                        break
                results[k].append((p, pkg, name, png_sample))

for k in keywords:
    items = results[k]
    # prefer ones with png_sample
    items.sort(key=lambda x: (-len(x[3]), x[0]))
    print(f"=== {k} ({len(items)}) ===")
    for p, pkg, name, sample in items[:4]:
        if sample or len(items) <= 4:
            print(f"  {p} [{pkg}] {name}")
            for s in sample[:3]:
                print(f"    -> {s}")
