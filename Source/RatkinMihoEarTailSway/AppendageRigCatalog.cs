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

        // 28. Anthrosonae Biotech Cosmetic Genes (16 Ears, 15 Tails, 1 Griffin Wings; No Chest / No Fur)
        AnthroEarShort = 102,
        AnthroEarTall = 103,
        AnthroEarRabbit = 104,
        AnthroEarWide = 105,
        AnthroEarShark = 106,
        AnthroEarDroopy = 107,
        AnthroTailStub = 108,
        AnthroTailStubHigh = 109,
        AnthroTailCurled = 110,
        AnthroTailGriff = 111,
        AnthroTailLong = 112,
        AnthroTailCow = 113,
        AnthroTailHyena = 114,
        AnthroTailShark = 115,
        AnthroGriffWings = 116,

        // 29. Vivi Race (gguake.race.vivi: Antennae + Upper/Lower Bee Wings)
        ViviAntennaLeft = 117,
        ViviAntennaRight = 118,
        ViviUpperWingLeft = 119,
        ViviUpperWingRight = 120,
        ViviWingLeft = 121,
        ViviWingRight = 122,

        // 30. Anty, Nyaron, Revia (HAR & Biotech), Bori
        AntyEarLeft = 123,
        AntyEarRight = 124,
        AntyTail = 125,
        NyaronEarLeft = 126,
        NyaronEarRight = 127,
        NyaronTail = 128,
        ReviaEarLeft = 129,
        ReviaEarRight = 130,
        ReviaDualEar = 131,
        ReviaTail = 132,
        BoriEarLeft = 133,
        BoriEarRight = 134,
        BoriTail = 135,

        // 31. Ayameduki Extended Races (Nearmare, Xenoorca, Littluna, Solark, Qualeela)
        AyaNearmareWings = 136,
        AyaXenoorcaGills = 137,
        AyaXenoorcaFillet = 138,
        AyaLittlunaWings = 139,
        AyaSolarkWings = 140,
        AyaQualeelaWings = 141,

        // 32. Monstergirl Races & Major Biotech Xenotype Packs (VRE, Alpha Genes, Big & Small)
        MonstergirlTail = 142,
        MonstergirlWings = 143,
        VreSauridFrilledEars = 144,
        VreSauridGeckoTail = 145,
        VreLycanWolfTail = 146,
        VreInsectorAntennae = 147,
        BiotechWideWings = 148,

        // 33. SnowRabbit (雪兔族: Upright SR Ears + Lop BLUECUP/LAZY Ears + Round STAR Ears + Cotton & Long Tails)
        SnowRabbitEarLeft = 149,
        SnowRabbitEarRight = 150,
        SnowRabbitLopEarLeft = 151,
        SnowRabbitLopEarRight = 152,
        SnowRabbitStarEarLeft = 153,
        SnowRabbitStarEarRight = 154,
        SnowRabbitTail = 155,
        SnowRabbitLongTail = 156,

        // 250. Dynamic custom XML / Workbench-calibrated appendage rig (distinguished by CustomRigId)
        CustomXmlAppendage = 250,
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
        public readonly int CustomRigId;

        public AppendageRigSpec(
            AppendageKind kind,
            AppendageSlot slot,
            Vector2 rootTexUV,
            Vector2 tipTexUV,
            float maxRootDeg,
            float maxTipDeg,
            bool isDualSymmetric = false,
            bool isValid = true,
            int customRigId = 0)
        {
            Kind = kind;
            Slot = slot;
            RootTexUV = rootTexUV;
            TipTexUV = tipTexUV;
            MaxRootRad = maxRootDeg * Mathf.Deg2Rad;
            MaxTipRad = maxTipDeg * Mathf.Deg2Rad;
            IsDualSymmetric = isDualSymmetric;
            IsValid = isValid;
            CustomRigId = customRigId;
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

            bool isCalibPreview = ReferenceEquals(pawn, Dialog_BodyPhysicsCalibrator.ActiveLivePreviewPawn);
            if (!isCalibPreview && (parms.Portrait || parms.flags.FlagSet(PawnRenderFlags.Cache) || parms.Statue))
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

        public static bool IsAnthrosonae(AppendageKind kind)
        {
            return kind >= AppendageKind.AnthroEarShort && kind <= AppendageKind.AnthroGriffWings;
        }

        public static bool IsReviaBiotech(AppendageKind kind)
        {
            return kind >= AppendageKind.ReviaEarLeft && kind <= AppendageKind.ReviaTail;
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

            // --- 21c. Anthrosonae (ATK.Anthrosonae: 16 Ears, 15 Tails, 1 Griffin Wings; Fur & Headbones excluded) ---
            if (Contains3(addonPath, propTexPath, matTexName, "Anthrosonae/") || Contains(partName, "ATK_Anthro"))
            {
                if (ContainsAnyIn3(addonPath, propTexPath, matTexName, "Headbones", "FacialOverlays", "/Bodies/", "/Heads/")
                    || Contains(partName, "Headbone")
                    || Contains(partName, "FacialStripes")
                    || Contains(partName, "Fur")
                    || Contains(partName, "Skin"))
                {
                    return AppendageKind.None;
                }

                if (Contains3(addonPath, propTexPath, matTexName, "AnthrogriffBackbone") || Contains(partName, "AnthrogriffBackbone"))
                    return AppendageKind.AnthroGriffWings;

                if (Contains3(addonPath, propTexPath, matTexName, "HeadAttachments/Ears/") || Contains(partName, "Ears"))
                {
                    if (Contains3(addonPath, propTexPath, matTexName, "AnthrogoatEarsB") || Contains(partName, "Ears_Droopy"))
                        return AppendageKind.AnthroEarDroopy;
                    if (Contains3(addonPath, propTexPath, matTexName, "AnthrorabbitEars") || Contains(partName, "AnthrorabbitEars"))
                        return AppendageKind.AnthroEarRabbit;
                    if (Contains3(addonPath, propTexPath, matTexName, "AnthrosharkEars") || Contains(partName, "AnthrosharkEars"))
                        return AppendageKind.AnthroEarShark;
                    if (ContainsAnyIn3(addonPath, propTexPath, matTexName, "AnthrocowEars", "AnthrodeerEars", "AnthrodrakeEars", "AnthrogoatEarsA"))
                        return AppendageKind.AnthroEarWide;
                    if (ContainsAnyIn3(addonPath, propTexPath, matTexName, "AnthrofoxEars", "AnthrohorseEars", "AnthrohyenaEars", "AnthrowolfEars"))
                        return AppendageKind.AnthroEarTall;
                    return AppendageKind.AnthroEarShort;
                }

                if (Contains3(addonPath, propTexPath, matTexName, "BodyAttachments/Tails/") || Contains(partName, "Tail"))
                {
                    if (ContainsAnyIn3(addonPath, propTexPath, matTexName, "AnthrobearTail", "AnthropandaTail", "AnthrogoatTail"))
                        return AppendageKind.AnthroTailStub;
                    if (ContainsAnyIn3(addonPath, propTexPath, matTexName, "AnthrodeerTail", "AnthrorabbitTail"))
                        return AppendageKind.AnthroTailStubHigh;
                    if (Contains3(addonPath, propTexPath, matTexName, "AnthrogriffTail"))
                        return AppendageKind.AnthroTailGriff;
                    if (Contains3(addonPath, propTexPath, matTexName, "AnthrosharkTail"))
                        return AppendageKind.AnthroTailShark;
                    if (Contains3(addonPath, propTexPath, matTexName, "AnthrocowTail"))
                        return AppendageKind.AnthroTailCow;
                    if (Contains3(addonPath, propTexPath, matTexName, "AnthrohyenaTail"))
                        return AppendageKind.AnthroTailHyena;
                    if (ContainsAnyIn3(addonPath, propTexPath, matTexName, "AnthrodrakeTail", "AnthrohorseTail", "AnthrowolfTail"))
                        return AppendageKind.AnthroTailLong;
                    return AppendageKind.AnthroTailCurled;
                }

                return AppendageKind.None;
            }

            // --- 21d. Vivi Race (gguake.race.vivi: Antennae + Upper/Lower Wings) ---
            if (Contains3(addonPath, propTexPath, matTexName, "Pawn/Vivi/BodyParts/"))
            {
                if (Contains3(addonPath, propTexPath, matTexName, "AntennaL")) return AppendageKind.ViviAntennaLeft;
                if (Contains3(addonPath, propTexPath, matTexName, "AntennaR")) return AppendageKind.ViviAntennaRight;
                if (Contains3(addonPath, propTexPath, matTexName, "UpperWingL")) return AppendageKind.ViviUpperWingLeft;
                if (Contains3(addonPath, propTexPath, matTexName, "UpperWingR")) return AppendageKind.ViviUpperWingRight;
                if (Contains3(addonPath, propTexPath, matTexName, "WingL")) return AppendageKind.ViviWingLeft;
                if (Contains3(addonPath, propTexPath, matTexName, "WingR")) return AppendageKind.ViviWingRight;
                return AppendageKind.None;
            }

            // --- 21e. Anty the War Ant (Roo.AntyRaceMod) ---
            if (Contains3(addonPath, propTexPath, matTexName, "Antylike/"))
            {
                if (Contains3(addonPath, propTexPath, matTexName, "Antylike/Ear/EarL/")) return AppendageKind.AntyEarLeft;
                if (Contains3(addonPath, propTexPath, matTexName, "Antylike/Ear/EarR/")) return AppendageKind.AntyEarRight;
                if (Contains3(addonPath, propTexPath, matTexName, "Antylike/Tails/ATTail")) return AppendageKind.AntyTail;
                return AppendageKind.None;
            }

            // --- 21f. Nyaron Race (Farmradish.Nyaron) ---
            if (Contains3(addonPath, propTexPath, matTexName, "Cat_LeftFrontEar") || Contains3(addonPath, propTexPath, matTexName, "Cat_LeftBackEar"))
                return AppendageKind.NyaronEarLeft;
            if (Contains3(addonPath, propTexPath, matTexName, "Cat_RightFrontEar") || Contains3(addonPath, propTexPath, matTexName, "Cat_RightBackEar"))
                return AppendageKind.NyaronEarRight;
            if (Contains3(addonPath, propTexPath, matTexName, "Things/Pawn/Addons/Tails/Tail")
                && !Contains3(addonPath, propTexPath, matTexName, "DogTail")
                && !Contains3(addonPath, propTexPath, matTexName, "SPTail"))
                return AppendageKind.NyaronTail;

            // --- 21g. Revia Race (HAR & Biotech: Fox Ears + 1..9 Tails) ---
            if (Contains3(addonPath, propTexPath, matTexName, "Things/Ears/") || Contains(partName, "Revia"))
            {
                if (Contains3(addonPath, propTexPath, matTexName, "EarNone")) return AppendageKind.None;
                if (Contains3(addonPath, propTexPath, matTexName, "EarLeft")) return AppendageKind.ReviaEarLeft;
                if (Contains3(addonPath, propTexPath, matTexName, "EarRight")) return AppendageKind.ReviaEarRight;
                if (Contains3(addonPath, propTexPath, matTexName, "EarMerged")) return AppendageKind.ReviaDualEar;
            }
            if (Contains3(addonPath, propTexPath, matTexName, "Things/Tails/Tail"))
                return AppendageKind.ReviaTail;

            // --- 21h. Bori Race (Millap.Bori) ---
            if (Contains3(addonPath, propTexPath, matTexName, "Bori_EarLeft")) return AppendageKind.BoriEarLeft;
            if (Contains3(addonPath, propTexPath, matTexName, "Bori_EarRight")) return AppendageKind.BoriEarRight;
            if (ContainsAnyIn3(addonPath, propTexPath, matTexName, "Addons/Tails/DogTail", "Addons/Tails/SPTail"))
                return AppendageKind.BoriTail;

            // --- 21i. Ayameduki Extended Races (Nearmare, Xenoorca, Littluna, Solark, Qualeela) ---
            if (Contains3(addonPath, propTexPath, matTexName, "HAR_NM/body_P/Wing")) return AppendageKind.AyaNearmareWings;
            if (Contains3(addonPath, propTexPath, matTexName, "HAR_XO/body_P/Gills")) return AppendageKind.AyaXenoorcaGills;
            if (Contains3(addonPath, propTexPath, matTexName, "HAR_XO/body_P/Fillet")) return AppendageKind.AyaXenoorcaFillet;
            if (Contains3(addonPath, propTexPath, matTexName, "HAR_LL/body_P/Wing")) return AppendageKind.AyaLittlunaWings;
            if (Contains3(addonPath, propTexPath, matTexName, "HAR_SA/body_P/Wing")) return AppendageKind.AyaSolarkWings;
            if (Contains3(addonPath, propTexPath, matTexName, "HAR_QL/body_P/Wing")) return AppendageKind.AyaQualeelaWings;

            // --- 21j. Monstergirl Races (Razar1.MonstergirlRaces) ---
            if (ContainsAnyIn3(addonPath, propTexPath, matTexName, "Catgirl/Tail/", "Foxgirl/Tail/", "Dragongirl/Tail/"))
                return AppendageKind.MonstergirlTail;
            if (ContainsAnyIn3(addonPath, propTexPath, matTexName, "ForestFairy/Wings/", "IceFairy/Wings/", "Harpy/Wings/"))
                return AppendageKind.MonstergirlWings;

            // --- 21k. Major Biotech Xenotype Packs (VRE Saurid/Lycanthrope/Insector, Alpha Genes, Big & Small) ---
            if (Contains3(addonPath, propTexPath, matTexName, "FrilledEars"))
                return AppendageKind.VreSauridFrilledEars;
            if (Contains3(addonPath, propTexPath, matTexName, "GeckoTail"))
                return AppendageKind.VreSauridGeckoTail;
            if (Contains3(addonPath, propTexPath, matTexName, "BodyAttachments/WolfTail"))
                return AppendageKind.VreLycanWolfTail;
            if (Contains3(addonPath, propTexPath, matTexName, "InsectoidAntennas"))
                return AppendageKind.VreInsectorAntennae;
            if (ContainsAnyIn3(addonPath, propTexPath, matTexName, "AG_BatWings", "AG_DemonWings", "AG_BumbledroneWings")
                || ContainsAnyIn3(addonPath, propTexPath, matTexName, "BS_BodyAttachments/BS_Wings/", "BS_DemonWings"))
                return AppendageKind.BiotechWideWings;

            // --- 21l. SnowRabbit (雪兔族: Gugustar.SnowRabbitRaceBeta) ---
            if (ContainsAnyIn3(addonPath, propTexPath, matTexName, "SR_Bodies/SREar/", "SR_EarLeft", "SR_EarRight")
                || ContainsAnyIn3(addonPath, propTexPath, matTexName, "BLUECUP_Ear", "LAZY_Ear", "STAR_Ear", "BSR_Ear"))
            {
                if (ContainsAnyIn3(addonPath, propTexPath, matTexName, "BLUECUP_EarLeft", "LAZY_EarLeft"))
                    return AppendageKind.SnowRabbitLopEarLeft;
                if (ContainsAnyIn3(addonPath, propTexPath, matTexName, "BLUECUP_EarRight", "LAZY_EarRight"))
                    return AppendageKind.SnowRabbitLopEarRight;
                if (Contains3(addonPath, propTexPath, matTexName, "STAR_EarLeft"))
                    return AppendageKind.SnowRabbitStarEarLeft;
                if (Contains3(addonPath, propTexPath, matTexName, "STAR_EarRight"))
                    return AppendageKind.SnowRabbitStarEarRight;
                if (ContainsAnyIn3(addonPath, propTexPath, matTexName, "SR_EarLeft", "BSR_EarLeft"))
                    return AppendageKind.SnowRabbitEarLeft;
                if (ContainsAnyIn3(addonPath, propTexPath, matTexName, "SR_EarRight", "BSR_EarRight"))
                    return AppendageKind.SnowRabbitEarRight;
            }
            if (ContainsAnyIn3(addonPath, propTexPath, matTexName, "SR_Bodies/SRTail/", "SR_Tail", "BSR_Tail")
                || ContainsAnyIn3(addonPath, propTexPath, matTexName, "BLUECUP_Tail", "LAZY_Tail", "STAR_Tail"))
            {
                if (ContainsAnyIn3(addonPath, propTexPath, matTexName, "BLUECUP_Tail", "LAZY_Tail", "STAR_Tail"))
                    return AppendageKind.SnowRabbitLongTail;
                return AppendageKind.SnowRabbitTail;
            }

            // --- 22. Generic HAR & Biotech Gene Fallback (VRE, Alpha Genes, Big & Small, Roo's Faun, Monstergirl, etc.) ---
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
                if (!alignWithHead && (Contains5(addonPath, propTexPath, matTexName, partName, partLabel, "Tail")
                    || Contains5(addonPath, propTexPath, matTexName, partName, partLabel, "Tentacle")
                    || Contains5(addonPath, propTexPath, matTexName, partName, partLabel, "Fin")))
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

                // --- 2. Milira (Unified 2-Layer Wing Rig: Front & Behind share identical shoulder-to-tip UV rig so inner root & outer feathers sway as one seamless wing) ---
                case AppendageKind.MiliraWingLeft:
                    if (facing == Rot4.East) return default;
                    if (facing == Rot4.South) return Spec(kind, AppendageSlot.LeftWing, 0.545f, 0.460f, 0.815f, 0.250f, 4.5f, 8.2f);
                    if (facing == Rot4.North) return Spec(kind, AppendageSlot.LeftWing, 0.480f, 0.460f, 0.215f, 0.180f, 4.5f, 8.2f);
                    if (facing == Rot4.West && !flipped) return Spec(kind, AppendageSlot.LeftWing, 0.515f, 0.455f, 0.335f, 0.085f, 4.5f, 8.2f);
                    return Spec(kind, AppendageSlot.LeftWing, 0.485f, 0.455f, 0.665f, 0.085f, 4.5f, 8.2f);

                case AppendageKind.MiliraWingRight:
                    if (facing == Rot4.West) return default;
                    if (facing == Rot4.South) return Spec(kind, AppendageSlot.RightWing, 0.455f, 0.460f, 0.185f, 0.250f, 4.5f, 8.2f);
                    if (facing == Rot4.North) return Spec(kind, AppendageSlot.RightWing, 0.520f, 0.460f, 0.785f, 0.180f, 4.5f, 8.2f);
                    return Spec(kind, AppendageSlot.RightWing, 0.485f, 0.455f, 0.665f, 0.085f, 4.5f, 8.2f);

                case AppendageKind.MiliraWingLeftBehind:
                    if (facing == Rot4.West) return default;
                    if (facing == Rot4.South) return Spec(kind, AppendageSlot.LeftWing, 0.545f, 0.460f, 0.815f, 0.250f, 4.5f, 8.2f);
                    if (facing == Rot4.North) return Spec(kind, AppendageSlot.LeftWing, 0.480f, 0.460f, 0.215f, 0.180f, 4.5f, 8.2f);
                    return Spec(kind, AppendageSlot.LeftWing, 0.485f, 0.455f, 0.665f, 0.085f, 4.5f, 8.2f);

                case AppendageKind.MiliraWingRightBehind:
                    if (facing == Rot4.East) return default;
                    if (facing == Rot4.South) return Spec(kind, AppendageSlot.RightWing, 0.455f, 0.460f, 0.185f, 0.250f, 4.5f, 8.2f);
                    if (facing == Rot4.North) return Spec(kind, AppendageSlot.RightWing, 0.520f, 0.460f, 0.785f, 0.180f, 4.5f, 8.2f);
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

                // --- 29. Anthrosonae (ATK.Anthrosonae: 16 Ears, 15 Tails, 1 Griffin Wings) ---
                case AppendageKind.AnthroEarShort:
                    if (facing == Rot4.South || facing == Rot4.North)
                        return Spec(kind, AppendageSlot.DualSymmetricEar, 0.365f, 0.560f, 0.285f, 0.675f, 5.4f, 9.2f, isDualSymmetric: true);
                    return Spec(kind, AppendageSlot.RightEar, 0.445f, 0.560f, 0.385f, 0.680f, 5.4f, 9.2f);

                case AppendageKind.AnthroEarTall:
                    if (facing == Rot4.South || facing == Rot4.North)
                        return Spec(kind, AppendageSlot.DualSymmetricEar, 0.380f, 0.580f, 0.325f, 0.780f, 6.2f, 10.6f, isDualSymmetric: true);
                    return Spec(kind, AppendageSlot.RightEar, 0.445f, 0.580f, 0.440f, 0.770f, 6.2f, 10.6f);

                case AppendageKind.AnthroEarRabbit:
                    if (facing == Rot4.South || facing == Rot4.North)
                        return Spec(kind, AppendageSlot.DualSymmetricEar, 0.360f, 0.580f, 0.330f, 0.940f, 6.5f, 11.4f, isDualSymmetric: true);
                    return Spec(kind, AppendageSlot.RightEar, 0.440f, 0.580f, 0.480f, 0.940f, 6.5f, 11.4f);

                case AppendageKind.AnthroEarWide:
                    if (facing == Rot4.South || facing == Rot4.North)
                        return Spec(kind, AppendageSlot.DualSymmetricEar, 0.365f, 0.550f, 0.175f, 0.600f, 5.8f, 9.8f, isDualSymmetric: true);
                    return Spec(kind, AppendageSlot.RightEar, 0.460f, 0.540f, 0.265f, 0.590f, 5.8f, 9.8f);

                case AppendageKind.AnthroEarShark:
                    if (facing == Rot4.South || facing == Rot4.North)
                        return Spec(kind, AppendageSlot.DualSymmetricEar, 0.365f, 0.575f, 0.230f, 0.740f, 5.6f, 9.5f, isDualSymmetric: true);
                    return Spec(kind, AppendageSlot.RightEar, 0.455f, 0.570f, 0.320f, 0.720f, 5.6f, 9.5f);

                case AppendageKind.AnthroEarDroopy:
                    if (facing == Rot4.South || facing == Rot4.North)
                        return Spec(kind, AppendageSlot.DualSymmetricEar, 0.365f, 0.550f, 0.180f, 0.360f, 5.8f, 10.2f, isDualSymmetric: true);
                    return Spec(kind, AppendageSlot.RightEar, 0.460f, 0.560f, 0.300f, 0.360f, 5.8f, 10.2f);

                case AppendageKind.AnthroTailStub:
                    if (facing == Rot4.South) return default;
                    if (facing == Rot4.North) return Spec(kind, AppendageSlot.Tail, 0.500f, 0.660f, 0.500f, 0.460f, 4.5f, 8.0f);
                    return Spec(kind, AppendageSlot.Tail, 0.900f, 0.560f, 0.650f, 0.560f, 4.5f, 8.0f);

                case AppendageKind.AnthroTailStubHigh:
                    if (facing == Rot4.South) return default;
                    if (facing == Rot4.North) return Spec(kind, AppendageSlot.Tail, 0.500f, 0.800f, 0.500f, 0.580f, 4.5f, 8.0f);
                    return Spec(kind, AppendageSlot.Tail, 0.880f, 0.640f, 0.660f, 0.640f, 4.5f, 8.0f);

                case AppendageKind.AnthroTailCurled:
                    if (facing == Rot4.South) return Spec(kind, AppendageSlot.Tail, 0.630f, 0.600f, 0.140f, 0.540f, 6.2f, 11.2f);
                    if (facing == Rot4.North) return Spec(kind, AppendageSlot.Tail, 0.480f, 0.680f, 0.480f, 0.120f, 6.2f, 11.2f);
                    return Spec(kind, AppendageSlot.Tail, 0.890f, 0.550f, 0.280f, 0.480f, 6.2f, 11.2f);

                case AppendageKind.AnthroTailGriff:
                    if (facing == Rot4.South) return Spec(kind, AppendageSlot.Tail, 0.630f, 0.600f, 0.150f, 0.720f, 6.0f, 10.8f);
                    if (facing == Rot4.North) return Spec(kind, AppendageSlot.Tail, 0.480f, 0.680f, 0.340f, 0.120f, 6.0f, 10.8f);
                    return Spec(kind, AppendageSlot.Tail, 0.890f, 0.560f, 0.240f, 0.680f, 6.0f, 10.8f);

                case AppendageKind.AnthroTailLong:
                    if (facing == Rot4.South) return Spec(kind, AppendageSlot.Tail, 0.620f, 0.640f, 0.140f, 0.420f, 6.2f, 11.0f);
                    if (facing == Rot4.North) return Spec(kind, AppendageSlot.Tail, 0.480f, 0.740f, 0.500f, 0.160f, 6.2f, 11.0f);
                    return Spec(kind, AppendageSlot.Tail, 0.880f, 0.580f, 0.300f, 0.180f, 6.2f, 11.0f);

                case AppendageKind.AnthroTailCow:
                    if (facing == Rot4.South) return Spec(kind, AppendageSlot.Tail, 0.620f, 0.620f, 0.240f, 0.500f, 6.0f, 10.5f);
                    if (facing == Rot4.North) return Spec(kind, AppendageSlot.Tail, 0.480f, 0.700f, 0.440f, 0.250f, 6.0f, 10.5f);
                    return Spec(kind, AppendageSlot.Tail, 0.900f, 0.560f, 0.480f, 0.480f, 6.0f, 10.5f);

                case AppendageKind.AnthroTailHyena:
                    if (facing == Rot4.South) return Spec(kind, AppendageSlot.Tail, 0.860f, 0.560f, 0.480f, 0.520f, 5.8f, 10.2f);
                    if (facing == Rot4.North) return Spec(kind, AppendageSlot.Tail, 0.480f, 0.680f, 0.400f, 0.220f, 5.8f, 10.2f);
                    return Spec(kind, AppendageSlot.Tail, 0.680f, 0.640f, 0.240f, 0.740f, 5.8f, 10.2f);

                case AppendageKind.AnthroTailShark:
                    if (facing == Rot4.South) return Spec(kind, AppendageSlot.Tail, 0.780f, 0.600f, 0.180f, 0.680f, 5.8f, 10.5f);
                    if (facing == Rot4.North) return Spec(kind, AppendageSlot.Tail, 0.520f, 0.860f, 0.480f, 0.100f, 5.8f, 10.5f);
                    return Spec(kind, AppendageSlot.Tail, 0.780f, 0.660f, 0.120f, 0.140f, 5.8f, 10.5f);

                case AppendageKind.AnthroGriffWings:
                    if (facing == Rot4.South || facing == Rot4.North)
                        return Spec(kind, AppendageSlot.DualSymmetricWing, 0.445f, 0.595f, 0.240f, 0.340f, 4.2f, 7.6f, isDualSymmetric: true);
                    return Spec(kind, AppendageSlot.LeftWing, 0.445f, 0.595f, 0.220f, 0.350f, 4.2f, 7.6f);

                // --- 30. Vivi Race (Antennae + Upper/Lower Bee Wings) ---
                case AppendageKind.ViviAntennaLeft:
                    if (facing == Rot4.South) return Spec(kind, AppendageSlot.LeftEar, 0.620f, 0.610f, 0.725f, 0.635f, 6.2f, 11.2f);
                    if (facing == Rot4.North) return Spec(kind, AppendageSlot.LeftEar, 0.380f, 0.670f, 0.300f, 0.820f, 6.2f, 11.2f);
                    return Spec(kind, AppendageSlot.LeftEar, 0.610f, 0.610f, 0.700f, 0.690f, 6.2f, 11.2f);

                case AppendageKind.ViviAntennaRight:
                    if (facing == Rot4.South) return Spec(kind, AppendageSlot.RightEar, 0.380f, 0.610f, 0.275f, 0.635f, 6.2f, 11.2f);
                    if (facing == Rot4.North) return Spec(kind, AppendageSlot.RightEar, 0.620f, 0.670f, 0.700f, 0.820f, 6.2f, 11.2f);
                    return Spec(kind, AppendageSlot.RightEar, 0.540f, 0.610f, 0.600f, 0.750f, 6.2f, 11.2f);

                case AppendageKind.ViviUpperWingLeft:
                    if (facing == Rot4.South) return Spec(kind, AppendageSlot.LeftWing, 0.520f, 0.580f, 0.740f, 0.720f, 4.6f, 8.4f);
                    if (facing == Rot4.North) return Spec(kind, AppendageSlot.LeftWing, 0.480f, 0.580f, 0.260f, 0.720f, 4.6f, 8.4f);
                    return Spec(kind, AppendageSlot.LeftWing, 0.380f, 0.580f, 0.140f, 0.660f, 4.6f, 8.4f);

                case AppendageKind.ViviUpperWingRight:
                    if (facing == Rot4.South) return Spec(kind, AppendageSlot.RightWing, 0.480f, 0.580f, 0.260f, 0.720f, 4.6f, 8.4f);
                    if (facing == Rot4.North) return Spec(kind, AppendageSlot.RightWing, 0.520f, 0.580f, 0.740f, 0.720f, 4.6f, 8.4f);
                    return Spec(kind, AppendageSlot.RightWing, 0.350f, 0.580f, 0.180f, 0.720f, 4.6f, 8.4f);

                case AppendageKind.ViviWingLeft:
                    if (facing == Rot4.South) return Spec(kind, AppendageSlot.LeftWing, 0.515f, 0.525f, 0.680f, 0.380f, 4.4f, 8.0f);
                    if (facing == Rot4.North) return Spec(kind, AppendageSlot.LeftWing, 0.485f, 0.525f, 0.320f, 0.380f, 4.4f, 8.0f);
                    return Spec(kind, AppendageSlot.LeftWing, 0.420f, 0.525f, 0.220f, 0.480f, 4.4f, 8.0f);

                case AppendageKind.ViviWingRight:
                    if (facing == Rot4.South) return Spec(kind, AppendageSlot.RightWing, 0.485f, 0.525f, 0.320f, 0.380f, 4.4f, 8.0f);
                    if (facing == Rot4.North) return Spec(kind, AppendageSlot.RightWing, 0.515f, 0.525f, 0.680f, 0.380f, 4.4f, 8.0f);
                    return Spec(kind, AppendageSlot.RightWing, 0.400f, 0.525f, 0.200f, 0.420f, 4.4f, 8.0f);

                // --- 31. Anty, Nyaron, Revia, Bori ---
                case AppendageKind.AntyEarLeft:
                    if (facing == Rot4.East) return default;
                    if (facing == Rot4.South) return Spec(kind, AppendageSlot.LeftEar, 0.580f, 0.600f, 0.720f, 0.430f, 6.2f, 11.2f);
                    if (facing == Rot4.North) return Spec(kind, AppendageSlot.LeftEar, 0.420f, 0.600f, 0.280f, 0.430f, 6.2f, 11.2f);
                    return Spec(kind, AppendageSlot.LeftEar, 0.420f, 0.600f, 0.280f, 0.430f, 6.2f, 11.2f);

                case AppendageKind.AntyEarRight:
                    if (facing == Rot4.West) return default;
                    if (facing == Rot4.South) return Spec(kind, AppendageSlot.RightEar, 0.420f, 0.600f, 0.280f, 0.430f, 6.2f, 11.2f);
                    if (facing == Rot4.North) return Spec(kind, AppendageSlot.RightEar, 0.580f, 0.600f, 0.720f, 0.430f, 6.2f, 11.2f);
                    return Spec(kind, AppendageSlot.RightEar, 0.580f, 0.600f, 0.720f, 0.430f, 6.2f, 11.2f);

                case AppendageKind.AntyTail:
                    if (facing == Rot4.South) return default;
                    if (facing == Rot4.North) return Spec(kind, AppendageSlot.Tail, 0.500f, 0.440f, 0.500f, 0.250f, 4.5f, 8.0f);
                    return Spec(kind, AppendageSlot.Tail, 0.420f, 0.400f, 0.240f, 0.280f, 4.5f, 8.0f);

                case AppendageKind.NyaronEarLeft:
                    if (facing == Rot4.East) return default;
                    if (facing == Rot4.South) return Spec(kind, AppendageSlot.LeftEar, 0.600f, 0.600f, 0.670f, 0.730f, 6.0f, 10.4f);
                    if (facing == Rot4.North) return Spec(kind, AppendageSlot.LeftEar, 0.370f, 0.600f, 0.300f, 0.700f, 6.0f, 10.4f);
                    return Spec(kind, AppendageSlot.LeftEar, 0.550f, 0.600f, 0.550f, 0.700f, 6.0f, 10.4f);

                case AppendageKind.NyaronEarRight:
                    if (facing == Rot4.West) return default;
                    if (facing == Rot4.South) return Spec(kind, AppendageSlot.RightEar, 0.380f, 0.600f, 0.310f, 0.730f, 6.0f, 10.4f);
                    if (facing == Rot4.North) return Spec(kind, AppendageSlot.RightEar, 0.620f, 0.600f, 0.690f, 0.700f, 6.0f, 10.4f);
                    return Spec(kind, AppendageSlot.RightEar, 0.450f, 0.600f, 0.450f, 0.700f, 6.0f, 10.4f);

                case AppendageKind.NyaronTail:
                    if (facing == Rot4.South) return default;
                    if (facing == Rot4.North) return Spec(kind, AppendageSlot.Tail, 0.500f, 0.400f, 0.500f, 0.620f, 6.2f, 11.2f);
                    return Spec(kind, AppendageSlot.Tail, 0.560f, 0.420f, 0.380f, 0.640f, 6.2f, 11.2f);

                case AppendageKind.ReviaEarLeft:
                    if (facing == Rot4.South) return Spec(kind, AppendageSlot.LeftEar, 0.600f, 0.600f, 0.650f, 0.820f, 6.0f, 10.6f);
                    if (facing == Rot4.North) return Spec(kind, AppendageSlot.LeftEar, 0.380f, 0.600f, 0.320f, 0.820f, 6.0f, 10.6f);
                    return Spec(kind, AppendageSlot.LeftEar, 0.600f, 0.600f, 0.650f, 0.820f, 6.0f, 10.6f);

                case AppendageKind.ReviaEarRight:
                    if (facing == Rot4.South) return Spec(kind, AppendageSlot.RightEar, 0.380f, 0.600f, 0.320f, 0.820f, 6.0f, 10.6f);
                    if (facing == Rot4.North) return Spec(kind, AppendageSlot.RightEar, 0.600f, 0.600f, 0.650f, 0.820f, 6.0f, 10.6f);
                    return Spec(kind, AppendageSlot.RightEar, 0.600f, 0.600f, 0.650f, 0.820f, 6.0f, 10.6f);

                case AppendageKind.ReviaDualEar:
                    if (facing == Rot4.South || facing == Rot4.North)
                        return Spec(kind, AppendageSlot.DualSymmetricEar, 0.380f, 0.600f, 0.320f, 0.820f, 6.0f, 10.6f, isDualSymmetric: true);
                    return Spec(kind, AppendageSlot.RightEar, 0.600f, 0.600f, 0.650f, 0.820f, 6.0f, 10.6f);

                case AppendageKind.ReviaTail:
                    if (facing == Rot4.South) return Spec(kind, AppendageSlot.Tail, 0.500f, 0.380f, 0.540f, 0.860f, 5.8f, 10.5f);
                    if (facing == Rot4.North) return Spec(kind, AppendageSlot.Tail, 0.500f, 0.620f, 0.540f, 0.120f, 5.8f, 10.5f);
                    return Spec(kind, AppendageSlot.Tail, 0.550f, 0.640f, 0.160f, 0.220f, 5.8f, 10.5f);

                case AppendageKind.BoriEarLeft:
                    if (facing == Rot4.East) return default;
                    if (facing == Rot4.South) return Spec(kind, AppendageSlot.LeftEar, 0.580f, 0.580f, 0.620f, 0.700f, 5.8f, 10.0f);
                    if (facing == Rot4.North) return Spec(kind, AppendageSlot.LeftEar, 0.420f, 0.580f, 0.380f, 0.700f, 5.8f, 10.0f);
                    return Spec(kind, AppendageSlot.LeftEar, 0.520f, 0.580f, 0.520f, 0.720f, 5.8f, 10.0f);

                case AppendageKind.BoriEarRight:
                    if (facing == Rot4.West) return default;
                    if (facing == Rot4.South) return Spec(kind, AppendageSlot.RightEar, 0.420f, 0.580f, 0.380f, 0.700f, 5.8f, 10.0f);
                    if (facing == Rot4.North) return Spec(kind, AppendageSlot.RightEar, 0.580f, 0.580f, 0.620f, 0.700f, 5.8f, 10.0f);
                    return Spec(kind, AppendageSlot.RightEar, 0.480f, 0.580f, 0.480f, 0.720f, 5.8f, 10.0f);

                case AppendageKind.BoriTail:
                    if (facing == Rot4.South) return default;
                    if (facing == Rot4.North) return Spec(kind, AppendageSlot.Tail, 0.500f, 0.380f, 0.500f, 0.260f, 5.8f, 10.2f);
                    return Spec(kind, AppendageSlot.Tail, 0.340f, 0.340f, 0.220f, 0.440f, 5.8f, 10.2f);

                // --- 32. Ayameduki Extended Races ---
                case AppendageKind.AyaNearmareWings:
                    if (facing == Rot4.South || facing == Rot4.North)
                        return Spec(kind, AppendageSlot.DualSymmetricWing, 0.390f, 0.550f, 0.140f, 0.380f, 4.2f, 7.6f, isDualSymmetric: true);
                    return Spec(kind, AppendageSlot.LeftWing, 0.390f, 0.550f, 0.140f, 0.380f, 4.2f, 7.6f);

                case AppendageKind.AyaXenoorcaGills:
                    if (facing == Rot4.South || facing == Rot4.North)
                        return Spec(kind, AppendageSlot.DualSymmetricEar, 0.430f, 0.710f, 0.370f, 0.780f, 5.2f, 9.0f, isDualSymmetric: true);
                    return Spec(kind, AppendageSlot.RightEar, 0.470f, 0.710f, 0.420f, 0.780f, 5.2f, 9.0f);

                case AppendageKind.AyaXenoorcaFillet:
                    if (facing == Rot4.South || facing == Rot4.North)
                        return Spec(kind, AppendageSlot.DualSymmetricWing, 0.430f, 0.580f, 0.180f, 0.780f, 4.2f, 7.6f, isDualSymmetric: true);
                    return Spec(kind, AppendageSlot.LeftWing, 0.430f, 0.580f, 0.180f, 0.780f, 4.2f, 7.6f);

                case AppendageKind.AyaLittlunaWings:
                    if (facing == Rot4.South || facing == Rot4.North)
                        return Spec(kind, AppendageSlot.DualSymmetricWing, 0.420f, 0.540f, 0.160f, 0.780f, 4.4f, 7.8f, isDualSymmetric: true);
                    return Spec(kind, AppendageSlot.LeftWing, 0.420f, 0.540f, 0.200f, 0.800f, 4.4f, 7.8f);

                case AppendageKind.AyaSolarkWings:
                    if (facing == Rot4.South || facing == Rot4.North)
                        return Spec(kind, AppendageSlot.DualSymmetricWing, 0.420f, 0.500f, 0.080f, 0.420f, 4.0f, 7.2f, isDualSymmetric: true);
                    return Spec(kind, AppendageSlot.LeftWing, 0.420f, 0.500f, 0.120f, 0.560f, 4.0f, 7.2f);

                case AppendageKind.AyaQualeelaWings:
                    if (facing == Rot4.South || facing == Rot4.North)
                        return Spec(kind, AppendageSlot.DualSymmetricWing, 0.420f, 0.560f, 0.140f, 0.740f, 4.0f, 7.2f, isDualSymmetric: true);
                    return Spec(kind, AppendageSlot.LeftWing, 0.360f, 0.560f, 0.100f, 0.780f, 4.0f, 7.2f);

                // --- 33. Monstergirl Races & Major Biotech Xenotype Packs ---
                case AppendageKind.MonstergirlTail:
                    if (facing == Rot4.South) return Spec(kind, AppendageSlot.Tail, 0.400f, 0.340f, 0.220f, 0.440f, 6.0f, 10.8f);
                    if (facing == Rot4.North) return Spec(kind, AppendageSlot.Tail, 0.500f, 0.260f, 0.500f, 0.080f, 6.0f, 10.8f);
                    return Spec(kind, AppendageSlot.Tail, 0.340f, 0.340f, 0.140f, 0.220f, 6.0f, 10.8f);

                case AppendageKind.MonstergirlWings:
                    if (facing == Rot4.South || facing == Rot4.North)
                        return Spec(kind, AppendageSlot.DualSymmetricWing, 0.430f, 0.520f, 0.140f, 0.440f, 4.2f, 7.6f, isDualSymmetric: true);
                    return Spec(kind, AppendageSlot.LeftWing, 0.640f, 0.480f, 0.400f, 0.240f, 4.2f, 7.6f);

                case AppendageKind.VreSauridFrilledEars:
                    if (facing == Rot4.South || facing == Rot4.North)
                        return Spec(kind, AppendageSlot.DualSymmetricEar, 0.380f, 0.480f, 0.220f, 0.540f, 5.4f, 9.2f, isDualSymmetric: true);
                    return Spec(kind, AppendageSlot.RightEar, 0.480f, 0.480f, 0.360f, 0.520f, 5.4f, 9.2f);

                case AppendageKind.VreSauridGeckoTail:
                    if (facing == Rot4.South) return Spec(kind, AppendageSlot.Tail, 0.440f, 0.400f, 0.320f, 0.660f, 6.0f, 10.8f);
                    if (facing == Rot4.North) return Spec(kind, AppendageSlot.Tail, 0.500f, 0.580f, 0.560f, 0.200f, 6.0f, 10.8f);
                    return Spec(kind, AppendageSlot.Tail, 0.620f, 0.540f, 0.240f, 0.440f, 6.0f, 10.8f);

                case AppendageKind.VreLycanWolfTail:
                    if (facing == Rot4.South) return Spec(kind, AppendageSlot.Tail, 0.500f, 0.360f, 0.500f, 0.780f, 6.0f, 10.8f);
                    if (facing == Rot4.North) return Spec(kind, AppendageSlot.Tail, 0.500f, 0.620f, 0.500f, 0.100f, 6.0f, 10.8f);
                    return Spec(kind, AppendageSlot.Tail, 0.720f, 0.520f, 0.240f, 0.320f, 6.0f, 10.8f);

                case AppendageKind.VreInsectorAntennae:
                    if (facing == Rot4.South || facing == Rot4.North)
                        return Spec(kind, AppendageSlot.DualSymmetricEar, 0.420f, 0.580f, 0.280f, 0.800f, 6.2f, 11.0f, isDualSymmetric: true);
                    return Spec(kind, AppendageSlot.RightEar, 0.560f, 0.580f, 0.480f, 0.800f, 6.2f, 11.0f);

                case AppendageKind.BiotechWideWings:
                    if (facing == Rot4.South || facing == Rot4.North)
                        return Spec(kind, AppendageSlot.DualSymmetricWing, 0.420f, 0.560f, 0.080f, 0.420f, 4.0f, 7.2f, isDualSymmetric: true);
                    return Spec(kind, AppendageSlot.LeftWing, 0.440f, 0.560f, 0.120f, 0.380f, 4.0f, 7.2f);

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

                // --- 33. SnowRabbit (雪兔族: Upright SR Ears + Lop BLUECUP/LAZY Ears + Round STAR Ears + Cotton & Long Tails) ---
                case AppendageKind.SnowRabbitEarLeft:
                    if (facing == Rot4.West) return default;
                    if (facing == Rot4.South) return Spec(kind, AppendageSlot.LeftEar, 0.595f, 0.600f, 0.535f, 0.778f, 6.2f, 10.8f);
                    if (facing == Rot4.North) return Spec(kind, AppendageSlot.LeftEar, 0.405f, 0.600f, 0.465f, 0.778f, 6.2f, 10.8f);
                    return Spec(kind, AppendageSlot.LeftEar, 0.420f, 0.600f, 0.480f, 0.778f, 6.2f, 10.8f);

                case AppendageKind.SnowRabbitEarRight:
                    if (facing == Rot4.East) return default;
                    if (facing == Rot4.South) return Spec(kind, AppendageSlot.RightEar, 0.405f, 0.600f, 0.465f, 0.778f, 6.2f, 10.8f);
                    if (facing == Rot4.North) return Spec(kind, AppendageSlot.RightEar, 0.595f, 0.600f, 0.535f, 0.778f, 6.2f, 10.8f);
                    if (facing == Rot4.West && !flipped) return Spec(kind, AppendageSlot.RightEar, 0.580f, 0.600f, 0.520f, 0.778f, 6.2f, 10.8f);
                    return Spec(kind, AppendageSlot.RightEar, 0.420f, 0.600f, 0.480f, 0.778f, 6.2f, 10.8f);

                case AppendageKind.SnowRabbitLopEarLeft:
                    if (facing == Rot4.West) return default;
                    if (facing == Rot4.South) return Spec(kind, AppendageSlot.LeftEar, 0.645f, 0.715f, 0.635f, 0.480f, 6.5f, 11.5f);
                    if (facing == Rot4.North) return Spec(kind, AppendageSlot.LeftEar, 0.355f, 0.715f, 0.365f, 0.480f, 6.5f, 11.5f);
                    return Spec(kind, AppendageSlot.LeftEar, 0.372f, 0.708f, 0.390f, 0.485f, 6.5f, 11.5f);

                case AppendageKind.SnowRabbitLopEarRight:
                    if (facing == Rot4.East) return default;
                    if (facing == Rot4.South) return Spec(kind, AppendageSlot.RightEar, 0.355f, 0.715f, 0.365f, 0.480f, 6.5f, 11.5f);
                    if (facing == Rot4.North) return Spec(kind, AppendageSlot.RightEar, 0.645f, 0.715f, 0.635f, 0.480f, 6.5f, 11.5f);
                    if (facing == Rot4.West && !flipped) return Spec(kind, AppendageSlot.RightEar, 0.628f, 0.708f, 0.610f, 0.485f, 6.5f, 11.5f);
                    return Spec(kind, AppendageSlot.RightEar, 0.372f, 0.708f, 0.390f, 0.485f, 6.5f, 11.5f);

                case AppendageKind.SnowRabbitStarEarLeft:
                    if (facing == Rot4.West) return default;
                    if (facing == Rot4.South) return Spec(kind, AppendageSlot.LeftEar, 0.585f, 0.585f, 0.642f, 0.645f, 4.5f, 8.0f);
                    if (facing == Rot4.North) return Spec(kind, AppendageSlot.LeftEar, 0.415f, 0.585f, 0.358f, 0.645f, 4.5f, 8.0f);
                    return Spec(kind, AppendageSlot.LeftEar, 0.415f, 0.585f, 0.358f, 0.645f, 4.5f, 8.0f);

                case AppendageKind.SnowRabbitStarEarRight:
                    if (facing == Rot4.East) return default;
                    if (facing == Rot4.South) return Spec(kind, AppendageSlot.RightEar, 0.415f, 0.585f, 0.358f, 0.645f, 4.5f, 8.0f);
                    if (facing == Rot4.North) return Spec(kind, AppendageSlot.RightEar, 0.585f, 0.585f, 0.642f, 0.645f, 4.5f, 8.0f);
                    if (facing == Rot4.West && !flipped) return Spec(kind, AppendageSlot.RightEar, 0.585f, 0.585f, 0.642f, 0.645f, 4.5f, 8.0f);
                    return Spec(kind, AppendageSlot.RightEar, 0.415f, 0.585f, 0.358f, 0.645f, 4.5f, 8.0f);

                case AppendageKind.SnowRabbitTail:
                    if (facing == Rot4.South) return default;
                    if (facing == Rot4.North) return Spec(kind, AppendageSlot.Tail, 0.498f, 0.422f, 0.498f, 0.345f, 5.0f, 8.5f);
                    return Spec(kind, AppendageSlot.Tail, 0.468f, 0.400f, 0.404f, 0.395f, 5.0f, 8.5f);

                case AppendageKind.SnowRabbitLongTail:
                    if (facing == Rot4.South || facing == Rot4.North)
                        return Spec(kind, AppendageSlot.Tail, 0.498f, 0.378f, 0.660f, 0.175f, 6.8f, 12.2f);
                    return Spec(kind, AppendageSlot.Tail, 0.452f, 0.385f, 0.240f, 0.355f, 6.8f, 12.2f);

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
