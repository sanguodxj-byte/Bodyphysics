using System;
using System.Collections.Generic;
using RatkinMihoEarTailSway;
using UnityEngine;
using Verse;

namespace BodySoftPhysics
{
    /// <summary>
    /// Pure-XML compatibility patch Def for custom or community appendage rigs (ears, tails, wings, antennae, ahoge).
    /// Place in any mod's Defs/ folder (with MayRequire="sideria.bodyphysics" if optional).
    /// External XML patches and user workbench calibrations take precedence over built-in AppendageRigCatalog entries.
    /// </summary>
    public class AppendagePhysicsPatchDef : Def
    {
        public int priority = 0;
        public bool enabled = true;

        public string raceDefName;
        public string texPathContains;
        public string partNameContains;

        public string slot = "Tail";
        public bool isDualSymmetric = false;
        public float maxRootDeg = 7.0f;
        public float maxTipDeg = 12.0f;

        public bool southEnabled = true;
        public float southRootU = 0.50f;
        public float southRootV = 0.50f;
        public float southTipU = 0.50f;
        public float southTipV = 0.72f;

        public bool northEnabled = true;
        public float northRootU = 0.50f;
        public float northRootV = 0.50f;
        public float northTipU = 0.50f;
        public float northTipV = 0.72f;

        public bool sideEnabled = true;
        public float sideRootU = 0.50f;
        public float sideRootV = 0.50f;
        public float sideTipU = 0.35f;
        public float sideTipV = 0.65f;
    }

    /// <summary>
    /// User-calibrated chest override saved directly in ModSettings by the in-game Calibration Workbench.
    /// </summary>
    public sealed class UserChestCalibration : IExposable
    {
        public string raceDefName = string.Empty;
        public string bodyTypeDefName = "Female";
        public bool enabled = true;
        public float amplitudeScale = 0.85f;
        public float dampingZeta = 0.29f;

        public float southVBot = 0.425f;
        public float southVCenter = 0.480f;
        public float southVTop = 0.545f;
        public float southUOuter = 0.370f;
        public float southUCenter = 0.435f;
        public float southUInner = 0.496f;

        public float sideWallU = 0.510f;
        public float sideTipU = 0.680f;
        public float sideVBot = 0.430f;
        public float sideUnderbustDrop = 0.025f;
        public float sideVTop = 0.548f;
        public float sideBellyPush = 0.040f;

        public bool useManualPivot = false;
        public float pivotSouthU = 0.460f;
        public float pivotSouthV = 0.518f;
        public float pivotSideU = 0.532f;
        public float pivotSideV = 0.515f;

        public bool hasNorthSilhouette = false;

        public ChestEnvelopeXml ToEnvelopeXml()
        {
            return new ChestEnvelopeXml
            {
                southVBot = southVBot,
                southVCenter = southVCenter,
                southVTop = southVTop,
                southUOuter = southUOuter,
                southUCenter = southUCenter,
                southUInner = southUInner,
                sideWallU = sideWallU,
                sideTipU = sideTipU,
                sideVBot = sideVBot,
                sideUnderbustDrop = sideUnderbustDrop,
                sideVTop = sideVTop,
                sideBellyPush = sideBellyPush,
                pivotSouthU = useManualPivot ? pivotSouthU : -1f,
                pivotSouthV = useManualPivot ? pivotSouthV : -1f,
                pivotSideU = useManualPivot ? pivotSideU : -1f,
                pivotSideV = useManualPivot ? pivotSideV : -1f,
                hasNorthSilhouette = hasNorthSilhouette,
            };
        }

        public void CopyFromSpec(ChestEnvelopeSpec spec, float amp, float zeta)
        {
            enabled = true;
            amplitudeScale = amp;
            dampingZeta = zeta;
            southVBot = spec.SouthVBot;
            southVCenter = spec.SouthVCenter;
            southVTop = spec.SouthVTop;
            southUOuter = spec.SouthUOuter;
            southUCenter = spec.SouthUCenter;
            southUInner = spec.SouthUInner;
            sideWallU = spec.SideWallU;
            sideTipU = spec.SideTipU;
            sideVBot = spec.SideVBot;
            sideUnderbustDrop = spec.SideUnderbustDrop;
            sideVTop = spec.SideVTop;
            sideBellyPush = spec.SideBellyPush;
            pivotSouthU = spec.PivotSouthU;
            pivotSouthV = spec.PivotSouthV;
            pivotSideU = spec.PivotSideU;
            pivotSideV = spec.PivotSideV;
            hasNorthSilhouette = spec.HasNorthSilhouette;
        }

        public UserChestCalibration Clone()
        {
            return (UserChestCalibration)MemberwiseClone();
        }

        public void ExposeData()
        {
            Scribe_Values.Look(ref raceDefName, "raceDefName", string.Empty);
            Scribe_Values.Look(ref bodyTypeDefName, "bodyTypeDefName", "Female");
            Scribe_Values.Look(ref enabled, "enabled", true);
            Scribe_Values.Look(ref amplitudeScale, "amplitudeScale", 0.85f);
            Scribe_Values.Look(ref dampingZeta, "dampingZeta", 0.29f);

            Scribe_Values.Look(ref southVBot, "southVBot", 0.425f);
            Scribe_Values.Look(ref southVCenter, "southVCenter", 0.480f);
            Scribe_Values.Look(ref southVTop, "southVTop", 0.545f);
            Scribe_Values.Look(ref southUOuter, "southUOuter", 0.370f);
            Scribe_Values.Look(ref southUCenter, "southUCenter", 0.435f);
            Scribe_Values.Look(ref southUInner, "southUInner", 0.496f);

            Scribe_Values.Look(ref sideWallU, "sideWallU", 0.510f);
            Scribe_Values.Look(ref sideTipU, "sideTipU", 0.680f);
            Scribe_Values.Look(ref sideVBot, "sideVBot", 0.430f);
            Scribe_Values.Look(ref sideUnderbustDrop, "sideUnderbustDrop", 0.025f);
            Scribe_Values.Look(ref sideVTop, "sideVTop", 0.548f);
            Scribe_Values.Look(ref sideBellyPush, "sideBellyPush", 0.040f);

            Scribe_Values.Look(ref useManualPivot, "useManualPivot", false);
            Scribe_Values.Look(ref pivotSouthU, "pivotSouthU", 0.460f);
            Scribe_Values.Look(ref pivotSouthV, "pivotSouthV", 0.518f);
            Scribe_Values.Look(ref pivotSideU, "pivotSideU", 0.532f);
            Scribe_Values.Look(ref pivotSideV, "pivotSideV", 0.515f);
            Scribe_Values.Look(ref hasNorthSilhouette, "hasNorthSilhouette", false);
        }
    }

    /// <summary>
    /// User-calibrated appendage override saved directly in ModSettings by the in-game Calibration Workbench.
    /// </summary>
    public sealed class UserAppendageCalibration : IExposable
    {
        public string raceDefName = string.Empty;
        public string texPathContains = string.Empty;
        public string partNameContains = string.Empty;
        public bool enabled = true;

        public AppendageSlot slot = AppendageSlot.Tail;
        public bool isDualSymmetric = false;
        public float maxRootDeg = 7.0f;
        public float maxTipDeg = 12.0f;

        public bool southEnabled = true;
        public float southRootU = 0.50f;
        public float southRootV = 0.50f;
        public float southTipU = 0.50f;
        public float southTipV = 0.72f;

        public bool northEnabled = true;
        public float northRootU = 0.50f;
        public float northRootV = 0.50f;
        public float northTipU = 0.50f;
        public float northTipV = 0.72f;

        public bool sideEnabled = true;
        public float sideRootU = 0.50f;
        public float sideRootV = 0.50f;
        public float sideTipU = 0.35f;
        public float sideTipV = 0.65f;

        public UserAppendageCalibration Clone()
        {
            return (UserAppendageCalibration)MemberwiseClone();
        }

        public void ExposeData()
        {
            Scribe_Values.Look(ref raceDefName, "raceDefName", string.Empty);
            Scribe_Values.Look(ref texPathContains, "texPathContains", string.Empty);
            Scribe_Values.Look(ref partNameContains, "partNameContains", string.Empty);
            Scribe_Values.Look(ref enabled, "enabled", true);

            Scribe_Values.Look(ref slot, "slot", AppendageSlot.Tail);
            Scribe_Values.Look(ref isDualSymmetric, "isDualSymmetric", false);
            Scribe_Values.Look(ref maxRootDeg, "maxRootDeg", 7.0f);
            Scribe_Values.Look(ref maxTipDeg, "maxTipDeg", 12.0f);

            Scribe_Values.Look(ref southEnabled, "southEnabled", true);
            Scribe_Values.Look(ref southRootU, "southRootU", 0.50f);
            Scribe_Values.Look(ref southRootV, "southRootV", 0.50f);
            Scribe_Values.Look(ref southTipU, "southTipU", 0.50f);
            Scribe_Values.Look(ref southTipV, "southTipV", 0.72f);

            Scribe_Values.Look(ref northEnabled, "northEnabled", true);
            Scribe_Values.Look(ref northRootU, "northRootU", 0.50f);
            Scribe_Values.Look(ref northRootV, "northRootV", 0.50f);
            Scribe_Values.Look(ref northTipU, "northTipU", 0.50f);
            Scribe_Values.Look(ref northTipV, "northTipV", 0.72f);

            Scribe_Values.Look(ref sideEnabled, "sideEnabled", true);
            Scribe_Values.Look(ref sideRootU, "sideRootU", 0.50f);
            Scribe_Values.Look(ref sideRootV, "sideRootV", 0.50f);
            Scribe_Values.Look(ref sideTipU, "sideTipU", 0.35f);
            Scribe_Values.Look(ref sideTipV, "sideTipV", 0.65f);
        }
    }

    [StaticConstructorOnStartup]
    public static class AppendagePatchRegistry
    {
        private sealed class CompiledAppendagePatch
        {
            public int CustomRigId;
            public int Priority;
            public bool Enabled;
            public string RaceDefName;
            public string TexPathContains;
            public string PartNameContains;
            public AppendageSlot Slot;
            public bool IsDualSymmetric;
            public float MaxRootDeg;
            public float MaxTipDeg;
            public bool SouthEnabled;
            public Vector2 SouthRoot;
            public Vector2 SouthTip;
            public bool NorthEnabled;
            public Vector2 NorthRoot;
            public Vector2 NorthTip;
            public bool SideEnabled;
            public Vector2 SideRoot;
            public Vector2 SideTip;
        }

        private static readonly List<CompiledAppendagePatch> Patches = new();
        private static readonly Dictionary<int, CompiledAppendagePatch> ById = new();

        public static bool HasAnyPatches => Patches.Count > 0;

        static AppendagePatchRegistry()
        {
            Reload();
        }

        public static void Reload()
        {
            Patches.Clear();
            ById.Clear();

            var combined = new List<CompiledAppendagePatch>();
            int nextId = 1;

            // 1. User workbench calibrations from ModSettings (highest priority)
            var userList = EarTailSwayMod.Settings?.customAppendageCalibrations;
            if (userList != null)
            {
                for (int i = 0; i < userList.Count; i++)
                {
                    UserAppendageCalibration u = userList[i];
                    if (u == null || (string.IsNullOrEmpty(u.texPathContains) && string.IsNullOrEmpty(u.partNameContains)))
                    {
                        continue;
                    }

                    combined.Add(new CompiledAppendagePatch
                    {
                        CustomRigId = nextId++,
                        Priority = 10000,
                        Enabled = u.enabled,
                        RaceDefName = u.raceDefName?.Trim() ?? string.Empty,
                        TexPathContains = u.texPathContains?.Trim() ?? string.Empty,
                        PartNameContains = u.partNameContains?.Trim() ?? string.Empty,
                        Slot = u.slot,
                        IsDualSymmetric = u.isDualSymmetric || u.slot == AppendageSlot.DualSymmetricEar || u.slot == AppendageSlot.DualSymmetricWing,
                        MaxRootDeg = Mathf.Clamp(u.maxRootDeg, 0f, 35f),
                        MaxTipDeg = Mathf.Clamp(u.maxTipDeg, 0f, 55f),
                        SouthEnabled = u.southEnabled,
                        SouthRoot = new Vector2(Mathf.Clamp01(u.southRootU), Mathf.Clamp01(u.southRootV)),
                        SouthTip = new Vector2(Mathf.Clamp01(u.southTipU), Mathf.Clamp01(u.southTipV)),
                        NorthEnabled = u.northEnabled,
                        NorthRoot = new Vector2(Mathf.Clamp01(u.northRootU), Mathf.Clamp01(u.northRootV)),
                        NorthTip = new Vector2(Mathf.Clamp01(u.northTipU), Mathf.Clamp01(u.northTipV)),
                        SideEnabled = u.sideEnabled,
                        SideRoot = new Vector2(Mathf.Clamp01(u.sideRootU), Mathf.Clamp01(u.sideRootV)),
                        SideTip = new Vector2(Mathf.Clamp01(u.sideTipU), Mathf.Clamp01(u.sideTipV)),
                    });
                }
            }

            // 2. XML AppendagePhysicsPatchDefs
            List<AppendagePhysicsPatchDef> defs = DefDatabase<AppendagePhysicsPatchDef>.AllDefsListForReading;
            if (defs != null)
            {
                for (int i = 0; i < defs.Count; i++)
                {
                    AppendagePhysicsPatchDef d = defs[i];
                    if (d == null || (string.IsNullOrEmpty(d.texPathContains) && string.IsNullOrEmpty(d.partNameContains)))
                    {
                        continue;
                    }

                    AppendageSlot parsedSlot = AppendageSlot.Tail;
                    if (!string.IsNullOrEmpty(d.slot))
                    {
                        Enum.TryParse(d.slot.Trim(), ignoreCase: true, out parsedSlot);
                    }

                    combined.Add(new CompiledAppendagePatch
                    {
                        CustomRigId = nextId++,
                        Priority = d.priority,
                        Enabled = d.enabled,
                        RaceDefName = d.raceDefName?.Trim() ?? string.Empty,
                        TexPathContains = d.texPathContains?.Trim() ?? string.Empty,
                        PartNameContains = d.partNameContains?.Trim() ?? string.Empty,
                        Slot = parsedSlot,
                        IsDualSymmetric = d.isDualSymmetric || parsedSlot == AppendageSlot.DualSymmetricEar || parsedSlot == AppendageSlot.DualSymmetricWing,
                        MaxRootDeg = Mathf.Clamp(d.maxRootDeg, 0f, 35f),
                        MaxTipDeg = Mathf.Clamp(d.maxTipDeg, 0f, 55f),
                        SouthEnabled = d.southEnabled,
                        SouthRoot = new Vector2(Mathf.Clamp01(d.southRootU), Mathf.Clamp01(d.southRootV)),
                        SouthTip = new Vector2(Mathf.Clamp01(d.southTipU), Mathf.Clamp01(d.southTipV)),
                        NorthEnabled = d.northEnabled,
                        NorthRoot = new Vector2(Mathf.Clamp01(d.northRootU), Mathf.Clamp01(d.northRootV)),
                        NorthTip = new Vector2(Mathf.Clamp01(d.northTipU), Mathf.Clamp01(d.northTipV)),
                        SideEnabled = d.sideEnabled,
                        SideRoot = new Vector2(Mathf.Clamp01(d.sideRootU), Mathf.Clamp01(d.sideRootV)),
                        SideTip = new Vector2(Mathf.Clamp01(d.sideTipU), Mathf.Clamp01(d.sideTipV)),
                    });
                }
            }

            combined.Sort((a, b) => b.Priority.CompareTo(a.Priority));
            for (int i = 0; i < combined.Count; i++)
            {
                Patches.Add(combined[i]);
                ById[combined[i].CustomRigId] = combined[i];
            }
        }

        public static bool TryMatchNode(
            Pawn pawn,
            PawnRenderNode node,
            Material mat,
            out int customRigId,
            out bool explicitlyDisabled)
        {
            customRigId = 0;
            explicitlyDisabled = false;
            if (Patches.Count == 0 || node == null)
            {
                return false;
            }

            if (node is PawnRenderNode_Body || node is PawnRenderNode_Head || node is PawnRenderNode_Hair || node is PawnRenderNode_Apparel || node.apparel != null)
            {
                return false;
            }

            string raceDefName = pawn?.def?.defName ?? string.Empty;
            string addonPath = null;
            string partName = null;
            string partLabel = null;

            if (HarBridge.IsBodyAddonNode(node) && HarBridge.TryGetAddonFromNode(node, out object addon))
            {
                addonPath = HarBridge.GetAddonPath(addon);
                HarBridge.TryGetAddonConditionBodyPart(addon, out partName, out partLabel);
            }
            else if (node.gene != null)
            {
                partName = node.gene.def?.defName;
                partLabel = node.Props?.debugLabel;
            }

            string propTexPath = node.Props?.texPath;
            string matTexName = mat?.mainTexture?.name;

            for (int i = 0; i < Patches.Count; i++)
            {
                CompiledAppendagePatch p = Patches[i];
                if (!string.IsNullOrEmpty(p.RaceDefName)
                    && !string.Equals(raceDefName, p.RaceDefName, StringComparison.OrdinalIgnoreCase))
                {
                    continue;
                }

                if (!string.IsNullOrEmpty(p.TexPathContains))
                {
                    bool texHit = ContainsIgnoreCase(addonPath, p.TexPathContains)
                        || ContainsIgnoreCase(propTexPath, p.TexPathContains)
                        || ContainsIgnoreCase(matTexName, p.TexPathContains);
                    if (!texHit)
                    {
                        continue;
                    }
                }

                if (!string.IsNullOrEmpty(p.PartNameContains))
                {
                    bool partHit = ContainsIgnoreCase(partName, p.PartNameContains)
                        || ContainsIgnoreCase(partLabel, p.PartNameContains);
                    if (!partHit)
                    {
                        continue;
                    }
                }

                if (!p.Enabled)
                {
                    explicitlyDisabled = true;
                    return true;
                }

                customRigId = p.CustomRigId;
                return true;
            }

            return false;
        }

        public static AppendageRigSpec ResolveSpec(int customRigId, Rot4 facing, bool flipped)
        {
            if (customRigId <= 0 || !ById.TryGetValue(customRigId, out CompiledAppendagePatch p) || !p.Enabled)
            {
                return default;
            }

            Vector2 root;
            Vector2 tip;
            if (facing == Rot4.South)
            {
                if (!p.SouthEnabled) return default;
                root = p.SouthRoot;
                tip = p.SouthTip;
            }
            else if (facing == Rot4.North)
            {
                if (!p.NorthEnabled) return default;
                root = p.NorthRoot;
                tip = p.NorthTip;
            }
            else
            {
                if (!p.SideEnabled) return default;
                if (facing == Rot4.West && !flipped)
                {
                    root = new Vector2(1f - p.SideRoot.x, p.SideRoot.y);
                    tip = new Vector2(1f - p.SideTip.x, p.SideTip.y);
                }
                else
                {
                    root = p.SideRoot;
                    tip = p.SideTip;
                }
            }

            return new AppendageRigSpec(
                AppendageKind.CustomXmlAppendage,
                p.Slot,
                root,
                tip,
                p.MaxRootDeg,
                p.MaxTipDeg,
                isDualSymmetric: p.IsDualSymmetric,
                isValid: true,
                customRigId: customRigId);
        }

        private static bool ContainsIgnoreCase(string haystack, string needle)
        {
            return !string.IsNullOrEmpty(haystack)
                && !string.IsNullOrEmpty(needle)
                && haystack.IndexOf(needle, StringComparison.OrdinalIgnoreCase) >= 0;
        }
    }

    /// <summary>
    /// Hot-reloads all chest &amp; appendage patch registries and flushes live mesh/topology caches
    /// so changes made in the in-game Calibration Workbench take effect on the very next frame.
    /// </summary>
    public static class CalibrationRuntimeReloader
    {
        public static void ReloadAll()
        {
            BodyPhysicsPatchRegistry.Reload();
            AppendagePatchRegistry.Reload();
            SoftAppendageTopology.ClearCache();
            AppendageRigCatalog.ClearRuntimeCache();
            HarmonyPatch_EarTailRenderTree.ClearNoOpCache();
            EarTailRuntimeRegistry.ClearAll();
            EarTailSwayMod.Settings?.NotifyOverridesMutated();
        }
    }
}
