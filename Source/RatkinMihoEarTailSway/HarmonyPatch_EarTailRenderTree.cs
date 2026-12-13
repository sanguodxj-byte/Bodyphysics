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
        private static readonly Dictionary<Mesh, (Vector2 size, bool flipped, bool isForeignModified)> MeshMetaFastCache =
            new(256, RefEqComparer<Mesh>.Instance);
        private static AppendageKind[] kindScratch = new AppendageKind[64];
        private static int[] customRigScratch = new int[64];
        private static bool[] saBreastScratch = new bool[64];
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
        private static int activePawnsThisFrame;
        private static int activePawnsPrevFrame;

        public static void ClearNoOpCache()
        {
            NoOpPawnCache.Clear();
        }

        private struct SwapRestoreEntry
        {
            public int Index;
            public PawnRenderNode Node;
            public Mesh PreSwapMesh;
            public Mesh ReplacedMesh;
        }

        private sealed class DrawRestoreScope
        {
            public List<PawnGraphicDrawRequest> Requests;
            public SwapRestoreEntry[] Entries = new SwapRestoreEntry[16];
            public int Count;
            public bool InUse;

            public void Record(int index, PawnRenderNode node, Mesh preSwapMesh, Mesh replacedMesh)
            {
                if (Count >= Entries.Length)
                {
                    Array.Resize(ref Entries, Entries.Length * 2);
                }
                Entries[Count++] = new SwapRestoreEntry
                {
                    Index = index,
                    Node = node,
                    PreSwapMesh = preSwapMesh,
                    ReplacedMesh = replacedMesh
                };
            }
        }

        private static readonly DrawRestoreScope[] RestoreScopePool = new DrawRestoreScope[4];
        private static int restorePoolDepth;

        private static DrawRestoreScope AcquireRestoreScope(List<PawnGraphicDrawRequest> requests)
        {
            int idx = restorePoolDepth++;
            DrawRestoreScope scope;
            if (idx < RestoreScopePool.Length)
            {
                scope = RestoreScopePool[idx] ??= new DrawRestoreScope();
            }
            else
            {
                scope = new DrawRestoreScope();
            }
            scope.Requests = requests;
            scope.Count = 0;
            scope.InUse = true;
            return scope;
        }

        private static void ReleaseAndRestoreScope(DrawRestoreScope scope)
        {
            if (scope == null || !scope.InUse)
            {
                return;
            }

            List<PawnGraphicDrawRequest> requests = scope.Requests;
            if (requests != null)
            {
                int reqCount = requests.Count;
                for (int i = 0; i < scope.Count; i++)
                {
                    ref readonly SwapRestoreEntry e = ref scope.Entries[i];
                    if (e.Index >= 0 && e.Index < reqCount)
                    {
                        PawnGraphicDrawRequest cur = requests[e.Index];
                        if (ReferenceEquals(cur.node, e.Node) && ReferenceEquals(cur.mesh, e.ReplacedMesh))
                        {
                            requests[e.Index] = new PawnGraphicDrawRequest(cur.node, e.PreSwapMesh, cur.material)
                            {
                                preDrawnComputedMatrix = cur.preDrawnComputedMatrix
                            };
                        }
                    }
                }
            }

            scope.Count = 0;
            scope.Requests = null;
            scope.InUse = false;
            if (restorePoolDepth > 0)
            {
                restorePoolDepth--;
            }
        }

        [HarmonyPatch(typeof(PawnRenderTree), nameof(PawnRenderTree.Draw))]
        [HarmonyPrefix]
        [HarmonyPriority(Priority.Last)]
        [HarmonyAfter("local.labormotion")]
        public static void Draw_Prefix(PawnRenderTree __instance, PawnDrawParms parms, out object __state)
        {
            __state = null;
            if (!PerfBenchProbe.Collecting)
            {
                __state = DrawPrefixCore(__instance, parms);
                return;
            }

            long a0 = GC.GetAllocatedBytesForCurrentThread();
            long t0 = System.Diagnostics.Stopwatch.GetTimestamp();
            __state = DrawPrefixCore(__instance, parms);
            long t1 = System.Diagnostics.Stopwatch.GetTimestamp();
            long a1 = GC.GetAllocatedBytesForCurrentThread();
            PerfBenchProbe.RecordCall(t1 - t0, a1 - a0);
        }

        [HarmonyPatch(typeof(PawnRenderTree), nameof(PawnRenderTree.Draw))]
        [HarmonyFinalizer]
        [HarmonyPriority(Priority.First)]
        public static Exception Draw_Finalizer(Exception __exception, object __state)
        {
            if (__state is DrawRestoreScope scope)
            {
                ReleaseAndRestoreScope(scope);
            }
            return __exception;
        }

        private static DrawRestoreScope DrawPrefixCore(PawnRenderTree __instance, PawnDrawParms parms)
        {
            if (!UnityData.IsInMainThread)
            {
                return null;
            }

            EarTailSwaySettings settings = EarTailSwayMod.Settings;
            if (settings == null || !settings.enabled || settings.globalAmplitude <= 0.001f)
            {
                RestoreVanillaMeshesIfNeeded(__instance);
                return null;
            }

            Pawn pawn = __instance?.pawn;
            if (!AppendageRigCatalog.IsSupportedPawn(pawn, parms))
            {
                return null;
            }

            bool isVanillaHuman = pawn.def == ThingDefOf.Human;
            ResolvedPawnPhysicsMultipliers pawnMults = settings.ResolveMultipliersForPawn(pawn);
            if (!isVanillaHuman && !pawnMults.Enabled)
            {
                RestoreVanillaMeshesIfNeeded(__instance);
                return null;
            }

            int frame = Time.frameCount;
            if (frame != cachedFrameId)
            {
                cachedFrameId = frame;
                activePawnsPrevFrame = activePawnsThisFrame;
                activePawnsThisFrame = 0;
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

                    // Crowd-aware adaptive LOD: smoothly throttle dense raids/crowds while keeping exact dt physics
                    if (cachedLodStep > 0)
                    {
                        if (activePawnsPrevFrame >= 80 && cachedLodStep < 3)
                        {
                            cachedLodStep = 3;
                        }
                        else if (activePawnsPrevFrame >= 40 && cachedLodStep < 2)
                        {
                            cachedLodStep = 2;
                        }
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
                    return null;
                }
                if (cachedHasViewRect && !cachedExpandedViewRect.Contains(pawn.Position))
                {
                    return null;
                }
            }

            // Very high strategic camera altitude (Height >= 64): skip all solvers & restore static meshes cleanly
            if (!parms.Portrait && settings.distantViewPerformanceMode && cachedLodStep == 0)
            {
                RestoreVanillaMeshesIfNeeded(__instance);
                return null;
            }

            List<PawnGraphicDrawRequest> requests = __instance != null ? DrawRequestsRef(__instance) : null;
            if (requests == null || requests.Count == 0)
            {
                return null;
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
                    return null;
                }
            }

            bool laborMotionActive = LaborMotionBridge.IsAvailable;
            LaborMotionPoseInfo lmPose = default;
            if (laborMotionActive)
            {
                LaborMotionBridge.TryGetActivePose(pawn, out lmPose);
            }

            if (isPaused && matchedExisting && !laborMotionActive)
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
                    return null;
                }
            }

            PawnEarTailRuntime.FacingLayoutCache facingLayout = null;
            bool usedFastLayout = matchedExisting && existingRt.TryGetMatchedFacingLayout(parms.facing, parms.Portrait, requests, out facingLayout);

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
                if (PerfBenchProbe.Collecting) PerfBenchProbe.FastLayoutHits++;
                runtime = existingRt;
                bodyReqIdx = facingLayout.BodyReqIdx;
                bodyMatrix = bodyReqIdx >= 0
                    ? requests[bodyReqIdx].preDrawnComputedMatrix
                    : Matrix4x4.TRS(pawn.DrawPos, Quaternion.identity, Vector3.one);
                bodyMeshSize = facingLayout.BodyMeshSize;
                hasAnyAppendage = facingLayout.HasAnyAppendage;
                hasSaBreasts = facingLayout.HasSaBreasts;
                saCupSeverity = facingLayout.SaCupSeverity;
                hasResolvedChestProfile = facingLayout.HasResolvedChestProfile;
                chestProfile = facingLayout.ChestProfile;
            }
            else
            {
                if (PerfBenchProbe.Collecting) PerfBenchProbe.FastLayoutMisses++;
                if (kindScratch.Length < reqCount)
                {
                    int nextLen = Mathf.NextPowerOfTwo(reqCount);
                    kindScratch = new AppendageKind[nextLen];
                    customRigScratch = new int[nextLen];
                    saBreastScratch = new bool[nextLen];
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
                    bool isSa = saAvailable
                        && req.node != null
                        && req.material != null
                        && SizedApparelBridge.TryClassifyBreastNode(req.node, out sev, out _, out _);
                    saBreastScratch[i] = isSa;
                    if (isSa)
                    {
                        hasSaBreasts = true;
                        if (sev > saCupSeverity)
                        {
                            saCupSeverity = sev;
                        }
                        kindScratch[i] = AppendageKind.None;
                        customRigScratch[i] = 0;
                        continue;
                    }

                    int customRigId = 0;
                    AppendageKind kind = AppendageKind.None;
                    if (req.node != null && req.material != null)
                    {
                        if (BodySoftPhysics.AppendagePatchRegistry.HasAnyPatches
                            && BodySoftPhysics.AppendagePatchRegistry.TryMatchNode(pawn, req.node, req.material, out int matchedRigId, out bool patchDisabled))
                        {
                            if (!patchDisabled && matchedRigId > 0)
                            {
                                kind = AppendageKind.CustomXmlAppendage;
                                customRigId = matchedRigId;
                            }
                        }
                        else
                        {
                            kind = AppendageRigCatalog.ClassifyNode(req.node, req.material);
                        }
                    }
                    kindScratch[i] = kind;
                    customRigScratch[i] = customRigId;
                    if (kind != AppendageKind.None)
                    {
                        hasAnyAppendage = true;
                    }
                }

                hasResolvedChestProfile = bodyReqIdx >= 0
                                          && RaceChestCatalog.TryResolveProfile(pawn, out chestProfile)
                                          && TryGetMeshMetaDataSafe(__instance, bodyReqIdx, requests[bodyReqIdx].mesh, out bodyMeshSize, out _);

                if (hasSaBreasts && bodyReqIdx >= 0)
                {
                    if (bodyMeshSize.x <= 0.01f)
                    {
                        TryGetMeshMetaDataSafe(__instance, bodyReqIdx, requests[bodyReqIdx].mesh, out bodyMeshSize, out _);
                    }
                    if (bodyMeshSize.x > 0.01f)
                    {
                        bool bakedTail = hasResolvedChestProfile && chestProfile.HasBakedSideTail;
                        hasResolvedChestProfile = RaceChestCatalog.TryResolveSaProfile(pawn, saCupSeverity, bakedTail, out chestProfile);
                    }
                }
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
            if (!usedFastLayout && applyChestNodePass)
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
                    for (int di = 0; di < facingLayout.DeformIndexCount; di++)
                    {
                        int idx = facingLayout.DeformIndices[di];
                        PawnGraphicDrawRequest req = requests[idx];
                        if (req.mesh != null && EarTailRuntimeRegistry.HasAnyDynamicMeshes
                            && EarTailRuntimeRegistry.TryGetDynamicMeshMeta(req.mesh, out Vector2 dynSize, out bool dynFlipped, out Mesh restoreMesh))
                        {
                            requests[idx] = new PawnGraphicDrawRequest(req.node, ResolveRestoreMesh(dynSize, dynFlipped, restoreMesh), req.material)
                            {
                                preDrawnComputedMatrix = req.preDrawnComputedMatrix
                            };
                        }
                    }
                }
                return null;
            }

            if (runtime == null)
            {
                NoOpPawnCache.Remove(pawn.thingIDNumber);
                runtime = EarTailRuntimeRegistry.GetOrCreate(pawn, frame);
            }
            activePawnsThisFrame++;
            if (PerfBenchProbe.Collecting)
            {
                PerfBenchProbe.ActivePawnPasses++;
            }

            if (!usedFastLayout)
            {
                facingLayout = runtime.GetOrCreateFacingLayout(parms.facing, parms.Portrait);
                if (facingLayout.Slots.Length < reqCount)
                {
                    facingLayout.Slots = new PawnEarTailRuntime.CachedRequestSlot[Mathf.NextPowerOfTwo(reqCount)];
                }
                if (facingLayout.DeformIndices.Length < reqCount)
                {
                    facingLayout.DeformIndices = new int[Mathf.NextPowerOfTwo(reqCount)];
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

                    ref PawnEarTailRuntime.CachedRequestSlot slot = ref facingLayout.Slots[i];
                    slot.Node = req.node;
                    slot.Material = req.material;
                    slot.Kind = kind;
                    slot.IsBody = isBody;
                    slot.IsTorso = isTorso;
                    slot.IsSaBreast = isSaBreast;
                    slot.NormalRing = null;
                    slot.FlippedRing = null;
                    slot.ChestRing = null;
                    slot.SourceMesh = (req.mesh != null && EarTailRuntimeRegistry.HasAnyDynamicMeshes
                        && EarTailRuntimeRegistry.TryGetDynamicMeshMeta(req.mesh, out Vector2 dynSz, out bool dynFl, out Mesh dynRestore))
                        ? ResolveRestoreMesh(dynSz, dynFl, dynRestore)
                        : req.mesh;
                    slot.CrossFitSourceMesh = null;
                    slot.CrossFitMeshId = 0;
                    slot.AlignWithHead = false;

                    if (kind != AppendageKind.None)
                    {
                        if (TryGetMeshMetaDataSafe(__instance, i, req.mesh, out Vector2 sz, out bool fl))
                        {
                            slot.Size = sz;
                            slot.Flipped = fl;
                            slot.AlignWithHead = HarBridge.GetNodeAlignWithHead(req.node);
                            slot.NormalRing = runtime.GetOrCreateAppendageRing(kind, parms.facing, sz, fl, customRigScratch[i]);
                            facingLayout.DeformIndices[deformCnt++] = i;
                        }
                    }
                    else if (isSaBreast || isTorso)
                    {
                        if (TryGetMeshMetaDataSafe(__instance, i, req.mesh, out Vector2 sz, out bool fl, out Mesh cfSourceMesh, out int cfMeshId))
                        {
                            slot.Size = sz;
                            slot.Flipped = fl;
                            slot.CrossFitSourceMesh = cfSourceMesh;
                            slot.CrossFitMeshId = cfMeshId;
                            anyTorso = true;
                            if (applyChestNodePass && sz.x > 0.01f && sz.y > 0.01f)
                            {
                                Vector2 bodyUvOffset = Vector2.zero;
                                Vector2 bodyUvScale = Vector2.one;
                                bool validSpan = true;
                                if (i != bodyReqIdx)
                                {
                                    Matrix4x4 rel = bodyInvMatrix * req.preDrawnComputedMatrix;
                                    float relScaleX = Mathf.Sqrt(rel.m00 * rel.m00 + rel.m20 * rel.m20);
                                    float relScaleZ = Mathf.Sqrt(rel.m02 * rel.m02 + rel.m22 * rel.m22);
                                    if (laborMotionActive && lmPose.Active
                                        && (Mathf.Abs(lmPose.Squash) > 0.005f || Mathf.Abs(lmPose.Torso) > 0.005f)
                                        && LaborMotionBridge.IsProtectedNode(req.node))
                                    {
                                        // AttachmentProtection strips LaborMotion's squash/torso scale from foreign nodes (HAR BodyAddon / SA);
                                        // cancel LaborMotion's transient body squash/torso scale so FacingLayout keeps the true relative scale.
                                        float effSquash = parms.facing.IsHorizontal ? lmPose.Squash : lmPose.Squash * 0.55f;
                                        float lmSx = Mathf.Clamp(1f + effSquash * 0.35f, 0.70f, 1.35f);
                                        float lmSz = Mathf.Clamp((1f - effSquash) * (1f + lmPose.Torso), 0.70f, 1.35f);
                                        relScaleX *= lmSx;
                                        relScaleZ *= lmSz;
                                    }
                                    float spanX = sz.x * relScaleX;
                                    float spanZ = sz.y * relScaleZ;
                                    if (spanX < 0.20f * bodyMeshSize.x || spanZ < 0.20f * bodyMeshSize.y
                                        || spanX > 2.50f * bodyMeshSize.x || spanZ > 2.50f * bodyMeshSize.y)
                                    {
                                        validSpan = false;
                                    }
                                    else
                                    {
                                        bodyUvScale = new Vector2(spanX / bodyMeshSize.x, spanZ / bodyMeshSize.y);
                                        bodyUvOffset = new Vector2(rel.m03 / bodyMeshSize.x, rel.m23 / bodyMeshSize.y);
                                    }
                                }
                                if (validSpan)
                                {
                                    slot.ChestRing = BuildChestRingForSlot(
                                        runtime, chestProfile.Band, parms.facing, sz, fl, bodyUvOffset, bodyUvScale, cfSourceMesh);
                                }
                            }
                            facingLayout.DeformIndices[deformCnt++] = i;
                        }
                    }
                }

                facingLayout.SlotCount = reqCount;
                facingLayout.DeformIndexCount = deformCnt;
                facingLayout.BodyReqIdx = bodyReqIdx;
                facingLayout.BodyMeshSize = bodyMeshSize;
                facingLayout.HasAnyAppendage = hasAnyAppendage;
                facingLayout.HasSaBreasts = hasSaBreasts;
                facingLayout.SaCupSeverity = saCupSeverity;
                facingLayout.HasAnyTorso = anyTorso;
                facingLayout.HasResolvedChestProfile = hasResolvedChestProfile;
                facingLayout.ChestProfile = chestProfile;
                facingLayout.Valid = true;
            }

            bool isCalibLiveAnim = parms.Portrait && Dialog_BodyPhysicsCalibrator.IsLivePreviewAnimating(pawn);
            if (isCalibLiveAnim)
            {
                isPaused = false;
            }

            int lodStep = (!parms.Portrait && settings.distantViewPerformanceMode && cachedLodStep > 1)
                ? cachedLodStep
                : 1;
            bool shouldStepThisFrame = isCalibLiveAnim || isPaused || lodStep <= 1 || (((frame + runtime.PawnId) % lodStep) == 0);
            float effectiveDt = isCalibLiveAnim
                ? Mathf.Clamp(Time.unscaledDeltaTime, 0.008f, 0.033f)
                : Time.deltaTime * lodStep;

            if (shouldStepThisFrame)
            {
                Vector3 groundWorldPos = pawn.Drawer?.tweener != null
                    ? pawn.Drawer.tweener.TweenedPos
                    : new Vector3(bodyMatrix.m03, 0f, bodyMatrix.m23);
                groundWorldPos.y = 0f;
                float animOffsetX = bodyMatrix.m03 - groundWorldPos.x;
                float realBodyBobZ = bodyMatrix.m23 - groundWorldPos.z;
                float bodyWorldAngleDeg = Mathf.Atan2(-bodyMatrix.m20, bodyMatrix.m00) * Mathf.Rad2Deg;
                float bodyScaleZ = Mathf.Sqrt(bodyMatrix.m02 * bodyMatrix.m02 + bodyMatrix.m22 * bodyMatrix.m22);

                if (isCalibLiveAnim)
                {
                    float simT = Time.realtimeSinceStartup;
                    float simBob = Mathf.Sin(simT * 7.5f) * 0.048f;
                    float simSwayX = Mathf.Sin(simT * 3.75f) * 0.036f;
                    groundWorldPos.x += simSwayX;
                    realBodyBobZ += simBob;
                    bodyMatrix.m23 += simBob;
                    bodyWorldAngleDeg += Mathf.Sin(simT * 3.75f) * 4.5f;
                }

                if ((hasAnyAppendage || (hasResolvedChestProfile && chestProfile.HasBakedSideTail)) && (runtime.LastSimulatedFrame != frame || isCalibLiveAnim))
                {
                    runtime.LastSimulatedFrame = frame;
                    runtime.Solver.StepOnMainThread(pawn, groundWorldPos, realBodyBobZ, bodyWorldAngleDeg, parms.facing, effectiveDt, settings, animOffsetX);
                }

                if (chestPhysicsActive)
                {
                    if (runtime.LastChestSimulatedFrame != frame || isCalibLiveAnim)
                    {
                        runtime.LastChestSimulatedFrame = frame;
                        runtime.ChestSolver.StepOnMainThread(
                            pawn, in chestProfile, groundWorldPos, bodyMatrix, parms.facing, effectiveDt, settings, in pawnMults,
                            new Vector2(animOffsetX, realBodyBobZ), bodyWorldAngleDeg, bodyScaleZ);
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
            DrawRestoreScope restoreScope = laborMotionActive ? AcquireRestoreScope(requests) : null;

            for (int di = 0; di < facingLayout.DeformIndexCount; di++)
            {
                int i = facingLayout.DeformIndices[di];
                PawnGraphicDrawRequest req = requests[i];
                if (req.mesh == null || req.material == null || req.node == null)
                {
                    continue;
                }

                ref PawnEarTailRuntime.CachedRequestSlot slot = ref facingLayout.Slots[i];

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

                    ResolvedPawnPhysicsMultipliers nodeMults = (isVanillaHuman || req.node.gene != null || req.node.hediff != null)
                        ? settings.ResolveMultipliersForPawn(pawn, slot.Kind, req.node)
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
                            restoreScope?.Record(i, req.node, req.mesh, deformed);
                            requests[i] = new PawnGraphicDrawRequest(req.node, deformed, req.material)
                            {
                                preDrawnComputedMatrix = req.preDrawnComputedMatrix
                            };
                        }
                    }
                    continue;
                }

                // 2. Proportioned Adult Female Soft-Body Chest Deformation (or instant vanilla/CrossFit mesh restore when globally disabled!)
                if (!applyChestNodePass)
                {
                    if (EarTailRuntimeRegistry.HasAnyDynamicMeshes
                        && EarTailRuntimeRegistry.TryGetDynamicMeshMeta(req.mesh, out Vector2 dynSize, out bool dynFlipped, out Mesh restoreMesh))
                    {
                        Mesh restoredPlane = ResolveRestoreMesh(dynSize, dynFlipped, restoreMesh);
                        if (isPaused)
                        {
                            runtime.SetPausedSnapshotMesh(i, restoredPlane);
                        }
                        requests[i] = new PawnGraphicDrawRequest(req.node, restoredPlane, req.material)
                        {
                            preDrawnComputedMatrix = req.preDrawnComputedMatrix
                        };
                    }
                    continue;
                }

                if (slot.IsTorso || slot.IsSaBreast)
                {
                    bool shouldDeformThisTorsoNode = chestPhysicsActive || (applyDragonianBakedTailOnly && slot.IsBody);
                    if (!shouldDeformThisTorsoNode)
                    {
                        if (EarTailRuntimeRegistry.HasAnyDynamicMeshes
                            && EarTailRuntimeRegistry.TryGetDynamicMeshMeta(req.mesh, out Vector2 dynSize, out bool dynFlipped, out Mesh restoreMesh))
                        {
                            Mesh restoredPlane = ResolveRestoreMesh(dynSize, dynFlipped, restoreMesh);
                            if (isPaused)
                            {
                                runtime.SetPausedSnapshotMesh(i, restoredPlane);
                            }
                            requests[i] = new PawnGraphicDrawRequest(req.node, restoredPlane, req.material)
                            {
                                preDrawnComputedMatrix = req.preDrawnComputedMatrix
                            };
                        }
                        continue;
                    }

                    PawnEarTailRuntime.MihoChestSlotRing chestRing = slot.ChestRing;
                    if (chestRing == null && slot.Size.x > 0.01f && slot.Size.y > 0.01f)
                    {
                        if (bodyInvMatrix == Matrix4x4.identity && i != bodyReqIdx)
                        {
                            bodyInvMatrix = bodyMatrix.inverse;
                        }
                        Vector2 bodyUvOffset = Vector2.zero;
                        Vector2 bodyUvScale = Vector2.one;
                        bool validSpan = true;
                        if (i != bodyReqIdx)
                        {
                            Matrix4x4 rel = bodyInvMatrix * req.preDrawnComputedMatrix;
                            float relScaleX = Mathf.Sqrt(rel.m00 * rel.m00 + rel.m20 * rel.m20);
                            float relScaleZ = Mathf.Sqrt(rel.m02 * rel.m02 + rel.m22 * rel.m22);
                            float spanX = slot.Size.x * relScaleX;
                            float spanZ = slot.Size.y * relScaleZ;
                            if (spanX < 0.20f * bodyMeshSize.x || spanZ < 0.20f * bodyMeshSize.y
                                || spanX > 2.50f * bodyMeshSize.x || spanZ > 2.50f * bodyMeshSize.y)
                            {
                                validSpan = false;
                            }
                            else
                            {
                                bodyUvScale = new Vector2(spanX / bodyMeshSize.x, spanZ / bodyMeshSize.y);
                                bodyUvOffset = new Vector2(rel.m03 / bodyMeshSize.x, rel.m23 / bodyMeshSize.y);
                            }
                        }
                        if (validSpan)
                        {
                            chestRing = BuildChestRingForSlot(
                                runtime, chestProfile.Band, parms.facing, slot.Size, slot.Flipped, bodyUvOffset, bodyUvScale, slot.CrossFitSourceMesh);
                            slot.ChestRing = chestRing;
                        }
                    }

                    if (chestRing != null)
                    {
                        float nodeTailMult = slot.IsBody ? pawnMults.TailMult : 0f;
                        Mesh deformedChest = runtime.EvaluateCachedChestRingMesh(
                            chestRing, parms.facing, frame, nodeTailMult, allowDeform);
                        if (deformedChest != null)
                        {
                            if (isPaused)
                            {
                                runtime.SetPausedSnapshotMesh(i, deformedChest);
                            }
                            if (!ReferenceEquals(deformedChest, req.mesh))
                            {
                                restoreScope?.Record(i, req.node, req.mesh, deformedChest);
                                requests[i] = new PawnGraphicDrawRequest(req.node, deformedChest, req.material)
                                {
                                    preDrawnComputedMatrix = req.preDrawnComputedMatrix
                                };
                            }
                        }
                    }
                }
            }

            if (restoreScope != null && restoreScope.Count == 0)
            {
                ReleaseAndRestoreScope(restoreScope);
                return null;
            }
            return restoreScope;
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

            // Include SA0 lower-body/genital/belly/pubic-hair & SA0 apparel overlays in the unified body/chest mesh
            // surface so they share identical BackLift Y depth with PawnRenderNode_Body and never get Z-occluded.
            if (SizedApparelBridge.IsSaBodyPartNode(node))
            {
                return true;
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

        private static PawnEarTailRuntime.MihoChestSlotRing BuildChestRingForSlot(
            PawnEarTailRuntime runtime,
            ChestBand band,
            Rot4 facing,
            Vector2 size,
            bool flipped,
            Vector2 bodyUvOffset,
            Vector2 bodyUvScale,
            Mesh crossFitSourceMesh)
        {
            if (crossFitSourceMesh != null
                && CrossFitBridge.TryGetDeformedMeshInfo(
                    crossFitSourceMesh,
                    out int cfMeshId,
                    out _,
                    out _,
                    out Vector3[] cfVerts,
                    out Vector2[] cfUvs,
                    out int[] cfTris)
                && cfVerts != null
                && cfUvs != null
                && cfTris != null)
            {
                return runtime.GetOrCreateCrossFitChestRing(
                    band, facing, size, flipped, bodyUvOffset, bodyUvScale,
                    crossFitSourceMesh, cfMeshId, cfVerts, cfUvs, cfTris);
            }

            return runtime.GetOrCreateChestRing(
                band, facing, size, flipped, bodyUvOffset, bodyUvScale);
        }

        internal static void RestoreVanillaMeshesIfNeeded(PawnRenderTree tree)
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
                if (req.mesh != null && EarTailRuntimeRegistry.TryGetDynamicMeshMeta(req.mesh, out Vector2 size, out bool flipped, out Mesh restoreMesh))
                {
                    Mesh restoredPlane = ResolveRestoreMesh(size, flipped, restoreMesh);
                    requests[i] = new PawnGraphicDrawRequest(req.node, restoredPlane, req.material)
                    {
                        preDrawnComputedMatrix = req.preDrawnComputedMatrix
                    };
                }
            }
        }

        private static Mesh ResolveRestoreMesh(Vector2 size, bool flipped, Mesh restoreMesh)
        {
            return restoreMesh != null ? restoreMesh : GetVanillaPlaneMesh(size, flipped);
        }

        private static Mesh GetVanillaPlaneMesh(Vector2 size, bool flipped)
        {
            return MeshPool.GetMeshSetForSize(size).MeshAt(flipped ? Rot4.West : Rot4.South);
        }

        private static bool TryGetMeshMetaDataSafe(PawnRenderTree tree, int reqIndex, Mesh mesh, out Vector2 size, out bool flipped)
        {
            return TryGetMeshMetaDataSafe(tree, reqIndex, mesh, out size, out flipped, out _, out _);
        }

        private static bool TryGetMeshMetaDataSafe(
            PawnRenderTree tree,
            int reqIndex,
            Mesh mesh,
            out Vector2 size,
            out bool flipped,
            out Mesh crossFitSourceMesh,
            out int crossFitMeshId)
        {
            Mesh candidate = mesh;
            if (candidate != null && LaborMotionBridge.IsAvailable
                && LaborMotionBridge.TryGetSwappedOriginalMesh(tree, reqIndex, candidate, out Mesh origMesh)
                && origMesh != null)
            {
                candidate = origMesh;
            }

            if (TryGetMeshMetaDataSafe(candidate, out size, out flipped, out crossFitSourceMesh, out crossFitMeshId))
            {
                return true;
            }

            if (candidate != null && LaborMotionBridge.IsLaborMotionShoulderMesh(candidate))
            {
                Bounds b = candidate.bounds;
                if (b.size.x > 0.01f && b.size.z > 0.01f)
                {
                    size = new Vector2(b.size.x, b.size.z);
                    flipped = false;
                    crossFitSourceMesh = null;
                    crossFitMeshId = 0;
                    return true;
                }
            }

            crossFitSourceMesh = null;
            crossFitMeshId = 0;
            return false;
        }

        private static bool TryGetMeshMetaDataSafe(
            Mesh mesh,
            out Vector2 size,
            out bool flipped,
            out Mesh crossFitSourceMesh,
            out int crossFitMeshId)
        {
            crossFitSourceMesh = null;
            crossFitMeshId = 0;

            if (mesh == null)
            {
                size = default;
                flipped = false;
                return false;
            }

            if (EarTailRuntimeRegistry.TryGetDynamicMeshMeta(mesh, out size, out flipped, out Mesh dynRestoreMesh))
            {
                if (dynRestoreMesh != null)
                {
                    crossFitSourceMesh = dynRestoreMesh;
                    EarTailRuntimeRegistry.TryGetDynamicMeshCrossFitId(mesh, out crossFitMeshId);
                }
                return size.x > 0.01f && size.y > 0.01f;
            }

            if (CrossFitBridge.IsAvailable
                && CrossFitBridge.TryGetDeformedMeshInfo(mesh, out int cfId, out size, out flipped, out _, out _, out _))
            {
                crossFitSourceMesh = mesh;
                crossFitMeshId = cfId;
                return size.x > 0.01f && size.y > 0.01f;
            }

            if (MeshMetaFastCache.TryGetValue(mesh, out var cachedMeta))
            {
                if (cachedMeta.isForeignModified)
                {
                    size = default;
                    flipped = false;
                    return false;
                }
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
                Bounds b = mesh.bounds;
                // RimWorld's GraphicMeshSet creates NewPlaneMesh(..., backLift: true), where
                // y spans [0, 0.0018292684f] (and twist spans [0, 0.0009146342f]).
                // In all untouched NewPlaneMesh planes, min.y == 0 and max.y <= 0.00183f,
                // while center.x/z == 0 and size.x/z == meta.size.x/y.
                // Universal Apparel Tweaker mutates vertices in-place (scale/rotate/offset/layerOffset),
                // shifting center.x/z, size.x/z, or min.y (layerOffset shifts all 4 vertices' Y).
                bool isForeignModified =
                    Mathf.Abs(b.center.x) > 0.001f
                    || Mathf.Abs(b.center.z) > 0.001f
                    || Mathf.Abs(b.size.x - meta.size.x) > 0.002f
                    || Mathf.Abs(b.size.z - meta.size.y) > 0.002f
                    || Mathf.Abs(b.min.y) > 0.0001f
                    || b.max.y > 0.0020f;
                if (MeshMetaFastCache.Count >= 2048)
                {
                    MeshMetaFastCache.Clear();
                }
                MeshMetaFastCache[mesh] = (meta.size, meta.flipped, isForeignModified);
                if (isForeignModified)
                {
                    size = default;
                    flipped = false;
                    return false;
                }
                size = meta.size;
                flipped = meta.flipped;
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
            HarmonyPatch_EarTailRenderTree.ClearTorsoCache();
        }
    }
}
