using System;
using System.Collections;
using System.Collections.Generic;
using System.Reflection;
using HarmonyLib;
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

        private static FieldInfo extPathField;
        private static FieldInfo extExtendedGraphicsField;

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
                Type genSettingsType = generalSettingsField?.FieldType;
                alienPartGeneratorField = genSettingsType != null ? AccessTools.Field(genSettingsType, "alienPartGenerator") : null;
                Type partGenType = alienPartGeneratorField?.FieldType;
                bodyAddonsField = partGenType != null ? AccessTools.Field(partGenType, "bodyAddons") : null;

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

                Type absExtType = GenTypes.GetTypeInAnyAssembly("AlienRace.ExtendedGraphics.AbstractExtendedGraphic");
                if (absExtType != null)
                {
                    extPathField = AccessTools.Field(absExtType, "path");
                    extExtendedGraphicsField = AccessTools.Field(absExtType, "extendedGraphics");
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
    }
}
