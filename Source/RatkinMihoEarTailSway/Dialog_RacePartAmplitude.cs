using RimWorld;
using UnityEngine;
using Verse;
using Verse.Sound;

namespace RatkinMihoEarTailSway
{
    /// <summary>
    /// Per-race-mod popup dialog opened by left-clicking any loaded &amp; active race mod row
    /// in the Mod Settings list, allowing individual part amplitude adjustments.
    /// </summary>
    public sealed class Dialog_RacePartAmplitude : Window
    {
        private readonly ActiveRaceModEntry entry;
        private readonly EarTailSwaySettings settings;
        private readonly RaceModPhysicsOverride raceOverride;
        private readonly int activePartCount;

        public Dialog_RacePartAmplitude(ActiveRaceModEntry entry, EarTailSwaySettings settings)
        {
            this.entry = entry;
            this.settings = settings;
            raceOverride = settings.GetOrCreateOverride(entry.ModKey);

            int count = 0;
            if (entry.HasEars) count++;
            if (entry.HasTail) count++;
            if (entry.HasWings) count++;
            if (entry.HasAhoge) count++;
            if (entry.HasChest) count++;
            activePartCount = count;

            doCloseX = true;
            absorbInputAroundWindow = true;
            closeOnClickedOutside = true;
            draggable = true;
            forcePause = false;
        }

        public override Vector2 InitialSize => new(456f, 212f + activePartCount * 42f);

        public override void DoWindowContents(Rect inRect)
        {
            float y = inRect.y;
            float w = inRect.width;
            Color prevColor = GUI.color;

            // Title
            Text.Font = GameFont.Medium;
            Text.Anchor = TextAnchor.MiddleLeft;
            Rect titleRect = new(inRect.x, y, w - 26f, 34f);
            Widgets.Label(titleRect, entry.DisplayName.Truncate(titleRect.width));
            Text.Font = GameFont.Small;
            Text.Anchor = TextAnchor.UpperLeft;
            y += 38f;

            GUI.color = new Color(1f, 1f, 1f, 0.22f);
            Widgets.DrawLineHorizontal(inRect.x, y, w);
            GUI.color = prevColor;
            y += 10f;

            bool prevEnabled = raceOverride.enabled;
            float prevOverall = raceOverride.overallScale;
            float prevEar = raceOverride.earScale;
            float prevTail = raceOverride.tailScale;
            float prevWing = raceOverride.wingScale;
            float prevAhoge = raceOverride.ahogeScale;
            float prevChest = raceOverride.chestScale;

            // Race Enable Toggle
            Rect enableRect = new(inRect.x, y, w, 26f);
            Widgets.CheckboxLabeled(enableRect, "EarTailSway_RacePopup_Enabled".Translate(), ref raceOverride.enabled);
            y += 32f;

            if (!raceOverride.enabled)
            {
                GUI.color = new Color(0.65f, 0.67f, 0.72f);
            }

            // Overall Race Multiplier
            raceOverride.overallScale = DrawPartSlider(
                inRect.x, ref y, w,
                "EarTailSway_RacePopup_Overall".Translate(),
                raceOverride.overallScale,
                disabled: !raceOverride.enabled);

            y += 4f;
            GUI.color = new Color(1f, 1f, 1f, 0.16f);
            Widgets.DrawLineHorizontal(inRect.x, y, w);
            GUI.color = !raceOverride.enabled ? new Color(0.65f, 0.67f, 0.72f) : prevColor;
            y += 10f;

            // Individual Part Sliders (only shown for parts actually active on this race mod)
            if (entry.HasEars)
            {
                raceOverride.earScale = DrawPartSlider(
                    inRect.x, ref y, w,
                    "EarTailSway_RacePopup_PartFormat".Translate(entry.EarLabelKey.Translate()),
                    raceOverride.earScale,
                    disabled: !raceOverride.enabled);
            }

            if (entry.HasTail)
            {
                raceOverride.tailScale = DrawPartSlider(
                    inRect.x, ref y, w,
                    "EarTailSway_RacePopup_PartFormat".Translate(entry.TailLabelKey.Translate()),
                    raceOverride.tailScale,
                    disabled: !raceOverride.enabled);
            }

            if (entry.HasWings)
            {
                raceOverride.wingScale = DrawPartSlider(
                    inRect.x, ref y, w,
                    "EarTailSway_RacePopup_PartFormat".Translate("EarTailSway_Part_Wings".Translate()),
                    raceOverride.wingScale,
                    disabled: !raceOverride.enabled);
            }

            if (entry.HasAhoge)
            {
                raceOverride.ahogeScale = DrawPartSlider(
                    inRect.x, ref y, w,
                    "EarTailSway_RacePopup_PartFormat".Translate("EarTailSway_Part_Ahoge".Translate()),
                    raceOverride.ahogeScale,
                    disabled: !raceOverride.enabled);
            }

            if (entry.HasChest)
            {
                bool chestGloballyOff = !settings.enableMihoBreastPhysics;
                Color beforeChestColor = GUI.color;
                if (chestGloballyOff)
                {
                    GUI.color = new Color(0.60f, 0.62f, 0.66f);
                }

                string chestTitle = chestGloballyOff
                    ? "EarTailSway_RacePopup_PartGloballyOff".Translate("EarTailSway_Part_Chest".Translate())
                    : "EarTailSway_RacePopup_PartFormat".Translate("EarTailSway_Part_Chest".Translate());

                raceOverride.chestScale = DrawPartSlider(
                    inRect.x, ref y, w,
                    chestTitle,
                    raceOverride.chestScale,
                    disabled: !raceOverride.enabled || chestGloballyOff);
                GUI.color = beforeChestColor;
            }

            GUI.color = prevColor;

            if (raceOverride.enabled != prevEnabled
                || raceOverride.overallScale != prevOverall
                || raceOverride.earScale != prevEar
                || raceOverride.tailScale != prevTail
                || raceOverride.wingScale != prevWing
                || raceOverride.ahogeScale != prevAhoge
                || raceOverride.chestScale != prevChest)
            {
                settings.NotifyOverridesMutated();
            }

            // Bottom Action Buttons
            const float btnH = 32f;
            const float btnW = 122f;
            float btnY = inRect.yMax - btnH;

            Rect resetRect = new(inRect.x, btnY, btnW, btnH);
            if (Widgets.ButtonText(resetRect, "EarTailSway_RacePopup_Reset".Translate()))
            {
                SoundDefOf.Click.PlayOneShotOnCamera();
                raceOverride.ResetDefaults();
                settings.NotifyOverridesMutated();
            }

            Rect okRect = new(inRect.xMax - btnW, btnY, btnW, btnH);
            if (Widgets.ButtonText(okRect, "EarTailSway_RacePopup_Confirm".Translate()))
            {
                SoundDefOf.Click.PlayOneShotOnCamera();
                settings.NotifyOverridesMutated();
                Close();
            }
        }

        public override void PostClose()
        {
            base.PostClose();
            settings.PruneDefaultOverrides();
            settings.NotifyOverridesMutated();
            EarTailSwayMod.Instance?.WriteSettings();
        }

        private static float DrawPartSlider(float x, ref float y, float width, string title, float val, bool disabled)
        {
            Rect r = new(x, y, width, 32f);
            string label = $"{title}: {val:P0}";
            float next = Widgets.HorizontalSlider(
                r,
                val,
                0f,
                2.0f,
                middleAlignment: false,
                label: label,
                leftAlignedLabel: "0%",
                rightAlignedLabel: "200%",
                roundTo: 0.05f);
            y += 42f;
            return disabled ? val : next;
        }
    }
}
