using System;
using System.Collections.Generic;
using UnityEngine;
using Verse;

namespace RatkinMihoEarTailSway
{
    public readonly struct ChestEnvelopeSpec
    {
        public readonly float SouthVBot;
        public readonly float SouthVCenter;
        public readonly float SouthVTop;
        public readonly float SouthUOuter;
        public readonly float SouthUCenter;
        public readonly float SouthUInner;
        public readonly float SideWallU;
        public readonly float SideTipU;
        public readonly float SideVBot;
        public readonly float SideUnderbustDrop;
        public readonly float SideVTop;
        public readonly float SideBellyPush;
        public readonly float PivotSouthU;
        public readonly float PivotSouthV;
        public readonly float PivotSideU;
        public readonly float PivotSideV;
        public readonly bool HasNorthSilhouette;
        public readonly bool HasBakedSideTail;

        public ChestEnvelopeSpec(
            float southVBot, float southVCenter, float southVTop,
            float southUOuter, float southUCenter, float southUInner,
            float sideWallU, float sideTipU, float sideVBot, float sideUnderbustDrop, float sideVTop,
            float pivotSouthU, float pivotSouthV, float pivotSideU, float pivotSideV,
            float sideBellyPush = 0.044f,
            bool hasNorthSilhouette = false,
            bool hasBakedSideTail = false)
        {
            SouthVBot = southVBot;
            SouthVCenter = southVCenter;
            SouthVTop = southVTop;
            SouthUOuter = southUOuter;
            SouthUCenter = southUCenter;
            SouthUInner = southUInner;
            SideWallU = sideWallU;
            SideTipU = sideTipU;
            SideVBot = sideVBot;
            SideUnderbustDrop = sideUnderbustDrop;
            SideVTop = sideVTop;
            SideBellyPush = sideBellyPush;
            PivotSouthU = pivotSouthU;
            PivotSouthV = pivotSouthV;
            PivotSideU = pivotSideU;
            PivotSideV = pivotSideV;
            HasNorthSilhouette = hasNorthSilhouette;
            HasBakedSideTail = hasBakedSideTail;
        }
    }

    public readonly struct MihoBreastVertex
    {
        public readonly int VertexIndex;
        public readonly Vector3 BindPosition;
        public readonly float ScreenU;
        public readonly float TexU;
        public readonly float TexV;
        public readonly float WeightLeftRoot;
        public readonly float WeightLeftTip;
        public readonly float WeightRightRoot;
        public readonly float WeightRightTip;
        public readonly float CleavageGuard;
        public readonly float BakedTailWeight;

        public MihoBreastVertex(
            int vertexIndex,
            Vector3 bindPosition,
            float screenU,
            float texU,
            float texV,
            float wLR,
            float wLT,
            float wRR,
            float wRT,
            float cleavageGuard,
            float bakedTailWeight = 0f)
        {
            VertexIndex = vertexIndex;
            BindPosition = bindPosition;
            ScreenU = screenU;
            TexU = texU;
            TexV = texV;
            WeightLeftRoot = wLR;
            WeightLeftTip = wLT;
            WeightRightRoot = wRR;
            WeightRightTip = wRT;
            CleavageGuard = cleavageGuard;
            BakedTailWeight = bakedTailWeight;
        }
    }

    public readonly record struct MihoChestTopologyKey(
        ChestBand Band,
        int FacingInt,
        int WidthMilli,
        int HeightMilli,
        bool Flipped,
        int OffXMilli,
        int OffYMilli,
        int ScaleXMilli,
        int ScaleYMilli,
        int CrossFitMeshId = 0)
    {
        public static MihoChestTopologyKey Create(
            ChestBand band,
            Rot4 facing,
            Vector2 size,
            bool flipped,
            Vector2 bodyUvOffset,
            Vector2 bodyUvScale,
            int crossFitMeshId = 0)
        {
            return new MihoChestTopologyKey(
                band,
                facing.AsInt,
                Mathf.RoundToInt(size.x * 200f),
                Mathf.RoundToInt(size.y * 200f),
                flipped,
                Mathf.RoundToInt(bodyUvOffset.x * 200f),
                Mathf.RoundToInt(bodyUvOffset.y * 200f),
                Mathf.RoundToInt(bodyUvScale.x * 200f),
                Mathf.RoundToInt(bodyUvScale.y * 200f),
                crossFitMeshId);
        }
    }

    /// <summary>
    /// Adaptive 25x21 subdivided 2D skinned chest mesh topology calibrated per race UV envelope
    /// AND dynamically mapped from world-space Apparel/Addon matrices back to PawnRenderNode_Body UV space
    /// so customDrawSize, headOffset, wornGraphicData, and drawData scales/offsets never shift chest physics.
    /// </summary>
    public sealed class MihoBreastTopology
    {
        private const int InnerCols = 23;
        private const int InnerRows = 19;
        private const int TotalCols = InnerCols + 2; // 25
        private const int TotalRows = InnerRows + 2; // 21
        private const float BackLiftTop = 0.0018292684f;
        private const float BackLiftBottomRight = 0.0007317074f;

        private static readonly Dictionary<MihoChestTopologyKey, MihoBreastTopology> Cache = new();
        private static readonly Dictionary<MihoChestTopologyKey, MihoBreastTopology> CrossFitCache = new();
        private static readonly Dictionary<ChestBand, ChestEnvelopeSpec> CustomEnvelopes = new();

        public static void RegisterCustomEnvelope(ChestBand band, ChestEnvelopeSpec spec)
        {
            CustomEnvelopes[band] = spec;
            Cache.Clear();
            CrossFitCache.Clear();
        }

        public static void ClearCustomEnvelopes()
        {
            if (CustomEnvelopes.Count > 0)
            {
                CustomEnvelopes.Clear();
                Cache.Clear();
                CrossFitCache.Clear();
            }
        }

        public static void ClearCrossFitCache()
        {
            CrossFitCache.Clear();
        }

        public readonly MihoChestTopologyKey Key;
        public readonly ChestBand Band;
        public readonly Rot4 Facing;
        public readonly Vector2 Size;
        public readonly bool Flipped;
        public readonly Mesh SourceRestoreMesh;
        public readonly Vector2 BodyUvOffset;
        public readonly Vector2 BodyUvScale;
        public readonly Vector2 EffectiveDispSpan;
        public readonly Mesh BindTemplateMesh;
        public readonly Vector3[] BindVertices;
        public readonly Vector3[] Normals;
        public readonly Vector2[] UVs;
        public readonly int[] Triangles;
        public readonly Vector2 LeftRootPivotLocal;
        public readonly Vector2 RightRootPivotLocal;
        public readonly Vector2 BakedTailPivotLocal;
        public readonly bool HasBakedSideTail;
        public readonly MihoBreastVertex[] ActiveVertices;
        public readonly Waylith.Graphics.Meshes.MeshBounds PaddedEngineBounds;
        public static ChestEnvelopeSpec GetEnvelopeSpec(ChestBand band)
        {
            if (CustomEnvelopes.Count > 0 && CustomEnvelopes.TryGetValue(band, out ChestEnvelopeSpec customSpec))
            {
                return customSpec;
            }

            // Neutral fallback envelope used only if no XML BodyPhysicsPatchDef matched
            return band == ChestBand.DefaultSa
                ? new ChestEnvelopeSpec(
                    southVBot: 0.409f, southVCenter: 0.489f, southVTop: 0.569f,
                    southUOuter: 0.359f, southUCenter: 0.437f, southUInner: 0.500f,
                    sideWallU: 0.491f, sideTipU: 0.697f, sideVBot: 0.423f, sideUnderbustDrop: 0.035f, sideVTop: 0.576f,
                    pivotSouthU: 0.461f, pivotSouthV: 0.524f, pivotSideU: 0.511f, pivotSideV: 0.533f,
                    sideBellyPush: 0.031f)
                : new ChestEnvelopeSpec(
                    southVBot: 0.438f, southVCenter: 0.494f, southVTop: 0.548f,
                    southUOuter: 0.368f, southUCenter: 0.432f, southUInner: 0.496f,
                    sideWallU: 0.496f, sideTipU: 0.700f, sideVBot: 0.448f, sideUnderbustDrop: 0.036f, sideVTop: 0.558f,
                    pivotSouthU: 0.456f, pivotSouthV: 0.522f, pivotSideU: 0.526f, pivotSideV: 0.532f,
                    sideBellyPush: 0.052f);
        }

        private MihoBreastTopology(
            MihoChestTopologyKey key,
            ChestBand band,
            Rot4 facing,
            Vector2 size,
            bool flipped,
            Vector2 bodyUvOffset,
            Vector2 bodyUvScale)
        {
            Key = key;
            Band = band;
            Facing = facing;
            Size = size;
            Flipped = flipped;
            BodyUvOffset = bodyUvOffset;
            BodyUvScale = new Vector2(
                Mathf.Max(0.25f, bodyUvScale.x),
                Mathf.Max(0.25f, bodyUvScale.y));
            EffectiveDispSpan = new Vector2(
                size.x / BodyUvScale.x,
                size.y / BodyUvScale.y);

            ChestEnvelopeSpec spec = GetEnvelopeSpec(band);
            HasBakedSideTail = spec.HasBakedSideTail;
            bool isDragonianSide = spec.HasBakedSideTail && (facing == Rot4.East || facing == Rot4.West);
            bool isDragonianNorth = spec.HasBakedSideTail && facing == Rot4.North;

            // Map active body UV domain back to this node's screenU / v domain so subdivision concentrates right on the chest!
            float bodyUMin = isDragonianSide ? 0.14f : Mathf.Min(spec.SouthUOuter - 0.03f, 0.25f);
            float bodyUMax = Mathf.Max(1f - spec.SouthUOuter + 0.03f, spec.SideTipU + 0.02f);
            float bodyVMin = isDragonianNorth ? 0.03f : (isDragonianSide ? 0.14f : Mathf.Max(0.08f, Mathf.Min(spec.SouthVBot, spec.SideVBot - spec.SideUnderbustDrop) - 0.03f));
            float bodyVMax = Mathf.Min(0.92f, Mathf.Max(spec.SouthVTop, spec.SideVTop) + 0.03f);

            float nodeUMin = Mathf.Clamp(0.5f + (bodyUMin - 0.5f - BodyUvOffset.x) / BodyUvScale.x, 0.04f, 0.48f);
            float nodeUMax = Mathf.Clamp(0.5f + (bodyUMax - 0.5f - BodyUvOffset.x) / BodyUvScale.x, 0.52f, 0.96f);
            float nodeVMin = Mathf.Clamp(0.5f + (bodyVMin - 0.5f - BodyUvOffset.y) / BodyUvScale.y, 0.03f, 0.48f);
            float nodeVMax = Mathf.Clamp(0.5f + (bodyVMax - 0.5f - BodyUvOffset.y) / BodyUvScale.y, 0.52f, 0.96f);

            float[] uGrid = BuildAxisSteps(nodeUMin, nodeUMax, InnerCols);
            float[] vGrid = BuildAxisSteps(nodeVMin, nodeVMax, InnerRows);

            ResolvePivotsBodyScreenUV(in spec, facing, flipped, out Vector2 leftRootBodyScreenUV, out Vector2 rightRootBodyScreenUV);
            Vector2 leftRootNodeUV = BodyToNodeScreenUV(leftRootBodyScreenUV);
            Vector2 rightRootNodeUV = BodyToNodeScreenUV(rightRootBodyScreenUV);
            LeftRootPivotLocal = new Vector2((leftRootNodeUV.x - 0.5f) * size.x, (leftRootNodeUV.y - 0.5f) * size.y);
            RightRootPivotLocal = new Vector2((rightRootNodeUV.x - 0.5f) * size.x, (rightRootNodeUV.y - 0.5f) * size.y);

            float tailRootBodyScreenU = isDragonianNorth ? 0.500f : (flipped ? (1f - 0.442f) : 0.442f);
            Vector2 tailNodeUV = BodyToNodeScreenUV(new Vector2(tailRootBodyScreenU, 0.335f));
            BakedTailPivotLocal = new Vector2((tailNodeUV.x - 0.5f) * size.x, (tailNodeUV.y - 0.5f) * size.y);

            int vertCount = TotalCols * TotalRows;
            BindVertices = new Vector3[vertCount];
            Normals = new Vector3[vertCount];
            UVs = new Vector2[vertCount];
            var activeList = new List<MihoBreastVertex>(480);

            for (int r = 0; r < TotalRows; r++)
            {
                float v = vGrid[r];
                float bodyV = 0.5f + BodyUvOffset.y + (v - 0.5f) * BodyUvScale.y;
                for (int c = 0; c < TotalCols; c++)
                {
                    int idx = r * TotalCols + c;
                    float screenU = uGrid[c];
                    float texU = flipped ? (1f - screenU) : screenU;

                    float bodyScreenU = 0.5f + BodyUvOffset.x + (screenU - 0.5f) * BodyUvScale.x;
                    float bodyTexU = flipped ? (1f - bodyScreenU) : bodyScreenU;

                    float x = (screenU - 0.5f) * size.x;
                    float z = (v - 0.5f) * size.y;
                    // Evaluate exact vanilla NewPlaneMesh(backLift: true) 2-triangle surface in unified Body UV space
                    // so Body, Apparel, SA0 Breasts/Nipples, and SA0 lower-body/genital layers share the exact same Y
                    // without the +0.5-layer upward bulge of bilinear interpolation that occluded low-layer SA0 parts.
                    float y = bodyScreenU <= bodyV
                        ? bodyV * BackLiftTop
                        : bodyV * (BackLiftTop - BackLiftBottomRight) + bodyScreenU * BackLiftBottomRight;

                    var bindPos = new Vector3(x, y, z);
                    BindVertices[idx] = bindPos;
                    UVs[idx] = new Vector2(texU, v);
                    Normals[idx] = Vector3.up;

                    EvaluateWeights(in spec, facing, flipped, bodyTexU, bodyV, out float wLR, out float wLT, out float wRR, out float wRT);
                    float cleavGuard = facing == Rot4.South
                        ? (0.38f + 0.62f * SoftAppendageTopology.SmootherStep(0.002f, 0.024f, Mathf.Abs(bodyTexU - 0.5f)))
                        : 1f;

                    float total = wLR + wLT + wRR + wRT;
                    if (total > 1f)
                    {
                        float inv = 1f / total;
                        wLR *= inv;
                        wLT *= inv;
                        wRR *= inv;
                        wRT *= inv;
                        total = 1f;
                    }

                    float tailW = 0f;
                    if (isDragonianSide && bodyTexU < 0.442f && bodyV < 0.392f)
                    {
                        float sTail = Mathf.Clamp01((0.442f - bodyTexU) / 0.282f);
                        float vGate = 1f - SoftAppendageTopology.SmootherStep(0.355f, 0.388f, bodyV);
                        tailW = SoftAppendageTopology.SmootherStep(0.06f, 0.94f, sTail) * vGate;
                    }
                    else if (isDragonianNorth && bodyV < 0.315f)
                    {
                        float halfWidth = bodyV < 0.145f ? 0.095f : 0.056f;
                        float uDist = Mathf.Abs(bodyTexU - 0.5f);
                        float uGate = 1f - SoftAppendageTopology.SmootherStep(halfWidth * 0.72f, halfWidth, uDist);
                        if (uGate > 0.001f)
                        {
                            float sTail = Mathf.Clamp01((0.315f - bodyV) / 0.265f);
                            tailW = SoftAppendageTopology.SmootherStep(0.05f, 0.92f, sTail) * uGate;
                        }
                    }

                    if (total > 0.00018f || tailW > 0.0002f)
                    {
                        activeList.Add(new MihoBreastVertex(idx, bindPos, screenU, texU, v, wLR, wLT, wRR, wRT, cleavGuard, tailW));
                    }
                }
            }

            ActiveVertices = activeList.ToArray();

            int quadCount = (TotalCols - 1) * (TotalRows - 1);
            Triangles = new int[quadCount * 6];
            int t = 0;
            for (int r = 0; r < TotalRows - 1; r++)
            {
                int row0 = r * TotalCols;
                int row1 = (r + 1) * TotalCols;
                for (int c = 0; c < TotalCols - 1; c++)
                {
                    int v00 = row0 + c;
                    int v10 = row0 + c + 1;
                    int v01 = row1 + c;
                    int v11 = row1 + c + 1;

                    Triangles[t++] = v00;
                    Triangles[t++] = v01;
                    Triangles[t++] = v11;
                    Triangles[t++] = v00;
                    Triangles[t++] = v11;
                    Triangles[t++] = v10;
                }
            }

            float padX = 0.62f * size.x;
            float padZ = 0.62f * size.y;
            PaddedEngineBounds = new Waylith.Graphics.Meshes.MeshBounds(-padX, -0.01f, -padZ, padX, 0.02f, padZ);

            BindTemplateMesh = new Mesh
            {
                name = $"ChestBind_{band}_{facing.AsInt}_{key.WidthMilli}x{key.HeightMilli}_{(flipped ? "F" : "N")}"
            };
            BindTemplateMesh.vertices = BindVertices;
            BindTemplateMesh.uv = UVs;
            BindTemplateMesh.normals = Normals;
            BindTemplateMesh.SetTriangles(Triangles, 0, calculateBounds: true);
            EarTailRuntimeRegistry.RegisterDynamicMeshMeta(BindTemplateMesh, Size, Flipped, SourceRestoreMesh, Key.CrossFitMeshId);
        }

        private MihoBreastTopology(
            MihoChestTopologyKey key,
            ChestBand band,
            Rot4 facing,
            Vector2 size,
            bool flipped,
            Vector2 bodyUvOffset,
            Vector2 bodyUvScale,
            Mesh sourceMesh,
            Vector3[] restVertices,
            Vector2[] restUvs,
            int[] restTriangles)
        {
            Key = key;
            Band = band;
            Facing = facing;
            Size = size;
            Flipped = flipped;
            SourceRestoreMesh = sourceMesh;
            BodyUvOffset = bodyUvOffset;
            BodyUvScale = new Vector2(
                Mathf.Max(0.25f, bodyUvScale.x),
                Mathf.Max(0.25f, bodyUvScale.y));
            EffectiveDispSpan = new Vector2(
                size.x / BodyUvScale.x,
                size.y / BodyUvScale.y);

            ChestEnvelopeSpec spec = GetEnvelopeSpec(band);
            HasBakedSideTail = spec.HasBakedSideTail;
            bool isDragonianSide = spec.HasBakedSideTail && (facing == Rot4.East || facing == Rot4.West);
            bool isDragonianNorth = spec.HasBakedSideTail && facing == Rot4.North;

            ResolvePivotsBodyScreenUV(in spec, facing, flipped, out Vector2 leftRootBodyScreenUV, out Vector2 rightRootBodyScreenUV);
            Vector2 leftRootNodeUV = BodyToNodeScreenUV(leftRootBodyScreenUV);
            Vector2 rightRootNodeUV = BodyToNodeScreenUV(rightRootBodyScreenUV);
            LeftRootPivotLocal = new Vector2((leftRootNodeUV.x - 0.5f) * size.x, (leftRootNodeUV.y - 0.5f) * size.y);
            RightRootPivotLocal = new Vector2((rightRootNodeUV.x - 0.5f) * size.x, (rightRootNodeUV.y - 0.5f) * size.y);

            float tailRootBodyScreenU = isDragonianNorth ? 0.500f : (flipped ? (1f - 0.442f) : 0.442f);
            Vector2 tailNodeUV = BodyToNodeScreenUV(new Vector2(tailRootBodyScreenU, 0.335f));
            BakedTailPivotLocal = new Vector2((tailNodeUV.x - 0.5f) * size.x, (tailNodeUV.y - 0.5f) * size.y);

            int vertCount = restVertices.Length;
            BindVertices = new Vector3[vertCount];
            Normals = new Vector3[vertCount];
            UVs = new Vector2[vertCount];
            var activeList = new List<MihoBreastVertex>(Mathf.Min(vertCount, 320));

            float invSizeX = size.x > 0.001f ? (1f / size.x) : 1f;
            float invSizeY = size.y > 0.001f ? (1f / size.y) : 1f;
            float maxAbsX = 0.5f * size.x;
            float maxAbsZ = 0.5f * size.y;

            for (int idx = 0; idx < vertCount; idx++)
            {
                Vector3 rv = restVertices[idx];
                Vector2 ruv = idx < restUvs.Length ? restUvs[idx] : Vector2.zero;

                float absX = Mathf.Abs(rv.x);
                float absZ = Mathf.Abs(rv.z);
                if (absX > maxAbsX) maxAbsX = absX;
                if (absZ > maxAbsZ) maxAbsZ = absZ;

                float screenU = rv.x * invSizeX + 0.5f;
                float v = rv.z * invSizeY + 0.5f;

                float bodyScreenU = 0.5f + BodyUvOffset.x + (screenU - 0.5f) * BodyUvScale.x;
                float bodyV = 0.5f + BodyUvOffset.y + (v - 0.5f) * BodyUvScale.y;
                float bodyTexU = flipped ? (1f - bodyScreenU) : bodyScreenU;

                float y = bodyScreenU <= bodyV
                    ? bodyV * BackLiftTop
                    : bodyV * (BackLiftTop - BackLiftBottomRight) + bodyScreenU * BackLiftBottomRight;

                var bindPos = new Vector3(rv.x, y, rv.z);
                BindVertices[idx] = bindPos;
                UVs[idx] = ruv;
                Normals[idx] = Vector3.up;

                EvaluateWeights(in spec, facing, flipped, bodyTexU, bodyV, out float wLR, out float wLT, out float wRR, out float wRT);
                float cleavGuard = facing == Rot4.South
                    ? (0.38f + 0.62f * SoftAppendageTopology.SmootherStep(0.002f, 0.024f, Mathf.Abs(bodyTexU - 0.5f)))
                    : 1f;

                float total = wLR + wLT + wRR + wRT;
                if (total > 1f)
                {
                    float inv = 1f / total;
                    wLR *= inv;
                    wLT *= inv;
                    wRR *= inv;
                    wRT *= inv;
                    total = 1f;
                }

                float tailW = 0f;
                if (isDragonianSide && bodyTexU < 0.442f && bodyV < 0.392f)
                {
                    float sTail = Mathf.Clamp01((0.442f - bodyTexU) / 0.282f);
                    float vGate = 1f - SoftAppendageTopology.SmootherStep(0.355f, 0.388f, bodyV);
                    tailW = SoftAppendageTopology.SmootherStep(0.06f, 0.94f, sTail) * vGate;
                }
                else if (isDragonianNorth && bodyV < 0.315f)
                {
                    float halfWidth = bodyV < 0.145f ? 0.095f : 0.056f;
                    float uDist = Mathf.Abs(bodyTexU - 0.5f);
                    float uGate = 1f - SoftAppendageTopology.SmootherStep(halfWidth * 0.72f, halfWidth, uDist);
                    if (uGate > 0.001f)
                    {
                        float sTail = Mathf.Clamp01((0.315f - bodyV) / 0.265f);
                        tailW = SoftAppendageTopology.SmootherStep(0.05f, 0.92f, sTail) * uGate;
                    }
                }

                if (total > 0.00018f || tailW > 0.0002f)
                {
                    activeList.Add(new MihoBreastVertex(idx, bindPos, screenU, ruv.x, ruv.y, wLR, wLT, wRR, wRT, cleavGuard, tailW));
                }
            }

            ActiveVertices = activeList.ToArray();
            Triangles = (int[])restTriangles.Clone();

            float padX = Mathf.Max(0.62f * size.x, maxAbsX + 0.14f * size.x);
            float padZ = Mathf.Max(0.62f * size.y, maxAbsZ + 0.14f * size.y);
            PaddedEngineBounds = new Waylith.Graphics.Meshes.MeshBounds(-padX, -0.01f, -padZ, padX, 0.02f, padZ);

            BindTemplateMesh = new Mesh
            {
                name = $"ChestBindCF_{band}_{facing.AsInt}_{key.CrossFitMeshId}_{(flipped ? "F" : "N")}"
            };
            BindTemplateMesh.vertices = BindVertices;
            BindTemplateMesh.uv = UVs;
            BindTemplateMesh.normals = Normals;
            BindTemplateMesh.SetTriangles(Triangles, 0, calculateBounds: true);
            EarTailRuntimeRegistry.RegisterDynamicMeshMeta(BindTemplateMesh, Size, Flipped, SourceRestoreMesh, key.CrossFitMeshId);
        }

        private Vector2 BodyToNodeScreenUV(Vector2 bodyScreenUV)
        {
            return new Vector2(
                0.5f + (bodyScreenUV.x - 0.5f - BodyUvOffset.x) / BodyUvScale.x,
                0.5f + (bodyScreenUV.y - 0.5f - BodyUvOffset.y) / BodyUvScale.y);
        }

        public static MihoBreastTopology GetOrCreate(
            ChestBand band,
            Rot4 facing,
            Vector2 size,
            bool flipped,
            Vector2 bodyUvOffset,
            Vector2 bodyUvScale)
        {
            MihoChestTopologyKey key = MihoChestTopologyKey.Create(band, facing, size, flipped, bodyUvOffset, bodyUvScale);
            if (!Cache.TryGetValue(key, out MihoBreastTopology topo))
            {
                topo = new MihoBreastTopology(key, band, facing, size, flipped, bodyUvOffset, bodyUvScale);
                Cache[key] = topo;
                if (PerfBenchProbe.Collecting) PerfBenchProbe.TopoCreates++;
            }
            return topo;
        }

        public static MihoBreastTopology GetOrCreateCrossFit(
            ChestBand band,
            Rot4 facing,
            Vector2 size,
            bool flipped,
            Vector2 bodyUvOffset,
            Vector2 bodyUvScale,
            Mesh sourceMesh,
            int crossFitMeshId,
            Vector3[] restVertices,
            Vector2[] restUvs,
            int[] restTriangles)
        {
            MihoChestTopologyKey key = MihoChestTopologyKey.Create(band, facing, size, flipped, bodyUvOffset, bodyUvScale, crossFitMeshId);
            if (!CrossFitCache.TryGetValue(key, out MihoBreastTopology topo))
            {
                if (CrossFitCache.Count >= 512)
                {
                    CrossFitCache.Clear();
                }
                topo = new MihoBreastTopology(
                    key, band, facing, size, flipped, bodyUvOffset, bodyUvScale,
                    sourceMesh, restVertices, restUvs, restTriangles);
                CrossFitCache[key] = topo;
                if (PerfBenchProbe.Collecting) PerfBenchProbe.TopoCreates++;
            }
            return topo;
        }

        public Mesh CreateDynamicMeshInstance(int pawnId, int slotIndex)
        {
            var mesh = new Mesh
            {
                name = Key.CrossFitMeshId != 0
                    ? $"ChestDynCF_{pawnId}_{Key.Band}_{Key.FacingInt}_{Key.CrossFitMeshId}_{slotIndex}"
                    : $"ChestDyn_{pawnId}_{Key.Band}_{Key.FacingInt}_{slotIndex}"
            };
            mesh.MarkDynamic();
            mesh.vertices = BindVertices;
            mesh.uv = UVs;
            mesh.normals = Normals;
            mesh.SetTriangles(Triangles, 0, calculateBounds: false);
            mesh.EngineMesh.Bounds = PaddedEngineBounds;
            EarTailRuntimeRegistry.RegisterDynamicMeshMeta(mesh, Size, Flipped, SourceRestoreMesh, Key.CrossFitMeshId);
            return mesh;
        }

        private static float[] BuildAxisSteps(float innerMin, float innerMax, int innerCount)
        {
            float[] coords = new float[innerCount + 2];
            coords[0] = 0f;
            for (int i = 0; i < innerCount; i++)
            {
                float t = innerCount > 1 ? (float)i / (innerCount - 1) : 0.5f;
                coords[i + 1] = Mathf.Lerp(innerMin, innerMax, t);
            }
            coords[innerCount + 1] = 1f;
            return coords;
        }

        private static void ResolvePivotsBodyScreenUV(
            in ChestEnvelopeSpec spec,
            Rot4 facing,
            bool flipped,
            out Vector2 leftRootScreenUV,
            out Vector2 rightRootScreenUV)
        {
            if (facing == Rot4.South)
            {
                rightRootScreenUV = new Vector2(spec.PivotSouthU, spec.PivotSouthV);
                leftRootScreenUV = new Vector2(1f - spec.PivotSouthU, spec.PivotSouthV);
            }
            else if (facing == Rot4.North)
            {
                float nu = Mathf.Lerp(0.435f, 0.405f, Mathf.InverseLerp(0.375f, 0.305f, spec.SouthUOuter));
                float nv = spec.PivotSouthV - 0.018f;
                leftRootScreenUV = new Vector2(nu, nv);
                rightRootScreenUV = new Vector2(1f - nu, nv);
            }
            else
            {
                float ru = flipped ? (1f - spec.PivotSideU) : spec.PivotSideU;
                leftRootScreenUV = rightRootScreenUV = new Vector2(ru, spec.PivotSideV);
            }
        }

        public static void EvaluateWeights(
            in ChestEnvelopeSpec spec,
            Rot4 facing,
            bool flipped,
            float texU,
            float v,
            out float wLR,
            out float wLT,
            out float wRR,
            out float wRT)
        {
            if (facing == Rot4.South)
            {
                EvalSouthHalf(in spec, texU, v, out wRR, out wRT);
                EvalSouthHalf(in spec, 1f - texU, v, out wLR, out wLT);
                if (flipped)
                {
                    (wLR, wRR) = (wRR, wLR);
                    (wLT, wRT) = (wRT, wLT);
                }
                return;
            }

            if (facing == Rot4.North)
            {
                if (!spec.HasNorthSilhouette)
                {
                    wLR = wLT = wRR = wRT = 0f;
                    return;
                }

                EvalNorthHalf(in spec, texU, v, out wLR, out wLT);
                EvalNorthHalf(in spec, 1f - texU, v, out wRR, out wRT);
                if (flipped)
                {
                    (wLR, wRR) = (wRR, wLR);
                    (wLT, wRT) = (wRT, wLT);
                }
                return;
            }

            EvalSideProfile(in spec, texU, v, out float sRoot, out float sTip);
            if (facing == Rot4.East)
            {
                wRR = sRoot * 0.82f;
                wRT = sTip * 0.82f;
                wLR = sRoot * 0.18f;
                wLT = sTip * 0.18f;
            }
            else
            {
                wLR = sRoot * 0.82f;
                wLT = sTip * 0.82f;
                wRR = sRoot * 0.18f;
                wRT = sTip * 0.18f;
            }
        }

        private static void EvalSouthHalf(in ChestEnvelopeSpec spec, float uSide, float v, out float wRoot, out float wTip)
        {
            float halfSpanV = Mathf.Max(0.042f, 0.5f * (spec.SouthVTop - spec.SouthVBot));
            float halfSpanU = Mathf.Max(0.052f, 0.5f * (spec.SouthUInner - spec.SouthUOuter));

            float distOut = 0.5f - uSide;
            float outerDrop = halfSpanV * 0.48f * SoftAppendageTopology.SmootherStep(0.055f, Mathf.Max(0.105f, 0.5f - spec.SouthUOuter), distOut);
            float topLimit = spec.SouthVTop - outerDrop;
            float vTop = SoftAppendageTopology.SmootherStep(topLimit, topLimit - halfSpanV * 0.72f, v);

            float botLimit = spec.SouthVBot - 0.010f * SoftAppendageTopology.SmootherStep(0.09f, 0.15f, distOut);
            float vBot = SoftAppendageTopology.SmootherStep(botLimit, botLimit + halfSpanV * 0.80f, v);

            float cleavage = spec.SouthUInner > 0.505f
                ? (0.42f + 0.58f * SoftAppendageTopology.SmootherStep(0.502f, 0.455f, uSide))
                : SoftAppendageTopology.SmootherStep(spec.SouthUInner, spec.SouthUInner - 0.042f, uSide);
            float outerGate = SoftAppendageTopology.SmootherStep(spec.SouthUOuter, spec.SouthUOuter + halfSpanU * 0.62f, uSide);

            float du = (uSide - spec.SouthUCenter) / (halfSpanU * 1.18f);
            float dv = (v - spec.SouthVCenter) / (halfSpanV * 1.05f);
            float domeRaw = Mathf.Clamp01(1f - 0.40f * (du * du + dv * dv));

            float wTotal = domeRaw * vTop * vBot * cleavage * outerGate;
            float tipRatio = 0.25f + 0.60f * SoftAppendageTopology.SmootherStep(spec.SouthVTop - 0.02f, spec.SouthVCenter - 0.025f, v)
                                          * SoftAppendageTopology.SmootherStep(spec.SouthUInner - 0.01f, spec.SouthUCenter - 0.015f, uSide);
            wRoot = wTotal * (1f - tipRatio);
            wTip = wTotal * tipRatio;
        }

        private static void EvalSideProfile(in ChestEnvelopeSpec spec, float texU, float v, out float wRoot, out float wTip)
        {
            float halfSpanV = Mathf.Max(0.044f, 0.5f * (spec.SideVTop - spec.SideVBot));
            // Follow the OUTER edge of the thick black lower-back chest outline so the black stroke moves WITH the chest
            // while waist pockets, belts, coat hems, and belly strictly outside stay 100% rigid:
            float curveT = SoftAppendageTopology.SmootherStep(spec.SideVBot + 0.064f, spec.SideVBot - 0.008f, v);
            float wallU = spec.SideWallU + spec.SideBellyPush * Mathf.Pow(curveT, 1.30f);
            float frontGate = SoftAppendageTopology.SmootherStep(wallU - 0.002f, wallU + 0.022f, texU);

            // Drop bottom cutoff into empty background air strictly OUTSIDE waist detachment u = SideWallU + SideBellyPush
            float detachU = spec.SideWallU + spec.SideBellyPush;
            float underbustV = spec.SideVBot - spec.SideUnderbustDrop * SoftAppendageTopology.SmootherStep(detachU - 0.010f, detachU + 0.018f, texU);
            float vBot = SoftAppendageTopology.SmootherStep(underbustV - 0.004f, underbustV + halfSpanV * 0.24f, v);

            float topLimit = spec.SideVTop - 0.036f * SoftAppendageTopology.SmootherStep(spec.SideWallU + 0.015f, spec.SideTipU - 0.10f, texU);
            float vTop = SoftAppendageTopology.SmootherStep(topLimit, topLimit - halfSpanV * 0.52f, v);

            float airTaper = SoftAppendageTopology.SmootherStep(spec.SideTipU, spec.SideTipU - 0.065f, texU);

            float wTotal = frontGate * vBot * vTop * airTaper;
            float tipRatio = 0.25f + 0.65f * SoftAppendageTopology.SmootherStep(wallU + 0.008f, Mathf.Lerp(wallU, spec.SideTipU - 0.07f, 0.62f), texU)
                                          * SoftAppendageTopology.SmootherStep(spec.SideVTop - 0.025f, spec.SideVBot + 0.015f, v);
            wRoot = wTotal * (1f - tipRatio);
            wTip = wTotal * tipRatio;
        }

        private static void EvalNorthHalf(in ChestEnvelopeSpec spec, float uSide, float v, out float wRoot, out float wTip)
        {
            if (!spec.HasNorthSilhouette)
            {
                wRoot = 0f;
                wTip = 0f;
                return;
            }

            bool isWideBust = spec.SouthUOuter <= 0.335f;
            float backWallU = isWideBust ? 0.408f : 0.436f;
            float outerAirU = isWideBust ? (spec.SouthUOuter - 0.035f) : (spec.SouthUOuter + 0.010f);

            float backWall = SoftAppendageTopology.SmootherStep(backWallU, backWallU - 0.032f, uSide);
            float outerAir = SoftAppendageTopology.SmootherStep(outerAirU, outerAirU + 0.045f, uSide);
            float vTop = SoftAppendageTopology.SmootherStep(spec.SouthVTop - 0.015f, spec.SouthVCenter + 0.015f, v);
            float vBot = SoftAppendageTopology.SmootherStep(spec.SouthVBot + 0.015f, spec.SouthVCenter - 0.015f, v);

            float gain = isWideBust ? 0.64f : 0.50f;
            float wTotal = backWall * outerAir * vTop * vBot * gain;
            wRoot = wTotal * 0.45f;
            wTip = wTotal * 0.55f;
        }
    }
}
