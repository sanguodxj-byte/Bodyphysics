using System;
using RimWorld;
using Verse;

namespace RatkinMihoEarTailSway
{
    /// <summary>
    /// Band identifier for chest UV envelopes.
    /// All built-in and community race/SA0 envelopes are loaded dynamically from XML Defs
    /// (Defs/BodyPhysicsPatchDefs/*.xml via BodySoftPhysics.BodyPhysicsPatchDef) into slots 100..65000.
    /// </summary>
    public enum ChestBand : ushort
    {
        DefaultNormal = 0,
        DefaultSa = 1,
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
    /// Pure XML-driven race &amp; SA0 chest profile resolver backed by BodySoftPhysics.BodyPhysicsPatchRegistry.
    /// Zero hardcoded race tables in C#; all race and SA0 definitions live in Defs/BodyPhysicsPatchDefs/*.xml.
    /// </summary>
    public static class RaceChestCatalog
    {
        private readonly record struct SaProfileCacheKey(
            ThingDef RaceDef,
            BodyTypeDef BodyType,
            int CupSeverity,
            bool HasBakedSideTail);

        private static readonly System.Collections.Generic.Dictionary<PointerPairKey, RaceChestProfile> ProfileCache = new(64);
        private static readonly System.Collections.Generic.Dictionary<SaProfileCacheKey, RaceChestProfile> SaProfileCache = new(128);
        private static bool checkedStandaloneMugirlMod;
        private static bool standaloneMugirlPhysicsActive;

        public static void ClearRuntimeCache()
        {
            ProfileCache.Clear();
            SaProfileCache.Clear();
            checkedStandaloneMugirlMod = false;
            standaloneMugirlPhysicsActive = false;
        }

        public static bool IsSmeltedLoongAdultBodyType(string btName)
        {
            if (string.IsNullOrEmpty(btName))
            {
                return false;
            }

            return (btName.StartsWith("SmeltedLoongBody", StringComparison.OrdinalIgnoreCase)
                    || btName.StartsWith("ForgingDragonBody", StringComparison.OrdinalIgnoreCase))
                && btName.IndexOf("Child", StringComparison.OrdinalIgnoreCase) < 0
                && btName.IndexOf("Baby", StringComparison.OrdinalIgnoreCase) < 0
                && btName.IndexOf("Ghoul", StringComparison.OrdinalIgnoreCase) < 0;
        }

        private static bool IsStandaloneMugirlYieldActive(string defName)
        {
            if (string.IsNullOrEmpty(defName)
                || defName.IndexOf("Mugirl", StringComparison.OrdinalIgnoreCase) < 0)
            {
                return false;
            }

            if (!checkedStandaloneMugirlMod)
            {
                checkedStandaloneMugirlMod = true;
                standaloneMugirlPhysicsActive = ModsConfig.IsActive("sideria.mugirljigglephysics");
            }

            return standaloneMugirlPhysicsActive;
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

        private static bool HasAnthrosonaeGene(Pawn pawn)
        {
            var genesList = pawn?.genes?.GenesListForReading;
            if (genesList == null || genesList.Count == 0)
            {
                return false;
            }

            for (int i = 0; i < genesList.Count; i++)
            {
                string dn = genesList[i]?.def?.defName;
                if (!string.IsNullOrEmpty(dn) && dn.StartsWith("ATK_Anthro", StringComparison.OrdinalIgnoreCase))
                {
                    return true;
                }
            }

            return false;
        }

        public static bool TryResolveSaProfile(Pawn pawn, int saCupSeverity, bool hasBakedSideTail, out RaceChestProfile profile)
        {
            profile = default;
            if (pawn?.def == null || pawn.DevelopmentalStage != DevelopmentalStage.Adult || pawn.IsGhoul)
            {
                return false;
            }

            if (HasAnthrosonaeGene(pawn))
            {
                return false;
            }

            BodyTypeDef bt = pawn.story?.bodyType;
            var saKey = new SaProfileCacheKey(pawn.def, bt, saCupSeverity, hasBakedSideTail);
            if (SaProfileCache.TryGetValue(saKey, out profile))
            {
                return profile.Enabled || profile.HasBakedSideTail;
            }

            string defName = pawn.def.defName ?? string.Empty;
            string btName = bt?.defName ?? string.Empty;

            if (BodySoftPhysics.BodyPhysicsPatchRegistry.TryResolveSaPatch(
                    defName, btName, saCupSeverity, hasBakedSideTail, out bool patchDisabled, out RaceChestProfile patchProfile))
            {
                profile = patchDisabled ? default : patchProfile;
            }
            else
            {
                SizedApparelBridge.ResolvePhysicsForCupSeverity(saCupSeverity, out float saAmp, out float saZeta);
                if (saAmp > 0.01f || hasBakedSideTail)
                {
                    profile = new RaceChestProfile(ChestBand.DefaultSa, saAmp, saZeta, hasBakedSideTail: hasBakedSideTail);
                }
            }

            if (SaProfileCache.Count >= 2048)
            {
                SaProfileCache.Clear();
            }
            SaProfileCache[saKey] = profile;
            return profile.Enabled || profile.HasBakedSideTail;
        }

        public static bool TryResolveProfile(Pawn pawn, out RaceChestProfile profile)
        {
            profile = default;
            if (pawn?.def == null || pawn.DevelopmentalStage != DevelopmentalStage.Adult || pawn.IsGhoul)
            {
                return false;
            }

            if (pawn.gender != Gender.Female || HasAnthrosonaeGene(pawn))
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

            if (IsStandaloneMugirlYieldActive(defName))
            {
                return false;
            }

            if (BodySoftPhysics.BodyPhysicsPatchRegistry.TryResolveNormalPatch(
                    defName, btName, isDefProbe, out bool patchDisabled, out RaceChestProfile patchProfile))
            {
                if (patchDisabled)
                {
                    return false;
                }

                profile = patchProfile;
                return profile.Enabled;
            }

            return false;
        }
    }
}
