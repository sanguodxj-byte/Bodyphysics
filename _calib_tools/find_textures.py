import os, json

mod_dirs = {
    "MugirlFull": r"D:\Steam\steamapps\common\RimWorld\Mods\HAR.MugirlRace",
    "TailinFull": r"D:\Steam\steamapps\workshop\content\294100\3579946307",
    "KorossaCompact": r"D:\Steam\steamapps\workshop\content\294100\3429142659",
    "DragonianLow": r"D:\Steam\steamapps\workshop\content\294100\2960593459",
    "CinderFull": r"D:\Steam\steamapps\workshop\content\294100\3421959154",
    "KiiroPetite": r"D:\Steam\steamapps\workshop\content\294100\2988200143",
    "MihoBalanced": r"D:\Steam\steamapps\workshop\content\294100\2816826107",
    "MiliraNatural": r"D:\Steam\steamapps\workshop\content\294100\3256974620",
    "NivarianHigh": r"D:\Steam\steamapps\workshop\content\294100\3624805128",
    "MaruPetite": r"D:\Steam\steamapps\workshop\content\294100\2817638066",
    "MoyoBalanced": r"D:\Steam\steamapps\workshop\content\294100\3251469618",
    "WolfeinPetite": r"D:\Steam\steamapps\workshop\content\294100\3473140562",
    "EponaNatural": r"D:\Steam\steamapps\workshop\content\294100\3514746737",
    "KurinBalanced": r"D:\Steam\steamapps\workshop\content\294100\2326430787",
    "YuranCompact": r"D:\Steam\steamapps\workshop\content\294100\2844129100",
    "VigilFull": r"D:\Steam\steamapps\workshop\content\294100\3473101740",
    "MinchoMedium": r"D:\Steam\steamapps\workshop\content\294100\2477501851",
    "MinchoLarge": r"D:\Steam\steamapps\workshop\content\294100\2477501851",
    "SnowLeopardFull": r"D:\Steam\steamapps\common\RimWorld\Mods\WhiteDoveLinQiyu",
    "LinglanNatural": r"D:\Steam\steamapps\common\RimWorld\Mods\Suzuran",
    "SmeltedLoongFull": r"D:\Steam\steamapps\workshop\content\294100\3578170180",
}

for band, mdir in mod_dirs.items():
    print(f"=== {band} ===")
    bodies = []
    apparels = []
    for dirpath, _, filenames in os.walk(mdir):
        dl = dirpath.lower()
        for fn in filenames:
            fl = fn.lower()
            if not fl.endswith("_south.png"):
                continue
            full = os.path.join(dirpath, fn)
            rel = os.path.relpath(full, mdir)
            if "naked" in fl or ("bod" in dl and "apparel" not in dl and "addon" not in dl and "bionic" not in dl and "mech" not in dl and "drone" not in dl and "child" not in fl and "baby" not in fl and "male" not in fl):
                if "child" not in fl and "baby" not in fl and "ghoul" not in fl and "mech" not in dl and "backpack" not in dl:
                    bodies.append(rel)
            elif "apparel" in dl and ("female" in fl or "thin" in fl or "body" in fl) and "child" not in fl and "baby" not in fl and "hat" not in dl and "head" not in dl and "boot" not in dl:
                apparels.append(rel)
    print("  Bodies:", bodies[:6])
    print("  Apparel:", apparels[:4])
