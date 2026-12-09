using UnityEngine;
using Verse;

namespace RitualControl
{
    [StaticConstructorOnStartup]
    public static class SettingsPage
    {
        private const float Gap = 24f;
        private static readonly Listing_Standard left = new Listing_Standard();
        private static readonly Listing_Standard right = new Listing_Standard();


        // Rebuilt only when the value it shows changes
        private static string gapLabel = "";
        private static int gapShown = -1;
        private static string widthLabel = "";
        private static float widthShown = -1f;
        private static string heightLabel = "";
        private static float heightShown = -1f;

        public static void Draw(Rect rect)
        {
            RitualControlSettings settings = RitualControlMod.Settings;
            Relabel(settings);
            float half = Mathf.Floor((rect.width - Gap) / 2f);
            left.Begin(new Rect(rect.x, rect.y, half, rect.height));
            Heading(left, Texts.settingsWait);
            left.CheckboxLabeled(Texts.settingsSafety, ref settings.waitForSafety, Texts.settingsSafetyTip);
            left.CheckboxLabeled(Texts.settingsFires, ref settings.waitForFires, Texts.settingsFiresTip);
            left.CheckboxLabeled(Texts.settingsPatients, ref settings.waitForPatients, Texts.settingsPatientsTip);
            settings.gapHours = Mathf.RoundToInt(left.SliderLabeled(gapLabel, settings.gapHours, 0f, 24f, 0.6f, Texts.settingsGapTip));
            if (!settings.WaitsAreDefault && left.ButtonText(Texts.settingsReset, null, 0.3f)) settings.ResetWaits();
            left.Gap();
            Heading(left, Texts.settingsSpare);
            left.CheckboxLabeled(Texts.settingsDoctors, ref settings.spareDoctors, Texts.settingsDoctorsTip);
            left.CheckboxLabeled(Texts.settingsFirefighters, ref settings.spareFirefighters, Texts.settingsFirefightersTip);
            if (!settings.SparesAreDefault && left.ButtonText(Texts.settingsReset, null, 0.3f)) settings.ResetSpares();
            left.End();

            right.Begin(new Rect(rect.xMax - half, rect.y, half, rect.height));
            Heading(right, Texts.settingsWindow);
            WindowSize size = settings.size;
            size.widthScale = Mathf.Round(right.SliderLabeled(widthLabel, size.widthScale, size.widthRange.min, size.widthRange.max, 0.6f, Texts.settingsWidthTip) * 100f) / 100f;
            size.heightScale = Mathf.Round(right.SliderLabeled(heightLabel, size.heightScale, size.heightRange.min, size.heightRange.max, 0.6f, Texts.settingsHeightTip) * 100f) / 100f;
            if (!size.IsDefault && right.ButtonText(Texts.settingsResetWindow, null, 0.3f)) size.Reset();
            right.End();
        }

        private static void Heading(Listing_Standard listing, string title)
        {
            Text.Font = GameFont.Medium;
            listing.Label(title);
            Text.Font = GameFont.Small;
            listing.GapLine();
        }

        private static void Relabel(RitualControlSettings settings)
        {
            if (settings.gapHours != gapShown)
            {
                gapShown = settings.gapHours;
                gapLabel = Texts.settingsGap + ": " + "RitualControl_Settings_HoursValue".Translate(gapShown);
            }
            if (settings.size.widthScale != widthShown)
            {
                widthShown = settings.size.widthScale;
                widthLabel = "RitualControl_Settings_Width".Translate(widthShown.ToStringPercent());
            }
            if (settings.size.heightScale != heightShown)
            {
                heightShown = settings.size.heightScale;
                heightLabel = "RitualControl_Settings_Height".Translate(heightShown.ToStringPercent());
            }
        }
    }
}
