using UIRethemed.Core;
using UnityEngine;
using Verse;

namespace RitualControl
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
            off = "RitualControl_Off".Translate();
            locked = "RitualControl_Locked".Translate();
            noLimit = "RitualControl_NoLimit".Translate();
            nothingSelected = "RitualControl_NothingSelected".Translate();
            failed = "RitualControl_Failed".Translate();
            listTitle = "RitualControl_ListTitle".Translate();
            onTitle = "RitualControl_OnTitle".Translate();
            onTip = "RitualControl_OnTip".Translate();
            problemTitle = "RitualControl_ProblemTitle".Translate();
            problemTip = "RitualControl_ProblemTip".Translate();
            switchTip = "RitualControl_SwitchTip".Translate();
            switchLockedTip = "RitualControl_SwitchLockedTip".Translate();
            cautionConfirm = "RitualControl_CautionConfirm".Translate();
            scheduleTitle = "RitualControl_Schedule".Translate();
            modeAtHour = "RitualControl_Mode_AtHour".Translate();
            modeBetween = "RitualControl_Mode_Between".Translate();
            modeWhenDue = "RitualControl_Mode_WhenDue".Translate();
            modeTip = "RitualControl_ModeTip".Translate();
            atHour = "RitualControl_AtHour".Translate();
            atHourTip = "RitualControl_AtHourTip".Translate();
            lateHours = "RitualControl_LateHours".Translate();
            lateHoursTip = "RitualControl_LateHoursTip".Translate();
            fromHour = "RitualControl_From".Translate();
            fromHourTip = "RitualControl_FromTip".Translate();
            toHour = "RitualControl_To".Translate();
            toHourTip = "RitualControl_ToTip".Translate();
            whenDueNote = "RitualControl_WhenDueNote".Translate();
            minDays = "RitualControl_MinDays".Translate();
            minDaysTip = "RitualControl_MinDaysTip".Translate();
            waitPenalty = "RitualControl_WaitPenalty".Translate();
            waitPenaltyTip = "RitualControl_WaitPenaltyTip".Translate();
            conditionsTitle = "RitualControl_Conditions".Translate();
            minColonists = "RitualControl_MinColonists".Translate();
            minColonistsTip = "RitualControl_MinColonistsTip".Translate();
            minMood = "RitualControl_MinMood".Translate();
            minMoodTip = "RitualControl_MinMoodTip".Translate();
            minQuality = "RitualControl_MinQuality".Translate();
            minQualityTip = "RitualControl_MinQualityTip".Translate();
            peopleTitle = "RitualControl_People".Translate();
            maxSpectators = "RitualControl_MaxSpectators".Translate();
            maxSpectatorsTip = "RitualControl_MaxSpectatorsTip".Translate();
            sleeping = "RitualControl_Sleeping".Translate();
            sleepingTip = "RitualControl_SleepingTip".Translate();
            areas = "RitualControl_Areas".Translate();
            areasTip = "RitualControl_AreasTip".Translate();
            slaves = "RitualControl_Slaves".Translate();
            slavesTip = "RitualControl_SlavesTip".Translate();
            spotTitle = "RitualControl_Spot".Translate();
            spotAny = "RitualControl_SpotAny".Translate();
            spotPin = "RitualControl_SpotPin".Translate();
            spotPinTip = "RitualControl_SpotPinTip".Translate();
            spotClear = "RitualControl_SpotClear".Translate();
            spotNone = "RitualControl_SpotNone".Translate();
            spotAbility = "RitualControl_SpotAbility".Translate();
            startNow = "RitualControl_StartNow".Translate();
            startNowTip = "RitualControl_StartNowTip".Translate();
            startNowNoMap = "RitualControl_StartNowNoMap".Translate();
            started = "RitualControl_StartedNow".Translate();
            anytimeNote = "RitualControl_AnytimeNote".Translate();
            dueNote = "RitualControl_DueNote".Translate();
            abilityNote = "RitualControl_AbilityNote".Translate();
            cautionNote = "RitualControl_CautionNote".Translate();
            lastStatus = "RitualControl_LastStatus".Translate();
            psychicHeading = "RitualControl_PsychicHeading".Translate();
            psychicNote = "RitualControl_PsychicNote".Translate();
            cautionPsychicNote = "RitualControl_CautionPsychicNote".Translate();
            cautionPsychicConfirm = "RitualControl_CautionPsychicConfirm".Translate();
            pawnNone = "RitualControl_PawnNone".Translate();
            invokerAny = "RitualControl_InvokerAny".Translate();
            invokerPick = "RitualControl_InvokerPick".Translate();
            invokerPickTip = "RitualControl_InvokerPickTip".Translate();
            invokerClear = "RitualControl_InvokerClear".Translate();
            targetNone = "RitualControl_TargetNone".Translate();
            targetPick = "RitualControl_TargetPick".Translate();
            targetPickTip = "RitualControl_TargetPickTip".Translate();
            targetClear = "RitualControl_TargetClear".Translate();
            maxChanters = "RitualControl_MaxChanters".Translate();
            maxChantersTip = "RitualControl_MaxChantersTip".Translate();
        }
    }
}
