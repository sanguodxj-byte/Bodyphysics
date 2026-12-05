using System;
using System.Collections.Generic;
using System.Reflection;
using HarmonyLib;
using RimWorld;
using UnityEngine;
using Verse;

namespace RatkinMihoEarTailSway
{
    [HarmonyPatch]
    public static class HarmonyPatch_EarTailRenderTree
    {
        private static readonly AccessTools.FieldRef<PawnRenderTree, List<PawnGraphicDrawRequest>> DrawRequestsRef =
            AccessTools.FieldRefAccess<PawnRenderTree, List<PawnGraphicDrawRequest>>("drawRequests");

        private static readonly FieldInfo MeshPoolPlanesField =
            AccessTools.Field(typeof(MeshPool), "meshMetaData");

        private static Dictionary<Mesh, MeshPool.MeshMetaData> cachedMeshMetaDict;
        private static readonly Dictionary<Mesh, (Vector2 size, bool flipped)> MeshMetaFastCache =
            new(256, RefEqComparer<Mesh>.Instance);
        private static AppendageKind[] kindScratch = new AppendageKind[64];
        private static bool[] saBreastScratch = new bool[64];
        private static byte[] saPriorityScratch = new byte[64];
        private static readonly Dictionary<PointerPairKey, bool> TorsoAddonCache = new(256);

        private sealed class NoOpLayoutEntry
        {
            public Rot4 Facing;
            public DevelopmentalStage DevStage;
            public int OverrideRev;
            public bool GlobalChest;
            public int Count;
            public PawnRenderNode[] Nodes = new PawnRenderNode[12];
            public Material[] Mats = new Material[12];
        }

        private static readonly Dictionary<int, NoOpLayoutEntry> NoOpPawnCache = new(64);
        private static int cachedFrameId = -1;
        private static CellRect cachedExpandedViewRect;
        private static bool cachedHasViewRect;
        private static bool cachedIsPaused;
        private static int cachedLodStep = 1; // 1=60Hz, 2=30Hz, 4=15Hz, 0=Dormant (very high strategic zoom)

        [HarmonyPatch(typeof(PawnRenderTree), nameof(PawnRenderTree.Draw))]
        [HarmonyPrefix]
        public static void Draw_Prefix(PawnRenderTree __instance, PawnDrawParms parms)
        {
            if (!PerfBenchProbe.Collecting)
            {
                DrawPrefixCore(__instance, parms);
                return;
            }

            long a0 = GC.GetAllocatedBytesForCurrentThread();
            long t0 = System.Diagnostics.Stopwatch.GetTimestamp();
            DrawPrefixCore(__instance, parms);
            long t1 = System.Diagnostics.Stopwatch.GetTimestamp();
            long a1 = GC.GetAllocatedBytesForCurrentThread();
            PerfBenchProbe.RecordCall(t1 - t0, a1 - a0);
        }

        private static void DrawPrefixCore(PawnRenderTree __instance, PawnDrawParms parms)
        {
            if (!UnityData.IsInMainThread)
            {
                return;
            }

            EarTailSwaySettings settings = EarTailSwayMod.Settings;
            if (settings == null || !settings.enabled || settings.globalAmplitude <= 0.001f)
            {
                RestoreVanillaMeshesIfNeeded(__instance);
                return;
            }

            Pawn pawn = __instance?.pawn;
            if (!AppendageRigCatalog.IsSupportedPawn(pawn, parms))
            {
                return;
            }

            bool isVanillaHuman = pawn.def == ThingDefOf.Human;
            ResolvedPawnPhysicsMultipliers pawnMults = settings.ResolveMultipliersForPawn(pawn);
            if (!isVanillaHuman && !pawnMults.Enabled)
            {
                RestoreVanillaMeshesIfNeeded(__instance);
                return;
            }

            int frame = Time.frameCount;
            if (frame != cachedFrameId)
            {
                cachedFrameId = frame;
                CameraDriver cam = Find.CameraDriver;
                cachedHasViewRect = cam != null;
                if (cachedHasViewRect)
                {
                    CellRect viewRect = cam.CurrentViewRect;
                    cachedExpandedViewRect = viewRect.ExpandedBy(1);
                    int camH = viewRect.Height;
                    if (camH >= 64)
                    {
                        cachedLodStep = 0; // Very high strategic view: dormant (restore static mesh)
                    }
                    else if (camH >= 42)
                    {
                        cachedLodStep = 4; // High colony view: 15 Hz staggered
                    }
                    else if (camH >= 26)
                    {
                        cachedLodStep = 2; // Mid colony view: 30 Hz staggered
                    }
                    else
                    {
                        cachedLodStep = 1; // Close-up view: full 60 Hz
                    }
                }
                else
                {
                    cachedExpandedViewRect = default;
                    cachedLodStep = 1;
                }
                cachedIsPaused = Find.TickManager?.Paused ?? false;
            }

            // Strict off-screen & non-current-map culling (skip portraits so UI cards stay animated)
            if (!parms.Portrait && pawn.Spawned)
            {
                if (Find.CurrentMap != pawn.Map)
                {
                    return;
                }
                if (cachedHasViewRect && !cachedExpandedViewRect.Contains(pawn.Position))
                {
                    return;
                }
            }

            // Very high strategic camera altitude (Height >= 64): skip all solvers & restore static meshes cleanly
            if (!parms.Portrait && settings.distantViewPerformanceMode && cachedLodStep == 0)
            {
                RestoreVanillaMeshesIfNeeded(__instance);
                return;
            }

            List<PawnGraphicDrawRequest> requests = __instance != null ? DrawRequestsRef(__instance) : null;
            if (requests == null || requests.Count == 0)
            {
                return;
            }

            int reqCount = requests.Count;
            bool isPaused = cachedIsPaused;
            PawnEarTailRuntime runtime = null;
            bool matchedExisting = EarTailRuntimeRegistry.TryGetExisting(pawn, frame, out PawnEarTailRuntime existingRt);
            if (!matchedExisting
                && NoOpPawnCache.TryGetValue(pawn.thingIDNumber, out NoOpLayoutEntry noOpEntry)
                && noOpEntry.Facing == parms.facing
                && noOpEntry.DevStage == pawn.DevelopmentalStage
                && noOpEntry.OverrideRev == settings.OverrideRevision
                && noOpEntry.GlobalChest == settings.enableMihoBreastPhysics
                && noOpEntry.Count == reqCount)
            {
                bool matchAll = true;
                for (int i = 0; i < reqCount; i++)
                {
                    PawnGraphicDrawRequest req = requests[i];
                    if (!ReferenceEquals(req.node, noOpEntry.Nodes[i]) || !ReferenceEquals(req.material, noOpEntry.Mats[i]))
                    {
                        matchAll = false;
                        break;
                    }
                }
                if (matchAll)
                {
                    return;
                }
            }

            if (isPaused && matchedExisting)
            {
                if (existingRt.TryApplyPausedSnapshot(
                    parms.facing,
                    parms.flipHead,
                    in pawnMults,
                    settings.OverrideRevision,
                    settings.enableMihoBreastPhysics,
                    settings.disableChestInRigidArmor,
                    settings.mihoApparelTransmission,
                    requests))
                {
                    if (PerfBenchProbe.Collecting)
                    {
                        PerfBenchProbe.ActivePawnPasses++;
                    }
                    return;
                }
            }

            bool usedFastLayout = matchedExisting && existingRt.TryMatchActiveLayout(parms.facing, requests);

            Matrix4x4 bodyMatrix;
            int bodyReqIdx;
            bool hasAnyAppendage;
            bool hasSaBreasts = false;
            int saCupSeverity = -1;
            Vector2 bodyMeshSize = new Vector2(1.5f, 1.5f);
            bool hasResolvedChestProfile = false;
            RaceChestProfile chestProfile = default;

            if (usedFastLayout)
            {
                runtime = existingRt;
                bodyReqIdx = runtime.ActiveBodyReqIdx;
                bodyMatrix = bodyReqIdx >= 0
                    ? requests[bodyReqIdx].preDrawnComputedMatrix
                    : Matrix4x4.TRS(pawn.DrawPos, Quaternion.identity, Vector3.one);
                bodyMeshSize = runtime.ActiveBodyMeshSize;
                hasAnyAppendage = runtime.ActiveHasAnyAppendage;
                hasSaBreasts = runtime.ActiveHasSaBreasts;
                saCupSeverity = runtime.ActiveSaCupSeverity;
                hasResolvedChestProfile = bodyReqIdx >= 0
                    && bodyMeshSize.x > 0.01f
                    && RaceChestCatalog.TryResolveProfile(pawn, out chestProfile);
            }
            else
            {
                if (kindScratch.Length < reqCount)
                {
                    int nextLen = Mathf.NextPowerOfTwo(reqCount);
                    kindScratch = new AppendageKind[nextLen];
                    saBreastScratch = new bool[nextLen];
                    saPriorityScratch = new byte[nextLen];
                }

                // Cold/rebuilt pass: classify every node once and locate body node before allocating runtime state!
                bodyMatrix = Matrix4x4.TRS(pawn.DrawPos, Quaternion.identity, Vector3.one);
                bodyReqIdx = -1;
                hasAnyAppendage = false;
                bool saAvailable = SizedApparelBridge.IsAvailable;

                for (int i = 0; i < reqCount; i++)
                {
                    PawnGraphicDrawRequest req = requests[i];
                    if (bodyReqIdx < 0 && req.node is PawnRenderNode_Body)
                    {
                        bodyReqIdx = i;
                        bodyMatrix = req.preDrawnComputedMatrix;
                    }

                    int sev = -1;
                    bool isSaAp = false;
                    bool isSaNip = false;
                    bool isSa = saAvailable
                        && req.node != null
                        && req.material != null
                        && SizedApparelBridge.TryClassifyBreastNode(req.node, out sev, out isSaAp, out isSaNip);
                    saBreastScratch[i] = isSa;
                    saPriorityScratch[i] = !isSa ? (byte)0 : (!isSaAp && !isSaNip ? (byte)3 : (isSaAp && !isSaNip ? (byte)2 : (byte)1));
                    if (isSa)
                    {
                        hasSaBreasts = true;
                        if (sev > saCupSeverity)
                        {
                            saCupSeverity = sev;
                        }
                        kindScratch[i] = AppendageKind.None;
                        continue;
                    }

                    AppendageKind kind = (req.node != null && req.material != null)
                        ? AppendageRigCatalog.ClassifyNode(req.node, req.material)
                        : AppendageKind.None;
                    kindScratch[i] = kind;
                    if (kind != AppendageKind.None)
                    {
                        hasAnyAppendage = true;
                    }
                }

                hasResolvedChestProfile = bodyReqIdx >= 0
                                          && RaceChestCatalog.TryResolveProfile(pawn, out chestProfile)
                                          && TryGetMeshMetaDataSafe(requests[bodyReqIdx].mesh, out bodyMeshSize, out _);
            }

            // When Sized Apparel (SA0/SAR) breast/nipple layers are active on this pawn:
            // suppress base-body chest deformation (preventing side-view double-chest ghosting)
            // and drive the SA0 isolated breast/nipple/apparel layers directly with cup-scaled physics.
            if (hasSaBreasts && pawn.DevelopmentalStage == DevelopmentalStage.Adult && !pawn.IsGhoul)
            {
                SizedApparelBridge.ResolvePhysicsForCupSeverity(saCupSeverity, out float saAmp, out float saZeta);
                bool bakedTail = hasResolvedChestProfile && chestProfile.HasBakedSideTail;
                chestProfile = new RaceChestProfile(ChestBand.SizedApparelIsolated, saAmp, saZeta, hasBakedSideTail: bakedTail);
                hasResolvedChestProfile = chestProfile.Enabled || bakedTail;
            }

            Matrix4x4 bodyInvMatrix = Matrix4x4.identity;
            bool chestPhysicsActive = hasResolvedChestProfile
                                      && settings.enableMihoBreastPhysics
                                      && pawnMults.Enabled
                                      && pawnMults.ChestMult > 0.001f;
            bool applyDragonianBakedTailOnly = !chestPhysicsActive
                                               && hasResolvedChestProfile
                                               && chestProfile.HasBakedSideTail
                                               && pawnMults.Enabled
                                               && pawnMults.TailMult > 0.001f;
            bool applyChestNodePass = chestPhysicsActive || applyDragonianBakedTailOnly;
            if (applyChestNodePass)
            {
                bodyInvMatrix = bodyMatrix.inverse;
            }

            if (!hasAnyAppendage && !applyChestNodePass)
            {
                if (!usedFastLayout)
                {
                    RestoreVanillaMeshesIfNeeded(__instance);
                    if (!matchedExisting)
                    {
                        if (!NoOpPawnCache.TryGetValue(pawn.thingIDNumber, out NoOpLayoutEntry noOp))
                        {
                            if (NoOpPawnCache.Count >= 1024)
                            {
                                NoOpPawnCache.Clear();
                            }
                            noOp = new NoOpLayoutEntry();
                            NoOpPawnCache[pawn.thingIDNumber] = noOp;
                        }
                        if (noOp.Nodes.Length < reqCount)
                        {
                            int cap = Mathf.NextPowerOfTwo(reqCount);
                            noOp.Nodes = new PawnRenderNode[cap];
                            noOp.Mats = new Material[cap];
                        }
                        noOp.Facing = parms.facing;
                        noOp.DevStage = pawn.DevelopmentalStage;
                        noOp.OverrideRev = settings.OverrideRevision;
                        noOp.GlobalChest = settings.enableMihoBreastPhysics;
                        noOp.Count = reqCount;
                        for (int i = 0; i < reqCount; i++)
                        {
                            noOp.Nodes[i] = requests[i].node;
                            noOp.Mats[i] = requests[i].material;
                        }
                    }
                }
                else
                {
                    // Check cached deform indices cleanly if previously deformed
                    for (int di = 0; di < runtime.DeformIndexCount; di++)
                    {
                        int idx = runtime.DeformIndices[di];
                        PawnGraphicDrawRequest req = requests[idx];
                        if (req.mesh != null && EarTailRuntimeRegistry.HasAnyDynamicMeshes
                            && EarTailRuntimeRegistry.TryGetDynamicMeshMeta(req.mesh, out Vector2 dynSize, out bool dynFlipped))
                        {
                            requests[idx] = new PawnGraphicDrawRequest(req.node, MeshPool.GridPlane(dynSize, dynFlipped), req.material)
                            {
                                preDrawnComputedMatrix = req.preDrawnComputedMatrix
                            };
                        }
                    }
                }
                return;
            }

            if (runtime == null)
            {
                NoOpPawnCache.Remove(pawn.thingIDNumber);
                runtime = EarTailRuntimeRegistry.GetOrCreate(pawn, frame);
            }
            if (PerfBenchProbe.Collecting)
            {
                PerfBenchProbe.ActivePawnPasses++;
            }

            if (!usedFastLayout)
            {
                if (runtime.ActiveSlots.Length < reqCount)
                {
                    runtime.ActiveSlots = new PawnEarTailRuntime.CachedRequestSlot[Mathf.NextPowerOfTwo(reqCount)];
                }
                if (runtime.DeformIndices.Length < reqCount)
                {
                    runtime.DeformIndices = new int[Mathf.NextPowerOfTwo(reqCount)];
                }

                int deformCnt = 0;
                bool anyTorso = false;
                for (int i = 0; i < reqCount; i++)
                {
                    PawnGraphicDrawRequest req = requests[i];
                    AppendageKind kind = kindScratch[i];
                    bool isBody = (i == bodyReqIdx);
                    bool isSaBreast = saBreastScratch[i];
                    bool isTorso = !isSaBreast && kind == AppendageKind.None && req.node != null && req.material != null && ShouldDeformTorsoNode(req.node, req.material);

                    ref PawnEarTailRuntime.CachedRequestSlot slot = ref runtime.ActiveSlots[i];
                    slot.Node = req.node;
                    slot.Material = req.material;
                    slot.Kind = kind;
                    slot.IsBody = isBody;
                    slot.IsTorso = isTorso;
                    slot.IsSaBreast = isSaBreast;
                    slot.SaNodePriority = saPriorityScratch[i];
                    slot.NormalRing = null;
                    slot.FlippedRing = null;
                    slot.AlignWithHead = false;

                    if (kind != AppendageKind.None)
                    {
                        if (TryGetMeshMetaDataSafe(req.mesh, out Vector2 sz, out bool fl))
                        {
                            slot.Size = sz;
                            slot.Flipped = fl;
                            slot.AlignWithHead = HarBridge.GetNodeAlignWithHead(req.node);
                            slot.NormalRing = runtime.GetOrCreateAppendageRing(kind, parms.facing, sz, fl);
                            runtime.DeformIndices[deformCnt++] = i;
                        }
                    }
                    else if (isSaBreast || isTorso)
                    {
                        if (TryGetMeshMetaDataSafe(req.mesh, out Vector2 sz, out bool fl))
                        {
                            slot.Size = sz;
                            slot.Flipped = fl;
                            anyTorso = true;
                            runtime.DeformIndices[deformCnt++] = i;
                        }
                    }
                }

                runtime.ActiveSlotCount = reqCount;
                runtime.DeformIndexCount = deformCnt;
                runtime.ActiveBodyReqIdx = bodyReqIdx;
                runtime.ActiveBodyMeshSize = bodyMeshSize;
                runtime.ActiveHasAnyAppendage = hasAnyAppendage;
                runtime.ActiveHasSaBreasts = hasSaBreasts;
                runtime.ActiveSaCupSeverity = saCupSeverity;
                runtime.ActiveHasAnyTorso = anyTorso;
                runtime.ActiveLayoutFacing = parms.facing;
                runtime.ActiveLayoutValid = true;
            }

            int lodStep = (!parms.Portrait && settings.distantViewPerformanceMode && cachedLodStep > 1)
                ? cachedLodStep
                : 1;
            bool shouldStepThisFrame = isPaused || lodStep <= 1 || (((frame + runtime.PawnId) % lodStep) == 0);
            float effectiveDt = Time.deltaTime * lodStep;

            if (shouldStepThisFrame)
            {
                Vector3 groundWorldPos = pawn.Drawer?.tweener != null
                    ? pawn.Drawer.tweener.TweenedPos
                    : new Vector3(bodyMatrix.m03, 0f, bodyMatrix.m23);
                groundWorldPos.y = 0f;
                float realBodyBobZ = bodyMatrix.m23 - groundWorldPos.z;
                float bodyWorldAngleDeg = Mathf.Atan2(-bodyMatrix.m20, bodyMatrix.m00) * Mathf.Rad2Deg;

                if ((hasAnyAppendage || (hasResolvedChestProfile && chestProfile.HasBakedSideTail)) && runtime.LastSimulatedFrame != frame)
                {
                    runtime.LastSimulatedFrame = frame;
                    runtime.Solver.StepOnMainThread(pawn, groundWorldPos, realBodyBobZ, bodyWorldAngleDeg, parms.facing, effectiveDt, settings);
                }

                if (chestPhysicsActive)
                {
                    if (runtime.LastChestSimulatedFrame != frame)
                    {
                        runtime.LastChestSimulatedFrame = frame;
                        runtime.ChestSolver.StepOnMainThread(pawn, in chestProfile, groundWorldPos, bodyMatrix, parms.facing, effectiveDt, settings, in pawnMults);
                    }

                    // If rigid torso armor locked chest transmission to 0%, restore static vanilla torso/armor meshes cleanly!
                    if (runtime.ChestSolver.IsLockedByRigidArmor)
                    {
                        chestPhysicsActive = false;
                        applyDragonianBakedTailOnly = chestProfile.HasBakedSideTail && pawnMults.Enabled && pawnMults.TailMult > 0.001f;
                    }
                }
                else
                {
                    runtime.ChestSolver.CurrentPose = default;
                }
            }
            else if (chestPhysicsActive && runtime.ChestSolver.IsLockedByRigidArmor)
            {
                chestPhysicsActive = false;
                applyDragonianBakedTailOnly = chestProfile.HasBakedSideTail && pawnMults.Enabled && pawnMults.TailMult > 0.001f;
            }

            if (isPaused)
            {
                runtime.BeginPausedSnapshot(
                    parms.facing,
                    parms.flipHead,
                    in pawnMults,
                    settings.OverrideRevision,
                    settings.enableMihoBreastPhysics,
                    settings.disableChestInRigidArmor,
                    settings.mihoApparelTransmission,
                    requests);
            }
            else
            {
                runtime.InvalidatePausedSnapshot();
            }

            bool allowDeform = shouldStepThisFrame;

            // Locate primary SA0 Breasts texture node (priority: Breasts body part > Breasts apparel > Nipples)
            // and extract its independent per-texture contour bounds (zero shared/generic SA0 parameters!).
            int saRefIdx = -1;
            byte bestSaPrio = 0;
            Matrix4x4 saRefInvMatrix = bodyInvMatrix;
            Vector2 saRefSize = bodyMeshSize;
            SaTextureContourBounds saRefBounds = default;
            if (hasSaBreasts && chestPhysicsActive)
            {
                for (int di = 0; di < runtime.DeformIndexCount; di++)
                {
                    int idx = runtime.DeformIndices[di];
                    ref readonly PawnEarTailRuntime.CachedRequestSlot s = ref runtime.ActiveSlots[idx];
                    if (s.IsSaBreast && s.Size.x > 0.01f && s.Size.y > 0.01f && s.SaNodePriority > bestSaPrio)
                    {
                        Texture tex = requests[idx].material?.mainTexture;
                        if (tex != null && SaTextureBoundsCatalog.TryGetOrExtract(tex, out SaTextureContourBounds b))
                        {
                            bestSaPrio = s.SaNodePriority;
                            saRefIdx = idx;
                            saRefInvMatrix = requests[idx].preDrawnComputedMatrix.inverse;
                            saRefSize = s.Size;
                            saRefBounds = b;
                            if (bestSaPrio >= 3)
                            {
                                break;
                            }
                        }
                    }
                }
            }

            for (int di = 0; di < runtime.DeformIndexCount; di++)
            {
                int i = runtime.DeformIndices[di];
                PawnGraphicDrawRequest req = requests[i];
                if (req.mesh == null || req.material == null || req.node == null)
                {
                    continue;
                }

                ref PawnEarTailRuntime.CachedRequestSlot slot = ref runtime.ActiveSlots[i];

                // 1. Ear / Tail / Wing / Gill / Antenna / Fin / Ahoge soft-chain deformation
                if (slot.Kind != AppendageKind.None)
                {
                    PawnEarTailRuntime.AppendageSlotRing ring;
                    if (parms.flipHead && slot.AlignWithHead)
                    {
                        ring = slot.FlippedRing ??= runtime.GetOrCreateAppendageRing(slot.Kind, parms.facing.Opposite, slot.Size, slot.Flipped);
                    }
                    else
                    {
                        ring = slot.NormalRing;
                    }

                    ResolvedPawnPhysicsMultipliers nodeMults = isVanillaHuman
                        ? settings.ResolveMultipliersForPawn(pawn, slot.Kind)
                        : pawnMults;

                    Mesh deformed = runtime.EvaluateCachedRingMesh(ring, frame, in nodeMults, allowDeform);
                    if (deformed != null)
                    {
                        if (isPaused)
                        {
                            runtime.SetPausedSnapshotMesh(i, deformed);
                        }
                        if (!ReferenceEquals(deformed, req.mesh))
                        {
                            requests[i] = new PawnGraphicDrawRequest(req.node, deformed, req.material)
                            {
                                preDrawnComputedMatrix = req.preDrawnComputedMatrix
                            };
                        }
                    }
                    continue;
                }

                // 2. Proportioned Adult Female Soft-Body Chest Deformation (or instant vanilla mesh restore when globally disabled!)
                if (!applyChestNodePass)
                {
                    if (EarTailRuntimeRegistry.HasAnyDynamicMeshes
                        && EarTailRuntimeRegistry.TryGetDynamicMeshMeta(req.mesh, out Vector2 dynSize, out bool dynFlipped))
                    {
                        Mesh vanillaPlane = MeshPool.GridPlane(dynSize, dynFlipped);
                        if (isPaused)
                        {
                            runtime.SetPausedSnapshotMesh(i, vanillaPlane);
                        }
                        requests[i] = new PawnGraphicDrawRequest(req.node, vanillaPlane, req.material)
                        {
                            preDrawnComputedMatrix = req.preDrawnComputedMatrix
                        };
                    }
                    continue;
                }

                if (slot.IsSaBreast)
                {
                    if (!chestPhysicsActive || !saRefBounds.IsValid)
                    {
                        if (EarTailRuntimeRegistry.HasAnyDynamicMeshes
                            && EarTailRuntimeRegistry.TryGetDynamicMeshMeta(req.mesh, out Vector2 dynSize, out bool dynFlipped))
                        {
                            Mesh vanillaPlane = MeshPool.GridPlane(dynSize, dynFlipped);
                            if (isPaused)
                            {
                                runtime.SetPausedSnapshotMesh(i, vanillaPlane);
                            }
                            requests[i] = new PawnGraphicDrawRequest(req.node, vanillaPlane, req.material)
                            {
                                preDrawnComputedMatrix = req.preDrawnComputedMatrix
                            };
                        }
                        continue;
                    }

                    Vector2 saSize = slot.Size;
                    bool saFlipped = slot.Flipped;
                    if (saSize.x > 0.01f && saSize.y > 0.01f)
                    {
                        Vector2 saUvOffset = Vector2.zero;
                        Vector2 saUvScale = Vector2.one;
                        if (saRefIdx >= 0 && i != saRefIdx && saRefSize.x > 0.01f && saRefSize.y > 0.01f)
                        {
                            Matrix4x4 rel = saRefInvMatrix * req.preDrawnComputedMatrix;
                            float relScaleX = Mathf.Sqrt(rel.m00 * rel.m00 + rel.m20 * rel.m20);
                            float relScaleZ = Mathf.Sqrt(rel.m02 * rel.m02 + rel.m22 * rel.m22);
                            float spanX = saSize.x * relScaleX;
                            float spanZ = saSize.y * relScaleZ;
                            if (spanX >= 0.45f * saRefSize.x && spanZ >= 0.45f * saRefSize.y
                                && spanX <= 2.2f * saRefSize.x && spanZ <= 2.2f * saRefSize.y)
                            {
                                saUvScale = new Vector2(spanX / saRefSize.x, spanZ / saRefSize.y);
                                saUvOffset = new Vector2(rel.m03 / saRefSize.x, rel.m23 / saRefSize.y);
                            }
                        }

                        // Per-texture root-anchored elastic soft-body deformation (zero generic SA0 parameters,
                        // flat y=0 to prevent layer clipping, unified SA0 reference UV space to prevent tearing).
                        Mesh deformedSa = runtime.ResolveSaTextureChestMesh(
                            saRefBounds, parms.facing, saSize, saFlipped, saUvOffset, saUvScale, frame, allowDeform);
                        if (deformedSa != null)
                        {
                            if (isPaused)
                            {
                                runtime.SetPausedSnapshotMesh(i, deformedSa);
                            }
                            if (!ReferenceEquals(deformedSa, req.mesh))
                            {
                                requests[i] = new PawnGraphicDrawRequest(req.node, deformedSa, req.material)
                                {
                                    preDrawnComputedMatrix = req.preDrawnComputedMatrix
                                };
                            }
                        }
                    }
                    continue;
                }

                if (slot.IsTorso)
                {
                    // When SA0 breasts are active, never deform the vanilla Body mesh (which uses BackLiftTop = +0.00183 Y)
                    // so vanilla torso layers can never penetrate through SA0's 1/50-layer breast/apparel stack.
                    bool shouldDeformThisTorsoNode = !hasSaBreasts
                        && (chestPhysicsActive || (applyDragonianBakedTailOnly && slot.IsBody));
                    if (!shouldDeformThisTorsoNode)
                    {
                        if (EarTailRuntimeRegistry.HasAnyDynamicMeshes
                            && EarTailRuntimeRegistry.TryGetDynamicMeshMeta(req.mesh, out Vector2 dynSize, out bool dynFlipped))
                        {
                            Mesh vanillaPlane = MeshPool.GridPlane(dynSize, dynFlipped);
                            if (isPaused)
                            {
                                runtime.SetPausedSnapshotMesh(i, vanillaPlane);
                            }
                            requests[i] = new PawnGraphicDrawRequest(req.node, vanillaPlane, req.material)
                            {
                                preDrawnComputedMatrix = req.preDrawnComputedMatrix
                            };
                        }
                        continue;
                    }

                    Vector2 size = slot.Size;
                    bool flipped = slot.Flipped;
                    if (size.x > 0.01f && size.y > 0.01f)
                    {
                        Vector2 bodyUvOffset = Vector2.zero;
                        Vector2 bodyUvScale = Vector2.one;
                        if (i != bodyReqIdx)
                        {
                            Matrix4x4 rel = bodyInvMatrix * req.preDrawnComputedMatrix;
                            float relScaleX = Mathf.Sqrt(rel.m00 * rel.m00 + rel.m20 * rel.m20);
                            float relScaleZ = Mathf.Sqrt(rel.m02 * rel.m02 + rel.m22 * rel.m22);
                            float spanX = size.x * relScaleX;
                            float spanZ = size.y * relScaleZ;
                            if (spanX < 0.55f * bodyMeshSize.x || spanZ < 0.55f * bodyMeshSize.y
                                || spanX > 1.85f * bodyMeshSize.x || spanZ > 1.85f * bodyMeshSize.y)
                            {
                                continue;
                            }

                            bodyUvScale = new Vector2(spanX / bodyMeshSize.x, spanZ / bodyMeshSize.y);
                            bodyUvOffset = new Vector2(rel.m03 / bodyMeshSize.x, rel.m23 / bodyMeshSize.y);
                        }

                        ChestBand nodeBand = (hasSaBreasts && slot.IsBody && chestProfile.HasBakedSideTail)
                            ? ChestBand.DragonianLow
                            : (chestProfile.Band == ChestBand.DragonianLow && !slot.IsBody)
                                ? ChestBand.DragonianApparel
                                : chestProfile.Band;
                        Mesh deformedChest = runtime.ResolveRaceChestMesh(
                            nodeBand, parms.facing, size, flipped, bodyUvOffset, bodyUvScale, frame, pawnMults.TailMult, allowDeform);
                        if (deformedChest != null)
                        {
                            if (isPaused)
                            {
                                runtime.SetPausedSnapshotMesh(i, deformedChest);
                            }
                            if (!ReferenceEquals(deformedChest, req.mesh))
                            {
                                requests[i] = new PawnGraphicDrawRequest(req.node, deformedChest, req.material)
                                {
                                    preDrawnComputedMatrix = req.preDrawnComputedMatrix
                                };
                            }
                        }
                    }
                }
            }
        }

        private static bool ShouldDeformTorsoNode(PawnRenderNode node, Material mat)
        {
            if (node is PawnRenderNode_Body)
            {
                return true;
            }

            if (node is PawnRenderNode_Head || node is PawnRenderNode_Hair)
            {
                return false;
            }

            if (node is PawnRenderNode_Apparel apNode)
            {
                if (apNode.useHeadMesh)
                {
                    return false;
                }
                Apparel ap = apNode.apparel;
                if (ap?.def?.apparel == null)
                {
                    return false;
                }
                if (ap.def.apparel.wornGraphicData != null && ap.RenderAsPack())
                {
                    return false;
                }
                return ApparelCoversTorso(ap.def.apparel);
            }

            if (node.apparel != null && node.Props?.parentTagDef == PawnRenderNodeTagDefOf.ApparelBody)
            {
                ApparelProperties apProps = node.apparel.def?.apparel;
                if (apProps == null || (apProps.wornGraphicData != null && node.apparel.RenderAsPack()))
                {
                    return false;
                }
                return ApparelCoversTorso(apProps);
            }

            // Torso skin / glow / tattoo overlay BodyAddons (e.g. Miho Tanned/Voidborn, Moyo GlowFemale, Mugirl BodyAccessory)
            if (HarBridge.IsBodyAddonNode(node))
            {
                PawnRenderNodeProperties props = node.Props;
                Texture mainTex = mat?.mainTexture;
                if (props != null)
                {
                    var key = new PointerPairKey(props, mainTex);
                    if (TorsoAddonCache.TryGetValue(key, out bool cached))
                    {
                        return cached;
                    }
                    bool result = EvaluateTorsoBodyAddon(node, mainTex);
                    if (TorsoAddonCache.Count >= 2048)
                    {
                        TorsoAddonCache.Clear();
                    }
                    TorsoAddonCache[key] = result;
                    return result;
                }
                return EvaluateTorsoBodyAddon(node, mainTex);
            }

            return false;
        }

        private static bool ApparelCoversTorso(ApparelProperties apProps)
        {
            List<BodyPartGroupDef> groups = apProps?.bodyPartGroups;
            if (groups == null || groups.Count == 0)
            {
                return true;
            }

            for (int i = 0; i < groups.Count; i++)
            {
                if (groups[i] == BodyPartGroupDefOf.Torso)
                {
                    return true;
                }
            }

            return false;
        }

        private static bool EvaluateTorsoBodyAddon(PawnRenderNode addonNode, Texture mainTex)
        {
            if (HarBridge.TryGetAddonFromNode(addonNode, out object addon)
                && !HarBridge.GetAddonAlignWithHead(addon)
                && HarBridge.GetAddonDefaultOffset(addon) != "Tail")
            {
                string texName = mainTex?.name ?? string.Empty;
                string path = HarBridge.GetAddonPath(addon) ?? string.Empty;

                // Strictly reject neck collars, attached paper talismans, child/ghoul/dessicated variants, and non-torso parts
                if (ContainsIgnoreCase(texName, "talisman") || ContainsIgnoreCase(path, "talisman")
                    || ContainsIgnoreCase(texName, "Dragonianlike/Addon") || ContainsIgnoreCase(path, "Dragonianlike/Addon")
                    || ContainsIgnoreCase(texName, "Collar") || ContainsIgnoreCase(path, "Collar")
                    || ContainsIgnoreCase(texName, "Apparel/") || ContainsIgnoreCase(path, "Apparel/")
                    || ContainsIgnoreCase(texName, "Child") || ContainsIgnoreCase(path, "Child")
                    || ContainsIgnoreCase(texName, "Baby") || ContainsIgnoreCase(path, "Baby")
                    || ContainsIgnoreCase(texName, "Dessicated") || ContainsIgnoreCase(path, "Dessicated")
                    || ContainsIgnoreCase(texName, "Ghoul") || ContainsIgnoreCase(path, "Ghoul")
                    || ContainsIgnoreCase(texName, "Head") || ContainsIgnoreCase(path, "Head")
                    || ContainsIgnoreCase(path, "Ear") || ContainsIgnoreCase(path, "Tail") || ContainsIgnoreCase(path, "Wing"))
                {
                    return false;
                }

                // Allow genuine torso skin/tattoo/glow/body-accessory BodyAddons (e.g. Miho Tanned/Voidborn, Moyo GlowFemale, Mugirl BodyAccessory, Mincho Body)
                if (ContainsIgnoreCase(path, "BodyAccessory")
                    || ContainsIgnoreCase(path, "Miho/Body")
                    || ContainsIgnoreCase(path, "Mincho_Body")
                    || ContainsIgnoreCase(path, "Moyo/Body")
                    || ContainsIgnoreCase(texName, "GlowFemale")
                    || (ContainsIgnoreCase(texName, "Naked_") && (ContainsIgnoreCase(path, "Body") || ContainsIgnoreCase(path, "Bodies"))))
                {
                    return true;
                }
            }
            return false;
        }

        private static bool ContainsIgnoreCase(string haystack, string needle)
        {
            return !string.IsNullOrEmpty(haystack) && haystack.IndexOf(needle, StringComparison.OrdinalIgnoreCase) >= 0;
        }

        private static void RestoreVanillaMeshesIfNeeded(PawnRenderTree tree)
        {
            if (tree == null || !EarTailRuntimeRegistry.HasAnyDynamicMeshes)
            {
                return;
            }

            List<PawnGraphicDrawRequest> requests = DrawRequestsRef(tree);
            if (requests == null)
            {
                return;
            }

            for (int i = 0; i < requests.Count; i++)
            {
                PawnGraphicDrawRequest req = requests[i];
                if (req.mesh != null && EarTailRuntimeRegistry.TryGetDynamicMeshMeta(req.mesh, out Vector2 size, out bool flipped))
                {
                    Mesh vanillaPlane = MeshPool.GridPlane(size, flipped);
                    requests[i] = new PawnGraphicDrawRequest(req.node, vanillaPlane, req.material)
                    {
                        preDrawnComputedMatrix = req.preDrawnComputedMatrix
                    };
                }
            }
        }

        private static bool TryGetMeshMetaDataSafe(Mesh mesh, out Vector2 size, out bool flipped)
        {
            if (mesh == null)
            {
                size = default;
                flipped = false;
                return false;
            }

            if (EarTailRuntimeRegistry.TryGetDynamicMeshMeta(mesh, out size, out flipped))
            {
                return size.x > 0.01f && size.y > 0.01f;
            }

            if (MeshMetaFastCache.TryGetValue(mesh, out var cachedMeta))
            {
                size = cachedMeta.size;
                flipped = cachedMeta.flipped;
                return size.x > 0.01f && size.y > 0.01f;
            }

            if (cachedMeshMetaDict == null && MeshPoolPlanesField != null)
            {
                cachedMeshMetaDict = MeshPoolPlanesField.GetValue(null) as Dictionary<Mesh, MeshPool.MeshMetaData>;
            }

            if (cachedMeshMetaDict != null && cachedMeshMetaDict.TryGetValue(mesh, out MeshPool.MeshMetaData meta))
            {
                size = meta.size;
                flipped = meta.flipped;
                if (MeshMetaFastCache.Count >= 2048)
                {
                    MeshMetaFastCache.Clear();
                }
                MeshMetaFastCache[mesh] = (size, flipped);
                return size.x > 0.01f && size.y > 0.01f;
            }

            size = default;
            flipped = false;
            return false;
        }

        internal static void ClearTorsoCache()
        {
            TorsoAddonCache.Clear();
            MeshMetaFastCache.Clear();
            NoOpPawnCache.Clear();
        }

        internal static void RemovePawnNoOpCache(Pawn pawn)
        {
            if (pawn != null)
            {
                NoOpPawnCache.Remove(pawn.thingIDNumber);
            }
        }
    }

    [HarmonyPatch]
    public static class HarmonyPatch_EarTailLifecycle
    {
        [HarmonyPatch(typeof(Pawn), nameof(Pawn.Destroy))]
        [HarmonyPostfix]
        public static void Pawn_Destroy_Postfix(Pawn __instance)
        {
            EarTailRuntimeRegistry.Remove(__instance);
            HarmonyPatch_EarTailRenderTree.RemovePawnNoOpCache(__instance);
        }

        [HarmonyPatch(typeof(Game), nameof(Game.FinalizeInit))]
        [HarmonyPostfix]
        public static void Pawn_FinalizeInit_Postfix()
        {
            EarTailRuntimeRegistry.ClearAll();
            AppendageRigCatalog.ClearRuntimeCache();
            RaceChestCatalog.ClearRuntimeCache();
            SaTextureBoundsCatalog.ClearRuntimeCache();
            HarmonyPatch_EarTailRenderTree.ClearTorsoCache();
        }
    }
}
