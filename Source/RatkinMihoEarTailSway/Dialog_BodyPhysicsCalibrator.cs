using System;
using System.Collections;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Text;
using BodySoftPhysics;
using RimWorld;
using UnityEngine;
using Verse;
using Verse.Sound;

namespace RatkinMihoEarTailSway
{
    /// <summary>
    /// PUA-inspired 3-column in-game Calibration Workbench for Chest UV Envelopes (BodyPhysicsPatchDef)
    /// and Appendage Rigs (AppendagePhysicsPatchDef).
    /// Left: Target/Part hierarchy with search filter.
    /// Center: Dual-mode viewport (UV Envelope/Bone Editor + Live 512px PortraitsCache Pawn Preview)
    ///         with floating bottom facing/zoom/grid overlay bar.
    /// Right: Parameter inspector, hot-reload save, clipboard XML copy, and file export.
    /// </summary>
    public sealed class Dialog_BodyPhysicsCalibrator : Window
    {
        public static Pawn ActiveLivePreviewPawn { get; internal set; }
        public static bool ActiveLivePreviewAnimate { get; internal set; }

        public static bool IsLivePreviewAnimating(Pawn pawn)
            => ActiveLivePreviewAnimate && pawn != null && ReferenceEquals(pawn, ActiveLivePreviewPawn);
        private enum ViewMode
        {
            UvCanvas = 0,
            LivePawn = 1,
        }

        private enum DragHandle
        {
            None = 0,
            ChestSouthTop,
            ChestSouthBot,
            ChestSouthOuter,
            ChestSouthInner,
            ChestSouthCenter,
            ChestSouthPivot,
            ChestSideTop,
            ChestSideBot,
            ChestSideWall,
            ChestSideTip,
            ChestSidePivot,
            AppendageRoot,
            AppendageTip,
        }

        private sealed class PartRow
        {
            public bool IsCategory;
            public bool IsChest;
            public string Label;
            public Color ColorHint;
            public string TexPath;
            public string PartName;
            public AppendageKind BuiltInKind;
            public Graphic Graphic;
        }

        private readonly EarTailSwaySettings settings;
        private readonly List<ThingDef> humanlikeRaces = new();
        private readonly List<BodyTypeDef> bodyTypes = new();
        private readonly List<PartRow> allPartRows = new();
        private readonly List<PartRow> filteredPartRows = new();
        private readonly List<string> bodyPathScratch = new();

        private ThingDef selectedRace;
        private BodyTypeDef selectedBodyType;
        private Pawn pickedPawn;
        private PartRow selectedPart;
        private string lastResolvedTexPath = string.Empty;
        private ViewMode viewMode = ViewMode.UvCanvas;
        private Rot4 previewFacing = Rot4.South;
        private float previewZoom = 1.4f;
        private bool showGrid = true;
        private bool animatePreview = true;
        private string searchFilter = string.Empty;

        private UserChestCalibration chestDraft = new();
        private UserAppendageCalibration appendageDraft = new();

        private DragHandle activeDrag = DragHandle.None;
        private Vector2 leftScrollPos;
        private Vector2 rightScrollPos;
        private int lastLivePortraitFrame = -1;
        private RenderTexture previewRT;
        private Material previewMat;
        private Vector2[] deformedGrid;

        private static readonly Color CanvasBg = new(0.14f, 0.14f, 0.15f, 1f);
        private static readonly Color GridLineColor = new(1f, 1f, 1f, 0.06f);
        private static readonly Color EnvBoxColor = new(0.12f, 0.95f, 0.55f, 0.95f);
        private static readonly Color EnvSideColor = new(0.15f, 0.82f, 1f, 0.95f);
        private static readonly Color CenterHandleColor = new(1f, 0.30f, 0.42f, 1f);
        private static readonly Color PivotHandleColor = new(0.20f, 0.92f, 1f, 1f);
        private static readonly Color TipHandleColor = new(1f, 0.62f, 0.18f, 1f);
        private static readonly Color UnderbustLineColor = new(1f, 0.85f, 0.22f, 0.85f);
        private static readonly Color MutedColor = new(0.68f, 0.71f, 0.76f, 1f);

        private bool IsChestSelected => selectedPart == null || selectedPart.IsChest;

        public Dialog_BodyPhysicsCalibrator(EarTailSwaySettings settings)
        {
            this.settings = settings;
            doCloseX = true;
            draggable = false;
            preventCameraMotion = true;
            absorbInputAroundWindow = false;
            closeOnClickedOutside = false;
            forcePause = false;

            PopulateCatalogs();
            if (!TryPickSelectedPawn(silent: true))
            {
                selectedRace = ThingDefOf.Human ?? (humanlikeRaces.Count > 0 ? humanlikeRaces[0] : null);
                selectedBodyType = BodyTypeDefOf.Female ?? (bodyTypes.Count > 0 ? bodyTypes[0] : null);
                LoadChestDraftForCurrentTarget();
                RebuildPartList();
            }
        }

        private static readonly bool DemoKiiroEarByCli = Array.Exists(
            Environment.GetCommandLineArgs(),
            a => string.Equals(a, "-bodyphysics-demo-kiiro-ear", StringComparison.OrdinalIgnoreCase));
        private float demoStartTime = -1f;
        private float demoBaseSouthTipU;
        private float demoBaseSouthTipV;
        private float demoBaseSideTipU;
        private float demoBaseSideTipV;

        public override Vector2 InitialSize => new(1200f, 820f);

        public override void PostOpen()
        {
            base.PostOpen();
            if (DemoKiiroEarByCli)
            {
                SetupKiiroEarDemo();
                return;
            }
            if (settings != null && !settings.calibratorHelpShown)
            {
                settings.calibratorHelpShown = true;
                EarTailSwayMod.Instance?.WriteSettings();
                Find.WindowStack.Add(new Dialog_CalibratorHelp());
            }
        }

        private void SetupKiiroEarDemo()
        {
            ThingDef kiiro = humanlikeRaces.Find(r => string.Equals(r.defName, "Kiiro_Race", StringComparison.OrdinalIgnoreCase))
                ?? humanlikeRaces.Find(r => r.defName.IndexOf("Kiiro", StringComparison.OrdinalIgnoreCase) >= 0);
            if (kiiro != null)
            {
                selectedRace = kiiro;
                pickedPawn = FindLivePawnForRace(kiiro, null);
                LoadChestDraftForCurrentTarget();
                RebuildPartList();
            }

            PartRow earRow = allPartRows.Find(r => !r.IsCategory && !r.IsChest
                && ((r.TexPath != null && r.TexPath.IndexOf("Ear", StringComparison.OrdinalIgnoreCase) >= 0)
                    || (r.Label != null && r.Label.IndexOf("Ear", StringComparison.OrdinalIgnoreCase) >= 0)));
            if (earRow != null)
            {
                SelectPartRow(earRow);
            }

            previewFacing = Rot4.South;
            previewZoom = 1.65f;
            animatePreview = true;
            demoBaseSouthTipU = appendageDraft.southTipU;
            demoBaseSouthTipV = appendageDraft.southTipV;
            demoBaseSideTipU = appendageDraft.sideTipU;
            demoBaseSideTipV = appendageDraft.sideTipV;
            demoStartTime = Time.realtimeSinceStartup;
        }

        private void StepKiiroEarDemo()
        {
            if (!DemoKiiroEarByCli || demoStartTime < 0f || IsChestSelected) return;
            float t = (Time.realtimeSinceStartup - demoStartTime) % 6.0f;
            if (t < 1.2f)
            {
                previewFacing = Rot4.South;
                appendageDraft.maxTipDeg = 14f;
                appendageDraft.southTipU = demoBaseSouthTipU;
                appendageDraft.southTipV = demoBaseSouthTipV;
            }
            else if (t < 3.2f)
            {
                previewFacing = Rot4.South;
                float u = Mathf.SmoothStep(0f, 1f, (t - 1.2f) / 2.0f);
                appendageDraft.maxTipDeg = Mathf.Lerp(14f, 28f, u);
                appendageDraft.southTipU = Mathf.Clamp01(demoBaseSouthTipU - 0.035f * Mathf.Sin(u * Mathf.PI));
                appendageDraft.southTipV = Mathf.Clamp01(demoBaseSouthTipV + 0.045f * u);
            }
            else if (t < 4.8f)
            {
                previewFacing = Rot4.East;
                float u = Mathf.SmoothStep(0f, 1f, (t - 3.2f) / 1.6f);
                appendageDraft.maxTipDeg = 26f;
                appendageDraft.sideTipU = Mathf.Clamp01(demoBaseSideTipU + 0.03f * Mathf.Sin(u * Mathf.PI));
                appendageDraft.sideTipV = Mathf.Clamp01(demoBaseSideTipV + 0.035f * u);
            }
            else
            {
                previewFacing = Rot4.South;
                appendageDraft.maxTipDeg = 28f;
                appendageDraft.southTipU = demoBaseSouthTipU;
                appendageDraft.southTipV = Mathf.Clamp01(demoBaseSouthTipV + 0.045f);
            }
        }

        public override void PostClose()
        {
            base.PostClose();
            ActiveLivePreviewAnimate = false;
            if (ActiveLivePreviewPawn != null)
            {
                PortraitsCache.SetDirty(ActiveLivePreviewPawn);
                ActiveLivePreviewPawn = null;
            }
            if (previewRT != null)
            {
                previewRT.Release();
                UnityEngine.Object.Destroy(previewRT);
                previewRT = null;
            }
            if (previewMat != null)
            {
                UnityEngine.Object.Destroy(previewMat);
                previewMat = null;
            }
        }
        private void PopulateCatalogs()
        {
            humanlikeRaces.Clear();
            List<ThingDef> allThings = DefDatabase<ThingDef>.AllDefsListForReading;
            if (allThings != null)
            {
                for (int i = 0; i < allThings.Count; i++)
                {
                    ThingDef td = allThings[i];
                    if (td?.race != null
                        && td.race.Humanlike
                        && !td.race.Animal
                        && !td.race.IsMechanoid
                        && !td.race.IsAnomalyEntity
                        && !td.race.herdAnimal
                        && !td.race.packAnimal
                        && !string.Equals(td.race.renderTree?.defName, "Animal", StringComparison.OrdinalIgnoreCase))
                    {
                        humanlikeRaces.Add(td);
                    }
                }
                humanlikeRaces.Sort((a, b) =>
                {
                    if (a == ThingDefOf.Human && b != ThingDefOf.Human) return -1;
                    if (b == ThingDefOf.Human && a != ThingDefOf.Human) return 1;
                    return string.Compare(a.LabelCap.ToString(), b.LabelCap.ToString(), StringComparison.OrdinalIgnoreCase);
                });
            }

            bodyTypes.Clear();
            List<BodyTypeDef> allBts = DefDatabase<BodyTypeDef>.AllDefsListForReading;
            if (allBts != null)
            {
                bodyTypes.AddRange(allBts);
                bodyTypes.Sort((a, b) => string.Compare(a.defName, b.defName, StringComparison.OrdinalIgnoreCase));
            }
        }

        private bool TryPickSelectedPawn(bool silent)
        {
            Pawn candidate = null;
            if (Current.ProgramState == ProgramState.Playing && Find.Selector != null)
            {
                candidate = Find.Selector.SingleSelectedThing as Pawn;
                if (candidate == null && Find.Selector.SelectedPawns != null && Find.Selector.SelectedPawns.Count > 0)
                {
                    candidate = Find.Selector.SelectedPawns[0];
                }
            }

            if (candidate == null || candidate.def?.race == null || !candidate.def.race.Humanlike)
            {
                if (!silent)
                {
                    Messages.Message("EarTailSway_Calib_NoPawnSelected".Translate(), MessageTypeDefOf.RejectInput, historical: false);
                }
                return false;
            }

            pickedPawn = candidate;
            selectedRace = candidate.def;
            selectedBodyType = candidate.story?.bodyType ?? BodyTypeDefOf.Female;
            LoadChestDraftForCurrentTarget();
            RebuildPartList();

            if (!silent)
            {
                Messages.Message("EarTailSway_Calib_PickedPawn".Translate(candidate.LabelShortCap, selectedRace.defName), MessageTypeDefOf.NeutralEvent, historical: false);
            }
            return true;
        }

        private void LoadChestDraftForCurrentTarget()
        {
            string rName = selectedRace?.defName ?? "Human";
            string btName = selectedBodyType?.defName ?? "Female";

            UserChestCalibration existing = FindUserChestCalibration(rName, btName);
            if (existing != null)
            {
                chestDraft = existing.Clone();
                return;
            }

            chestDraft = new UserChestCalibration
            {
                raceDefName = rName,
                bodyTypeDefName = btName,
            };

            BodyPhysicsPatchRegistry.TryGetResolvedEnvelopeFor(rName, btName, out ChestEnvelopeSpec spec, out float amp, out float zeta);
            chestDraft.CopyFromSpec(spec, amp, zeta);
            chestDraft.useManualPivot = false;
        }

        private void RebuildPartList()
        {
            allPartRows.Clear();

            // Category 1: Chest
            allPartRows.Add(new PartRow
            {
                IsCategory = true,
                Label = "EarTailSway_Calib_TabChest".Translate(),
            });

            var chestRow = new PartRow
            {
                IsChest = true,
                Label = $"[Body] {selectedBodyType?.defName ?? "Female"}",
                ColorHint = new Color(1f, 0.72f, 0.82f),
            };
            allPartRows.Add(chestRow);

            // Category 2: Appendages
            allPartRows.Add(new PartRow
            {
                IsCategory = true,
                Label = "EarTailSway_Calib_TabAppendage".Translate(),
            });

            var seenPaths = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

            // Live pawn render tree scan
            if (pickedPawn != null && pickedPawn.def == selectedRace && pickedPawn.Drawer?.renderer?.renderTree?.rootNode != null)
            {
                var stack = new Stack<PawnRenderNode>();
                stack.Push(pickedPawn.Drawer.renderer.renderTree.rootNode);
                while (stack.Count > 0)
                {
                    PawnRenderNode node = stack.Pop();
                    if (node == null) continue;
                    if (node.children != null)
                    {
                        for (int i = 0; i < node.children.Length; i++)
                        {
                            if (node.children[i] != null) stack.Push(node.children[i]);
                        }
                    }

                    if (node is PawnRenderNode_Body || node is PawnRenderNode_Head || node is PawnRenderNode_Hair || node is PawnRenderNode_Apparel || node.apparel != null)
                    {
                        continue;
                    }

                    string texPath = node.Props?.texPath;
                    string partName = node.gene?.def?.defName;
                    bool isHar = false;
                    if (HarBridge.IsBodyAddonNode(node) && HarBridge.TryGetAddonFromNode(node, out object addon))
                    {
                        isHar = true;
                        string ap = HarBridge.GetAddonPath(addon);
                        if (!string.IsNullOrEmpty(ap)) texPath = ap;
                        HarBridge.TryGetAddonConditionBodyPart(addon, out string pn, out _);
                        if (!string.IsNullOrEmpty(pn)) partName = pn;
                    }

                    Graphic graphic = node.PrimaryGraphic;
                    if (string.IsNullOrEmpty(texPath) && graphic != null)
                    {
                        texPath = graphic.path;
                    }

                    if (string.IsNullOrEmpty(texPath) || !seenPaths.Add(texPath))
                    {
                        continue;
                    }

                    AppendageKind kind = AppendageRigCatalog.ClassifyNode(node, graphic?.MatSouth);
                    string prefix = isHar ? "[HAR] " : (node.gene != null ? "[Gene] " : "[Node] ");
                    allPartRows.Add(new PartRow
                    {
                        IsChest = false,
                        Label = prefix + Path.GetFileName(texPath),
                        ColorHint = isHar ? new Color(0.95f, 0.62f, 0.35f) : (node.gene != null ? new Color(0.55f, 0.92f, 0.55f) : new Color(0.55f, 0.85f, 1f)),
                        TexPath = texPath,
                        PartName = partName ?? string.Empty,
                        BuiltInKind = kind,
                        Graphic = graphic,
                    });
                }
            }

            // HAR bodyAddons from ThingDef (works even from main menu!)
            if (selectedRace != null && HarBridge.IsAvailable)
            {
                IList addons = HarBridge.GetThingDefBodyAddons(selectedRace);
                if (addons != null)
                {
                    for (int i = 0; i < addons.Count; i++)
                    {
                        object addon = addons[i];
                        string path = HarBridge.GetAddonPath(addon);
                        if (string.IsNullOrEmpty(path) || !seenPaths.Add(path))
                        {
                            continue;
                        }

                        HarBridge.TryGetAddonConditionBodyPart(addon, out string partName, out _);
                        AppendageKind kind = AppendageRigCatalog.ClassifyBodyAddonDef(addon);
                        string addonName = HarBridge.GetAddonName(addon);
                        string label = !string.IsNullOrEmpty(addonName)
                            ? $"[HAR] {addonName}"
                            : $"[HAR] {Path.GetFileName(path)}";

                        allPartRows.Add(new PartRow
                        {
                            IsChest = false,
                            Label = label,
                            ColorHint = new Color(0.95f, 0.62f, 0.35f),
                            TexPath = path,
                            PartName = partName ?? string.Empty,
                            BuiltInKind = kind,
                            Graphic = TryLoadMultiGraphic(path),
                        });
                    }
                }
            }

            // Always offer a manual custom appendage entry at bottom
            allPartRows.Add(new PartRow
            {
                IsChest = false,
                Label = "[Custom] " + "EarTailSway_Calib_ManualAppendage".Translate(),
                ColorHint = new Color(0.75f, 0.65f, 1f),
                TexPath = string.Empty,
                PartName = string.Empty,
                BuiltInKind = AppendageKind.None,
                Graphic = null,
            });

            selectedPart = chestRow;
            ApplyPartFilter();
        }

        private void ApplyPartFilter()
        {
            filteredPartRows.Clear();
            bool hasFilter = !string.IsNullOrWhiteSpace(searchFilter);
            for (int i = 0; i < allPartRows.Count; i++)
            {
                PartRow row = allPartRows[i];
                if (row.IsCategory || !hasFilter
                    || row.Label.IndexOf(searchFilter, StringComparison.OrdinalIgnoreCase) >= 0
                    || (!string.IsNullOrEmpty(row.TexPath) && row.TexPath.IndexOf(searchFilter, StringComparison.OrdinalIgnoreCase) >= 0))
                {
                    filteredPartRows.Add(row);
                }
            }
        }

        private void SelectPartRow(PartRow row)
        {
            if (row == null || row.IsCategory) return;
            selectedPart = row;
            activeDrag = DragHandle.None;
            if (row.IsChest)
            {
                LoadChestDraftForCurrentTarget();
            }
            else
            {
                LoadAppendageDraftForRow(row);
            }
        }

        private void LoadAppendageDraftForRow(PartRow row)
        {
            string rName = selectedRace?.defName ?? string.Empty;
            UserAppendageCalibration existing = FindUserAppendageCalibration(rName, row.TexPath);
            if (existing != null)
            {
                appendageDraft = existing.Clone();
                return;
            }

            appendageDraft = new UserAppendageCalibration
            {
                raceDefName = rName,
                texPathContains = row.TexPath ?? string.Empty,
                partNameContains = row.PartName ?? string.Empty,
                enabled = true,
            };

            if (row.BuiltInKind != AppendageKind.None && row.BuiltInKind != AppendageKind.CustomXmlAppendage)
            {
                AppendageRigSpec sSouth = AppendageRigCatalog.ResolveSpec(row.BuiltInKind, Rot4.South, false);
                AppendageRigSpec sNorth = AppendageRigCatalog.ResolveSpec(row.BuiltInKind, Rot4.North, false);
                AppendageRigSpec sEast = AppendageRigCatalog.ResolveSpec(row.BuiltInKind, Rot4.East, false);

                AppendageRigSpec refSpec = sSouth.IsValid ? sSouth : (sEast.IsValid ? sEast : sNorth);
                if (refSpec.IsValid)
                {
                    appendageDraft.slot = refSpec.Slot;
                    appendageDraft.isDualSymmetric = refSpec.IsDualSymmetric;
                    appendageDraft.maxRootDeg = refSpec.MaxRootRad * Mathf.Rad2Deg;
                    appendageDraft.maxTipDeg = refSpec.MaxTipRad * Mathf.Rad2Deg;
                }

                appendageDraft.southEnabled = sSouth.IsValid;
                if (sSouth.IsValid)
                {
                    appendageDraft.southRootU = sSouth.RootTexUV.x;
                    appendageDraft.southRootV = sSouth.RootTexUV.y;
                    appendageDraft.southTipU = sSouth.TipTexUV.x;
                    appendageDraft.southTipV = sSouth.TipTexUV.y;
                }

                appendageDraft.northEnabled = sNorth.IsValid;
                if (sNorth.IsValid)
                {
                    appendageDraft.northRootU = sNorth.RootTexUV.x;
                    appendageDraft.northRootV = sNorth.RootTexUV.y;
                    appendageDraft.northTipU = sNorth.TipTexUV.x;
                    appendageDraft.northTipV = sNorth.TipTexUV.y;
                }

                appendageDraft.sideEnabled = sEast.IsValid;
                if (sEast.IsValid)
                {
                    appendageDraft.sideRootU = sEast.RootTexUV.x;
                    appendageDraft.sideRootV = sEast.RootTexUV.y;
                    appendageDraft.sideTipU = sEast.TipTexUV.x;
                    appendageDraft.sideTipV = sEast.TipTexUV.y;
                }
            }
        }

        public override void DoWindowContents(Rect inRect)
        {
            // Keep live preview pawn hook active only while LivePawn mode is open
            ActiveLivePreviewPawn = (viewMode == ViewMode.LivePawn && pickedPawn != null && !pickedPawn.Destroyed)
                ? pickedPawn
                : null;
            ActiveLivePreviewAnimate = ActiveLivePreviewPawn != null && animatePreview;
            StepKiiroEarDemo();
            Text.Font = GameFont.Medium;
            string titleTarget = pickedPawn != null
                ? $"{pickedPawn.LabelShortCap} ({selectedRace?.defName})"
                : (selectedRace != null ? $"{selectedRace.LabelCap} ({selectedRace.defName})" : string.Empty);
            Widgets.Label(new Rect(inRect.x, inRect.y, inRect.width - 310f, 34f), $"{"EarTailSway_Calib_Title".Translate()} — {titleTarget}".Truncate(inRect.width - 310f));
            Text.Font = GameFont.Small;

            // Pick Selected Pawn & Help buttons pinned top-right (left of Close X)
            if (Widgets.ButtonText(new Rect(inRect.xMax - 294f, inRect.y + 2f, 150f, 26f), "EarTailSway_Calib_PickSelected".Translate()))
            {
                SoundDefOf.Click.PlayOneShotOnCamera();
                TryPickSelectedPawn(silent: false);
            }

            Color prevHelpColor = GUI.color;
            GUI.color = new Color(0.65f, 0.90f, 1f, 1f);
            if (Widgets.ButtonText(new Rect(inRect.xMax - 136f, inRect.y + 2f, 106f, 26f), "EarTailSway_Calib_HelpBtn".Translate()))
            {
                SoundDefOf.Click.PlayOneShotOnCamera();
                Find.WindowStack.Add(new Dialog_CalibratorHelp());
            }
            GUI.color = prevHelpColor;
            // 3-Column PUA Workbench Layout: Left (280px) | Center (flexible) | Right (360px)
            Rect mainRect = new(inRect.x, inRect.y + 40f, inRect.width, inRect.height - 40f);
            const float leftWidth = 280f;
            const float rightWidth = 360f;
            const float margin = 10f;

            Rect leftPanel = new(mainRect.x, mainRect.y, leftWidth, mainRect.height);
            Rect centerPanel = new(leftPanel.xMax + margin, mainRect.y, mainRect.width - leftWidth - rightWidth - margin * 2f, mainRect.height);
            Rect rightPanel = new(centerPanel.xMax + margin, mainRect.y, rightWidth, mainRect.height);

            DoLeftPanel(leftPanel);
            DoCenterPanel(centerPanel);
            DoRightPanel(rightPanel);
        }

        private void DoLeftPanel(Rect rect)
        {
            Widgets.DrawMenuSection(rect);
            Rect inner = rect.ContractedBy(8f);
            float y = inner.y;

            // Race selector
            string raceLabel = selectedRace != null ? $"{selectedRace.LabelCap} ({selectedRace.defName})" : "EarTailSway_Calib_SelectRace".Translate().ToString();
            if (Widgets.ButtonText(new Rect(inner.x, y, inner.width, 28f), raceLabel.Truncate(inner.width - 12f)))
            {
                var opts = new List<FloatMenuOption>(humanlikeRaces.Count);
                for (int i = 0; i < humanlikeRaces.Count; i++)
                {
                    ThingDef td = humanlikeRaces[i];
                    opts.Add(new FloatMenuOption($"{td.LabelCap} ({td.defName})", () =>
                    {
                        selectedRace = td;
                        if (pickedPawn == null || pickedPawn.def != td)
                        {
                            pickedPawn = FindLivePawnForRace(td, null);
                        }

                        List<BodyTypeDef> raceBts = HarBridge.IsAvailable ? HarBridge.GetRaceBodyTypes(td) : null;
                        if (raceBts != null && raceBts.Count > 0 && (selectedBodyType == null || !raceBts.Contains(selectedBodyType)))
                        {
                            selectedBodyType = raceBts.Contains(BodyTypeDefOf.Female) ? BodyTypeDefOf.Female : raceBts[0];
                        }
                        else if (pickedPawn?.story?.bodyType != null)
                        {
                            selectedBodyType = pickedPawn.story.bodyType;
                        }

                        LoadChestDraftForCurrentTarget();
                        RebuildPartList();
                    }));
                }
                Find.WindowStack.Add(new FloatMenu(opts));
            }
            y += 32f;

            // BodyType selector (race-native HAR bodyTypes listed first with ★, then all BodyTypeDefs)
            string btLabel = $"{"EarTailSway_Calib_BodyType".Translate()}: {selectedBodyType?.defName ?? "Female"}";
            if (Widgets.ButtonText(new Rect(inner.x, y, inner.width, 26f), btLabel.Truncate(inner.width - 12f)))
            {
                List<BodyTypeDef> raceBts = (selectedRace != null && HarBridge.IsAvailable) ? HarBridge.GetRaceBodyTypes(selectedRace) : null;
                var opts = new List<FloatMenuOption>(bodyTypes.Count);
                var added = new HashSet<BodyTypeDef>();

                void AddBtOption(BodyTypeDef bt, bool isRaceNative)
                {
                    if (bt == null || !added.Add(bt)) return;
                    string optLabel = isRaceNative ? $"★ {bt.defName}" : bt.defName;
                    opts.Add(new FloatMenuOption(optLabel, () =>
                    {
                        selectedBodyType = bt;
                        LoadChestDraftForCurrentTarget();
                        if (allPartRows.Count > 1 && allPartRows[1].IsChest)
                        {
                            allPartRows[1].Label = $"[Body] {bt.defName}";
                        }
                    }));
                }

                if (raceBts != null)
                {
                    for (int i = 0; i < raceBts.Count; i++) AddBtOption(raceBts[i], isRaceNative: true);
                }
                for (int i = 0; i < bodyTypes.Count; i++) AddBtOption(bodyTypes[i], isRaceNative: false);

                Find.WindowStack.Add(new FloatMenu(opts));
            }
            y += 32f;

            // Search box (PUA style)
            string nextFilter = Widgets.TextField(new Rect(inner.x, y, inner.width, 26f), searchFilter);
            if (nextFilter != searchFilter)
            {
                searchFilter = nextFilter;
                ApplyPartFilter();
            }
            y += 32f;

            // Part hierarchy list
            Rect listRect = new(inner.x, y, inner.width, inner.yMax - y);
            Rect viewRect = new(0f, 0f, listRect.width - 16f, filteredPartRows.Count * 30f);

            Widgets.BeginScrollView(listRect, ref leftScrollPos, viewRect);
            float rowY = 0f;
            for (int i = 0; i < filteredPartRows.Count; i++)
            {
                PartRow row = filteredPartRows[i];
                Rect rowRect = new(0f, rowY, viewRect.width, 28f);

                if (row.IsCategory)
                {
                    Text.Font = GameFont.Tiny;
                    GUI.color = MutedColor;
                    Text.Anchor = TextAnchor.MiddleLeft;
                    Widgets.Label(new Rect(4f, rowY, viewRect.width - 8f, 28f), $"── {row.Label} ──");
                    Text.Anchor = TextAnchor.UpperLeft;
                    GUI.color = Color.white;
                    Text.Font = GameFont.Small;
                }
                else
                {
                    if (selectedPart == row) Widgets.DrawHighlightSelected(rowRect);
                    else Widgets.DrawHighlightIfMouseover(rowRect);

                    if (Widgets.ButtonInvisible(rowRect))
                    {
                        SoundDefOf.Click.PlayOneShotOnCamera();
                        SelectPartRow(row);
                    }

                    Rect chipRect = new(6f, rowY + 6f, 14f, 16f);
                    GUI.color = row.ColorHint;
                    GUI.DrawTexture(chipRect, BaseContent.WhiteTex);
                    GUI.color = Color.white;

                    Text.Anchor = TextAnchor.MiddleLeft;
                    Rect lblRect = new(chipRect.xMax + 6f, rowY, viewRect.width - chipRect.xMax - 10f, 28f);
                    Widgets.Label(lblRect, row.Label.Truncate(lblRect.width));
                    Text.Anchor = TextAnchor.UpperLeft;
                }

                rowY += 30f;
            }
            Widgets.EndScrollView();
        }

        private void DoCenterPanel(Rect rect)
        {
            Widgets.DrawMenuSection(rect);
            Rect inner = rect.ContractedBy(4f);

            // Top Toolbar (PUA style)
            Rect toolbarRect = new(inner.x + 6f, inner.y + 6f, inner.width - 12f, 28f);
            float curX = toolbarRect.x;

            DrawToggleButton(new Rect(curX, toolbarRect.y, 124f, 26f), "EarTailSway_Calib_ModeUv".Translate(), viewMode == ViewMode.UvCanvas, () =>
            {
                viewMode = ViewMode.UvCanvas;
                activeDrag = DragHandle.None;
            });
            curX += 130f;

            bool canLive = pickedPawn != null && !pickedPawn.Destroyed;
            Color prev = GUI.color;
            if (!canLive) GUI.color = MutedColor;
            DrawToggleButton(new Rect(curX, toolbarRect.y, 134f, 26f), "EarTailSway_Calib_ModeLive".Translate(), viewMode == ViewMode.LivePawn, () =>
            {
                if (canLive)
                {
                    viewMode = ViewMode.LivePawn;
                    activeDrag = DragHandle.None;
                    PortraitsCache.SetDirty(pickedPawn);
                }
                else
                {
                    Messages.Message("EarTailSway_Calib_NeedPickedPawnForLive".Translate(), MessageTypeDefOf.RejectInput, historical: false);
                }
            });
            GUI.color = prev;

            Rect animRect = new(toolbarRect.xMax - 126f, toolbarRect.y + 2f, 126f, 24f);
            Widgets.CheckboxLabeled(animRect, "EarTailSway_Calib_AnimatePreview".Translate(), ref animatePreview);

            // Viewport below toolbar
            Rect viewport = new(inner.x, toolbarRect.yMax + 6f, inner.width, inner.yMax - toolbarRect.yMax - 6f);
            Widgets.DrawBoxSolid(viewport, CanvasBg);

            if (showGrid)
            {
                DrawPuaGrid(viewport);
            }

            // Active interaction region excludes bottom 56px floating overlay bar
            Rect contentVp = new(viewport.x + 8f, viewport.y + 8f, viewport.width - 16f, viewport.height - 64f);
            float sqSize = Mathf.Min(contentVp.width, contentVp.height);
            Rect sqViewport = new(contentVp.x + (contentVp.width - sqSize) * 0.5f, contentVp.y + (contentVp.height - sqSize) * 0.5f, sqSize, sqSize);

            if (viewMode == ViewMode.LivePawn && canLive)
            {
                DrawLivePawnPreview(sqViewport);
            }
            else
            {
                DrawUvCalibrationCanvas(sqViewport);
            }

            // Bottom Floating Translucent Controls Overlay (identical to PUA PawnPreviewRenderer controls!)
            Rect controlsRect = new(inner.x + 8f, inner.yMax - 48f, inner.width - 16f, 40f);
            Widgets.DrawBoxSolid(controlsRect, new Color(0f, 0f, 0f, 0.65f));
            float cx = controlsRect.x + 6f;

            if (Widgets.ButtonText(new Rect(cx, controlsRect.y + 5f, 34f, 30f), "◀"))
            {
                previewFacing = previewFacing.Rotated(RotationDirection.Counterclockwise);
                activeDrag = DragHandle.None;
                if (pickedPawn != null) PortraitsCache.SetDirty(pickedPawn);
            }
            cx += 38f;

            Text.Anchor = TextAnchor.MiddleCenter;
            GUI.color = Color.cyan;
            Widgets.Label(new Rect(cx, controlsRect.y + 5f, 74f, 30f), GetFacingLabel(previewFacing));
            GUI.color = Color.white;
            Text.Anchor = TextAnchor.UpperLeft;
            cx += 78f;
            if (Widgets.ButtonText(new Rect(cx, controlsRect.y + 5f, 34f, 30f), "▶"))
            {
                previewFacing = previewFacing.Rotated(RotationDirection.Clockwise);
                activeDrag = DragHandle.None;
                if (pickedPawn != null) PortraitsCache.SetDirty(pickedPawn);
            }
            cx += 42f;

            if (Widgets.ButtonText(new Rect(cx, controlsRect.y + 5f, 56f, 30f), "EarTailSway_Calib_ResetView".Translate()))
            {
                previewZoom = 1.4f;
                previewFacing = Rot4.South;
                if (pickedPawn != null) PortraitsCache.SetDirty(pickedPawn);
            }
            cx += 62f;

            float zoomW = Mathf.Clamp(controlsRect.xMax - cx - 72f, 70f, 150f);
            float nextZoom = Widgets.HorizontalSlider(new Rect(cx, controlsRect.y + 10f, zoomW, 20f), previewZoom, 0.8f, 3.0f, false, $"{previewZoom:0.0}x");
            if (Mathf.Abs(nextZoom - previewZoom) > 0.01f)
            {
                previewZoom = nextZoom;
                if (pickedPawn != null) PortraitsCache.SetDirty(pickedPawn);
            }

            if (Widgets.ButtonText(new Rect(controlsRect.xMax - 64f, controlsRect.y + 5f, 58f, 30f), showGrid ? "EarTailSway_Calib_Grid".Translate() : "EarTailSway_Calib_Plain".Translate()))
            {
                showGrid = !showGrid;
            }
        }

        private void DrawPuaGrid(Rect rect)
        {
            GUI.BeginGroup(rect);
            float step = Mathf.Max(8f, 22f * previewZoom);
            for (float x = 0f; x < rect.width; x += step)
            {
                Widgets.DrawLine(new Vector2(x, 0f), new Vector2(x, rect.height), GridLineColor, 1f);
            }
            for (float y = 0f; y < rect.height; y += step)
            {
                Widgets.DrawLine(new Vector2(0f, y), new Vector2(rect.width, y), GridLineColor, 1f);
            }
            GUI.EndGroup();
        }

        private void DrawLivePawnPreview(Rect rect)
        {
            if (animatePreview && Time.frameCount != lastLivePortraitFrame)
            {
                lastLivePortraitFrame = Time.frameCount;
                PortraitsCache.SetDirty(pickedPawn);
            }

            RenderTexture portrait = PortraitsCache.Get(
                pickedPawn,
                new Vector2(512f, 512f),
                previewFacing,
                Vector3.zero,
                previewZoom,
                supersample: true,
                compensateForUIScale: true,
                renderHeadgear: true,
                renderClothes: true);
            if (portrait != null)
            {
                GUI.DrawTexture(rect, portrait, ScaleMode.ScaleToFit);
            }
        }

        private void DrawUvCalibrationCanvas(Rect sqVp)
        {
            float halfSpan = 0.5f / Mathf.Max(0.8f, previewZoom);
            float uMin = 0.5f - halfSpan;
            float uMax = 0.5f + halfSpan;
            float vMin = 0.5f - halfSpan;
            float vMax = 0.5f + halfSpan;

            Texture tex = ResolvePreviewTexture(out bool flipX);
            if (tex != null)
            {
                Texture drawTex = tex;
                if (animatePreview)
                {
                    if (Event.current.type == EventType.Repaint)
                    {
                        RenderDeformedPreviewToRT(tex);
                    }
                    if (previewRT != null)
                    {
                        drawTex = previewRT;
                    }
                }

                Rect uvCoords = flipX
                    ? new Rect(uMax, vMin, -(uMax - uMin), vMax - vMin)
                    : new Rect(uMin, vMin, uMax - uMin, vMax - vMin);
                GUI.DrawTextureWithTexCoords(sqVp, drawTex, uvCoords, alphaBlend: true);
            }
            else
            {
                Text.Anchor = TextAnchor.MiddleCenter;
                GUI.color = MutedColor;
                Widgets.Label(sqVp, "EarTailSway_Calib_NoTexture".Translate());
                GUI.color = Color.white;
                Text.Anchor = TextAnchor.UpperLeft;
            }

            if (IsChestSelected)
            {
                DrawAndHandleChestOverlay(sqVp, uMin, uMax, vMin, vMax);
            }
            else
            {
                DrawAndHandleAppendageOverlay(sqVp, uMin, uMax, vMin, vMax);
            }
            if (!string.IsNullOrEmpty(lastResolvedTexPath))
            {
                Text.Font = GameFont.Tiny;
                float badgeW = Mathf.Min(sqVp.width - 16f, Text.CalcSize(lastResolvedTexPath).x + 14f);
                Rect badge = new(sqVp.x + 8f, sqVp.y + 8f, badgeW, 20f);
                Widgets.DrawBoxSolid(badge, new Color(0f, 0f, 0f, 0.58f));
                GUI.color = MutedColor;
                Text.Anchor = TextAnchor.MiddleLeft;
                Widgets.Label(new Rect(badge.x + 6f, badge.y, badge.width - 12f, badge.height), lastResolvedTexPath.Truncate(badge.width - 12f));
                Text.Anchor = TextAnchor.UpperLeft;
                GUI.color = Color.white;
                Text.Font = GameFont.Small;
            }

            Widgets.DrawBox(sqVp, 1);
        }

        private void RenderDeformedPreviewToRT(Texture sourceTex)
        {
            if (sourceTex == null) return;

            if (previewRT == null || !previewRT.IsCreated())
            {
                previewRT = new RenderTexture(512, 512, 0, RenderTextureFormat.ARGB32)
                {
                    filterMode = FilterMode.Bilinear,
                    wrapMode = TextureWrapMode.Clamp,
                    useMipMap = false,
                    autoGenerateMips = false,
                };
                previewRT.Create();
            }

            if (previewMat == null)
            {
                Shader sh = ShaderDatabase.Transparent ?? Shader.Find("UI/Default") ?? Shader.Find("Sprites/Default");
                if (sh == null) return;
                previewMat = new Material(sh);
            }

            const int N = 28;
            int stride = N + 1;
            if (deformedGrid == null || deformedGrid.Length != stride * stride)
            {
                deformedGrid = new Vector2[stride * stride];
            }

            float phase = Time.realtimeSinceStartup * 7.5f;
            float invN = 1f / N;
            for (int iy = 0; iy <= N; iy++)
            {
                float v = iy * invN;
                int rowOff = iy * stride;
                for (int ix = 0; ix <= N; ix++)
                {
                    float u = ix * invN;
                    deformedGrid[rowOff + ix] = EvaluatePreviewVertexPos(u, v, phase);
                }
            }

            RenderTexture prevActive = RenderTexture.active;
            RenderTexture.active = previewRT;
            GL.Clear(clearDepth: false, clearColor: true, Color.clear);
            GL.PushMatrix();
            GL.LoadOrtho();

            previewMat.mainTexture = sourceTex;
            previewMat.color = Color.white;
            previewMat.SetPass(0);

            GL.Begin(GL.TRIANGLES);
            GL.Color(Color.white);
            for (int iy = 0; iy < N; iy++)
            {
                float v0 = iy * invN;
                float v1 = (iy + 1) * invN;
                int r0 = iy * stride;
                int r1 = (iy + 1) * stride;
                for (int ix = 0; ix < N; ix++)
                {
                    float u0 = ix * invN;
                    float u1 = (ix + 1) * invN;

                    Vector2 p00 = deformedGrid[r0 + ix];
                    Vector2 p10 = deformedGrid[r0 + ix + 1];
                    Vector2 p11 = deformedGrid[r1 + ix + 1];
                    Vector2 p01 = deformedGrid[r1 + ix];

                    GL.TexCoord2(u0, v0); GL.Vertex3(p00.x, p00.y, 0f);
                    GL.TexCoord2(u1, v0); GL.Vertex3(p10.x, p10.y, 0f);
                    GL.TexCoord2(u1, v1); GL.Vertex3(p11.x, p11.y, 0f);

                    GL.TexCoord2(u0, v0); GL.Vertex3(p00.x, p00.y, 0f);
                    GL.TexCoord2(u1, v1); GL.Vertex3(p11.x, p11.y, 0f);
                    GL.TexCoord2(u0, v1); GL.Vertex3(p01.x, p01.y, 0f);
                }
            }
            GL.End();
            GL.PopMatrix();
            RenderTexture.active = prevActive;
        }

        private Vector2 EvaluatePreviewVertexPos(float u, float v, float phase)
        {
            if (IsChestSelected)
            {
                bool isSide = previewFacing == Rot4.East || previewFacing == Rot4.West;
                return isSide ? EvaluateChestSideVertex(u, v, phase) : EvaluateChestSouthVertex(u, v, phase);
            }
            return EvaluateAppendageVertex(u, v, phase);
        }

        private Vector2 EvaluateChestSouthVertex(float u, float v, float phase)
        {
            if (!chestDraft.enabled || chestDraft.amplitudeScale <= 0.001f) return new Vector2(u, v);

            bool rightHalf = u > 0.5f;
            float uMir = rightHalf ? (1f - u) : u;

            float uOut = Mathf.Min(chestDraft.southUOuter, chestDraft.southUInner - 0.005f);
            float uIn = chestDraft.southUInner;
            float vBot = Mathf.Min(chestDraft.southVBot, chestDraft.southVTop - 0.005f);
            float vTop = chestDraft.southVTop;

            if (uMir <= uOut || uMir >= uIn || v <= vBot || v >= vTop) return new Vector2(u, v);

            float tx = (uMir - uOut) / (uIn - uOut);
            float ty = (v - vBot) / (vTop - vBot);

            float wx = Mathf.Sin(tx * Mathf.PI);
            float wy = Mathf.Sin(ty * Mathf.PI);
            float w = Mathf.Pow(Mathf.Clamp01(wx * wy), 0.75f);

            float amp = Mathf.Clamp(chestDraft.amplitudeScale, 0f, 2f);
            float s = Mathf.Sin(phase);
            float dy = s * 0.024f * amp * w;
            float duLocal = -s * 0.009f * amp * w * (tx - 0.5f) * 2f;
            float du = rightHalf ? -duLocal : duLocal;

            return new Vector2(u + du, v + dy);
        }

        private Vector2 EvaluateChestSideVertex(float u, float v, float phase)
        {
            if (!chestDraft.enabled || chestDraft.amplitudeScale <= 0.001f) return new Vector2(u, v);

            float wallU = chestDraft.sideWallU;
            float tipU = Mathf.Max(chestDraft.sideTipU, wallU + 0.01f);
            float outerFadeU = Mathf.Min(1f, tipU + 0.045f);
            float vLo = Mathf.Clamp01(chestDraft.sideVBot - chestDraft.sideUnderbustDrop);
            float vTop = Mathf.Max(chestDraft.sideVTop, vLo + 0.01f);

            if (u <= wallU || u >= outerFadeU || v <= vLo || v >= vTop) return new Vector2(u, v);

            float wx;
            if (u <= tipU)
            {
                float tx = (u - wallU) / (tipU - wallU);
                wx = Mathf.Sin(tx * Mathf.PI * 0.5f);
            }
            else
            {
                float tf = (outerFadeU - u) / Mathf.Max(0.005f, outerFadeU - tipU);
                wx = Mathf.Sin(tf * Mathf.PI * 0.5f);
            }

            float ty = (v - vLo) / (vTop - vLo);
            float wy = Mathf.Sin(ty * Mathf.PI);
            float w = Mathf.Pow(Mathf.Clamp01(wx * wy), 0.72f);

            float pU = chestDraft.useManualPivot ? chestDraft.pivotSideU : Mathf.Clamp01(wallU + 0.022f);
            float pV = chestDraft.useManualPivot ? chestDraft.pivotSideV : Mathf.Lerp(chestDraft.sideVBot, chestDraft.sideVTop, 0.72f);

            float amp = Mathf.Clamp(chestDraft.amplitudeScale, 0f, 2f);
            float s = Mathf.Sin(phase);
            float angle = s * 0.14f * amp * w;
            Vector2 rel = new(u - pU, v - pV);
            Vector2 rot = Rotate2D(rel, angle);
            float dy = s * 0.016f * amp * w;
            return new Vector2(pU + rot.x, pV + rot.y + dy);
        }

        private Vector2 EvaluateAppendageVertex(float u, float v, float phase)
        {
            if (!appendageDraft.enabled) return new Vector2(u, v);
            GetActiveAppendageFacingValues(out bool fEnabled, out float rootU, out float rootV, out float tipU, out float tipV);
            if (!fEnabled) return new Vector2(u, v);

            float swaySign = Mathf.Sin(phase * 0.72f);
            bool dualMirror = appendageDraft.isDualSymmetric && (previewFacing == Rot4.South || previewFacing == Rot4.North);
            if (dualMirror)
            {
                bool rootOnLeft = rootU <= 0.5f;
                bool vertOnRight = u > 0.5f;
                if (rootOnLeft == vertOnRight)
                {
                    rootU = 1f - rootU;
                    tipU = 1f - tipU;
                    swaySign = -swaySign;
                }
            }

            Vector2 root = new(rootU, rootV);
            Vector2 axis = new(tipU - rootU, tipV - rootV);
            float lenSq = axis.sqrMagnitude;
            if (lenSq < 0.0004f) return new Vector2(u, v);

            Vector2 rel = new(u - root.x, v - root.y);
            float proj = Vector2.Dot(rel, axis) / lenSq;
            if (proj <= -0.10f) return new Vector2(u, v);

            float t = Mathf.Clamp01(proj);
            float rootRamp = proj < 0f ? Mathf.Clamp01(1f + proj / 0.10f) * 0.15f : Mathf.Pow(t, 1.30f);
            float deg = Mathf.Lerp(appendageDraft.maxRootDeg * 0.35f, appendageDraft.maxTipDeg, rootRamp) * swaySign;
            if (proj < 0f) deg *= Mathf.Clamp01(1f + proj / 0.10f);

            Vector2 rot = Rotate2D(rel, deg * Mathf.Deg2Rad);
            return root + rot;
        }

        private void DoRightPanel(Rect rect)
        {
            Widgets.DrawMenuSection(rect);
            Rect inner = rect.ContractedBy(10f);

            const float footerH = 76f;
            Rect scrollArea = new(inner.x, inner.y, inner.width, inner.height - footerH - 8f);
            float contentH = IsChestSelected ? 700f : 560f;
            Rect viewRect = new(0f, 0f, scrollArea.width - 16f, contentH);

            Widgets.BeginScrollView(scrollArea, ref rightScrollPos, viewRect);
            float y = 0f;
            if (IsChestSelected)
            {
                DrawChestInspector(viewRect.width, ref y);
            }
            else
            {
                DrawAppendageInspector(viewRect.width, ref y);
            }
            Widgets.EndScrollView();

            // Pinned 2x2 Action Buttons at bottom of Right Panel
            Rect footer = new(inner.x, inner.yMax - footerH, inner.width, footerH);
            float gap = 8f;
            float btnW = (footer.width - gap) * 0.5f;
            float btnH = 32f;

            if (Widgets.ButtonText(new Rect(footer.x, footer.y, btnW, btnH), "EarTailSway_Calib_SaveApply".Translate()))
            {
                SoundDefOf.Click.PlayOneShotOnCamera();
                SaveAndApplyCurrentDraft();
            }

            if (Widgets.ButtonText(new Rect(footer.x + btnW + gap, footer.y, btnW, btnH), "EarTailSway_Calib_ResetTarget".Translate()))
            {
                SoundDefOf.Click.PlayOneShotOnCamera();
                ResetCurrentTarget();
            }

            if (Widgets.ButtonText(new Rect(footer.x, footer.y + btnH + gap, btnW, btnH), "EarTailSway_Calib_CopyXml".Translate()))
            {
                SoundDefOf.Click.PlayOneShotOnCamera();
                GUIUtility.systemCopyBuffer = BuildExportXml();
                Messages.Message("EarTailSway_Calib_CopiedXml".Translate(), MessageTypeDefOf.PositiveEvent, historical: false);
            }

            if (Widgets.ButtonText(new Rect(footer.x + btnW + gap, footer.y + btnH + gap, btnW, btnH), "EarTailSway_Calib_ExportXml".Translate()))
            {
                SoundDefOf.Click.PlayOneShotOnCamera();
                ExportXmlToDisk();
            }
        }

        private Texture ResolvePreviewTexture(out bool flipX)
        {
            flipX = false;
            lastResolvedTexPath = string.Empty;
            if (IsChestSelected)
            {
                Rot4 f = (previewFacing == Rot4.East || previewFacing == Rot4.West) ? Rot4.East : Rot4.South;

                // 1. Live pawn matching exact race + bodyType (captures HAR, SizedApparel Zero, Biotech genes, custom body renderers)
                Pawn exactLive = (pickedPawn != null && pickedPawn.def == selectedRace && pickedPawn.story?.bodyType == selectedBodyType)
                    ? pickedPawn
                    : FindLivePawnForRace(selectedRace, selectedBodyType);
                if (exactLive != null)
                {
                    Texture liveTex = TryExtractLivePawnBodyTexture(exactLive, f, out string livePath);
                    if (liveTex != null)
                    {
                        lastResolvedTexPath = livePath ?? liveTex.name;
                        return liveTex;
                    }
                }

                // 2. HAR race custom graphicPaths.body (including bodytypeGraphics / ageGraphics / folder paths)
                if (selectedRace != null && HarBridge.IsAvailable)
                {
                    HarBridge.CollectRaceBodyGraphicPaths(selectedRace, selectedBodyType, bodyPathScratch);
                    for (int i = 0; i < bodyPathScratch.Count; i++)
                    {
                        string cand = bodyPathScratch[i];
                        if (!HasDirectionalTexture(cand)) continue;
                        Graphic g = TryLoadMultiGraphic(cand);
                        Material m = g?.MatAt(f);
                        if (m?.mainTexture != null)
                        {
                            lastResolvedTexPath = cand;
                            return m.mainTexture;
                        }
                    }
                }

                // 3. BodyTypeDef.bodyNakedGraphicPath (prefers "_Female" variant when present, e.g. Female Body Variants Continued)
                string btPath = selectedBodyType?.bodyNakedGraphicPath;
                if (!string.IsNullOrEmpty(btPath))
                {
                    string femVariantPath = !btPath.EndsWith("_Female", StringComparison.OrdinalIgnoreCase)
                        ? btPath + "_Female"
                        : null;
                    string resolvedBtPath = (!string.IsNullOrEmpty(femVariantPath) && HasDirectionalTexture(femVariantPath))
                        ? femVariantPath
                        : (HasDirectionalTexture(btPath) ? btPath : null);
                    if (!string.IsNullOrEmpty(resolvedBtPath))
                    {
                        Graphic g = TryLoadMultiGraphic(resolvedBtPath);
                        Material m = g?.MatAt(f);
                        if (m?.mainTexture != null)
                        {
                            lastResolvedTexPath = resolvedBtPath;
                            return m.mainTexture;
                        }
                    }
                }

                // 4. Last-resort fallback: any live pawn of the selected race (even if different bodyType)
                Pawn raceLive = (pickedPawn != null && pickedPawn.def == selectedRace)
                    ? pickedPawn
                    : FindLivePawnForRace(selectedRace, null);
                if (raceLive != null)
                {
                    Texture liveTex = TryExtractLivePawnBodyTexture(raceLive, f, out string livePath);
                    if (liveTex != null)
                    {
                        lastResolvedTexPath = livePath ?? liveTex.name;
                        return liveTex;
                    }
                }

                return null;
            }
            else
            {
                Graphic g = selectedPart?.Graphic;
                if (g == null && !string.IsNullOrEmpty(appendageDraft.texPathContains))
                {
                    g = TryLoadMultiGraphic(appendageDraft.texPathContains);
                }

                if (g != null)
                {
                    Material m = g.MatAt(previewFacing);
                    if (previewFacing == Rot4.West && g.MatWest == g.MatEast)
                    {
                        flipX = true;
                    }
                    if (m?.mainTexture != null)
                    {
                        lastResolvedTexPath = !string.IsNullOrEmpty(g.path) ? g.path : m.mainTexture.name;
                    }
                    return m?.mainTexture;
                }
                return null;
            }
        }

        private static Texture TryExtractLivePawnBodyTexture(Pawn pawn, Rot4 facing, out string resolvedPath)
        {
            resolvedPath = null;
            PawnRenderer renderer = pawn?.Drawer?.renderer;
            if (renderer == null) return null;

            PawnRenderTree tree = renderer.renderTree;
            if (tree?.rootNode != null)
            {
                Texture nodeTex = FindBodyNodeTextureRecursive(tree.rootNode, facing, out string nodePath);
                if (nodeTex != null)
                {
                    resolvedPath = nodePath;
                    return nodeTex;
                }
            }

            Graphic bg = renderer.BodyGraphic;
            Material bm = bg?.MatAt(facing);
            if (bm?.mainTexture != null)
            {
                resolvedPath = !string.IsNullOrEmpty(bg.path) ? bg.path : bm.mainTexture.name;
                return bm.mainTexture;
            }

            return null;
        }

        private static Texture FindBodyNodeTextureRecursive(PawnRenderNode node, Rot4 facing, out string resolvedPath)
        {
            resolvedPath = null;
            if (node == null) return null;

            if (node is PawnRenderNode_Body)
            {
                Graphic g = node.PrimaryGraphic;
                Material m = g?.MatAt(facing);
                if (m?.mainTexture != null)
                {
                    resolvedPath = !string.IsNullOrEmpty(g.path) ? g.path : m.mainTexture.name;
                    return m.mainTexture;
                }
            }

            if (node.children != null)
            {
                for (int i = 0; i < node.children.Length; i++)
                {
                    Texture t = FindBodyNodeTextureRecursive(node.children[i], facing, out resolvedPath);
                    if (t != null) return t;
                }
            }

            return null;
        }

        private static Pawn FindLivePawnForRace(ThingDef raceDef, BodyTypeDef requiredBodyType)
        {
            if (raceDef == null || Find.CurrentMap?.mapPawns?.AllPawnsSpawned == null) return null;
            IReadOnlyList<Pawn> list = Find.CurrentMap.mapPawns.AllPawnsSpawned;
            Pawn fallback = null;
            for (int i = 0; i < list.Count; i++)
            {
                Pawn p = list[i];
                if (p == null || p.Dead || p.def != raceDef) continue;
                if (requiredBodyType != null && p.story?.bodyType != requiredBodyType) continue;
                if (p.gender == Gender.Female) return p;
                if (fallback == null) fallback = p;
            }
            return fallback;
        }

        private static bool HasDirectionalTexture(string path)
        {
            if (string.IsNullOrEmpty(path)) return false;
            return ContentFinder<Texture2D>.Get(path + "_south", reportFailure: false) != null
                || ContentFinder<Texture2D>.Get(path + "_east", reportFailure: false) != null
                || ContentFinder<Texture2D>.Get(path, reportFailure: false) != null;
        }

        private static Graphic TryLoadMultiGraphic(string path)
        {
            if (string.IsNullOrEmpty(path)) return null;
            try
            {
                return GraphicDatabase.Get<Graphic_Multi>(path, ShaderDatabase.Cutout, Vector2.one, Color.white);
            }
            catch
            {
                return null;
            }
        }

        private void DrawAndHandleChestOverlay(Rect vp, float uMin, float uMax, float vMin, float vMax)
        {
            bool isSide = previewFacing == Rot4.East || previewFacing == Rot4.West;

            if (!isSide)
            {
                DrawUvRect(vp, chestDraft.southUOuter, chestDraft.southVBot, chestDraft.southUInner, chestDraft.southVTop, uMin, uMax, vMin, vMax, EnvBoxColor, 2f);
                DrawUvRect(vp, 1f - chestDraft.southUInner, chestDraft.southVBot, 1f - chestDraft.southUOuter, chestDraft.southVTop, uMin, uMax, vMin, vMax, EnvBoxColor, 2f);

                Vector2 cL = UvToScreen(vp, chestDraft.southUCenter, chestDraft.southVCenter, uMin, uMax, vMin, vMax);
                Vector2 cR = UvToScreen(vp, 1f - chestDraft.southUCenter, chestDraft.southVCenter, uMin, uMax, vMin, vMax);
                DrawHandleDot(cL, 5.5f, CenterHandleColor);
                DrawHandleDot(cR, 4.5f, CenterHandleColor);

                float pU = chestDraft.useManualPivot ? chestDraft.pivotSouthU : Mathf.Lerp(chestDraft.southUCenter, chestDraft.southUInner, 0.40f);
                float pV = chestDraft.useManualPivot ? chestDraft.pivotSouthV : Mathf.Lerp(chestDraft.southVCenter, chestDraft.southVTop, 0.55f);
                Vector2 pL = UvToScreen(vp, pU, pV, uMin, uMax, vMin, vMax);
                DrawHandleDot(pL, 4.5f, PivotHandleColor);

                HandleChestSouthDrag(vp, uMin, uMax, vMin, vMax, cL, pL);
            }
            else
            {
                DrawUvRect(vp, chestDraft.sideWallU, chestDraft.sideVBot, chestDraft.sideTipU, chestDraft.sideVTop, uMin, uMax, vMin, vMax, EnvSideColor, 2f);

                float dropV = Mathf.Clamp01(chestDraft.sideVBot - chestDraft.sideUnderbustDrop);
                Vector2 d0 = UvToScreen(vp, chestDraft.sideWallU, dropV, uMin, uMax, vMin, vMax);
                Vector2 d1 = UvToScreen(vp, chestDraft.sideTipU, dropV, uMin, uMax, vMin, vMax);
                Widgets.DrawLine(d0, d1, UnderbustLineColor, 1.5f);

                float pU = chestDraft.useManualPivot ? chestDraft.pivotSideU : Mathf.Clamp01(chestDraft.sideWallU + 0.022f);
                float pV = chestDraft.useManualPivot ? chestDraft.pivotSideV : Mathf.Lerp(chestDraft.sideVBot, chestDraft.sideVTop, 0.72f);
                Vector2 pS = UvToScreen(vp, pU, pV, uMin, uMax, vMin, vMax);
                DrawHandleDot(pS, 5f, PivotHandleColor);

                HandleChestSideDrag(vp, uMin, uMax, vMin, vMax, pS);
            }
        }

        private void HandleChestSouthDrag(Rect vp, float uMin, float uMax, float vMin, float vMax, Vector2 cL, Vector2 pL)
        {
            Event ev = Event.current;
            if (ev == null) return;

            if (ev.type == EventType.MouseDown && ev.button == 0 && vp.Contains(ev.mousePosition))
            {
                Vector2 m = ev.mousePosition;
                if (Vector2.Distance(m, cL) <= 10f) activeDrag = DragHandle.ChestSouthCenter;
                else if (chestDraft.useManualPivot && Vector2.Distance(m, pL) <= 10f) activeDrag = DragHandle.ChestSouthPivot;
                else
                {
                    Vector2 uv = ScreenToUv(vp, m, uMin, uMax, vMin, vMax);
                    float dTop = Mathf.Abs(uv.y - chestDraft.southVTop);
                    float dBot = Mathf.Abs(uv.y - chestDraft.southVBot);
                    float dOut = Mathf.Abs(uv.x - chestDraft.southUOuter);
                    float dIn = Mathf.Abs(uv.x - chestDraft.southUInner);
                    float minD = Mathf.Min(Mathf.Min(dTop, dBot), Mathf.Min(dOut, dIn));
                    if (minD <= 0.035f)
                    {
                        if (minD == dTop) activeDrag = DragHandle.ChestSouthTop;
                        else if (minD == dBot) activeDrag = DragHandle.ChestSouthBot;
                        else if (minD == dOut) activeDrag = DragHandle.ChestSouthOuter;
                        else activeDrag = DragHandle.ChestSouthInner;
                    }
                }
                if (activeDrag != DragHandle.None) ev.Use();
            }
            else if (ev.type == EventType.MouseDrag && activeDrag != DragHandle.None)
            {
                Vector2 uv = ScreenToUv(vp, ev.mousePosition, uMin, uMax, vMin, vMax);
                switch (activeDrag)
                {
                    case DragHandle.ChestSouthCenter:
                        chestDraft.southUCenter = Mathf.Clamp(uv.x, chestDraft.southUOuter + 0.01f, chestDraft.southUInner - 0.01f);
                        chestDraft.southVCenter = Mathf.Clamp(uv.y, chestDraft.southVBot + 0.01f, chestDraft.southVTop - 0.01f);
                        break;
                    case DragHandle.ChestSouthPivot:
                        chestDraft.pivotSouthU = Mathf.Clamp(uv.x, 0.20f, 0.50f);
                        chestDraft.pivotSouthV = Mathf.Clamp(uv.y, 0.20f, 0.80f);
                        break;
                    case DragHandle.ChestSouthTop:
                        chestDraft.southVTop = Mathf.Clamp(uv.y, chestDraft.southVCenter + 0.015f, 0.85f);
                        break;
                    case DragHandle.ChestSouthBot:
                        chestDraft.southVBot = Mathf.Clamp(uv.y, 0.15f, chestDraft.southVCenter - 0.015f);
                        break;
                    case DragHandle.ChestSouthOuter:
                        chestDraft.southUOuter = Mathf.Clamp(uv.x, 0.15f, chestDraft.southUCenter - 0.015f);
                        break;
                    case DragHandle.ChestSouthInner:
                        chestDraft.southUInner = Mathf.Clamp(uv.x, chestDraft.southUCenter + 0.015f, 0.50f);
                        break;
                }
                ev.Use();
            }
            else if (ev.type == EventType.MouseUp && activeDrag != DragHandle.None)
            {
                activeDrag = DragHandle.None;
                ev.Use();
            }
        }

        private void HandleChestSideDrag(Rect vp, float uMin, float uMax, float vMin, float vMax, Vector2 pS)
        {
            Event ev = Event.current;
            if (ev == null) return;

            if (ev.type == EventType.MouseDown && ev.button == 0 && vp.Contains(ev.mousePosition))
            {
                if (chestDraft.useManualPivot && Vector2.Distance(ev.mousePosition, pS) <= 10f) activeDrag = DragHandle.ChestSidePivot;
                else
                {
                    Vector2 uv = ScreenToUv(vp, ev.mousePosition, uMin, uMax, vMin, vMax);
                    float dTop = Mathf.Abs(uv.y - chestDraft.sideVTop);
                    float dBot = Mathf.Abs(uv.y - chestDraft.sideVBot);
                    float dWall = Mathf.Abs(uv.x - chestDraft.sideWallU);
                    float dTip = Mathf.Abs(uv.x - chestDraft.sideTipU);
                    float minD = Mathf.Min(Mathf.Min(dTop, dBot), Mathf.Min(dWall, dTip));
                    if (minD <= 0.035f)
                    {
                        if (minD == dTop) activeDrag = DragHandle.ChestSideTop;
                        else if (minD == dBot) activeDrag = DragHandle.ChestSideBot;
                        else if (minD == dWall) activeDrag = DragHandle.ChestSideWall;
                        else activeDrag = DragHandle.ChestSideTip;
                    }
                }
                if (activeDrag != DragHandle.None) ev.Use();
            }
            else if (ev.type == EventType.MouseDrag && activeDrag != DragHandle.None)
            {
                Vector2 uv = ScreenToUv(vp, ev.mousePosition, uMin, uMax, vMin, vMax);
                switch (activeDrag)
                {
                    case DragHandle.ChestSidePivot:
                        chestDraft.pivotSideU = Mathf.Clamp(uv.x, 0.30f, 0.85f);
                        chestDraft.pivotSideV = Mathf.Clamp(uv.y, 0.20f, 0.80f);
                        break;
                    case DragHandle.ChestSideTop:
                        chestDraft.sideVTop = Mathf.Clamp(uv.y, chestDraft.sideVBot + 0.02f, 0.85f);
                        break;
                    case DragHandle.ChestSideBot:
                        chestDraft.sideVBot = Mathf.Clamp(uv.y, 0.15f, chestDraft.sideVTop - 0.02f);
                        break;
                    case DragHandle.ChestSideWall:
                        chestDraft.sideWallU = Mathf.Clamp(uv.x, 0.30f, chestDraft.sideTipU - 0.02f);
                        break;
                    case DragHandle.ChestSideTip:
                        chestDraft.sideTipU = Mathf.Clamp(uv.x, chestDraft.sideWallU + 0.02f, 0.90f);
                        break;
                }
                ev.Use();
            }
            else if (ev.type == EventType.MouseUp && activeDrag != DragHandle.None)
            {
                activeDrag = DragHandle.None;
                ev.Use();
            }
        }

        private void DrawAndHandleAppendageOverlay(Rect vp, float uMin, float uMax, float vMin, float vMax)
        {
            GetActiveAppendageFacingValues(out bool fEnabled, out float rootU, out float rootV, out float tipU, out float tipV);
            if (!fEnabled) return;

            Vector2 rScr = UvToScreen(vp, rootU, rootV, uMin, uMax, vMin, vMax);
            Vector2 tScr = UvToScreen(vp, tipU, tipV, uMin, uMax, vMin, vMax);

            Vector2 axis = tScr - rScr;
            if (axis.sqrMagnitude > 4f)
            {
                float maxRad = appendageDraft.maxTipDeg * Mathf.Deg2Rad;
                Widgets.DrawLine(rScr, rScr + Rotate2D(axis, maxRad), UnderbustLineColor, 1.2f);
                Widgets.DrawLine(rScr, rScr + Rotate2D(axis, -maxRad), UnderbustLineColor, 1.2f);
                if (animatePreview)
                {
                    float swayAngle = Mathf.Sin(Time.realtimeSinceStartup * 5.0f) * maxRad;
                    Widgets.DrawLine(rScr, rScr + Rotate2D(axis, swayAngle), EnvBoxColor, 2.5f);
                }
            }

            Widgets.DrawLine(rScr, tScr, PivotHandleColor, 2f);
            DrawHandleDot(rScr, 6f, PivotHandleColor);
            DrawHandleDot(tScr, 6f, TipHandleColor);

            if (appendageDraft.isDualSymmetric && (previewFacing == Rot4.South || previewFacing == Rot4.North))
            {
                Vector2 mr = UvToScreen(vp, 1f - rootU, rootV, uMin, uMax, vMin, vMax);
                Vector2 mt = UvToScreen(vp, 1f - tipU, tipV, uMin, uMax, vMin, vMax);
                Widgets.DrawLine(mr, mt, new Color(0.2f, 0.9f, 1f, 0.45f), 1.5f);
                DrawHandleDot(mr, 4f, new Color(0.2f, 0.9f, 1f, 0.6f));
                DrawHandleDot(mt, 4f, new Color(1f, 0.62f, 0.18f, 0.6f));
            }

            Event ev = Event.current;
            if (ev == null) return;

            if (ev.type == EventType.MouseDown && ev.button == 0 && vp.Contains(ev.mousePosition))
            {
                if (Vector2.Distance(ev.mousePosition, rScr) <= 12f) { activeDrag = DragHandle.AppendageRoot; ev.Use(); }
                else if (Vector2.Distance(ev.mousePosition, tScr) <= 12f) { activeDrag = DragHandle.AppendageTip; ev.Use(); }
            }
            else if (ev.type == EventType.MouseDrag && (activeDrag == DragHandle.AppendageRoot || activeDrag == DragHandle.AppendageTip))
            {
                Vector2 uv = ScreenToUv(vp, ev.mousePosition, uMin, uMax, vMin, vMax);
                if (activeDrag == DragHandle.AppendageRoot)
                {
                    SetActiveAppendageFacingValues(fEnabled, Mathf.Clamp01(uv.x), Mathf.Clamp01(uv.y), tipU, tipV);
                }
                else
                {
                    SetActiveAppendageFacingValues(fEnabled, rootU, rootV, Mathf.Clamp01(uv.x), Mathf.Clamp01(uv.y));
                }
                ev.Use();
            }
            else if (ev.type == EventType.MouseUp && activeDrag != DragHandle.None)
            {
                activeDrag = DragHandle.None;
                ev.Use();
            }
        }

        private void DrawChestInspector(float w, ref float y)
        {
            Widgets.CheckboxLabeled(new Rect(0f, y, w, 26f), "EarTailSway_Calib_EnableRule".Translate(), ref chestDraft.enabled);
            y += 30f;

            chestDraft.amplitudeScale = DrawSliderRow(w, ref y, "EarTailSway_Calib_Param_AmplitudeScale".Translate(), chestDraft.amplitudeScale, 0f, 1.5f, 0.01f);
            chestDraft.dampingZeta = DrawSliderRow(w, ref y, "EarTailSway_Calib_Param_DampingZeta".Translate(), chestDraft.dampingZeta, 0.15f, 0.65f, 0.01f);

            DrawSectionLabel(w, ref y, "EarTailSway_Calib_Sec_SouthEnv".Translate());
            chestDraft.southVBot = DrawSliderRow(w, ref y, "EarTailSway_Calib_Param_SouthVBot".Translate(), chestDraft.southVBot, 0.20f, 0.70f, 0.002f);
            chestDraft.southVCenter = DrawSliderRow(w, ref y, "EarTailSway_Calib_Param_SouthVCenter".Translate(), chestDraft.southVCenter, 0.25f, 0.75f, 0.002f);
            chestDraft.southVTop = DrawSliderRow(w, ref y, "EarTailSway_Calib_Param_SouthVTop".Translate(), chestDraft.southVTop, 0.30f, 0.80f, 0.002f);
            chestDraft.southUOuter = DrawSliderRow(w, ref y, "EarTailSway_Calib_Param_SouthUOuter".Translate(), chestDraft.southUOuter, 0.20f, 0.48f, 0.002f);
            chestDraft.southUCenter = DrawSliderRow(w, ref y, "EarTailSway_Calib_Param_SouthUCenter".Translate(), chestDraft.southUCenter, 0.25f, 0.49f, 0.002f);
            chestDraft.southUInner = DrawSliderRow(w, ref y, "EarTailSway_Calib_Param_SouthUInner".Translate(), chestDraft.southUInner, 0.40f, 0.50f, 0.002f);

            DrawSectionLabel(w, ref y, "EarTailSway_Calib_Sec_SideEnv".Translate());
            chestDraft.sideWallU = DrawSliderRow(w, ref y, "EarTailSway_Calib_Param_SideWallU".Translate(), chestDraft.sideWallU, 0.35f, 0.65f, 0.002f);
            chestDraft.sideTipU = DrawSliderRow(w, ref y, "EarTailSway_Calib_Param_SideTipU".Translate(), chestDraft.sideTipU, 0.50f, 0.85f, 0.002f);
            chestDraft.sideVBot = DrawSliderRow(w, ref y, "EarTailSway_Calib_Param_SideVBot".Translate(), chestDraft.sideVBot, 0.20f, 0.70f, 0.002f);
            chestDraft.sideVTop = DrawSliderRow(w, ref y, "EarTailSway_Calib_Param_SideVTop".Translate(), chestDraft.sideVTop, 0.30f, 0.80f, 0.002f);
            chestDraft.sideUnderbustDrop = DrawSliderRow(w, ref y, "EarTailSway_Calib_Param_SideUnderbustDrop".Translate(), chestDraft.sideUnderbustDrop, 0f, 0.12f, 0.002f);
            chestDraft.sideBellyPush = DrawSliderRow(w, ref y, "EarTailSway_Calib_Param_SideBellyPush".Translate(), chestDraft.sideBellyPush, 0f, 0.12f, 0.002f);

            DrawSectionLabel(w, ref y, "EarTailSway_Calib_Sec_Pivot".Translate());
            Widgets.CheckboxLabeled(new Rect(0f, y, w, 24f), "EarTailSway_Calib_ManualPivot".Translate(), ref chestDraft.useManualPivot);
            y += 28f;
            if (chestDraft.useManualPivot)
            {
                chestDraft.pivotSouthU = DrawSliderRow(w, ref y, "EarTailSway_Calib_Param_PivotSouthU".Translate(), chestDraft.pivotSouthU, 0.25f, 0.50f, 0.002f);
                chestDraft.pivotSouthV = DrawSliderRow(w, ref y, "EarTailSway_Calib_Param_PivotSouthV".Translate(), chestDraft.pivotSouthV, 0.25f, 0.75f, 0.002f);
                chestDraft.pivotSideU = DrawSliderRow(w, ref y, "EarTailSway_Calib_Param_PivotSideU".Translate(), chestDraft.pivotSideU, 0.35f, 0.75f, 0.002f);
                chestDraft.pivotSideV = DrawSliderRow(w, ref y, "EarTailSway_Calib_Param_PivotSideV".Translate(), chestDraft.pivotSideV, 0.25f, 0.75f, 0.002f);
            }
        }

        private void DrawAppendageInspector(float w, ref float y)
        {
            Widgets.CheckboxLabeled(new Rect(0f, y, w, 26f), "EarTailSway_Calib_EnableRule".Translate(), ref appendageDraft.enabled);
            y += 30f;

            Widgets.Label(new Rect(0f, y, 120f, 26f), "EarTailSway_Calib_Param_TexKeyword".Translate());
            appendageDraft.texPathContains = Widgets.TextField(new Rect(124f, y, w - 124f, 26f), appendageDraft.texPathContains ?? string.Empty);
            y += 32f;

            Widgets.Label(new Rect(0f, y, 120f, 26f), "EarTailSway_Calib_Slot".Translate());
            if (Widgets.ButtonText(new Rect(124f, y, w - 124f, 26f), GetSlotLabel(appendageDraft.slot)))
            {
                var opts = new List<FloatMenuOption>();
                foreach (AppendageSlot s in Enum.GetValues(typeof(AppendageSlot)))
                {
                    AppendageSlot captured = s;
                    opts.Add(new FloatMenuOption(GetSlotLabel(captured), () =>
                    {
                        appendageDraft.slot = captured;
                        if (captured == AppendageSlot.DualSymmetricEar || captured == AppendageSlot.DualSymmetricWing)
                        {
                            appendageDraft.isDualSymmetric = true;
                        }
                    }));
                }
                Find.WindowStack.Add(new FloatMenu(opts));
            }
            y += 32f;

            Widgets.CheckboxLabeled(new Rect(0f, y, w, 24f), "EarTailSway_Calib_DualSymmetric".Translate(), ref appendageDraft.isDualSymmetric);
            y += 28f;

            appendageDraft.maxRootDeg = DrawSliderRow(w, ref y, "EarTailSway_Calib_Param_MaxRootDeg".Translate(), appendageDraft.maxRootDeg, 0f, 25f, 0.2f);
            appendageDraft.maxTipDeg = DrawSliderRow(w, ref y, "EarTailSway_Calib_Param_MaxTipDeg".Translate(), appendageDraft.maxTipDeg, 0f, 40f, 0.2f);

            DrawSectionLabel(w, ref y, "EarTailSway_Calib_Sec_FacingBone".Translate(GetFacingLabel(previewFacing)));
            GetActiveAppendageFacingValues(out bool fEnabled, out float rootU, out float rootV, out float tipU, out float tipV);
            Widgets.CheckboxLabeled(new Rect(0f, y, w - 110f, 24f), "EarTailSway_Calib_FacingEnabled".Translate(), ref fEnabled);

            if (Widgets.ButtonText(new Rect(w - 104f, y - 2f, 104f, 26f), "EarTailSway_Calib_MirrorU".Translate()))
            {
                rootU = 1f - rootU;
                tipU = 1f - tipU;
            }
            y += 30f;

            rootU = DrawSliderRow(w, ref y, "EarTailSway_Calib_Param_RootU".Translate(), rootU, 0f, 1f, 0.005f);
            rootV = DrawSliderRow(w, ref y, "EarTailSway_Calib_Param_RootV".Translate(), rootV, 0f, 1f, 0.005f);
            tipU = DrawSliderRow(w, ref y, "EarTailSway_Calib_Param_TipU".Translate(), tipU, 0f, 1f, 0.005f);
            tipV = DrawSliderRow(w, ref y, "EarTailSway_Calib_Param_TipV".Translate(), tipV, 0f, 1f, 0.005f);

            SetActiveAppendageFacingValues(fEnabled, rootU, rootV, tipU, tipV);
        }

        private static string GetFacingLabel(Rot4 facing)
        {
            if (facing == Rot4.North) return "EarTailSway_Calib_FacingNorth".Translate();
            if (facing == Rot4.East) return "EarTailSway_Calib_FacingEast".Translate();
            if (facing == Rot4.West) return "EarTailSway_Calib_FacingWest".Translate();
            return "EarTailSway_Calib_FacingSouth".Translate();
        }

        private static string GetSlotLabel(AppendageSlot slot)
        {
            return slot switch
            {
                AppendageSlot.LeftEar => "EarTailSway_Calib_Slot_LeftEar".Translate(),
                AppendageSlot.RightEar => "EarTailSway_Calib_Slot_RightEar".Translate(),
                AppendageSlot.Tail => "EarTailSway_Calib_Slot_Tail".Translate(),
                AppendageSlot.LeftWing => "EarTailSway_Calib_Slot_LeftWing".Translate(),
                AppendageSlot.RightWing => "EarTailSway_Calib_Slot_RightWing".Translate(),
                AppendageSlot.DualSymmetricEar => "EarTailSway_Calib_Slot_DualSymmetricEar".Translate(),
                AppendageSlot.DualSymmetricWing => "EarTailSway_Calib_Slot_DualSymmetricWing".Translate(),
                _ => slot.ToString(),
            };
        }

        private void SaveAndApplyCurrentDraft()
        {
            if (IsChestSelected)
            {
                chestDraft.raceDefName = selectedRace?.defName ?? "Human";
                chestDraft.bodyTypeDefName = selectedBodyType?.defName ?? "Female";
                UserChestCalibration existing = FindUserChestCalibration(chestDraft.raceDefName, chestDraft.bodyTypeDefName);
                if (existing != null) settings.customChestCalibrations.Remove(existing);
                settings.customChestCalibrations.Add(chestDraft.Clone());
            }
            else
            {
                if (string.IsNullOrWhiteSpace(appendageDraft.texPathContains) && string.IsNullOrWhiteSpace(appendageDraft.partNameContains))
                {
                    Messages.Message("EarTailSway_Calib_NeedTexKeyword".Translate(), MessageTypeDefOf.RejectInput, historical: false);
                    return;
                }
                appendageDraft.raceDefName = selectedRace?.defName ?? string.Empty;
                UserAppendageCalibration existing = FindUserAppendageCalibration(appendageDraft.raceDefName, appendageDraft.texPathContains);
                if (existing != null) settings.customAppendageCalibrations.Remove(existing);
                settings.customAppendageCalibrations.Add(appendageDraft.Clone());
            }

            EarTailSwayMod.Instance?.WriteSettings();
            CalibrationRuntimeReloader.ReloadAll();
            if (pickedPawn != null) PortraitsCache.SetDirty(pickedPawn);
            Messages.Message("EarTailSway_Calib_SavedApplied".Translate(), MessageTypeDefOf.PositiveEvent, historical: false);
        }

        private void ResetCurrentTarget()
        {
            if (IsChestSelected)
            {
                UserChestCalibration existing = FindUserChestCalibration(selectedRace?.defName ?? "Human", selectedBodyType?.defName ?? "Female");
                if (existing != null)
                {
                    settings.customChestCalibrations.Remove(existing);
                    EarTailSwayMod.Instance?.WriteSettings();
                    CalibrationRuntimeReloader.ReloadAll();
                }
                LoadChestDraftForCurrentTarget();
            }
            else
            {
                UserAppendageCalibration existing = FindUserAppendageCalibration(selectedRace?.defName ?? string.Empty, appendageDraft.texPathContains);
                if (existing != null)
                {
                    settings.customAppendageCalibrations.Remove(existing);
                    EarTailSwayMod.Instance?.WriteSettings();
                    CalibrationRuntimeReloader.ReloadAll();
                }
                if (selectedPart != null && !selectedPart.IsChest)
                {
                    LoadAppendageDraftForRow(selectedPart);
                }
            }
            if (pickedPawn != null) PortraitsCache.SetDirty(pickedPawn);
            Messages.Message("EarTailSway_Calib_ResetDone".Translate(), MessageTypeDefOf.NeutralEvent, historical: false);
        }

        private void ExportXmlToDisk()
        {
            try
            {
                string dir = Path.Combine(GenFilePaths.ConfigFolderPath, "BodySoftPhysics_Exports");
                Directory.CreateDirectory(dir);
                string safeRace = SanitizeFileToken(selectedRace?.defName ?? "Custom");
                string fileName = IsChestSelected
                    ? $"BSP_Chest_{safeRace}_{SanitizeFileToken(selectedBodyType?.defName ?? "Female")}.xml"
                    : $"BSP_Appendage_{safeRace}_{SanitizeFileToken(Path.GetFileNameWithoutExtension(appendageDraft.texPathContains))}.xml";
                string fullPath = Path.Combine(dir, fileName);
                File.WriteAllText(fullPath, BuildExportXml(), Encoding.UTF8);
                Messages.Message("EarTailSway_Calib_ExportedXml".Translate(fullPath), MessageTypeDefOf.PositiveEvent, historical: false);
            }
            catch (Exception ex)
            {
                Log.Error($"[BodySoftPhysics] Failed to export calibration XML: {ex}");
                Messages.Message(ex.Message, MessageTypeDefOf.RejectInput, historical: false);
            }
        }

        private string BuildExportXml()
        {
            var sb = new StringBuilder(1024);
            sb.AppendLine("<?xml version=\"1.0\" encoding=\"utf-8\"?>");
            sb.AppendLine("<Defs>");

            if (IsChestSelected)
            {
                string rName = selectedRace?.defName ?? "Human";
                string btName = selectedBodyType?.defName ?? "Female";
                string defName = $"BSP_Patch_{SanitizeFileToken(rName)}_{SanitizeFileToken(btName)}";
                sb.AppendLine("  <BodySoftPhysics.BodyPhysicsPatchDef MayRequire=\"sideria.bodyphysics\">");
                sb.AppendLine($"    <defName>{defName}</defName>");
                sb.AppendLine("    <priority>10</priority>");
                sb.AppendLine($"    <raceDefName>{rName}</raceDefName>");
                sb.AppendLine($"    <bodyTypeDefName>{btName}</bodyTypeDefName>");
                if (!chestDraft.enabled)
                {
                    sb.AppendLine("    <enabled>false</enabled>");
                }
                else
                {
                    sb.AppendLine($"    <amplitudeScale>{F3(chestDraft.amplitudeScale)}</amplitudeScale>");
                    sb.AppendLine($"    <dampingZeta>{F3(chestDraft.dampingZeta)}</dampingZeta>");
                    sb.AppendLine("    <chestEnvelope>");
                    sb.AppendLine($"      <southVBot>{F3(chestDraft.southVBot)}</southVBot>");
                    sb.AppendLine($"      <southVCenter>{F3(chestDraft.southVCenter)}</southVCenter>");
                    sb.AppendLine($"      <southVTop>{F3(chestDraft.southVTop)}</southVTop>");
                    sb.AppendLine($"      <southUOuter>{F3(chestDraft.southUOuter)}</southUOuter>");
                    sb.AppendLine($"      <southUCenter>{F3(chestDraft.southUCenter)}</southUCenter>");
                    sb.AppendLine($"      <southUInner>{F3(chestDraft.southUInner)}</southUInner>");
                    sb.AppendLine($"      <sideWallU>{F3(chestDraft.sideWallU)}</sideWallU>");
                    sb.AppendLine($"      <sideTipU>{F3(chestDraft.sideTipU)}</sideTipU>");
                    sb.AppendLine($"      <sideVBot>{F3(chestDraft.sideVBot)}</sideVBot>");
                    sb.AppendLine($"      <sideUnderbustDrop>{F3(chestDraft.sideUnderbustDrop)}</sideUnderbustDrop>");
                    sb.AppendLine($"      <sideVTop>{F3(chestDraft.sideVTop)}</sideVTop>");
                    sb.AppendLine($"      <sideBellyPush>{F3(chestDraft.sideBellyPush)}</sideBellyPush>");
                    if (chestDraft.useManualPivot)
                    {
                        sb.AppendLine($"      <pivotSouthU>{F3(chestDraft.pivotSouthU)}</pivotSouthU>");
                        sb.AppendLine($"      <pivotSouthV>{F3(chestDraft.pivotSouthV)}</pivotSouthV>");
                        sb.AppendLine($"      <pivotSideU>{F3(chestDraft.pivotSideU)}</pivotSideU>");
                        sb.AppendLine($"      <pivotSideV>{F3(chestDraft.pivotSideV)}</pivotSideV>");
                    }
                    sb.AppendLine("    </chestEnvelope>");
                }
                sb.AppendLine("  </BodySoftPhysics.BodyPhysicsPatchDef>");
            }
            else
            {
                string rName = selectedRace?.defName ?? string.Empty;
                string partTok = SanitizeFileToken(Path.GetFileNameWithoutExtension(appendageDraft.texPathContains));
                string defName = $"BSP_Appendage_{SanitizeFileToken(rName)}_{partTok}";
                sb.AppendLine("  <BodySoftPhysics.AppendagePhysicsPatchDef MayRequire=\"sideria.bodyphysics\">");
                sb.AppendLine($"    <defName>{defName}</defName>");
                sb.AppendLine("    <priority>10</priority>");
                if (!string.IsNullOrEmpty(rName)) sb.AppendLine($"    <raceDefName>{rName}</raceDefName>");
                if (!string.IsNullOrEmpty(appendageDraft.texPathContains)) sb.AppendLine($"    <texPathContains>{appendageDraft.texPathContains}</texPathContains>");
                if (!appendageDraft.enabled)
                {
                    sb.AppendLine("    <enabled>false</enabled>");
                }
                else
                {
                    sb.AppendLine($"    <slot>{appendageDraft.slot}</slot>");
                    sb.AppendLine($"    <isDualSymmetric>{(appendageDraft.isDualSymmetric ? "true" : "false")}</isDualSymmetric>");
                    sb.AppendLine($"    <maxRootDeg>{F2(appendageDraft.maxRootDeg)}</maxRootDeg>");
                    sb.AppendLine($"    <maxTipDeg>{F2(appendageDraft.maxTipDeg)}</maxTipDeg>");
                    sb.AppendLine($"    <southEnabled>{(appendageDraft.southEnabled ? "true" : "false")}</southEnabled>");
                    sb.AppendLine($"    <southRootU>{F3(appendageDraft.southRootU)}</southRootU>");
                    sb.AppendLine($"    <southRootV>{F3(appendageDraft.southRootV)}</southRootV>");
                    sb.AppendLine($"    <southTipU>{F3(appendageDraft.southTipU)}</southTipU>");
                    sb.AppendLine($"    <southTipV>{F3(appendageDraft.southTipV)}</southTipV>");
                    sb.AppendLine($"    <northEnabled>{(appendageDraft.northEnabled ? "true" : "false")}</northEnabled>");
                    sb.AppendLine($"    <northRootU>{F3(appendageDraft.northRootU)}</northRootU>");
                    sb.AppendLine($"    <northRootV>{F3(appendageDraft.northRootV)}</northRootV>");
                    sb.AppendLine($"    <northTipU>{F3(appendageDraft.northTipU)}</northTipU>");
                    sb.AppendLine($"    <northTipV>{F3(appendageDraft.northTipV)}</northTipV>");
                    sb.AppendLine($"    <sideEnabled>{(appendageDraft.sideEnabled ? "true" : "false")}</sideEnabled>");
                    sb.AppendLine($"    <sideRootU>{F3(appendageDraft.sideRootU)}</sideRootU>");
                    sb.AppendLine($"    <sideRootV>{F3(appendageDraft.sideRootV)}</sideRootV>");
                    sb.AppendLine($"    <sideTipU>{F3(appendageDraft.sideTipU)}</sideTipU>");
                    sb.AppendLine($"    <sideTipV>{F3(appendageDraft.sideTipV)}</sideTipV>");
                }
                sb.AppendLine("  </BodySoftPhysics.AppendagePhysicsPatchDef>");
            }

            sb.AppendLine("</Defs>");
            return sb.ToString();
        }

        private void GetActiveAppendageFacingValues(out bool enabled, out float rootU, out float rootV, out float tipU, out float tipV)
        {
            if (previewFacing == Rot4.South)
            {
                enabled = appendageDraft.southEnabled;
                rootU = appendageDraft.southRootU;
                rootV = appendageDraft.southRootV;
                tipU = appendageDraft.southTipU;
                tipV = appendageDraft.southTipV;
            }
            else if (previewFacing == Rot4.North)
            {
                enabled = appendageDraft.northEnabled;
                rootU = appendageDraft.northRootU;
                rootV = appendageDraft.northRootV;
                tipU = appendageDraft.northTipU;
                tipV = appendageDraft.northTipV;
            }
            else
            {
                enabled = appendageDraft.sideEnabled;
                rootU = appendageDraft.sideRootU;
                rootV = appendageDraft.sideRootV;
                tipU = appendageDraft.sideTipU;
                tipV = appendageDraft.sideTipV;
            }
        }

        private void SetActiveAppendageFacingValues(bool enabled, float rootU, float rootV, float tipU, float tipV)
        {
            if (previewFacing == Rot4.South)
            {
                appendageDraft.southEnabled = enabled;
                appendageDraft.southRootU = rootU;
                appendageDraft.southRootV = rootV;
                appendageDraft.southTipU = tipU;
                appendageDraft.southTipV = tipV;
            }
            else if (previewFacing == Rot4.North)
            {
                appendageDraft.northEnabled = enabled;
                appendageDraft.northRootU = rootU;
                appendageDraft.northRootV = rootV;
                appendageDraft.northTipU = tipU;
                appendageDraft.northTipV = tipV;
            }
            else
            {
                appendageDraft.sideEnabled = enabled;
                appendageDraft.sideRootU = rootU;
                appendageDraft.sideRootV = rootV;
                appendageDraft.sideTipU = tipU;
                appendageDraft.sideTipV = tipV;
            }
        }

        private UserChestCalibration FindUserChestCalibration(string raceDefName, string btName)
        {
            if (settings?.customChestCalibrations == null) return null;
            for (int i = 0; i < settings.customChestCalibrations.Count; i++)
            {
                UserChestCalibration u = settings.customChestCalibrations[i];
                if (u != null
                    && string.Equals(u.raceDefName, raceDefName, StringComparison.OrdinalIgnoreCase)
                    && string.Equals(u.bodyTypeDefName, btName, StringComparison.OrdinalIgnoreCase))
                {
                    return u;
                }
            }
            return null;
        }

        private UserAppendageCalibration FindUserAppendageCalibration(string raceDefName, string texPath)
        {
            if (settings?.customAppendageCalibrations == null || string.IsNullOrEmpty(texPath)) return null;
            for (int i = 0; i < settings.customAppendageCalibrations.Count; i++)
            {
                UserAppendageCalibration u = settings.customAppendageCalibrations[i];
                if (u != null
                    && string.Equals(u.raceDefName ?? string.Empty, raceDefName ?? string.Empty, StringComparison.OrdinalIgnoreCase)
                    && string.Equals(u.texPathContains, texPath, StringComparison.OrdinalIgnoreCase))
                {
                    return u;
                }
            }
            return null;
        }

        private static void DrawToggleButton(Rect rect, string label, bool selected, Action onClick)
        {
            Color prev = GUI.color;
            if (selected) GUI.color = new Color(0.55f, 0.85f, 1f, 1f);
            if (Widgets.ButtonText(rect, label))
            {
                SoundDefOf.Click.PlayOneShotOnCamera();
                onClick?.Invoke();
            }
            GUI.color = prev;
        }

        private static void DrawSectionLabel(float w, ref float y, string title)
        {
            y += 6f;
            Color prev = GUI.color;
            GUI.color = new Color(0.62f, 0.85f, 1f, 1f);
            Widgets.Label(new Rect(0f, y, w, 22f), title);
            GUI.color = new Color(1f, 1f, 1f, 0.16f);
            Widgets.DrawLineHorizontal(0f, y + 22f, w);
            GUI.color = prev;
            y += 28f;
        }

        private static float DrawSliderRow(float w, ref float y, string label, float val, float min, float max, float roundTo)
        {
            Rect row = new(0f, y, w, 26f);
            float res = Widgets.HorizontalSlider(
                row,
                val,
                min,
                max,
                middleAlignment: false,
                label: $"{label}: {val.ToString("0.000", CultureInfo.InvariantCulture)}",
                roundTo: roundTo);
            y += 30f;
            return res;
        }

        private static Vector2 UvToScreen(Rect vp, float u, float v, float uMin, float uMax, float vMin, float vMax)
        {
            float sx = vp.x + (u - uMin) / (uMax - uMin) * vp.width;
            float sy = vp.y + (vMax - v) / (vMax - vMin) * vp.height;
            return new Vector2(sx, sy);
        }

        private static Vector2 ScreenToUv(Rect vp, Vector2 scr, float uMin, float uMax, float vMin, float vMax)
        {
            float u = uMin + (scr.x - vp.x) / vp.width * (uMax - uMin);
            float v = vMax - (scr.y - vp.y) / vp.height * (vMax - vMin);
            return new Vector2(u, v);
        }

        private static void DrawUvRect(Rect vp, float u0, float v0, float u1, float v1, float uMin, float uMax, float vMin, float vMax, Color color, float thickness)
        {
            Vector2 tl = UvToScreen(vp, u0, v1, uMin, uMax, vMin, vMax);
            Vector2 tr = UvToScreen(vp, u1, v1, uMin, uMax, vMin, vMax);
            Vector2 br = UvToScreen(vp, u1, v0, uMin, uMax, vMin, vMax);
            Vector2 bl = UvToScreen(vp, u0, v0, uMin, uMax, vMin, vMax);
            Widgets.DrawLine(tl, tr, color, thickness);
            Widgets.DrawLine(tr, br, color, thickness);
            Widgets.DrawLine(br, bl, color, thickness);
            Widgets.DrawLine(bl, tl, color, thickness);
        }

        private static void DrawHandleDot(Vector2 center, float radius, Color color)
        {
            Rect r = new(center.x - radius, center.y - radius, radius * 2f, radius * 2f);
            Widgets.DrawBoxSolid(r, color);
        }

        private static Vector2 Rotate2D(Vector2 v, float rad)
        {
            float c = Mathf.Cos(rad);
            float s = Mathf.Sin(rad);
            return new Vector2(v.x * c - v.y * s, v.x * s + v.y * c);
        }

        private static string F3(float v) => v.ToString("0.000", CultureInfo.InvariantCulture);
        private static string F2(float v) => v.ToString("0.00", CultureInfo.InvariantCulture);

        private static string SanitizeFileToken(string raw)
        {
            if (string.IsNullOrEmpty(raw)) return "Custom";
            var sb = new StringBuilder(raw.Length);
            for (int i = 0; i < raw.Length; i++)
            {
                char ch = raw[i];
                sb.Append(char.IsLetterOrDigit(ch) || ch == '_' ? ch : '_');
            }
            return sb.Length > 0 ? sb.ToString() : "Custom";
        }
    }

    internal sealed class Dialog_CalibratorHelp : Window
    {
        private readonly struct HelpRow
        {
            public readonly string Key;
            public readonly string Desc;
            public readonly Color Accent;
            public readonly bool ShowDot;

            public HelpRow(string key, string desc, Color accent, bool showDot = false)
            {
                Key = key;
                Desc = desc;
                Accent = accent;
                ShowDot = showDot;
            }
        }

        private Vector2 scrollPos;
        private float lastContentHeight = 960f;

        private static readonly Color CardBg = new(0.14f, 0.15f, 0.17f, 0.94f);
        private static readonly Color RowAltBg = new(1f, 1f, 1f, 0.035f);
        private static readonly Color DividerColor = new(1f, 1f, 1f, 0.10f);
        private static readonly Color BodyTextColor = new(0.88f, 0.90f, 0.93f, 1f);
        private static readonly Color SkyAccent = new(0.42f, 0.78f, 1f, 1f);
        private static readonly Color MintAccent = new(0.18f, 0.92f, 0.56f, 1f);
        private static readonly Color RedAccent = new(1f, 0.36f, 0.46f, 1f);
        private static readonly Color CyanAccent = new(0.24f, 0.92f, 1f, 1f);
        private static readonly Color OrangeAccent = new(1f, 0.64f, 0.22f, 1f);
        private static readonly Color GoldAccent = new(0.98f, 0.82f, 0.34f, 1f);

        public Dialog_CalibratorHelp()
        {
            doCloseX = true;
            draggable = false;
            absorbInputAroundWindow = true;
            closeOnClickedOutside = true;
            forcePause = false;
        }

        public override Vector2 InitialSize => new(760f, 680f);

        public override void DoWindowContents(Rect inRect)
        {
            Text.Font = GameFont.Medium;
            GUI.color = Color.white;
            Widgets.Label(new Rect(inRect.x, inRect.y, inRect.width - 36f, 34f), "EarTailSway_Calib_HelpTitle".Translate());
            Text.Font = GameFont.Small;

            GUI.color = DividerColor;
            Widgets.DrawLineHorizontal(inRect.x, inRect.y + 36f, inRect.width);
            GUI.color = Color.white;

            Rect scrollRect = new(inRect.x, inRect.y + 44f, inRect.width, inRect.height - 96f);
            float viewW = scrollRect.width - 18f;
            Rect viewRect = new(0f, 0f, viewW, Mathf.Max(scrollRect.height, lastContentHeight));

            Widgets.BeginScrollView(scrollRect, ref scrollPos, viewRect);
            float y = 2f;

            // Card 1: 3-Step Quick Start
            HelpRow[] steps =
            {
                new("① " + "EarTailSway_Calib_Help_Step1Title".Translate(), "EarTailSway_Calib_Help_Step1Desc".Translate(), SkyAccent),
                new("② " + "EarTailSway_Calib_Help_Step2Title".Translate(), "EarTailSway_Calib_Help_Step2Desc".Translate(), SkyAccent),
                new("③ " + "EarTailSway_Calib_Help_Step3Title".Translate(), "EarTailSway_Calib_Help_Step3Desc".Translate(), SkyAccent),
            };
            DrawSectionCard(viewW, ref y, "EarTailSway_Calib_Help_Sec1".Translate(), SkyAccent, steps, keyColW: 136f);

            // Card 2: Chest Parameters
            HelpRow[] chestRows =
            {
                new("EarTailSway_Calib_Help_C1Title".Translate(), "EarTailSway_Calib_Help_C1Desc".Translate(), MintAccent, showDot: true),
                new("EarTailSway_Calib_Help_C2Title".Translate(), "EarTailSway_Calib_Help_C2Desc".Translate(), RedAccent, showDot: true),
                new("EarTailSway_Calib_Help_C3Title".Translate(), "EarTailSway_Calib_Help_C3Desc".Translate(), CyanAccent, showDot: true),
                new("EarTailSway_Calib_Help_C4Title".Translate(), "EarTailSway_Calib_Help_C4Desc".Translate(), Color.white),
                new("EarTailSway_Calib_Help_C5Title".Translate(), "EarTailSway_Calib_Help_C5Desc".Translate(), Color.white),
                new("EarTailSway_Calib_Help_C6Title".Translate(), "EarTailSway_Calib_Help_C6Desc".Translate(), GoldAccent),
            };
            DrawSectionCard(viewW, ref y, "EarTailSway_Calib_Help_Sec2".Translate(), MintAccent, chestRows, keyColW: 162f);

            // Card 3: Appendage Parameters
            HelpRow[] appRows =
            {
                new("EarTailSway_Calib_Help_A1Title".Translate(), "EarTailSway_Calib_Help_A1Desc".Translate(), CyanAccent, showDot: true),
                new("EarTailSway_Calib_Help_A2Title".Translate(), "EarTailSway_Calib_Help_A2Desc".Translate(), OrangeAccent, showDot: true),
                new("EarTailSway_Calib_Help_A3Title".Translate(), "EarTailSway_Calib_Help_A3Desc".Translate(), Color.white),
                new("EarTailSway_Calib_Help_A4Title".Translate(), "EarTailSway_Calib_Help_A4Desc".Translate(), Color.white),
                new("EarTailSway_Calib_Help_A5Title".Translate(), "EarTailSway_Calib_Help_A5Desc".Translate(), Color.white),
            };
            DrawSectionCard(viewW, ref y, "EarTailSway_Calib_Help_Sec3".Translate(), OrangeAccent, appRows, keyColW: 162f);

            // Card 4: Tips
            HelpRow[] tipRows =
            {
                new("• 01", "EarTailSway_Calib_Help_Tip1".Translate(), GoldAccent),
                new("• 02", "EarTailSway_Calib_Help_Tip2".Translate(), GoldAccent),
                new("• 03", "EarTailSway_Calib_Help_Tip3".Translate(), GoldAccent),
            };
            DrawSectionCard(viewW, ref y, "EarTailSway_Calib_Help_Sec4".Translate(), GoldAccent, tipRows, keyColW: 48f);

            lastContentHeight = y + 8f;
            Widgets.EndScrollView();

            float btnW = 220f;
            Rect closeRect = new(inRect.x + (inRect.width - btnW) * 0.5f, inRect.yMax - 40f, btnW, 36f);
            if (Widgets.ButtonText(closeRect, "EarTailSway_Calib_HelpGotIt".Translate()))
            {
                SoundDefOf.Click.PlayOneShotOnCamera();
                Close();
            }
        }

        private static void DrawSectionCard(float width, ref float y, string title, Color accent, HelpRow[] rows, float keyColW)
        {
            const float padX = 14f;
            const float padTop = 10f;
            const float padBot = 10f;
            const float headerH = 26f;
            const float rowPadY = 6f;
            const float colGap = 12f;

            float descW = width - padX * 2f - keyColW - colGap;
            float totalRowsH = 0f;
            float[] rowHeights = new float[rows.Length];
            for (int i = 0; i < rows.Length; i++)
            {
                float dh = Text.CalcHeight(rows[i].Desc, descW);
                float kh = Text.CalcHeight(rows[i].Key, keyColW - (rows[i].ShowDot ? 16f : 0f));
                rowHeights[i] = Mathf.Max(24f, Mathf.Max(dh, kh)) + rowPadY * 2f;
                totalRowsH += rowHeights[i];
            }

            float cardH = padTop + headerH + 8f + totalRowsH + padBot;
            Rect cardRect = new(0f, y, width, cardH);
            Widgets.DrawBoxSolid(cardRect, CardBg);
            Widgets.DrawBoxSolid(new Rect(cardRect.x, cardRect.y, 4f, cardRect.height), accent);

            GUI.color = new Color(1f, 1f, 1f, 0.08f);
            Widgets.DrawBox(cardRect, 1);

            // Card Header
            float curY = cardRect.y + padTop;
            GUI.color = accent;
            Text.Anchor = TextAnchor.MiddleLeft;
            Widgets.Label(new Rect(cardRect.x + padX, curY, width - padX * 2f, headerH), title);
            Text.Anchor = TextAnchor.UpperLeft;

            curY += headerH + 2f;
            GUI.color = DividerColor;
            Widgets.DrawLineHorizontal(cardRect.x + padX, curY, width - padX * 2f);
            curY += 6f;

            // Structured Rows
            for (int i = 0; i < rows.Length; i++)
            {
                float rh = rowHeights[i];
                Rect rowRect = new(cardRect.x + padX - 4f, curY, width - padX * 2f + 8f, rh);
                if (i % 2 == 1)
                {
                    Widgets.DrawBoxSolid(rowRect, RowAltBg);
                }

                float keyX = cardRect.x + padX;
                float keyW = keyColW;
                if (rows[i].ShowDot)
                {
                    Widgets.DrawBoxSolid(new Rect(keyX, curY + rowPadY + 5f, 9f, 9f), rows[i].Accent);
                    keyX += 15f;
                    keyW -= 15f;
                }

                GUI.color = rows[i].Accent;
                Widgets.Label(new Rect(keyX, curY + rowPadY, keyW, rh - rowPadY), rows[i].Key);

                GUI.color = BodyTextColor;
                Widgets.Label(new Rect(cardRect.x + padX + keyColW + colGap, curY + rowPadY, descW, rh - rowPadY), rows[i].Desc);

                curY += rh;
            }

            GUI.color = Color.white;
            y += cardH + 12f;
        }
    }
}