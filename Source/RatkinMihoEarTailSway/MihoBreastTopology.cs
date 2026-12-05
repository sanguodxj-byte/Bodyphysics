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

        public ChestEnvelopeSpec(
            float southVBot, float southVCenter, float southVTop,
            float southUOuter, float southUCenter, float southUInner,
            float sideWallU, float sideTipU, float sideVBot, float sideUnderbustDrop, float sideVTop,
            float pivotSouthU, float pivotSouthV, float pivotSideU, float pivotSideV,
            float sideBellyPush = 0.044f,
            bool hasNorthSilhouette = false)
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
        SaTextureContourBounds SaBounds = default)
    {
        public static MihoChestTopologyKey Create(
            ChestBand band,
            Rot4 facing,
            Vector2 size,
            bool flipped,
            Vector2 bodyUvOffset,
            Vector2 bodyUvScale,
            SaTextureContourBounds saBounds = default)
        {
            return new MihoChestTopologyKey(
                band,
                facing.AsInt,
                Mathf.RoundToInt(size.x * 1000f),
                Mathf.RoundToInt(size.y * 1000f),
                flipped,
                Mathf.RoundToInt(bodyUvOffset.x * 1000f),
                Mathf.RoundToInt(bodyUvOffset.y * 1000f),
                Mathf.RoundToInt(bodyUvScale.x * 1000f),
                Mathf.RoundToInt(bodyUvScale.y * 1000f),
                saBounds);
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

        public readonly MihoChestTopologyKey Key;
        public readonly ChestBand Band;
        public readonly Rot4 Facing;
        public readonly Vector2 Size;
        public readonly bool Flipped;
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
        public readonly MihoBreastVertex[] ActiveVertices;
        public readonly Waylith.Graphics.Meshes.MeshBounds PaddedEngineBounds;

        public static ChestEnvelopeSpec GetEnvelopeSpec(ChestBand band)
        {
            return band switch
            {
                // Protected Benchmark: Mugirl (cds=1.5): hugs outer edge of thick black chest outline (DO NOT ALTER)
                ChestBand.MugirlFull => new ChestEnvelopeSpec(
                    southVBot: 0.352f, southVCenter: 0.452f, southVTop: 0.562f,
                    southUOuter: 0.305f, southUCenter: 0.420f, southUInner: 0.502f,
                    sideWallU: 0.498f, sideTipU: 0.785f, sideVBot: 0.392f, sideUnderbustDrop: 0.062f, sideVTop: 0.568f,
                    pivotSouthU: 0.455f, pivotSouthV: 0.515f, pivotSideU: 0.530f, pivotSideV: 0.535f,
                    sideBellyPush: 0.054f, hasNorthSilhouette: true),

                // Protected Benchmark: Moosesian (cds=2.0, hoff=(0,0.62)): hugs outer edge of thick black chest outline (DO NOT ALTER)
                ChestBand.MoosesianFull => new ChestEnvelopeSpec(
                    southVBot: 0.382f, southVCenter: 0.505f, southVTop: 0.635f,
                    southUOuter: 0.282f, southUCenter: 0.410f, southUInner: 0.502f,
                    sideWallU: 0.530f, sideTipU: 0.855f, sideVBot: 0.426f, sideUnderbustDrop: 0.065f, sideVTop: 0.638f,
                    pivotSouthU: 0.450f, pivotSouthV: 0.565f, pivotSideU: 0.550f, pivotSideV: 0.585f,
                    sideBellyPush: 0.088f, hasNorthSilhouette: true),

                // Kiiro: petite bust v=[0.436..0.538], East peak=(0.581,0.481) belly=0.558
                ChestBand.KiiroPetite => new ChestEnvelopeSpec(
                    southVBot: 0.436f, southVCenter: 0.487f, southVTop: 0.538f,
                    southUOuter: 0.372f, southUCenter: 0.434f, southUInner: 0.494f,
                    sideWallU: 0.522f, sideTipU: 0.670f, sideVBot: 0.444f, sideUnderbustDrop: 0.028f, sideVTop: 0.544f,
                    pivotSouthU: 0.456f, pivotSouthV: 0.514f, pivotSideU: 0.540f, pivotSideV: 0.520f,
                    sideBellyPush: 0.038f),

                // Maru: petite-medium bust v=[0.436..0.552], East peak=(0.615,0.490) belly=0.580
                ChestBand.MaruPetite => new ChestEnvelopeSpec(
                    southVBot: 0.436f, southVCenter: 0.494f, southVTop: 0.552f,
                    southUOuter: 0.366f, southUCenter: 0.430f, southUInner: 0.495f,
                    sideWallU: 0.522f, sideTipU: 0.710f, sideVBot: 0.446f, sideUnderbustDrop: 0.034f, sideVTop: 0.558f,
                    pivotSouthU: 0.456f, pivotSouthV: 0.526f, pivotSideU: 0.544f, pivotSideV: 0.534f,
                    sideBellyPush: 0.056f),

                // Moyo 2.0: balanced bust v=[0.438..0.542], East peak=(0.588,0.475) belly=0.576
                ChestBand.MoyoBalanced => new ChestEnvelopeSpec(
                    southVBot: 0.438f, southVCenter: 0.490f, southVTop: 0.542f,
                    southUOuter: 0.366f, southUCenter: 0.430f, southUInner: 0.496f,
                    sideWallU: 0.524f, sideTipU: 0.685f, sideVBot: 0.444f, sideUnderbustDrop: 0.028f, sideVTop: 0.548f,
                    pivotSouthU: 0.455f, pivotSouthV: 0.518f, pivotSideU: 0.542f, pivotSideV: 0.524f,
                    sideBellyPush: 0.052f),

                // Wolfein: higher petite bust v=[0.450..0.554], East peak=(0.593,0.500) belly=0.563
                ChestBand.WolfeinPetite => new ChestEnvelopeSpec(
                    southVBot: 0.450f, southVCenter: 0.502f, southVTop: 0.554f,
                    southUOuter: 0.372f, southUCenter: 0.436f, southUInner: 0.495f,
                    sideWallU: 0.514f, sideTipU: 0.688f, sideVBot: 0.460f, sideUnderbustDrop: 0.030f, sideVTop: 0.568f,
                    pivotSouthU: 0.458f, pivotSouthV: 0.530f, pivotSideU: 0.536f, pivotSideV: 0.534f,
                    sideBellyPush: 0.048f),

                // Milira & Milian: high bust v=[0.472..0.576], East peak=(0.599,0.528) belly=0.560
                ChestBand.MiliraNatural => new ChestEnvelopeSpec(
                    southVBot: 0.472f, southVCenter: 0.525f, southVTop: 0.576f,
                    southUOuter: 0.368f, southUCenter: 0.432f, southUInner: 0.496f,
                    sideWallU: 0.514f, sideTipU: 0.692f, sideVBot: 0.480f, sideUnderbustDrop: 0.032f, sideVTop: 0.584f,
                    pivotSouthU: 0.460f, pivotSouthV: 0.552f, pivotSideU: 0.536f, pivotSideV: 0.560f,
                    sideBellyPush: 0.046f),

                // Epona & Unicorn: bust v=[0.462..0.562], East peak=(0.606,0.505) belly=0.565
                ChestBand.EponaNatural => new ChestEnvelopeSpec(
                    southVBot: 0.462f, southVCenter: 0.512f, southVTop: 0.562f,
                    southUOuter: 0.382f, southUCenter: 0.440f, southUInner: 0.496f,
                    sideWallU: 0.516f, sideTipU: 0.700f, sideVBot: 0.466f, sideUnderbustDrop: 0.032f, sideVTop: 0.564f,
                    pivotSouthU: 0.458f, pivotSouthV: 0.540f, pivotSideU: 0.536f, pivotSideV: 0.544f,
                    sideBellyPush: 0.048f),

                // Miho (+ Revia/Orassan/Kijin): balanced bust v=[0.438..0.548], East peak=(0.604,0.497) belly=0.548
                ChestBand.MihoBalanced => new ChestEnvelopeSpec(
                    southVBot: 0.438f, southVCenter: 0.494f, southVTop: 0.548f,
                    southUOuter: 0.368f, southUCenter: 0.432f, southUInner: 0.496f,
                    sideWallU: 0.496f, sideTipU: 0.700f, sideVBot: 0.448f, sideUnderbustDrop: 0.036f, sideVTop: 0.558f,
                    pivotSouthU: 0.456f, pivotSouthV: 0.522f, pivotSideU: 0.526f, pivotSideV: 0.532f,
                    sideBellyPush: 0.052f),

                // Kurin HAR: bust v=[0.438..0.556], East peak=(0.607,0.509) belly=0.576
                ChestBand.KurinBalanced => new ChestEnvelopeSpec(
                    southVBot: 0.438f, southVCenter: 0.496f, southVTop: 0.556f,
                    southUOuter: 0.358f, southUCenter: 0.428f, southUInner: 0.496f,
                    sideWallU: 0.520f, sideTipU: 0.702f, sideVBot: 0.448f, sideUnderbustDrop: 0.032f, sideVTop: 0.574f,
                    pivotSouthU: 0.456f, pivotSouthV: 0.528f, pivotSideU: 0.540f, pivotSideV: 0.534f,
                    sideBellyPush: 0.056f),

                // Yuran & Yuran_Snake: bust v=[0.394..0.510], East peak=(0.631,0.460) belly=0.596
                ChestBand.YuranCompact => new ChestEnvelopeSpec(
                    southVBot: 0.394f, southVCenter: 0.452f, southVTop: 0.510f,
                    southUOuter: 0.362f, southUCenter: 0.430f, southUInner: 0.495f,
                    sideWallU: 0.532f, sideTipU: 0.728f, sideVBot: 0.408f, sideUnderbustDrop: 0.036f, sideVTop: 0.520f,
                    pivotSouthU: 0.458f, pivotSouthV: 0.484f, pivotSideU: 0.556f, pivotSideV: 0.494f,
                    sideBellyPush: 0.064f),

                // Dragonian body & apparel: bust v=[0.400..0.520], East peak=(0.662,0.460) belly=0.627
                ChestBand.DragonianLow or ChestBand.DragonianApparel => new ChestEnvelopeSpec(
                    southVBot: 0.400f, southVCenter: 0.460f, southVTop: 0.520f,
                    southUOuter: 0.356f, southUCenter: 0.430f, southUInner: 0.495f,
                    sideWallU: 0.570f, sideTipU: 0.758f, sideVBot: 0.408f, sideUnderbustDrop: 0.036f, sideVTop: 0.528f,
                    pivotSouthU: 0.458f, pivotSouthV: 0.492f, pivotSideU: 0.590f, pivotSideV: 0.502f,
                    sideBellyPush: 0.058f),

                // Korossa (cds=1.05): compact lower bust v=[0.402..0.512], East peak=(0.620,0.460) belly=0.576
                ChestBand.KorossaCompact => new ChestEnvelopeSpec(
                    southVBot: 0.402f, southVCenter: 0.457f, southVTop: 0.512f,
                    southUOuter: 0.365f, southUCenter: 0.432f, southUInner: 0.495f,
                    sideWallU: 0.520f, sideTipU: 0.715f, sideVBot: 0.406f, sideUnderbustDrop: 0.036f, sideVTop: 0.520f,
                    pivotSouthU: 0.458f, pivotSouthV: 0.486f, pivotSideU: 0.544f, pivotSideV: 0.494f,
                    sideBellyPush: 0.056f),

                // Vigil (cds=1.07x0.98): full bust v=[0.398..0.542], East peak=(0.620,0.475) belly=0.540
                ChestBand.VigilFull => new ChestEnvelopeSpec(
                    southVBot: 0.398f, southVCenter: 0.468f, southVTop: 0.542f,
                    southUOuter: 0.340f, southUCenter: 0.424f, southUInner: 0.498f,
                    sideWallU: 0.494f, sideTipU: 0.720f, sideVBot: 0.412f, sideUnderbustDrop: 0.044f, sideVTop: 0.550f,
                    pivotSouthU: 0.456f, pivotSouthV: 0.512f, pivotSideU: 0.524f, pivotSideV: 0.522f,
                    sideBellyPush: 0.048f),

                // Cinders: full bust v=[0.402..0.536], East peak=(0.634,0.475) belly=0.575
                ChestBand.CinderFull => new ChestEnvelopeSpec(
                    southVBot: 0.402f, southVCenter: 0.469f, southVTop: 0.536f,
                    southUOuter: 0.320f, southUCenter: 0.418f, southUInner: 0.498f,
                    sideWallU: 0.518f, sideTipU: 0.732f, sideVBot: 0.404f, sideUnderbustDrop: 0.042f, sideVTop: 0.542f,
                    pivotSouthU: 0.455f, pivotSouthV: 0.506f, pivotSideU: 0.542f, pivotSideV: 0.514f,
                    sideBellyPush: 0.060f),

                // Tailin (cds=1.25, hoff=(0,0.08)): wide full bust v=[0.388..0.535], East peak=(0.620,0.474) belly=0.562
                ChestBand.TailinFull => new ChestEnvelopeSpec(
                    southVBot: 0.388f, southVCenter: 0.462f, southVTop: 0.535f,
                    southUOuter: 0.340f, southUCenter: 0.422f, southUInner: 0.498f,
                    sideWallU: 0.505f, sideTipU: 0.720f, sideVBot: 0.402f, sideUnderbustDrop: 0.044f, sideVTop: 0.542f,
                    pivotSouthU: 0.454f, pivotSouthV: 0.504f, pivotSideU: 0.532f, pivotSideV: 0.512f,
                    sideBellyPush: 0.058f),

                // Nivarian: slim high bust v=[0.466..0.580], East peak=(0.618,0.525) belly=0.552
                ChestBand.NivarianHigh => new ChestEnvelopeSpec(
                    southVBot: 0.466f, southVCenter: 0.522f, southVTop: 0.580f,
                    southUOuter: 0.376f, southUCenter: 0.436f, southUInner: 0.496f,
                    sideWallU: 0.512f, sideTipU: 0.715f, sideVBot: 0.472f, sideUnderbustDrop: 0.034f, sideVTop: 0.588f,
                    pivotSouthU: 0.460f, pivotSouthV: 0.556f, pivotSideU: 0.534f, pivotSideV: 0.562f,
                    sideBellyPush: 0.042f),

                // Mincho Medium (cds=1.2): slime-medium high bust v=[0.482..0.578], East peak=(0.682,0.555) belly=0.646
                ChestBand.MinchoMedium => new ChestEnvelopeSpec(
                    southVBot: 0.482f, southVCenter: 0.530f, southVTop: 0.578f,
                    southUOuter: 0.376f, southUCenter: 0.438f, southUInner: 0.495f,
                    sideWallU: 0.578f, sideTipU: 0.775f, sideVBot: 0.498f, sideUnderbustDrop: 0.032f, sideVTop: 0.630f,
                    pivotSouthU: 0.460f, pivotSouthV: 0.554f, pivotSideU: 0.592f, pivotSideV: 0.596f,
                    sideBellyPush: 0.064f),

                // Mincho Large Humanlike & Slime (cds=1.2): full bust v=[0.412..0.556], East peak=(0.631,0.498) belly=0.550
                ChestBand.MinchoLarge => new ChestEnvelopeSpec(
                    southVBot: 0.412f, southVCenter: 0.482f, southVTop: 0.556f,
                    southUOuter: 0.342f, southUCenter: 0.424f, southUInner: 0.498f,
                    sideWallU: 0.498f, sideTipU: 0.728f, sideVBot: 0.422f, sideUnderbustDrop: 0.042f, sideVTop: 0.568f,
                    pivotSouthU: 0.456f, pivotSouthV: 0.526f, pivotSideU: 0.528f, pivotSideV: 0.536f,
                    sideBellyPush: 0.052f),

                // WhiteDove SnowLeopard (LinQiyu): full bust v=[0.468..0.580], East peak=(0.645,0.523) belly=0.623
                ChestBand.SnowLeopardFull => new ChestEnvelopeSpec(
                    southVBot: 0.468f, southVCenter: 0.524f, southVTop: 0.580f,
                    southUOuter: 0.358f, southUCenter: 0.430f, southUInner: 0.496f,
                    sideWallU: 0.562f, sideTipU: 0.738f, sideVBot: 0.476f, sideUnderbustDrop: 0.028f, sideVTop: 0.586f,
                    pivotSouthU: 0.456f, pivotSouthV: 0.552f, pivotSideU: 0.582f, pivotSideV: 0.560f,
                    sideBellyPush: 0.056f),

                // Linglan (Suzuran): natural bust v=[0.498..0.586], East peak=(0.591,0.544) belly=0.575
                ChestBand.LinglanNatural => new ChestEnvelopeSpec(
                    southVBot: 0.498f, southVCenter: 0.542f, southVTop: 0.586f,
                    southUOuter: 0.376f, southUCenter: 0.438f, southUInner: 0.495f,
                    sideWallU: 0.528f, sideTipU: 0.684f, sideVBot: 0.502f, sideUnderbustDrop: 0.026f, sideVTop: 0.604f,
                    pivotSouthU: 0.460f, pivotSouthV: 0.564f, pivotSideU: 0.544f, pivotSideV: 0.568f,
                    sideBellyPush: 0.046f),

                // SmeltedLoong / ForgingDragon: full bust v=[0.414..0.574], East peak=(0.630,0.520) belly=0.560
                ChestBand.SmeltedLoongFull => new ChestEnvelopeSpec(
                    southVBot: 0.414f, southVCenter: 0.492f, southVTop: 0.574f,
                    southUOuter: 0.332f, southUCenter: 0.420f, southUInner: 0.498f,
                    sideWallU: 0.496f, sideTipU: 0.730f, sideVBot: 0.442f, sideUnderbustDrop: 0.046f, sideVTop: 0.588f,
                    pivotSouthU: 0.456f, pivotSouthV: 0.538f, pivotSideU: 0.528f, pivotSideV: 0.552f,
                    sideBellyPush: 0.062f),

                // Raven Race (ZuoYao.RavenRace): full bust South v=[0.422..0.560] u=[0.398..0.600], East peak=(0.631,0.480) wall=0.566
                ChestBand.RavenFull => new ChestEnvelopeSpec(
                    southVBot: 0.422f, southVCenter: 0.482f, southVTop: 0.560f,
                    southUOuter: 0.388f, southUCenter: 0.448f, southUInner: 0.502f,
                    sideWallU: 0.545f, sideTipU: 0.642f, sideVBot: 0.424f, sideUnderbustDrop: 0.022f, sideVTop: 0.564f,
                    pivotSouthU: 0.468f, pivotSouthV: 0.530f, pivotSideU: 0.548f, pivotSideV: 0.536f,
                    sideBellyPush: 0.036f),

                // Ayameduki Silkiera & Zoichor (cds=1.0): high full bust South v=[0.500..0.638], East peak=(0.685,0.573) belly=0.603
                ChestBand.AyaFull => new ChestEnvelopeSpec(
                    southVBot: 0.500f, southVCenter: 0.568f, southVTop: 0.638f,
                    southUOuter: 0.362f, southUCenter: 0.432f, southUInner: 0.498f,
                    sideWallU: 0.555f, sideTipU: 0.740f, sideVBot: 0.506f, sideUnderbustDrop: 0.036f, sideVTop: 0.644f,
                    pivotSouthU: 0.458f, pivotSouthV: 0.602f, pivotSideU: 0.578f, pivotSideV: 0.608f,
                    sideBellyPush: 0.056f),

                // Ayameduki Outerm (cds=1.0): voluptuous high bust South v=[0.496..0.640], East peak=(0.726,0.575) belly=0.620
                ChestBand.AyaOutermFull => new ChestEnvelopeSpec(
                    southVBot: 0.496f, southVCenter: 0.568f, southVTop: 0.640f,
                    southUOuter: 0.356f, southUCenter: 0.430f, southUInner: 0.498f,
                    sideWallU: 0.580f, sideTipU: 0.778f, sideVBot: 0.504f, sideUnderbustDrop: 0.042f, sideVTop: 0.648f,
                    pivotSouthU: 0.456f, pivotSouthV: 0.604f, pivotSideU: 0.602f, pivotSideV: 0.610f,
                    sideBellyPush: 0.062f),

                _ => new ChestEnvelopeSpec(
                    southVBot: 0.438f, southVCenter: 0.494f, southVTop: 0.548f,
                    southUOuter: 0.368f, southUCenter: 0.432f, southUInner: 0.496f,
                    sideWallU: 0.496f, sideTipU: 0.700f, sideVBot: 0.448f, sideUnderbustDrop: 0.036f, sideVTop: 0.558f,
                    pivotSouthU: 0.456f, pivotSouthV: 0.522f, pivotSideU: 0.526f, pivotSideV: 0.532f,
                    sideBellyPush: 0.052f),
            };
        }

        private MihoBreastTopology(
            MihoChestTopologyKey key,
            ChestBand band,
            Rot4 facing,
            Vector2 size,
            bool flipped,
            Vector2 bodyUvOffset,
            Vector2 bodyUvScale,
            SaTextureContourBounds saBounds = default)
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

            bool isSaPerTexture = band == ChestBand.SizedApparelIsolated && saBounds.IsValid;
            ChestEnvelopeSpec spec = isSaPerTexture ? default : GetEnvelopeSpec(band);
            bool isDragonianSide = !isSaPerTexture && band == ChestBand.DragonianLow && (facing == Rot4.East || facing == Rot4.West);
            bool isDragonianNorth = !isSaPerTexture && band == ChestBand.DragonianLow && facing == Rot4.North;

            // Map active body UV domain back to this node's screenU / v domain so subdivision concentrates right on the chest!
            float bodyUMin, bodyUMax, bodyVMin, bodyVMax;
            if (isSaPerTexture)
            {
                float texUMin = Mathf.Max(0.02f, saBounds.UMin - 0.015f);
                float texUMax = Mathf.Min(0.98f, saBounds.UMax + 0.015f);
                bodyUMin = flipped ? (1f - texUMax) : texUMin;
                bodyUMax = flipped ? (1f - texUMin) : texUMax;
                bodyVMin = Mathf.Max(0.02f, saBounds.VMin - 0.015f);
                bodyVMax = Mathf.Min(0.98f, saBounds.VMax + 0.015f);
            }
            else
            {
                bodyUMin = isDragonianSide ? 0.14f : Mathf.Min(spec.SouthUOuter - 0.03f, 0.25f);
                bodyUMax = Mathf.Max(1f - spec.SouthUOuter + 0.03f, spec.SideTipU + 0.02f);
                bodyVMin = isDragonianNorth ? 0.03f : (isDragonianSide ? 0.14f : Mathf.Max(0.08f, Mathf.Min(spec.SouthVBot, spec.SideVBot - spec.SideUnderbustDrop) - 0.03f));
                bodyVMax = Mathf.Min(0.92f, Mathf.Max(spec.SouthVTop, spec.SideVTop) + 0.03f);
            }

            float nodeUMin = Mathf.Clamp(0.5f + (bodyUMin - 0.5f - BodyUvOffset.x) / BodyUvScale.x, 0.02f, 0.94f);
            float nodeUMax = Mathf.Clamp(0.5f + (bodyUMax - 0.5f - BodyUvOffset.x) / BodyUvScale.x, Mathf.Min(0.98f, nodeUMin + 0.04f), 0.98f);
            float nodeVMin = Mathf.Clamp(0.5f + (bodyVMin - 0.5f - BodyUvOffset.y) / BodyUvScale.y, 0.02f, 0.94f);
            float nodeVMax = Mathf.Clamp(0.5f + (bodyVMax - 0.5f - BodyUvOffset.y) / BodyUvScale.y, Mathf.Min(0.98f, nodeVMin + 0.04f), 0.98f);

            float[] uGrid = BuildAxisSteps(nodeUMin, nodeUMax, InnerCols);
            float[] vGrid = BuildAxisSteps(nodeVMin, nodeVMax, InnerRows);

            Vector2 leftRootBodyScreenUV, rightRootBodyScreenUV;
            if (isSaPerTexture)
            {
                ResolveSaPerTexturePivotsScreenUV(in saBounds, facing, flipped, out leftRootBodyScreenUV, out rightRootBodyScreenUV);
            }
            else
            {
                ResolvePivotsBodyScreenUV(in spec, facing, flipped, out leftRootBodyScreenUV, out rightRootBodyScreenUV);
            }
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
                    // SA0/SAR stacks layers at 1/50th of a RimWorld layer (0.0000073); keep SA0 quads strictly flat at y=0
                    // so BackLift (+0.00183 = 5 layers) can never push SA0 breasts behind Body or through Apparel!
                    float y = isSaPerTexture
                        ? 0f
                        : ((1f - v) * (screenU * BackLiftBottomRight) + v * BackLiftTop);

                    var bindPos = new Vector3(x, y, z);
                    BindVertices[idx] = bindPos;
                    UVs[idx] = new Vector2(texU, v);
                    Normals[idx] = Vector3.up;

                    float wLR, wLT, wRR, wRT;
                    float cleavGuard;
                    if (isSaPerTexture)
                    {
                        EvalSaPerTextureWeights(in saBounds, facing, flipped, bodyTexU, bodyV, out wLR, out wLT, out wRR, out wRT, out cleavGuard);
                    }
                    else
                    {
                        EvaluateWeights(in spec, facing, flipped, bodyTexU, bodyV, out wLR, out wLT, out wRR, out wRT);
                        cleavGuard = facing == Rot4.South
                            ? (0.38f + 0.62f * SoftAppendageTopology.SmootherStep(0.002f, 0.024f, Mathf.Abs(bodyTexU - 0.5f)))
                            : 1f;
                    }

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
            EarTailRuntimeRegistry.RegisterDynamicMeshMeta(BindTemplateMesh, Size, Flipped);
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
            }
            return topo;
        }

        public static MihoBreastTopology GetOrCreateForSaTexture(
            Rot4 facing,
            Vector2 size,
            bool flipped,
            Vector2 saUvOffset,
            Vector2 saUvScale,
            SaTextureContourBounds saBounds)
        {
            MihoChestTopologyKey key = MihoChestTopologyKey.Create(
                ChestBand.SizedApparelIsolated, facing, size, flipped, saUvOffset, saUvScale, saBounds);
            if (!Cache.TryGetValue(key, out MihoBreastTopology topo))
            {
                topo = new MihoBreastTopology(
                    key, ChestBand.SizedApparelIsolated, facing, size, flipped, saUvOffset, saUvScale, saBounds);
                Cache[key] = topo;
            }
            return topo;
        }

        private static void ResolveSaPerTexturePivotsScreenUV(
            in SaTextureContourBounds b,
            Rot4 facing,
            bool flipped,
            out Vector2 leftRootScreenUV,
            out Vector2 rightRootScreenUV)
        {
            if (facing == Rot4.South)
            {
                float pv = b.VMax - 0.06f * b.Height;
                float rTexU = b.UMid - 0.25f * b.Width;
                float lTexU = b.UMid + 0.25f * b.Width;
                rightRootScreenUV = new Vector2(flipped ? (1f - rTexU) : rTexU, pv);
                leftRootScreenUV = new Vector2(flipped ? (1f - lTexU) : lTexU, pv);
            }
            else
            {
                float pTexU = b.UMin + 0.08f * b.Width;
                float pScreenU = flipped ? (1f - pTexU) : pTexU;
                float pv = b.VMax - 0.12f * b.Height;
                leftRootScreenUV = rightRootScreenUV = new Vector2(pScreenU, pv);
            }
        }

        /// <summary>
        /// Per-texture root-anchored elastic weighting for isolated SA0 breast/nipple/apparel sprites.
        /// Strictly pins top root (South) and chest-wall + upper slope (East/West) to w=0 while ramping
        /// smoothly to w=1 at the lower/protruding hemisphere so every texture deforms elastically
        /// rather than translating as a rigid sticker.
        /// </summary>
        private static void EvalSaPerTextureWeights(
            in SaTextureContourBounds b,
            Rot4 facing,
            bool flipped,
            float texU,
            float v,
            out float wLR,
            out float wLT,
            out float wRR,
            out float wRT,
            out float cleavGuard)
        {
            if (facing == Rot4.North)
            {
                wLR = wLT = wRR = wRT = 0f;
                cleavGuard = 1f;
                return;
            }

            float uMin = b.UMin;
            float uMax = b.UMax;
            float uMid = b.UMid;
            float vMin = b.VMin;
            float vMax = b.VMax;
            float w = b.Width;
            float h = b.Height;

            if (facing == Rot4.South)
            {
                float vDrop = SoftAppendageTopology.SmootherStep(vMax - 0.04f * h, vMin + 0.22f * h, v);
                float halfW = Mathf.Max(0.5f * w, 0.02f);
                float distFromMid = Mathf.Abs(texU - uMid) / halfW;
                float outerTopShift = (0.04f + 0.14f * Mathf.Clamp01(distFromMid - 0.55f)) * h;
                float rootPin = SoftAppendageTopology.SmootherStep(vMax - outerTopShift, vMin + 0.20f * h, v);
                float wTot = rootPin * (0.20f + 0.80f * vDrop);

                float rightShare = SoftAppendageTopology.SmootherStep(uMid + 0.08f * halfW, uMid - 0.08f * halfW, texU);
                float leftShare = 1f - rightShare;
                float tipRatio = 0.20f + 0.72f * SoftAppendageTopology.SmootherStep(vMax - 0.12f * h, vMin + 0.05f * h, v);

                wRR = wTot * rightShare * (1f - tipRatio);
                wRT = wTot * rightShare * tipRatio;
                wLR = wTot * leftShare * (1f - tipRatio);
                wLT = wTot * leftShare * tipRatio;
                if (flipped)
                {
                    (wLR, wRR) = (wRR, wLR);
                    (wLT, wRT) = (wRT, wLT);
                }
                cleavGuard = 0.45f + 0.55f * SoftAppendageTopology.SmootherStep(0f, 0.25f, distFromMid);
                return;
            }

            // East / West (in unflipped East texture UV space: uMin = chest wall pinned w=0, uMax = protruding tip w=1)
            float uProj = SoftAppendageTopology.SmootherStep(uMin + 0.06f * w, uMin + 0.72f * w, texU);
            float sideVDrop = SoftAppendageTopology.SmootherStep(vMax - 0.04f * h, vMin + 0.24f * h, v);
            float sideTot = uProj * (0.18f + 0.82f * sideVDrop);
            float sideTip = 0.20f + 0.75f
                * SoftAppendageTopology.SmootherStep(uMin + 0.15f * w, uMax - 0.08f * w, texU)
                * SoftAppendageTopology.SmootherStep(vMax - 0.10f * h, vMin + 0.10f * h, v);
            float sRoot = sideTot * (1f - sideTip);
            float sTip = sideTot * sideTip;
            cleavGuard = 1f;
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

        public Mesh CreateDynamicMeshInstance(int pawnId, int slotIndex)
        {
            var mesh = new Mesh
            {
                name = $"ChestDyn_{pawnId}_{Key.Band}_{Key.FacingInt}_{slotIndex}"
            };
            mesh.MarkDynamic();
            mesh.vertices = BindVertices;
            mesh.uv = UVs;
            mesh.normals = Normals;
            mesh.SetTriangles(Triangles, 0, calculateBounds: false);
            mesh.EngineMesh.Bounds = PaddedEngineBounds;
            EarTailRuntimeRegistry.RegisterDynamicMeshMeta(mesh, Size, Flipped);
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
