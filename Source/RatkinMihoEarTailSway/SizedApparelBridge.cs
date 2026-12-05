using System;
using System.Reflection;
using HarmonyLib;
using Verse;

namespace RatkinMihoEarTailSway
{
    /// <summary>
    /// Reflection-only soft bridge to Sized Apparel for RJW (SA0 / SAR).
    /// Zero compile-time dependency on SizedApparelforRJW.dll or RJW.
    /// Detects active SA0 Breasts/Nipples body-part &amp; apparel RenderNodes and resolves cup severity
    /// so Body Soft Physics can suppress base-body chest deformation (preventing double-chest ghosting)
    /// and drive SA0 isolated breast/nipple/apparel layers directly in locked synchronization.
    /// </summary>
    internal static class SizedApparelBridge
    {
        private static bool initialized;
        private static bool saAvailable;

        private static Type saRenderNodeType;
        private static FieldInfo saNodePartField;

        private static Type saApparelNodeType;
        private static FieldInfo saApparelPartNameField;
        private static FieldInfo saApparelPartField;

        private static FieldInfo partIsBreastField;
        private static FieldInfo partBodyPartOfField;
        private static FieldInfo partBodyPartNameField;
        private static FieldInfo partCurrentSeverityIntField;
        private static FieldInfo partCappedSeverityIntField;

        // SizedApparelBodyPartOf enum values: Breasts = 2, Nipples = 3
        private const int BodyPartOfBreasts = 2;
        private const int BodyPartOfNipples = 3;

        public static bool IsAvailable
        {
            get
            {
                EnsureInitialized();
                return saAvailable;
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
                saRenderNodeType = GenTypes.GetTypeInAnyAssembly("SizedApparel.SizedApparelRenderNode");
                saApparelNodeType = GenTypes.GetTypeInAnyAssembly("SizedApparel.SizedApparelApparelRenderNode");
                if (saRenderNodeType == null && saApparelNodeType == null)
                {
                    saAvailable = false;
                    return;
                }

                if (saRenderNodeType != null)
                {
                    saNodePartField = AccessTools.Field(saRenderNodeType, "part");
                }
                if (saApparelNodeType != null)
                {
                    saApparelPartNameField = AccessTools.Field(saApparelNodeType, "renderPartName");
                    saApparelPartField = AccessTools.Field(saApparelNodeType, "part");
                }

                Type partType = saNodePartField?.FieldType
                                ?? saApparelPartField?.FieldType
                                ?? GenTypes.GetTypeInAnyAssembly("SizedApparel.SizedApparelBodyPart");
                if (partType != null)
                {
                    partIsBreastField = AccessTools.Field(partType, "isBreast");
                    partBodyPartOfField = AccessTools.Field(partType, "bodyPartOf");
                    partBodyPartNameField = AccessTools.Field(partType, "bodyPartName");
                    partCurrentSeverityIntField = AccessTools.Field(partType, "currentSeverityInt");
                    partCappedSeverityIntField = AccessTools.Field(partType, "cappedSeverityInt");
                }

                saAvailable = (saRenderNodeType != null || saApparelNodeType != null) && partType != null;
            }
            catch
            {
                saAvailable = false;
            }
        }

        /// <summary>
        /// Returns true if <paramref name="node"/> is an SA0 Breasts or Nipples render node
        /// (either body part or sized apparel chest overlay).
        /// </summary>
        public static bool TryClassifyBreastNode(PawnRenderNode node, out int cupSeverity, out bool isApparelNode)
        {
            cupSeverity = 3;
            isApparelNode = false;
            EnsureInitialized();
            if (!saAvailable || node == null)
            {
                return false;
            }

            if (saRenderNodeType != null && saRenderNodeType.IsInstanceOfType(node))
            {
                object part = saNodePartField?.GetValue(node);
                if (part == null || !IsBreastOrNipplePart(part))
                {
                    return false;
                }

                cupSeverity = ReadSeverityInt(part, defaultValue: 3);
                return true;
            }

            if (saApparelNodeType != null && saApparelNodeType.IsInstanceOfType(node))
            {
                string renderPartName = saApparelPartNameField?.GetValue(node) as string;
                bool isChestApparel = string.Equals(renderPartName, "Breasts", StringComparison.OrdinalIgnoreCase)
                                      || string.Equals(renderPartName, "Nipples", StringComparison.OrdinalIgnoreCase);
                if (!isChestApparel)
                {
                    return false;
                }

                isApparelNode = true;
                object part = saApparelPartField?.GetValue(node);
                cupSeverity = part != null ? ReadSeverityInt(part, defaultValue: 3) : 3;
                return true;
            }

            return false;
        }

        private static bool IsBreastOrNipplePart(object part)
        {
            if (partIsBreastField != null && (bool)partIsBreastField.GetValue(part))
            {
                return true;
            }

            if (partBodyPartOfField != null)
            {
                int val = Convert.ToInt32(partBodyPartOfField.GetValue(part));
                if (val == BodyPartOfBreasts || val == BodyPartOfNipples)
                {
                    return true;
                }
            }

            string name = partBodyPartNameField?.GetValue(part) as string;
            if (!string.IsNullOrEmpty(name)
                && (name.IndexOf("Breast", StringComparison.OrdinalIgnoreCase) >= 0
                    || name.IndexOf("Nipple", StringComparison.OrdinalIgnoreCase) >= 0))
            {
                return true;
            }

            return false;
        }

        private static int ReadSeverityInt(object part, int defaultValue)
        {
            if (part == null || partCurrentSeverityIntField == null)
            {
                return defaultValue;
            }

            int sev = (int)partCurrentSeverityIntField.GetValue(part);
            if (partCappedSeverityIntField != null)
            {
                int capped = (int)partCappedSeverityIntField.GetValue(part);
                if (capped >= 0 && capped < sev)
                {
                    sev = capped;
                }
            }
            return sev;
        }

        public static void ResolvePhysicsForCupSeverity(int severity, out float amplitudeScale, out float dampingZeta)
        {
            if (severity <= 0)
            {
                amplitudeScale = 0f;
                dampingZeta = 0.35f;
                return;
            }

            switch (severity)
            {
                case 1:
                    amplitudeScale = 0.48f;
                    dampingZeta = 0.33f;
                    break;
                case 2:
                    amplitudeScale = 0.68f;
                    dampingZeta = 0.31f;
                    break;
                case 3:
                    amplitudeScale = 0.88f;
                    dampingZeta = 0.29f;
                    break;
                case 4:
                    amplitudeScale = 1.00f;
                    dampingZeta = 0.28f;
                    break;
                case 5:
                    amplitudeScale = 1.12f;
                    dampingZeta = 0.27f;
                    break;
                default:
                    amplitudeScale = 1.22f;
                    dampingZeta = 0.26f;
                    break;
            }
        }
    }
}
