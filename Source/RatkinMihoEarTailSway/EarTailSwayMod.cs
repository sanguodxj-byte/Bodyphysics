using System;
using System.Collections.Generic;
using RimWorld;
using UnityEngine;
using Verse;
using Verse.Sound;

namespace RatkinMihoEarTailSway
{
    public readonly struct ResolvedPawnPhysicsMultipliers
    {
        public readonly bool Enabled;
        public readonly float EarMult;
        public readonly float TailMult;
        public readonly float WingMult;
        public readonly float AhogeMult;
        public readonly float ChestMult;

        public ResolvedPawnPhysicsMultipliers(
            bool enabled,
            float earMult,
            float tailMult,
            float wingMult,
            float ahogeMult,
            float chestMult)
        {
            Enabled = enabled;
            EarMult = earMult;
            TailMult = tailMult;
            WingMult = wingMult;
            AhogeMult = ahogeMult;
            ChestMult = chestMult;
        }

        public bool SameAs(in ResolvedPawnPhysicsMultipliers other)
        {
            return Enabled == other.Enabled
                && EarMult == other.EarMult
                && TailMult == other.TailMult
                && WingMult == other.WingMult
                && AhogeMult == other.AhogeMult
                && ChestMult == other.ChestMult;
        }
    }

    public sealed class RaceModPhysicsOverride : IExposable
    {
        public string modKey = string.Empty;
        public bool enabled = true;
        public float overallScale = 1.0f;
        public float earScale = 1.0f;
        public float tailScale = 1.0f;
        public float wingScale = 1.0f;
        public float ahogeScale = 1.0f;
        public float chestScale = 1.0f;

        public RaceModPhysicsOverride()
        {
        }

        public RaceModPhysicsOverride(string modKey)
        {
            this.modKey = modKey ?? string.Empty;
        }

        public bool IsDefault =>
            enabled
            && Mathf.Abs(overallScale - 1f) < 0.005f
            && Mathf.Abs(earScale - 1f) < 0.005f
            && Mathf.Abs(tailScale - 1f) < 0.005f
            && Mathf.Abs(wingScale - 1f) < 0.005f
            && Mathf.Abs(ahogeScale - 1f) < 0.005f
            && Mathf.Abs(chestScale - 1f) < 0.005f;

        public void ResetDefaults()
        {
            enabled = true;
            overallScale = 1.0f;
            earScale = 1.0f;
            tailScale = 1.0f;
            wingScale = 1.0f;
            ahogeScale = 1.0f;
            chestScale = 1.0f;
        }

        public void ExposeData()
        {
            Scribe_Values.Look(ref modKey, "modKey", string.Empty);
            Scribe_Values.Look(ref enabled, "enabled", true);
            Scribe_Values.Look(ref overallScale, "overallScale", 1.0f);
            Scribe_Values.Look(ref earScale, "earScale", 1.0f);
            Scribe_Values.Look(ref tailScale, "tailScale", 1.0f);
            Scribe_Values.Look(ref wingScale, "wingScale", 1.0f);
            Scribe_Values.Look(ref ahogeScale, "ahogeScale", 1.0f);
            Scribe_Values.Look(ref chestScale, "chestScale", 1.0f);
        }
    }

    public sealed class EarTailSwaySettings : ModSettings
    {
        public bool enabled = true;
        public float globalAmplitude = 1.0f;
        public bool affectedByWind = true;
        public bool affectedByInertia = true;
        public bool shelterUnderRoof = true;
        public bool enableIdleFlick = true;

        public bool enableMihoBreastPhysics = true;
        public bool disableChestInRigidArmor = true;
        public float mihoApparelTransmission = 0.85f;
        public bool distantViewPerformanceMode = true;

        // Legacy fine-grained global multipliers kept for backward config compatibility (default 1.0)
        public float windInfluence = 1.0f;
        public float movementInfluence = 1.0f;
        public float earAmplitude = 1.0f;
        public float tailAmplitude = 1.0f;
        public float wingAmplitude = 1.0f;
        public float mihoBreastAmplitude = 1.0f;

        public List<RaceModPhysicsOverride> raceOverrides = new();
        public List<BodySoftPhysics.UserChestCalibration> customChestCalibrations = new();
        public List<BodySoftPhysics.UserAppendageCalibration> customAppendageCalibrations = new();
        public bool calibratorHelpShown = false;

        private Dictionary<string, RaceModPhysicsOverride> overrideMap;
        private readonly Dictionary<ThingDef, ResolvedPawnPhysicsMultipliers> resolvedDefCache = new(32);
        private readonly Dictionary<string, ResolvedPawnPhysicsMultipliers> resolvedModKeyCache = new(32, StringComparer.OrdinalIgnoreCase);
        private bool resolvedBiotechValid;
        private ResolvedPawnPhysicsMultipliers resolvedBiotechMults;
        private int overrideRevision;
        private int cachedRev;
        private bool cachedEnabled;
        private float cachedGlobalAmp;
        private float cachedEarAmp;
        private float cachedTailAmp;
        private float cachedWingAmp;
        private float cachedBreastAmp;

        internal int OverrideRevision => overrideRevision;

        internal void NotifyOverridesMutated()
        {
            overrideRevision++;
        }

        public override void ExposeData()
        {
            base.ExposeData();
            Scribe_Values.Look(ref enabled, "enabled", true);
            Scribe_Values.Look(ref globalAmplitude, "globalAmplitude", 1.0f);
            Scribe_Values.Look(ref affectedByWind, "affectedByWind", true);
            Scribe_Values.Look(ref affectedByInertia, "affectedByInertia", true);
            Scribe_Values.Look(ref shelterUnderRoof, "shelterUnderRoof", true);
            Scribe_Values.Look(ref enableIdleFlick, "enableIdleFlick", true);
            Scribe_Values.Look(ref enableMihoBreastPhysics, "enableMihoBreastPhysics", true);
            Scribe_Values.Look(ref disableChestInRigidArmor, "disableChestInRigidArmor", true);
            Scribe_Values.Look(ref mihoApparelTransmission, "mihoApparelTransmission", 0.85f);
            Scribe_Values.Look(ref distantViewPerformanceMode, "distantViewPerformanceMode", true);

            Scribe_Values.Look(ref windInfluence, "windInfluence", 1.0f);
            Scribe_Values.Look(ref movementInfluence, "movementInfluence", 1.0f);
            Scribe_Values.Look(ref earAmplitude, "earAmplitude", 1.0f);
            Scribe_Values.Look(ref tailAmplitude, "tailAmplitude", 1.0f);
            Scribe_Values.Look(ref wingAmplitude, "wingAmplitude", 1.0f);
            Scribe_Values.Look(ref mihoBreastAmplitude, "mihoBreastAmplitude", 1.0f);

            Scribe_Collections.Look(ref raceOverrides, "raceOverrides", LookMode.Deep);
            if (raceOverrides == null)
            {
                raceOverrides = new List<RaceModPhysicsOverride>();
            }
            Scribe_Collections.Look(ref customChestCalibrations, "customChestCalibrations", LookMode.Deep);
            if (customChestCalibrations == null)
            {
                customChestCalibrations = new List<BodySoftPhysics.UserChestCalibration>();
            }
            Scribe_Collections.Look(ref customAppendageCalibrations, "customAppendageCalibrations", LookMode.Deep);
            if (customAppendageCalibrations == null)
            {
                customAppendageCalibrations = new List<BodySoftPhysics.UserAppendageCalibration>();
            }
            Scribe_Values.Look(ref calibratorHelpShown, "calibratorHelpShown", false);
        }

        public void ResetDefaults()
        {
            enabled = true;
            globalAmplitude = 1.0f;
            affectedByWind = true;
            affectedByInertia = true;
            shelterUnderRoof = true;
            enableIdleFlick = true;
            enableMihoBreastPhysics = true;
            disableChestInRigidArmor = true;
            mihoApparelTransmission = 0.85f;
            distantViewPerformanceMode = true;

            windInfluence = 1.0f;
            movementInfluence = 1.0f;
            earAmplitude = 1.0f;
            tailAmplitude = 1.0f;
            wingAmplitude = 1.0f;
            mihoBreastAmplitude = 1.0f;

            raceOverrides.Clear();
            RebuildOverrideMap();
        }

        public void RebuildOverrideMap()
        {
            if (overrideMap == null)
            {
                overrideMap = new Dictionary<string, RaceModPhysicsOverride>(StringComparer.OrdinalIgnoreCase);
            }
            else
            {
                overrideMap.Clear();
            }

            if (raceOverrides == null)
            {
                return;
            }

            for (int i = 0; i < raceOverrides.Count; i++)
            {
                RaceModPhysicsOverride ov = raceOverrides[i];
                if (ov != null && !string.IsNullOrEmpty(ov.modKey))
                {
                    overrideMap[ov.modKey] = ov;
                }
            }
            overrideRevision++;
        }

        public RaceModPhysicsOverride GetOverrideByModKey(string modKey)
        {
            if (string.IsNullOrEmpty(modKey))
            {
                return null;
            }

            if (overrideMap == null)
            {
                RebuildOverrideMap();
            }

            return overrideMap.TryGetValue(modKey, out RaceModPhysicsOverride ov) ? ov : null;
        }

        public RaceModPhysicsOverride GetOrCreateOverride(string modKey)
        {
            if (string.IsNullOrEmpty(modKey))
            {
                return new RaceModPhysicsOverride();
            }

            RaceModPhysicsOverride existing = GetOverrideByModKey(modKey);
            if (existing != null)
            {
                return existing;
            }

            var created = new RaceModPhysicsOverride(modKey);
            raceOverrides.Add(created);
            overrideMap[modKey] = created;
            overrideRevision++;
            return created;
        }

        public void PruneDefaultOverrides()
        {
            if (raceOverrides == null)
            {
                return;
            }

            bool changed = false;
            for (int i = raceOverrides.Count - 1; i >= 0; i--)
            {
                RaceModPhysicsOverride ov = raceOverrides[i];
                if (ov == null || string.IsNullOrEmpty(ov.modKey) || ov.IsDefault)
                {
                    raceOverrides.RemoveAt(i);
                    changed = true;
                }
            }

            if (changed)
            {
                RebuildOverrideMap();
            }
        }

        public ResolvedPawnPhysicsMultipliers ResolveMultipliersForPawn(Pawn pawn, AppendageKind kind = AppendageKind.None, PawnRenderNode node = null)
        {
            if (!enabled || globalAmplitude <= 0.001f)
            {
                return default;
            }

            if (cachedRev != overrideRevision
                || cachedEnabled != enabled
                || cachedGlobalAmp != globalAmplitude
                || cachedEarAmp != earAmplitude
                || cachedTailAmp != tailAmplitude
                || cachedWingAmp != wingAmplitude
                || cachedBreastAmp != mihoBreastAmplitude)
            {
                cachedRev = overrideRevision;
                cachedEnabled = enabled;
                cachedGlobalAmp = globalAmplitude;
                cachedEarAmp = earAmplitude;
                cachedTailAmp = tailAmplitude;
                cachedWingAmp = wingAmplitude;
                cachedBreastAmp = mihoBreastAmplitude;
                resolvedDefCache.Clear();
                resolvedModKeyCache.Clear();
                resolvedBiotechValid = false;
            }

            if (node != null)
            {
                string nodeModKey = ActiveRaceModCatalog.ResolveModKeyForNode(node);
                if (!string.IsNullOrEmpty(nodeModKey))
                {
                    if (resolvedModKeyCache.TryGetValue(nodeModKey, out ResolvedPawnPhysicsMultipliers cachedByModKey))
                    {
                        return cachedByModKey;
                    }
                    ResolvedPawnPhysicsMultipliers resolvedNodeMults = ResolveUncached(nodeModKey);
                    if (resolvedModKeyCache.Count >= 512)
                    {
                        resolvedModKeyCache.Clear();
                    }
                    resolvedModKeyCache[nodeModKey] = resolvedNodeMults;
                    return resolvedNodeMults;
                }
            }

            bool isBiotech = (kind == AppendageKind.BiotechDualEar || kind == AppendageKind.BiotechTail)
                && pawn?.def == ThingDefOf.Human;
            if (isBiotech)
            {
                if (resolvedBiotechValid)
                {
                    return resolvedBiotechMults;
                }
                resolvedBiotechMults = ResolveUncached(ActiveRaceModCatalog.BiotechModKey);
                resolvedBiotechValid = true;
                return resolvedBiotechMults;
            }

            ThingDef def = pawn?.def;
            if (def != null && def != ThingDefOf.Human && resolvedDefCache.TryGetValue(def, out ResolvedPawnPhysicsMultipliers cached))
            {
                return cached;
            }

            string modKey = ActiveRaceModCatalog.ResolveModKeyForPawn(pawn, kind, node);
            ResolvedPawnPhysicsMultipliers computed = ResolveUncached(modKey);
            if (def != null && def != ThingDefOf.Human)
            {
                if (resolvedDefCache.Count >= 512)
                {
                    resolvedDefCache.Clear();
                }
                resolvedDefCache[def] = computed;
            }
            return computed;
        }

        private ResolvedPawnPhysicsMultipliers ResolveUncached(string modKey)
        {
            RaceModPhysicsOverride ov = GetOverrideByModKey(modKey);
            if (ov != null && !ov.enabled)
            {
                return default;
            }

            float raceScale = ov != null ? ov.overallScale : 1.0f;
            float baseScale = globalAmplitude * raceScale;
            if (baseScale <= 0.001f)
            {
                return default;
            }

            return new ResolvedPawnPhysicsMultipliers(
                enabled: true,
                earMult: baseScale * earAmplitude * (ov != null ? ov.earScale : 1.0f),
                tailMult: baseScale * tailAmplitude * (ov != null ? ov.tailScale : 1.0f),
                wingMult: baseScale * wingAmplitude * (ov != null ? ov.wingScale : 1.0f),
                ahogeMult: baseScale * earAmplitude * (ov != null ? ov.ahogeScale : 1.0f),
                chestMult: baseScale * mihoBreastAmplitude * (ov != null ? ov.chestScale : 1.0f));
        }
    }

    public sealed class EarTailSwayMod : Mod
    {
        public static EarTailSwayMod Instance { get; private set; }
        public static EarTailSwaySettings Settings { get; private set; }

        private Vector2 raceListScrollPos = Vector2.zero;

        private static readonly Color RowStripeColor = new(1f, 1f, 1f, 0.045f);
        private static readonly Color StatusActiveColor = new(0.62f, 0.90f, 0.68f);
        private static readonly Color StatusCustomColor = new(1.00f, 0.84f, 0.44f);
        private static readonly Color StatusDisabledColor = new(0.92f, 0.50f, 0.48f);
        private static readonly Color MutedTextColor = new(0.72f, 0.74f, 0.78f);

        public EarTailSwayMod(ModContentPack content) : base(content)
        {
            Instance = this;
            Settings = GetSettings<EarTailSwaySettings>();
            var harmony = new HarmonyLib.Harmony("sideria.naturalbodyphysics");
            harmony.PatchAll(typeof(EarTailSwayMod).Assembly);
        }

        public override string SettingsCategory()
        {
            return "EarTailSway_Category".Translate();
        }

        public override void DoSettingsWindowContents(Rect inRect)
        {
            float y = inRect.y;
            float width = inRect.width;

            // Row 1: Master enable checkbox (left) + Reset Defaults button (right)
            const float resetBtnW = 138f;
            Rect enableRect = new(inRect.x, y, width - resetBtnW - 14f, 28f);
            Widgets.CheckboxLabeled(enableRect, "EarTailSway_Enabled".Translate(), ref Settings.enabled);
            TooltipHandler.TipRegion(enableRect, "EarTailSway_EnabledDesc".Translate());

            Rect resetRect = new(inRect.xMax - resetBtnW, y, resetBtnW, 28f);
            if (Widgets.ButtonText(resetRect, "EarTailSway_ResetDefaults".Translate()))
            {
                SoundDefOf.Click.PlayOneShotOnCamera();
                Settings.ResetDefaults();
            }
            y += 34f;

            // Row 2: Global sway amplitude slider (0% ~ 200%)
            Rect globalSliderRect = new(inRect.x, y, width, 30f);
            string globalLabel = $"{("EarTailSway_GlobalAmplitude".Translate())}: {Settings.globalAmplitude:P0}";
            Settings.globalAmplitude = Widgets.HorizontalSlider(
                globalSliderRect,
                Settings.globalAmplitude,
                0f,
                2.0f,
                middleAlignment: false,
                label: globalLabel,
                leftAlignedLabel: "0%",
                rightAlignedLabel: "200%",
                roundTo: 0.05f);
            TooltipHandler.TipRegion(globalSliderRect, "EarTailSway_GlobalAmplitudeDesc".Translate());
            y += 38f;

            // Row 3: Two-column toggles — Affected by Wind / Affected by Inertia
            float colGap = 24f;
            float colW = (width - colGap) * 0.5f;

            Rect windCheckRect = new(inRect.x, y, colW, 26f);
            Widgets.CheckboxLabeled(windCheckRect, "EarTailSway_AffectedByWind".Translate(), ref Settings.affectedByWind);
            TooltipHandler.TipRegion(windCheckRect, "EarTailSway_AffectedByWindDesc".Translate());

            Rect inertiaCheckRect = new(inRect.x + colW + colGap, y, colW, 26f);
            Widgets.CheckboxLabeled(inertiaCheckRect, "EarTailSway_AffectedByInertia".Translate(), ref Settings.affectedByInertia);
            TooltipHandler.TipRegion(inertiaCheckRect, "EarTailSway_AffectedByInertiaDesc".Translate());
            y += 30f;

            // Row 4: Two-column toggles — Roof wind shelter / Subtle idle twitch
            Rect roofCheckRect = new(inRect.x, y, colW, 26f);
            Color prevColor = GUI.color;
            if (!Settings.affectedByWind)
            {
                GUI.color = MutedTextColor;
            }
            Widgets.CheckboxLabeled(roofCheckRect, "EarTailSway_ShelterUnderRoof".Translate(), ref Settings.shelterUnderRoof, disabled: !Settings.affectedByWind);
            GUI.color = prevColor;
            TooltipHandler.TipRegion(roofCheckRect, "EarTailSway_ShelterUnderRoofDesc".Translate());

            Rect flickCheckRect = new(inRect.x + colW + colGap, y, colW, 26f);
            Widgets.CheckboxLabeled(flickCheckRect, "EarTailSway_IdleFlick".Translate(), ref Settings.enableIdleFlick);
            TooltipHandler.TipRegion(flickCheckRect, "EarTailSway_IdleFlickDesc".Translate());
            y += 30f;

            // Row 5: Two-column — Enable chest physics / Rigid armor auto-lock
            Rect chestCheckRect = new(inRect.x, y, colW, 26f);
            Widgets.CheckboxLabeled(chestCheckRect, "EarTailSway_MihoBreastEnabled".Translate(), ref Settings.enableMihoBreastPhysics);
            TooltipHandler.TipRegion(chestCheckRect, "EarTailSway_MihoBreastEnabledDesc".Translate());

            Rect rigidArmorRect = new(inRect.x + colW + colGap, y, colW, 26f);
            if (!Settings.enableMihoBreastPhysics)
            {
                GUI.color = MutedTextColor;
            }
            Widgets.CheckboxLabeled(rigidArmorRect, "EarTailSway_DisableChestInRigidArmor".Translate(), ref Settings.disableChestInRigidArmor, disabled: !Settings.enableMihoBreastPhysics);
            GUI.color = prevColor;
            TooltipHandler.TipRegion(rigidArmorRect, "EarTailSway_DisableChestInRigidArmorDesc".Translate());
            y += 30f;

            // Row 6: Compact apparel transmission slider (when chest physics enabled)
            if (Settings.enableMihoBreastPhysics)
            {
                Rect appRect = new(inRect.x, y, width, 28f);
                string appLabel = $"{("EarTailSway_MihoApparelTransmission".Translate())}: {Settings.mihoApparelTransmission:P0}";
                Settings.mihoApparelTransmission = Widgets.HorizontalSlider(
                    appRect,
                    Settings.mihoApparelTransmission,
                    0f,
                    1.2f,
                    middleAlignment: false,
                    label: appLabel,
                    leftAlignedLabel: "0%",
                    rightAlignedLabel: "120%",
                    roundTo: 0.05f);
                y += 34f;
            }
            else
            {
                y += 4f;
            }

            // Row 7: Distant view performance mode toggle (left) + Calibration Workbench button (right)
            Rect perfModeRect = new(inRect.x, y, colW, 26f);
            Widgets.CheckboxLabeled(perfModeRect, "EarTailSway_PerformanceMode".Translate(), ref Settings.distantViewPerformanceMode);
            TooltipHandler.TipRegion(perfModeRect, "EarTailSway_PerformanceModeDesc".Translate());

            Rect calibBtnRect = new(inRect.x + colW + colGap, y - 2f, colW, 28f);
            if (Widgets.ButtonText(calibBtnRect, "EarTailSway_OpenCalibrator".Translate()))
            {
                SoundDefOf.Click.PlayOneShotOnCamera();
                Find.WindowStack.Add(new Dialog_BodyPhysicsCalibrator(Settings));
            }
            TooltipHandler.TipRegion(calibBtnRect, "EarTailSway_OpenCalibratorDesc".Translate());
            y += 32f;

            // Section divider
            GUI.color = new Color(1f, 1f, 1f, 0.22f);
            Widgets.DrawLineHorizontal(inRect.x, y, width);
            GUI.color = prevColor;
            y += 10f;

            // Bottom section header: Loaded & Active Race Mods list
            IReadOnlyList<ActiveRaceModEntry> activeMods = ActiveRaceModCatalog.GetLoadedActiveRaceMods();

            Rect headerLeftRect = new(inRect.x, y, width * 0.56f, 24f);
            Text.Anchor = TextAnchor.MiddleLeft;
            Widgets.Label(headerLeftRect, "EarTailSway_ActiveRaceModsHeader".Translate(activeMods.Count));

            Rect headerRightRect = new(inRect.x + width * 0.56f, y, width * 0.44f, 24f);
            Text.Anchor = TextAnchor.MiddleRight;
            Text.Font = GameFont.Tiny;
            GUI.color = MutedTextColor;
            Widgets.Label(headerRightRect, "EarTailSway_ClickRaceModHint".Translate());
            GUI.color = prevColor;
            Text.Font = GameFont.Small;
            Text.Anchor = TextAnchor.UpperLeft;
            y += 28f;

            // Scrollable bordered list of loaded & active race mods
            float listHeight = Mathf.Max(120f, inRect.yMax - y);
            Rect listOuterRect = new(inRect.x, y, width, listHeight);
            Widgets.DrawMenuSection(listOuterRect);

            Rect listInnerRect = listOuterRect.ContractedBy(6f);
            if (activeMods.Count == 0)
            {
                Text.Anchor = TextAnchor.MiddleCenter;
                GUI.color = MutedTextColor;
                Widgets.Label(listInnerRect, "EarTailSway_NoActiveRaceMods".Translate());
                GUI.color = prevColor;
                Text.Anchor = TextAnchor.UpperLeft;
                return;
            }

            const float rowHeight = 38f;
            float viewHeight = activeMods.Count * rowHeight;
            Rect viewRect = new(0f, 0f, listInnerRect.width - (viewHeight > listInnerRect.height ? 18f : 2f), viewHeight);

            Widgets.BeginScrollView(listInnerRect, ref raceListScrollPos, viewRect);
            for (int i = 0; i < activeMods.Count; i++)
            {
                ActiveRaceModEntry entry = activeMods[i];
                Rect rowRect = new(0f, i * rowHeight, viewRect.width, rowHeight);

                if ((i & 1) == 1)
                {
                    Widgets.DrawBoxSolid(rowRect, RowStripeColor);
                }

                Widgets.DrawHighlightIfMouseover(rowRect);

                RaceModPhysicsOverride ov = Settings.GetOverrideByModKey(entry.ModKey);
                bool isDisabled = ov != null && !ov.enabled;
                bool isCustom = ov != null && !ov.IsDefault;

                float statusW = 86f;
                float partsW = Mathf.Min(230f, viewRect.width * 0.34f);
                float nameW = viewRect.width - statusW - partsW - 24f;

                // Race / Mod Display Name
                Rect nameRect = new(rowRect.x + 10f, rowRect.y, nameW, rowRect.height);
                Text.Anchor = TextAnchor.MiddleLeft;
                Text.Font = GameFont.Small;
                GUI.color = isDisabled ? MutedTextColor : Color.white;
                Widgets.Label(nameRect, entry.DisplayName.Truncate(nameW));

                // Active Parts Summary
                Rect partsRect = new(nameRect.xMax + 6f, rowRect.y, partsW, rowRect.height);
                Text.Font = GameFont.Tiny;
                GUI.color = MutedTextColor;
                Widgets.Label(partsRect, entry.BuildPartsSummary().Truncate(partsW));

                // Status Badge
                Rect statusRect = new(partsRect.xMax + 4f, rowRect.y, statusW, rowRect.height);
                Text.Anchor = TextAnchor.MiddleRight;
                Text.Font = GameFont.Tiny;
                if (isDisabled)
                {
                    GUI.color = StatusDisabledColor;
                    Widgets.Label(statusRect, "EarTailSway_Status_Disabled".Translate());
                }
                else if (isCustom)
                {
                    GUI.color = StatusCustomColor;
                    Widgets.Label(statusRect, "EarTailSway_Status_Custom".Translate());
                }
                else
                {
                    GUI.color = StatusActiveColor;
                    Widgets.Label(statusRect, "EarTailSway_Status_Active".Translate());
                }

                GUI.color = prevColor;
                Text.Font = GameFont.Small;
                Text.Anchor = TextAnchor.UpperLeft;

                TooltipHandler.TipRegion(rowRect, $"{entry.DisplayName}\n{entry.BuildPartsSummary()}\n{"EarTailSway_ClickRaceModHint".Translate()}");

                if (Widgets.ButtonInvisible(rowRect))
                {
                    SoundDefOf.Click.PlayOneShotOnCamera();
                    Find.WindowStack.Add(new Dialog_RacePartAmplitude(entry, Settings));
                }
            }
            Widgets.EndScrollView();
        }
    }
}
