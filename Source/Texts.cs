using UIRethemed.Core;
using UnityEngine;
using Verse;

namespace AutoRituals
{
    // Session lifetime: built from translations on first use
    [StaticConstructorOnStartup]
    public static class Texts
    {
        public static readonly Texture2D TitleTex = CoreWidgets.Icon("users-three");
        public static readonly Texture2D ListTex = CoreWidgets.Icon("list");
        public static readonly Texture2D ScheduleTex = CoreWidgets.Icon("clock");
        public static readonly Texture2D ConditionsTex = CoreWidgets.Icon("sliders");
        public static readonly Texture2D PeopleTex = CoreWidgets.Icon("users");
        public static readonly Texture2D SpotTex = CoreWidgets.Icon("map-pin");
        public static readonly Texture2D StartTex = CoreWidgets.Icon("play");
        public static readonly Texture2D OnTex = CoreWidgets.Icon("check-circle");
        public static readonly Texture2D ProblemTex = CoreWidgets.Icon("warning");
        public static readonly Texture2D LockTex = CoreWidgets.Icon("lock");
        public static readonly Texture2D SafetyTex = CoreWidgets.Icon("shield");
        public static readonly Texture2D FireTex = CoreWidgets.Icon("fire");
        public static readonly Texture2D PatientTex = CoreWidgets.Icon("first-aid");
        public static readonly Texture2D GapTex = CoreWidgets.Icon("hourglass");
        public static readonly Texture2D WindowTex = CoreWidgets.Icon("frame-corners");

        public static readonly string[] Hours = new string[25];
        public static readonly string[] Numbers = new string[61];
        public static readonly string[] Percents = new string[101];

        private static bool loaded;

        public static string off = "", locked = "", noLimit = "", nothingSelected = "", failed = "";
        public static string listTitle = "", onTitle = "", onTip = "", problemTitle = "", problemTip = "";
        public static string switchTip = "", switchLockedTip = "", cautionConfirm = "";
        public static string scheduleTitle = "", modeAtHour = "", modeBetween = "", modeWhenDue = "", modeTip = "";
        public static string atHour = "", atHourTip = "", lateHours = "", lateHoursTip = "", fromHour = "", fromHourTip = "", toHour = "", toHourTip = "", whenDueNote = "";
        public static string minDays = "", minDaysTip = "", waitPenalty = "", waitPenaltyTip = "";
        public static string conditionsTitle = "", minColonists = "", minColonistsTip = "", minMood = "", minMoodTip = "", minQuality = "", minQualityTip = "";
        public static string peopleTitle = "", maxSpectators = "", maxSpectatorsTip = "", sleeping = "", sleepingTip = "", areas = "", areasTip = "", slaves = "", slavesTip = "";
        public static string spotTitle = "", spotAny = "", spotPin = "", spotPinTip = "", spotClear = "", spotNone = "", spotAbility = "";
        public static string startNow = "", startNowTip = "", startNowNoMap = "", started = "";
        public static string anytimeNote = "", dueNote = "", abilityNote = "", cautionNote = "", lastStatus = "";
        public static string psychicHeading = "", psychicNote = "", cautionPsychicNote = "", cautionPsychicConfirm = "", pawnNone = "";
        public static string invokerAny = "", invokerPick = "", invokerPickTip = "", invokerClear = "";
        public static string targetNone = "", targetPick = "", targetPickTip = "", targetClear = "", maxChanters = "", maxChantersTip = "";

        public static void Load()
        {
            if (loaded) return;
            loaded = true;
            for (int i = 0; i < Hours.Length; i++) Hours[i] = Scheduler.Hour(i);
            for (int i = 0; i < Numbers.Length; i++) Numbers[i] = i.ToString();
            for (int i = 0; i < Percents.Length; i++) Percents[i] = i + "%";
            off = "AutoRituals_Off".Translate();
            locked = "AutoRituals_Locked".Translate();
            noLimit = "AutoRituals_NoLimit".Translate();
            nothingSelected = "AutoRituals_NothingSelected".Translate();
            failed = "AutoRituals_Failed".Translate();
            listTitle = "AutoRituals_ListTitle".Translate();
            onTitle = "AutoRituals_OnTitle".Translate();
            onTip = "AutoRituals_OnTip".Translate();
            problemTitle = "AutoRituals_ProblemTitle".Translate();
            problemTip = "AutoRituals_ProblemTip".Translate();
            switchTip = "AutoRituals_SwitchTip".Translate();
            switchLockedTip = "AutoRituals_SwitchLockedTip".Translate();
            cautionConfirm = "AutoRituals_CautionConfirm".Translate();
            scheduleTitle = "AutoRituals_Schedule".Translate();
            modeAtHour = "AutoRituals_Mode_AtHour".Translate();
            modeBetween = "AutoRituals_Mode_Between".Translate();
            modeWhenDue = "AutoRituals_Mode_WhenDue".Translate();
            modeTip = "AutoRituals_ModeTip".Translate();
            atHour = "AutoRituals_AtHour".Translate();
            atHourTip = "AutoRituals_AtHourTip".Translate();
            lateHours = "AutoRituals_LateHours".Translate();
            lateHoursTip = "AutoRituals_LateHoursTip".Translate();
            fromHour = "AutoRituals_From".Translate();
            fromHourTip = "AutoRituals_FromTip".Translate();
            toHour = "AutoRituals_To".Translate();
            toHourTip = "AutoRituals_ToTip".Translate();
            whenDueNote = "AutoRituals_WhenDueNote".Translate();
            minDays = "AutoRituals_MinDays".Translate();
            minDaysTip = "AutoRituals_MinDaysTip".Translate();
            waitPenalty = "AutoRituals_WaitPenalty".Translate();
            waitPenaltyTip = "AutoRituals_WaitPenaltyTip".Translate();
            conditionsTitle = "AutoRituals_Conditions".Translate();
            minColonists = "AutoRituals_MinColonists".Translate();
            minColonistsTip = "AutoRituals_MinColonistsTip".Translate();
            minMood = "AutoRituals_MinMood".Translate();
            minMoodTip = "AutoRituals_MinMoodTip".Translate();
            minQuality = "AutoRituals_MinQuality".Translate();
            minQualityTip = "AutoRituals_MinQualityTip".Translate();
            peopleTitle = "AutoRituals_People".Translate();
            maxSpectators = "AutoRituals_MaxSpectators".Translate();
            maxSpectatorsTip = "AutoRituals_MaxSpectatorsTip".Translate();
            sleeping = "AutoRituals_Sleeping".Translate();
            sleepingTip = "AutoRituals_SleepingTip".Translate();
            areas = "AutoRituals_Areas".Translate();
            areasTip = "AutoRituals_AreasTip".Translate();
            slaves = "AutoRituals_Slaves".Translate();
            slavesTip = "AutoRituals_SlavesTip".Translate();
            spotTitle = "AutoRituals_Spot".Translate();
            spotAny = "AutoRituals_SpotAny".Translate();
            spotPin = "AutoRituals_SpotPin".Translate();
            spotPinTip = "AutoRituals_SpotPinTip".Translate();
            spotClear = "AutoRituals_SpotClear".Translate();
            spotNone = "AutoRituals_SpotNone".Translate();
            spotAbility = "AutoRituals_SpotAbility".Translate();
            startNow = "AutoRituals_StartNow".Translate();
            startNowTip = "AutoRituals_StartNowTip".Translate();
            startNowNoMap = "AutoRituals_StartNowNoMap".Translate();
            started = "AutoRituals_StartedNow".Translate();
            anytimeNote = "AutoRituals_AnytimeNote".Translate();
            dueNote = "AutoRituals_DueNote".Translate();
            abilityNote = "AutoRituals_AbilityNote".Translate();
            cautionNote = "AutoRituals_CautionNote".Translate();
            lastStatus = "AutoRituals_LastStatus".Translate();
            psychicHeading = "AutoRituals_PsychicHeading".Translate();
            psychicNote = "AutoRituals_PsychicNote".Translate();
            cautionPsychicNote = "AutoRituals_CautionPsychicNote".Translate();
            cautionPsychicConfirm = "AutoRituals_CautionPsychicConfirm".Translate();
            pawnNone = "AutoRituals_PawnNone".Translate();
            invokerAny = "AutoRituals_InvokerAny".Translate();
            invokerPick = "AutoRituals_InvokerPick".Translate();
            invokerPickTip = "AutoRituals_InvokerPickTip".Translate();
            invokerClear = "AutoRituals_InvokerClear".Translate();
            targetNone = "AutoRituals_TargetNone".Translate();
            targetPick = "AutoRituals_TargetPick".Translate();
            targetPickTip = "AutoRituals_TargetPickTip".Translate();
            targetClear = "AutoRituals_TargetClear".Translate();
            maxChanters = "AutoRituals_MaxChanters".Translate();
            maxChantersTip = "AutoRituals_MaxChantersTip".Translate();
        }
    }
}
