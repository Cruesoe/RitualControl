using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using RimWorld;
using UnityEngine;
using Verse;

namespace RitualControl
{
    // Starts a ritual through its own begin-ritual dialog, without showing it, so every mod's dialog logic still applies
    public static class RitualStarter
    {
        private const int MaxTries = 3;
        private const int MaxCandidates = 12;

        private static readonly FieldInfo? AssignmentsField = typeof(Dialog_BeginRitual).GetField("assignments", BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public);
        private static readonly FieldInfo? FilterField = typeof(Dialog_BeginRitual).GetField("filter", BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public);
        private static readonly MethodInfo? StartMethod = typeof(Dialog_BeginLordJob).GetMethod("Start", BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public, null, Type.EmptyTypes, null);
        private static readonly MethodInfo? BlockingIssuesMethod = typeof(Dialog_BeginLordJob).GetMethod("BlockingIssues", BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public, null, Type.EmptyTypes, null);
        private static bool reportedMissing;

        // Reused within one call; never held across calls
        private static readonly List<Candidate> candidates = new List<Candidate>();
        private static readonly List<Pawn> pawns = new List<Pawn>();

        private struct Candidate
        {
            public TargetInfo target;
            public RitualObligation? obligation;
            public Pawn? organizer;
            public Ability? ability;
        }

        public static bool TryStart(RitualEntry entry, RitualConfig config, Map map, bool forced, out string reason)
        {
            try
            {
                if (entry.kind == StartKind.Psychic) return PsychicStarter.TryStart(entry, config, map, forced, out reason);
                return TryStartInner(entry, config, map, forced, out reason);
            }
            catch (Exception ex)
            {
                Log.ErrorOnce("[Ritual Control] Couldn't start " + entry.label + ": " + ex, entry.id ^ 0x2A1F);
                reason = "RitualControl_Status_Error".Translate();
                return false;
            }
            finally
            {
                candidates.Clear();
                pawns.Clear();
            }
        }

        private static bool TryStartInner(RitualEntry entry, RitualConfig config, Map map, bool forced, out string reason)
        {
            Precept_Ritual ritual = entry.precept!;
            if (entry.locked != null)
            {
                reason = entry.locked;
                return false;
            }
            if (AssignmentsField == null || FilterField == null || StartMethod == null)
            {
                if (!reportedMissing)
                {
                    reportedMissing = true;
                    Log.Error("[Ritual Control] The game's begin-ritual dialog has changed; rituals can't be started automatically.");
                }
                reason = "RitualControl_Status_Error".Translate();
                return false;
            }
            if (!forced)
            {
                if (config.waitOutPenalty && ritual.RepeatPenaltyActive)
                {
                    reason = "RitualControl_Status_Penalty".Translate(ritual.RepeatPenaltyTimeLeft);
                    return false;
                }
                string? colony = Scheduler.ColonyBlock(config, map);
                if (colony != null)
                {
                    reason = colony;
                    return false;
                }
            }
            if (ritual.abilityOnCooldownUntilTick > Find.TickManager.TicksGame)
            {
                reason = "AbilityOnCooldown".Translate((ritual.abilityOnCooldownUntilTick - Find.TickManager.TicksGame).ToStringTicksToPeriod()).Resolve();
                return false;
            }
            if (GatheringsUtility.AnyLordJobPreventsNewRituals(map))
            {
                reason = "RitualControl_Status_Gathering".Translate();
                return false;
            }

            string? none = entry.kind == StartKind.Ability ? Organizers(entry, config, map) : Spots(entry, config, map);
            if (candidates.Count == 0)
            {
                reason = none ?? "RitualControl_Status_NoSpot".Translate();
                if (entry.kind == StartKind.Spot) config.spotProblem = SpotProblem(entry);
                return false;
            }
            config.spotProblem = null;

            Dialog_BeginRitual? best = null;
            float bestQuality = float.MinValue;
            string? firstFail = null;
            int tries = 0;
            for (int i = 0; i < candidates.Count && tries < MaxTries; i++)
            {
                Candidate candidate = candidates[i];
                string? why = ritual.behavior.CanStartRitualNow(candidate.target, ritual, null, null);
                if (!why.NullOrEmpty())
                {
                    firstFail ??= why;
                    continue;
                }
                tries++;
                Action? confirm = null;
                if (candidate.ability != null)
                {
                    Ability ability = candidate.ability;
                    Pawn organizer = candidate.organizer!;
                    confirm = () => ability.Activate(new LocalTargetInfo(organizer), LocalTargetInfo.Invalid);
                }
                if (!(ritual.GetRitualBeginWindow(candidate.target, candidate.obligation, confirm, candidate.organizer) is Dialog_BeginRitual dialog))
                {
                    firstFail ??= "RitualControl_Status_OwnWindow".Translate();
                    continue;
                }
                if (!(AssignmentsField.GetValue(dialog) is RitualRoleAssignments assignments))
                {
                    firstFail ??= "RitualControl_Status_CantBegin".Translate();
                    continue;
                }
                Fill(dialog, assignments, ritual, candidate.target);
                why = Arrange(assignments, config, candidate.target, ritual);
                if (why != null)
                {
                    firstFail ??= why;
                    continue;
                }
                if (!dialog.CanBegin)
                {
                    firstFail ??= FirstIssue(dialog) ?? "RitualControl_Status_CantBegin".Translate();
                    continue;
                }
                float quality = Quality(ritual, candidate.target, candidate.obligation, assignments);
                if (!forced && quality < config.minQuality)
                {
                    firstFail ??= "RitualControl_Status_LowQuality".Translate(quality.ToStringPercent(), config.minQuality.ToStringPercent());
                    continue;
                }
                if (quality > bestQuality)
                {
                    best = dialog;
                    bestQuality = quality;
                }
            }
            if (best == null)
            {
                reason = firstFail ?? "RitualControl_Status_CantBegin".Translate();
                return false;
            }

            int before = RitualUtility.GetActiveRitualsForPrecept(ritual).Count();
            StartMethod.Invoke(best, null);
            if (RitualUtility.GetActiveRitualsForPrecept(ritual).Count() <= before)
            {
                reason = "RitualControl_Status_DidntStart".Translate();
                return false;
            }
            RitualControlGame.Current?.Notify_Started(map, config);
            reason = "";
            return true;
        }

        // Why no home map could hold the ritual now; null when one could, or when that can't be told before it's due
        public static string? SpotProblem(RitualEntry entry)
        {
            if (entry.locked != null) return null;
            if (entry.kind == StartKind.Spot)
            {
                Precept_Ritual ritual = entry.precept!;
                if (!ritual.isAnytime && ritual.activeObligations.NullOrEmpty() && entry.Date == null) return null;
            }
            else if (entry.kind != StartKind.Psychic)
            {
                return null;
            }
            string? first = null;
            List<Map> maps = Find.Maps;
            for (int i = 0; i < maps.Count; i++)
            {
                if (!maps[i].IsPlayerHome) continue;
                // A running ritual holds its spot, which the game then leaves out
                if (Scheduler.RitualRunning(maps[i])) return null;
                string? why;
                try
                {
                    why = entry.kind == StartKind.Psychic ? PsychicStarter.SpotProblem(entry, maps[i]) : SpotProblemOn(entry, maps[i]);
                }
                catch (Exception)
                {
                    // Left to the start attempt, which reports the error
                    return null;
                }
                finally
                {
                    candidates.Clear();
                }
                if (why == null) return null;
                first ??= why;
            }
            return first;
        }

        private static string? SpotProblemOn(RitualEntry entry, Map map)
        {
            string? why = Spots(entry, new RitualConfig(), map, true);
            return candidates.Count > 0 ? null : why ?? "RitualControl_Status_NoSpot".Translate();
        }

        // early: a date ritual not yet due is checked as if it were
        private static string? Spots(RitualEntry entry, RitualConfig config, Map map, bool early = false)
        {
            Precept_Ritual ritual = entry.precept!;
            string? firstFail = null;
            if (!ritual.activeObligations.NullOrEmpty())
            {
                List<RitualObligation> obligations = ritual.activeObligations.ToList();
                for (int i = 0; i < obligations.Count && candidates.Count < MaxCandidates; i++) AddSpots(ritual, obligations[i], map, ref firstFail);
            }
            else if (ritual.isAnytime || early && entry.Date != null)
            {
                AddSpots(ritual, null, map, ref firstFail);
            }
            else
            {
                return "RitualControl_Status_NotDue".Translate();
            }
            Thing? pinned = config.pinned;
            if (pinned != null && pinned.Spawned && pinned.Map == map)
            {
                int at = candidates.FindIndex(c => c.target.Thing == pinned);
                if (at > 0)
                {
                    Candidate first = candidates[at];
                    candidates.RemoveAt(at);
                    candidates.Insert(0, first);
                }
            }
            return firstFail;
        }

        private static void AddSpots(Precept_Ritual ritual, RitualObligation? obligation, Map map, ref string? firstFail)
        {
            RitualObligationTargetFilter filter = ritual.obligationTargetFilter;
            IEnumerable<TargetInfo> targets;
            try
            {
                targets = filter.GetTargets(obligation, map).ToList();
            }
            catch (Exception ex)
            {
                // An early check of a date ritual passes no obligation, which a modded filter may not expect
                if (obligation != null || ritual.isAnytime) Log.WarningOnce("[Ritual Control] Couldn't list spots for " + ritual.def.defName + ": " + ex, ritual.Id ^ 0x5B07);
                return;
            }
            int before = candidates.Count;
            foreach (TargetInfo target in targets)
            {
                if (candidates.Count >= MaxCandidates) return;
                if (!target.IsValid || target.Map != map) continue;
                RitualTargetUseReport use = filter.CanUseTarget(target, obligation);
                if (!use.canUse)
                {
                    if (firstFail == null && !use.failReason.NullOrEmpty()) firstFail = use.failReason;
                    continue;
                }
                candidates.Add(new Candidate { target = target, obligation = obligation });
            }
            if (candidates.Count == before) firstFail ??= FirstRejection(filter, obligation, map);
        }

        // A filter's target list can leave out what it turns down, so its reason comes from asking about each thing of its kinds
        private static string? FirstRejection(RitualObligationTargetFilter filter, RitualObligation? obligation, Map map)
        {
            List<ThingDef>? defs = filter.def?.thingDefs;
            if (defs == null) return null;
            for (int d = 0; d < defs.Count; d++)
            {
                List<Thing> things = map.listerThings.ThingsOfDef(defs[d]);
                for (int i = 0; i < things.Count; i++)
                {
                    RitualTargetUseReport use = filter.CanUseTarget(things[i], obligation);
                    if (!use.canUse && !use.failReason.NullOrEmpty()) return use.failReason;
                }
            }
            return null;
        }

        public static List<TargetInfo> UsableSpots(RitualEntry entry, Map map)
        {
            if (entry.kind == StartKind.Psychic) return PsychicStarter.UsableSpots(entry, map);
            List<TargetInfo> found = new List<TargetInfo>();
            if (entry.kind != StartKind.Spot) return found;
            try
            {
                Spots(entry, new RitualConfig(), map);
                for (int i = 0; i < candidates.Count; i++)
                {
                    if (candidates[i].target.HasThing && !found.Contains(candidates[i].target)) found.Add(candidates[i].target);
                }
            }
            finally
            {
                candidates.Clear();
            }
            return found;
        }

        private static string? Organizers(RitualEntry entry, RitualConfig config, Map map)
        {
            Precept_Ritual ritual = entry.precept!;
            pawns.Clear();
            pawns.AddRange(map.mapPawns.FreeColonistsSpawned);
            pawns.SortByDescending(p => p.skills?.GetSkill(SkillDefOf.Social)?.Level ?? 0);
            string? firstFail = null;
            for (int i = 0; i < pawns.Count; i++)
            {
                Pawn pawn = pawns[i];
                if (pawn.Ideo != ritual.ideo || pawn.abilities == null || pawn.IsQuestLodger()) continue;
                Ability? ability = pawn.abilities.GetAbility(entry.ability!);
                if (ability == null) continue;
                if (ModsConfig.BiotechActive && pawn.DevelopmentalStage.Juvenile()) continue;
                AcceptanceReport canCast = ability.CanCast;
                if (!canCast.Accepted)
                {
                    firstFail ??= canCast.Reason.NullOrEmpty() ? "RitualControl_Status_AbilityNotReady".Translate(pawn.Named("PAWN")).ToString() : canCast.Reason;
                    continue;
                }
                string? why = PawnRules.WhyNot(pawn, config, TargetInfo.Invalid, ritual.ignoreExtremeTemperatures);
                if (why != null)
                {
                    firstFail ??= why;
                    continue;
                }
                if (!ritual.targetFilter.CanStart(pawn, TargetInfo.Invalid, out string rejection))
                {
                    firstFail ??= rejection;
                    continue;
                }
                TargetInfo target = ritual.targetFilter.BestTarget(pawn, TargetInfo.Invalid);
                if (!target.IsValid) continue;
                candidates.Add(new Candidate { target = target, organizer = pawn, ability = ability });
            }
            return firstFail ?? "RitualControl_Status_NoOrganizer".Translate();
        }

        // The dialog only fills its participants when it opens, which a dialog that's never shown doesn't do
        private static void Fill(Dialog_BeginRitual dialog, RitualRoleAssignments assignments, Precept_Ritual ritual, TargetInfo target)
        {
            if (assignments.Participants.Count > 0) return;
            assignments.FillPawns(FilterField!.GetValue(dialog) as Dialog_BeginRitual.PawnFilter, target);
            RitualOutcomeEffectWorker? outcome = ritual.outcomeEffect;
            if (outcome?.def?.comps == null) return;
            foreach (RitualOutcomeComp comp in outcome.def.comps) comp.Notify_AssignmentsChanged(assignments, outcome.DataForComp(comp));
        }

        // Takes out pawns the rules spare, refills roles they left and trims spectators; returns why it can't go ahead
        private static string? Arrange(RitualRoleAssignments assignments, RitualConfig config, TargetInfo target, Precept_Ritual ritual)
        {
            pawns.Clear();
            pawns.AddRange(assignments.Participants);
            for (int i = 0; i < pawns.Count; i++)
            {
                Pawn pawn = pawns[i];
                string? why = PawnRules.WhyNot(pawn, config, target, ritual.ignoreExtremeTemperatures);
                if (why == null) continue;
                if (assignments.Forced(pawn) || assignments.Required(pawn)) return why;
                assignments.RemoveParticipant(pawn);
            }

            List<RitualRole> roles = assignments.AllRolesForReading;
            if (roles != null)
            {
                for (int r = 0; r < roles.Count; r++)
                {
                    RitualRole role = roles[r];
                    if (!role.required || assignments.AnyPawnAssigned(role)) continue;
                    pawns.Clear();
                    foreach (Pawn candidate in assignments.CandidatesForRole(role, target))
                    {
                        if (!assignments.PawnParticipating(candidate) && PawnRules.WhyNot(candidate, config, target, ritual.ignoreExtremeTemperatures) == null) pawns.Add(candidate);
                    }
                    role.OrderByDesirability(pawns);
                    for (int i = 0; i < pawns.Count; i++)
                    {
                        if (assignments.TryAssign(pawns[i], role, out _)) break;
                    }
                }
            }

            if (config.maxSpectators != RitualConfig.NoLimit && assignments.SpectatorsForReading.Count > config.maxSpectators)
            {
                pawns.Clear();
                pawns.AddRange(assignments.SpectatorsForReading);
                // Kept: pawns the ritual requires, then its own believers, then the happiest
                pawns.SortBy(p => assignments.Required(p) || assignments.Forced(p) ? 0 : 1, p => p.Ideo == ritual.ideo ? 0 : 1, p => -(p.needs?.mood?.CurLevel ?? 0f));
                for (int i = config.maxSpectators; i < pawns.Count; i++)
                {
                    if (!assignments.Required(pawns[i]) && !assignments.Forced(pawns[i])) assignments.RemoveParticipant(pawns[i]);
                }
            }
            pawns.Clear();
            return null;
        }

        private static string? FirstIssue(Dialog_BeginRitual dialog)
        {
            if (BlockingIssuesMethod == null) return null;
            if (BlockingIssuesMethod.Invoke(dialog, null) is IEnumerable<string> issues)
            {
                foreach (string issue in issues)
                {
                    if (!issue.NullOrEmpty()) return issue;
                }
            }
            return null;
        }

        // The lowest quality the begin-ritual dialog would predict
        private static float Quality(Precept_Ritual ritual, TargetInfo target, RitualObligation? obligation, RitualRoleAssignments assignments)
        {
            RitualOutcomeEffectDef? outcome = ritual.outcomeEffect?.def;
            if (outcome == null) return 1f;
            float quality = outcome.startingQuality;
            if (outcome.comps != null)
            {
                foreach (RitualOutcomeComp comp in outcome.comps)
                {
                    QualityFactor? factor = comp.GetQualityFactor(ritual, target, obligation, assignments, ritual.outcomeEffect!.DataForComp(comp));
                    if (factor != null && !factor.uncertainOutcome) quality += factor.quality;
                }
            }
            if (ritual.RepeatPenaltyActive) quality += ritual.RepeatQualityPenalty;
            Tuple<ExpectationDef, float>? expectations = RitualOutcomeEffectWorker_FromQuality.GetExpectationsOffset(target.Map, ritual.def);
            if (expectations != null) quality += expectations.Item2;
            return Mathf.Clamp(quality, outcome.minQuality, outcome.maxQuality);
        }
    }
}
