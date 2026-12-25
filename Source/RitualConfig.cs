using Verse;

namespace RitualControl
{
    public class RitualConfig : IExposable
    {
        public const int NoLimit = -1;
        public const int MaxSpectatorsSetting = 30;

        public bool enabled;
        public ScheduleMode mode = ScheduleMode.Between;
        public int hour = 18;
        public int lateHours = 3;
        public int from = 10;
        public int to = 20;
        public int minDays;
        // Date rituals only: days after the date a start is still tried
        public int lateDays = NoLimit;
        public bool waitOutPenalty = true;
        public int minColonists = 1;
        public float minMood;
        public float minQuality;
        public int maxSpectators = NoLimit;
        public bool includeSleeping;
        public bool respectAreas = true;
        public bool includeSlaves = true;
        public Thing? pinned;
        public Pawn? invoker;
        public Pawn? target;
        public int maxChanters = NoLimit;
        public int lastStartTick = -1;
        // Why the last check while due couldn't start it, until it starts or its hours close
        public string? held;
        public int heldTick = -1;
        public int heldMap = -1;
        // The last held reason once its hours closed without a start
        public string? missed;

        // Not saved: the last check's result, shown in the tab
        public string status = "";
        public bool statusBad;
        // Not saved: why no home map has a spot for it, from the last spot check
        public string? spotProblem;

        public void SetStatus(string text, bool bad)
        {
            if (status == text && statusBad == bad) return;
            status = text;
            statusBad = bad;
            RitualControlGame.Changed();
        }

        public string? MissedText => missed == null ? null : (string)"RitualControl_Status_Missed".Translate(missed);

        public void Hold(string reason, Map map)
        {
            held = reason;
            heldTick = Find.TickManager.TicksGame;
            heldMap = map.uniqueID;
            missed = null;
        }

        public void ForgetHeld()
        {
            held = null;
            missed = null;
        }

        public void ClearStatus()
        {
            status = spotProblem ?? MissedText ?? "";
            statusBad = status.Length > 0;
            RitualControlGame.Changed();
        }

        public void CheckSpots(RitualEntry entry)
        {
            string? before = spotProblem;
            spotProblem = enabled ? RitualStarter.SpotProblem(entry) : null;
            if (spotProblem != null) SetStatus(spotProblem, true);
            else if (before != null && status == before) ClearStatus();
        }

        public void ExposeData()
        {
            if (Scribe.mode == LoadSaveMode.Saving)
            {
                if (pinned != null && (pinned.Destroyed || !pinned.Spawned)) pinned = null;
                if (Gone(invoker)) invoker = null;
                if (Gone(target)) target = null;
            }
            Scribe_Values.Look(ref enabled, "enabled");
            Scribe_Values.Look(ref mode, "mode", ScheduleMode.Between);
            Scribe_Values.Look(ref hour, "hour", 18);
            Scribe_Values.Look(ref lateHours, "lateHours", 3);
            Scribe_Values.Look(ref from, "from", 10);
            Scribe_Values.Look(ref to, "to", 20);
            Scribe_Values.Look(ref minDays, "minDays");
            Scribe_Values.Look(ref lateDays, "lateDays", NoLimit);
            Scribe_Values.Look(ref waitOutPenalty, "waitOutPenalty", true);
            Scribe_Values.Look(ref minColonists, "minColonists", 1);
            Scribe_Values.Look(ref minMood, "minMood");
            Scribe_Values.Look(ref minQuality, "minQuality");
            Scribe_Values.Look(ref maxSpectators, "maxSpectators", NoLimit);
            Scribe_Values.Look(ref includeSleeping, "includeSleeping");
            Scribe_Values.Look(ref respectAreas, "respectAreas", true);
            Scribe_Values.Look(ref includeSlaves, "includeSlaves", true);
            Scribe_References.Look(ref pinned, "pinned");
            Scribe_References.Look(ref invoker, "invoker");
            Scribe_References.Look(ref target, "target");
            Scribe_Values.Look(ref maxChanters, "maxChanters", NoLimit);
            Scribe_Values.Look(ref lastStartTick, "lastStartTick", -1);
            Scribe_Values.Look(ref held, "held");
            Scribe_Values.Look(ref heldTick, "heldTick", -1);
            Scribe_Values.Look(ref heldMap, "heldMap", -1);
            Scribe_Values.Look(ref missed, "missed");
        }

        public static bool Gone(Pawn? pawn) => pawn != null && (pawn.Dead || pawn.Destroyed || pawn.Discarded);
    }
}
