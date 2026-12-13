using System;
using System.Collections.Generic;
using UnityEngine;
using Verse;

namespace RatkinMihoEarTailSway
{
    public readonly struct AppendageActiveVertex
    {
        public readonly int VertexIndex;
        public readonly Vector3 BindPosition;
        public readonly float RootBendWeight;
        public readonly float MidBendWeight;
        public readonly float TipBendWeight;
        public readonly bool IsMirroredHalf;

        public AppendageActiveVertex(
            int vertexIndex,
            Vector3 bindPosition,
            float rootBendWeight,
            float midBendWeight,
            float tipBendWeight,
            bool isMirroredHalf = false)
        {
            VertexIndex = vertexIndex;
            BindPosition = bindPosition;
            RootBendWeight = rootBendWeight;
            MidBendWeight = midBendWeight;
            TipBendWeight = tipBendWeight;
            IsMirroredHalf = isMirroredHalf;
        }
    }

    public readonly record struct AppendageTopologyKey(
        AppendageKind Kind,
        int CustomRigId,
        int FacingInt,
        int WidthMilli,
        int HeightMilli,
        bool Flipped)
    {
        public static AppendageTopologyKey Create(AppendageKind kind, int customRigId, Rot4 facing, Vector2 size, bool flipped)
        {
            return new AppendageTopologyKey(
                kind,
                customRigId,
                facing.AsInt,
                Mathf.RoundToInt(size.x * 1000f),
                Mathf.RoundToInt(size.y * 1000f),
                flipped);
        }
    }

    /// <summary>
    /// 15x15 subdivided 2D skinned mesh topology with a 3-joint curvilinear chain (Root -> Mid -> Distal -> Tip)
    /// supporting genuine S-curve travelling wave propagation, radial-hub multi-tentacle weighting, and length-preserving sweeps.
    /// </summary>
    public sealed class SoftAppendageTopology
    {
        private const int GridDivs = 15;
        private const float BackLiftTop = 0.0018292684f;
        private const float BackLiftBottomRight = 0.0007317074f;
        private const float MidPivotS = 0.36f;
        private const float DistalPivotS = 0.68f;

        private static readonly Dictionary<AppendageTopologyKey, SoftAppendageTopology> Cache = new();

        public readonly AppendageTopologyKey Key;
        public readonly AppendageRigSpec Spec;
        public readonly Rot4 Facing;
        public readonly Vector2 Size;
        public readonly bool Flipped;
        public readonly bool IsDualSymmetric;
        public readonly Mesh BindTemplateMesh;
        public readonly Vector3[] BindVertices;
        public readonly Vector3[] Normals;
        public readonly Vector2[] UVs;
        public readonly int[] Triangles;

        public readonly Vector2 RootPivotLocal;
        public readonly Vector2 MidPivotLocal;
        public readonly Vector2 DistalPivotLocal;
        public readonly Vector2 UnitAxisScreen;
        public readonly Vector2 UnitPerpScreen;

        public readonly Vector2 MirroredRootPivotLocal;
        public readonly Vector2 MirroredMidPivotLocal;
        public readonly Vector2 MirroredDistalPivotLocal;
        public readonly Vector2 MirroredUnitAxisScreen;
        public readonly Vector2 MirroredUnitPerpScreen;

        public readonly float LeverBoost;
        public readonly float MidRootBendFactor;
        public readonly float DistalRootBendFactor;
        public readonly float DistalMidBendFactor;
        public readonly AppendageActiveVertex[] ActiveVertices;
        public readonly Waylith.Graphics.Meshes.MeshBounds PaddedEngineBounds;

        private SoftAppendageTopology(
            AppendageTopologyKey key,
            AppendageRigSpec spec,
            Rot4 facing,
            Vector2 size,
            bool flipped)
        {
            Key = key;
            Spec = spec;
            Facing = facing;
            Size = size;
            Flipped = flipped;
            IsDualSymmetric = spec.IsDualSymmetric;

            Vector2 rootScreenUV = new Vector2(flipped ? (1f - spec.RootTexUV.x) : spec.RootTexUV.x, spec.RootTexUV.y);
            Vector2 tipScreenUV = new Vector2(flipped ? (1f - spec.TipTexUV.x) : spec.TipTexUV.x, spec.TipTexUV.y);
            float uvAxisLen = (tipScreenUV - rootScreenUV).magnitude;
            LeverBoost = Mathf.Clamp(0.22f / Mathf.Max(0.085f, uvAxisLen), 1.0f, 1.95f);

            RootPivotLocal = new Vector2((rootScreenUV.x - 0.5f) * size.x, (rootScreenUV.y - 0.5f) * size.y);
            Vector2 tipPivotLocal = new Vector2((tipScreenUV.x - 0.5f) * size.x, (tipScreenUV.y - 0.5f) * size.y);

            Vector2 axis = tipPivotLocal - RootPivotLocal;
            float axisLen = axis.magnitude;
            Vector2 unitAxis = axisLen > 1e-4f ? (axis / axisLen) : Vector2.up;
            UnitAxisScreen = unitAxis;
            UnitPerpScreen = new Vector2(-unitAxis.y, unitAxis.x);

            MidPivotLocal = RootPivotLocal + axis * MidPivotS;
            DistalPivotLocal = RootPivotLocal + axis * DistalPivotS;
            MidRootBendFactor = EvalRootBendCurve(MidPivotS);
            DistalRootBendFactor = EvalRootBendCurve(DistalPivotS);
            DistalMidBendFactor = EvalMidBendCurve(DistalPivotS);

            MirroredRootPivotLocal = new Vector2(-RootPivotLocal.x, RootPivotLocal.y);
            Vector2 mirTipLocal = new Vector2(-tipPivotLocal.x, tipPivotLocal.y);
            Vector2 mirAxis = mirTipLocal - MirroredRootPivotLocal;
            float mirLen = mirAxis.magnitude;
            Vector2 mirUnitAxis = mirLen > 1e-4f ? (mirAxis / mirLen) : Vector2.up;
            MirroredUnitAxisScreen = mirUnitAxis;
            MirroredUnitPerpScreen = new Vector2(-mirUnitAxis.y, mirUnitAxis.x);
            MirroredMidPivotLocal = MirroredRootPivotLocal + mirAxis * MidPivotS;
            MirroredDistalPivotLocal = MirroredRootPivotLocal + mirAxis * DistalPivotS;

            bool isRadialHub = spec.Kind == AppendageKind.CinderTentacle;
            bool isWingSlot = spec.Slot == AppendageSlot.LeftWing
                || spec.Slot == AppendageSlot.RightWing
                || spec.Slot == AppendageSlot.DualSymmetricWing;
            float perpInner = isWingSlot ? 1.30f : 0.95f;
            float perpOuter = isWingSlot ? 2.05f : 1.65f;

            Vector2 hubScreenUV = (facing == Rot4.South || facing == Rot4.North)
                ? new Vector2(0.500f, 0.395f)
                : new Vector2(flipped ? (1f - 0.515f) : 0.515f, 0.395f);

            int vertCount = GridDivs * GridDivs;
            BindVertices = new Vector3[vertCount];
            Normals = new Vector3[vertCount];
            UVs = new Vector2[vertCount];
            var activeList = new List<AppendageActiveVertex>(vertCount);

            for (int r = 0; r < GridDivs; r++)
            {
                float v = (float)r / (GridDivs - 1);
                for (int c = 0; c < GridDivs; c++)
                {
                    int idx = r * GridDivs + c;
                    float screenU = (float)c / (GridDivs - 1);
                    float texU = flipped ? (1f - screenU) : screenU;

                    float x = (screenU - 0.5f) * size.x;
                    float z = (v - 0.5f) * size.y;
                    float y = screenU <= v
                        ? v * BackLiftTop
                        : v * (BackLiftTop - BackLiftBottomRight) + screenU * BackLiftBottomRight;

                    var bindPos = new Vector3(x, y, z);
                    BindVertices[idx] = bindPos;
                    UVs[idx] = new Vector2(texU, v);
                    Normals[idx] = Vector3.up;

                    if (isRadialHub)
                    {
                        float distUv = (new Vector2(screenU, v) - hubScreenUV).magnitude;
                        float sRad = Mathf.Clamp(distUv / 0.255f, 0f, 1.25f);
                        float outerFade = 1f - SmootherStep(0.38f, 0.48f, distUv);
                        if (sRad > 0.12f && outerFade > 0.001f)
                        {
                            bool useMir = IsDualSymmetric && (RootPivotLocal.x <= 0f ? x > 0.01f : x < -0.01f);
                            float wRoot = EvalRootBendCurve(sRad) * outerFade;
                            float wMid = EvalMidBendCurve(sRad) * outerFade;
                            float wTip = EvalTipBendCurve(sRad) * outerFade;
                            if (wRoot > 0.0002f || wMid > 0.0002f || wTip > 0.0002f)
                            {
                                activeList.Add(new AppendageActiveVertex(idx, bindPos, wRoot, wMid, wTip, useMir));
                            }
                        }
                        continue;
                    }

                    if (axisLen > 1e-4f)
                    {
                        bool useMirrored = IsDualSymmetric && (RootPivotLocal.x <= 0f ? x > 0.005f : x < -0.005f);
                        if (IsDualSymmetric && Mathf.Abs(x) <= 0.005f)
                        {
                            continue;
                        }

                        Vector2 piv = useMirrored ? MirroredRootPivotLocal : RootPivotLocal;
                        Vector2 uAx = useMirrored ? mirUnitAxis : unitAxis;
                        Vector2 uPrp = useMirrored ? MirroredUnitPerpScreen : UnitPerpScreen;

                        Vector2 rel = new Vector2(x, z) - piv;
                        float s = Vector2.Dot(rel, uAx) / axisLen;
                        float perpDist = Mathf.Abs(Vector2.Dot(rel, uPrp)) / Mathf.Max(0.12f, axisLen);
                        float radialGate = 1f - SmootherStep(perpInner, perpOuter, perpDist);

                        if (s > 0.12f && radialGate > 0.001f)
                        {
                            float sClamped = Mathf.Clamp(s, 0f, 1.25f);
                            float wRoot = EvalRootBendCurve(sClamped) * radialGate;
                            float wMid = EvalMidBendCurve(sClamped) * radialGate;
                            float wTip = EvalTipBendCurve(sClamped) * radialGate;
                            if (wRoot > 0.0002f || wMid > 0.0002f || wTip > 0.0002f)
                            {
                                activeList.Add(new AppendageActiveVertex(idx, bindPos, wRoot, wMid, wTip, useMirrored));
                            }
                        }
                    }
                }
            }

            ActiveVertices = activeList.ToArray();

            int quadCount = (GridDivs - 1) * (GridDivs - 1);
            Triangles = new int[quadCount * 6];
            int t = 0;
            for (int r = 0; r < GridDivs - 1; r++)
            {
                int row0 = r * GridDivs;
                int row1 = (r + 1) * GridDivs;
                for (int c = 0; c < GridDivs - 1; c++)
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

            float padX = 0.80f * size.x;
            float padZ = 0.80f * size.y;
            PaddedEngineBounds = new Waylith.Graphics.Meshes.MeshBounds(-padX, -0.01f, -padZ, padX, 0.02f, padZ);

            BindTemplateMesh = new Mesh
            {
                name = $"EarTailBind_{spec.Kind}_{facing.AsInt}_{key.WidthMilli}x{key.HeightMilli}_{(flipped ? "F" : "N")}"
            };
            BindTemplateMesh.vertices = BindVertices;
            BindTemplateMesh.uv = UVs;
            BindTemplateMesh.normals = Normals;
            BindTemplateMesh.SetTriangles(Triangles, 0, calculateBounds: true);
            EarTailRuntimeRegistry.RegisterDynamicMeshMeta(BindTemplateMesh, Size, Flipped);
        }

        public static void ClearCache()
        {
            Cache.Clear();
        }

        public static SoftAppendageTopology GetOrCreate(AppendageRigSpec spec, Rot4 facing, Vector2 size, bool flipped)
        {
            AppendageTopologyKey key = AppendageTopologyKey.Create(spec.Kind, spec.CustomRigId, facing, size, flipped);
            if (!Cache.TryGetValue(key, out SoftAppendageTopology topo))
            {
                topo = new SoftAppendageTopology(key, spec, facing, size, flipped);
                Cache[key] = topo;
            }
            return topo;
        }

        public Mesh CreateDynamicMeshInstance(int pawnId, int slotIndex)
        {
            var mesh = new Mesh
            {
                name = $"EarTailDyn_{pawnId}_{Key.Kind}_{Key.FacingInt}_{slotIndex}"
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

        private static float EvalRootBendCurve(float s)
        {
            return SmootherStep(0.12f, 0.54f, s);
        }

        private static float EvalMidBendCurve(float s)
        {
            return SmootherStep(0.32f, 0.78f, s);
        }

        private static float EvalTipBendCurve(float s)
        {
            return SmootherStep(0.58f, 1.05f, s);
        }

        public static float SmootherStep(float edge0, float edge1, float x)
        {
            float denom = edge1 - edge0;
            if (Mathf.Abs(denom) < 1e-6f)
            {
                return x >= edge1 ? 1f : 0f;
            }
            float t = Mathf.Clamp01((x - edge0) / denom);
            return t * t * t * (t * (t * 6f - 15f) + 10f);
        }
    }
}
