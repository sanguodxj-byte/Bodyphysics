using System;
using System.Collections;
using System.Collections.Generic;
using RimWorld;
using Verse;

namespace RatkinMihoEarTailSway
{
    public sealed class ActiveRaceModEntry
    {
        public readonly string ModKey;
        public readonly string DisplayName;
        public readonly bool HasEars;
        public readonly bool HasTail;
        public readonly bool HasWings;
        public readonly bool HasAhoge;
        public readonly bool HasChest;
        public readonly string EarLabelKey;
        public readonly string TailLabelKey;

        public ActiveRaceModEntry(
            string modKey,
            string displayName,
            bool hasEars,
            bool hasTail,
            bool hasWings,
            bool hasAhoge,
            bool hasChest,
            string earLabelKey,
            string tailLabelKey)
        {
            ModKey = modKey;
            DisplayName = displayName;
            HasEars = hasEars;
            HasTail = hasTail;
            HasWings = hasWings;
            HasAhoge = hasAhoge;
            HasChest = hasChest;
            EarLabelKey = earLabelKey;
            TailLabelKey = tailLabelKey;
        }

        public bool HasAnyActivePart => HasEars || HasTail || HasWings || HasAhoge || HasChest;

        public string BuildPartsSummary()
        {
            var parts = new List<string>(5);
            if (HasEars) parts.Add(EarLabelKey.Translate());
            if (HasTail) parts.Add(TailLabelKey.Translate());
            if (HasWings) parts.Add("EarTailSway_Part_Wings".Translate());
            if (HasAhoge) parts.Add("EarTailSway_Part_Ahoge".Translate());
            if (HasChest) parts.Add("EarTailSway_Part_Chest".Translate());
            return string.Join(" · ", parts);
        }
    }

    /// <summary>
    /// Discovers all currently loaded and active race mods whose humanlike defs have
    /// supported soft-appendage rigs (HAR bodyAddons, HAR universalBodyAddons, PawnRenderTreeDef,
    /// HediffDef/GeneDef renderNodeProperties) or proportioned chest profiles, and caches O(1)
    /// ThingDef -> ModKey lookup for runtime per-race amplitude multipliers.
    /// </summary>
    public static class ActiveRaceModCatalog
    {
        public const string BiotechModKey = "ludeon.rimworld.biotech";
        public const string SmeltedLoongModKey = "ny.smeltedloong";
        public const string CindersModKey = "breadmo.cinders";
        public const string AnthrosonaeModKey = "atk.anthrosonae";
        public const string ReviaBiotechModKey = "fs.reviaracebiotech";
        public const string VreSauridModKey = "vanillaracesexpanded.saurid";
        public const string VreLycanModKey = "vanillaracesexpanded.lycanthrope";
        public const string VreInsectorModKey = "vanillaracesexpanded.insector";

        private sealed class ModAccumulator
        {
            public string ModKey;
            public string ModName;
            public string PrimaryRaceLabel;
            public string FallbackRaceLabel;
            public int LoadOrder;
            public bool HasEars;
            public bool HasTail;
            public bool HasWings;
            public bool HasAhoge;
            public bool HasChest;
            public string EarLabelKey = "EarTailSway_Part_Ears";
            public string TailLabelKey = "EarTailSway_Part_Tail";
        }

        private static readonly Dictionary<ThingDef, string> DefToModKeyCache = new();
        private static readonly Dictionary<Def, string> NodeDefToModKeyCache = new();
        private static List<ActiveRaceModEntry> cachedEntries;

        public static void InvalidateCache()
        {
            cachedEntries = null;
            DefToModKeyCache.Clear();
            NodeDefToModKeyCache.Clear();
        }

        public static string ResolveModKeyForNode(PawnRenderNode node)
        {
            if (node == null)
            {
                return string.Empty;
            }

            GeneDef geneDef = node.gene?.def;
            if (geneDef != null)
            {
                if (NodeDefToModKeyCache.TryGetValue(geneDef, out string cachedGeneKey))
                {
                    return cachedGeneKey;
                }

                string geneKey = string.Empty;
                ModContentPack genePack = geneDef.modContentPack;
                if (genePack != null)
                {
                    geneKey = genePack.IsOfficialMod
                        ? BiotechModKey
                        : (!string.IsNullOrEmpty(genePack.PackageId) ? genePack.PackageId.ToLowerInvariant() : string.Empty);
                }

                if (NodeDefToModKeyCache.Count >= 1024)
                {
                    NodeDefToModKeyCache.Clear();
                }
                NodeDefToModKeyCache[geneDef] = geneKey;
                return geneKey;
            }

            HediffDef hediffDef = node.hediff?.def;
            if (hediffDef != null)
            {
                if (NodeDefToModKeyCache.TryGetValue(hediffDef, out string cachedHediffKey))
                {
                    return cachedHediffKey;
                }

                string hediffKey = string.Empty;
                ModContentPack hediffPack = hediffDef.modContentPack;
                if (hediffPack != null && !hediffPack.IsOfficialMod && !string.IsNullOrEmpty(hediffPack.PackageId))
                {
                    hediffKey = hediffPack.PackageId.ToLowerInvariant();
                }

                if (NodeDefToModKeyCache.Count >= 1024)
                {
                    NodeDefToModKeyCache.Clear();
                }
                NodeDefToModKeyCache[hediffDef] = hediffKey;
                return hediffKey;
            }

            return string.Empty;
        }

        public static string ResolveModKeyForPawn(Pawn pawn, AppendageKind kind = AppendageKind.None, PawnRenderNode node = null)
        {
            string nodeKey = ResolveModKeyForNode(node);
            if (!string.IsNullOrEmpty(nodeKey))
            {
                return nodeKey;
            }

            if (pawn?.def == null)
            {
                return string.Empty;
            }

            if (pawn.def == ThingDefOf.Human)
            {
                if (kind == AppendageKind.BiotechDualEar || kind == AppendageKind.BiotechTail)
                {
                    return BiotechModKey;
                }
                if (kind == AppendageKind.SmeltedLoongTail
                    || kind == AppendageKind.SmeltedLoongWings
                    || kind == AppendageKind.SmeltedLoongWingsFolded
                    || RaceChestCatalog.IsSmeltedLoongAdultBodyType(pawn.story?.bodyType?.defName))
                {
                    return SmeltedLoongModKey;
                }
                if (kind == AppendageKind.CinderFin || kind == AppendageKind.CinderTentacle)
                {
                    return CindersModKey;
                }
                if (AppendageRigCatalog.IsAnthrosonae(kind))
                {
                    return AnthrosonaeModKey;
                }
                if (kind == AppendageKind.ReviaEarLeft
                    || kind == AppendageKind.ReviaEarRight
                    || kind == AppendageKind.ReviaDualEar
                    || kind == AppendageKind.ReviaTail)
                {
                    return ReviaBiotechModKey;
                }
                if (kind == AppendageKind.VreSauridFrilledEars || kind == AppendageKind.VreSauridGeckoTail)
                {
                    return VreSauridModKey;
                }
                if (kind == AppendageKind.VreLycanWolfTail)
                {
                    return VreLycanModKey;
                }
                if (kind == AppendageKind.VreInsectorAntennae)
                {
                    return VreInsectorModKey;
                }
            }

            if (DefToModKeyCache.TryGetValue(pawn.def, out string cached))
            {
                return cached;
            }

            string key = ResolveModKeyForDef(pawn.def);
            DefToModKeyCache[pawn.def] = key;
            return key;
        }

        public static string ResolveModKeyForDef(ThingDef def)
        {
            if (def == null)
            {
                return string.Empty;
            }

            string pkgId = def.modContentPack?.PackageId;
            if (!string.IsNullOrEmpty(pkgId))
            {
                return pkgId.ToLowerInvariant();
            }

            return def.defName?.ToLowerInvariant() ?? string.Empty;
        }

        public static IReadOnlyList<ActiveRaceModEntry> GetLoadedActiveRaceMods()
        {
            if (cachedEntries != null)
            {
                return cachedEntries;
            }

            var accByKey = new Dictionary<string, ModAccumulator>(StringComparer.OrdinalIgnoreCase);
            List<ThingDef> list = DefDatabase<ThingDef>.AllDefsListForReading;
            if (list == null || list.Count == 0)
            {
                return Array.Empty<ActiveRaceModEntry>();
            }

            for (int i = 0; i < list.Count; i++)
            {
                ThingDef td = list[i];
                if (td?.race == null || !td.race.Humanlike || td == ThingDefOf.Human)
                {
                    continue;
                }

                string modKey = ResolveModKeyForDef(td);
                if (string.IsNullOrEmpty(modKey))
                {
                    continue;
                }

                ModAccumulator acc = GetOrCreateAcc(accByKey, modKey, td.modContentPack, td);

                // 1. Inspect HAR bodyAddons (soft-bridged, safe without HAR)
                IList addons = HarBridge.GetThingDefBodyAddons(td);
                if (addons != null)
                {
                    for (int a = 0; a < addons.Count; a++)
                    {
                        RecordAppendageKind(acc, AppendageRigCatalog.ClassifyBodyAddonDef(addons[a]));
                    }
                }

                // 2. Inspect PawnRenderTreeDef children (e.g. Milira 1.6/1.7 wings defined in PawnRenderTreeDefs)
                if (td.race.renderTree?.root != null)
                {
                    ScanRenderNodePropsRecursive(acc, td.race.renderTree.root);
                }

                // 3. Inspect chest & baked side tail support (plus Linglan runtime tail comp)
                if (RaceChestCatalog.TryResolveDefaultProfileForDef(td, out RaceChestProfile chestProf) && chestProf.Enabled)
                {
                    acc.HasChest = true;
                    if (chestProf.HasBakedSideTail)
                    {
                        acc.HasTail = true;
                    }
                }
                if (string.Equals(td.defName, "Linglan_Race", StringComparison.OrdinalIgnoreCase))
                {
                    acc.HasTail = true;
                }
            }

            // 3b. Inspect custom Biotech BodyTypeDefs (e.g. NY.SmeltedLoong adult dragon-girl bodies on Human)
            List<BodyTypeDef> bodyTypes = DefDatabase<BodyTypeDef>.AllDefsListForReading;
            if (bodyTypes != null)
            {
                for (int i = 0; i < bodyTypes.Count; i++)
                {
                    BodyTypeDef btd = bodyTypes[i];
                    if (btd?.modContentPack == null || btd.modContentPack.IsOfficialMod)
                    {
                        continue;
                    }
                    if (RaceChestCatalog.IsSmeltedLoongAdultBodyType(btd.defName))
                    {
                        string modKey = btd.modContentPack.PackageId?.ToLowerInvariant();
                        if (!string.IsNullOrEmpty(modKey))
                        {
                            ModAccumulator acc = GetOrCreateModPackAcc(accByKey, modKey, btd.modContentPack);
                            acc.HasChest = true;
                        }
                    }
                }
            }

            // 4. Inspect HAR RaceSettings.universalBodyAddons (e.g. NewRatkinPlus 1.6/1.7 ears & tail!)
            foreach ((ModContentPack rsMod, IList uAddons) in HarBridge.EnumerateUniversalBodyAddons())
            {
                string modKey = rsMod.PackageId?.ToLowerInvariant();
                if (string.IsNullOrEmpty(modKey) || !accByKey.TryGetValue(modKey, out ModAccumulator acc))
                {
                    continue;
                }

                for (int a = 0; a < uAddons.Count; a++)
                {
                    RecordAppendageKind(acc, AppendageRigCatalog.ClassifyBodyAddonDef(uAddons[a]));
                }
            }

            // 5. Inspect HediffDef RenderNodeProperties (e.g. Monolyn auxiliary tail, Cinder fins & tentacles!)
            List<HediffDef> hediffs = DefDatabase<HediffDef>.AllDefsListForReading;
            if (hediffs != null)
            {
                for (int i = 0; i < hediffs.Count; i++)
                {
                    HediffDef hd = hediffs[i];
                    List<PawnRenderNodeProperties> nodes = hd?.RenderNodeProperties;
                    if (nodes == null || nodes.Count == 0 || hd.modContentPack == null)
                    {
                        continue;
                    }

                    string modKey = hd.modContentPack.PackageId?.ToLowerInvariant();
                    if (string.IsNullOrEmpty(modKey) || hd.modContentPack.IsOfficialMod)
                    {
                        continue;
                    }

                    ModAccumulator acc = GetOrCreateModPackAcc(accByKey, modKey, hd.modContentPack);
                    for (int r = 0; r < nodes.Count; r++)
                    {
                        ScanRenderNodePropsRecursive(acc, nodes[r]);
                    }
                }
            }

            // 6. Inspect GeneDef RenderNodeProperties (e.g. Biotech-integrated alien race fins/tails/ears!)
            if (ModsConfig.BiotechActive)
            {
                List<GeneDef> genes = DefDatabase<GeneDef>.AllDefsListForReading;
                if (genes != null)
                {
                    for (int i = 0; i < genes.Count; i++)
                    {
                        GeneDef gd = genes[i];
                        List<PawnRenderNodeProperties> nodes = gd?.RenderNodeProperties;
                        if (nodes == null || nodes.Count == 0 || gd.modContentPack == null)
                        {
                            continue;
                        }

                        string modKey = gd.modContentPack.PackageId?.ToLowerInvariant();
                        if (string.IsNullOrEmpty(modKey) || gd.modContentPack.IsOfficialMod)
                        {
                            continue;
                        }

                        ModAccumulator acc = GetOrCreateModPackAcc(accByKey, modKey, gd.modContentPack);
                        for (int r = 0; r < nodes.Count; r++)
                        {
                            ScanRenderNodePropsRecursive(acc, nodes[r], isGeneNode: true, geneDefName: gd.defName);
                        }
                    }
                }
            }

            // Build sorted list of only loaded AND active race mods
            var activeAccs = new List<ModAccumulator>(accByKey.Count + 1);
            foreach (ModAccumulator acc in accByKey.Values)
            {
                if (acc.HasEars || acc.HasTail || acc.HasWings || acc.HasAhoge || acc.HasChest)
                {
                    activeAccs.Add(acc);
                }
            }

            activeAccs.Sort((a, b) =>
            {
                int cmp = a.LoadOrder.CompareTo(b.LoadOrder);
                return cmp != 0 ? cmp : string.Compare(a.ModName, b.ModName, StringComparison.OrdinalIgnoreCase);
            });

            var result = new List<ActiveRaceModEntry>(activeAccs.Count + 1);
            for (int i = 0; i < activeAccs.Count; i++)
            {
                ModAccumulator acc = activeAccs[i];
                string bestLabel = !string.IsNullOrEmpty(acc.PrimaryRaceLabel) ? acc.PrimaryRaceLabel : acc.FallbackRaceLabel;
                string display = BuildDisplayName(bestLabel, acc.ModName);
                result.Add(new ActiveRaceModEntry(
                    acc.ModKey,
                    display,
                    acc.HasEars,
                    acc.HasTail,
                    acc.HasWings,
                    acc.HasAhoge,
                    acc.HasChest,
                    acc.EarLabelKey,
                    acc.TailLabelKey));
            }

            if (ModsConfig.BiotechActive)
            {
                result.Add(new ActiveRaceModEntry(
                    BiotechModKey,
                    "EarTailSway_BiotechEntryName".Translate(),
                    hasEars: true,
                    hasTail: true,
                    hasWings: false,
                    hasAhoge: false,
                    hasChest: false,
                    earLabelKey: "EarTailSway_Part_Ears",
                    tailLabelKey: "EarTailSway_Part_Tail"));
            }

            cachedEntries = result;
            return cachedEntries;
        }

        private static void ScanRenderNodePropsRecursive(ModAccumulator acc, PawnRenderNodeProperties props, bool isGeneNode = false, string geneDefName = null)
        {
            if (props == null)
            {
                return;
            }

            bool alignHead = isGeneNode && props.parentTagDef == PawnRenderNodeTagDefOf.Head;

            if (!string.IsNullOrEmpty(props.texPath))
            {
                RecordAppendageKind(acc, AppendageRigCatalog.ClassifyMetadata(
                    props.texPath,
                    props.texPath,
                    props.texPath,
                    geneDefName,
                    props.debugLabel,
                    isBodyAddon: isGeneNode,
                    alignWithHead: alignHead));
            }

            if (props.texPaths != null)
            {
                for (int i = 0; i < props.texPaths.Count; i++)
                {
                    string tp = props.texPaths[i];
                    if (string.IsNullOrEmpty(tp))
                    {
                        continue;
                    }

                    RecordAppendageKind(acc, AppendageRigCatalog.ClassifyMetadata(
                        tp,
                        tp,
                        tp,
                        geneDefName,
                        props.debugLabel,
                        isBodyAddon: isGeneNode,
                        alignWithHead: alignHead));
                }
            }

            if (props.children != null)
            {
                for (int i = 0; i < props.children.Count; i++)
                {
                    ScanRenderNodePropsRecursive(acc, props.children[i], isGeneNode, geneDefName);
                }
            }
        }

        private static bool IsSecondaryOrMechRaceDef(ThingDef td)
        {
            string dn = td?.defName ?? string.Empty;
            string lb = td?.label ?? string.Empty;
            return dn.IndexOf("Mech", StringComparison.OrdinalIgnoreCase) >= 0
                || dn.IndexOf("Milian", StringComparison.OrdinalIgnoreCase) >= 0
                || dn.IndexOf("Destrier", StringComparison.OrdinalIgnoreCase) >= 0
                || dn.IndexOf("Android", StringComparison.OrdinalIgnoreCase) >= 0
                || dn.IndexOf("Droid", StringComparison.OrdinalIgnoreCase) >= 0
                || dn.IndexOf("Dummy", StringComparison.OrdinalIgnoreCase) >= 0
                || dn.IndexOf("Test", StringComparison.OrdinalIgnoreCase) >= 0
                || lb.IndexOf("机械", StringComparison.OrdinalIgnoreCase) >= 0;
        }

        private static ModAccumulator GetOrCreateModPackAcc(
            Dictionary<string, ModAccumulator> map,
            string modKey,
            ModContentPack mcp)
        {
            if (!map.TryGetValue(modKey, out ModAccumulator acc))
            {
                acc = new ModAccumulator
                {
                    ModKey = modKey,
                    ModName = !string.IsNullOrEmpty(mcp?.Name) ? mcp.Name.Trim() : modKey,
                    LoadOrder = mcp != null ? mcp.loadOrder : int.MaxValue,
                };
                map[modKey] = acc;
            }
            return acc;
        }

        private static ModAccumulator GetOrCreateAcc(
            Dictionary<string, ModAccumulator> map,
            string modKey,
            ModContentPack mcp,
            ThingDef td)
        {
            if (!map.TryGetValue(modKey, out ModAccumulator acc))
            {
                acc = new ModAccumulator
                {
                    ModKey = modKey,
                    ModName = !string.IsNullOrEmpty(mcp?.Name) ? mcp.Name.Trim() : (td.LabelCap.RawText ?? td.defName),
                    LoadOrder = mcp != null ? mcp.loadOrder : int.MaxValue,
                };
                map[modKey] = acc;
            }

            string lbl = td.label?.Trim();
            if (!string.IsNullOrEmpty(lbl))
            {
                string cap = td.LabelCap.RawText.Trim();
                if (string.IsNullOrEmpty(acc.FallbackRaceLabel))
                {
                    acc.FallbackRaceLabel = cap;
                }
                if (string.IsNullOrEmpty(acc.PrimaryRaceLabel) && !IsSecondaryOrMechRaceDef(td))
                {
                    acc.PrimaryRaceLabel = cap;
                }
            }

            return acc;
        }

        private static string BuildDisplayName(string raceLabel, string modName)
        {
            if (string.IsNullOrEmpty(modName))
            {
                return raceLabel ?? string.Empty;
            }

            if (string.IsNullOrEmpty(raceLabel)
                || modName.IndexOf(raceLabel, StringComparison.OrdinalIgnoreCase) >= 0)
            {
                return modName;
            }

            return $"{raceLabel} ({modName})";
        }

        private static void RecordAppendageKind(ModAccumulator acc, AppendageKind kind)
        {
            if (kind == AppendageKind.None)
            {
                return;
            }

            if (AppendageRigCatalog.IsAhoge(kind))
            {
                acc.HasAhoge = true;
                return;
            }

            if (kind == AppendageKind.MoeLotlGillLeft
                || kind == AppendageKind.MoeLotlGillRight
                || kind == AppendageKind.MoeLotlDualGill)
            {
                acc.HasEars = true;
                acc.EarLabelKey = "EarTailSway_Part_Gills";
                return;
            }

            if (kind == AppendageKind.MoyoAntennaLeft || kind == AppendageKind.MoyoAntennaRight)
            {
                acc.HasEars = true;
                acc.EarLabelKey = "EarTailSway_Part_Antennae";
                return;
            }

            if (kind == AppendageKind.CinderFin)
            {
                acc.HasEars = true;
                acc.EarLabelKey = "EarTailSway_Part_HeadFins";
                return;
            }

            if (kind == AppendageKind.CinderTentacle)
            {
                acc.HasTail = true;
                acc.TailLabelKey = "EarTailSway_Part_Tentacles";
                return;
            }

            // Probe South, East, or North rig spec to determine slot cleanly
            AppendageRigSpec spec = AppendageRigCatalog.ResolveSpec(kind, Rot4.South, flipped: false);
            if (!spec.IsValid)
            {
                spec = AppendageRigCatalog.ResolveSpec(kind, Rot4.East, flipped: false);
            }
            if (!spec.IsValid)
            {
                spec = AppendageRigCatalog.ResolveSpec(kind, Rot4.North, flipped: false);
            }
            if (!spec.IsValid)
            {
                return;
            }

            switch (spec.Slot)
            {
                case AppendageSlot.LeftEar:
                case AppendageSlot.RightEar:
                case AppendageSlot.DualSymmetricEar:
                    acc.HasEars = true;
                    break;
                case AppendageSlot.Tail:
                    acc.HasTail = true;
                    break;
                case AppendageSlot.LeftWing:
                case AppendageSlot.RightWing:
                case AppendageSlot.DualSymmetricWing:
                    acc.HasWings = true;
                    break;
            }
        }
    }
}
