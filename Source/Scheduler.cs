using System.Collections.Generic;
using System.Linq;
using RimWorld;
using UnityEngine;
using Verse;
using Verse.AI.Group;

namespace RitualControl
{
    // Runs once at the start of each in-game hour on each player home map
    public static class Scheduler
    {
        private const int TicksPerHour = GenDate.TicksPerHour;
        private const int TicksPerDay = GenDate.TicksPerDay;

        public static void RunHour(Map map, RitualControlGame game)
        {
            List<RitualEntry> all = game.catalog.all;
            string? mapBlock = null;
            bool checkedMap = false;
            for (int i = 0; i < all.Count; i++)
            {
                RitualEntry entry = all[i];
                if (entry.locked != null || !game.TryGetConfig(entry, out RitualConfig config) || !config.enabled) continue;
                if (!Obliged(entry, config, out string waiting) || !Due(config, map, entry.Date != null, out waiting))
                {
                    CloseHours(entry, config, map);
                    string? problem = config.spotProblem ?? config.MissedText;
                    config.SetStatus(problem ?? waiting, problem != null);
                    continue;
                }
                if (!checkedMap)
                {
                    mapBlock = MapBlock(map, game);
                    checkedMap = true;
                }
                if (mapBlock != null)
                {
                    config.SetStatus(mapBlock, false);
                    config.Hold(GapTicks(map, game) > 0 ? "RitualControl_Status_AnotherRan".Translate() : mapBlock, map);
                    continue;
                }
                if (RitualStarter.TryStart(entry, config, map, false, out string reason))
                {
                    config.SetStatus("RitualControl_Status_Started".Translate(map.Parent.LabelCap), false);
                    mapBlock = "RitualControl_Status_AnotherStarted".Translate();
                }
                else
                {
                    config.SetStatus(reason, true);
                    if (!OnCooldown(entry, config, map)) config.Hold(reason, map);
                }
            }
        }

        // Turns a reason held on this map into a missed start, unless the ritual was held some other way since
        private static void CloseHours(RitualEntry entry, RitualConfig config, Map map)
        {
            if (config.held == null && config.missed == null) return;
            Precept_Ritual? ritual = entry.precept;
            bool heldSince = ritual != null && (ritual.lastFinishedTick >= config.heldTick || RitualUtility.GetActiveRitualsForPrecept(ritual).Any());
            if (heldSince || Find.TickManager.TicksGame - config.heldTick > TicksPerDay)
            {
                config.ForgetHeld();
                return;
            }
            if (config.held == null || config.heldMap != map.uniqueID) return;
            config.missed = config.held;
            config.held = null;
            if (ritual != null && !ritual.isAnytime && entry.kind == StartKind.Spot)
            {
                Messages.Message("RitualControl_Message_Missed".Translate(entry.label, config.missed), MessageTypeDefOf.NegativeEvent);
            }
        }

        // Waiting out a repeat penalty or cooldown is expected, not a missed start
        private static bool OnCooldown(RitualEntry entry, RitualConfig config, Map map)
        {
            if (entry.psychic != null) return !Find.PsychicRitualManager.CanInvoke(entry.psychic, map).Accepted;
            Precept_Ritual ritual = entry.precept!;
            return config.waitOutPenalty && ritual.RepeatPenaltyActive || ritual.abilityOnCooldownUntilTick > Find.TickManager.TicksGame;
        }

        // A ritual held only when due needs an active obligation, and a date ritual one no more days old than allowed
        public static bool Obliged(RitualEntry entry, RitualConfig config, out string waiting)
        {
            waiting = "";
            Precept_Ritual? ritual = entry.precept;
            if (ritual == null || ritual.isAnytime || entry.kind != StartKind.Spot) return true;
            RitualObligationTrigger_Date? date = entry.Date;
            List<RitualObligation>? obligations = ritual.activeObligations;
            if (!obligations.NullOrEmpty())
            {
                if (date == null || config.lateDays == RitualConfig.NoLimit) return true;
                for (int i = 0; i < obligations!.Count; i++)
                {
                    if (obligations[i].ActiveForTicks < (config.lateDays + 1) * TicksPerDay) return true;
                }
            }
            waiting = date != null
                ? "RitualControl_Status_NextDate".Translate(date.DateString, RitualDate.TicksUntil(date).ToStringTicksToPeriod())
                : "RitualControl_Status_NotDue".Translate();
            return false;
        }

        // Whether the ritual's own schedule allows a start now; days between starts don't apply to a yearly ritual
        public static bool Due(RitualConfig config, Map map, bool yearly, out string waiting)
        {
            int now = Find.TickManager.TicksGame;
            if (!yearly && config.minDays > 0 && config.lastStartTick >= 0 && now - config.lastStartTick < config.minDays * TicksPerDay)
            {
                waiting = "RitualControl_Status_Days".Translate((config.lastStartTick + config.minDays * TicksPerDay - now).ToStringTicksToPeriod());
                return false;
            }
            int from;
            int hours;
            switch (config.mode)
            {
                case ScheduleMode.AtHour:
                    from = config.hour;
                    hours = config.lateHours + 1;
                    break;
                case ScheduleMode.Between:
                    from = config.from;
                    hours = (config.to - config.from + 24) % 24;
                    if (hours == 0) hours = 24;
                    break;
                default:
                    waiting = "";
                    return true;
            }
            int into = (GenLocalDate.DayTick(map) - from * TicksPerHour + TicksPerDay) % TicksPerDay;
            if (into >= hours * TicksPerHour)
            {
                waiting = "RitualControl_Status_Waiting".Translate(Hour(from));
                return false;
            }
            if (config.lastStartTick >= 0 && now - config.lastStartTick <= into)
            {
                waiting = "RitualControl_Status_Done".Translate();
                return false;
            }
            waiting = "";
            return true;
        }

        public static string? MapBlock(Map map, RitualControlGame game)
        {
            RitualControlSettings settings = RitualControlMod.Settings;
            int gap = GapTicks(map, game);
            if (gap > 0) return "RitualControl_Status_Gap".Translate(gap.ToStringTicksToPeriod());
            if (RitualRunning(map)) return "RitualControl_Status_RitualRunning".Translate();
            if (GatheringsUtility.AnyLordJobPreventsNewRituals(map)) return "RitualControl_Status_Gathering".Translate();
            if (settings.waitForSafety && map.dangerWatcher.DangerRating != StoryDanger.None) return "RitualControl_Status_Danger".Translate();
            if (settings.waitForFires && FireInHome(map)) return "RitualControl_Status_Fire".Translate();
            if (settings.waitForPatients && UrgentPatient(map)) return "RitualControl_Status_Patient".Translate();
            return null;
        }

        // Ticks left of the wait after the last automatic start on the map
        private static int GapTicks(Map map, RitualControlGame game)
        {
            int last = game.LastStartOn(map);
            return last < 0 ? 0 : last + RitualControlMod.Settings.gapHours * TicksPerHour - Find.TickManager.TicksGame;
        }

        public static bool RitualRunning(Map map) => Find.IdeoManager.GetActiveRituals(map).Count > 0 || PsychicRitualRunning(map);

        private static bool PsychicRitualRunning(Map map)
        {
            List<Lord> lords = map.lordManager.lords;
            for (int i = 0; i < lords.Count; i++)
            {
                if (lords[i].LordJob is LordJob_PsychicRitual && lords[i].faction == Faction.OfPlayer) return true;
            }
            return false;
        }

        private static bool FireInHome(Map map)
        {
            List<Thing> fires = map.listerThings.ThingsOfDef(ThingDefOf.Fire);
            Area home = map.areaManager.Home;
            for (int i = 0; i < fires.Count; i++)
            {
                if (home[fires[i].Position]) return true;
            }
            return false;
        }

        private static bool UrgentPatient(Map map)
        {
            List<Pawn> pawns = map.mapPawns.FreeColonistsAndPrisonersSpawned;
            for (int i = 0; i < pawns.Count; i++)
            {
                if (HealthAIUtility.ShouldBeTendedNowByPlayerUrgent(pawns[i])) return true;
            }
            return false;
        }

        public static string? ColonyBlock(RitualConfig config, Map map)
        {
            List<Pawn> colonists = map.mapPawns.FreeColonistsSpawned;
            if (colonists.Count < config.minColonists) return "RitualControl_Status_FewColonists".Translate(config.minColonists);
            if (config.minMood > 0f)
            {
                float total = 0f;
                int count = 0;
                for (int i = 0; i < colonists.Count; i++)
                {
                    Need_Mood? mood = colonists[i].needs?.mood;
                    if (mood == null) continue;
                    total += mood.CurLevel;
                    count++;
                }
                if (count > 0 && total / count < config.minMood) return "RitualControl_Status_LowMood".Translate(config.minMood.ToStringPercent());
            }
            return null;
        }

        public static string Hour(int hour) => Mathf.Clamp(hour, 0, 24).ToString("00") + ":00";
    }
}
