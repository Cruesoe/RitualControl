using System;
using System.Collections.Generic;
using UIRethemed.Core;
using UnityEngine;
using Verse;

namespace AutoRituals
{
    [StaticConstructorOnStartup]
    public static class SettingsPage
    {
        private const string WindowKey = "Window";
        private const string WaitKey = "Wait";
        private const string SpareKey = "Spare";
        private const float Gap = 12f;

        // Every card starts open; a player's collapse lasts for the session
        private static readonly HashSet<string> open = new HashSet<string> { WindowKey, WaitKey, SpareKey };
        private static readonly SettingsCards cards = new SettingsCards("AutoRituals", () => open);
        private static readonly Func<float, float, float> leftCards = LeftCards;
        private static readonly Func<float, float, float> rightCards = RightCards;
        private static readonly Action<Listing_Standard> windowCard = WindowCard;
        private static readonly Action<Listing_Standard> waitCard = WaitCard;
        private static readonly Action<Listing_Standard> spareCard = SpareCard;
        private static readonly Func<float, string> hoursText = v => "AutoRituals_Settings_HoursValue".Translate(Mathf.RoundToInt(v));
        private static readonly Action<float> setGap = v => AutoRitualsMod.Settings.gapHours = Mathf.RoundToInt(v);

        // Session lifetime, from translations only
        private static readonly string tabName = "AutoRituals_Settings_TabName".Translate();
        private static readonly string windowTitle = "AutoRituals_Settings_Window".Translate();
        private static readonly string waitTitle = "AutoRituals_Settings_Wait".Translate();
        private static readonly string spareTitle = "AutoRituals_Settings_Spare".Translate();
        private static readonly string safety = "AutoRituals_Settings_Safety".Translate();
        private static readonly string safetyTip = "AutoRituals_Settings_SafetyTip".Translate();
        private static readonly string fires = "AutoRituals_Settings_Fires".Translate();
        private static readonly string firesTip = "AutoRituals_Settings_FiresTip".Translate();
        private static readonly string patients = "AutoRituals_Settings_Patients".Translate();
        private static readonly string patientsTip = "AutoRituals_Settings_PatientsTip".Translate();
        private static readonly string gap = "AutoRituals_Settings_Gap".Translate();
        private static readonly string gapTip = "AutoRituals_Settings_GapTip".Translate();
        private static readonly string doctors = "AutoRituals_Settings_Doctors".Translate();
        private static readonly string doctorsTip = "AutoRituals_Settings_DoctorsTip".Translate();
        private static readonly string firefighters = "AutoRituals_Settings_Firefighters".Translate();
        private static readonly string firefightersTip = "AutoRituals_Settings_FirefightersTip".Translate();
        private static readonly string reset = "AutoRituals_Settings_Reset".Translate();
        private static readonly string resetTip = "AutoRituals_Settings_ResetTip".Translate();
        private static readonly string resetNothing = "AutoRituals_Settings_ResetNothing".Translate();
        private static readonly string resetWindow = "AutoRituals_Settings_ResetWindow".Translate();
        private static readonly string resetWindowTip = "AutoRituals_Settings_ResetWindowTip".Translate();
        private static readonly string allOn = "AutoRituals_Settings_AllOn".Translate();
        private static readonly string changed = "AutoRituals_Settings_Changed".Translate();

        private static Vector2 leftScroll;
        private static float leftHeight;
        private static Vector2 rightScroll;
        private static float rightHeight;
        private static string windowSummary = "";
        private static bool lastFitWidth;
        private static float lastWidth;
        private static bool lastFitHeight;
        private static float lastHeight;

        private static AutoRitualsSettings Settings => AutoRitualsMod.Settings;

        public static void Draw(Rect rect)
        {
            float half = Mathf.Floor((rect.width - Gap) / 2f);
            try
            {
                leftHeight = cards.Column(new Rect(rect.x, rect.y, half, rect.height), ref leftScroll, leftHeight, leftCards);
                rightHeight = cards.Column(new Rect(rect.xMax - half, rect.y, half, rect.height), ref rightScroll, rightHeight, rightCards);
            }
            finally
            {
                Theme.CloseScrolls();
                Theme.Reset();
            }
            cards.Finish();
        }

        private static float LeftCards(float y, float width)
        {
            y = cards.Card(y, width, WaitKey, Texts.SafetyTex, waitTitle, Settings.WaitsAreDefault ? allOn : changed, waitCard);
            return cards.Card(y + 8f, width, SpareKey, Texts.PatientTex, spareTitle, Settings.SparesAreDefault ? allOn : changed, spareCard);
        }

        private static float RightCards(float y, float width) => cards.Card(y, width, WindowKey, Texts.WindowTex, windowTitle, WindowSummary(), windowCard);

        // Rebuilt only when the size settings change
        private static string WindowSummary()
        {
            TabSize size = Settings.size;
            if (windowSummary.Length == 0 || size.fitWidth != lastFitWidth || size.widthScale != lastWidth || size.fitHeight != lastFitHeight || size.heightScale != lastHeight)
            {
                lastFitWidth = size.fitWidth;
                lastWidth = size.widthScale;
                lastFitHeight = size.fitHeight;
                lastHeight = size.heightScale;
                windowSummary = size.Summary;
            }
            return windowSummary;
        }

        private static void WaitCard(Listing_Standard listing)
        {
            listing.ColumnWidth -= 2f;
            AutoRitualsSettings settings = Settings;
            SettingsCards.Tick(listing, Texts.SafetyTex, Theme.TextDim, safety, ref settings.waitForSafety, safetyTip, true);
            SettingsCards.Tick(listing, Texts.FireTex, Theme.TextDim, fires, ref settings.waitForFires, firesTip, true);
            SettingsCards.Tick(listing, Texts.PatientTex, Theme.TextDim, patients, ref settings.waitForPatients, patientsTip, true);
            cards.Slider(listing, gap, gapTip, settings.gapHours, 0f, 24f, 1f, hoursText, AutoRitualsSettings.UsualGapHours, setGap);
            if (SettingsCards.ResetButton(listing, reset, !settings.WaitsAreDefault, resetTip, resetNothing)) settings.ResetWaits();
        }

        private static void SpareCard(Listing_Standard listing)
        {
            listing.ColumnWidth -= 2f;
            AutoRitualsSettings settings = Settings;
            SettingsCards.Tick(listing, Texts.PatientTex, Theme.TextDim, doctors, ref settings.spareDoctors, doctorsTip, true);
            SettingsCards.Tick(listing, Texts.FireTex, Theme.TextDim, firefighters, ref settings.spareFirefighters, firefightersTip, true);
            if (SettingsCards.ResetButton(listing, reset, !settings.SparesAreDefault, resetTip, resetNothing)) settings.ResetSpares();
        }

        private static void WindowCard(Listing_Standard listing)
        {
            listing.ColumnWidth -= 2f;
            AutoRitualsSettings settings = Settings;
            settings.size.DoSettings(listing, tabName, cards);
            if (SettingsCards.ResetButton(listing, resetWindow, !settings.size.IsDefault, resetWindowTip, resetNothing)) settings.size.Reset();
        }
    }
}
