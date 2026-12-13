using System;
using System.Collections;
using System.Linq.Expressions;
using System.Reflection;
using System.Runtime.CompilerServices;
using HarmonyLib;
using UnityEngine;
using Verse;

namespace RatkinMihoEarTailSway
{
#pragma warning disable CS0649 // Populated via compiled Expression.Assign in LaborMotionBridge
    internal struct LaborMotionPoseInfo
    {
        public bool Active;
        public bool Dance;
        public float Squash;
        public float Torso;
        public float Shoulder;
        public float ShoulderLift;
    }
#pragma warning restore CS0649

    /// <summary>
    /// Zero-dependency reflection bridge for baolei's Animation Enhancement (local.labormotion / LaborMotion.dll).
    /// Binds compiled delegates once at startup so hot-path rendering allocates zero bytes.
    /// </summary>
    internal static class LaborMotionBridge
    {
        private delegate bool TrySamplePoseDelegate(Pawn pawn, out LaborMotionPoseInfo info);
        private delegate bool TryGetScopeSwapsDelegate(PawnRenderTree tree, out IList swaps);
        private delegate void ReadSwapDelegate(object swapObj, out int index, out Mesh original, out Mesh replacement);

        private static bool initialized;
        private static bool available;
        private static TrySamplePoseDelegate samplePoseDelegate;
        private static Func<PawnRenderNode, bool> isProtectedNodeDelegate;
        private static TryGetScopeSwapsDelegate tryGetScopeSwapsDelegate;
        private static ReadSwapDelegate readSwapDelegate;

        public static bool IsAvailable
        {
            get
            {
                if (!initialized)
                {
                    Initialize();
                }
                return available;
            }
        }

        private static void Initialize()
        {
            initialized = true;
            available = false;

            try
            {
                Type laborGameType = AccessTools.TypeByName("LaborMotion.LaborGame");
                if (laborGameType == null)
                {
                    return;
                }

                available = true;
                BindPoseSampler(laborGameType);
                BindAttachmentProtection();
                BindDanceShoulderScopes();
            }
            catch (Exception ex)
            {
                Log.Warning($"[BodySoftPhysics] LaborMotion bridge init warning: {ex.Message}");
            }
        }

        private static void BindPoseSampler(Type laborGameType)
        {
            try
            {
                PropertyInfo instanceProp = AccessTools.Property(laborGameType, "Instance");
                MethodInfo renderSampleMethod = AccessTools.Method(laborGameType, "RenderSample", new[] { typeof(Pawn) });
                if (instanceProp == null || renderSampleMethod == null)
                {
                    return;
                }

                Type poseType = renderSampleMethod.ReturnType;
                FieldInfo fActive = AccessTools.Field(poseType, "active");
                FieldInfo fDance = AccessTools.Field(poseType, "dance");
                FieldInfo fSquash = AccessTools.Field(poseType, "squash");
                FieldInfo fTorso = AccessTools.Field(poseType, "torso");
                FieldInfo fShoulder = AccessTools.Field(poseType, "shoulder");
                FieldInfo fShoulderLift = AccessTools.Field(poseType, "shoulderLift");
                if (fActive == null || fSquash == null || fTorso == null)
                {
                    return;
                }

                ParameterExpression pawnParam = Expression.Parameter(typeof(Pawn), "pawn");
                ParameterExpression infoParam = Expression.Parameter(typeof(LaborMotionPoseInfo).MakeByRefType(), "info");
                ParameterExpression instVar = Expression.Variable(laborGameType, "inst");
                ParameterExpression poseVar = Expression.Variable(poseType, "pose");

                LabelTarget returnLabel = Expression.Label(typeof(bool));

                Expression assignInfo = Expression.Block(
                    Expression.Assign(
                        Expression.Field(infoParam, nameof(LaborMotionPoseInfo.Active)),
                        Expression.Field(poseVar, fActive)),
                    Expression.Assign(
                        Expression.Field(infoParam, nameof(LaborMotionPoseInfo.Dance)),
                        fDance != null ? (Expression)Expression.Field(poseVar, fDance) : Expression.Constant(false)),
                    Expression.Assign(
                        Expression.Field(infoParam, nameof(LaborMotionPoseInfo.Squash)),
                        Expression.Field(poseVar, fSquash)),
                    Expression.Assign(
                        Expression.Field(infoParam, nameof(LaborMotionPoseInfo.Torso)),
                        Expression.Field(poseVar, fTorso)),
                    Expression.Assign(
                        Expression.Field(infoParam, nameof(LaborMotionPoseInfo.Shoulder)),
                        fShoulder != null ? (Expression)Expression.Field(poseVar, fShoulder) : Expression.Constant(0f)),
                    Expression.Assign(
                        Expression.Field(infoParam, nameof(LaborMotionPoseInfo.ShoulderLift)),
                        fShoulderLift != null ? (Expression)Expression.Field(poseVar, fShoulderLift) : Expression.Constant(0f)));

                BlockExpression body = Expression.Block(
                    new[] { instVar, poseVar },
                    Expression.Assign(infoParam, Expression.Default(typeof(LaborMotionPoseInfo))),
                    Expression.Assign(instVar, Expression.Property(null, instanceProp)),
                    Expression.IfThen(
                        Expression.Equal(instVar, Expression.Constant(null, laborGameType)),
                        Expression.Return(returnLabel, Expression.Constant(false))),
                    Expression.Assign(poseVar, Expression.Call(instVar, renderSampleMethod, pawnParam)),
                    assignInfo,
                    Expression.Return(returnLabel, Expression.Field(poseVar, fActive)),
                    Expression.Label(returnLabel, Expression.Constant(false)));

                samplePoseDelegate = Expression.Lambda<TrySamplePoseDelegate>(body, pawnParam, infoParam).Compile();
            }
            catch (Exception ex)
            {
                Log.Warning($"[BodySoftPhysics] LaborMotion pose sampler bind failed: {ex.Message}");
            }
        }

        private static void BindAttachmentProtection()
        {
            try
            {
                Type attachType = AccessTools.TypeByName("LaborMotion.AttachmentProtection");
                MethodInfo protectsMethod = attachType != null
                    ? AccessTools.Method(attachType, "Protects", new[] { typeof(PawnRenderNode) })
                    : null;
                if (protectsMethod != null)
                {
                    isProtectedNodeDelegate = (Func<PawnRenderNode, bool>)Delegate.CreateDelegate(
                        typeof(Func<PawnRenderNode, bool>), protectsMethod);
                }
            }
            catch
            {
                isProtectedNodeDelegate = null;
            }
        }

        private static void BindDanceShoulderScopes()
        {
            try
            {
                Type dsgType = AccessTools.TypeByName("LaborMotion.DanceShoulderGeometry");
                if (dsgType == null)
                {
                    return;
                }

                FieldInfo scopesField = AccessTools.Field(dsgType, "scopes");
                Type scopeType = dsgType.GetNestedType("Scope", BindingFlags.NonPublic | BindingFlags.Public);
                Type swapType = dsgType.GetNestedType("Swap", BindingFlags.NonPublic | BindingFlags.Public);
                if (scopesField == null || scopeType == null || swapType == null)
                {
                    return;
                }

                FieldInfo busyField = AccessTools.Field(scopeType, "busy");
                FieldInfo swapsField = AccessTools.Field(scopeType, "swaps");
                FieldInfo idxField = AccessTools.Field(swapType, "index");
                FieldInfo origField = AccessTools.Field(swapType, "original");
                FieldInfo replField = AccessTools.Field(swapType, "replacement");
                if (busyField == null || swapsField == null || idxField == null || origField == null || replField == null)
                {
                    return;
                }

                Type cwtType = scopesField.FieldType;
                MethodInfo tryGetValueMethod = cwtType.GetMethod("TryGetValue");
                if (tryGetValueMethod == null)
                {
                    return;
                }

                ParameterExpression treeParam = Expression.Parameter(typeof(PawnRenderTree), "tree");
                ParameterExpression swapsOutParam = Expression.Parameter(typeof(IList).MakeByRefType(), "swaps");
                ParameterExpression scopeVar = Expression.Variable(scopeType, "scope");
                LabelTarget retLabel = Expression.Label(typeof(bool));

                BlockExpression getSwapsBody = Expression.Block(
                    new[] { scopeVar },
                    Expression.Assign(swapsOutParam, Expression.Constant(null, typeof(IList))),
                    Expression.IfThen(
                        Expression.Not(Expression.Call(Expression.Field(null, scopesField), tryGetValueMethod, treeParam, scopeVar)),
                        Expression.Return(retLabel, Expression.Constant(false))),
                    Expression.IfThen(
                        Expression.OrElse(
                            Expression.Equal(scopeVar, Expression.Constant(null, scopeType)),
                            Expression.Not(Expression.Field(scopeVar, busyField))),
                        Expression.Return(retLabel, Expression.Constant(false))),
                    Expression.Assign(swapsOutParam, Expression.Convert(Expression.Field(scopeVar, swapsField), typeof(IList))),
                    Expression.Return(retLabel, Expression.NotEqual(swapsOutParam, Expression.Constant(null, typeof(IList)))),
                    Expression.Label(retLabel, Expression.Constant(false)));

                tryGetScopeSwapsDelegate = Expression.Lambda<TryGetScopeSwapsDelegate>(getSwapsBody, treeParam, swapsOutParam).Compile();

                ParameterExpression swapObjParam = Expression.Parameter(typeof(object), "swapObj");
                ParameterExpression idxOut = Expression.Parameter(typeof(int).MakeByRefType(), "index");
                ParameterExpression origOut = Expression.Parameter(typeof(Mesh).MakeByRefType(), "original");
                ParameterExpression replOut = Expression.Parameter(typeof(Mesh).MakeByRefType(), "replacement");
                ParameterExpression typedSwapVar = Expression.Variable(swapType, "s");

                BlockExpression readSwapBody = Expression.Block(
                    new[] { typedSwapVar },
                    Expression.Assign(typedSwapVar, Expression.Unbox(swapObjParam, swapType)),
                    Expression.Assign(idxOut, Expression.Field(typedSwapVar, idxField)),
                    Expression.Assign(origOut, Expression.Field(typedSwapVar, origField)),
                    Expression.Assign(replOut, Expression.Field(typedSwapVar, replField)));

                readSwapDelegate = Expression.Lambda<ReadSwapDelegate>(readSwapBody, swapObjParam, idxOut, origOut, replOut).Compile();
            }
            catch (Exception ex)
            {
                Log.Warning($"[BodySoftPhysics] LaborMotion DanceShoulderGeometry bridge warning: {ex.Message}");
                tryGetScopeSwapsDelegate = null;
                readSwapDelegate = null;
            }
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static bool TryGetActivePose(Pawn pawn, out LaborMotionPoseInfo info)
        {
            if (!IsAvailable || samplePoseDelegate == null || pawn == null)
            {
                info = default;
                return false;
            }
            return samplePoseDelegate(pawn, out info);
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static bool IsProtectedNode(PawnRenderNode node)
        {
            if (!IsAvailable || isProtectedNodeDelegate == null || node == null)
            {
                return false;
            }
            return isProtectedNodeDelegate(node);
        }

        public static bool IsLaborMotionShoulderMesh(Mesh mesh)
        {
            if (mesh == null)
            {
                return false;
            }
            string name = mesh.name;
            return !string.IsNullOrEmpty(name) && name.StartsWith("BAE shoulder", StringComparison.Ordinal);
        }

        /// <summary>
        /// If DanceShoulderGeometry.Begin swapped requests[reqIndex].mesh before our Draw_Prefix ran,
        /// returns the exact original MeshPool plane so TryGetMeshMetaDataSafe resolves size &amp; flip accurately.
        /// </summary>
        public static bool TryGetSwappedOriginalMesh(PawnRenderTree tree, int reqIndex, Mesh currentMesh, out Mesh originalMesh)
        {
            originalMesh = null;
            if (!IsAvailable || tree == null || currentMesh == null || tryGetScopeSwapsDelegate == null || readSwapDelegate == null)
            {
                return false;
            }

            if (!tryGetScopeSwapsDelegate(tree, out IList swaps) || swaps == null)
            {
                return false;
            }

            int count = swaps.Count;
            for (int i = 0; i < count; i++)
            {
                object item = swaps[i];
                if (item == null)
                {
                    continue;
                }
                readSwapDelegate(item, out int idx, out Mesh orig, out Mesh repl);
                if (idx == reqIndex && ReferenceEquals(repl, currentMesh) && orig != null)
                {
                    originalMesh = orig;
                    return true;
                }
            }

            return false;
        }
    }
}
