using System;
using System.Collections.Generic;
using RitualControl;
using UIRethemed.Core;
using UnityEngine;
using Verse;

namespace RitualControlUIRethemed
{
    [StaticConstructorOnStartup]
    public static class CoreSettingsPage
    {
        private const string WindowKey = "Window";
        private const string WaitKey = "Wait";
        private const string SpareKey = "Spare";
        private const float Gap = 12f;

        // Every card starts open; a player's collapse lasts for the session
        private static readonly HashSet<string> open = new HashSet<string> { WindowKey, WaitKey, SpareKey };
        private static readonly SettingsCards cards = new SettingsCards("RitualControl", () => open);
        private static readonly Func<float, float, float> leftCards = LeftCards;
        private static readonly Func<float, float, float> rightCards = RightCards;
        private static readonly Action<Listing_Standard> windowCard = WindowCard;
        private static readonly Action<Listing_Standard> waitCard = WaitCard;
        private static readonly Action<Listing_Standard> spareCard = SpareCard;
        private static readonly Func<float, string> hoursText = v => "RitualControl_Settings_HoursValue".Translate(Mathf.RoundToInt(v));
        private static readonly Action<float> setGap = v => RitualControlMod.Settings.gapHours = Mathf.RoundToInt(v);

        // Session lifetime, from translations only
        private static readonly string tabName = "RitualControl_Settings_TabName".Translate();
        private static readonly string windowTitle = "RitualControl_Settings_Window".Translate();
        private static readonly string waitTitle = "RitualControl_Settings_Wait".Translate();
        private static readonly string spareTitle = "RitualControl_Settings_Spare".Translate();
        private static readonly string safety = "RitualControl_Settings_Safety".Translate();
        private static readonly string safetyTip = "RitualControl_Settings_SafetyTip".Translate();
        private static readonly string fires = "RitualControl_Settings_Fires".Translate();
        private static readonly string firesTip = "RitualControl_Settings_FiresTip".Translate();
        private static readonly string patients = "RitualControl_Settings_Patients".Translate();
        private static readonly string patientsTip = "RitualControl_Settings_PatientsTip".Translate();
        private static readonly string gap = "RitualControl_Settings_Gap".Translate();
        private static readonly string gapTip = "RitualControl_Settings_GapTip".Translate();
        private static readonly string doctors = "RitualControl_Settings_Doctors".Translate();
        private static readonly string doctorsTip = "RitualControl_Settings_DoctorsTip".Translate();
        private static readonly string firefighters = "RitualControl_Settings_Firefighters".Translate();
        private static readonly string firefightersTip = "RitualControl_Settings_FirefightersTip".Translate();
        private static readonly string reset = "RitualControl_Settings_Reset".Translate();
        private static readonly string resetTip = "RitualControl_Settings_ResetTip".Translate();
        private static readonly string resetNothing = "RitualControl_Settings_ResetNothing".Translate();
        private static readonly string resetWindow = "RitualControl_Settings_ResetWindow".Translate();
        private static readonly string resetWindowTip = "RitualControl_Settings_ResetWindowTip".Translate();
        private static readonly string allOn = "RitualControl_Settings_AllOn".Translate();
        private static readonly string changed = "RitualControl_Settings_Changed".Translate();

        private static readonly TabSize tabSize = new TabSize(new FloatRange(0.7f, 1.3f), new FloatRange(0.8f, 1.2f), false, true);
        private static Vector2 leftScroll;
        private static float leftHeight;
        private static Vector2 rightScroll;
        private static float rightHeight;
        private static string windowSummary = "";
        private static bool lastFitWidth;
        private static float lastWidth;
        private static bool lastFitHeight;
        private static float lastHeight;

        private static RitualControlSettings Settings => RitualControlMod.Settings;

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
            WindowSize size = Settings.size;
            if (windowSummary.Length == 0 || size.fitWidth != lastFitWidth || size.widthScale != lastWidth || size.fitHeight != lastFitHeight || size.heightScale != lastHeight)
            {
                lastFitWidth = size.fitWidth;
                lastWidth = size.widthScale;
                lastFitHeight = size.fitHeight;
                lastHeight = size.heightScale;
                Mirror(size);
                windowSummary = tabSize.Summary;
            }
            return windowSummary;
        }

        private static void WaitCard(Listing_Standard listing)
        {
            listing.ColumnWidth -= 2f;
            RitualControlSettings settings = Settings;
            SettingsCards.Tick(listing, Texts.SafetyTex, Theme.TextDim, safety, ref settings.waitForSafety, safetyTip, true);
            SettingsCards.Tick(listing, Texts.FireTex, Theme.TextDim, fires, ref settings.waitForFires, firesTip, true);
            SettingsCards.Tick(listing, Texts.PatientTex, Theme.TextDim, patients, ref settings.waitForPatients, patientsTip, true);
            cards.Slider(listing, gap, gapTip, settings.gapHours, 0f, 24f, 1f, hoursText, RitualControlSettings.UsualGapHours, setGap);
            if (SettingsCards.ResetButton(listing, reset, !settings.WaitsAreDefault, resetTip, resetNothing)) settings.ResetWaits();
        }

        private static void SpareCard(Listing_Standard listing)
        {
            listing.ColumnWidth -= 2f;
            RitualControlSettings settings = Settings;
            SettingsCards.Tick(listing, Texts.PatientTex, Theme.TextDim, doctors, ref settings.spareDoctors, doctorsTip, true);
            SettingsCards.Tick(listing, Texts.FireTex, Theme.TextDim, firefighters, ref settings.spareFirefighters, firefightersTip, true);
            if (SettingsCards.ResetButton(listing, reset, !settings.SparesAreDefault, resetTip, resetNothing)) settings.ResetSpares();
        }

        private static void WindowCard(Listing_Standard listing)
        {
            listing.ColumnWidth -= 2f;
            RitualControlSettings settings = Settings;
            Mirror(settings.size);
            tabSize.DoSettings(listing, tabName, cards);
            settings.size.fitWidth = tabSize.fitWidth;
            settings.size.widthScale = tabSize.widthScale;
            settings.size.fitHeight = tabSize.fitHeight;
            settings.size.heightScale = tabSize.heightScale;
            if (SettingsCards.ResetButton(listing, resetWindow, !settings.size.IsDefault, resetWindowTip, resetNothing)) settings.size.Reset();
        }

        private static void Mirror(WindowSize size)
        {
            tabSize.fitWidth = size.fitWidth;
            tabSize.widthScale = size.widthScale;
            tabSize.fitHeight = size.fitHeight;
            tabSize.heightScale = size.heightScale;
        }
    }
}
