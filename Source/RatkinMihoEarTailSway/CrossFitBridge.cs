using System;
using System.Reflection;
using System.Runtime.CompilerServices;
using HarmonyLib;
using UnityEngine;
using Verse;

namespace RatkinMihoEarTailSway
{
    /// <summary>
    /// Zero-dependency reflection bridge for 服装适配:巴别塔 / Apparel Fit: Tower of Babel (sanguo.apparelfitbabel).
    /// Binds strongly-typed delegates once at startup so hot-path rendering allocates zero bytes and
    /// requires no compile-time DLL reference.
    /// </summary>
    internal static class CrossFitBridge
    {
        private delegate bool TryGetDeformedMeshInfoDelegate(
            Mesh mesh,
            out int meshId,
            out Vector2 quadSize,
            out bool flipped,
            out Vector3[] restVertices,
            out Vector2[] uvs,
            out int[] triangles);

        private static bool initialized;
        private static bool available;
        private static TryGetDeformedMeshInfoDelegate tryGetInfoDelegate;
        private static Func<Mesh, int> getMeshIdDelegate;

        public static bool IsAvailable
        {
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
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
                Type deformerType = AccessTools.TypeByName("ApparelFitBabel.MeshDeformer") ?? AccessTools.TypeByName("UniversalApparelCrossFit.MeshDeformer");
                if (deformerType == null)
                {
                    return;
                }

                MethodInfo tryGetMethod = AccessTools.Method(
                    deformerType,
                    "TryGetDeformedMeshInfo",
                    new[]
                    {
                        typeof(Mesh),
                        typeof(int).MakeByRefType(),
                        typeof(Vector2).MakeByRefType(),
                        typeof(bool).MakeByRefType(),
                        typeof(Vector3[]).MakeByRefType(),
                        typeof(Vector2[]).MakeByRefType(),
                        typeof(int[]).MakeByRefType()
                    });

                if (tryGetMethod == null)
                {
                    return;
                }

                tryGetInfoDelegate = (TryGetDeformedMeshInfoDelegate)Delegate.CreateDelegate(
                    typeof(TryGetDeformedMeshInfoDelegate),
                    tryGetMethod);

                MethodInfo getIdMethod = AccessTools.Method(
                    deformerType,
                    "GetDeformedMeshId",
                    new[] { typeof(Mesh) });
                if (getIdMethod != null)
                {
                    getMeshIdDelegate = (Func<Mesh, int>)Delegate.CreateDelegate(
                        typeof(Func<Mesh, int>),
                        getIdMethod);
                }

                available = true;
            }
            catch (Exception ex)
            {
                Log.Warning($"[BodySoftPhysics] ApparelFitBabel bridge init warning: {ex.Message}");
                tryGetInfoDelegate = null;
                getMeshIdDelegate = null;
                available = false;
            }
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static bool TryGetDeformedMeshInfo(
            Mesh mesh,
            out int meshId,
            out Vector2 quadSize,
            out bool flipped,
            out Vector3[] restVertices,
            out Vector2[] uvs,
            out int[] triangles)
        {
            if (IsAvailable && mesh != null && tryGetInfoDelegate != null)
            {
                return tryGetInfoDelegate(mesh, out meshId, out quadSize, out flipped, out restVertices, out uvs, out triangles);
            }

            meshId = 0;
            quadSize = default;
            flipped = false;
            restVertices = null;
            uvs = null;
            triangles = null;
            return false;
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static int GetDeformedMeshId(Mesh mesh)
        {
            if (!IsAvailable || mesh == null)
            {
                return 0;
            }
            if (getMeshIdDelegate != null)
            {
                return getMeshIdDelegate(mesh);
            }
            return tryGetInfoDelegate != null && tryGetInfoDelegate(mesh, out int id, out _, out _, out _, out _, out _)
                ? id
                : 0;
        }
    }
}
