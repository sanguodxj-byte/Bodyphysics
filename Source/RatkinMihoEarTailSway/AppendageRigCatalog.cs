using System;
using System.Collections;
using System.Collections.Generic;
using System.Runtime.CompilerServices;
using UnityEngine;
using Verse;

namespace RatkinMihoEarTailSway
{
    public enum AppendageKind : byte
    {
        None = 0,

        // 1. Ratkin (NewRatkinPlus Solaris & FXZ)
        RatkinEarLeft = 1,
        RatkinEarRight = 2,
        RatkinTail = 3,

        // 2. Milira
        MiliraWingLeft = 4,
        MiliraWingRight = 5,
        MiliraAhoge = 6,

        // 3. Miho
        MihoEarViewerLeft = 7,
        MihoEarViewerRight = 8,
        MihoTailDroop = 9,
        MihoTailRaised = 10,

        // 4. Kiiro
        KiiroEarLeft = 11,
        KiiroEarRight = 12,
        KiiroTail = 13,

        // 5. Yuran
        YuranEarLeft = 14,
        YuranEarRight = 15,
        YuranTail = 16,

        // 6. Rabbie (Moonrabbit: Lop & Upright Ears + Cotton Tail)
        RabbieEarLopLeft = 17,
        RabbieEarLopRight = 18,
        RabbieEarUpLeft = 19,
        RabbieEarUpRight = 20,
        RabbieTail = 21,

        // 7. MoeLotl (Axolotl: External Gills + Aquatic Tail)
        MoeLotlGillLeft = 22,
        MoeLotlGillRight = 23,
        MoeLotlTail = 24,

        // 8. Moyo 2.0 (Antennae + Glow & Deep-sea Tail + Glow)
        MoyoAntennaLeft = 25,
        MoyoAntennaRight = 26,
        MoyoTail = 27,

        // 9. Wolfein
        WolfeinEarLeft = 28,
        WolfeinEarRight = 29,
        WolfeinTail = 30,

        // 10. Maru
        MaruEarLeft = 31,
        MaruEarRight = 32,
        MaruTail = 33,

        // 11. Mincho
        MinchoEar = 34,
        MinchoTopCurl = 35,

        // 12. Cinders of the Embergarden
        CinderFin = 36,

        // 13. Epona / Unicorn / Destrier
        EponaEarLeft = 37,
        EponaEarRight = 38,
        EponaTail = 39,

        // 14. Mugirl (Protected Benchmark)
        MugirlTail = 40,

        // 15. Vigil
        VigilDualEar = 41,

        // 16. Korossa
        KorossaEarLeft = 42,
        KorossaEarRight = 43,
        KorossaTail = 44,

        // 17. Tailin
        TailinEarLeft = 45,
        TailinEarRight = 46,
        TailinTail = 47,

        // 18. Draconis Koelime
        KoelimeWings = 48,
        KoelimeTail = 49,

        // 19. Nivarian
        NivarianTail = 50,

        // 20. Monolyn
        MonolynEarLeft = 51,
        MonolynEarRight = 52,
        MonolynTail = 53,

        // 21. Biotech Vanilla Xenotype Attachments (CatEars, FloppyEars, PigEars, FurryTail, SmoothTail)
        BiotechDualEar = 54,
        BiotechTail = 55,

        // 22. Generic HAR Fallback (Revia, Orassan, Anty, & other HAR races)
        GenericEarLeft = 56,
        GenericEarRight = 57,
        GenericDualEar = 58,
        GenericTail = 59,
        GenericWingLeft = 60,
        GenericWingRight = 61,

        // 23. Additional Multi-Race Appendages (MoeLotl Dual Gill, Cinders Radial Back Tentacles)
        MoeLotlDualGill = 62,
        CinderTentacle = 63,

        // 24. Kurin HAR Edition (Seioch.Kurin.HAR: Dual Fox Ears + Three Independent Fluffy Tails)
        KurinEarLeft = 65,
        KurinEarRight = 66,
        KurinTail1 = 67,
        KurinTail2 = 68,
        KurinTail3 = 69,

        // 25. Moosesian Race (Protected Benchmark: Fuzzy Moose Ears; Antlers stay rigid)
        MoosesianEarLeft = 70,
        MoosesianEarRight = 71,

        // 26. Precision-Split Multi-Layer & Newly Calibrated Race Appendages
        MiliraWingLeftBehind = 72,
        MiliraWingRightBehind = 73,
        WolfeinAhoge = 74,
        RabbieEarBackUpLeft = 75,
        RabbieEarBackUpRight = 76,
        RabbieEarBackLopLeft = 77,
        RabbieEarBackLopRight = 78,
        UnicornEarLeft = 79,
        UnicornEarRight = 80,
        EponaEarPlaneLeft = 81,
        EponaEarPlaneRight = 82,
        UnicornEarPlaneLeft = 83,
        UnicornEarPlaneRight = 84,
        SnowLeopardTail = 85,
        LinglanTail = 86,
        SmeltedLoongTail = 87,
        SmeltedLoongWings = 88,
        SmeltedLoongWingsFolded = 89,
        RavenDualEar = 90,
        RavenWingLayerA = 91,
        RavenWingLayerB = 92,
        RavenWingLayerC = 93,
        GenericDualWing = 94,

        // 27. Ayameduki Races (Silkiera, Zoichor, Outerm)
        AyaSilkieraDualEar = 95,
        AyaSilkieraTail = 96,
        AyaSilkieraTailQuality = 97,
        AyaSilkieraTailVixen = 98,
        AyaZoichorWings = 99,
        AyaOutermWings = 100,
        AyaOutermWingsEvolved = 101,
    }

    public enum AppendageSlot : byte
    {
        LeftEar = 0,
        RightEar = 1,
        Tail = 2,
        LeftWing = 3,
        RightWing = 4,
        DualSymmetricEar = 5,
        DualSymmetricWing = 6,
    }

    public readonly struct AppendageRigSpec
    {
        public readonly AppendageKind Kind;
        public readonly AppendageSlot Slot;
        public readonly Vector2 RootTexUV;
        public readonly Vector2 TipTexUV;
        public readonly float MaxRootRad;
        public readonly float MaxTipRad;
        public readonly bool IsDualSymmetric;
        public readonly bool IsValid;

        public AppendageRigSpec(
            AppendageKind kind,
            AppendageSlot slot,
            Vector2 rootTexUV,
            Vector2 tipTexUV,
            float maxRootDeg,
            float maxTipDeg,
            bool isDualSymmetric = false,
            bool isValid = true)
        {
            Kind = kind;
            Slot = slot;
            RootTexUV = rootTexUV;
            TipTexUV = tipTexUV;
            MaxRootRad = maxRootDeg * Mathf.Deg2Rad;
            MaxTipRad = maxTipDeg * Mathf.Deg2Rad;
            IsDualSymmetric = isDualSymmetric;
            IsValid = isValid;
        }
    }

    internal readonly struct PointerPairKey : IEquatable<PointerPairKey>
    {
        public readonly object A;
        public readonly object B;

        public PointerPairKey(object a, object b)
        {
            A = a;
            B = b;
        }

        public bool Equals(PointerPairKey other) => ReferenceEquals(A, other.A) && ReferenceEquals(B, other.B);

        public override bool Equals(object obj) => obj is PointerPairKey other && Equals(other);

        public override int GetHashCode() => (RuntimeHelpers.GetHashCode(A) * 397) ^ RuntimeHelpers.GetHashCode(B);
    }

    /// <summary>
    /// Classifies Ear, Tail, Wing, Gill, Antenna, Fin, Tentacle, and Ahoge render nodes across all installed RimWorld races
    /// plus Biotech xenotype attachments, providing pixel-calibrated (RootTexUV -> TipTexUV) soft-chain axes.
    /// </summary>
    public static class AppendageRigCatalog
    {
        private static readonly Dictionary<PointerPairKey, AppendageKind> NodeClassifyCache = new(1024);

        private static readonly string[] ExcludedKeywords =
        {
            "Horn", "Antler", "HeadAddon", "Halo", "Apparel", "outcloth", "Hood", "Glasses", "Toxmask",
            "Stump", "Broken", "Eyebrow", "Eye", "Mouth", "Face", "Skull", "Sleep", "Awake", "Kitsune/Body/"
        };

        public static void ClearRuntimeCache()
        {
            NodeClassifyCache.Clear();
        }

        public static bool IsSupportedPawn(Pawn pawn, PawnDrawParms parms)
        {
            if (pawn?.def == null || pawn.Dead || parms.rotDrawMode == RotDrawMode.Dessicated)
            {
                return false;
            }

            if (parms.Portrait || parms.flags.FlagSet(PawnRenderFlags.Cache) || parms.Statue)
            {
                return false;
            }

            return pawn.RaceProps != null && pawn.RaceProps.Humanlike;
        }

        public static bool IsMoeLotlGill(AppendageKind kind)
        {
            return kind == AppendageKind.MoeLotlGillLeft
                || kind == AppendageKind.MoeLotlGillRight
                || kind == AppendageKind.MoeLotlDualGill;
        }

        public static bool IsAhoge(AppendageKind kind)
        {
            return kind == AppendageKind.MiliraAhoge || kind == AppendageKind.WolfeinAhoge;
        }

        public static AppendageKind ClassifyBodyAddonDef(object addon)
        {
            if (addon == null)
            {
                return AppendageKind.None;
            }

            HarBridge.TryGetAddonConditionBodyPart(addon, out string partName, out string partLabel);
            string addonPath = HarBridge.GetAddonPath(addon);
            string addonName = HarBridge.GetAddonName(addon);
            bool alignWithHead = HarBridge.GetAddonAlignWithHead(addon);

            AppendageKind direct = ClassifyMetadata(
                addonPath,
                addonName,
                string.Empty,
                partName,
                partLabel,
                isBodyAddon: true,
                alignWithHead: alignWithHead);
            if (direct != AppendageKind.None)
            {
                return direct;
            }

            IList extList = HarBridge.GetAddonExtendedGraphics(addon);
            if (extList != null)
            {
                for (int i = 0; i < extList.Count; i++)
                {
                    AppendageKind extKind = ProbeExtendedGraphic(extList[i], addonName, partName, partLabel, alignWithHead);
                    if (extKind != AppendageKind.None)
                    {
                        return extKind;
                    }
                }
            }

            return AppendageKind.None;
        }

        private static AppendageKind ProbeExtendedGraphic(
            object ext,
            string addonName,
            string partName,
            string partLabel,
            bool alignWithHead)
        {
            if (ext == null)
            {
                return AppendageKind.None;
            }

            string extPath = HarBridge.GetExtendedGraphicPath(ext);
            if (!string.IsNullOrEmpty(extPath))
            {
                AppendageKind found = ClassifyMetadata(
                    extPath,
                    addonName,
                    extPath,
                    partName,
                    partLabel,
                    isBodyAddon: true,
                    alignWithHead: alignWithHead);
                if (found != AppendageKind.None)
                {
                    return found;
                }
            }

            IList childExts = HarBridge.GetExtendedGraphicChildren(ext);
            if (childExts != null)
            {
                for (int i = 0; i < childExts.Count; i++)
                {
                    AppendageKind nested = ProbeExtendedGraphic(childExts[i], addonName, partName, partLabel, alignWithHead);
                    if (nested != AppendageKind.None)
                    {
                        return nested;
                    }
                }
            }

            return AppendageKind.None;
        }

        public static AppendageKind ClassifyNode(PawnRenderNode node, Material mat)
        {
            if (PerfBenchProbe.Collecting) PerfBenchProbe.ClassifyCalls++;
            if (node == null)
            {
                return AppendageKind.None;
            }

            // Never deform apparel or head/body base nodes as appendages
            if (node is PawnRenderNode_Body || node is PawnRenderNode_Head || node is PawnRenderNode_Hair || node is PawnRenderNode_Apparel || node.apparel != null)
            {
                return AppendageKind.None;
            }

            PawnRenderNodeProperties props = node.Props;
            Texture mainTex = mat?.mainTexture;
            if (props != null)
            {
                var cacheKey = new PointerPairKey(props, mainTex);
                if (NodeClassifyCache.TryGetValue(cacheKey, out AppendageKind cached))
                {
                    if (PerfBenchProbe.Collecting) PerfBenchProbe.ClassifyCacheHits++;
                    return cached;
                }

                AppendageKind computed = ClassifyNodeUncached(node, props, mainTex);
                if (NodeClassifyCache.Count >= 4096)
                {
                    NodeClassifyCache.Clear();
                }
                NodeClassifyCache[cacheKey] = computed;
                return computed;
            }

            return ClassifyNodeUncached(node, null, mainTex);
        }

        private static AppendageKind ClassifyNodeUncached(PawnRenderNode node, PawnRenderNodeProperties props, Texture mainTex)
        {
            string addonPath = null;
            string partName = null;
            string partLabel = null;
            bool isBodyAddon = false;
            bool alignWithHead = false;

            if (HarBridge.IsBodyAddonNode(node))
            {
                isBodyAddon = true;
                if (HarBridge.TryGetAddonFromNode(node, out object addon))
                {
                    addonPath = HarBridge.GetAddonPath(addon);
                    alignWithHead = HarBridge.GetAddonAlignWithHead(addon);
                    HarBridge.TryGetAddonConditionBodyPart(addon, out partName, out partLabel);
                }
            }
            else if (node.gene != null)
            {
                // Universal Biotech gene appendage support (Alpha Genes, Big and Small, VRE, Anthrosonae, etc.)
                isBodyAddon = true;
                partName = node.gene.def?.defName;
                partLabel = props?.debugLabel;
                alignWithHead = props?.parentTagDef == RimWorld.PawnRenderNodeTagDefOf.Head;
            }

            string propTexPath = props?.texPath;
            string matTexName = mainTex?.name ?? string.Empty;
            return ClassifyMetadata(addonPath, propTexPath, matTexName, partName, partLabel, isBodyAddon, alignWithHead);
        }

        public static AppendageKind ClassifyMetadata(
            string addonPath,
            string propTexPath,
            string matTexName,
            string partName,
            string partLabel,
            bool isBodyAddon,
            bool alignWithHead)
        {
            string probe = addonPath;
            if (string.IsNullOrEmpty(probe)
                || probe.EndsWith("Blank", StringComparison.OrdinalIgnoreCase)
                || probe.StartsWith("Dummy/", StringComparison.OrdinalIgnoreCase)
                || probe.IndexOf("Invisible", StringComparison.OrdinalIgnoreCase) >= 0)
            {
                probe = !string.IsNullOrEmpty(propTexPath) ? propTexPath : matTexName;
            }

            if (string.IsNullOrEmpty(probe) && string.IsNullOrEmpty(matTexName))
            {
                return AppendageKind.None;
            }
            if (string.Equals(matTexName, "no", StringComparison.OrdinalIgnoreCase))
            {
                return AppendageKind.None;
            }

            for (int i = 0; i < ExcludedKeywords.Length; i++)
            {
                if (Contains3(addonPath, propTexPath, matTexName, ExcludedKeywords[i]))
                {
                    return AppendageKind.None;
                }
            }
            if (Contains3(addonPath, propTexPath, matTexName, "Hair") && !Contains3(addonPath, propTexPath, matTexName, "Ahoge"))
            {
                return AppendageKind.None;
            }

            // --- 1. Ratkin ---
            if (ContainsAnyIn3(addonPath, propTexPath, matTexName, "RK_Texture_EarLeft", "RK_EarLeft"))
                return AppendageKind.RatkinEarLeft;
            if (ContainsAnyIn3(addonPath, propTexPath, matTexName, "RK_Texture_EarRight", "RK_EarRight"))
                return AppendageKind.RatkinEarRight;
            if (ContainsAnyIn3(addonPath, propTexPath, matTexName, "RK_Texture_Tail", "RK_Tail"))
                return AppendageKind.RatkinTail;

            // --- Crown Ahoge (Wolfein taller tuft vs Milira/Kiiro crown tuft) ---
            if (Contains3(addonPath, propTexPath, matTexName, "Ahoge"))
            {
                if (Contains3(addonPath, propTexPath, matTexName, "Wolfein"))
                    return AppendageKind.WolfeinAhoge;
                return AppendageKind.MiliraAhoge;
            }

            // --- 2. Milira (Front vs Behind 4-Wing Split) ---
            if (Contains3(addonPath, propTexPath, matTexName, "Milira")
                || Contains3(addonPath, propTexPath, matTexName, "LeftWing")
                || Contains3(addonPath, propTexPath, matTexName, "RightWing"))
            {
                if (Contains3(addonPath, propTexPath, matTexName, "LeftWingBehind"))
                    return AppendageKind.MiliraWingLeftBehind;
                if (Contains3(addonPath, propTexPath, matTexName, "RightWingBehind"))
                    return AppendageKind.MiliraWingRightBehind;
                if (Contains3(addonPath, propTexPath, matTexName, "LeftWing"))
                    return AppendageKind.MiliraWingLeft;
                if (Contains3(addonPath, propTexPath, matTexName, "RightWing"))
                    return AppendageKind.MiliraWingRight;
            }

            // --- 3. Miho ---
            if (Contains3(addonPath, propTexPath, matTexName, "Miho/"))
            {
                if (Contains3(addonPath, propTexPath, matTexName, "EarLeft"))
                    return AppendageKind.MihoEarViewerLeft;
                if (Contains3(addonPath, propTexPath, matTexName, "EarRight"))
                    return AppendageKind.MihoEarViewerRight;
                if (Contains3(addonPath, propTexPath, matTexName, "TailMoving"))
                    return AppendageKind.MihoTailRaised;
                if (Contains3(addonPath, propTexPath, matTexName, "/Tail") || (!string.IsNullOrEmpty(matTexName) && matTexName.StartsWith("Tail", StringComparison.OrdinalIgnoreCase)))
                    return AppendageKind.MihoTailDroop;
            }

            // --- 4. Kiiro ---
            if (Contains3(addonPath, propTexPath, matTexName, "Kiiro/Addon/"))
            {
                if (Contains3(addonPath, propTexPath, matTexName, "LeftEar"))
                    return AppendageKind.KiiroEarLeft;
                if (Contains3(addonPath, propTexPath, matTexName, "RightEar"))
                    return AppendageKind.KiiroEarRight;
                if (Contains3(addonPath, propTexPath, matTexName, "Tail"))
                    return AppendageKind.KiiroTail;
            }

            // --- 5. Yuran ---
            if (Contains3(addonPath, propTexPath, matTexName, "YR_earL"))
                return AppendageKind.YuranEarLeft;
            if (Contains3(addonPath, propTexPath, matTexName, "YR_earR"))
                return AppendageKind.YuranEarRight;
            if (Contains3(addonPath, propTexPath, matTexName, "YR_tail"))
                return AppendageKind.YuranTail;

            // --- 6. Rabbie (Front LA/RA vs Side-Only Back LB/RB + Upright 1/2 vs Lop) ---
            if (Contains3(addonPath, propTexPath, matTexName, "RBEarLB"))
                return (Contains3(addonPath, propTexPath, matTexName, "1") || Contains3(addonPath, propTexPath, matTexName, "2"))
                    ? AppendageKind.RabbieEarBackUpLeft
                    : AppendageKind.RabbieEarBackLopLeft;
            if (Contains3(addonPath, propTexPath, matTexName, "RBEarRB"))
                return (Contains3(addonPath, propTexPath, matTexName, "1") || Contains3(addonPath, propTexPath, matTexName, "2"))
                    ? AppendageKind.RabbieEarBackUpRight
                    : AppendageKind.RabbieEarBackLopRight;
            if (Contains3(addonPath, propTexPath, matTexName, "RBEarL"))
                return (Contains3(addonPath, propTexPath, matTexName, "1") || Contains3(addonPath, propTexPath, matTexName, "2"))
                    ? AppendageKind.RabbieEarUpLeft
                    : AppendageKind.RabbieEarLopLeft;
            if (Contains3(addonPath, propTexPath, matTexName, "RBEarR"))
                return (Contains3(addonPath, propTexPath, matTexName, "1") || Contains3(addonPath, propTexPath, matTexName, "2"))
                    ? AppendageKind.RabbieEarUpRight
                    : AppendageKind.RabbieEarLopRight;
            if (Contains3(addonPath, propTexPath, matTexName, "RBTail"))
                return AppendageKind.RabbieTail;

            // --- 7. MoeLotl (Axolotl) ---
            if (Contains3(addonPath, propTexPath, matTexName, "Axolotl_GillLeft"))
                return AppendageKind.MoeLotlGillLeft;
            if (Contains3(addonPath, propTexPath, matTexName, "Axolotl_GillRight"))
                return AppendageKind.MoeLotlGillRight;
            if (Contains3(addonPath, propTexPath, matTexName, "Axolotl_Gill"))
                return AppendageKind.MoeLotlDualGill;
            if (Contains3(addonPath, propTexPath, matTexName, "Axolotl_Tail"))
                return AppendageKind.MoeLotlTail;

            // --- 8. Moyo 2.0 (Base + Bioluminescent Glow layers synchronized!) ---
            if (Contains3(addonPath, propTexPath, matTexName, "Atenna"))
            {
                if (Contains3(addonPath, propTexPath, matTexName, "Left"))
                    return AppendageKind.MoyoAntennaLeft;
                if (Contains3(addonPath, propTexPath, matTexName, "Right"))
                    return AppendageKind.MoyoAntennaRight;
            }
            if (ContainsAnyIn3(addonPath, propTexPath, matTexName, "MoyoTail", "ChemSkinTail", "MoyoWalkinTail"))
                return AppendageKind.MoyoTail;

            // --- 9. Wolfein ---
            if (Contains3(addonPath, propTexPath, matTexName, "Wolfein/"))
            {
                if (ContainsAnyIn3(addonPath, propTexPath, matTexName, "Ear_left", "MechanicalEarL"))
                    return AppendageKind.WolfeinEarLeft;
                if (ContainsAnyIn3(addonPath, propTexPath, matTexName, "Ear_right", "MechanicalEarR"))
                    return AppendageKind.WolfeinEarRight;
                if (ContainsAnyIn3(addonPath, propTexPath, matTexName, "Tail/", "MechinalTail"))
                    return AppendageKind.WolfeinTail;
            }

            // --- 10. Maru ---
            if (Contains3(addonPath, propTexPath, matTexName, "MRleftEar"))
                return AppendageKind.MaruEarLeft;
            if (Contains3(addonPath, propTexPath, matTexName, "MRrightEar"))
                return AppendageKind.MaruEarRight;
            if (Contains3(addonPath, propTexPath, matTexName, "MRTail"))
                return AppendageKind.MaruTail;

            // --- 11. Mincho ---
            if (Contains3(addonPath, propTexPath, matTexName, "Mincho_") && Contains3(addonPath, propTexPath, matTexName, "/Ear"))
                return AppendageKind.MinchoEar;

            // --- 12. Cinders ---
            if (Contains3(addonPath, propTexPath, matTexName, "CinderFin"))
                return AppendageKind.CinderFin;
            if (Contains3(addonPath, propTexPath, matTexName, "CinderTentacle"))
                return AppendageKind.CinderTentacle;

            // --- 13. Epona / Unicorn / Destrier (Upright vs Plane + Unicorn Mirrored North Split) ---
            if (Contains3(addonPath, propTexPath, matTexName, "UnicornAddons/EarsLeftPlane"))
                return AppendageKind.UnicornEarPlaneLeft;
            if (Contains3(addonPath, propTexPath, matTexName, "UnicornAddons/EarsRightPlane"))
                return AppendageKind.UnicornEarPlaneRight;
            if (Contains3(addonPath, propTexPath, matTexName, "UnicornAddons/EarsLeft"))
                return AppendageKind.UnicornEarLeft;
            if (Contains3(addonPath, propTexPath, matTexName, "UnicornAddons/EarsRight"))
                return AppendageKind.UnicornEarRight;
            if (Contains3(addonPath, propTexPath, matTexName, "Addons/EarsLeftPlane"))
                return AppendageKind.EponaEarPlaneLeft;
            if (Contains3(addonPath, propTexPath, matTexName, "Addons/EarsRightPlane"))
                return AppendageKind.EponaEarPlaneRight;
            if (Contains3(addonPath, propTexPath, matTexName, "Addons/EarsLeft"))
                return AppendageKind.EponaEarLeft;
            if (Contains3(addonPath, propTexPath, matTexName, "Addons/EarsRight"))
                return AppendageKind.EponaEarRight;
            if (ContainsAnyIn3(addonPath, propTexPath, matTexName, "HorseTail", "DestrierTail"))
                return AppendageKind.EponaTail;

            // --- 14. Mugirl (Protected Benchmark) ---
            if (Contains3(addonPath, propTexPath, matTexName, "Mugirl/Tail"))
                return AppendageKind.MugirlTail;

            // --- 15. Vigil (Guard blank earless Ear.png; sway pointed Ear1/Ear2/Ear3) ---
            if (Contains3(addonPath, propTexPath, matTexName, "VigilRace/Ear"))
            {
                if (!string.IsNullOrEmpty(matTexName)
                    && (matTexName.Equals("Ear", StringComparison.OrdinalIgnoreCase)
                        || matTexName.StartsWith("Ear_", StringComparison.OrdinalIgnoreCase)))
                {
                    return AppendageKind.None;
                }
                return AppendageKind.VigilDualEar;
            }

            // --- 16. Korossa ---
            if (Contains3(addonPath, propTexPath, matTexName, "Korossa_EarLeft"))
                return AppendageKind.KorossaEarLeft;
            if (Contains3(addonPath, propTexPath, matTexName, "Korossa_EarRight"))
                return AppendageKind.KorossaEarRight;
            if (Contains3(addonPath, propTexPath, matTexName, "KorossaTail"))
                return AppendageKind.KorossaTail;

            // --- 17. Tailin ---
            if (Contains3(addonPath, propTexPath, matTexName, "Tailin_Ear_Left"))
                return AppendageKind.TailinEarLeft;
            if (Contains3(addonPath, propTexPath, matTexName, "Tailin_Ear_Right"))
                return AppendageKind.TailinEarRight;
            if (Contains3(addonPath, propTexPath, matTexName, "Tailin_Tail"))
                return AppendageKind.TailinTail;

            // --- 18. Draconis Koelime ---
            if (Contains3(addonPath, propTexPath, matTexName, "Koelime_Wings"))
                return AppendageKind.KoelimeWings;
            if (Contains3(addonPath, propTexPath, matTexName, "Koelime_Tail"))
                return AppendageKind.KoelimeTail;

            // --- 19. Nivarian ---
            if (Contains3(addonPath, propTexPath, matTexName, "NivarianTail"))
                return AppendageKind.NivarianTail;

            // --- 20. Monolyn (Terminus head pylons stay rigid; surgical auxiliary tail MNTail sways) ---
            if (Contains3(addonPath, propTexPath, matTexName, "Monolyn/") && Contains3(addonPath, propTexPath, matTexName, "Implants/Tail"))
                return AppendageKind.MonolynTail;

            // --- 20c. Moosesian Race (Protected Benchmark: Moose Ears; Antlers excluded above) ---
            if (ContainsAnyIn3(addonPath, propTexPath, matTexName, "Moosesian/Ear/MS_EarL", "MS_EarL"))
                return AppendageKind.MoosesianEarLeft;
            if (ContainsAnyIn3(addonPath, propTexPath, matTexName, "Moosesian/Ear/MS_EarR", "MS_EarR"))
                return AppendageKind.MoosesianEarRight;

            // --- 20d. WhiteDove SnowLeopard, Linglan (Suzuran), & SmeltedLoong ---
            if (Contains3(addonPath, propTexPath, matTexName, "SnowLeopard/Addons/Tail"))
                return AppendageKind.SnowLeopardTail;
            if (Contains3(addonPath, propTexPath, matTexName, "Linglan_Tail") || Contains3(addonPath, propTexPath, matTexName, "Linglan/Tails/"))
                return AppendageKind.LinglanTail;
            if (ContainsAnyIn3(addonPath, propTexPath, matTexName, "SmeltedLoongTail", "ForgingDragonTail"))
                return AppendageKind.SmeltedLoongTail;
            if (Contains3(addonPath, propTexPath, matTexName, "NY_PeregrineWingsFolded"))
                return AppendageKind.SmeltedLoongWingsFolded;
            if (Contains3(addonPath, propTexPath, matTexName, "NY_PeregrineWings"))
                return AppendageKind.SmeltedLoongWings;

            // --- 20e. Raven Race - Embers in Shadow (ZuoYao.RavenRace) ---
            if (ContainsAnyIn3(addonPath, propTexPath, matTexName, "RavenEar_Base", "RavenEar_Back"))
                return AppendageKind.RavenDualEar;
            if (ContainsAnyIn3(addonPath, propTexPath, matTexName, "RavenWing_LayerA", "AyayaWing_LayerA"))
                return AppendageKind.RavenWingLayerA;
            if (ContainsAnyIn3(addonPath, propTexPath, matTexName, "RavenWing_LayerB", "AyayaWing_LayerB"))
                return AppendageKind.RavenWingLayerB;
            if (ContainsAnyIn3(addonPath, propTexPath, matTexName, "RavenWing_LayerC", "AyayaWing_LayerC"))
                return AppendageKind.RavenWingLayerC;

            // --- 20f. Ayameduki Races (Silkiera, Zoichor, Outerm) ---
            if (ContainsAnyIn3(addonPath, propTexPath, matTexName, "HAR_SK/body_P/Ear", "SKEar")
                || Contains(partName, "Silkiera_Ear"))
                return AppendageKind.AyaSilkieraDualEar;
            if (Contains3(addonPath, propTexPath, matTexName, "HAR_SK/body_P/Tail_c"))
                return AppendageKind.AyaSilkieraTailVixen;
            if (Contains3(addonPath, propTexPath, matTexName, "HAR_SK/body_P/Tail_b"))
                return AppendageKind.AyaSilkieraTailQuality;
            if (ContainsAnyIn3(addonPath, propTexPath, matTexName, "HAR_SK/body_P/Tail", "SKTail")
                || Contains(partName, "Silkiera_Tail"))
                return AppendageKind.AyaSilkieraTail;
            if (Contains3(addonPath, propTexPath, matTexName, "HAR_ZC/body_P/Wing")
                || Contains(partName, "Zoichor_Wing"))
                return AppendageKind.AyaZoichorWings;
            if (ContainsAnyIn3(addonPath, propTexPath, matTexName, "HAR_OT/body_P/Wing/OTWing_z", "OTWing_z"))
                return AppendageKind.AyaOutermWingsEvolved;
            if (ContainsAnyIn3(addonPath, propTexPath, matTexName, "HAR_OT/body_P/Wing", "OTWing")
                || Contains(partName, "Outerm_Wing"))
                return AppendageKind.AyaOutermWings;

            // --- 20b. Kurin HAR Edition (Seioch.Kurin.HAR) ---
            if (Contains3(addonPath, propTexPath, matTexName, "Kurin/")
                || ContainsAnyIn3(addonPath, propTexPath, matTexName, "DRNTFEarL", "DRNTFEarR", "MechanitorEar_"))
            {
                if (ContainsAnyIn3(addonPath, propTexPath, matTexName, "Ear/Left", "EarChild/Left", "DRNTFEarL", "MechanitorEar_Left"))
                    return AppendageKind.KurinEarLeft;
                if (ContainsAnyIn3(addonPath, propTexPath, matTexName, "Ear/Right", "EarChild/Right", "DRNTFEarR", "MechanitorEar_Right"))
                    return AppendageKind.KurinEarRight;
                if (Contains3(addonPath, propTexPath, matTexName, "Tail"))
                {
                    if (Contains(matTexName, "Texture2") || Contains3(addonPath, propTexPath, matTexName, "/Texture2"))
                        return AppendageKind.KurinTail2;
                    if (Contains(matTexName, "Texture3") || Contains3(addonPath, propTexPath, matTexName, "/Texture3"))
                        return AppendageKind.KurinTail3;
                    return AppendageKind.KurinTail1;
                }
            }

            // --- 21. Vanilla Biotech Xenotype Attachments ---
            if (ContainsAnyIn3(addonPath, propTexPath, matTexName, "HeadAttachments/CatEars", "HeadAttachments/FloppyEars", "HeadAttachments/PigEars"))
                return AppendageKind.BiotechDualEar;
            if (ContainsAnyIn3(addonPath, propTexPath, matTexName, "BodyAttachments/FurryTail", "BodyAttachments/SmoothTail"))
                return AppendageKind.BiotechTail;

            // --- 22. Generic HAR Race Fallback (Revia, Orassan, Anty, & sub-mods) ---
            if (isBodyAddon)
            {
                if (ContainsAnyIn5(addonPath, propTexPath, matTexName, partName, partLabel, "Ear", "Antenna", "Atenna", "Feeler", "Gill"))
                {
                    if (Contains5(addonPath, propTexPath, matTexName, partName, partLabel, "Left"))
                        return AppendageKind.GenericEarLeft;
                    if (Contains5(addonPath, propTexPath, matTexName, partName, partLabel, "Right"))
                        return AppendageKind.GenericEarRight;
                    return alignWithHead ? AppendageKind.GenericDualEar : AppendageKind.None;
                }
                if (Contains5(addonPath, propTexPath, matTexName, partName, partLabel, "Wing"))
                {
                    if (Contains5(addonPath, propTexPath, matTexName, partName, partLabel, "Left"))
                        return AppendageKind.GenericWingLeft;
                    if (Contains5(addonPath, propTexPath, matTexName, partName, partLabel, "Right"))
                        return AppendageKind.GenericWingRight;
                    return AppendageKind.GenericDualWing;
                }
                if (!alignWithHead && Contains5(addonPath, propTexPath, matTexName, partName, partLabel, "Tail"))
                {
                    return AppendageKind.GenericTail;
                }
            }

            return AppendageKind.None;
        }

        public static AppendageRigSpec ResolveSpec(AppendageKind kind, Rot4 facing, bool flipped)
        {
            switch (kind)
            {
                // --- 1. Ratkin (Covers Solaris & FXZ NewRatkinPlus) ---
                case AppendageKind.RatkinEarLeft:
                    if (facing == Rot4.South) return Spec(kind, AppendageSlot.LeftEar, 0.605f, 0.435f, 0.765f, 0.625f, 6.8f, 11.0f);
                    if (facing == Rot4.North) return Spec(kind, AppendageSlot.LeftEar, 0.395f, 0.455f, 0.225f, 0.645f, 6.8f, 11.0f);
                    if (facing == Rot4.West && !flipped) return Spec(kind, AppendageSlot.LeftEar, 0.475f, 0.435f, 0.515f, 0.595f, 6.8f, 11.0f);
                    return Spec(kind, AppendageSlot.LeftEar, 0.525f, 0.395f, 0.480f, 0.575f, 6.8f, 11.0f);

                case AppendageKind.RatkinEarRight:
                    if (facing == Rot4.South) return Spec(kind, AppendageSlot.RightEar, 0.395f, 0.435f, 0.235f, 0.625f, 6.8f, 11.0f);
                    if (facing == Rot4.North) return Spec(kind, AppendageSlot.RightEar, 0.605f, 0.455f, 0.775f, 0.645f, 6.8f, 11.0f);
                    if (facing == Rot4.West && !flipped) return Spec(kind, AppendageSlot.RightEar, 0.475f, 0.435f, 0.515f, 0.595f, 6.8f, 11.0f);
                    return Spec(kind, AppendageSlot.RightEar, 0.525f, 0.395f, 0.480f, 0.575f, 6.8f, 11.0f);

                case AppendageKind.RatkinTail:
                    if (facing == Rot4.South) return default;
                    if (facing == Rot4.North) return Spec(kind, AppendageSlot.Tail, 0.512f, 0.655f, 0.480f, 0.390f, 7.2f, 13.0f);
                    return Spec(kind, AppendageSlot.Tail, 0.655f, 0.595f, 0.355f, 0.490f, 7.2f, 13.0f);

                // --- 2. Milira (4-Wing Front vs Behind Split + Blank Side Guards) ---
                case AppendageKind.MiliraWingLeft:
                    if (facing == Rot4.East) return default;
                    if (facing == Rot4.South) return Spec(kind, AppendageSlot.LeftWing, 0.685f, 0.535f, 0.520f, 0.165f, 4.5f, 8.2f);
                    if (facing == Rot4.North) return Spec(kind, AppendageSlot.LeftWing, 0.365f, 0.365f, 0.495f, 0.190f, 4.5f, 8.2f);
                    if (facing == Rot4.West && !flipped) return Spec(kind, AppendageSlot.LeftWing, 0.425f, 0.495f, 0.545f, 0.165f, 4.5f, 8.2f);
                    return Spec(kind, AppendageSlot.LeftWing, 0.575f, 0.495f, 0.455f, 0.165f, 4.5f, 8.2f);

                case AppendageKind.MiliraWingRight:
                    if (facing == Rot4.West) return default;
                    if (facing == Rot4.South) return Spec(kind, AppendageSlot.RightWing, 0.315f, 0.535f, 0.465f, 0.165f, 4.5f, 8.2f);
                    if (facing == Rot4.North) return Spec(kind, AppendageSlot.RightWing, 0.635f, 0.365f, 0.505f, 0.190f, 4.5f, 8.2f);
                    return Spec(kind, AppendageSlot.RightWing, 0.575f, 0.485f, 0.445f, 0.175f, 4.5f, 8.2f);

                case AppendageKind.MiliraWingLeftBehind:
                    if (facing == Rot4.West) return default;
                    if (facing == Rot4.South) return Spec(kind, AppendageSlot.LeftWing, 0.555f, 0.455f, 0.745f, 0.565f, 4.5f, 8.2f);
                    if (facing == Rot4.North) return Spec(kind, AppendageSlot.LeftWing, 0.475f, 0.465f, 0.215f, 0.135f, 4.5f, 8.2f);
                    return Spec(kind, AppendageSlot.LeftWing, 0.485f, 0.455f, 0.665f, 0.085f, 4.5f, 8.2f);

                case AppendageKind.MiliraWingRightBehind:
                    if (facing == Rot4.East) return default;
                    if (facing == Rot4.South) return Spec(kind, AppendageSlot.RightWing, 0.445f, 0.455f, 0.255f, 0.565f, 4.5f, 8.2f);
                    if (facing == Rot4.North) return Spec(kind, AppendageSlot.RightWing, 0.525f, 0.465f, 0.785f, 0.135f, 4.5f, 8.2f);
                    if (facing == Rot4.West && !flipped) return Spec(kind, AppendageSlot.RightWing, 0.515f, 0.455f, 0.335f, 0.085f, 4.5f, 8.2f);
                    return Spec(kind, AppendageSlot.RightWing, 0.485f, 0.455f, 0.665f, 0.085f, 4.5f, 8.2f);

                case AppendageKind.MiliraAhoge:
                    return Spec(kind, AppendageSlot.RightEar, 0.500f, 0.648f, 0.502f, 0.704f, 7.5f, 13.0f);

                case AppendageKind.WolfeinAhoge:
                    if (facing == Rot4.South || facing == Rot4.North)
                        return Spec(kind, AppendageSlot.RightEar, 0.505f, 0.665f, 0.515f, 0.775f, 7.2f, 12.5f);
                    return Spec(kind, AppendageSlot.RightEar, 0.525f, 0.665f, 0.560f, 0.775f, 7.2f, 12.5f);

                // --- 3. Miho ---
                case AppendageKind.MihoEarViewerLeft:
                    if (facing == Rot4.South) return Spec(kind, AppendageSlot.RightEar, 0.435f, 0.575f, 0.305f, 0.740f, 6.0f, 10.0f);
                    if (facing == Rot4.North) return Spec(kind, AppendageSlot.RightEar, 0.575f, 0.585f, 0.680f, 0.785f, 6.0f, 10.0f);
                    if (facing == Rot4.West && !flipped) return Spec(kind, AppendageSlot.RightEar, 0.405f, 0.605f, 0.250f, 0.695f, 6.0f, 10.0f);
                    return Spec(kind, AppendageSlot.RightEar, 0.565f, 0.585f, 0.420f, 0.765f, 6.0f, 10.0f);

                case AppendageKind.MihoEarViewerRight:
                    if (facing == Rot4.South) return Spec(kind, AppendageSlot.LeftEar, 0.565f, 0.575f, 0.695f, 0.740f, 6.0f, 10.0f);
                    if (facing == Rot4.North) return Spec(kind, AppendageSlot.LeftEar, 0.425f, 0.585f, 0.320f, 0.785f, 6.0f, 10.0f);
                    if (facing == Rot4.West && !flipped) return Spec(kind, AppendageSlot.LeftEar, 0.435f, 0.585f, 0.580f, 0.765f, 6.0f, 10.0f);
                    return Spec(kind, AppendageSlot.LeftEar, 0.595f, 0.605f, 0.750f, 0.695f, 6.0f, 10.0f);

                case AppendageKind.MihoTailDroop:
                    if (facing == Rot4.South) return Spec(kind, AppendageSlot.Tail, 0.435f, 0.455f, 0.355f, 0.045f, 5.8f, 10.5f);
                    if (facing == Rot4.North) return Spec(kind, AppendageSlot.Tail, 0.495f, 0.455f, 0.545f, 0.045f, 5.8f, 10.5f);
                    return Spec(kind, AppendageSlot.Tail, 0.420f, 0.490f, 0.120f, 0.250f, 5.8f, 10.5f);

                case AppendageKind.MihoTailRaised:
                    if (facing == Rot4.South) return Spec(kind, AppendageSlot.Tail, 0.485f, 0.395f, 0.485f, 0.825f, 5.8f, 10.5f);
                    if (facing == Rot4.North) return Spec(kind, AppendageSlot.Tail, 0.515f, 0.395f, 0.515f, 0.825f, 5.8f, 10.5f);
                    return Spec(kind, AppendageSlot.Tail, 0.435f, 0.455f, 0.085f, 0.485f, 5.8f, 10.5f);

                // --- 4. Kiiro (Blank Opposite Side Guards) ---
                case AppendageKind.KiiroEarLeft:
                    if (facing == Rot4.East) return default;
                    if (facing == Rot4.South) return Spec(kind, AppendageSlot.LeftEar, 0.535f, 0.585f, 0.620f, 0.690f, 6.2f, 10.5f);
                    if (facing == Rot4.North) return Spec(kind, AppendageSlot.LeftEar, 0.465f, 0.585f, 0.380f, 0.690f, 6.2f, 10.5f);
                    if (facing == Rot4.West && !flipped) return Spec(kind, AppendageSlot.LeftEar, 0.515f, 0.585f, 0.445f, 0.695f, 6.2f, 10.5f);
                    return Spec(kind, AppendageSlot.LeftEar, 0.485f, 0.585f, 0.555f, 0.695f, 6.2f, 10.5f);

                case AppendageKind.KiiroEarRight:
                    if (facing == Rot4.West) return default;
                    if (facing == Rot4.South) return Spec(kind, AppendageSlot.RightEar, 0.465f, 0.585f, 0.380f, 0.690f, 6.2f, 10.5f);
                    if (facing == Rot4.North) return Spec(kind, AppendageSlot.RightEar, 0.535f, 0.585f, 0.620f, 0.690f, 6.2f, 10.5f);
                    return Spec(kind, AppendageSlot.RightEar, 0.485f, 0.585f, 0.550f, 0.695f, 6.2f, 10.5f);

                case AppendageKind.KiiroTail:
                    if (facing == Rot4.South) return default;
                    if (facing == Rot4.North) return Spec(kind, AppendageSlot.Tail, 0.495f, 0.395f, 0.505f, 0.175f, 6.8f, 12.0f);
                    return Spec(kind, AppendageSlot.Tail, 0.455f, 0.390f, 0.175f, 0.200f, 6.8f, 12.0f);

                // --- 5. Yuran ---
                case AppendageKind.YuranEarLeft:
                    if (facing == Rot4.South) return Spec(kind, AppendageSlot.LeftEar, 0.545f, 0.560f, 0.660f, 0.765f, 6.0f, 10.2f);
                    if (facing == Rot4.North) return Spec(kind, AppendageSlot.LeftEar, 0.455f, 0.560f, 0.340f, 0.765f, 6.0f, 10.2f);
                    if (facing == Rot4.West && !flipped) return Spec(kind, AppendageSlot.LeftEar, 0.435f, 0.580f, 0.495f, 0.775f, 6.0f, 10.2f);
                    return Spec(kind, AppendageSlot.LeftEar, 0.620f, 0.595f, 0.655f, 0.770f, 6.0f, 10.2f);

                case AppendageKind.YuranEarRight:
                    if (facing == Rot4.South) return Spec(kind, AppendageSlot.RightEar, 0.455f, 0.560f, 0.340f, 0.765f, 6.0f, 10.2f);
                    if (facing == Rot4.North) return Spec(kind, AppendageSlot.RightEar, 0.545f, 0.560f, 0.660f, 0.765f, 6.0f, 10.2f);
                    if (facing == Rot4.West && !flipped) return Spec(kind, AppendageSlot.RightEar, 0.380f, 0.595f, 0.345f, 0.770f, 6.0f, 10.2f);
                    return Spec(kind, AppendageSlot.RightEar, 0.565f, 0.580f, 0.505f, 0.775f, 6.0f, 10.2f);

                case AppendageKind.YuranTail:
                    if (facing == Rot4.South) return default;
                    if (facing == Rot4.North) return Spec(kind, AppendageSlot.Tail, 0.500f, 0.365f, 0.500f, 0.250f, 5.5f, 9.5f);
                    return Spec(kind, AppendageSlot.Tail, 0.415f, 0.355f, 0.300f, 0.280f, 5.5f, 9.5f);

                // --- 6. Rabbie (Front LA/RA vs Side-Only Back LB/RB + Upright vs Lop) ---
                case AppendageKind.RabbieEarLopLeft:
                    if (facing == Rot4.East) return default;
                    if (facing == Rot4.South) return Spec(kind, AppendageSlot.LeftEar, 0.555f, 0.655f, 0.760f, 0.475f, 6.5f, 11.5f);
                    if (facing == Rot4.North) return Spec(kind, AppendageSlot.LeftEar, 0.445f, 0.655f, 0.240f, 0.475f, 6.5f, 11.5f);
                    if (facing == Rot4.West && !flipped) return Spec(kind, AppendageSlot.LeftEar, 0.595f, 0.655f, 0.265f, 0.585f, 6.5f, 11.5f);
                    return Spec(kind, AppendageSlot.LeftEar, 0.405f, 0.655f, 0.735f, 0.585f, 6.5f, 11.5f);

                case AppendageKind.RabbieEarLopRight:
                    if (facing == Rot4.West) return default;
                    if (facing == Rot4.South) return Spec(kind, AppendageSlot.RightEar, 0.445f, 0.655f, 0.240f, 0.475f, 6.5f, 11.5f);
                    if (facing == Rot4.North) return Spec(kind, AppendageSlot.RightEar, 0.555f, 0.655f, 0.760f, 0.475f, 6.5f, 11.5f);
                    return Spec(kind, AppendageSlot.RightEar, 0.405f, 0.655f, 0.735f, 0.585f, 6.5f, 11.5f);

                case AppendageKind.RabbieEarUpLeft:
                    if (facing == Rot4.East) return default;
                    if (facing == Rot4.South) return Spec(kind, AppendageSlot.LeftEar, 0.550f, 0.600f, 0.675f, 0.895f, 6.2f, 10.8f);
                    if (facing == Rot4.North) return Spec(kind, AppendageSlot.LeftEar, 0.450f, 0.600f, 0.325f, 0.895f, 6.2f, 10.8f);
                    if (facing == Rot4.West && !flipped) return Spec(kind, AppendageSlot.LeftEar, 0.595f, 0.610f, 0.460f, 0.895f, 6.2f, 10.8f);
                    return Spec(kind, AppendageSlot.LeftEar, 0.405f, 0.610f, 0.540f, 0.895f, 6.2f, 10.8f);

                case AppendageKind.RabbieEarUpRight:
                    if (facing == Rot4.West) return default;
                    if (facing == Rot4.South) return Spec(kind, AppendageSlot.RightEar, 0.450f, 0.600f, 0.325f, 0.895f, 6.2f, 10.8f);
                    if (facing == Rot4.North) return Spec(kind, AppendageSlot.RightEar, 0.550f, 0.600f, 0.675f, 0.895f, 6.2f, 10.8f);
                    return Spec(kind, AppendageSlot.RightEar, 0.405f, 0.610f, 0.540f, 0.895f, 6.2f, 10.8f);

                case AppendageKind.RabbieEarBackUpLeft:
                    if (facing != Rot4.East) return default;
                    return Spec(kind, AppendageSlot.LeftEar, 0.485f, 0.620f, 0.715f, 0.825f, 6.2f, 10.8f);

                case AppendageKind.RabbieEarBackUpRight:
                    if (facing != Rot4.West) return default;
                    if (!flipped) return Spec(kind, AppendageSlot.RightEar, 0.515f, 0.620f, 0.285f, 0.825f, 6.2f, 10.8f);
                    return Spec(kind, AppendageSlot.RightEar, 0.485f, 0.620f, 0.715f, 0.825f, 6.2f, 10.8f);

                case AppendageKind.RabbieEarBackLopLeft:
                    if (facing != Rot4.East) return default;
                    return Spec(kind, AppendageSlot.LeftEar, 0.485f, 0.665f, 0.765f, 0.515f, 6.5f, 11.5f);

                case AppendageKind.RabbieEarBackLopRight:
                    if (facing != Rot4.West) return default;
                    if (!flipped) return Spec(kind, AppendageSlot.RightEar, 0.515f, 0.665f, 0.235f, 0.515f, 6.5f, 11.5f);
                    return Spec(kind, AppendageSlot.RightEar, 0.485f, 0.665f, 0.765f, 0.515f, 6.5f, 11.5f);

                case AppendageKind.RabbieTail:
                    if (facing == Rot4.South) return default;
                    if (facing == Rot4.North) return Spec(kind, AppendageSlot.Tail, 0.500f, 0.465f, 0.500f, 0.355f, 5.0f, 8.5f);
                    return Spec(kind, AppendageSlot.Tail, 0.390f, 0.425f, 0.320f, 0.350f, 5.0f, 8.5f);

                // --- 7. MoeLotl (Axolotl Gills & Aquatic Tail) ---
                case AppendageKind.MoeLotlGillLeft:
                    if (facing == Rot4.West) return default;
                    if (facing == Rot4.South) return Spec(kind, AppendageSlot.RightEar, 0.530f, 0.455f, 0.435f, 0.535f, 3.0f, 5.4f);
                    if (facing == Rot4.North) return Spec(kind, AppendageSlot.LeftEar, 0.530f, 0.455f, 0.435f, 0.535f, 3.0f, 5.4f);
                    return Spec(kind, AppendageSlot.LeftEar, 0.465f, 0.455f, 0.340f, 0.515f, 3.0f, 5.4f);

                case AppendageKind.MoeLotlGillRight:
                    if (facing == Rot4.East) return default;
                    if (facing == Rot4.South) return Spec(kind, AppendageSlot.LeftEar, 0.470f, 0.455f, 0.565f, 0.535f, 3.0f, 5.4f);
                    if (facing == Rot4.North) return Spec(kind, AppendageSlot.RightEar, 0.470f, 0.455f, 0.565f, 0.535f, 3.0f, 5.4f);
                    if (facing == Rot4.West && !flipped) return Spec(kind, AppendageSlot.RightEar, 0.470f, 0.455f, 0.585f, 0.490f, 3.0f, 5.4f);
                    return Spec(kind, AppendageSlot.RightEar, 0.530f, 0.455f, 0.415f, 0.490f, 3.0f, 5.4f);

                case AppendageKind.MoeLotlDualGill:
                    if (facing == Rot4.South || facing == Rot4.North)
                        return Spec(kind, AppendageSlot.DualSymmetricEar, 0.470f, 0.455f, 0.365f, 0.535f, 3.0f, 5.4f, isDualSymmetric: true);
                    return Spec(kind, AppendageSlot.RightEar, 0.465f, 0.455f, 0.340f, 0.515f, 3.0f, 5.4f);

                case AppendageKind.MoeLotlTail:
                    if (facing == Rot4.South) return Spec(kind, AppendageSlot.Tail, 0.495f, 0.545f, 0.675f, 0.395f, 6.5f, 11.8f);
                    if (facing == Rot4.North) return Spec(kind, AppendageSlot.Tail, 0.505f, 0.545f, 0.325f, 0.395f, 6.5f, 11.8f);
                    return Spec(kind, AppendageSlot.Tail, 0.615f, 0.555f, 0.375f, 0.395f, 6.5f, 11.8f);

                // --- 8. Moyo 2.0 (Antennae + Glow & Deep-sea Tail + Glow) ---
                case AppendageKind.MoyoAntennaLeft:
                    if (facing == Rot4.North) return default;
                    if (facing == Rot4.South) return Spec(kind, AppendageSlot.LeftEar, 0.560f, 0.570f, 0.590f, 0.635f, 6.8f, 11.8f);
                    if (facing == Rot4.West && !flipped) return Spec(kind, AppendageSlot.LeftEar, 0.455f, 0.580f, 0.420f, 0.635f, 6.8f, 11.8f);
                    return Spec(kind, AppendageSlot.LeftEar, 0.545f, 0.580f, 0.580f, 0.635f, 6.8f, 11.8f);

                case AppendageKind.MoyoAntennaRight:
                    if (facing == Rot4.North || facing == Rot4.West) return default;
                    if (facing == Rot4.South) return Spec(kind, AppendageSlot.RightEar, 0.440f, 0.570f, 0.410f, 0.635f, 6.8f, 11.8f);
                    return Spec(kind, AppendageSlot.RightEar, 0.545f, 0.580f, 0.580f, 0.635f, 6.8f, 11.8f);

                case AppendageKind.MoyoTail:
                    if (facing == Rot4.South) return Spec(kind, AppendageSlot.Tail, 0.495f, 0.435f, 0.365f, 0.055f, 5.8f, 10.5f);
                    if (facing == Rot4.North) return Spec(kind, AppendageSlot.Tail, 0.500f, 0.410f, 0.500f, 0.035f, 5.8f, 10.5f);
                    return Spec(kind, AppendageSlot.Tail, 0.485f, 0.435f, 0.345f, 0.065f, 5.8f, 10.5f);

                // --- 9. Wolfein ---
                case AppendageKind.WolfeinEarLeft:
                    if (facing == Rot4.South) return Spec(kind, AppendageSlot.LeftEar, 0.620f, 0.615f, 0.815f, 0.655f, 6.0f, 10.2f);
                    if (facing == Rot4.North) return Spec(kind, AppendageSlot.LeftEar, 0.380f, 0.615f, 0.185f, 0.655f, 6.0f, 10.2f);
                    if (facing == Rot4.West && !flipped) return Spec(kind, AppendageSlot.LeftEar, 0.545f, 0.615f, 0.755f, 0.650f, 6.0f, 10.2f);
                    return Spec(kind, AppendageSlot.LeftEar, 0.585f, 0.625f, 0.715f, 0.650f, 6.0f, 10.2f);

                case AppendageKind.WolfeinEarRight:
                    if (facing == Rot4.South) return Spec(kind, AppendageSlot.RightEar, 0.380f, 0.615f, 0.185f, 0.655f, 6.0f, 10.2f);
                    if (facing == Rot4.North) return Spec(kind, AppendageSlot.RightEar, 0.620f, 0.615f, 0.815f, 0.655f, 6.0f, 10.2f);
                    if (facing == Rot4.West && !flipped) return Spec(kind, AppendageSlot.RightEar, 0.415f, 0.625f, 0.285f, 0.650f, 6.0f, 10.2f);
                    return Spec(kind, AppendageSlot.RightEar, 0.455f, 0.615f, 0.245f, 0.650f, 6.0f, 10.2f);

                case AppendageKind.WolfeinTail:
                    if (facing == Rot4.South) return Spec(kind, AppendageSlot.Tail, 0.505f, 0.425f, 0.765f, 0.195f, 5.8f, 10.5f);
                    if (facing == Rot4.North) return Spec(kind, AppendageSlot.Tail, 0.495f, 0.440f, 0.245f, 0.205f, 5.8f, 10.5f);
                    return Spec(kind, AppendageSlot.Tail, 0.475f, 0.440f, 0.155f, 0.250f, 5.8f, 10.5f);

                // --- 10. Maru (Blank Opposite Side Guards) ---
                case AppendageKind.MaruEarLeft:
                    if (facing == Rot4.East) return default;
                    if (facing == Rot4.South) return Spec(kind, AppendageSlot.LeftEar, 0.555f, 0.595f, 0.635f, 0.695f, 6.2f, 10.5f);
                    if (facing == Rot4.North) return Spec(kind, AppendageSlot.LeftEar, 0.445f, 0.580f, 0.365f, 0.655f, 6.2f, 10.5f);
                    if (facing == Rot4.West && !flipped) return Spec(kind, AppendageSlot.LeftEar, 0.490f, 0.605f, 0.555f, 0.695f, 6.2f, 10.5f);
                    return Spec(kind, AppendageSlot.LeftEar, 0.510f, 0.605f, 0.445f, 0.695f, 6.2f, 10.5f);

                case AppendageKind.MaruEarRight:
                    if (facing == Rot4.West) return default;
                    if (facing == Rot4.South) return Spec(kind, AppendageSlot.RightEar, 0.445f, 0.595f, 0.365f, 0.695f, 6.2f, 10.5f);
                    if (facing == Rot4.North) return Spec(kind, AppendageSlot.RightEar, 0.555f, 0.580f, 0.635f, 0.655f, 6.2f, 10.5f);
                    return Spec(kind, AppendageSlot.RightEar, 0.510f, 0.605f, 0.445f, 0.695f, 6.2f, 10.5f);

                case AppendageKind.MaruTail:
                    if (facing == Rot4.South) return Spec(kind, AppendageSlot.Tail, 0.505f, 0.375f, 0.525f, 0.045f, 5.8f, 10.2f);
                    if (facing == Rot4.North) return Spec(kind, AppendageSlot.Tail, 0.505f, 0.375f, 0.475f, 0.045f, 5.8f, 10.2f);
                    return Spec(kind, AppendageSlot.Tail, 0.450f, 0.415f, 0.285f, 0.055f, 5.8f, 10.2f);

                // --- 11. Mincho ---
                case AppendageKind.MinchoEar:
                    if (facing == Rot4.South || facing == Rot4.North) return default;
                    return Spec(kind, AppendageSlot.RightEar, 0.470f, 0.420f, 0.382f, 0.450f, 6.0f, 10.0f);

                case AppendageKind.MinchoTopCurl:
                    return Spec(kind, AppendageSlot.RightEar, 0.500f, 0.620f, 0.520f, 0.740f, 6.5f, 11.5f);

                // --- 12. Cinders (Dual-Symmetric Fin + Radial-Hub Back Tentacles) ---
                case AppendageKind.CinderFin:
                    if (facing == Rot4.South || facing == Rot4.North)
                        return Spec(kind, AppendageSlot.DualSymmetricEar, 0.425f, 0.635f, 0.285f, 0.715f, 6.0f, 10.5f, isDualSymmetric: true);
                    return Spec(kind, AppendageSlot.RightEar, 0.555f, 0.630f, 0.625f, 0.735f, 6.0f, 10.5f);

                case AppendageKind.CinderTentacle:
                    if (facing == Rot4.South || facing == Rot4.North)
                        return Spec(kind, AppendageSlot.DualSymmetricWing, 0.455f, 0.395f, 0.320f, 0.235f, 5.2f, 9.5f, isDualSymmetric: true);
                    return Spec(kind, AppendageSlot.Tail, 0.515f, 0.395f, 0.355f, 0.220f, 5.2f, 9.5f);

                // --- 13. Epona / Unicorn / Destrier ---
                case AppendageKind.EponaEarLeft:
                    if (facing == Rot4.South) return Spec(kind, AppendageSlot.LeftEar, 0.585f, 0.630f, 0.695f, 0.845f, 6.0f, 10.2f);
                    if (facing == Rot4.North) return Spec(kind, AppendageSlot.LeftEar, 0.590f, 0.660f, 0.700f, 0.865f, 6.0f, 10.2f); // non-mirrored N
                    if (facing == Rot4.West && !flipped) return Spec(kind, AppendageSlot.LeftEar, 0.530f, 0.625f, 0.435f, 0.835f, 6.0f, 10.2f);
                    return Spec(kind, AppendageSlot.LeftEar, 0.565f, 0.635f, 0.685f, 0.815f, 6.0f, 10.2f);

                case AppendageKind.EponaEarRight:
                    if (facing == Rot4.South) return Spec(kind, AppendageSlot.RightEar, 0.415f, 0.630f, 0.305f, 0.845f, 6.0f, 10.2f);
                    if (facing == Rot4.North) return Spec(kind, AppendageSlot.RightEar, 0.410f, 0.660f, 0.300f, 0.865f, 6.0f, 10.2f); // non-mirrored N
                    if (facing == Rot4.West && !flipped) return Spec(kind, AppendageSlot.RightEar, 0.435f, 0.635f, 0.315f, 0.815f, 6.0f, 10.2f);
                    return Spec(kind, AppendageSlot.RightEar, 0.470f, 0.625f, 0.565f, 0.835f, 6.0f, 10.2f);

                case AppendageKind.UnicornEarLeft:
                    if (facing == Rot4.South) return Spec(kind, AppendageSlot.LeftEar, 0.575f, 0.610f, 0.645f, 0.775f, 6.0f, 10.2f);
                    if (facing == Rot4.North) return Spec(kind, AppendageSlot.LeftEar, 0.435f, 0.650f, 0.355f, 0.810f, 6.0f, 10.2f); // mirrored N
                    if (facing == Rot4.West && !flipped) return Spec(kind, AppendageSlot.LeftEar, 0.525f, 0.625f, 0.435f, 0.815f, 6.0f, 10.2f);
                    return Spec(kind, AppendageSlot.LeftEar, 0.595f, 0.630f, 0.700f, 0.775f, 6.0f, 10.2f);

                case AppendageKind.UnicornEarRight:
                    if (facing == Rot4.South) return Spec(kind, AppendageSlot.RightEar, 0.425f, 0.610f, 0.355f, 0.775f, 6.0f, 10.2f);
                    if (facing == Rot4.North) return Spec(kind, AppendageSlot.RightEar, 0.565f, 0.650f, 0.645f, 0.810f, 6.0f, 10.2f);
                    if (facing == Rot4.West && !flipped) return Spec(kind, AppendageSlot.RightEar, 0.405f, 0.630f, 0.300f, 0.775f, 6.0f, 10.2f);
                    return Spec(kind, AppendageSlot.RightEar, 0.475f, 0.625f, 0.565f, 0.815f, 6.0f, 10.2f);

                case AppendageKind.EponaEarPlaneLeft:
                    if (facing == Rot4.South) return Spec(kind, AppendageSlot.LeftEar, 0.555f, 0.655f, 0.735f, 0.695f, 6.0f, 10.2f);
                    if (facing == Rot4.North) return Spec(kind, AppendageSlot.LeftEar, 0.590f, 0.665f, 0.740f, 0.695f, 6.0f, 10.2f);
                    if (facing == Rot4.West && !flipped) return Spec(kind, AppendageSlot.LeftEar, 0.470f, 0.640f, 0.655f, 0.700f, 6.0f, 10.2f);
                    return Spec(kind, AppendageSlot.LeftEar, 0.585f, 0.650f, 0.460f, 0.795f, 6.0f, 10.2f);

                case AppendageKind.EponaEarPlaneRight:
                    if (facing == Rot4.South) return Spec(kind, AppendageSlot.RightEar, 0.445f, 0.655f, 0.265f, 0.695f, 6.0f, 10.2f);
                    if (facing == Rot4.North) return Spec(kind, AppendageSlot.RightEar, 0.410f, 0.665f, 0.260f, 0.695f, 6.0f, 10.2f);
                    if (facing == Rot4.West && !flipped) return Spec(kind, AppendageSlot.RightEar, 0.415f, 0.650f, 0.540f, 0.795f, 6.0f, 10.2f);
                    return Spec(kind, AppendageSlot.RightEar, 0.530f, 0.640f, 0.345f, 0.700f, 6.0f, 10.2f);

                case AppendageKind.UnicornEarPlaneLeft:
                    if (facing == Rot4.South) return Spec(kind, AppendageSlot.LeftEar, 0.565f, 0.625f, 0.695f, 0.715f, 6.0f, 10.2f);
                    if (facing == Rot4.North) return Spec(kind, AppendageSlot.LeftEar, 0.435f, 0.655f, 0.355f, 0.800f, 6.0f, 10.2f);
                    if (facing == Rot4.West && !flipped) return Spec(kind, AppendageSlot.LeftEar, 0.470f, 0.640f, 0.640f, 0.740f, 6.0f, 10.2f);
                    return Spec(kind, AppendageSlot.LeftEar, 0.550f, 0.640f, 0.615f, 0.805f, 6.0f, 10.2f);

                case AppendageKind.UnicornEarPlaneRight:
                    if (facing == Rot4.South) return Spec(kind, AppendageSlot.RightEar, 0.435f, 0.625f, 0.305f, 0.715f, 6.0f, 10.2f);
                    if (facing == Rot4.North) return Spec(kind, AppendageSlot.RightEar, 0.565f, 0.655f, 0.645f, 0.800f, 6.0f, 10.2f);
                    if (facing == Rot4.West && !flipped) return Spec(kind, AppendageSlot.RightEar, 0.450f, 0.640f, 0.385f, 0.805f, 6.0f, 10.2f);
                    return Spec(kind, AppendageSlot.RightEar, 0.530f, 0.640f, 0.360f, 0.740f, 6.0f, 10.2f);

                case AppendageKind.EponaTail:
                    if (facing == Rot4.South) return default;
                    if (facing == Rot4.North) return Spec(kind, AppendageSlot.Tail, 0.500f, 0.330f, 0.495f, 0.115f, 6.5f, 11.5f);
                    return Spec(kind, AppendageSlot.Tail, 0.375f, 0.345f, 0.340f, 0.115f, 6.5f, 11.5f);

                // --- 14. Mugirl (Protected Benchmark: DO NOT ALTER) ---
                case AppendageKind.MugirlTail:
                    if (facing == Rot4.South) return default;
                    if (facing == Rot4.North) return Spec(kind, AppendageSlot.Tail, 0.500f, 0.340f, 0.445f, 0.145f, 6.8f, 12.0f);
                    return Spec(kind, AppendageSlot.Tail, 0.380f, 0.418f, 0.200f, 0.310f, 6.8f, 12.0f);

                // --- 15. Vigil (Dual-Symmetric Pointed Ears in South/North) ---
                case AppendageKind.VigilDualEar:
                    if (facing == Rot4.South || facing == Rot4.North)
                        return Spec(kind, AppendageSlot.DualSymmetricEar, 0.382f, 0.425f, 0.335f, 0.498f, 6.5f, 11.2f, isDualSymmetric: true);
                    return Spec(kind, AppendageSlot.RightEar, 0.505f, 0.445f, 0.398f, 0.520f, 6.5f, 11.2f);

                // --- 16. Korossa ---
                case AppendageKind.KorossaEarLeft:
                    if (facing == Rot4.South) return Spec(kind, AppendageSlot.LeftEar, 0.595f, 0.595f, 0.725f, 0.715f, 6.0f, 10.2f);
                    if (facing == Rot4.North) return Spec(kind, AppendageSlot.LeftEar, 0.405f, 0.595f, 0.275f, 0.715f, 6.0f, 10.2f);
                    if (facing == Rot4.West && !flipped) return Spec(kind, AppendageSlot.LeftEar, 0.535f, 0.605f, 0.655f, 0.695f, 6.0f, 10.2f);
                    return Spec(kind, AppendageSlot.LeftEar, 0.560f, 0.630f, 0.695f, 0.660f, 6.0f, 10.2f);

                case AppendageKind.KorossaEarRight:
                    if (facing == Rot4.South) return Spec(kind, AppendageSlot.RightEar, 0.405f, 0.595f, 0.275f, 0.715f, 6.0f, 10.2f);
                    if (facing == Rot4.North) return Spec(kind, AppendageSlot.RightEar, 0.595f, 0.595f, 0.725f, 0.715f, 6.0f, 10.2f);
                    if (facing == Rot4.West && !flipped) return Spec(kind, AppendageSlot.RightEar, 0.440f, 0.630f, 0.305f, 0.660f, 6.0f, 10.2f);
                    return Spec(kind, AppendageSlot.RightEar, 0.465f, 0.605f, 0.345f, 0.695f, 6.0f, 10.2f);

                case AppendageKind.KorossaTail:
                    if (facing == Rot4.South) return Spec(kind, AppendageSlot.Tail, 0.465f, 0.370f, 0.255f, 0.145f, 5.8f, 10.5f);
                    if (facing == Rot4.North) return Spec(kind, AppendageSlot.Tail, 0.520f, 0.355f, 0.685f, 0.115f, 5.8f, 10.5f);
                    return Spec(kind, AppendageSlot.Tail, 0.415f, 0.380f, 0.175f, 0.185f, 5.8f, 10.5f);

                // --- 17. Tailin (Non-Mirrored North Ears + Striped Tiger Tail) ---
                case AppendageKind.TailinEarLeft:
                    if (facing == Rot4.South) return Spec(kind, AppendageSlot.RightEar, 0.425f, 0.610f, 0.340f, 0.705f, 6.0f, 10.2f);
                    if (facing == Rot4.North) return Spec(kind, AppendageSlot.RightEar, 0.425f, 0.625f, 0.340f, 0.720f, 6.0f, 10.2f);
                    return Spec(kind, AppendageSlot.LeftEar, 0.535f, 0.610f, 0.595f, 0.715f, 6.0f, 10.2f);

                case AppendageKind.TailinEarRight:
                    if (facing == Rot4.South) return Spec(kind, AppendageSlot.LeftEar, 0.575f, 0.610f, 0.660f, 0.705f, 6.0f, 10.2f);
                    if (facing == Rot4.North) return Spec(kind, AppendageSlot.LeftEar, 0.575f, 0.625f, 0.660f, 0.720f, 6.0f, 10.2f);
                    return Spec(kind, AppendageSlot.LeftEar, 0.555f, 0.595f, 0.650f, 0.695f, 6.0f, 10.2f);

                case AppendageKind.TailinTail:
                    if (facing == Rot4.South) return Spec(kind, AppendageSlot.Tail, 0.485f, 0.545f, 0.730f, 0.415f, 6.2f, 11.2f);
                    if (facing == Rot4.North) return Spec(kind, AppendageSlot.Tail, 0.490f, 0.545f, 0.250f, 0.405f, 6.2f, 11.2f);
                    return Spec(kind, AppendageSlot.Tail, 0.635f, 0.550f, 0.270f, 0.465f, 6.2f, 11.2f);

                // --- 18. Draconis Koelime ---
                case AppendageKind.KoelimeWings:
                    if (facing == Rot4.South || facing == Rot4.North)
                        return Spec(kind, AppendageSlot.DualSymmetricWing, 0.415f, 0.555f, 0.105f, 0.440f, 4.2f, 7.5f, isDualSymmetric: true);
                    return Spec(kind, AppendageSlot.LeftWing, 0.405f, 0.555f, 0.110f, 0.360f, 4.2f, 7.5f);

                case AppendageKind.KoelimeTail:
                    if (facing == Rot4.South) return Spec(kind, AppendageSlot.Tail, 0.460f, 0.415f, 0.175f, 0.115f, 6.0f, 10.8f);
                    if (facing == Rot4.North) return Spec(kind, AppendageSlot.Tail, 0.530f, 0.440f, 0.175f, 0.115f, 6.0f, 10.8f);
                    return Spec(kind, AppendageSlot.Tail, 0.425f, 0.420f, 0.065f, 0.145f, 6.0f, 10.8f);

                // --- 19. Nivarian ---
                case AppendageKind.NivarianTail:
                    if (facing == Rot4.South) return Spec(kind, AppendageSlot.Tail, 0.500f, 0.395f, 0.865f, 0.160f, 5.8f, 10.5f);
                    if (facing == Rot4.North) return Spec(kind, AppendageSlot.Tail, 0.535f, 0.435f, 0.175f, 0.160f, 5.8f, 10.5f);
                    return Spec(kind, AppendageSlot.Tail, 0.475f, 0.360f, 0.065f, 0.485f, 5.8f, 10.5f);

                // --- 20. Monolyn ---
                case AppendageKind.MonolynEarLeft:
                    if (facing == Rot4.South) return Spec(kind, AppendageSlot.LeftEar, 0.620f, 0.480f, 0.870f, 0.280f, 5.8f, 10.2f);
                    if (facing == Rot4.North) return Spec(kind, AppendageSlot.LeftEar, 0.655f, 0.480f, 0.905f, 0.280f, 5.8f, 10.2f);
                    if (facing == Rot4.West && !flipped) return Spec(kind, AppendageSlot.LeftEar, 0.345f, 0.480f, 0.095f, 0.280f, 5.8f, 10.2f);
                    return Spec(kind, AppendageSlot.LeftEar, 0.655f, 0.480f, 0.905f, 0.280f, 5.8f, 10.2f);

                case AppendageKind.MonolynEarRight:
                    if (facing == Rot4.South) return Spec(kind, AppendageSlot.RightEar, 0.380f, 0.480f, 0.130f, 0.280f, 5.8f, 10.2f);
                    if (facing == Rot4.North) return Spec(kind, AppendageSlot.RightEar, 0.345f, 0.480f, 0.095f, 0.280f, 5.8f, 10.2f);
                    if (facing == Rot4.West && !flipped) return Spec(kind, AppendageSlot.RightEar, 0.345f, 0.480f, 0.095f, 0.280f, 5.8f, 10.2f);
                    return Spec(kind, AppendageSlot.RightEar, 0.655f, 0.480f, 0.905f, 0.280f, 5.8f, 10.2f);

                case AppendageKind.MonolynTail:
                    if (facing == Rot4.South) return Spec(kind, AppendageSlot.Tail, 0.495f, 0.395f, 0.745f, 0.435f, 6.0f, 10.8f);
                    if (facing == Rot4.North) return Spec(kind, AppendageSlot.Tail, 0.505f, 0.395f, 0.255f, 0.435f, 6.0f, 10.8f);
                    return Spec(kind, AppendageSlot.Tail, 0.475f, 0.430f, 0.220f, 0.475f, 6.0f, 10.8f);

                // --- 21. Biotech Vanilla Xenotype Attachments ---
                case AppendageKind.BiotechDualEar:
                    if (facing == Rot4.South || facing == Rot4.North)
                        return Spec(kind, AppendageSlot.DualSymmetricEar, 0.385f, 0.580f, 0.265f, 0.735f, 6.0f, 10.2f, isDualSymmetric: true);
                    return Spec(kind, AppendageSlot.RightEar, 0.470f, 0.580f, 0.340f, 0.720f, 6.0f, 10.2f);

                case AppendageKind.BiotechTail:
                    if (facing == Rot4.South) return default;
                    if (facing == Rot4.North) return Spec(kind, AppendageSlot.Tail, 0.500f, 0.480f, 0.500f, 0.140f, 6.5f, 11.5f);
                    return Spec(kind, AppendageSlot.Tail, 0.460f, 0.480f, 0.150f, 0.260f, 6.5f, 11.5f);

                // --- 21b. Kurin HAR Edition (Dual Fox Ears + Three Independent Fluffy Tails) ---
                case AppendageKind.KurinEarLeft:
                    if (facing == Rot4.East) return default;
                    if (facing == Rot4.South) return Spec(kind, AppendageSlot.LeftEar, 0.595f, 0.755f, 0.655f, 0.945f, 6.2f, 10.8f);
                    if (facing == Rot4.North) return Spec(kind, AppendageSlot.LeftEar, 0.405f, 0.755f, 0.345f, 0.945f, 6.2f, 10.8f);
                    if (facing == Rot4.West && !flipped) return Spec(kind, AppendageSlot.LeftEar, 0.535f, 0.745f, 0.565f, 0.955f, 6.2f, 10.8f);
                    return Spec(kind, AppendageSlot.LeftEar, 0.465f, 0.745f, 0.435f, 0.955f, 6.2f, 10.8f);

                case AppendageKind.KurinEarRight:
                    if (facing == Rot4.West) return default;
                    if (facing == Rot4.South) return Spec(kind, AppendageSlot.RightEar, 0.405f, 0.755f, 0.345f, 0.945f, 6.2f, 10.8f);
                    if (facing == Rot4.North) return Spec(kind, AppendageSlot.RightEar, 0.595f, 0.755f, 0.655f, 0.945f, 6.2f, 10.8f);
                    if (facing == Rot4.East && !flipped) return Spec(kind, AppendageSlot.RightEar, 0.465f, 0.735f, 0.425f, 0.955f, 6.2f, 10.8f);
                    return Spec(kind, AppendageSlot.RightEar, 0.535f, 0.735f, 0.575f, 0.955f, 6.2f, 10.8f);

                case AppendageKind.KurinTail1:
                    if (facing == Rot4.South) return Spec(kind, AppendageSlot.Tail, 0.505f, 0.295f, 0.305f, 0.545f, 6.0f, 10.8f);
                    if (facing == Rot4.North) return Spec(kind, AppendageSlot.Tail, 0.525f, 0.345f, 0.715f, 0.085f, 6.0f, 10.8f);
                    return Spec(kind, AppendageSlot.Tail, 0.400f, 0.340f, 0.215f, 0.585f, 6.0f, 10.8f);

                case AppendageKind.KurinTail2:
                    if (facing == Rot4.South) return Spec(kind, AppendageSlot.Tail, 0.525f, 0.290f, 0.685f, 0.505f, 6.0f, 10.8f);
                    if (facing == Rot4.North) return Spec(kind, AppendageSlot.Tail, 0.495f, 0.345f, 0.295f, 0.145f, 6.0f, 10.8f);
                    return Spec(kind, AppendageSlot.Tail, 0.385f, 0.305f, 0.095f, 0.165f, 6.0f, 10.8f);

                case AppendageKind.KurinTail3:
                    if (facing == Rot4.South) return Spec(kind, AppendageSlot.Tail, 0.515f, 0.300f, 0.485f, 0.585f, 6.2f, 11.2f);
                    if (facing == Rot4.North) return Spec(kind, AppendageSlot.Tail, 0.495f, 0.340f, 0.515f, 0.055f, 6.2f, 11.2f);
                    return Spec(kind, AppendageSlot.Tail, 0.380f, 0.315f, 0.095f, 0.415f, 6.2f, 11.2f);

                // --- 25. Moosesian Race (Protected Benchmark: Fuzzy Moose Ears, DO NOT ALTER) ---
                case AppendageKind.MoosesianEarLeft:
                    if (facing == Rot4.South) return Spec(kind, AppendageSlot.LeftEar, 0.605f, 0.585f, 0.730f, 0.705f, 6.0f, 10.5f);
                    if (facing == Rot4.North) return Spec(kind, AppendageSlot.LeftEar, 0.395f, 0.585f, 0.270f, 0.705f, 6.0f, 10.5f);
                    if (facing == Rot4.West && !flipped) return Spec(kind, AppendageSlot.LeftEar, 0.555f, 0.575f, 0.410f, 0.705f, 6.0f, 10.5f);
                    return default;

                case AppendageKind.MoosesianEarRight:
                    if (facing == Rot4.South) return Spec(kind, AppendageSlot.RightEar, 0.395f, 0.585f, 0.270f, 0.705f, 6.0f, 10.5f);
                    if (facing == Rot4.North) return Spec(kind, AppendageSlot.RightEar, 0.605f, 0.585f, 0.730f, 0.705f, 6.0f, 10.5f);
                    if (facing == Rot4.East && !flipped) return Spec(kind, AppendageSlot.RightEar, 0.445f, 0.575f, 0.595f, 0.705f, 6.0f, 10.5f);
                    return Spec(kind, AppendageSlot.RightEar, 0.555f, 0.575f, 0.410f, 0.705f, 6.0f, 10.5f);

                // --- 26. SnowLeopard, Linglan, & SmeltedLoong ---
                case AppendageKind.SnowLeopardTail:
                    if (facing == Rot4.South) return Spec(kind, AppendageSlot.Tail, 0.340f, 0.280f, 0.195f, 0.495f, 6.0f, 10.8f);
                    if (facing == Rot4.North) return Spec(kind, AppendageSlot.Tail, 0.585f, 0.315f, 0.805f, 0.555f, 6.0f, 10.8f);
                    return Spec(kind, AppendageSlot.Tail, 0.505f, 0.345f, 0.185f, 0.415f, 6.0f, 10.8f);

                case AppendageKind.LinglanTail:
                    if (facing == Rot4.South) return Spec(kind, AppendageSlot.Tail, 0.545f, 0.355f, 0.285f, 0.675f, 6.0f, 10.8f);
                    if (facing == Rot4.North) return Spec(kind, AppendageSlot.Tail, 0.565f, 0.305f, 0.645f, 0.665f, 6.0f, 10.8f);
                    return Spec(kind, AppendageSlot.Tail, 0.495f, 0.405f, 0.215f, 0.655f, 6.0f, 10.8f);

                case AppendageKind.SmeltedLoongTail:
                    if (facing == Rot4.South) return Spec(kind, AppendageSlot.Tail, 0.495f, 0.385f, 0.155f, 0.445f, 5.8f, 10.5f);
                    if (facing == Rot4.North) return Spec(kind, AppendageSlot.Tail, 0.505f, 0.385f, 0.845f, 0.445f, 5.8f, 10.5f);
                    return Spec(kind, AppendageSlot.Tail, 0.405f, 0.445f, 0.095f, 0.145f, 5.8f, 10.5f);

                case AppendageKind.SmeltedLoongWings:
                    if (facing == Rot4.South || facing == Rot4.North)
                        return Spec(kind, AppendageSlot.DualSymmetricWing, 0.415f, 0.555f, 0.055f, 0.595f, 4.2f, 7.6f, isDualSymmetric: true);
                    return Spec(kind, AppendageSlot.LeftWing, 0.415f, 0.555f, 0.115f, 0.665f, 4.2f, 7.6f);

                case AppendageKind.SmeltedLoongWingsFolded:
                    if (facing == Rot4.South || facing == Rot4.North)
                        return Spec(kind, AppendageSlot.DualSymmetricWing, 0.415f, 0.615f, 0.295f, 0.325f, 3.6f, 6.5f, isDualSymmetric: true);
                    return Spec(kind, AppendageSlot.LeftWing, 0.405f, 0.615f, 0.345f, 0.315f, 3.6f, 6.5f);

                // --- 27. Raven Race - Embers in Shadow (Dual Feather-Ears + Synchronized 3-Layer Raven Wings) ---
                case AppendageKind.RavenDualEar:
                    if (facing == Rot4.South || facing == Rot4.North)
                        return Spec(kind, AppendageSlot.DualSymmetricEar, 0.372f, 0.485f, 0.205f, 0.355f, 5.8f, 10.2f, isDualSymmetric: true);
                    return Spec(kind, AppendageSlot.RightEar, 0.480f, 0.500f, 0.402f, 0.315f, 5.8f, 10.2f);

                case AppendageKind.RavenWingLayerA:
                    if (facing == Rot4.South || facing == Rot4.North)
                        return Spec(kind, AppendageSlot.DualSymmetricWing, 0.395f, 0.505f, 0.165f, 0.165f, 4.0f, 7.2f, isDualSymmetric: true);
                    return Spec(kind, AppendageSlot.LeftWing, 0.440f, 0.485f, 0.195f, 0.205f, 4.0f, 7.2f);

                case AppendageKind.RavenWingLayerB:
                    if (facing == Rot4.South || facing == Rot4.North)
                        return Spec(kind, AppendageSlot.DualSymmetricWing, 0.435f, 0.485f, 0.205f, 0.275f, 4.0f, 7.2f, isDualSymmetric: true);
                    return Spec(kind, AppendageSlot.LeftWing, 0.445f, 0.485f, 0.360f, 0.375f, 4.0f, 7.2f);

                case AppendageKind.RavenWingLayerC:
                    if (facing == Rot4.South || facing == Rot4.North)
                        return default;
                    return Spec(kind, AppendageSlot.RightWing, 0.445f, 0.485f, 0.765f, 0.230f, 4.0f, 7.2f);

                // --- 28. Ayameduki Races (Silkiera, Zoichor, Outerm) ---
                case AppendageKind.AyaSilkieraDualEar:
                    if (facing == Rot4.South || facing == Rot4.North)
                        return Spec(kind, AppendageSlot.DualSymmetricEar, 0.445f, 0.850f, 0.345f, 0.965f, 6.0f, 10.2f, isDualSymmetric: true);
                    return Spec(kind, AppendageSlot.RightEar, 0.520f, 0.835f, 0.435f, 0.960f, 6.0f, 10.2f);

                case AppendageKind.AyaSilkieraTail:
                    if (facing == Rot4.South) return Spec(kind, AppendageSlot.Tail, 0.495f, 0.420f, 0.320f, 0.240f, 6.0f, 10.8f);
                    if (facing == Rot4.North) return Spec(kind, AppendageSlot.Tail, 0.505f, 0.420f, 0.680f, 0.240f, 6.0f, 10.8f);
                    return Spec(kind, AppendageSlot.Tail, 0.435f, 0.440f, 0.115f, 0.675f, 6.0f, 10.8f);

                case AppendageKind.AyaSilkieraTailQuality:
                    if (facing == Rot4.South) return Spec(kind, AppendageSlot.Tail, 0.495f, 0.415f, 0.845f, 0.910f, 5.8f, 10.5f);
                    if (facing == Rot4.North) return Spec(kind, AppendageSlot.Tail, 0.495f, 0.430f, 0.155f, 0.910f, 5.8f, 10.5f);
                    return Spec(kind, AppendageSlot.Tail, 0.455f, 0.465f, 0.065f, 0.915f, 5.8f, 10.5f);

                case AppendageKind.AyaSilkieraTailVixen:
                    if (facing == Rot4.South) return Spec(kind, AppendageSlot.Tail, 0.500f, 0.340f, 0.500f, 0.910f, 5.2f, 9.5f);
                    if (facing == Rot4.North) return Spec(kind, AppendageSlot.Tail, 0.500f, 0.310f, 0.500f, 0.880f, 5.2f, 9.5f);
                    return Spec(kind, AppendageSlot.Tail, 0.470f, 0.430f, 0.060f, 0.780f, 5.2f, 9.5f);

                case AppendageKind.AyaZoichorWings:
                    if (facing == Rot4.South || facing == Rot4.North)
                        return Spec(kind, AppendageSlot.DualSymmetricWing, 0.445f, 0.640f, 0.070f, 0.450f, 4.0f, 7.2f, isDualSymmetric: true);
                    return Spec(kind, AppendageSlot.LeftWing, 0.465f, 0.620f, 0.065f, 0.460f, 4.0f, 7.2f);

                case AppendageKind.AyaOutermWings:
                    if (facing == Rot4.South || facing == Rot4.North)
                        return Spec(kind, AppendageSlot.DualSymmetricWing, 0.455f, 0.505f, 0.265f, 0.395f, 4.2f, 7.6f, isDualSymmetric: true);
                    return Spec(kind, AppendageSlot.LeftWing, 0.485f, 0.500f, 0.300f, 0.400f, 4.2f, 7.6f);

                case AppendageKind.AyaOutermWingsEvolved:
                    if (facing == Rot4.South || facing == Rot4.North)
                        return Spec(kind, AppendageSlot.DualSymmetricWing, 0.450f, 0.580f, 0.150f, 0.380f, 4.0f, 7.2f, isDualSymmetric: true);
                    return Spec(kind, AppendageSlot.LeftWing, 0.485f, 0.580f, 0.180f, 0.420f, 4.0f, 7.2f);

                case AppendageKind.GenericDualWing:
                    if (facing == Rot4.South || facing == Rot4.North)
                        return Spec(kind, AppendageSlot.DualSymmetricWing, 0.420f, 0.540f, 0.120f, 0.420f, 4.2f, 7.5f, isDualSymmetric: true);
                    return Spec(kind, AppendageSlot.LeftWing, 0.420f, 0.540f, 0.150f, 0.380f, 4.2f, 7.5f);

                // --- 22. Generic HAR Fallback (Revia, Orassan, Anty, etc.) ---
                case AppendageKind.GenericEarLeft:
                    if (facing == Rot4.South) return Spec(kind, AppendageSlot.LeftEar, 0.560f, 0.580f, 0.695f, 0.760f, 5.8f, 9.8f);
                    if (facing == Rot4.North) return Spec(kind, AppendageSlot.LeftEar, 0.440f, 0.580f, 0.305f, 0.760f, 5.8f, 9.8f);
                    return Spec(kind, AppendageSlot.LeftEar, 0.490f, 0.580f, 0.575f, 0.760f, 5.8f, 9.8f);

                case AppendageKind.GenericEarRight:
                    if (facing == Rot4.South) return Spec(kind, AppendageSlot.RightEar, 0.440f, 0.580f, 0.305f, 0.760f, 5.8f, 9.8f);
                    if (facing == Rot4.North) return Spec(kind, AppendageSlot.RightEar, 0.560f, 0.580f, 0.695f, 0.760f, 5.8f, 9.8f);
                    return Spec(kind, AppendageSlot.RightEar, 0.490f, 0.580f, 0.575f, 0.760f, 5.8f, 9.8f);

                case AppendageKind.GenericDualEar:
                    if (facing == Rot4.South || facing == Rot4.North)
                        return Spec(kind, AppendageSlot.DualSymmetricEar, 0.435f, 0.580f, 0.300f, 0.755f, 5.8f, 9.8f, isDualSymmetric: true);
                    return Spec(kind, AppendageSlot.RightEar, 0.490f, 0.580f, 0.575f, 0.755f, 5.8f, 9.8f);

                case AppendageKind.GenericTail:
                    if (facing == Rot4.South) return Spec(kind, AppendageSlot.Tail, 0.470f, 0.420f, 0.320f, 0.080f, 5.8f, 10.2f);
                    if (facing == Rot4.North) return Spec(kind, AppendageSlot.Tail, 0.500f, 0.420f, 0.500f, 0.080f, 5.8f, 10.2f);
                    return Spec(kind, AppendageSlot.Tail, 0.430f, 0.440f, 0.120f, 0.220f, 5.8f, 10.2f);

                case AppendageKind.GenericWingLeft:
                    if (facing == Rot4.South) return Spec(kind, AppendageSlot.LeftWing, 0.560f, 0.535f, 0.760f, 0.360f, 4.0f, 7.2f);
                    if (facing == Rot4.North) return Spec(kind, AppendageSlot.LeftWing, 0.440f, 0.535f, 0.240f, 0.360f, 4.0f, 7.2f);
                    return Spec(kind, AppendageSlot.LeftWing, 0.470f, 0.525f, 0.220f, 0.240f, 4.0f, 7.2f);

                case AppendageKind.GenericWingRight:
                    if (facing == Rot4.South) return Spec(kind, AppendageSlot.RightWing, 0.440f, 0.535f, 0.240f, 0.360f, 4.0f, 7.2f);
                    if (facing == Rot4.North) return Spec(kind, AppendageSlot.RightWing, 0.560f, 0.535f, 0.760f, 0.360f, 4.0f, 7.2f);
                    return Spec(kind, AppendageSlot.RightWing, 0.470f, 0.525f, 0.220f, 0.240f, 4.0f, 7.2f);

                default:
                    return default;
            }
        }

        private static AppendageRigSpec Spec(
            AppendageKind kind,
            AppendageSlot slot,
            float rx,
            float ry,
            float tx,
            float ty,
            float maxRootDeg,
            float maxTipDeg,
            bool isDualSymmetric = false)
        {
            return new AppendageRigSpec(kind, slot, new Vector2(rx, ry), new Vector2(tx, ty), maxRootDeg, maxTipDeg, isDualSymmetric);
        }

        private static bool Contains(string haystack, string needle)
        {
            return !string.IsNullOrEmpty(haystack) && haystack.IndexOf(needle, StringComparison.OrdinalIgnoreCase) >= 0;
        }

        private static bool Contains3(string a, string b, string c, string needle)
        {
            return Contains(a, needle) || Contains(b, needle) || Contains(c, needle);
        }

        private static bool Contains5(string a, string b, string c, string d, string e, string needle)
        {
            return Contains(a, needle) || Contains(b, needle) || Contains(c, needle) || Contains(d, needle) || Contains(e, needle);
        }

        private static bool ContainsAnyIn3(string a, string b, string c, string n1, string n2)
        {
            return Contains3(a, b, c, n1) || Contains3(a, b, c, n2);
        }

        private static bool ContainsAnyIn3(string a, string b, string c, string n1, string n2, string n3)
        {
            return Contains3(a, b, c, n1) || Contains3(a, b, c, n2) || Contains3(a, b, c, n3);
        }

        private static bool ContainsAnyIn3(string a, string b, string c, string n1, string n2, string n3, string n4)
        {
            return Contains3(a, b, c, n1) || Contains3(a, b, c, n2) || Contains3(a, b, c, n3) || Contains3(a, b, c, n4);
        }

        private static bool ContainsAnyIn5(string a, string b, string c, string d, string e, string n1, string n2, string n3, string n4, string n5)
        {
            return Contains5(a, b, c, d, e, n1)
                || Contains5(a, b, c, d, e, n2)
                || Contains5(a, b, c, d, e, n3)
                || Contains5(a, b, c, d, e, n4)
                || Contains5(a, b, c, d, e, n5);
        }
    }
}
