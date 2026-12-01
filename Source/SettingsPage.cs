using UnityEngine;
using Verse;

namespace RitualControl
{
    // The vanilla settings page; the UI Rethemed add-on draws its own
    [StaticConstructorOnStartup]
    public static class SettingsPage
    {
        private const float Gap = 24f;
        private static readonly Listing_Standard left = new Listing_Standard();
        private static readonly Listing_Standard right = new Listing_Standard();

        // Session lifetime, from translations only
        private static readonly string waitTitle = "RitualControl_Settings_Wait".Translate();
        private static readonly string spareTitle = "RitualControl_Settings_Spare".Translate();
        private static readonly string windowTitle = "RitualControl_Settings_Window".Translate();
        private static readonly string safety = "RitualControl_Settings_Safety".Translate();
        private static readonly string safetyTip = "RitualControl_Settings_SafetyTip".Translate();
        private static readonly string fires = "RitualControl_Settings_Fires".Translate();
        private static readonly string firesTip = "RitualControl_Settings_FiresTip".Translate();
        private static readonly string patients = "RitualControl_Settings_Patients".Translate();
        private static readonly string patientsTip = "RitualControl_Settings_PatientsTip".Translate();
        private static readonly string gapTip = "RitualControl_Settings_GapTip".Translate();
        private static readonly string doctors = "RitualControl_Settings_Doctors".Translate();
        private static readonly string doctorsTip = "RitualControl_Settings_DoctorsTip".Translate();
        private static readonly string firefighters = "RitualControl_Settings_Firefighters".Translate();
        private static readonly string firefightersTip = "RitualControl_Settings_FirefightersTip".Translate();
        private static readonly string widthTip = "RitualControl_Settings_WidthTip".Translate();
        private static readonly string heightTip = "RitualControl_Settings_HeightTip".Translate();
        private static readonly string reset = "RitualControl_Settings_Reset".Translate();
        private static readonly string resetWindow = "RitualControl_Settings_ResetWindow".Translate();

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
            Heading(left, waitTitle);
            left.CheckboxLabeled(safety, ref settings.waitForSafety, safetyTip);
            left.CheckboxLabeled(fires, ref settings.waitForFires, firesTip);
            left.CheckboxLabeled(patients, ref settings.waitForPatients, patientsTip);
            settings.gapHours = Mathf.RoundToInt(left.SliderLabeled(gapLabel, settings.gapHours, 0f, 24f, 0.6f, gapTip));
            if (!settings.WaitsAreDefault && left.ButtonText(reset, null, 0.3f)) settings.ResetWaits();
            left.Gap();
            Heading(left, spareTitle);
            left.CheckboxLabeled(doctors, ref settings.spareDoctors, doctorsTip);
            left.CheckboxLabeled(firefighters, ref settings.spareFirefighters, firefightersTip);
            if (!settings.SparesAreDefault && left.ButtonText(reset, null, 0.3f)) settings.ResetSpares();
            left.End();

            right.Begin(new Rect(rect.xMax - half, rect.y, half, rect.height));
            Heading(right, windowTitle);
            WindowSize size = settings.size;
            size.widthScale = Mathf.Round(right.SliderLabeled(widthLabel, size.widthScale, size.widthRange.min, size.widthRange.max, 0.6f, widthTip) * 100f) / 100f;
            size.heightScale = Mathf.Round(right.SliderLabeled(heightLabel, size.heightScale, size.heightRange.min, size.heightRange.max, 0.6f, heightTip) * 100f) / 100f;
            if (!size.IsDefault && right.ButtonText(resetWindow, null, 0.3f)) size.Reset();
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
                gapLabel = "RitualControl_Settings_Gap".Translate() + ": " + "RitualControl_Settings_HoursValue".Translate(gapShown);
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
