using System;
using System.Collections.Generic;
using System.Runtime.CompilerServices;
using UnityEngine;
using Verse;
using Waylith.Graphics.Meshes;

namespace RatkinMihoEarTailSway
{
    internal sealed class RefEqComparer<T> : IEqualityComparer<T> where T : class
    {
        public static readonly RefEqComparer<T> Instance = new();
        public bool Equals(T x, T y) => ReferenceEquals(x, y);
        public int GetHashCode(T obj) => RuntimeHelpers.GetHashCode(obj);
    }

    public sealed class PawnEarTailRuntime : IDisposable
    {
        private const int RingSlotCount = 4;

        internal sealed class AppendageSlotRing : IDisposable
        {
            public readonly SoftAppendageTopology Topology;
            public readonly UnityEngine.Mesh[] Slots = new UnityEngine.Mesh[RingSlotCount];
            private readonly AppendageAngleState[] slotAngles = new AppendageAngleState[RingSlotCount];
            private readonly bool[] slotValid = new bool[RingSlotCount];
            public int ActiveSlot;
            public int LastUpdatedFrame = -1;

            public AppendageSlotRing(SoftAppendageTopology topology)
            {
                Topology = topology;
            }

            public bool HasCachedSlot => Slots[ActiveSlot] != null && slotValid[ActiveSlot];

            public UnityEngine.Mesh GetCurrentMesh(int pawnId, int frameCount, AppendageAngleState angles)
            {
                if (LastUpdatedFrame == frameCount && Slots[ActiveSlot] != null)
                {
                    return Slots[ActiveSlot];
                }

                if (angles.IsNearlyRest)
                {
                    return Topology.BindTemplateMesh;
                }

                if (Slots[ActiveSlot] != null && slotValid[ActiveSlot] && angles.MatchesWithin(in slotAngles[ActiveSlot]))
                {
                    LastUpdatedFrame = frameCount;
                    if (PerfBenchProbe.Collecting) PerfBenchProbe.StaticMeshReuses++;
                    return Slots[ActiveSlot];
                }

                ActiveSlot = (ActiveSlot + 1) & (RingSlotCount - 1);
                UnityEngine.Mesh mesh = Slots[ActiveSlot];
                if (mesh == null)
                {
                    mesh = Topology.CreateDynamicMeshInstance(pawnId, ActiveSlot);
                    Slots[ActiveSlot] = mesh;
                }

                DeformAppendageZeroAlloc(mesh, Topology, angles);
                if (PerfBenchProbe.Collecting) PerfBenchProbe.AppendageDeformCalls++;
                slotAngles[ActiveSlot] = angles;
                slotValid[ActiveSlot] = true;
                LastUpdatedFrame = frameCount;
                return mesh;
            }

            public void Dispose()
            {
                for (int i = 0; i < Slots.Length; i++)
                {
                    slotValid[i] = false;
                    if (Slots[i] != null)
                    {
                        EarTailRuntimeRegistry.UnregisterDynamicMeshMeta(Slots[i]);
                        Slots[i].Dispose();
                        Slots[i] = null;
                    }
                }
            }
        }

        private sealed class MihoChestSlotRing : IDisposable
        {
            public readonly MihoBreastTopology Topology;
            public readonly UnityEngine.Mesh[] Slots = new UnityEngine.Mesh[RingSlotCount];
            private readonly MihoBreastPose[] slotPoses = new MihoBreastPose[RingSlotCount];
            private readonly float[] slotTailRads = new float[RingSlotCount];
            private readonly bool[] slotValid = new bool[RingSlotCount];
            public int ActiveSlot;
            public int LastUpdatedFrame = -1;

            public MihoChestSlotRing(MihoBreastTopology topology)
            {
                Topology = topology;
            }

            public bool HasCachedSlot => Slots[ActiveSlot] != null && slotValid[ActiveSlot];

            public UnityEngine.Mesh GetCurrentMesh(int pawnId, int frameCount, in MihoBreastPose pose, float bakedTailRad)
            {
                if (LastUpdatedFrame == frameCount && Slots[ActiveSlot] != null)
                {
                    return Slots[ActiveSlot];
                }

                if (pose.IsNearlyRest && Mathf.Abs(bakedTailRad) < 8e-4f)
                {
                    return Topology.BindTemplateMesh;
                }

                if (Slots[ActiveSlot] != null
                    && slotValid[ActiveSlot]
                    && Mathf.Abs(bakedTailRad - slotTailRads[ActiveSlot]) <= 3e-4f
                    && pose.MatchesWithin(in slotPoses[ActiveSlot]))
                {
                    LastUpdatedFrame = frameCount;
                    if (PerfBenchProbe.Collecting) PerfBenchProbe.StaticMeshReuses++;
                    return Slots[ActiveSlot];
                }

                ActiveSlot = (ActiveSlot + 1) & (RingSlotCount - 1);
                UnityEngine.Mesh mesh = Slots[ActiveSlot];
                if (mesh == null)
                {
                    mesh = Topology.CreateDynamicMeshInstance(pawnId, ActiveSlot);
                    Slots[ActiveSlot] = mesh;
                }

                DeformMihoChestZeroAlloc(mesh, Topology, in pose, bakedTailRad);
                if (PerfBenchProbe.Collecting) PerfBenchProbe.ChestDeformCalls++;
                slotPoses[ActiveSlot] = pose;
                slotTailRads[ActiveSlot] = bakedTailRad;
                slotValid[ActiveSlot] = true;
                LastUpdatedFrame = frameCount;
                return mesh;
            }

            public void Dispose()
            {
                for (int i = 0; i < Slots.Length; i++)
                {
                    slotValid[i] = false;
                    if (Slots[i] != null)
                    {
                        EarTailRuntimeRegistry.UnregisterDynamicMeshMeta(Slots[i]);
                        Slots[i].Dispose();
                        Slots[i] = null;
                    }
                }
            }
        }

        public readonly System.WeakReference<Pawn> PawnRef;
        public readonly int PawnId;
        public readonly EarTailWindAndMotionSolver Solver = new();
        public readonly MihoBreastSoftSolver ChestSolver = new();
        public int LastSimulatedFrame = -1;
        public int LastChestSimulatedFrame = -1;
        public int LastSeenFrame = -1;

        internal struct CachedRequestSlot
        {
            public PawnRenderNode Node;
            public Material Material;
            public AppendageKind Kind;
            public AppendageSlotRing NormalRing;
            public AppendageSlotRing FlippedRing;
            public Vector2 Size;
            public bool Flipped;
            public bool AlignWithHead;
            public bool IsBody;
            public bool IsTorso;
            public bool IsSaBreast;
            public byte SaNodePriority;
        }

        private readonly List<AppendageSlotRing> ringList = new(4);
        private readonly List<MihoChestSlotRing> chestRingList = new(3);

        internal CachedRequestSlot[] ActiveSlots = new CachedRequestSlot[16];
        internal int[] DeformIndices = new int[8];
        internal int DeformIndexCount;
        internal int ActiveSlotCount;
        internal int ActiveBodyReqIdx = -1;
        internal Vector2 ActiveBodyMeshSize;
        internal bool ActiveHasAnyAppendage;
        internal bool ActiveHasSaBreasts;
        internal int ActiveSaCupSeverity;
        internal bool ActiveHasAnyTorso;
        internal Rot4 ActiveLayoutFacing = Rot4.Invalid;
        internal bool ActiveLayoutValid;

        private bool pausedSnapValid;
        private int pausedSnapReqCount;
        private Rot4 pausedSnapFacing;
        private bool pausedSnapFlipHead;
        private ResolvedPawnPhysicsMultipliers pausedSnapMults;
        private int pausedSnapOverrideRev;
        private bool pausedSnapGlobalChest;
        private bool pausedSnapDisableRigid;
        private float pausedSnapApparelTrans;
        private readonly List<PawnRenderNode> pausedInNodes = new(16);
        private readonly List<Material> pausedInMats = new(16);
        private readonly List<UnityEngine.Mesh> pausedOutMeshes = new(16);

        public PawnEarTailRuntime(Pawn pawn)
        {
            PawnRef = new System.WeakReference<Pawn>(pawn);
            PawnId = pawn.thingIDNumber;
        }

        public void InvalidatePausedSnapshot()
        {
            pausedSnapValid = false;
        }

        public bool TryApplyPausedSnapshot(
            Rot4 facing,
            bool flipHead,
            in ResolvedPawnPhysicsMultipliers mults,
            int overrideRev,
            bool globalChestOn,
            bool disableRigid,
            float apparelTrans,
            List<PawnGraphicDrawRequest> requests)
        {
            if (!pausedSnapValid
                || pausedSnapFacing != facing
                || pausedSnapFlipHead != flipHead
                || !pausedSnapMults.SameAs(in mults)
                || pausedSnapOverrideRev != overrideRev
                || pausedSnapGlobalChest != globalChestOn
                || pausedSnapDisableRigid != disableRigid
                || pausedSnapApparelTrans != apparelTrans
                || requests.Count != pausedSnapReqCount)
            {
                return false;
            }

            for (int i = 0; i < pausedSnapReqCount; i++)
            {
                PawnGraphicDrawRequest req = requests[i];
                if (!ReferenceEquals(req.node, pausedInNodes[i]) || !ReferenceEquals(req.material, pausedInMats[i]))
                {
                    return false;
                }
            }

            for (int i = 0; i < pausedSnapReqCount; i++)
            {
                UnityEngine.Mesh expected = pausedOutMeshes[i];
                if (expected != null && !ReferenceEquals(requests[i].mesh, expected))
                {
                    PawnGraphicDrawRequest req = requests[i];
                    requests[i] = new PawnGraphicDrawRequest(req.node, expected, req.material)
                    {
                        preDrawnComputedMatrix = req.preDrawnComputedMatrix
                    };
                }
            }

            return true;
        }

        public void BeginPausedSnapshot(
            Rot4 facing,
            bool flipHead,
            in ResolvedPawnPhysicsMultipliers mults,
            int overrideRev,
            bool globalChestOn,
            bool disableRigid,
            float apparelTrans,
            List<PawnGraphicDrawRequest> requests)
        {
            int count = requests.Count;
            pausedSnapFacing = facing;
            pausedSnapFlipHead = flipHead;
            pausedSnapMults = mults;
            pausedSnapOverrideRev = overrideRev;
            pausedSnapGlobalChest = globalChestOn;
            pausedSnapDisableRigid = disableRigid;
            pausedSnapApparelTrans = apparelTrans;
            pausedSnapReqCount = count;
            pausedInNodes.Clear();
            pausedInMats.Clear();
            pausedOutMeshes.Clear();
            for (int i = 0; i < count; i++)
            {
                PawnGraphicDrawRequest req = requests[i];
                pausedInNodes.Add(req.node);
                pausedInMats.Add(req.material);
                pausedOutMeshes.Add(null);
            }
            pausedSnapValid = true;
        }

        public void SetPausedSnapshotMesh(int index, UnityEngine.Mesh mesh)
        {
            if (pausedSnapValid && (uint)index < (uint)pausedOutMeshes.Count)
            {
                pausedOutMeshes[index] = mesh;
            }
        }

        public bool TryMatchActiveLayout(Rot4 facing, List<PawnGraphicDrawRequest> requests)
        {
            if (!ActiveLayoutValid || ActiveLayoutFacing != facing || ActiveSlotCount != requests.Count)
            {
                return false;
            }

            for (int i = 0; i < ActiveSlotCount; i++)
            {
                PawnGraphicDrawRequest req = requests[i];
                ref readonly CachedRequestSlot slot = ref ActiveSlots[i];
                if (!ReferenceEquals(req.node, slot.Node) || !ReferenceEquals(req.material, slot.Material))
                {
                    return false;
                }
            }

            return true;
        }

        internal AppendageSlotRing GetOrCreateAppendageRing(AppendageKind kind, Rot4 effFacing, Vector2 size, bool flipped)
        {
            AppendageRigSpec spec = AppendageRigCatalog.ResolveSpec(kind, effFacing, flipped);
            if (!spec.IsValid)
            {
                return null;
            }

            SoftAppendageTopology topology = SoftAppendageTopology.GetOrCreate(spec, effFacing, size, flipped);
            for (int i = 0; i < ringList.Count; i++)
            {
                if (ReferenceEquals(ringList[i].Topology, topology))
                {
                    return ringList[i];
                }
            }

            var ring = new AppendageSlotRing(topology);
            ringList.Add(ring);
            return ring;
        }

        internal UnityEngine.Mesh EvaluateCachedRingMesh(
            AppendageSlotRing ring,
            int frameCount,
            in ResolvedPawnPhysicsMultipliers mults,
            bool allowDeform = true)
        {
            if (ring == null)
            {
                return null;
            }

            if (!allowDeform && ring.HasCachedSlot)
            {
                return ring.Slots[ring.ActiveSlot];
            }

            AppendageAngleState angles = Solver.EvaluateAnglesForTopology(ring.Topology, in mults);
            if (angles.IsNearlyRest)
            {
                return ring.Topology.BindTemplateMesh;
            }
            return ring.GetCurrentMesh(PawnId, frameCount, angles);
        }

        public UnityEngine.Mesh ResolveDeformedMesh(
            AppendageKind kind,
            Rot4 facing,
            Vector2 size,
            bool flipped,
            int frameCount,
            in ResolvedPawnPhysicsMultipliers mults)
        {
            AppendageSlotRing ring = GetOrCreateAppendageRing(kind, facing, size, flipped);
            return EvaluateCachedRingMesh(ring, frameCount, in mults);
        }

        public UnityEngine.Mesh ResolveRaceChestMesh(
            ChestBand band,
            Rot4 facing,
            Vector2 size,
            bool flipped,
            Vector2 bodyUvOffset,
            Vector2 bodyUvScale,
            int frameCount,
            float tailMult,
            bool allowDeform = true)
        {
            MihoBreastTopology topology = MihoBreastTopology.GetOrCreate(
                band, facing, size, flipped, bodyUvOffset, bodyUvScale);
            float bakedTailRad = 0f;
            if (band == ChestBand.DragonianLow)
            {
                if (facing == Rot4.East || facing == Rot4.West)
                {
                    bakedTailRad = Solver.EvaluateDragonianSideTailRad(tailMult);
                }
                else if (facing == Rot4.North)
                {
                    bakedTailRad = Solver.EvaluateDragonianBackTailRad(tailMult);
                }
            }
            if (ChestSolver.CurrentPose.IsNearlyRest && Mathf.Abs(bakedTailRad) < 8e-4f)
            {
                return topology.BindTemplateMesh;
            }

            MihoChestSlotRing ring = null;
            for (int i = 0; i < chestRingList.Count; i++)
            {
                if (ReferenceEquals(chestRingList[i].Topology, topology))
                {
                    ring = chestRingList[i];
                    break;
                }
            }
            if (ring == null)
            {
                ring = new MihoChestSlotRing(topology);
                chestRingList.Add(ring);
            }

            if (!allowDeform && ring.HasCachedSlot)
            {
                return ring.Slots[ring.ActiveSlot];
            }

            return ring.GetCurrentMesh(PawnId, frameCount, in ChestSolver.CurrentPose, bakedTailRad);
        }

        public UnityEngine.Mesh ResolveSaTextureChestMesh(
            SaTextureContourBounds saBounds,
            Rot4 facing,
            Vector2 size,
            bool flipped,
            Vector2 saUvOffset,
            Vector2 saUvScale,
            int frameCount,
            bool allowDeform = true)
        {
            MihoBreastTopology topology = MihoBreastTopology.GetOrCreateForSaTexture(
                facing, size, flipped, saUvOffset, saUvScale, saBounds);
            if (ChestSolver.CurrentPose.IsNearlyRest)
            {
                return topology.BindTemplateMesh;
            }

            MihoChestSlotRing ring = null;
            for (int i = 0; i < chestRingList.Count; i++)
            {
                if (ReferenceEquals(chestRingList[i].Topology, topology))
                {
                    ring = chestRingList[i];
                    break;
                }
            }
            if (ring == null)
            {
                ring = new MihoChestSlotRing(topology);
                chestRingList.Add(ring);
            }

            if (!allowDeform && ring.HasCachedSlot)
            {
                return ring.Slots[ring.ActiveSlot];
            }

            return ring.GetCurrentMesh(PawnId, frameCount, in ChestSolver.CurrentPose, 0f);
        }

        public void Dispose()
        {
            pausedSnapValid = false;
            ActiveLayoutValid = false;
            if (PawnRef.TryGetTarget(out Pawn pawn) && pawn?.Drawer?.renderer?.renderTree?.rootNode != null)
            {
                pawn.Drawer.renderer.renderTree.rootNode.requestRecache = true;
            }
            for (int i = 0; i < ringList.Count; i++)
            {
                ringList[i].Dispose();
            }
            ringList.Clear();
            for (int i = 0; i < chestRingList.Count; i++)
            {
                chestRingList[i].Dispose();
            }
            chestRingList.Clear();
        }

        private static unsafe void DeformAppendageZeroAlloc(
            UnityEngine.Mesh targetMesh,
            SoftAppendageTopology topology,
            AppendageAngleState angles)
        {
            Waylith.Graphics.Meshes.Mesh engineMesh = targetMesh.EngineMesh;
            CpuMeshData cpuStorage = engineMesh.CpuStorage;
            VertexLayout layout = cpuStorage.Layout;
            if (!layout.TryGetAttribute(VertexAttributeSemantic.Position, out Waylith.Graphics.Meshes.VertexAttribute posAttr)
                || posAttr.Format != VertexAttributeFormat.Float32
                || posAttr.Dimension < 3)
            {
                return;
            }

            byte* basePtr = (byte*)cpuStorage.GetVertexStream(posAttr.Stream).Pointer;
            int stride = layout.GetStreamStride(posAttr.Stream);
            int offsetBytes = posAttr.OffsetBytes;

            Vector2 rootPivA = topology.RootPivotLocal;
            Vector2 midBindA = topology.MidPivotLocal;
            Vector2 distBindA = topology.DistalPivotLocal;

            float midAngA = angles.RootRad * topology.MidRootBendFactor;
            float cosMA = MathF.Cos(midAngA);
            float sinMA = MathF.Sin(midAngA);
            float dmxA = midBindA.x - rootPivA.x;
            float dmzA = midBindA.y - rootPivA.y;
            Vector2 midDefA = new Vector2(
                rootPivA.x + (cosMA * dmxA - sinMA * dmzA),
                rootPivA.y + (sinMA * dmxA + cosMA * dmzA));

            float distRootAngA = angles.RootRad * topology.DistalRootBendFactor;
            float cosDRA = MathF.Cos(distRootAngA);
            float sinDRA = MathF.Sin(distRootAngA);
            float ddxA = distBindA.x - rootPivA.x;
            float ddzA = distBindA.y - rootPivA.y;
            float distX1A = rootPivA.x + (cosDRA * ddxA - sinDRA * ddzA);
            float distZ1A = rootPivA.y + (sinDRA * ddxA + cosDRA * ddzA);

            float deltaMidA = angles.MidRad - angles.RootRad;
            float distMidAngA = deltaMidA * topology.DistalMidBendFactor;
            float cosDMA = MathF.Cos(distMidAngA);
            float sinDMA = MathF.Sin(distMidAngA);
            Vector2 distDefA = new Vector2(
                midDefA.x + (cosDMA * (distX1A - midDefA.x) - sinDMA * (distZ1A - midDefA.y)),
                midDefA.y + (sinDMA * (distX1A - midDefA.x) + cosDMA * (distZ1A - midDefA.y)));
            float deltaTipA = angles.TipRad - angles.MidRad;

            Vector2 rootPivB = topology.MirroredRootPivotLocal;
            Vector2 midDefB = default;
            Vector2 distDefB = default;
            float deltaMidB = 0f;
            float deltaTipB = 0f;
            if (topology.IsDualSymmetric)
            {
                Vector2 midBindB = topology.MirroredMidPivotLocal;
                Vector2 distBindB = topology.MirroredDistalPivotLocal;

                float midAngB = angles.MirroredRootRad * topology.MidRootBendFactor;
                float cosMB = MathF.Cos(midAngB);
                float sinMB = MathF.Sin(midAngB);
                float dmxB = midBindB.x - rootPivB.x;
                float dmzB = midBindB.y - rootPivB.y;
                midDefB = new Vector2(
                    rootPivB.x + (cosMB * dmxB - sinMB * dmzB),
                    rootPivB.y + (sinMB * dmxB + cosMB * dmzB));

                float distRootAngB = angles.MirroredRootRad * topology.DistalRootBendFactor;
                float cosDRB = MathF.Cos(distRootAngB);
                float sinDRB = MathF.Sin(distRootAngB);
                float ddxB = distBindB.x - rootPivB.x;
                float ddzB = distBindB.y - rootPivB.y;
                float distX1B = rootPivB.x + (cosDRB * ddxB - sinDRB * ddzB);
                float distZ1B = rootPivB.y + (sinDRB * ddxB + cosDRB * ddzB);

                deltaMidB = angles.MirroredMidRad - angles.MirroredRootRad;
                float distMidAngB = deltaMidB * topology.DistalMidBendFactor;
                float cosDMB = MathF.Cos(distMidAngB);
                float sinDMB = MathF.Sin(distMidAngB);
                distDefB = new Vector2(
                    midDefB.x + (cosDMB * (distX1B - midDefB.x) - sinDMB * (distZ1B - midDefB.y)),
                    midDefB.y + (sinDMB * (distX1B - midDefB.x) + cosDMB * (distZ1B - midDefB.y)));
                deltaTipB = angles.MirroredTipRad - angles.MirroredMidRad;
            }

            AppendageActiveVertex[] active = topology.ActiveVertices;

            for (int i = 0; i < active.Length; i++)
            {
                ref readonly AppendageActiveVertex v = ref active[i];
                bool mir = v.IsMirroredHalf;
                Vector2 rPiv = mir ? rootPivB : rootPivA;
                Vector2 mDef = mir ? midDefB : midDefA;
                Vector2 dDef = mir ? distDefB : distDefA;
                float rRad = mir ? angles.MirroredRootRad : angles.RootRad;
                float dMid = mir ? deltaMidB : deltaMidA;
                float dTip = mir ? deltaTipB : deltaTipA;

                float x1 = v.BindPosition.x;
                float z1 = v.BindPosition.z;

                float a1 = rRad * v.RootBendWeight;
                if (a1 > 1e-5f || a1 < -1e-5f)
                {
                    FastSinCos(a1, out float s1, out float c1);
                    float rx = x1 - rPiv.x;
                    float rz = z1 - rPiv.y;
                    x1 = rPiv.x + (c1 * rx - s1 * rz);
                    z1 = rPiv.y + (s1 * rx + c1 * rz);
                }

                if (v.MidBendWeight > 0.0004f)
                {
                    float a2 = dMid * v.MidBendWeight;
                    if (a2 > 1e-5f || a2 < -1e-5f)
                    {
                        FastSinCos(a2, out float s2, out float c2);
                        float mx = x1 - mDef.x;
                        float mz = z1 - mDef.y;
                        x1 = mDef.x + (c2 * mx - s2 * mz);
                        z1 = mDef.y + (s2 * mx + c2 * mz);
                    }
                }

                if (v.TipBendWeight > 0.0004f)
                {
                    float a3 = dTip * v.TipBendWeight;
                    if (a3 > 1e-5f || a3 < -1e-5f)
                    {
                        FastSinCos(a3, out float s3, out float c3);
                        float dx = x1 - dDef.x;
                        float dz = z1 - dDef.y;
                        x1 = dDef.x + (c3 * dx - s3 * dz);
                        z1 = dDef.y + (s3 * dx + c3 * dz);
                    }
                }

                float* vertPtr = (float*)(basePtr + v.VertexIndex * stride + offsetBytes);
                vertPtr[0] = x1;
                vertPtr[1] = v.BindPosition.y;
                vertPtr[2] = z1;
            }

            engineMesh.Bounds = topology.PaddedEngineBounds;
            engineMesh.MarkCpuStorageChanged();
            if (PerfBenchProbe.Collecting) PerfBenchProbe.GpuUploadCalls++;
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        private static void FastSinCos(float a, out float s, out float c)
        {
            if (a >= -0.6f && a <= 0.6f)
            {
                float a2 = a * a;
                s = a * (1f - a2 * (0.16666667f - a2 * 0.0083333338f));
                c = 1f - a2 * (0.5f - a2 * (0.041666668f - a2 * 0.0013888889f));
                return;
            }
            s = MathF.Sin(a);
            c = MathF.Cos(a);
        }

        private static unsafe void DeformMihoChestZeroAlloc(
            UnityEngine.Mesh targetMesh,
            MihoBreastTopology topology,
            in MihoBreastPose pose,
            float bakedTailRad)
        {
            Waylith.Graphics.Meshes.Mesh engineMesh = targetMesh.EngineMesh;
            CpuMeshData cpuStorage = engineMesh.CpuStorage;
            VertexLayout layout = cpuStorage.Layout;
            if (!layout.TryGetAttribute(VertexAttributeSemantic.Position, out Waylith.Graphics.Meshes.VertexAttribute posAttr)
                || posAttr.Format != VertexAttributeFormat.Float32
                || posAttr.Dimension < 3)
            {
                return;
            }

            byte* basePtr = (byte*)cpuStorage.GetVertexStream(posAttr.Stream).Pointer;
            int stride = layout.GetStreamStride(posAttr.Stream);
            int offsetBytes = posAttr.OffsetBytes;

            Vector2 dispSpan = topology.EffectiveDispSpan;
            Vector2 lRoot = new Vector2(pose.LeftRootUV.x * dispSpan.x, pose.LeftRootUV.y * dispSpan.y);
            Vector2 lTip = new Vector2(pose.LeftTipUV.x * dispSpan.x, pose.LeftTipUV.y * dispSpan.y);
            Vector2 rRoot = new Vector2(pose.RightRootUV.x * dispSpan.x, pose.RightRootUV.y * dispSpan.y);
            Vector2 rTip = new Vector2(pose.RightTipUV.x * dispSpan.x, pose.RightTipUV.y * dispSpan.y);

            float cosL = MathF.Cos(pose.LeftRollRad);
            float sinL = MathF.Sin(pose.LeftRollRad);
            float cosR = MathF.Cos(pose.RightRollRad);
            float sinR = MathF.Sin(pose.RightRollRad);

            Vector2 pivL = topology.LeftRootPivotLocal;
            Vector2 pivR = topology.RightRootPivotLocal;
            Vector2 pivTail = topology.BakedTailPivotLocal;
            float signedTailRad = topology.Facing == Rot4.North
                ? bakedTailRad
                : (topology.Flipped ? bakedTailRad : -bakedTailRad);
            bool isSouth = topology.Facing == Rot4.South;

            MihoBreastVertex[] active = topology.ActiveVertices;
            for (int i = 0; i < active.Length; i++)
            {
                ref readonly MihoBreastVertex v = ref active[i];
                float bx = v.BindPosition.x;
                float bz = v.BindPosition.z;

                float wL = v.WeightLeftRoot + v.WeightLeftTip;
                float wR = v.WeightRightRoot + v.WeightRightTip;

                float dx = 0f;
                float dz = 0f;

                if (wL > 0f)
                {
                    float rx = bx - pivL.x;
                    float rz = bz - pivL.y;
                    float rotDx = (cosL * rx - sinL * rz) - rx;
                    float rotDz = (sinL * rx + cosL * rz) - rz;
                    dx += wL * rotDx + v.WeightLeftRoot * lRoot.x + v.WeightLeftTip * lTip.x;
                    dz += wL * rotDz + v.WeightLeftRoot * lRoot.y + v.WeightLeftTip * lTip.y;

                    if (isSouth && pose.LeftSquash != 0f)
                    {
                        dx += rx * (pose.LeftSquash * 0.14f * wL);
                    }
                }

                if (wR > 0f)
                {
                    float rx = bx - pivR.x;
                    float rz = bz - pivR.y;
                    float rotDx = (cosR * rx - sinR * rz) - rx;
                    float rotDz = (sinR * rx + cosR * rz) - rz;
                    dx += wR * rotDx + v.WeightRightRoot * rRoot.x + v.WeightRightTip * rTip.x;
                    dz += wR * rotDz + v.WeightRightRoot * rRoot.y + v.WeightRightTip * rTip.y;

                    if (isSouth && pose.RightSquash != 0f)
                    {
                        dx += rx * (pose.RightSquash * 0.14f * wR);
                    }
                }

                dx *= v.CleavageGuard;

                if (v.BakedTailWeight > 0f && signedTailRad != 0f)
                {
                    float ta = signedTailRad * v.BakedTailWeight;
                    float ct = MathF.Cos(ta);
                    float st = MathF.Sin(ta);
                    float trx = bx - pivTail.x;
                    float trz = bz - pivTail.y;
                    dx += (ct * trx - st * trz) - trx;
                    dz += (st * trx + ct * trz) - trz;
                }

                float* vertPtr = (float*)(basePtr + v.VertexIndex * stride + offsetBytes);
                vertPtr[0] = bx + dx;
                vertPtr[1] = v.BindPosition.y;
                vertPtr[2] = bz + dz;
            }

            engineMesh.Bounds = topology.PaddedEngineBounds;
            engineMesh.MarkCpuStorageChanged();
            if (PerfBenchProbe.Collecting) PerfBenchProbe.GpuUploadCalls++;
        }
    }

    public static class EarTailRuntimeRegistry
    {
        private static readonly Dictionary<int, PawnEarTailRuntime> Runtimes = new(64);
        private static readonly Dictionary<UnityEngine.Mesh, (Vector2 size, bool flipped)> DynamicMeshMeta =
            new(256, RefEqComparer<UnityEngine.Mesh>.Instance);
        private static readonly List<int> StaleIdsScratch = new(16);
        private static int lastPruneFrame;

        public static bool HasAnyDynamicMeshes => DynamicMeshMeta.Count > 0;

        public static void RegisterDynamicMeshMeta(UnityEngine.Mesh mesh, Vector2 size, bool flipped)
        {
            if (mesh != null)
            {
                DynamicMeshMeta[mesh] = (size, flipped);
            }
        }

        public static void UnregisterDynamicMeshMeta(UnityEngine.Mesh mesh)
        {
            if (mesh != null)
            {
                DynamicMeshMeta.Remove(mesh);
            }
        }

        public static bool TryGetDynamicMeshMeta(UnityEngine.Mesh mesh, out Vector2 size, out bool flipped)
        {
            if (mesh != null && DynamicMeshMeta.TryGetValue(mesh, out var meta))
            {
                size = meta.size;
                flipped = meta.flipped;
                return true;
            }
            size = default;
            flipped = false;
            return false;
        }

        public static SoftAppendageTopology GetTopologyAndRegisterTemplate(
            AppendageRigSpec spec,
            Rot4 facing,
            Vector2 size,
            bool flipped)
        {
            SoftAppendageTopology topo = SoftAppendageTopology.GetOrCreate(spec, facing, size, flipped);
            DynamicMeshMeta[topo.BindTemplateMesh] = (size, flipped);
            return topo;
        }

        public static MihoBreastTopology GetMihoChestTopologyAndRegisterTemplate(
            ChestBand band,
            Rot4 facing,
            Vector2 size,
            bool flipped,
            Vector2 bodyUvOffset,
            Vector2 bodyUvScale)
        {
            MihoBreastTopology topo = MihoBreastTopology.GetOrCreate(band, facing, size, flipped, bodyUvOffset, bodyUvScale);
            DynamicMeshMeta[topo.BindTemplateMesh] = (size, flipped);
            return topo;
        }

        public static bool TryGetExisting(Pawn pawn, int frameCount, out PawnEarTailRuntime rt)
        {
            if (Runtimes.TryGetValue(pawn.thingIDNumber, out rt))
            {
                rt.LastSeenFrame = frameCount;
                return true;
            }
            return false;
        }

        public static PawnEarTailRuntime GetOrCreate(Pawn pawn, int frameCount)
        {
            int id = pawn.thingIDNumber;
            if (!Runtimes.TryGetValue(id, out PawnEarTailRuntime rt))
            {
                rt = new PawnEarTailRuntime(pawn);
                Runtimes[id] = rt;
            }
            rt.LastSeenFrame = frameCount;

            if (frameCount - lastPruneFrame >= 360)
            {
                lastPruneFrame = frameCount;
                PruneStale(frameCount);
            }

            return rt;
        }

        public static void Remove(Pawn pawn)
        {
            if (pawn != null && Runtimes.TryGetValue(pawn.thingIDNumber, out PawnEarTailRuntime rt))
            {
                rt.Dispose();
                Runtimes.Remove(pawn.thingIDNumber);
            }
        }

        public static void ClearAll()
        {
            foreach (PawnEarTailRuntime rt in Runtimes.Values)
            {
                rt.Dispose();
            }
            Runtimes.Clear();
        }

        private static void PruneStale(int frameCount)
        {
            StaleIdsScratch.Clear();
            foreach (var kv in Runtimes)
            {
                if (!kv.Value.PawnRef.TryGetTarget(out Pawn p) || p.Destroyed || frameCount - kv.Value.LastSeenFrame > 900)
                {
                    StaleIdsScratch.Add(kv.Key);
                }
            }
            for (int i = 0; i < StaleIdsScratch.Count; i++)
            {
                int id = StaleIdsScratch[i];
                if (Runtimes.TryGetValue(id, out PawnEarTailRuntime rt))
                {
                    rt.Dispose();
                    Runtimes.Remove(id);
                }
            }
        }
    }
}
