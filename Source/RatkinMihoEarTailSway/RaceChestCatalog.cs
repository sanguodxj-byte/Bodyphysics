using System;
using RimWorld;
using Verse;

namespace RatkinMihoEarTailSway
{
    /// <summary>
    /// Per-race pixel-calibrated chest UV envelope presets audited directly against each race's body &amp; apparel textures
    /// across South, East/West, and North facings (accounting for HAR customDrawSize, headOffset, and custom BodyTypeDefs).
    /// MugirlFull (0) and MoosesianFull (8) are user-verified benchmarks and preserved verbatim.
    /// </summary>
    public enum ChestBand : byte
    {
        MugirlFull = 0,         // Protected benchmark: Mugirl (cds=1.5)
        TailinFull = 1,         // Tailin (cds=1.25, hoff=(0,0.08))
        KorossaCompact = 2,     // Korossa (cds=1.05, hod=-0.09)
        DragonianLow = 3,       // Gloomy Dragonian body (bust + baked side/north dragon tail)
        CinderFull = 4,         // Cinders of the Embergarden
        KiiroPetite = 5,        // Kiiro Race
        MihoBalanced = 6,       // Miho, the celestial fox (+ Revia/Orassan/Kijin fallback)
        MiliraNatural = 7,      // Milira & Milian
        MoosesianFull = 8,      // Protected benchmark: Moosesian (cds=2.0, hoff=(0,0.62))
        NivarianHigh = 9,       // Nivarian slim high bust
        MaruPetite = 10,        // Maru Race
        MoyoBalanced = 11,      // Moyo 2.0 Female
        WolfeinPetite = 12,     // Wolfein Race
        EponaNatural = 13,      // Epona & Unicorn Female
        KurinBalanced = 14,     // Kurin HAR Edition
        YuranCompact = 15,      // Yuran & Yuran BlackSnake
        DragonianApparel = 16,  // Gloomy Dragonian apparel/overlays (chest only, no baked tail)
        VigilFull = 17,         // Misstall's Vigil Race
        MinchoMedium = 18,      // Mincho Medium humanoid
        MinchoLarge = 19,       // Mincho Large Humanlike & Slime
        SnowLeopardFull = 20,   // WhiteDove LinQiyu (LQY_SnowLeopard_Race)
        LinglanNatural = 21,    // Linglan Race (Suzuran)
        SmeltedLoongFull = 22,  // Smelted Loong / Forging Dragon Biotech custom female bodies
        RavenFull = 23,         // Raven Race - Embers in Shadow (ZuoYao.RavenRace)
        SizedApparelIsolated = 24, // Universal SA0 isolated Breasts/Nipples/Apparel layers across all races
        AyaFull = 25,           // Ayameduki standard female body (Silkiera, Zoichor, & Aya race fallback)
        AyaOutermFull = 26,     // Ayameduki Outerm Race (HAR_Outerm)
    }

    public readonly struct RaceChestProfile
    {
        public readonly bool Enabled;
        public readonly ChestBand Band;
        public readonly float AmplitudeScale;
        public readonly float DampingZeta;
        public readonly bool HasBakedSideTail;

        public RaceChestProfile(ChestBand band, float amplitudeScale, float dampingZeta = 0.29f, bool hasBakedSideTail = false)
        {
            Enabled = amplitudeScale > 0.01f;
            Band = band;
            AmplitudeScale = amplitudeScale;
            DampingZeta = dampingZeta;
            HasBakedSideTail = hasBakedSideTail;
        }
    }

    /// <summary>
    /// Visually audited per-race chest proportion &amp; UV-envelope catalog.
    /// Flat/petite-chibi/placeholder races (Ratkin, Rabbie, MoeLotl, Koelime, Monolyn, Ridora, Paniel, Anty) return Disabled (0%).
    /// Small-chested races (Kiiro, Maru, Wolfein) use subtle amplitude (0.48..0.56) and firmer damping (zeta=0.33).
    /// Medium/Full-chested adult female races use proportioned natural amplitude aligned to their exact drawn chest UV envelope.
    /// </summary>
    public static class RaceChestCatalog
    {
        private static readonly System.Collections.Generic.Dictionary<PointerPairKey, RaceChestProfile> ProfileCache = new(64);
        private static bool checkedStandaloneMugirlMod;
        private static bool standaloneMugirlPhysicsActive;

        public static void ClearRuntimeCache()
        {
            ProfileCache.Clear();
            checkedStandaloneMugirlMod = false;
            standaloneMugirlPhysicsActive = false;
        }

        public static bool IsSmeltedLoongAdultBodyType(string btName)
        {
            if (string.IsNullOrEmpty(btName))
            {
                return false;
            }

            if ((btName.StartsWith("SmeltedLoongBody", StringComparison.OrdinalIgnoreCase)
                 || btName.StartsWith("ForgingDragonBody", StringComparison.OrdinalIgnoreCase))
                && btName.IndexOf("Child", StringComparison.OrdinalIgnoreCase) < 0
                && btName.IndexOf("Baby", StringComparison.OrdinalIgnoreCase) < 0
                && btName.IndexOf("Ghoul", StringComparison.OrdinalIgnoreCase) < 0)
            {
                return true;
            }

            return false;
        }

        public static bool TryResolveDefaultProfileForDef(ThingDef def, out RaceChestProfile profile)
        {
            profile = default;
            if (def == null || string.IsNullOrEmpty(def.defName))
            {
                return false;
            }

            return TryResolveProfileCore(def.defName, BodyTypeDefOf.Female, "Female", isDefProbe: true, out profile);
        }

        public static bool TryResolveProfile(Pawn pawn, out RaceChestProfile profile)
        {
            profile = default;
            if (pawn?.def == null || pawn.DevelopmentalStage != DevelopmentalStage.Adult || pawn.IsGhoul)
            {
                return false;
            }

            if (pawn.gender != Gender.Female)
            {
                return false;
            }

            BodyTypeDef bt = pawn.story?.bodyType;
            if (bt == null)
            {
                return false;
            }

            var key = new PointerPairKey(pawn.def, bt);
            if (ProfileCache.TryGetValue(key, out profile))
            {
                return profile.Enabled;
            }

            string defName = pawn.def.defName;
            if (!string.IsNullOrEmpty(defName))
            {
                TryResolveProfileCore(defName, bt, bt.defName ?? string.Empty, isDefProbe: false, out profile);
            }

            if (ProfileCache.Count >= 1024)
            {
                ProfileCache.Clear();
            }
            ProfileCache[key] = profile;
            return profile.Enabled;
        }

        private static bool TryResolveProfileCore(string defName, BodyTypeDef bt, string btName, bool isDefProbe, out RaceChestProfile profile)
        {
            profile = default;

            // 1. Explicitly flat / chibi / exoskeleton / mechanical / placeholder races -> STRICTLY NO CHEST PHYSICS!
            if (defName == "Ratkin" || defName == "Ratkin_Su"
                || defName == "Rabbie"
                || defName == "Axolotl"
                || defName == "Alien_Koelime"
                || defName == "MNRace"
                || defName == "Alien_Destrier"
                || defName == "Alien_Ridora"
                || defName.IndexOf("Ratkin", StringComparison.OrdinalIgnoreCase) >= 0
                || defName.IndexOf("Rabbie", StringComparison.OrdinalIgnoreCase) >= 0
                || defName.IndexOf("Axolotl", StringComparison.OrdinalIgnoreCase) >= 0
                || defName.IndexOf("Ridora", StringComparison.OrdinalIgnoreCase) >= 0
                || defName.IndexOf("Kitsune", StringComparison.OrdinalIgnoreCase) >= 0
                || defName.IndexOf("Paniel", StringComparison.OrdinalIgnoreCase) >= 0
                || defName.IndexOf("Anty", StringComparison.OrdinalIgnoreCase) >= 0)
            {
                return false;
            }

            // Special Case A: Biotech SmeltedLoong / ForgingDragon custom adult female bodyTypes on Human (or any host pawn)
            if (IsSmeltedLoongAdultBodyType(btName))
            {
                profile = new RaceChestProfile(ChestBand.SmeltedLoongFull, 0.96f, dampingZeta: 0.28f);
                return true;
            }

            // Special Case B: Mincho (custom bodyType names: Large Humanlike/Slime vs Medium humanoid vs Small blob; cds=1.2)
            if (defName == "Mincho_ThingDef" || defName.IndexOf("Mincho", StringComparison.OrdinalIgnoreCase) >= 0)
            {
                if (isDefProbe || btName.IndexOf("Large", StringComparison.OrdinalIgnoreCase) >= 0)
                {
                    profile = new RaceChestProfile(ChestBand.MinchoLarge, 0.96f, dampingZeta: 0.26f);
                    return true;
                }
                if (btName.IndexOf("Medium", StringComparison.OrdinalIgnoreCase) >= 0)
                {
                    profile = new RaceChestProfile(ChestBand.MinchoMedium, 0.55f, dampingZeta: 0.27f);
                    return true;
                }
                return false;
            }

            // Special Case C: WhiteDove SnowLeopard (custom bodyType LQY_SnowLeopard_BodyType)
            if (defName == "LQY_SnowLeopard_Race" || defName.IndexOf("SnowLeopard", StringComparison.OrdinalIgnoreCase) >= 0)
            {
                if (isDefProbe || bt == BodyTypeDefOf.Female || btName.IndexOf("SnowLeopard", StringComparison.OrdinalIgnoreCase) >= 0)
                {
                    profile = new RaceChestProfile(ChestBand.SnowLeopardFull, 0.92f, dampingZeta: 0.29f);
                    return true;
                }
                return false;
            }

            // Special Case D: Linglan Race (custom bodyType Linglan_Body)
            if (defName == "Linglan_Race" || defName.IndexOf("Linglan", StringComparison.OrdinalIgnoreCase) >= 0)
            {
                if (isDefProbe || bt == BodyTypeDefOf.Female || btName.IndexOf("Linglan", StringComparison.OrdinalIgnoreCase) >= 0)
                {
                    profile = new RaceChestProfile(ChestBand.LinglanNatural, 0.68f, dampingZeta: 0.31f);
                    return true;
                }
                return false;
            }

            // Special Case E: Yuran & Gloomy Dragonian draw full female chests on BodyTypeDefOf.Thin
            if (defName == "Yuran_Race" || defName.StartsWith("Yuran_", StringComparison.OrdinalIgnoreCase))
            {
                if (isDefProbe || bt == BodyTypeDefOf.Thin || bt == BodyTypeDefOf.Female)
                {
                    profile = new RaceChestProfile(ChestBand.YuranCompact, 0.96f, dampingZeta: 0.28f);
                    return true;
                }
                return false;
            }

            if (defName == "Dragonian_Race" || defName.IndexOf("Dragonian", StringComparison.OrdinalIgnoreCase) >= 0)
            {
                if (isDefProbe || bt == BodyTypeDefOf.Thin || bt == BodyTypeDefOf.Female)
                {
                    profile = new RaceChestProfile(ChestBand.DragonianLow, 1.02f, dampingZeta: 0.28f, hasBakedSideTail: true);
                    return true;
                }
                return false;
            }

            // For all other races, require BodyTypeDefOf.Female (since Thin/Male/Child are flat-chested!)
            if (bt != BodyTypeDefOf.Female)
            {
                return false;
            }

            // --- Petite / Small-Chested Tier (0.48x .. 0.56x, firmer damping zeta=0.33) ---
            if (defName == "Kiiro_Race" || defName.IndexOf("Kiiro", StringComparison.OrdinalIgnoreCase) >= 0)
            {
                profile = new RaceChestProfile(ChestBand.KiiroPetite, 0.48f, dampingZeta: 0.33f);
                return true;
            }
            if (defName == "Maru" || defName.IndexOf("Maru", StringComparison.OrdinalIgnoreCase) >= 0)
            {
                profile = new RaceChestProfile(ChestBand.MaruPetite, 0.52f, dampingZeta: 0.33f);
                return true;
            }
            if (defName == "Wolfein_Race" || defName.IndexOf("Wolfein", StringComparison.OrdinalIgnoreCase) >= 0)
            {
                profile = new RaceChestProfile(ChestBand.WolfeinPetite, 0.56f, dampingZeta: 0.33f);
                return true;
            }

            // --- Medium Natural Tier (0.72x .. 0.92x) ---
            if (defName == "Alien_Moyo" || defName.IndexOf("Moyo", StringComparison.OrdinalIgnoreCase) >= 0)
            {
                profile = new RaceChestProfile(ChestBand.MoyoBalanced, 0.72f, dampingZeta: 0.30f);
                return true;
            }
            if (defName == "Milira_Race" || defName == "Milian_Race" || defName.IndexOf("Milira", StringComparison.OrdinalIgnoreCase) >= 0)
            {
                profile = new RaceChestProfile(ChestBand.MiliraNatural, 0.75f, dampingZeta: 0.30f);
                return true;
            }
            if (defName == "Alien_Epona" || defName == "Alien_Unicorn" || defName.IndexOf("Epona", StringComparison.OrdinalIgnoreCase) >= 0 || defName.IndexOf("Unicorn", StringComparison.OrdinalIgnoreCase) >= 0)
            {
                profile = new RaceChestProfile(ChestBand.EponaNatural, 0.84f, dampingZeta: 0.29f);
                return true;
            }
            if (defName == "Korossa")
            {
                profile = new RaceChestProfile(ChestBand.KorossaCompact, 0.84f, dampingZeta: 0.29f);
                return true;
            }
            if (defName == "Vigil_race" || defName.IndexOf("Vigil", StringComparison.OrdinalIgnoreCase) >= 0)
            {
                profile = new RaceChestProfile(ChestBand.VigilFull, 0.86f, dampingZeta: 0.29f);
                return true;
            }
            if (defName == "Alien_Miho" || defName.IndexOf("Miho", StringComparison.OrdinalIgnoreCase) >= 0)
            {
                if (defName.IndexOf("Mech", StringComparison.OrdinalIgnoreCase) >= 0)
                    return false;
                profile = new RaceChestProfile(ChestBand.MihoBalanced, 0.92f, dampingZeta: 0.29f);
                return true;
            }
            if (defName == "NivarianRace_Pawn" || defName.IndexOf("Nivarian", StringComparison.OrdinalIgnoreCase) >= 0)
            {
                if (defName.IndexOf("Mech", StringComparison.OrdinalIgnoreCase) >= 0)
                    return false;
                profile = new RaceChestProfile(ChestBand.NivarianHigh, 0.92f, dampingZeta: 0.29f);
                return true;
            }
            if (defName == "Kurin_Race" || defName.IndexOf("Kurin", StringComparison.OrdinalIgnoreCase) >= 0)
            {
                profile = new RaceChestProfile(ChestBand.KurinBalanced, 0.88f, dampingZeta: 0.29f);
                return true;
            }
            if (defName == "Raven_Race" || defName.IndexOf("Raven", StringComparison.OrdinalIgnoreCase) >= 0)
            {
                profile = new RaceChestProfile(ChestBand.RavenFull, 0.94f, dampingZeta: 0.28f);
                return true;
            }
            if (defName == "HAR_Outerm" || defName.IndexOf("Outerm", StringComparison.OrdinalIgnoreCase) >= 0)
            {
                profile = new RaceChestProfile(ChestBand.AyaOutermFull, 1.04f, dampingZeta: 0.27f);
                return true;
            }
            if (defName == "HAR_Silkiera" || defName == "HAR_Silkiera_b" || defName == "HAR_Silkiera_c"
                || defName == "HAR_Zoichor"
                || defName.IndexOf("Silkiera", StringComparison.OrdinalIgnoreCase) >= 0
                || defName.IndexOf("Zoichor", StringComparison.OrdinalIgnoreCase) >= 0
                || defName.IndexOf("Ayameduki", StringComparison.OrdinalIgnoreCase) >= 0
                || defName.IndexOf("HAR_Aya", StringComparison.OrdinalIgnoreCase) >= 0)
            {
                profile = new RaceChestProfile(ChestBand.AyaFull, 0.98f, dampingZeta: 0.28f);
                return true;
            }
            if (defName.IndexOf("Revia", StringComparison.OrdinalIgnoreCase) >= 0
                || defName.IndexOf("Orassan", StringComparison.OrdinalIgnoreCase) >= 0
                || defName.IndexOf("Kijin", StringComparison.OrdinalIgnoreCase) >= 0
                || defName.IndexOf("Nyaron", StringComparison.OrdinalIgnoreCase) >= 0)
            {
                profile = new RaceChestProfile(ChestBand.MihoBalanced, 0.86f, dampingZeta: 0.29f);
                return true;
            }
            if (defName.IndexOf("Bori", StringComparison.OrdinalIgnoreCase) >= 0
                || defName.IndexOf("Dryad", StringComparison.OrdinalIgnoreCase) >= 0
                || defName.IndexOf("Celestia", StringComparison.OrdinalIgnoreCase) >= 0
                || defName.StartsWith("ARR_", StringComparison.OrdinalIgnoreCase))
            {
                profile = new RaceChestProfile(ChestBand.EponaNatural, 0.82f, dampingZeta: 0.29f);
                return true;
            }
            if (defName.IndexOf("Bun", StringComparison.OrdinalIgnoreCase) >= 0 && defName.IndexOf("Bunny", StringComparison.OrdinalIgnoreCase) < 0)
            {
                profile = new RaceChestProfile(ChestBand.KiiroPetite, 0.56f, dampingZeta: 0.32f);
                return true;
            }
            if (defName.IndexOf("Arachne", StringComparison.OrdinalIgnoreCase) >= 0)
            {
                profile = new RaceChestProfile(ChestBand.CinderFull, 0.94f, dampingZeta: 0.28f);
                return true;
            }

            // --- Full Proportioned Tier (1.04x .. 1.18x) ---
            if (defName == "Alien_Cinder" || defName.IndexOf("Cinder", StringComparison.OrdinalIgnoreCase) >= 0)
            {
                profile = new RaceChestProfile(ChestBand.CinderFull, 1.04f, dampingZeta: 0.28f);
                return true;
            }
            if (defName == "TailinRace" || defName.IndexOf("Tailin", StringComparison.OrdinalIgnoreCase) >= 0)
            {
                profile = new RaceChestProfile(ChestBand.TailinFull, 1.06f, dampingZeta: 0.28f);
                return true;
            }

            // Protected Benchmark: Moosesian Race (DO NOT ALTER)
            if (defName == "Moosesian" || defName.IndexOf("Moosesian", StringComparison.OrdinalIgnoreCase) >= 0)
            {
                profile = new RaceChestProfile(ChestBand.MoosesianFull, 1.18f, dampingZeta: 0.26f);
                return true;
            }

            // Protected Benchmark: Mugirl Race (DO NOT ALTER)
            if (defName == "Mugirl" || defName.IndexOf("Mugirl", StringComparison.OrdinalIgnoreCase) >= 0)
            {
                if (!checkedStandaloneMugirlMod)
                {
                    checkedStandaloneMugirlMod = true;
                    standaloneMugirlPhysicsActive = ModsConfig.IsActive("sideria.mugirljigglephysics");
                }
                if (standaloneMugirlPhysicsActive)
                {
                    return false; // Yield to dedicated Mugirl Soft Physics mod if both are active
                }
                profile = new RaceChestProfile(ChestBand.MugirlFull, 1.16f, dampingZeta: 0.26f);
                return true;
            }

            return false;
        }
    }
}
