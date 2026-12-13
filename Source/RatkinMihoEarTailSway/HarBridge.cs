using System;
using System.Collections;
using System.Collections.Generic;
using System.Reflection;
using HarmonyLib;
using RimWorld;
using Verse;
namespace RatkinMihoEarTailSway
{
    /// <summary>
    /// Reflection-only soft bridge to Humanoid Alien Races (AlienRace.dll).
    /// Allows Body Soft Physics to run with zero errors when HAR is NOT installed
    /// (e.g. vanilla Biotech-only setups) while preserving 100% HAR functionality when active.
    /// All reflection metadata is resolved once on first access.
    /// </summary>
    internal static class HarBridge
    {
        private static bool initialized;
        private static bool harAvailable;

        private static Type thingDefAlienRaceType;
        private static FieldInfo alienRaceField;
        private static FieldInfo generalSettingsField;
        private static FieldInfo alienPartGeneratorField;
        private static FieldInfo bodyAddonsField;
        private static FieldInfo partGenBodyTypesField;
        private static FieldInfo graphicPathsField;
        private static FieldInfo gpBodyField;

        private static Type bodyAddonNodeType;
        private static Type bodyAddonPropsType;
        private static FieldInfo propsAddonField;

        private static FieldInfo addonPathField;
        private static PropertyInfo addonNameProp;
        private static FieldInfo addonNameField;
        private static FieldInfo addonAlignWithHeadField;
        private static FieldInfo addonDefaultOffsetField;
        private static FieldInfo addonConditionsField;
        private static FieldInfo addonExtendedGraphicsField;

        private static Type conditionBodyPartType;
        private static FieldInfo cbpBodyPartField;
        private static FieldInfo cbpBodyPartLabelField;

        private static Type conditionBodyTypeType;
        private static FieldInfo cbtBodyTypeField;

        private static FieldInfo extPathField;
        private static FieldInfo extPathsField;
        private static FieldInfo extExtendedGraphicsField;
        private static FieldInfo extCondConditionsField;

        private static Type raceSettingsType;
        private static FieldInfo rsUniversalBodyAddonsField;
        private static PropertyInfo defDbRaceSettingsAllProp;
        public static bool IsAvailable
        {
            get
            {
                EnsureInitialized();
                return harAvailable;
            }
        }

        private static void EnsureInitialized()
        {
            if (initialized)
            {
                return;
            }
            initialized = true;

            try
            {
                thingDefAlienRaceType = GenTypes.GetTypeInAnyAssembly("AlienRace.ThingDef_AlienRace");
                if (thingDefAlienRaceType == null)
                {
                    harAvailable = false;
                    return;
                }

                alienRaceField = AccessTools.Field(thingDefAlienRaceType, "alienRace");
                Type alienSettingsType = alienRaceField?.FieldType;
                generalSettingsField = alienSettingsType != null ? AccessTools.Field(alienSettingsType, "generalSettings") : null;
                graphicPathsField = alienSettingsType != null ? AccessTools.Field(alienSettingsType, "graphicPaths") : null;
                Type graphicPathsType = graphicPathsField?.FieldType;
                gpBodyField = graphicPathsType != null ? AccessTools.Field(graphicPathsType, "body") : null;

                Type genSettingsType = generalSettingsField?.FieldType;
                alienPartGeneratorField = genSettingsType != null ? AccessTools.Field(genSettingsType, "alienPartGenerator") : null;
                Type partGenType = alienPartGeneratorField?.FieldType;
                bodyAddonsField = partGenType != null ? AccessTools.Field(partGenType, "bodyAddons") : null;
                partGenBodyTypesField = partGenType != null ? AccessTools.Field(partGenType, "bodyTypes") : null;

                bodyAddonNodeType = GenTypes.GetTypeInAnyAssembly("AlienRace.AlienPawnRenderNode_BodyAddon");
                bodyAddonPropsType = GenTypes.GetTypeInAnyAssembly("AlienRace.AlienPawnRenderNodeProperties_BodyAddon");
                propsAddonField = bodyAddonPropsType != null ? AccessTools.Field(bodyAddonPropsType, "addon") : null;

                Type bodyAddonType = propsAddonField?.FieldType ?? GenTypes.GetTypeInAnyAssembly("AlienRace.AlienPartGenerator+BodyAddon");
                if (bodyAddonType != null)
                {
                    addonPathField = AccessTools.Field(bodyAddonType, "path");
                    addonNameProp = AccessTools.Property(bodyAddonType, "Name");
                    addonNameField = AccessTools.Field(bodyAddonType, "name");
                    addonAlignWithHeadField = AccessTools.Field(bodyAddonType, "alignWithHead");
                    addonDefaultOffsetField = AccessTools.Field(bodyAddonType, "defaultOffset");
                    addonConditionsField = AccessTools.Field(bodyAddonType, "conditions");
                    addonExtendedGraphicsField = AccessTools.Field(bodyAddonType, "extendedGraphics");
                }

                conditionBodyPartType = GenTypes.GetTypeInAnyAssembly("AlienRace.ExtendedGraphics.ConditionBodyPart");
                if (conditionBodyPartType != null)
                {
                    cbpBodyPartField = AccessTools.Field(conditionBodyPartType, "bodyPart");
                    cbpBodyPartLabelField = AccessTools.Field(conditionBodyPartType, "bodyPartLabel");
                }

                conditionBodyTypeType = GenTypes.GetTypeInAnyAssembly("AlienRace.ExtendedGraphics.ConditionBodyType");
                if (conditionBodyTypeType != null)
                {
                    cbtBodyTypeField = AccessTools.Field(conditionBodyTypeType, "bodyType");
                }

                Type absExtType = GenTypes.GetTypeInAnyAssembly("AlienRace.ExtendedGraphics.AbstractExtendedGraphic");
                if (absExtType != null)
                {
                    extPathField = AccessTools.Field(absExtType, "path");
                    extPathsField = AccessTools.Field(absExtType, "paths");
                    extExtendedGraphicsField = AccessTools.Field(absExtType, "extendedGraphics");
                }

                Type condGraphicType = GenTypes.GetTypeInAnyAssembly("AlienRace.ExtendedGraphics.ExtendedConditionGraphic");
                if (condGraphicType != null)
                {
                    extCondConditionsField = AccessTools.Field(condGraphicType, "conditions");
                }

                raceSettingsType = GenTypes.GetTypeInAnyAssembly("AlienRace.RaceSettings");
                if (raceSettingsType != null)
                {
                    rsUniversalBodyAddonsField = AccessTools.Field(raceSettingsType, "universalBodyAddons");
                    Type defDbClosed = typeof(DefDatabase<>).MakeGenericType(raceSettingsType);
                    defDbRaceSettingsAllProp = AccessTools.Property(defDbClosed, "AllDefsListForReading");
                }

                harAvailable = bodyAddonNodeType != null && propsAddonField != null;
            }
            catch
            {
                harAvailable = false;
            }
        }
        public static bool IsBodyAddonNode(PawnRenderNode node)
        {
            EnsureInitialized();
            return harAvailable && node != null && bodyAddonNodeType.IsInstanceOfType(node);
        }

        public static bool TryGetAddonFromNode(PawnRenderNode node, out object addon)
        {
            addon = null;
            EnsureInitialized();
            if (!harAvailable || node == null || !bodyAddonNodeType.IsInstanceOfType(node))
            {
                return false;
            }

            PawnRenderNodeProperties props = node.Props;
            if (props == null || !bodyAddonPropsType.IsInstanceOfType(props))
            {
                return false;
            }

            addon = propsAddonField.GetValue(props);
            return addon != null;
        }

        public static bool GetNodeAlignWithHead(PawnRenderNode node)
        {
            return TryGetAddonFromNode(node, out object addon) && GetAddonAlignWithHead(addon);
        }

        public static string GetAddonPath(object addon)
        {
            return (addon != null && addonPathField != null) ? addonPathField.GetValue(addon) as string : null;
        }

        public static string GetAddonName(object addon)
        {
            if (addon == null) return null;
            if (addonNameProp != null)
            {
                return addonNameProp.GetValue(addon) as string;
            }
            return addonNameField != null ? addonNameField.GetValue(addon) as string : null;
        }

        public static bool GetAddonAlignWithHead(object addon)
        {
            return addon != null && addonAlignWithHeadField != null && (bool)addonAlignWithHeadField.GetValue(addon);
        }

        public static string GetAddonDefaultOffset(object addon)
        {
            return (addon != null && addonDefaultOffsetField != null) ? addonDefaultOffsetField.GetValue(addon) as string : null;
        }

        public static IList GetAddonExtendedGraphics(object addon)
        {
            return (addon != null && addonExtendedGraphicsField != null) ? addonExtendedGraphicsField.GetValue(addon) as IList : null;
        }

        public static string GetExtendedGraphicPath(object ext)
        {
            return (ext != null && extPathField != null) ? extPathField.GetValue(ext) as string : null;
        }

        public static IList GetExtendedGraphicChildren(object ext)
        {
            return (ext != null && extExtendedGraphicsField != null) ? extExtendedGraphicsField.GetValue(ext) as IList : null;
        }

        public static void TryGetAddonConditionBodyPart(object addon, out string partName, out string partLabel)
        {
            partName = null;
            partLabel = null;
            if (addon == null || addonConditionsField == null || conditionBodyPartType == null)
            {
                return;
            }

            if (addonConditionsField.GetValue(addon) is not IList conds)
            {
                return;
            }

            for (int i = 0; i < conds.Count; i++)
            {
                object c = conds[i];
                if (c != null && conditionBodyPartType.IsInstanceOfType(c))
                {
                    if (cbpBodyPartField != null && cbpBodyPartField.GetValue(c) is BodyPartDef bpd)
                    {
                        partName = bpd.defName;
                    }
                    if (cbpBodyPartLabelField != null)
                    {
                        partLabel = cbpBodyPartLabelField.GetValue(c) as string;
                    }
                    return;
                }
            }
        }

        public static IList GetThingDefBodyAddons(ThingDef td)
        {
            EnsureInitialized();
            if (!harAvailable || td == null || !thingDefAlienRaceType.IsInstanceOfType(td))
            {
                return null;
            }

            object ar = alienRaceField?.GetValue(td);
            if (ar == null) return null;
            object gs = generalSettingsField?.GetValue(ar);
            if (gs == null) return null;
            object pg = alienPartGeneratorField?.GetValue(gs);
            if (pg == null) return null;
            return bodyAddonsField?.GetValue(pg) as IList;
        }

        public static IEnumerable<(ModContentPack mod, IList addons)> EnumerateUniversalBodyAddons()
        {
            EnsureInitialized();
            if (!harAvailable || defDbRaceSettingsAllProp == null || rsUniversalBodyAddonsField == null)
            {
                yield break;
            }

            if (defDbRaceSettingsAllProp.GetValue(null) is not IList list)
            {
                yield break;
            }

            for (int i = 0; i < list.Count; i++)
            {
                if (list[i] is not Def rsDef || rsDef.modContentPack == null)
                {
                    continue;
                }

                if (rsUniversalBodyAddonsField.GetValue(rsDef) is IList addons && addons.Count > 0)
                {
                    yield return (rsDef.modContentPack, addons);
                }
            }
        }

        public static List<BodyTypeDef> GetRaceBodyTypes(ThingDef td)
        {
            EnsureInitialized();
            if (!harAvailable || td == null || !thingDefAlienRaceType.IsInstanceOfType(td))
            {
                return null;
            }

            object ar = alienRaceField?.GetValue(td);
            if (ar == null) return null;
            object gs = generalSettingsField?.GetValue(ar);
            if (gs == null) return null;
            object pg = alienPartGeneratorField?.GetValue(gs);
            if (pg == null) return null;
            return partGenBodyTypesField?.GetValue(pg) as List<BodyTypeDef>;
        }

        public static void CollectRaceBodyGraphicPaths(ThingDef td, BodyTypeDef bodyType, List<string> outCandidates)
        {
            outCandidates.Clear();
            EnsureInitialized();
            if (!harAvailable || td == null || !thingDefAlienRaceType.IsInstanceOfType(td))
            {
                return;
            }

            object ar = alienRaceField?.GetValue(td);
            if (ar == null) return;
            object gp = graphicPathsField?.GetValue(ar);
            if (gp == null) return;
            object bodyObj = gpBodyField?.GetValue(gp);
            if (bodyObj == null) return;

            string btName = bodyType?.defName ?? "Female";
            var seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

            if (bodyObj is string legacyStr)
            {
                AddBodyPathCandidates(legacyStr, btName, outCandidates, seen);
                return;
            }

            var exactBt = new List<string>();
            var baseRaw = new List<string>();
            var fallbackRaw = new List<string>();

            CollectExtendedBodyPaths(bodyObj, bodyType, exactBt, baseRaw, fallbackRaw, isRoot: true, depth: 0);

            for (int i = 0; i < exactBt.Count; i++) AddBodyPathCandidates(exactBt[i], btName, outCandidates, seen);
            for (int i = 0; i < baseRaw.Count; i++) AddBodyPathCandidates(baseRaw[i], btName, outCandidates, seen);
            for (int i = 0; i < fallbackRaw.Count; i++) AddBodyPathCandidates(fallbackRaw[i], btName, outCandidates, seen);
        }

        private static void CollectExtendedBodyPaths(
            object extObj,
            BodyTypeDef targetBodyType,
            List<string> exactBt,
            List<string> baseRaw,
            List<string> fallbackRaw,
            bool isRoot,
            int depth)
        {
            if (extObj == null || depth > 5) return;

            bool matchedTargetBodyType = false;
            bool mismatchedBodyType = false;

            if (!isRoot)
            {
                IList conds = null;
                if (extCondConditionsField != null && extCondConditionsField.DeclaringType.IsInstanceOfType(extObj))
                {
                    conds = extCondConditionsField.GetValue(extObj) as IList;
                }
                else
                {
                    FieldInfo cf = AccessTools.Field(extObj.GetType(), "conditions");
                    if (cf != null) conds = cf.GetValue(extObj) as IList;
                }

                if (conds != null && conditionBodyTypeType != null && cbtBodyTypeField != null)
                {
                    for (int i = 0; i < conds.Count; i++)
                    {
                        object c = conds[i];
                        if (c != null && conditionBodyTypeType.IsInstanceOfType(c))
                        {
                            BodyTypeDef cbt = cbtBodyTypeField.GetValue(c) as BodyTypeDef;
                            if (cbt != null)
                            {
                                if (cbt == targetBodyType) matchedTargetBodyType = true;
                                else mismatchedBodyType = true;
                            }
                        }
                    }
                }
            }

            if (mismatchedBodyType) return;

            List<string> bucket = isRoot ? baseRaw : (matchedTargetBodyType ? exactBt : fallbackRaw);

            string p = extPathField?.GetValue(extObj) as string;
            if (!string.IsNullOrEmpty(p) && !string.Equals(p, "void", StringComparison.OrdinalIgnoreCase))
            {
                bucket.Add(p);
            }

            if (extPathsField?.GetValue(extObj) is IList plist)
            {
                for (int i = 0; i < plist.Count; i++)
                {
                    if (plist[i] is string ps && !string.IsNullOrEmpty(ps) && !string.Equals(ps, "void", StringComparison.OrdinalIgnoreCase))
                    {
                        bucket.Add(ps);
                    }
                }
            }

            if (extExtendedGraphicsField?.GetValue(extObj) is IList children)
            {
                for (int i = 0; i < children.Count; i++)
                {
                    CollectExtendedBodyPaths(children[i], targetBodyType, exactBt, baseRaw, fallbackRaw, isRoot: false, depth: depth + 1);
                }
            }
        }

        private static void AddBodyPathCandidates(string raw, string btName, List<string> outList, HashSet<string> seen)
        {
            if (string.IsNullOrWhiteSpace(raw)) return;
            raw = raw.Trim();

            void TryAdd(string cand)
            {
                if (!string.IsNullOrEmpty(cand) && seen.Add(cand))
                {
                    outList.Add(cand);
                }
            }

            if (raw.EndsWith("/", StringComparison.Ordinal))
            {
                TryAdd(raw + "Naked_" + btName);
                TryAdd(raw + btName);
                return;
            }

            // If raw already looks like ".../Naked_Female" and btName differs, try swapping suffix first, then raw itself
            int nakedIdx = raw.LastIndexOf("Naked_", StringComparison.OrdinalIgnoreCase);
            if (nakedIdx >= 0)
            {
                string prefix = raw.Substring(0, nakedIdx + 6);
                string swapped = prefix + btName;
                if (!string.Equals(swapped, raw, StringComparison.OrdinalIgnoreCase))
                {
                    TryAdd(swapped);
                }
            }

            TryAdd(raw);
            TryAdd(raw + "/Naked_" + btName);
            TryAdd(raw + "_" + btName);
        }
    }
}