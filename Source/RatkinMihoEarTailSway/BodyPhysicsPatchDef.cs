using System;
using System.Collections.Generic;
using RatkinMihoEarTailSway;
using UnityEngine;
using Verse;

namespace BodySoftPhysics
{
    /// <summary>
    /// XML-serializable chest UV envelope (Body UV space: u=0..1 left-to-right, v=0..1 bottom-to-top).
    /// Pivot fields default to -1 (auto-derived from South/Side centers &amp; tops).
    /// </summary>
    public class ChestEnvelopeXml
    {
        public float southVBot = 0.415f;
        public float southVCenter = 0.478f;
        public float southVTop = 0.545f;
        public float southUOuter = 0.355f;
        public float southUCenter = 0.425f;
        public float southUInner = 0.496f;

        public float sideWallU = 0.515f;
        public float sideTipU = 0.700f;
        public float sideVBot = 0.425f;
        public float sideUnderbustDrop = 0.036f;
        public float sideVTop = 0.550f;
        public float sideBellyPush = 0.044f;

        public float pivotSouthU = -1f;
        public float pivotSouthV = -1f;
        public float pivotSideU = -1f;
        public float pivotSideV = -1f;

        public bool hasNorthSilhouette = false;

        public ChestEnvelopeSpec ToSpec(bool hasBakedSideTail = false)
        {
            float pSouthU = pivotSouthU >= 0f ? pivotSouthU : Mathf.Lerp(southUCenter, southUInner, 0.40f);
            float pSouthV = pivotSouthV >= 0f ? pivotSouthV : Mathf.Lerp(southVCenter, southVTop, 0.55f);
            float pSideU = pivotSideU >= 0f ? pivotSideU : Mathf.Clamp01(sideWallU + 0.022f);
            float pSideV = pivotSideV >= 0f ? pivotSideV : Mathf.Lerp(sideVBot, sideVTop, 0.72f);

            return new ChestEnvelopeSpec(
                southVBot: Mathf.Clamp01(southVBot),
                southVCenter: Mathf.Clamp01(southVCenter),
                southVTop: Mathf.Clamp01(southVTop),
                southUOuter: Mathf.Clamp01(southUOuter),
                southUCenter: Mathf.Clamp01(southUCenter),
                southUInner: Mathf.Clamp01(southUInner),
                sideWallU: Mathf.Clamp01(sideWallU),
                sideTipU: Mathf.Clamp01(sideTipU),
                sideVBot: Mathf.Clamp01(sideVBot),
                sideUnderbustDrop: Mathf.Clamp(sideUnderbustDrop, 0f, 0.25f),
                sideVTop: Mathf.Clamp01(sideVTop),
                pivotSouthU: Mathf.Clamp01(pSouthU),
                pivotSouthV: Mathf.Clamp01(pSouthV),
                pivotSideU: Mathf.Clamp01(pSideU),
                pivotSideV: Mathf.Clamp01(pSideV),
                sideBellyPush: Mathf.Clamp(sideBellyPush, 0f, 0.25f),
                hasNorthSilhouette: hasNorthSilhouette,
                hasBakedSideTail: hasBakedSideTail);
        }
    }

    /// <summary>
    /// Public pure-XML compatibility patch Def for third-party race &amp; body-shape mods.
    /// Place in any mod's Defs/ folder (with MayRequire="sideria.bodyphysics" if optional).
    /// External XML patches take precedence over built-in RaceChestCatalog entries.
    /// </summary>
    public class BodyPhysicsPatchDef : Def
    {
        public string raceDefName;
        public List<string> raceDefNames;
        public string raceDefNameContains;
        public List<string> raceDefNameContainsAny;
        public List<string> excludeRaceDefNameContains;

        public string bodyTypeDefName;
        public List<string> allowedBodyTypes;
        public string bodyTypeContains;
        public List<string> bodyTypeContainsAny;
        public List<string> excludeBodyTypeContains;

        public bool isSizedApparel = false;
        public int minCupSeverity = -1;
        public int maxCupSeverity = -1;
        public int priority = 0;

        public bool enabled = true;
        public string presetBand;
        public float amplitudeScale = 0.85f;
        public float dampingZeta = 0.29f;
        public bool hasBakedSideTail = false;
        public bool useCupAmplitude = true;

        public ChestEnvelopeXml chestEnvelope;
    }

    [StaticConstructorOnStartup]
    public static class BodyPhysicsPatchRegistry
    {
        private sealed class CompiledPatch
        {
            public BodyPhysicsPatchDef Def;
            public ChestBand ResolvedBand;
            public bool ValidBand;
        }

        private const ushort CustomBandStart = 100;
        private const ushort CustomBandMax = 65000;

        private static readonly List<CompiledPatch> NormalPatches = new();
        private static readonly List<CompiledPatch> SaPatches = new();
        private static readonly Dictionary<string, ChestBand> NamedPresets = new(StringComparer.OrdinalIgnoreCase);

        static BodyPhysicsPatchRegistry()
        {
            Reload();
        }

        public static void Reload()
        {
            NormalPatches.Clear();
            SaPatches.Clear();
            NamedPresets.Clear();
            MihoBreastTopology.ClearCustomEnvelopes();
            RaceChestCatalog.ClearRuntimeCache();

            List<BodyPhysicsPatchDef> allDefs = DefDatabase<BodyPhysicsPatchDef>.AllDefsListForReading;
            List<BodyPhysicsPatchDef> sorted = new();
            if (allDefs != null && allDefs.Count > 0)
            {
                sorted.AddRange(allDefs);
            }

            // Include user workbench calibrations from ModSettings at highest priority (10000)
            var userCalibs = EarTailSwayMod.Settings?.customChestCalibrations;
            if (userCalibs != null)
            {
                for (int i = 0; i < userCalibs.Count; i++)
                {
                    UserChestCalibration u = userCalibs[i];
                    if (u == null || string.IsNullOrEmpty(u.raceDefName))
                    {
                        continue;
                    }
                    sorted.Add(new BodyPhysicsPatchDef
                    {
                        defName = $"BSP_UserCalib_{u.raceDefName}_{u.bodyTypeDefName}",
                        priority = 10000,
                        raceDefName = u.raceDefName,
                        bodyTypeDefName = u.bodyTypeDefName,
                        enabled = u.enabled,
                        amplitudeScale = u.amplitudeScale,
                        dampingZeta = u.dampingZeta,
                        chestEnvelope = u.ToEnvelopeXml(),
                    });
                }
            }

            if (sorted.Count == 0)
            {
                return;
            }

            sorted.Sort((a, b) =>
            {
                int cmp = b.priority.CompareTo(a.priority);
                if (cmp != 0) return cmp;
                bool aHasCup = a.minCupSeverity >= 0 || a.maxCupSeverity >= 0;
                bool bHasCup = b.minCupSeverity >= 0 || b.maxCupSeverity >= 0;
                return bHasCup.CompareTo(aHasCup);
            });

            int nextCustomBand = CustomBandStart;

            // Pass 1: register all explicit XML chestEnvelope definitions and their named preset aliases
            var envelopeBandByDef = new Dictionary<BodyPhysicsPatchDef, ChestBand>();
            for (int i = 0; i < sorted.Count; i++)
            {
                BodyPhysicsPatchDef def = sorted[i];
                if (def == null || !def.enabled || def.chestEnvelope == null)
                {
                    continue;
                }

                if (nextCustomBand > CustomBandMax)
                {
                    Log.Warning($"[BodySoftPhysics] BodyPhysicsPatchDef '{def.defName}' exceeded max custom envelope slots ({CustomBandMax - CustomBandStart + 1}).");
                    continue;
                }

                ChestBand band = (ChestBand)nextCustomBand++;
                MihoBreastTopology.RegisterCustomEnvelope(band, def.chestEnvelope.ToSpec(def.hasBakedSideTail));
                envelopeBandByDef[def] = band;

                if (!string.IsNullOrEmpty(def.presetBand) && !NamedPresets.ContainsKey(def.presetBand.Trim()))
                {
                    NamedPresets[def.presetBand.Trim()] = band;
                }
                if (!string.IsNullOrEmpty(def.defName) && !NamedPresets.ContainsKey(def.defName))
                {
                    NamedPresets[def.defName] = band;
                }
            }

            // Pass 2: compile all patches in priority order
            int loadedCount = 0;
            for (int i = 0; i < sorted.Count; i++)
            {
                BodyPhysicsPatchDef def = sorted[i];
                if (def == null)
                {
                    continue;
                }

                bool hasSelector =
                    !string.IsNullOrEmpty(def.raceDefName)
                    || (def.raceDefNames != null && def.raceDefNames.Count > 0)
                    || !string.IsNullOrEmpty(def.raceDefNameContains)
                    || (def.raceDefNameContainsAny != null && def.raceDefNameContainsAny.Count > 0)
                    || !string.IsNullOrEmpty(def.bodyTypeDefName)
                    || (def.allowedBodyTypes != null && def.allowedBodyTypes.Count > 0)
                    || !string.IsNullOrEmpty(def.bodyTypeContains)
                    || (def.bodyTypeContainsAny != null && def.bodyTypeContainsAny.Count > 0);
                if (!hasSelector)
                {
                    Log.Warning($"[BodySoftPhysics] BodyPhysicsPatchDef '{def.defName}' skipped: specify at least one race or bodyType selector.");
                    continue;
                }

                ChestBand band = def.isSizedApparel ? ChestBand.DefaultSa : ChestBand.DefaultNormal;
                bool validBand = false;

                if (!def.enabled)
                {
                    validBand = true;
                }
                else if (envelopeBandByDef.TryGetValue(def, out ChestBand envBand))
                {
                    band = envBand;
                    validBand = true;
                }
                else if (!string.IsNullOrEmpty(def.presetBand))
                {
                    string key = def.presetBand.Trim();
                    if (NamedPresets.TryGetValue(key, out ChestBand namedBand))
                    {
                        band = namedBand;
                        validBand = true;
                    }
                    else if (Enum.TryParse(key, ignoreCase: true, out ChestBand parsed))
                    {
                        band = parsed;
                        validBand = true;
                    }
                    else
                    {
                        Log.Warning($"[BodySoftPhysics] BodyPhysicsPatchDef '{def.defName}' has unknown presetBand '{def.presetBand}'; using default.");
                        validBand = true;
                    }
                }
                else
                {
                    validBand = true;
                }

                var compiled = new CompiledPatch
                {
                    Def = def,
                    ResolvedBand = band,
                    ValidBand = validBand,
                };

                if (def.isSizedApparel)
                {
                    SaPatches.Add(compiled);
                }
                else
                {
                    NormalPatches.Add(compiled);
                }

                loadedCount++;
            }

            if (loadedCount > 0)
            {
                Log.Message($"[BodySoftPhysics] Loaded {loadedCount} XML BodyPhysicsPatchDef(s) ({NormalPatches.Count} normal, {SaPatches.Count} SA0).");
            }
        }

        public static bool TryResolveNormalPatch(
            string raceDefName,
            string btName,
            bool isDefProbe,
            out bool explicitlyDisabled,
            out RaceChestProfile profile)
        {
            explicitlyDisabled = false;
            profile = default;

            if (NormalPatches.Count == 0)
            {
                return false;
            }

            for (int i = 0; i < NormalPatches.Count; i++)
            {
                CompiledPatch patch = NormalPatches[i];
                if (!Matches(patch.Def, raceDefName, btName, isDefProbe))
                {
                    continue;
                }

                if (!patch.Def.enabled)
                {
                    explicitlyDisabled = true;
                    return true;
                }

                float amp = Mathf.Clamp(patch.Def.amplitudeScale, 0f, 1.8f);
                float zeta = Mathf.Clamp(patch.Def.dampingZeta, 0.15f, 0.80f);
                profile = new RaceChestProfile(patch.ResolvedBand, amp, zeta, patch.Def.hasBakedSideTail);
                return true;
            }

            return false;
        }

        public static bool TryGetResolvedEnvelopeFor(
            string raceDefName,
            string btName,
            out ChestEnvelopeSpec spec,
            out float amp,
            out float zeta)
        {
            if (TryResolveNormalPatch(raceDefName, btName, isDefProbe: false, out bool disabled, out RaceChestProfile profile)
                && !disabled)
            {
                spec = MihoBreastTopology.GetEnvelopeSpec(profile.Band);
                amp = profile.AmplitudeScale;
                zeta = profile.DampingZeta;
                return true;
            }

            spec = MihoBreastTopology.GetEnvelopeSpec(ChestBand.DefaultNormal);
            amp = 0.85f;
            zeta = 0.29f;
            return false;
        }

        public static bool TryResolveSaPatch(
            string raceDefName,
            string btName,
            int saCupSeverity,
            bool hasBakedSideTail,
            out bool explicitlyDisabled,
            out RaceChestProfile profile)
        {
            explicitlyDisabled = false;
            profile = default;

            if (SaPatches.Count == 0)
            {
                return false;
            }

            for (int i = 0; i < SaPatches.Count; i++)
            {
                CompiledPatch patch = SaPatches[i];
                if (patch.Def.minCupSeverity >= 0 && saCupSeverity < patch.Def.minCupSeverity)
                {
                    continue;
                }
                if (patch.Def.maxCupSeverity >= 0 && saCupSeverity > patch.Def.maxCupSeverity)
                {
                    continue;
                }
                if (!Matches(patch.Def, raceDefName, btName, isDefProbe: false))
                {
                    continue;
                }

                if (!patch.Def.enabled)
                {
                    explicitlyDisabled = true;
                    return true;
                }

                float amp;
                float zeta;
                if (patch.Def.useCupAmplitude)
                {
                    SizedApparelBridge.ResolvePhysicsForCupSeverity(saCupSeverity, out amp, out zeta);
                }
                else
                {
                    amp = Mathf.Clamp(patch.Def.amplitudeScale, 0f, 1.8f);
                    zeta = Mathf.Clamp(patch.Def.dampingZeta, 0.15f, 0.80f);
                }

                bool bakedTail = hasBakedSideTail || patch.Def.hasBakedSideTail;
                profile = new RaceChestProfile(patch.ResolvedBand, amp, zeta, bakedTail);
                return true;
            }

            return false;
        }

        private static bool Matches(BodyPhysicsPatchDef def, string raceDefName, string btName, bool isDefProbe)
        {
            // Race exclusions first
            if (def.excludeRaceDefNameContains != null && !string.IsNullOrEmpty(raceDefName))
            {
                for (int i = 0; i < def.excludeRaceDefNameContains.Count; i++)
                {
                    string ex = def.excludeRaceDefNameContains[i];
                    if (!string.IsNullOrEmpty(ex) && raceDefName.IndexOf(ex, StringComparison.OrdinalIgnoreCase) >= 0)
                    {
                        return false;
                    }
                }
            }

            // Race match (OR across raceDefName, raceDefNames, raceDefNameContains, raceDefNameContainsAny)
            bool hasRaceFilter =
                !string.IsNullOrEmpty(def.raceDefName)
                || (def.raceDefNames != null && def.raceDefNames.Count > 0)
                || !string.IsNullOrEmpty(def.raceDefNameContains)
                || (def.raceDefNameContainsAny != null && def.raceDefNameContainsAny.Count > 0);
            if (!hasRaceFilter && isDefProbe)
            {
                return false;
            }
            if (hasRaceFilter)
            {
                bool raceMatched = false;
                if (!string.IsNullOrEmpty(def.raceDefName)
                    && string.Equals(raceDefName, def.raceDefName, StringComparison.OrdinalIgnoreCase))
                {
                    raceMatched = true;
                }
                if (!raceMatched && def.raceDefNames != null)
                {
                    for (int i = 0; i < def.raceDefNames.Count; i++)
                    {
                        if (string.Equals(raceDefName, def.raceDefNames[i], StringComparison.OrdinalIgnoreCase))
                        {
                            raceMatched = true;
                            break;
                        }
                    }
                }
                if (!raceMatched && !string.IsNullOrEmpty(def.raceDefNameContains) && !string.IsNullOrEmpty(raceDefName)
                    && raceDefName.IndexOf(def.raceDefNameContains, StringComparison.OrdinalIgnoreCase) >= 0)
                {
                    raceMatched = true;
                }
                if (!raceMatched && def.raceDefNameContainsAny != null && !string.IsNullOrEmpty(raceDefName))
                {
                    for (int i = 0; i < def.raceDefNameContainsAny.Count; i++)
                    {
                        string sub = def.raceDefNameContainsAny[i];
                        if (!string.IsNullOrEmpty(sub) && raceDefName.IndexOf(sub, StringComparison.OrdinalIgnoreCase) >= 0)
                        {
                            raceMatched = true;
                            break;
                        }
                    }
                }
                if (!raceMatched)
                {
                    return false;
                }
            }

            if (!isDefProbe)
            {
                // BodyType exclusions
                if (def.excludeBodyTypeContains != null && !string.IsNullOrEmpty(btName))
                {
                    for (int i = 0; i < def.excludeBodyTypeContains.Count; i++)
                    {
                        string ex = def.excludeBodyTypeContains[i];
                        if (!string.IsNullOrEmpty(ex) && btName.IndexOf(ex, StringComparison.OrdinalIgnoreCase) >= 0)
                        {
                            return false;
                        }
                    }
                }

                // BodyType match (OR across bodyTypeDefName, allowedBodyTypes, bodyTypeContains, bodyTypeContainsAny)
                bool hasBtFilter =
                    !string.IsNullOrEmpty(def.bodyTypeDefName)
                    || (def.allowedBodyTypes != null && def.allowedBodyTypes.Count > 0)
                    || !string.IsNullOrEmpty(def.bodyTypeContains)
                    || (def.bodyTypeContainsAny != null && def.bodyTypeContainsAny.Count > 0);
                if (hasBtFilter)
                {
                    bool btMatched = false;
                    if (!string.IsNullOrEmpty(def.bodyTypeDefName)
                        && string.Equals(btName, def.bodyTypeDefName, StringComparison.OrdinalIgnoreCase))
                    {
                        btMatched = true;
                    }
                    if (!btMatched && def.allowedBodyTypes != null)
                    {
                        for (int i = 0; i < def.allowedBodyTypes.Count; i++)
                        {
                            if (string.Equals(btName, def.allowedBodyTypes[i], StringComparison.OrdinalIgnoreCase))
                            {
                                btMatched = true;
                                break;
                            }
                        }
                    }
                    if (!btMatched && !string.IsNullOrEmpty(def.bodyTypeContains) && !string.IsNullOrEmpty(btName)
                        && btName.IndexOf(def.bodyTypeContains, StringComparison.OrdinalIgnoreCase) >= 0)
                    {
                        btMatched = true;
                    }
                    if (!btMatched && def.bodyTypeContainsAny != null && !string.IsNullOrEmpty(btName))
                    {
                        for (int i = 0; i < def.bodyTypeContainsAny.Count; i++)
                        {
                            string sub = def.bodyTypeContainsAny[i];
                            if (!string.IsNullOrEmpty(sub) && btName.IndexOf(sub, StringComparison.OrdinalIgnoreCase) >= 0)
                            {
                                btMatched = true;
                                break;
                            }
                        }
                    }
                    if (!btMatched)
                    {
                        return false;
                    }
                }
            }

            return true;
        }
    }
}
