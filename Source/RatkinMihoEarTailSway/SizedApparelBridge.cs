using System;
using System.Linq.Expressions;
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
        private static Func<object, object> getSaNodePart;

        private static Type saApparelNodeType;
        private static Func<object, string> getSaApparelPartName;
        private static Func<object, object> getSaApparelPart;

        private static Func<object, bool> getPartIsBreast;
        private static Func<object, int> getPartBodyPartOf;
        private static Func<object, string> getPartBodyPartName;
        private static Func<object, int> getPartCurrentSeverityInt;
        private static Func<object, int> getPartCappedSeverityInt;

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

                FieldInfo saNodePartField = saRenderNodeType != null ? AccessTools.Field(saRenderNodeType, "part") : null;
                FieldInfo saApparelPartNameField = saApparelNodeType != null ? AccessTools.Field(saApparelNodeType, "renderPartName") : null;
                FieldInfo saApparelPartField = saApparelNodeType != null ? AccessTools.Field(saApparelNodeType, "part") : null;

                getSaNodePart = CompileObjectGetter(saNodePartField);
                getSaApparelPartName = CompileStringGetter(saApparelPartNameField);
                getSaApparelPart = CompileObjectGetter(saApparelPartField);

                Type partType = saNodePartField?.FieldType
                                ?? saApparelPartField?.FieldType
                                ?? GenTypes.GetTypeInAnyAssembly("SizedApparel.SizedApparelBodyPart");
                if (partType != null)
                {
                    getPartIsBreast = CompileBoolGetter(AccessTools.Field(partType, "isBreast"));
                    getPartBodyPartOf = CompileIntGetter(AccessTools.Field(partType, "bodyPartOf"));
                    getPartBodyPartName = CompileStringGetter(AccessTools.Field(partType, "bodyPartName"));
                    getPartCurrentSeverityInt = CompileIntGetter(AccessTools.Field(partType, "currentSeverityInt"));
                    getPartCappedSeverityInt = CompileIntGetter(AccessTools.Field(partType, "cappedSeverityInt"));
                }

                saAvailable = (saRenderNodeType != null || saApparelNodeType != null) && partType != null;
            }
            catch
            {
                saAvailable = false;
            }
        }

        private static Func<object, object> CompileObjectGetter(FieldInfo field)
        {
            if (field == null) return null;
            ParameterExpression obj = Expression.Parameter(typeof(object), "o");
            UnaryExpression cast = Expression.Convert(obj, field.DeclaringType);
            UnaryExpression access = Expression.Convert(Expression.Field(cast, field), typeof(object));
            return Expression.Lambda<Func<object, object>>(access, obj).Compile();
        }

        private static Func<object, string> CompileStringGetter(FieldInfo field)
        {
            if (field == null || field.FieldType != typeof(string)) return null;
            ParameterExpression obj = Expression.Parameter(typeof(object), "o");
            UnaryExpression cast = Expression.Convert(obj, field.DeclaringType);
            MemberExpression access = Expression.Field(cast, field);
            return Expression.Lambda<Func<object, string>>(access, obj).Compile();
        }

        private static Func<object, bool> CompileBoolGetter(FieldInfo field)
        {
            if (field == null || field.FieldType != typeof(bool)) return null;
            ParameterExpression obj = Expression.Parameter(typeof(object), "o");
            UnaryExpression cast = Expression.Convert(obj, field.DeclaringType);
            MemberExpression access = Expression.Field(cast, field);
            return Expression.Lambda<Func<object, bool>>(access, obj).Compile();
        }

        private static Func<object, int> CompileIntGetter(FieldInfo field)
        {
            if (field == null) return null;
            ParameterExpression obj = Expression.Parameter(typeof(object), "o");
            UnaryExpression cast = Expression.Convert(obj, field.DeclaringType);
            UnaryExpression access = Expression.Convert(Expression.Field(cast, field), typeof(int));
            return Expression.Lambda<Func<object, int>>(access, obj).Compile();
        }

        /// <summary>
        /// Returns true if <paramref name="node"/> is an SA0 Breasts or Nipples render node
        /// (either body part or sized apparel chest overlay).
        /// </summary>
        public static bool TryClassifyBreastNode(PawnRenderNode node, out int cupSeverity, out bool isApparelNode, out bool isNippleNode)
        {
            cupSeverity = 3;
            isApparelNode = false;
            isNippleNode = false;
            EnsureInitialized();
            if (!saAvailable || node == null)
            {
                return false;
            }

            if (saRenderNodeType != null && saRenderNodeType.IsInstanceOfType(node))
            {
                object part = getSaNodePart?.Invoke(node);
                if (part == null || !IsBreastOrNipplePart(part, out isNippleNode))
                {
                    return false;
                }

                cupSeverity = ReadSeverityInt(part, defaultValue: 3);
                return true;
            }

            if (saApparelNodeType != null && saApparelNodeType.IsInstanceOfType(node))
            {
                string renderPartName = getSaApparelPartName?.Invoke(node);
                bool isBreastsAp = string.Equals(renderPartName, "Breasts", StringComparison.OrdinalIgnoreCase);
                bool isNipplesAp = string.Equals(renderPartName, "Nipples", StringComparison.OrdinalIgnoreCase);
                if (!isBreastsAp && !isNipplesAp)
                {
                    return false;
                }

                isApparelNode = true;
                isNippleNode = isNipplesAp;
                object part = getSaApparelPart?.Invoke(node);
                cupSeverity = part != null ? ReadSeverityInt(part, defaultValue: 3) : 3;
                return true;
            }

            return false;
        }

        /// <summary>
        /// Returns true if <paramref name="node"/> is any SA0 body-part render node (e.g. Vagina, Penis, Balls,
        /// Anus, PubicHair, Belly, Breasts, Nipples) or SA0 sized apparel body overlay node, so it can share the
        /// unified body/chest mesh surface and stay depth-synced with PawnRenderNode_Body.
        /// </summary>
        public static bool IsSaBodyPartNode(PawnRenderNode node)
        {
            EnsureInitialized();
            if (!saAvailable || node == null)
            {
                return false;
            }

            if (saRenderNodeType != null && saRenderNodeType.IsInstanceOfType(node))
            {
                return true;
            }

            if (saApparelNodeType != null && saApparelNodeType.IsInstanceOfType(node))
            {
                return true;
            }

            return false;
        }

        private static bool IsBreastOrNipplePart(object part, out bool isNipple)
        {
            isNipple = false;
            if (getPartBodyPartOf != null)
            {
                int val = getPartBodyPartOf(part);
                if (val == BodyPartOfNipples)
                {
                    isNipple = true;
                    return true;
                }
                if (val == BodyPartOfBreasts)
                {
                    return true;
                }
            }

            string name = getPartBodyPartName?.Invoke(part);
            if (!string.IsNullOrEmpty(name))
            {
                if (name.IndexOf("Nipple", StringComparison.OrdinalIgnoreCase) >= 0)
                {
                    isNipple = true;
                    return true;
                }
                if (name.IndexOf("Breast", StringComparison.OrdinalIgnoreCase) >= 0)
                {
                    return true;
                }
            }

            if (getPartIsBreast != null && getPartIsBreast(part))
            {
                return true;
            }

            return false;
        }

        private static int ReadSeverityInt(object part, int defaultValue)
        {
            if (part == null || getPartCurrentSeverityInt == null)
            {
                return defaultValue;
            }

            int sev = getPartCurrentSeverityInt(part);
            if (getPartCappedSeverityInt != null)
            {
                int capped = getPartCappedSeverityInt(part);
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
